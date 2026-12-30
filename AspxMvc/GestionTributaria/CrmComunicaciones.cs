using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Net;
using System.Net.Mail;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.IO;
using System.Linq;
using MailKit.Net.Imap;
using MailKit;
using MailKit.Search;
using MimeKit;

namespace AspxMvc.GestionTributaria
{
    public class CrmComunicaciones
    {
        private readonly string connString;

        public CrmComunicaciones()
        {
            connString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        }

        public bool EnviarCorreo(int idUsuario, int idOportunidad, string destinatario, string asunto, string mensaje, byte[] adjuntoBytes = null, string adjuntoNombre = null, bool esServicioCliente = false, bool registrarInteraccion = true, string cc = null, string cco = null, bool incluirFirmaAutomatica = true, bool usarOpcionesAvanzadas = false, byte[] pieImagenBytes = null, string pieImagenNombre = null, bool registrarCorreoCliente = false)
        {
            string cuentaCliente = null, messageIdCliente = null;
            bool enviadoCliente = false;
            try
            {
                DataRow smtpConf = null;
                string firma = "";
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string sql = @"
                        SELECT s.*, c.FirmaCorreo 
                        FROM GTCrmUsuarioConfiguracion c 
                        INNER JOIN GTCrmConfiguracionSmtp s ON c.IdConfiguracionSmtp = s.Id 
                        WHERE c.IdUsuario = @usu AND s.Activo = 1";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@usu", idUsuario);
                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            da.Fill(dt);
                            if (dt.Rows.Count > 0)
                            {
                                smtpConf = dt.Rows[0];
                                firma = Convert.ToString(smtpConf["FirmaCorreo"]);
                            }
                        }
                    }
                }

                if (smtpConf == null) return false;

                var mimeMsg = new MimeMessage { MessageId = MimeKit.Utils.MimeUtils.GenerateMessageId() };
                mimeMsg.From.Add(new MailboxAddress(Convert.ToString(smtpConf["RemitenteNombre"]), Convert.ToString(smtpConf["Usuario"])));
                AgregarDestinatarios(mimeMsg.To, destinatario);
                if (usarOpcionesAvanzadas)
                {
                    AgregarDestinatarios(mimeMsg.Cc, cc);
                    AgregarDestinatarios(mimeMsg.Bcc, cco);
                }
                mimeMsg.Subject = registrarCorreoCliente ? ClienteCorreoService.AsuntoCliente(idOportunidad)
                    : asunto + " [CRM-" + idOportunidad + "]";

                var builder = new BodyBuilder();
                builder.HtmlBody = mensaje;
                if (!usarOpcionesAvanzadas || incluirFirmaAutomatica)
                    AgregarFirmaAutomatica(builder, firma);
                if (usarOpcionesAvanzadas && pieImagenBytes != null && pieImagenBytes.Length > 0 && !string.IsNullOrWhiteSpace(pieImagenNombre))
                {
                    var imagenPie = builder.LinkedResources.Add(pieImagenNombre, pieImagenBytes);
                    imagenPie.ContentId = MimeKit.Utils.MimeUtils.GenerateMessageId();
                    builder.HtmlBody += "<br/><br/><img src=\"cid:" + imagenPie.ContentId + "\" alt=\"Pie de página\" width=\"600\" style=\"display:block;width:100%;max-width:600px;height:auto;\" />";
                }

                if (adjuntoBytes != null && adjuntoBytes.Length > 0 && !string.IsNullOrEmpty(adjuntoNombre))
                {
                    builder.Attachments.Add(adjuntoNombre, adjuntoBytes);
                }
                
                mimeMsg.Body = builder.ToMessageBody();

                if (registrarCorreoCliente)
                {
                    cuentaCliente = Convert.ToString(smtpConf["Usuario"]);
                    ClienteCorreoService.PrepararEnvio(idUsuario, idOportunidad, cuentaCliente, mimeMsg);
                    messageIdCliente = mimeMsg.MessageId;
                }

                using (var smtp = new MailKit.Net.Smtp.SmtpClient())
                {
                    smtp.ServerCertificateValidationCallback = (s, c, h, e) => true;
                    
                    int port = Convert.ToInt32(smtpConf["Puerto"]);
                    bool useSsl = Convert.ToBoolean(smtpConf["UsaSsl"]);
                    
                    // Si el puerto es 465, usa SSL implicito por defecto
                    MailKit.Security.SecureSocketOptions secureOption = MailKit.Security.SecureSocketOptions.Auto;
                    if (useSsl && port == 465) secureOption = MailKit.Security.SecureSocketOptions.SslOnConnect;
                    else if (useSsl) secureOption = MailKit.Security.SecureSocketOptions.StartTls;
                    else secureOption = MailKit.Security.SecureSocketOptions.None;

                    smtp.Connect(Convert.ToString(smtpConf["Servidor"]), port, secureOption);
                    smtp.Authenticate(Convert.ToString(smtpConf["Usuario"]), Convert.ToString(smtpConf["Contrasena"]));
                    smtp.Send(mimeMsg);
                    enviadoCliente = true;
                    ClienteCorreoService.CopiarEnEnviados(smtpConf, mimeMsg);
                    smtp.Disconnect(true);
                }

                if (registrarCorreoCliente)
                {
                    ClienteCorreoService.MarcarEnvio(cuentaCliente, messageIdCliente, "ENVIADO");
                }

                string adjuntoUrl = "";
                if (registrarInteraccion && adjuntoBytes != null && adjuntoBytes.Length > 0 && !string.IsNullOrEmpty(adjuntoNombre))
                {
                    string fileName = Guid.NewGuid().ToString().Substring(0, 8) + "_" + adjuntoNombre.Replace(" ", "_").Replace("|", "_");
                    int cliIdCorreo = AspxMvc.Clases.OneDriveStorageService.ResolverClientePorOportunidad(idOportunidad, esServicioCliente);
                    adjuntoUrl = cliIdCorreo > 0
                        ? AspxMvc.Clases.OneDriveStorageService.SubirBytesCliente(cliIdCorreo, "COMUNICACIONES", fileName, adjuntoBytes)
                        : AspxMvc.Clases.OneDriveStorageService.SubirBytesSinCliente("COMUNICACIONES", "CORREOS", fileName, adjuntoBytes);
                }

                string msgLog = adjuntoBytes != null ? $"{mensaje}\n[Adjunto enviado]" : mensaje;
                if (registrarInteraccion)
                    RegistrarInteraccion(idOportunidad, idUsuario, "EMAIL", destinatario, asunto, msgLog, "ENVIADO", adjuntoUrl, esServicioCliente);
                return true;
            }
            catch (Exception ex)
            {
                if (registrarCorreoCliente && !string.IsNullOrEmpty(messageIdCliente))
                {
                    try { ClienteCorreoService.MarcarEnvio(cuentaCliente, messageIdCliente, enviadoCliente ? "ENVIADO" : "ERROR"); }
                    catch { System.Diagnostics.Trace.TraceWarning("No se pudo actualizar el estado del correo del cliente."); }
                    if (enviadoCliente) return true;
                }
                if (registrarInteraccion)
                    RegistrarInteraccion(idOportunidad, idUsuario, "EMAIL", destinatario, asunto, mensaje + " | Error: " + ex.Message, "ERROR", null, esServicioCliente);
                throw new Exception("Fallo al enviar correo: " + ex.Message, ex);
            }
        }

        internal static string RutaImagenFirma(object firma)
        {
            string ruta = Convert.ToString(firma);
            return System.Text.RegularExpressions.Regex.IsMatch(ruta,
                @"\A~/DocumentosCRM/Firmas/[a-f0-9]{32}\.(?:png|jpg)\z") ? ruta : string.Empty;
        }

        internal static void AgregarFirmaAutomatica(BodyBuilder builder, string firma)
        {
            string ruta = RutaImagenFirma(firma);
            if (ruta.Length == 0)
            {
                builder.HtmlBody += "<br/><br/>" + firma;
                return;
            }
            // Incrustada en el mensaje para que el destinatario no dependa de una URL pública.
            byte[] contenido = File.ReadAllBytes(System.Web.HttpContext.Current.Server.MapPath(ruta));
            var recurso = builder.LinkedResources.Add(Path.GetFileName(ruta), contenido);
            recurso.ContentId = MimeKit.Utils.MimeUtils.GenerateMessageId();
            builder.HtmlBody += "<br/><br/><img src=\"cid:" + recurso.ContentId
                + "\" alt=\"Firma de correo\" width=\"600\" style=\"display:block;width:100%;max-width:600px;height:auto;\" />";
        }

        private static void AgregarDestinatarios(InternetAddressList lista, string destinatarios)
        {
            if (string.IsNullOrWhiteSpace(destinatarios))
                return;

            foreach (string destinatario in destinatarios.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries))
                lista.Add(new MailboxAddress("", destinatario.Trim()));
        }

        public void SincronizarCorreosEntrantes(int idUsuario, bool esServicioCliente = false)
        {
            try
            {
                DataRow smtpConf = null;
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string sql = @"
                        SELECT s.* 
                        FROM GTCrmUsuarioConfiguracion c 
                        INNER JOIN GTCrmConfiguracionSmtp s ON c.IdConfiguracionSmtp = s.Id 
                        WHERE c.IdUsuario = @usu AND s.Activo = 1 AND s.ServidorImap IS NOT NULL AND LTRIM(RTRIM(s.ServidorImap)) <> ''";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@usu", idUsuario);
                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            da.Fill(dt);
                            if (dt.Rows.Count > 0) smtpConf = dt.Rows[0];
                        }
                    }
                }

                if (smtpConf == null) return;

                string imapServer = Convert.ToString(smtpConf["ServidorImap"]);
                int imapPort = smtpConf["PuertoImap"] == DBNull.Value ? 993 : Convert.ToInt32(smtpConf["PuertoImap"]);
                bool useSsl = smtpConf["UsaSslImap"] == DBNull.Value ? true : Convert.ToBoolean(smtpConf["UsaSslImap"]);
                string username = Convert.ToString(smtpConf["Usuario"]);
                string password = Convert.ToString(smtpConf["Contrasena"]);

                using (var client = new ImapClient())
                {
                    client.ServerCertificateValidationCallback = (s,c,h,e) => true; // Ignorar certs invalidos
                    client.Connect(imapServer, imapPort, useSsl);
                    client.Authenticate(username, password);

                    var inbox = client.Inbox;
                    inbox.Open(FolderAccess.ReadWrite);

                    var uids = inbox.Search(SearchQuery.NotSeen);
                    foreach (var uid in uids)
                    {
                        var message = inbox.GetMessage(uid);
                        string sender = message.From.Mailboxes.FirstOrDefault()?.Address;
                        string subject = message.Subject ?? "";
                        string body = message.TextBody ?? message.HtmlBody ?? "";

                        int idOportunidad = 0;
                        
                        // Buscar ID en el Asunto [CRM-XXX]
                        var match = System.Text.RegularExpressions.Regex.Match(subject, @"\[CRM-(\d+)\]");
                        if (match.Success)
                        {
                            idOportunidad = int.Parse(match.Groups[1].Value);
                        }
                        else if (!string.IsNullOrEmpty(sender))
                        {
                            // Si no hay ID en asunto, buscar la oportunidad activa mÃ¡s reciente de ese correo
                            using (SqlConnection conn = new SqlConnection(connString))
                            {
                                string sql = @"SELECT TOP 1 op.Id FROM ComercialOportunidad op 
                                               INNER JOIN ComercialClientePotencial cp ON op.ClientePotencialId = cp.Id
                                               WHERE cp.Correo = @email AND op.Estado = 'ACTIVA' ORDER BY op.FechaCreacion DESC";
                                using (SqlCommand cmd = new SqlCommand(sql, conn))
                                {
                                    cmd.Parameters.AddWithValue("@email", sender);
                                    conn.Open();
                                    object res = cmd.ExecuteScalar();
                                    if (res != null && res != DBNull.Value) idOportunidad = Convert.ToInt32(res);
                                }
                            }
                        }

                        if (idOportunidad > 0)
                        {
                            System.Collections.Generic.List<string> adjuntosUrls = new System.Collections.Generic.List<string>();
                            foreach (var attachment in message.Attachments)
                            {
                                if (attachment is MimePart mimePart)
                                {
                                    string fileName = mimePart.FileName;
                                    if (string.IsNullOrEmpty(fileName)) fileName = "adjunto_" + Guid.NewGuid().ToString().Substring(0, 4);
                                    string saveName = Guid.NewGuid().ToString().Substring(0, 8) + "_" + fileName.Replace(" ", "_").Replace("|", "_");
                                    using (var msAdj = new System.IO.MemoryStream())
                                    {
                                        mimePart.Content.DecodeTo(msAdj);
                                        byte[] adjBytesIn = msAdj.ToArray();
                                        if (adjBytesIn.Length > 0)
                                        {
                                            int cliIdIn = AspxMvc.Clases.OneDriveStorageService.ResolverClientePorOportunidad(idOportunidad, esServicioCliente);
                                            string urlIn = cliIdIn > 0
                                                ? AspxMvc.Clases.OneDriveStorageService.SubirBytesCliente(cliIdIn, "COMUNICACIONES", saveName, adjBytesIn)
                                                : AspxMvc.Clases.OneDriveStorageService.SubirBytesSinCliente("COMUNICACIONES", "CORREOS", saveName, adjBytesIn);
                                            adjuntosUrls.Add(urlIn);
                                        }
                                    }
                                }
                            }
                            string urlsStr = adjuntosUrls.Count > 0 ? string.Join("|", adjuntosUrls) : null;
                            RegistrarInteraccion(idOportunidad, idUsuario, "EMAIL_IN", sender, subject, body, "RECIBIDO", urlsStr, esServicioCliente);
                        }
                        
                        inbox.AddFlags(uid, MessageFlags.Seen, true);
                    }
                    client.Disconnect(true);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error Sincronizando IMAP: " + ex.Message);
            }
        }

        public async Task<bool> EnviarWhatsApp(int idUsuario, int idOportunidad, string destinatario, string mensaje, byte[] adjuntoBytes = null, string adjuntoNombre = null, bool esServicioCliente = false)
        {
            try
            {
                DataRow waConf = null;
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string sql = @"
                        SELECT w.* 
                        FROM GTCrmUsuarioConfiguracion c 
                        INNER JOIN GTCrmConfiguracionWhatsApp w ON c.IdConfiguracionWhatsApp = w.Id 
                        WHERE c.IdUsuario = @usu AND w.Activo = 1";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@usu", idUsuario);
                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            da.Fill(dt);
                            if (dt.Rows.Count > 0) waConf = dt.Rows[0];
                        }
                    }
                }

                if (waConf == null) return false;

                string phoneId = Convert.ToString(waConf["PhoneNumberId"]);
                string token = Convert.ToString(waConf["AccessToken"]);
                
                destinatario = System.Text.RegularExpressions.Regex.Replace(destinatario, @"[^\d]", "");

                string url = $"https://graph.facebook.com/v17.0/{phoneId}/messages";
                JavaScriptSerializer js = new JavaScriptSerializer();
                object payload;

                using (HttpClient client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Add("Authorization", "Bearer " + token);

                    if (adjuntoBytes != null && adjuntoBytes.Length > 0 && !string.IsNullOrEmpty(adjuntoNombre))
                    {
                        string mediaUrl = $"https://graph.facebook.com/v17.0/{phoneId}/media";
                        using (var form = new MultipartFormDataContent())
                        {
                            form.Add(new StringContent("whatsapp"), "messaging_product");
                            var fileContent = new ByteArrayContent(adjuntoBytes);
                            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/octet-stream");
                            form.Add(fileContent, "file", adjuntoNombre);

                            HttpResponseMessage uploadRes = await client.PostAsync(mediaUrl, form);
                            if (!uploadRes.IsSuccessStatusCode)
                            {
                                string uErr = await uploadRes.Content.ReadAsStringAsync();
                                RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", $"Error Upload Media: {uploadRes.StatusCode} - {uErr}", "ERROR", null, esServicioCliente);
                                return false;
                            }
                            
                            string uploadResult = await uploadRes.Content.ReadAsStringAsync();
                            var uploadDict = js.Deserialize<System.Collections.Generic.Dictionary<string, object>>(uploadResult);
                            string mediaId = uploadDict["id"].ToString();

                            payload = new
                            {
                                messaging_product = "whatsapp",
                                to = destinatario,
                                type = "document",
                                document = new { id = mediaId, caption = mensaje, filename = adjuntoNombre }
                            };
                        }
                    }
                    else
                    {
                        payload = new
                        {
                            messaging_product = "whatsapp",
                            to = destinatario,
                            type = "text",
                            text = new { body = mensaje }
                        };
                    }

                    string jsonPayload = js.Serialize(payload);
                    var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
                    HttpResponseMessage response = await client.PostAsync(url, content);
                    
                    if (response.IsSuccessStatusCode)
                    {
                        string msgLog = adjuntoBytes != null ? $"{mensaje}\n[Adjunto: {adjuntoNombre}]" : mensaje;
                        RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", msgLog, "ENVIADO", null, esServicioCliente);
                        return true;
                    }
                    else
                    {
                        string err = await response.Content.ReadAsStringAsync();
                        RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", $"Error Meta: {response.StatusCode} - {err}", "ERROR", null, esServicioCliente);
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", mensaje + " | Exception: " + ex.Message, "ERROR", null, esServicioCliente);
                return false;
            }
        }

        public void RegistrarInteraccionPublica(int idOportunidad, int idUsuario, string tipo, string destinatario, string asunto, string mensaje, string estado, string archivosAdjuntos = null, bool esServicioCliente = false)
        {
            RegistrarInteraccion(idOportunidad, idUsuario, tipo, destinatario, asunto, mensaje, estado, archivosAdjuntos, esServicioCliente);
        }

        private void RegistrarInteraccion(int idOportunidad, int idUsuario, string tipo, string destinatario, string asunto, string mensaje, string estado, string archivosAdjuntos = null, bool esServicioCliente = false)
        {
            try {
            using (SqlConnection conn = new SqlConnection(connString))
            {
                string sql = "";
                if (esServicioCliente)
                {
                    sql = "DECLARE @etapa VARCHAR(50); SELECT @etapa = Etapa FROM ServicioClienteSeguimiento WHERE Id = @op; INSERT INTO ServicioClienteInteracciones (IdSeguimiento, IdUsuario, TipoInteraccion, Destinatario, Asunto, Mensaje, EstadoEnvio, ArchivosAdjuntos, EstadoGeneral) VALUES (@op, @usu, @tipo, @dest, @asunto, @msg, @est, @adj, @etapa);";
                }
                else
                {
                    sql = "INSERT INTO GTCrmInteracciones (IdOportunidad, IdUsuario, TipoInteraccion, Destinatario, Asunto, Mensaje, EstadoEnvio, ArchivosAdjuntos) VALUES (@op, @usu, @tipo, @dest, @asunto, @msg, @est, @adj)";
                }
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@op", idOportunidad);
                    cmd.Parameters.AddWithValue("@usu", idUsuario);
                    cmd.Parameters.AddWithValue("@tipo", tipo);
                    cmd.Parameters.AddWithValue("@dest", string.IsNullOrEmpty(destinatario) ? (object)DBNull.Value : destinatario);
                    cmd.Parameters.AddWithValue("@asunto", string.IsNullOrEmpty(asunto) ? (object)DBNull.Value : asunto);
                    cmd.Parameters.AddWithValue("@msg", string.IsNullOrEmpty(mensaje) ? (object)DBNull.Value : mensaje);
                    cmd.Parameters.AddWithValue("@est", string.IsNullOrEmpty(estado) ? (object)DBNull.Value : estado);
                    cmd.Parameters.AddWithValue("@adj", string.IsNullOrEmpty(archivosAdjuntos) ? (object)DBNull.Value : archivosAdjuntos);
                    conn.Open();
                    cmd.ExecuteNonQuery();
                    Cliente360ActividadService.RegistrarOportunidad(conn, null, idOportunidad, idUsuario,
                        "Interacción registrada: " + tipo + " (" + estado + ")", esServicioCliente);
                }
            }
            } catch (Exception ex) { throw new Exception("Error insertando interaccion: " + ex.Message, ex); }
        }
        }
    }
