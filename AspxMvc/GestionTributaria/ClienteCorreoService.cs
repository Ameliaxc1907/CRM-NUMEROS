using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MimeKit;

namespace AspxMvc.GestionTributaria
{
    internal static class ClienteCorreoService
    {
        private static string Conexion { get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; } }

        internal static DataTable Consultar(string sql, params SqlParameter[] parametros)
        {
            using (var conexion = new SqlConnection(Conexion))
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.AddRange(parametros);
                var tabla = new DataTable();
                new SqlDataAdapter(comando).Fill(tabla);
                return tabla;
            }
        }

        private static int Ejecutar(string sql, params SqlParameter[] parametros)
        {
            using (var conexion = new SqlConnection(Conexion))
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.AddRange(parametros);
                conexion.Open();
                return comando.ExecuteNonQuery();
            }
        }

        internal static string AsuntoCliente(int ventaId)
        {
            var tabla = Consultar(@"SELECT C.nombreRazonSocial,C.tipo_cliente,C.apellidoPaterno,C.apellidoMaterno,C.nombre1,C.nombre2
                FROM GTCLIENTESSERVICIOS V INNER JOIN CLIENTES C ON C.codCliente=V.idCliente WHERE V.sec=@venta",
                new SqlParameter("@venta", ventaId));
            if (tabla.Rows.Count != 1) throw new InvalidOperationException("No se encontró el cliente del correo.");
            var cliente = tabla.Rows[0];
            string nombre = string.Join(" ", new[] { "apellidoPaterno", "apellidoMaterno", "nombre1", "nombre2" }
                .Select(c => Convert.ToString(cliente[c]).Trim()).Where(c => c.Length > 0));
            if (Convert.ToString(cliente["tipo_cliente"]) == "2" || nombre.Length == 0)
                nombre = Convert.ToString(cliente["nombreRazonSocial"]).Trim();
            return nombre.ToUpperInvariant();
        }

        private static byte[] Hash(string cuenta, string messageId)
        {
            using (var sha = SHA256.Create())
                return sha.ComputeHash(Encoding.UTF8.GetBytes(cuenta.Trim().ToLowerInvariant() + "|" + messageId));
        }

        private static byte[] Mime(MimeMessage mensaje)
        {
            using (var memoria = new MemoryStream()) { mensaje.WriteTo(memoria); return memoria.ToArray(); }
        }

        private static string Texto(MimeMessage mensaje)
        {
            if (!string.IsNullOrEmpty(mensaje.TextBody)) return mensaje.TextBody;
            return HttpUtility.HtmlDecode(Regex.Replace(Regex.Replace(mensaje.HtmlBody ?? string.Empty,
                @"<br\s*/?>|</p>|</div>", "\n", RegexOptions.IgnoreCase), @"<[^>]*>", string.Empty));
        }

        internal static void PrepararEnvio(int usuarioId, int ventaId, string cuenta, MimeMessage mensaje)
        {
            var cliente = Consultar("SELECT idCliente FROM GTCLIENTESSERVICIOS WHERE sec=@venta AND estado<>'ELIMINADO'",
                new SqlParameter("@venta", ventaId));
            if (cliente.Rows.Count != 1) throw new InvalidOperationException("No se encontró la venta del correo.");
            if (string.IsNullOrEmpty(mensaje.MessageId)) mensaje.MessageId = MimeKit.Utils.MimeUtils.GenerateMessageId();
            Guardar(Convert.ToInt32(cliente.Rows[0][0]), ventaId, usuarioId, cuenta, "EMAIL", "PREPARADO", mensaje);
        }

        private static void Guardar(int clienteId, int? ventaId, int usuarioId, string cuenta, string tipo, string estado, MimeMessage mensaje)
        {
            int insertados = Ejecutar(@"SET XACT_ABORT ON; BEGIN TRANSACTION;
                IF NOT EXISTS(SELECT 1 FROM dbo.ClienteCorreoHistorial WITH(UPDLOCK,SERIALIZABLE) WHERE HashMensaje=@hash)
                INSERT dbo.ClienteCorreoHistorial(ClienteId,VentaId,UsuarioId,Cuenta,Tipo,Estado,MessageId,InReplyTo,HashMensaje,
                    Remitente,Destinatarios,Copias,CopiasOcultas,Asunto,Mensaje,Adjuntos,ContenidoMime,Fecha)
                VALUES(@cliente,@venta,@usuario,@cuenta,@tipo,@estado,@id,@respuesta,@hash,@de,@para,@cc,@cco,@asunto,@mensaje,@adjuntos,@mime,@fecha);
                COMMIT;",
                new SqlParameter("@cliente", clienteId), new SqlParameter("@venta", (object)ventaId ?? DBNull.Value),
                new SqlParameter("@usuario", usuarioId), new SqlParameter("@cuenta", cuenta), new SqlParameter("@tipo", tipo),
                new SqlParameter("@estado", estado), new SqlParameter("@id", mensaje.MessageId),
                new SqlParameter("@respuesta", (object)mensaje.InReplyTo ?? DBNull.Value), new SqlParameter("@hash", Hash(cuenta, mensaje.MessageId)),
                new SqlParameter("@de", mensaje.From.ToString()), new SqlParameter("@para", mensaje.To.ToString()),
                new SqlParameter("@cc", mensaje.Cc.ToString()), new SqlParameter("@cco", mensaje.Bcc.ToString()),
                new SqlParameter("@asunto", mensaje.Subject ?? string.Empty), new SqlParameter("@mensaje", Texto(mensaje)),
                new SqlParameter("@adjuntos", string.Join(", ", mensaje.Attachments.OfType<MimePart>().Select(a => a.FileName))),
                new SqlParameter("@mime", SqlDbType.VarBinary, -1) { Value = Mime(mensaje) },
                new SqlParameter("@fecha", mensaje.Date.LocalDateTime));
            if (insertados > 0) Cliente360ActividadService.Registrar(clienteId, usuarioId,
                tipo == "EMAIL_IN" ? "Correo recibido" : "Correo preparado para envío", "Estado del correo: " + estado + ".");
        }

        internal static void MarcarEnvio(string cuenta, string messageId, string estado)
        {
            byte[] hash = Hash(cuenta, messageId);
            int actualizados = Ejecutar("UPDATE dbo.ClienteCorreoHistorial SET Estado=@estado WHERE HashMensaje=@hash AND ISNULL(Estado,'')<>@estado",
                new SqlParameter("@estado", estado), new SqlParameter("@hash", hash));
            if (actualizados <= 0) return;
            var registros = Consultar("SELECT ClienteId,UsuarioId FROM dbo.ClienteCorreoHistorial WHERE HashMensaje=@hash", new SqlParameter("@hash", hash));
            foreach (DataRow registro in registros.Rows)
                Cliente360ActividadService.Registrar(Convert.ToInt32(registro["ClienteId"]), Convert.ToInt32(registro["UsuarioId"]),
                    "Estado del correo actualizado", "Estado: " + estado + ".");
        }

        private static ImapClient Conectar(DataRow configuracion)
        {
            if (string.IsNullOrWhiteSpace(Convert.ToString(configuracion["ServidorImap"])))
                throw new InvalidOperationException("Configure el servidor IMAP de su cuenta para sincronizar los correos con Outlook.");
            var cliente = new ImapClient { Timeout = 30000 };
            try
            {
                cliente.Connect(Convert.ToString(configuracion["ServidorImap"]),
                    configuracion["PuertoImap"] == DBNull.Value ? 993 : Convert.ToInt32(configuracion["PuertoImap"]),
                    configuracion["UsaSslImap"] == DBNull.Value || Convert.ToBoolean(configuracion["UsaSslImap"]));
                cliente.Authenticate(Convert.ToString(configuracion["Usuario"]), Convert.ToString(configuracion["Contrasena"]));
                return cliente;
            }
            catch { cliente.Dispose(); throw; }
        }

        private static IMailFolder Enviados(IMailStore cliente, DataRow configuracion)
        {
            string nombre = configuracion.Table.Columns.Contains("CarpetaEnviados") ? Convert.ToString(configuracion["CarpetaEnviados"]).Trim() : string.Empty;
            IMailFolder carpeta = null;
            if (nombre.Length > 0) carpeta = cliente.GetFolder(nombre);
            else
            {
                try { carpeta = cliente.GetFolder(SpecialFolder.Sent); }
                catch (NotSupportedException) { }
                if (carpeta == null)
                    foreach (var espacio in cliente.PersonalNamespaces)
                    {
                        var carpetas = cliente.GetFolders(espacio);
                        carpeta = carpetas.FirstOrDefault(c => (c.Attributes & FolderAttributes.Sent) != 0)
                            ?? carpetas.FirstOrDefault(c => new[] { "Sent", "Sent Items", "Sent Messages", "Enviados", "Elementos enviados" }
                                .Contains(c.Name, StringComparer.OrdinalIgnoreCase));
                        if (carpeta != null) break;
                    }
            }
            if (carpeta == null) throw new InvalidOperationException("Indique la carpeta IMAP de Enviados de su cuenta de correo.");
            if (!carpeta.IsSubscribed) carpeta.Subscribe();
            carpeta.Open(FolderAccess.ReadWrite);
            return carpeta;
        }

        internal static bool CopiarEnEnviados(DataRow configuracion, MimeMessage mensaje)
        {
            try
            {
                using (var cliente = Conectar(configuracion))
                {
                    Copiar(Enviados(cliente, configuracion), Convert.ToString(configuracion["Usuario"]), mensaje);
                    cliente.Disconnect(true);
                }
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("La copia del correo en Enviados está pendiente ({0}).", ex.GetType().Name);
                return false;
            }
        }

        private static void Copiar(IMailFolder carpeta, string cuenta, MimeMessage mensaje)
        {
            if (carpeta.Search(SearchQuery.HeaderContains("Message-Id", mensaje.MessageId)).Count == 0)
                carpeta.Append(new AppendRequest(mensaje, MessageFlags.Seen, mensaje.Date));
            Ejecutar("UPDATE dbo.ClienteCorreoHistorial SET CopiadoEnEnviados=1 WHERE HashMensaje=@hash",
                new SqlParameter("@hash", Hash(cuenta, mensaje.MessageId)));
        }

        internal static int Sincronizar(int usuarioId, int clienteId)
        {
            var configuraciones = Consultar(@"SELECT S.* FROM GTCrmUsuarioConfiguracion U INNER JOIN GTCrmConfiguracionSmtp S
                ON S.Id=U.IdConfiguracionSmtp WHERE U.IdUsuario=@usuario AND S.Activo=1", new SqlParameter("@usuario", usuarioId));
            if (configuraciones.Rows.Count != 1) throw new InvalidOperationException("Configure una cuenta de correo activa para este usuario.");
            DataRow configuracion = configuraciones.Rows[0];
            string cuenta = Convert.ToString(configuracion["Usuario"]);
            var historial = Consultar(@"SELECT MessageId,VentaId,Fecha,Tipo,Estado,CopiadoEnEnviados,Destinatarios
                FROM dbo.ClienteCorreoHistorial WHERE ClienteId=@cliente AND Cuenta=@cuenta",
                new SqlParameter("@cliente", clienteId), new SqlParameter("@cuenta", cuenta));
            if (historial.Rows.Count == 0) return 0;
            var mensajes = historial.AsEnumerable().ToDictionary(r => Convert.ToString(r["MessageId"]), r => r, StringComparer.Ordinal);
            var destinatarios = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow fila in historial.Rows)
                if (Convert.ToString(fila["Tipo"]) == "EMAIL")
                    foreach (var direccion in InternetAddressList.Parse(Convert.ToString(fila["Destinatarios"])).Mailboxes)
                        destinatarios.Add(direccion.Address);
            int recibidos = 0;
            using (var cliente = Conectar(configuracion))
            {
                var pendientes = Consultar(@"SELECT TOP(50) ContenidoMime FROM dbo.ClienteCorreoHistorial
                    WHERE ClienteId=@cliente AND Cuenta=@cuenta AND Tipo='EMAIL' AND Estado='ENVIADO' AND CopiadoEnEnviados=0
                    ORDER BY Fecha,Id",
                    new SqlParameter("@cliente", clienteId), new SqlParameter("@cuenta", cuenta));
                if (pendientes.Rows.Count > 0)
                {
                    try
                    {
                        var carpeta = Enviados(cliente, configuracion);
                        foreach (DataRow pendiente in pendientes.Rows)
                            using (var contenido = new MemoryStream((byte[])pendiente[0])) Copiar(carpeta, cuenta, MimeMessage.Load(contenido));
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Trace.TraceWarning("La copia en Enviados sigue pendiente ({0}).", ex.GetType().Name);
                    }
                }
                var bandeja = cliente.Inbox;
                bandeja.Open(FolderAccess.ReadOnly);
                DateTime desde = historial.AsEnumerable().Min(r => Convert.ToDateTime(r["Fecha"])).Date;
                var uids = bandeja.Search(SearchQuery.DeliveredAfter(desde));
                for (int inicio = 0; inicio < uids.Count; inicio += 100)
                {
                    var resumenes = bandeja.Fetch(uids.Skip(inicio).Take(100).ToList(), MessageSummaryItems.Envelope | MessageSummaryItems.References | MessageSummaryItems.UniqueId | MessageSummaryItems.Size);
                    foreach (var resumen in resumenes)
                    {
                        if (resumen.Envelope == null || (resumen.Envelope.MessageId != null && mensajes.ContainsKey(resumen.Envelope.MessageId))) continue;
                        bool respuestaConocida = resumen.Envelope.InReplyTo != null && mensajes.ContainsKey(resumen.Envelope.InReplyTo);
                        if (!respuestaConocida && !resumen.Envelope.From.Mailboxes.Any(m => destinatarios.Contains(m.Address))) continue;
                        if (resumen.Size > 20 * 1024 * 1024) throw new InvalidOperationException("Una respuesta supera 20 MB; reduzca sus adjuntos para incorporarla al historial.");
                        var mensaje = bandeja.GetMessage(resumen.UniqueId);
                        DataRow origen = null;
                        if (!string.IsNullOrEmpty(mensaje.InReplyTo)) mensajes.TryGetValue(mensaje.InReplyTo, out origen);
                        if (origen == null)
                            foreach (string referencia in mensaje.References.Reverse())
                                if (mensajes.TryGetValue(referencia, out origen)) break;
                        if (origen == null) continue;
                        if (string.IsNullOrEmpty(mensaje.MessageId)) mensaje.MessageId = "imap-" + bandeja.UidValidity + "-" + resumen.UniqueId.Id;
                        int? ventaId = origen["VentaId"] == DBNull.Value ? (int?)null : Convert.ToInt32(origen["VentaId"]);
                        Guardar(clienteId, ventaId, usuarioId, cuenta, "EMAIL_IN", "RECIBIDO", mensaje);
                        mensajes[mensaje.MessageId] = origen;
                        recibidos++;
                    }
                }
                cliente.Disconnect(true);
            }
            return recibidos;
        }
    }
}
