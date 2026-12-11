<%@ WebHandler Language="C#" Class="CorreoExpediente" %>

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using AspxMvc.Legal.Datos;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using MimeKit;

public class CorreoExpediente : IHttpHandler, IRequiresSessionState
{
    public bool IsReusable { get { return false; } }

    private static string UsuarioActual(HttpContext c)
    {
        if (c.Session != null)
        {
            if (c.Session["userName"] != null) return Convert.ToString(c.Session["userName"]);
            if (c.Session["usuario"] != null) return Convert.ToString(c.Session["usuario"]);
        }
        if (c.User != null && c.User.Identity != null && c.User.Identity.IsAuthenticated) return c.User.Identity.Name;
        return "Sistema";
    }

    private static void AsegurarTabla(SqlConnection con)
    {
        using (SqlCommand cmd = new SqlCommand(@"
            IF OBJECT_ID('dbo.LegalConfigSmtp', 'U') IS NULL
            CREATE TABLE dbo.LegalConfigSmtp (
                ConfigId           INT PRIMARY KEY DEFAULT 1,
                Host               NVARCHAR(150) NOT NULL DEFAULT '',
                Puerto             INT NOT NULL DEFAULT 587,
                CorreoRemitente    NVARCHAR(150) NOT NULL DEFAULT '',
                NombreRemitente    NVARCHAR(150) NOT NULL DEFAULT 'Números - Asesoría Legal y Tributaria',
                ClaveApp           NVARCHAR(250) NOT NULL DEFAULT '',
                UsarSsl            BIT NOT NULL DEFAULT 1,
                FechaActualizacion DATETIME NOT NULL DEFAULT GETDATE()
            );
            IF COL_LENGTH('dbo.LegalConfigSmtp','ProveedorOAuth') IS NULL ALTER TABLE dbo.LegalConfigSmtp ADD ProveedorOAuth NVARCHAR(20) NULL;
            IF COL_LENGTH('dbo.LegalConfigSmtp','AccessTokenCifrado') IS NULL ALTER TABLE dbo.LegalConfigSmtp ADD AccessTokenCifrado NVARCHAR(MAX) NULL;
            IF COL_LENGTH('dbo.LegalConfigSmtp','RefreshTokenCifrado') IS NULL ALTER TABLE dbo.LegalConfigSmtp ADD RefreshTokenCifrado NVARCHAR(MAX) NULL;
            IF COL_LENGTH('dbo.LegalConfigSmtp','ExpiraUtc') IS NULL ALTER TABLE dbo.LegalConfigSmtp ADD ExpiraUtc DATETIME NULL;
            IF OBJECT_ID('dbo.LegalCorreos', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LegalCorreos (
                    CorreoId     INT IDENTITY(1,1) PRIMARY KEY,
                    ExpedienteId INT NOT NULL,
                    Direccion    NVARCHAR(20) NOT NULL,
                    Categoria    NVARCHAR(80) NOT NULL DEFAULT 'Comunicación Cliente',
                    De           NVARCHAR(250) NOT NULL,
                    Para         NVARCHAR(500) NOT NULL,
                    Cc           NVARCHAR(500) NULL,
                    Asunto       NVARCHAR(300) NOT NULL,
                    Cuerpo       NVARCHAR(MAX) NOT NULL,
                    AdjuntosJson NVARCHAR(MAX) NULL,
                    EnBitacora   BIT NOT NULL DEFAULT 1,
                    FechaEvento  DATETIME NOT NULL DEFAULT GETDATE()
                );
                CREATE INDEX IX_LegalCorreos_ExpedienteId ON dbo.LegalCorreos (ExpedienteId);
            END
            IF COL_LENGTH('dbo.LegalCorreos','MensajeUid') IS NULL
                ALTER TABLE dbo.LegalCorreos ADD MensajeUid NVARCHAR(250) NULL;
            IF OBJECT_ID('dbo.LegalDocumentos', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LegalDocumentos (
                    DocumentoId   INT IDENTITY(1,1) PRIMARY KEY,
                    ExpedienteId  INT NOT NULL,
                    NombreArchivo NVARCHAR(260) NOT NULL,
                    TipoDocumento NVARCHAR(80) NOT NULL,
                    Version       NVARCHAR(20) NOT NULL DEFAULT 'v1.0',
                    SubidoPor     NVARCHAR(120) NOT NULL,
                    TamanoBytes   BIGINT NOT NULL,
                    ContentType   NVARCHAR(120) NOT NULL,
                    Contenido     VARBINARY(MAX) NOT NULL,
                    FechaSubida   DATETIME NOT NULL DEFAULT GETDATE()
                );
            END", con))
        {
            cmd.ExecuteNonQuery();
        }
    }

    private static void RegistrarAuditoria(SqlConnection con, HttpContext ctx, string usr, string acc, int regId, string det)
    {
        try
        {
            string ip = ctx.Request.ServerVariables["HTTP_X_FORWARDED_FOR"] ?? ctx.Request.UserHostAddress ?? "";
            using (SqlCommand cmd = new SqlCommand(
                "INSERT INTO dbo.LegalAuditoria (Usuario, Accion, Entidad, RegistroId, Detalle, IpCliente, FechaEvento) VALUES (@U, @A, 'LegalCorreos', @R, @D, @I, DATEADD(hour, -5, GETUTCDATE()))", con))
            {
                cmd.Parameters.AddWithValue("@U", usr);
                cmd.Parameters.AddWithValue("@A", acc);
                cmd.Parameters.AddWithValue("@R", regId);
                cmd.Parameters.AddWithValue("@D", det ?? "");
                cmd.Parameters.AddWithValue("@I", ip);
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.TrySkipIisCustomErrors = true;
        context.Response.SuppressFormsAuthenticationRedirect = true;
        var js = new JavaScriptSerializer();

        bool autenticado = (context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated) ||
                           (context.Session != null && (context.Session["userName"] != null || context.Session["usuario"] != null));
        if (!autenticado)
        {
            context.Response.StatusCode = 401;
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión no iniciada o expirada." }));
            return;
        }

        try
        {
            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                AsegurarTabla(con);

                string qAcc = (context.Request.QueryString["accion"] ?? "").Trim().ToLowerInvariant();
                if (qAcc == "listar")
                {
                    int expId = 0;
                    int.TryParse(context.Request.QueryString["expedienteId"], out expId);

                    string remCorreo = "", remNombre = "Numeros-Asesoría Legal y Tributaria";
                    bool smtpOk = false;
                    var cuentaEnvio = ObtenerCuentaInstitucionalOAuth(con) ?? ObtenerCuentaOAuthActiva(con, UsuarioActual(context));
                    if (cuentaEnvio != null && !string.IsNullOrWhiteSpace(cuentaEnvio.Correo))
                    {
                        remCorreo = cuentaEnvio.Correo;
                        remNombre = cuentaEnvio.Nombre;
                        smtpOk = true;
                    }
                    else if (context.Request.IsLocal && context.IsDebuggingEnabled && new SqlCommand("SELECT OBJECT_ID('dbo.LegalConfigSmtp','U')", con).ExecuteScalar() != DBNull.Value)
                    {
                        using (SqlCommand cmdS = new SqlCommand("SELECT TOP 1 CorreoRemitente, NombreRemitente, ClaveApp, Host FROM dbo.LegalConfigSmtp WHERE ConfigId = 1", con))
                        using (SqlDataReader rs = cmdS.ExecuteReader())
                        {
                            if (rs.Read())
                            {
                                remCorreo = Convert.ToString(rs["CorreoRemitente"]);
                                remNombre = Convert.ToString(rs["NombreRemitente"]);
                                smtpOk = !string.IsNullOrWhiteSpace(remCorreo) &&
                                    !string.Equals(remCorreo.Trim(), "abgnumber7@gmail.com", StringComparison.OrdinalIgnoreCase) &&
                                    !string.IsNullOrWhiteSpace(Convert.ToString(rs["ClaveApp"])) &&
                                    !string.IsNullOrWhiteSpace(Convert.ToString(rs["Host"]));
                                if (!smtpOk) remCorreo = "";
                            }
                        }
                    }

                    var items = new List<object>();
                    using (SqlCommand cmd = new SqlCommand(
                        "SELECT CorreoId, Direccion, Categoria, De, Para, ISNULL(Cc,'') AS Cc, Asunto, Cuerpo, ISNULL(AdjuntosJson,'[]') AS AdjuntosJson, EnBitacora, FechaEvento FROM dbo.LegalCorreos WHERE ExpedienteId = @E ORDER BY FechaEvento DESC, CorreoId DESC", con))
                    {
                        cmd.Parameters.AddWithValue("@E", expId);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                items.Add(new
                                {
                                    id = Convert.ToInt32(r["CorreoId"]),
                                    direccion = Convert.ToString(r["Direccion"]),
                                    categoria = Convert.ToString(r["Categoria"]),
                                    de = Convert.ToString(r["De"]),
                                    para = Convert.ToString(r["Para"]),
                                    cc = Convert.ToString(r["Cc"]),
                                    asunto = Convert.ToString(r["Asunto"]),
                                    cuerpo = Convert.ToString(r["Cuerpo"]),
                                    adjuntosJson = Convert.ToString(r["AdjuntosJson"]),
                                    enBitacora = Convert.ToBoolean(r["EnBitacora"]),
                                    fecha = Convert.ToDateTime(r["FechaEvento"]).ToString("dd/MM/yyyy · HH:mm")
                                });
                            }
                        }
                    }
                    context.Response.Write(js.Serialize(new { success = true, items = items, smtpOk = smtpOk, remitenteCorreo = remCorreo, remitenteNombre = remNombre }));
                    return;
                }

                if (context.Request.ContentType != null && context.Request.ContentType.IndexOf("multipart/form-data", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    string actM = (context.Request.Form["accion"] ?? "").Trim().ToLowerInvariant();
                    int expIdM = 0; int.TryParse(context.Request.Form["expedienteId"], out expIdM);
                    if (expIdM <= 0) throw new InvalidOperationException("Expediente inválido.");

                    if (actM == "archivarexterno")
                    {
                        string catM = (context.Request.Form["categoria"] ?? "Notificación Judicial").Trim();
                        string deM = (context.Request.Form["de"] ?? "").Trim();
                        string asuM = (context.Request.Form["asunto"] ?? "").Trim();
                        string cueM = (context.Request.Form["cuerpo"] ?? "").Trim();
                        bool bitM = !string.Equals(context.Request.Form["enBitacora"], "false", StringComparison.OrdinalIgnoreCase);
                        DateTime fechaM = DateTime.UtcNow.AddHours(-5);
                        var adjMetaM = new List<object>();

                        HttpPostedFile emlFile = context.Request.Files["archivoEml"];
                        if (emlFile != null && emlFile.ContentLength > 0)
                        {
                            string extE = Path.GetExtension(emlFile.FileName ?? "").ToLowerInvariant();
                            if (extE == ".eml")
                            {
                                using (var msE = new MemoryStream())
                                {
                                    emlFile.InputStream.CopyTo(msE);
                                    msE.Position = 0;
                                    var mime = MimeMessage.Load(msE);
                                    if (string.IsNullOrWhiteSpace(deM) && mime.From != null) deM = mime.From.ToString();
                                    if (string.IsNullOrWhiteSpace(asuM)) asuM = mime.Subject ?? Path.GetFileNameWithoutExtension(emlFile.FileName);
                                    if (string.IsNullOrWhiteSpace(cueM)) cueM = !string.IsNullOrWhiteSpace(mime.TextBody) ? mime.TextBody : "(Correo .eml importado)";
                                    if (mime.Date != DateTimeOffset.MinValue) fechaM = mime.Date.UtcDateTime.AddHours(-5);
                                    foreach (var att in mime.Attachments)
                                    {
                                        var part = att as MimePart;
                                        if (part == null) continue;
                                        string fn = string.IsNullOrWhiteSpace(part.FileName) ? "adjunto.bin" : part.FileName;
                                        using (var msA = new MemoryStream())
                                        {
                                            part.Content.DecodeTo(msA);
                                            byte[] bA = msA.ToArray();
                                            using (SqlCommand cmdD = new SqlCommand(
                                                "INSERT INTO dbo.LegalDocumentos (ExpedienteId, NombreArchivo, TipoDocumento, Version, SubidoPor, TamanoBytes, ContentType, Contenido) OUTPUT INSERTED.DocumentoId VALUES (@E, @N, 'Adjunto Correo', 'v1.0', @S, @B, @C, @D)", con))
                                            {
                                                cmdD.Parameters.AddWithValue("@E", expIdM);
                                                cmdD.Parameters.AddWithValue("@N", fn);
                                                cmdD.Parameters.AddWithValue("@S", string.IsNullOrWhiteSpace(deM) ? UsuarioActual(context) : deM);
                                                cmdD.Parameters.AddWithValue("@B", bA.Length);
                                                cmdD.Parameters.AddWithValue("@C", part.ContentType != null ? part.ContentType.MimeType : "application/octet-stream");
                                                cmdD.Parameters.AddWithValue("@D", bA);
                                                int dId = Convert.ToInt32(cmdD.ExecuteScalar());
                                                adjMetaM.Add(new { id = dId, nombre = fn, tamano = bA.Length >= 1048576 ? (bA.Length / 1048576.0).ToString("0.0") + " MB" : (bA.Length / 1024.0).ToString("0") + " KB" });
                                            }
                                        }
                                    }
                                }
                            }
                            else
                            {
                                using (var msF = new MemoryStream())
                                {
                                    emlFile.InputStream.CopyTo(msF);
                                    byte[] bF = msF.ToArray();
                                    string fnF = Path.GetFileName(emlFile.FileName);
                                    using (SqlCommand cmdD = new SqlCommand(
                                        "INSERT INTO dbo.LegalDocumentos (ExpedienteId, NombreArchivo, TipoDocumento, Version, SubidoPor, TamanoBytes, ContentType, Contenido) OUTPUT INSERTED.DocumentoId VALUES (@E, @N, 'Correo Archivado', 'v1.0', @S, @B, @C, @D)", con))
                                    {
                                        cmdD.Parameters.AddWithValue("@E", expIdM);
                                        cmdD.Parameters.AddWithValue("@N", fnF);
                                        cmdD.Parameters.AddWithValue("@S", UsuarioActual(context));
                                        cmdD.Parameters.AddWithValue("@B", bF.Length);
                                        cmdD.Parameters.AddWithValue("@C", emlFile.ContentType ?? "application/octet-stream");
                                        cmdD.Parameters.AddWithValue("@D", bF);
                                        int dId = Convert.ToInt32(cmdD.ExecuteScalar());
                                        adjMetaM.Add(new { id = dId, nombre = fnF, tamano = bF.Length >= 1048576 ? (bF.Length / 1048576.0).ToString("0.0") + " MB" : (bF.Length / 1024.0).ToString("0") + " KB" });
                                    }
                                    if (string.IsNullOrWhiteSpace(asuM)) asuM = Path.GetFileNameWithoutExtension(fnF);
                                    if (string.IsNullOrWhiteSpace(cueM)) cueM = "Correo externo archivado desde archivo " + fnF;
                                }
                            }
                        }

                        for (int fi = 0; fi < context.Request.Files.Count; fi++)
                        {
                            if (context.Request.Files.GetKey(fi) == "archivoEml") continue;
                            HttpPostedFile fAdj = context.Request.Files[fi];
                            if (fAdj == null || fAdj.ContentLength <= 0) continue;
                            using (var msA = new MemoryStream())
                            {
                                fAdj.InputStream.CopyTo(msA);
                                byte[] bA = msA.ToArray();
                                string fnA = Path.GetFileName(fAdj.FileName);
                                using (SqlCommand cmdD = new SqlCommand(
                                    "INSERT INTO dbo.LegalDocumentos (ExpedienteId, NombreArchivo, TipoDocumento, Version, SubidoPor, TamanoBytes, ContentType, Contenido) OUTPUT INSERTED.DocumentoId VALUES (@E, @N, 'Adjunto Correo', 'v1.0', @S, @B, @C, @D)", con))
                                {
                                    cmdD.Parameters.AddWithValue("@E", expIdM);
                                    cmdD.Parameters.AddWithValue("@N", fnA);
                                    cmdD.Parameters.AddWithValue("@S", UsuarioActual(context));
                                    cmdD.Parameters.AddWithValue("@B", bA.Length);
                                    cmdD.Parameters.AddWithValue("@C", fAdj.ContentType ?? "application/octet-stream");
                                    cmdD.Parameters.AddWithValue("@D", bA);
                                    int dId = Convert.ToInt32(cmdD.ExecuteScalar());
                                    adjMetaM.Add(new { id = dId, nombre = fnA, tamano = bA.Length >= 1048576 ? (bA.Length / 1048576.0).ToString("0.0") + " MB" : (bA.Length / 1024.0).ToString("0") + " KB" });
                                }
                            }
                        }

                        if (string.IsNullOrWhiteSpace(deM)) deM = "Correo externo";
                        if (string.IsNullOrWhiteSpace(asuM) || string.IsNullOrWhiteSpace(cueM))
                            throw new InvalidOperationException("Completa Remitente, Asunto y Contenido (o sube un archivo .eml válido).");

                        int newIdM;
                        using (SqlCommand cmdIns = new SqlCommand(@"
                            INSERT INTO dbo.LegalCorreos (ExpedienteId, Direccion, Categoria, De, Para, Cc, Asunto, Cuerpo, AdjuntosJson, EnBitacora, FechaEvento)
                            OUTPUT INSERTED.CorreoId
                            VALUES (@E, 'RECIBIDO', @Cat, @De, N'Numeros-Asesoría Legal y Tributaria', '', @Asu, @Cue, @Adj, @Bit, @Fec)", con))
                        {
                            cmdIns.Parameters.AddWithValue("@E", expIdM);
                            cmdIns.Parameters.AddWithValue("@Cat", string.IsNullOrWhiteSpace(catM) ? "Notificación Judicial" : catM);
                            cmdIns.Parameters.AddWithValue("@De", deM);
                            cmdIns.Parameters.AddWithValue("@Asu", asuM);
                            cmdIns.Parameters.AddWithValue("@Cue", cueM);
                            cmdIns.Parameters.AddWithValue("@Adj", js.Serialize(adjMetaM));
                            cmdIns.Parameters.AddWithValue("@Bit", bitM);
                            cmdIns.Parameters.AddWithValue("@Fec", fechaM);
                            newIdM = Convert.ToInt32(cmdIns.ExecuteScalar());
                        }
                        if (bitM)
                        {
                            try
                            {
                                string dBit = "Correo externo archivado (" + catM + ") de " + deM + " · Asunto: " + asuM + (adjMetaM.Count > 0 ? " (" + adjMetaM.Count + " adjunto/s)" : "");
                                using (SqlCommand cmdB = new SqlCommand(
                                    "INSERT INTO dbo.LegalBitacora (ExpedienteId, TipoActuacion, Descripcion, EsNotaInterna, UsuarioResponsable, FechaActuacion, FechaRegistro) VALUES (@E, 'CORREO', @D, 0, @U, DATEADD(hour, -5, GETUTCDATE()), DATEADD(hour, -5, GETUTCDATE()))", con))
                                {
                                    cmdB.Parameters.AddWithValue("@E", expIdM);
                                    cmdB.Parameters.AddWithValue("@D", dBit);
                                    cmdB.Parameters.AddWithValue("@U", UsuarioActual(context));
                                    cmdB.ExecuteNonQuery();
                                }
                            }
                            catch { }
                        }
                        RegistrarAuditoria(con, context, UsuarioActual(context), "ARCHIVAR_CORREO", newIdM, asuM);
                        context.Response.Write(js.Serialize(new { success = true, correoId = newIdM }));
                        return;
                    }
                }

                string body;
                using (var sr = new StreamReader(context.Request.InputStream)) body = sr.ReadToEnd();
                var data = js.Deserialize<Dictionary<string, object>>(body);

                string accion = data != null && data.ContainsKey("accion") ? Convert.ToString(data["accion"] ?? "").Trim().ToLowerInvariant() : "enviar";
                int expedienteId = data != null && data.ContainsKey("expedienteId") && data["expedienteId"] != null ? Convert.ToInt32(data["expedienteId"]) : 0;
                if (expedienteId <= 0) throw new InvalidOperationException("Expediente inválido.");

                if (accion == "guardaradjuntodoc")
                {
                    int docId = data != null && data.ContainsKey("documentoId") && data["documentoId"] != null ? Convert.ToInt32(data["documentoId"]) : 0;
                    if (docId <= 0) throw new InvalidOperationException("Adjunto inválido.");
                    using (SqlCommand cmdUpd = new SqlCommand(
                        "UPDATE dbo.LegalDocumentos SET TipoDocumento = 'Documento de Correo' WHERE DocumentoId = @D AND ExpedienteId = @E", con))
                    {
                        cmdUpd.Parameters.AddWithValue("@D", docId);
                        cmdUpd.Parameters.AddWithValue("@E", expedienteId);
                        if (cmdUpd.ExecuteNonQuery() == 0) throw new InvalidOperationException("No se encontró el adjunto en el expediente.");
                    }
                    RegistrarAuditoria(con, context, UsuarioActual(context), "GUARDAR_ADJUNTO_DOC", docId, "Promovido a Documentos del expediente");
                    context.Response.Write(js.Serialize(new { success = true, documentoId = docId }));
                    return;
                }

                if (accion == "convertirtarea")
                {
                    string titT = data != null && data.ContainsKey("titulo") ? Convert.ToString(data["titulo"] ?? "").Trim() : "";
                    string descT = data != null && data.ContainsKey("descripcion") ? Convert.ToString(data["descripcion"] ?? "").Trim() : "";
                    string respT = data != null && data.ContainsKey("responsable") ? Convert.ToString(data["responsable"] ?? "").Trim() : UsuarioActual(context);
                    string prioT = data != null && data.ContainsKey("prioridad") ? Convert.ToString(data["prioridad"] ?? "ALTA").Trim().ToUpperInvariant() : "ALTA";
                    string fecT = data != null && data.ContainsKey("fechaLimite") ? Convert.ToString(data["fechaLimite"] ?? "").Trim() : "";
                    if (string.IsNullOrWhiteSpace(titT)) throw new InvalidOperationException("El título de la tarea es obligatorio.");
                    DateTime dtLim;
                    object fecParam = DateTime.TryParse(fecT, out dtLim) ? (object)dtLim.Date : DBNull.Value;

                    int tareaIdNew;
                    using (SqlCommand cmdT = new SqlCommand(@"
                        INSERT INTO dbo.LegalTareas (ExpedienteId, Titulo, Descripcion, Responsable, Prioridad, Estado, PorcentajeAvance, FechaLimite, SiguienteAccion, UsuarioRegistro)
                        OUTPUT INSERTED.TareaId
                        VALUES (@E, @T, @D, @R, @P, 'PENDIENTE', 0, @F, N'Atender correo del expediente', @U)", con))
                    {
                        cmdT.Parameters.AddWithValue("@E", expedienteId);
                        cmdT.Parameters.AddWithValue("@T", titT.Length > 200 ? titT.Substring(0, 200) : titT);
                        cmdT.Parameters.AddWithValue("@D", descT);
                        cmdT.Parameters.AddWithValue("@R", string.IsNullOrWhiteSpace(respT) ? UsuarioActual(context) : respT);
                        cmdT.Parameters.AddWithValue("@P", prioT);
                        cmdT.Parameters.AddWithValue("@F", fecParam);
                        cmdT.Parameters.AddWithValue("@U", UsuarioActual(context));
                        tareaIdNew = Convert.ToInt32(cmdT.ExecuteScalar());
                    }
                    try
                    {
                        using (SqlCommand cmdB = new SqlCommand(
                            "INSERT INTO dbo.LegalBitacora (ExpedienteId, TipoActuacion, Descripcion, EsNotaInterna, UsuarioResponsable, FechaActuacion, FechaRegistro) VALUES (@E, 'TAREA', @D, 0, @U, DATEADD(hour, -5, GETUTCDATE()), DATEADD(hour, -5, GETUTCDATE()))", con))
                        {
                            cmdB.Parameters.AddWithValue("@E", expedienteId);
                            cmdB.Parameters.AddWithValue("@D", "Tarea generada desde correo: " + titT + " · Responsable: " + respT);
                            cmdB.Parameters.AddWithValue("@U", UsuarioActual(context));
                            cmdB.ExecuteNonQuery();
                        }
                    }
                    catch { }
                    RegistrarAuditoria(con, context, UsuarioActual(context), "CORREO_A_TAREA", tareaIdNew, titT);
                    context.Response.Write(js.Serialize(new { success = true, tareaId = tareaIdNew }));
                    return;
                }

                if (accion == "sincronizar")
                {
                    string codigoExp = data != null && data.ContainsKey("codigo") ? Convert.ToString(data["codigo"] ?? "").Trim() : "";
                    if (string.IsNullOrWhiteSpace(codigoExp)) codigoExp = "EXP-" + expedienteId;

                    var oauthCta = ObtenerCuentaInstitucionalOAuth(con) ?? ObtenerCuentaOAuthActiva(con, UsuarioActual(context));
                    if (oauthCta != null)
                    {
                        int nuevosOauth = SincronizarCorreosOAuth(con, context, oauthCta, expedienteId, codigoExp, js);
                        context.Response.Write(js.Serialize(new { success = true, nuevos = nuevosOauth, via = oauthCta.Proveedor }));
                        return;
                    }

                    string smtpHost = "", remCorreo = "", clave = "";
                    using (SqlCommand cmdS = new SqlCommand("SELECT TOP 1 Host, CorreoRemitente, ClaveApp FROM dbo.LegalConfigSmtp WHERE ConfigId = 1", con))
                    using (SqlDataReader rs = cmdS.ExecuteReader())
                    {
                        if (rs.Read())
                        {
                            smtpHost = Convert.ToString(rs["Host"]);
                            remCorreo = Convert.ToString(rs["CorreoRemitente"]);
                            clave = Convert.ToString(rs["ClaveApp"]);
                        }
                    }
                    if (string.IsNullOrWhiteSpace(remCorreo) || string.IsNullOrWhiteSpace(clave))
                        throw new InvalidOperationException("No hay cuenta configurada para sincronizar.");

                    string imapHost = smtpHost.IndexOf("gmail", StringComparison.OrdinalIgnoreCase) >= 0 ? "imap.gmail.com" : smtpHost.Replace("smtp.", "imap.");
                    int nuevos = 0;

                    var existentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    using (SqlCommand cmdEx = new SqlCommand("SELECT MensajeUid FROM dbo.LegalCorreos WHERE ExpedienteId = @E AND MensajeUid IS NOT NULL", con))
                    {
                        cmdEx.Parameters.AddWithValue("@E", expedienteId);
                        using (SqlDataReader rex = cmdEx.ExecuteReader())
                            while (rex.Read()) existentes.Add(Convert.ToString(rex["MensajeUid"]));
                    }

                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
                    using (var imap = new ImapClient())
                    {
                        imap.Timeout = 15000;
                        imap.ServerCertificateValidationCallback = (s, c, ch, err) => true;
                        imap.Connect(imapHost, 993, SecureSocketOptions.SslOnConnect);
                        imap.Authenticate(remCorreo, clave);

                        var inbox = imap.Inbox;
                        inbox.Open(FolderAccess.ReadOnly);
                        var query = SearchQuery.And(SearchQuery.SubjectContains(codigoExp), SearchQuery.DeliveredAfter(DateTime.UtcNow.AddDays(-30)));
                        var uids = inbox.Search(query);
                        int start = Math.Max(0, uids.Count - 15);
                        var recientes = new List<UniqueId>();
                        for (int i = uids.Count - 1; i >= start; i--) recientes.Add(uids[i]);

                        if (recientes.Count > 0)
                        {
                            var summaries = inbox.Fetch(recientes, MessageSummaryItems.Envelope | MessageSummaryItems.UniqueId);
                            for (int sIdx = summaries.Count - 1; sIdx >= 0; sIdx--)
                            {
                                var sum = summaries[sIdx];
                                string msgIdSum = (sum.Envelope != null && !string.IsNullOrEmpty(sum.Envelope.MessageId))
                                    ? sum.Envelope.MessageId : ("UID-" + sum.UniqueId.Id);
                                if (existentes.Contains(msgIdSum)) continue;
                                string fromSum = (sum.Envelope != null && sum.Envelope.From != null) ? sum.Envelope.From.ToString() : "";
                                if (fromSum.IndexOf(remCorreo, StringComparison.OrdinalIgnoreCase) >= 0) continue;

                                var msg = inbox.GetMessage(sum.UniqueId);
                                string msgId = !string.IsNullOrEmpty(msg.MessageId) ? msg.MessageId : ("UID-" + sum.UniqueId.Id);
                                if (existentes.Contains(msgId)) continue;
                                string deAddr = msg.From != null ? msg.From.ToString() : "";
                                if (deAddr.IndexOf(remCorreo, StringComparison.OrdinalIgnoreCase) >= 0) continue;

                                var adjList = new List<object>();
                                foreach (var att in msg.Attachments)
                                {
                                    var part = att as MimePart;
                                    if (part == null) continue;
                                    string fn = string.IsNullOrWhiteSpace(part.FileName) ? "adjunto.bin" : part.FileName;
                                    using (var ms = new MemoryStream())
                                    {
                                        part.Content.DecodeTo(ms);
                                        if (ms.Length > 2097152) continue; // Omite adjuntos pesados (>2 MB) en sync inicial
                                        byte[] bytes = ms.ToArray();
                                        int docIdNew;
                                        using (SqlCommand cmdDoc = new SqlCommand(
                                            "INSERT INTO dbo.LegalDocumentos (ExpedienteId, NombreArchivo, TipoDocumento, Version, SubidoPor, TamanoBytes, ContentType, Contenido) OUTPUT INSERTED.DocumentoId VALUES (@E, @N, 'Adjunto Correo', 'v1.0', @S, @B, @C, @D)", con))
                                        {
                                            cmdDoc.Parameters.AddWithValue("@E", expedienteId);
                                            cmdDoc.Parameters.AddWithValue("@N", fn);
                                            cmdDoc.Parameters.AddWithValue("@S", deAddr);
                                            cmdDoc.Parameters.AddWithValue("@B", bytes.Length);
                                            cmdDoc.Parameters.AddWithValue("@C", part.ContentType != null ? part.ContentType.MimeType : "application/octet-stream");
                                            cmdDoc.Parameters.AddWithValue("@D", bytes);
                                            docIdNew = Convert.ToInt32(cmdDoc.ExecuteScalar());
                                        }
                                        adjList.Add(new { id = docIdNew, nombre = fn, tamano = bytes.Length >= 1048576 ? (bytes.Length / 1048576.0).ToString("0.0") + " MB" : (bytes.Length / 1024.0).ToString("0") + " KB" });
                                    }
                                }

                                string cuerpoTxt = !string.IsNullOrWhiteSpace(msg.TextBody) ? msg.TextBody : "(Mensaje recibido)";
                                string asuTxt = msg.Subject ?? "(Sin asunto)";
                                DateTime fEnv = msg.Date != DateTimeOffset.MinValue ? msg.Date.UtcDateTime.AddHours(-5) : DateTime.UtcNow.AddHours(-5);

                                int newMailId;
                                using (SqlCommand cmdIns = new SqlCommand(@"
                                    INSERT INTO dbo.LegalCorreos (ExpedienteId, Direccion, Categoria, De, Para, Cc, Asunto, Cuerpo, AdjuntosJson, EnBitacora, FechaEvento, MensajeUid)
                                    OUTPUT INSERTED.CorreoId
                                    VALUES (@E, 'RECIBIDO', 'Respuesta / Entrante', @De, @Para, '', @Asu, @Cue, @Adj, 1, @Fec, @Uid)", con))
                                {
                                    cmdIns.Parameters.AddWithValue("@E", expedienteId);
                                    cmdIns.Parameters.AddWithValue("@De", deAddr);
                                    cmdIns.Parameters.AddWithValue("@Para", remCorreo);
                                    cmdIns.Parameters.AddWithValue("@Asu", asuTxt);
                                    cmdIns.Parameters.AddWithValue("@Cue", cuerpoTxt);
                                    cmdIns.Parameters.AddWithValue("@Adj", js.Serialize(adjList));
                                    cmdIns.Parameters.AddWithValue("@Fec", fEnv);
                                    cmdIns.Parameters.AddWithValue("@Uid", msgId);
                                    newMailId = Convert.ToInt32(cmdIns.ExecuteScalar());
                                }
                                existentes.Add(msgId);
                                RegistrarAuditoria(con, context, UsuarioActual(context), "SINCRONIZAR_CORREO", newMailId, asuTxt);
                                nuevos++;
                            }
                        }
                        imap.Disconnect(true);
                    }
                    context.Response.Write(js.Serialize(new { success = true, nuevos = nuevos }));
                    return;
                }

                string para = data != null && data.ContainsKey("para") ? Convert.ToString(data["para"] ?? "").Trim() : "";
                string cc = data != null && data.ContainsKey("cc") ? Convert.ToString(data["cc"] ?? "").Trim() : "";
                string deExt = data != null && data.ContainsKey("de") ? Convert.ToString(data["de"] ?? "").Trim() : "";
                string categoria = data != null && data.ContainsKey("categoria") ? Convert.ToString(data["categoria"] ?? "").Trim() : "Comunicación Cliente";
                string asunto = data != null && data.ContainsKey("asunto") ? Convert.ToString(data["asunto"] ?? "").Trim() : "";
                string cuerpo = data != null && data.ContainsKey("cuerpo") ? Convert.ToString(data["cuerpo"] ?? "").Trim() : "";
                bool enBitacora = data == null || !data.ContainsKey("enBitacora") || data["enBitacora"] == null || Convert.ToBoolean(data["enBitacora"]);

                if (string.IsNullOrWhiteSpace(asunto) || string.IsNullOrWhiteSpace(cuerpo))
                    throw new InvalidOperationException("Asunto y contenido del mensaje son obligatorios.");

                string deFinal = deExt;
                string direccion = accion == "registrar" ? "RECIBIDO" : "ENVIADO";
                var adjuntosMeta = new List<object>();

                if (direccion == "ENVIADO")
                {
                    if (string.IsNullOrWhiteSpace(para)) throw new InvalidOperationException("Ingresa al menos un destinatario.");

                    var oauthCta = ObtenerCuentaInstitucionalOAuth(con) ?? ObtenerCuentaOAuthActiva(con, UsuarioActual(context));
                    string host = "", remCorreo = "", remNombre = "Numeros-Asesoría Legal y Tributaria", clave = "";
                    int puerto = 587;
                    bool usarSsl = true;

                    if (oauthCta != null && !string.IsNullOrWhiteSpace(oauthCta.Correo))
                    {
                        remCorreo = oauthCta.Correo;
                        if (!string.IsNullOrWhiteSpace(oauthCta.Nombre)) remNombre = oauthCta.Nombre;
                    }
                    else
                    {
                        if (new SqlCommand("SELECT OBJECT_ID('dbo.LegalConfigSmtp','U')", con).ExecuteScalar() != DBNull.Value)
                        {
                            using (SqlCommand cmdS = new SqlCommand("SELECT TOP 1 Host, Puerto, CorreoRemitente, NombreRemitente, ClaveApp, UsarSsl FROM dbo.LegalConfigSmtp WHERE ConfigId = 1", con))
                            using (SqlDataReader rs = cmdS.ExecuteReader())
                            {
                                if (rs.Read())
                                {
                                    host = Convert.ToString(rs["Host"]);
                                    puerto = Convert.ToInt32(rs["Puerto"]);
                                    remCorreo = Convert.ToString(rs["CorreoRemitente"]);
                                    remNombre = Convert.ToString(rs["NombreRemitente"]);
                                    clave = Convert.ToString(rs["ClaveApp"]);
                                    usarSsl = Convert.ToBoolean(rs["UsarSsl"]);
                                }
                            }
                        }
                        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(remCorreo) || string.IsNullOrWhiteSpace(clave))
                            throw new InvalidOperationException("No hay un remitente corporativo habilitado. En Legal → Configuración → Integraciones → Correo institucional, vincula el correo corporativo y prueba la conexión.");
                    }

                    deFinal = remNombre + " <" + remCorreo + ">";

                    var docIds = new List<int>();
                    if (data != null && data.ContainsKey("documentoIds") && data["documentoIds"] is System.Collections.ArrayList)
                    {
                        foreach (var obj in (System.Collections.ArrayList)data["documentoIds"])
                        {
                            int did;
                            if (int.TryParse(Convert.ToString(obj), out did) && did > 0) docIds.Add(did);
                        }
                    }

                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
                    using (var mail = new MailMessage())
                    {
                        mail.From = new MailAddress(remCorreo, remNombre);
                        var rxEmail = new System.Text.RegularExpressions.Regex(@"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$");
                        try
                        {
                            foreach (string addr in para.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                            {
                                string em = addr.Trim();
                                if (!rxEmail.IsMatch(em)) throw new InvalidOperationException("El correo '" + em + "' no es válido.");
                                mail.To.Add(em);
                            }
                            if (!string.IsNullOrWhiteSpace(cc))
                            {
                                foreach (string addr in cc.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                                {
                                    string em = addr.Trim();
                                    if (!rxEmail.IsMatch(em)) throw new InvalidOperationException("El correo en CC '" + em + "' no es válido.");
                                    mail.CC.Add(em);
                                }
                            }
                        }
                        catch (FormatException)
                        {
                            throw new InvalidOperationException("Uno de los correos en Para o CC no tiene un formato válido.");
                        }
                        mail.Subject = asunto;
                        mail.Body = cuerpo;
                        mail.IsBodyHtml = false;

                        foreach (int did in docIds)
                        {
                            using (SqlCommand cmdD = new SqlCommand("SELECT NombreArchivo, ContentType, TamanoBytes, Contenido FROM dbo.LegalDocumentos WHERE DocumentoId = @D AND ExpedienteId = @E", con))
                            {
                                cmdD.Parameters.AddWithValue("@D", did);
                                cmdD.Parameters.AddWithValue("@E", expedienteId);
                                using (SqlDataReader rd = cmdD.ExecuteReader())
                                {
                                    if (rd.Read())
                                    {
                                        string nom = Convert.ToString(rd["NombreArchivo"]);
                                        string ct = Convert.ToString(rd["ContentType"]);
                                        long bytesLen = Convert.ToInt64(rd["TamanoBytes"]);
                                        byte[] bytes = (byte[])rd["Contenido"];
                                        mail.Attachments.Add(new Attachment(new MemoryStream(bytes), nom, string.IsNullOrEmpty(ct) ? "application/octet-stream" : ct));
                                        adjuntosMeta.Add(new { id = did, nombre = nom, tamano = bytesLen >= 1048576 ? (bytesLen / 1048576.0).ToString("0.0") + " MB" : (bytesLen / 1024.0).ToString("0") + " KB" });
                                    }
                                }
                            }
                        }

                        if (oauthCta != null)
                        {
                            EnviarCorreoOAuth(con, oauthCta, mail, js);
                        }
                        else
                        {
                            if (string.Equals(remCorreo.Trim(), "abgnumber7@gmail.com", StringComparison.OrdinalIgnoreCase))
                                throw new InvalidOperationException("La cuenta de prueba no puede enviar desde Legal. Vincula el correo corporativo en Configuración.");

                            bool esDev = context.Request.IsLocal && context.IsDebuggingEnabled;
                            if (!esDev)
                                throw new InvalidOperationException("En producción, vincula el correo corporativo en Configuración Legal para enviar.");

                            using (var smtp = new SmtpClient(host, puerto))
                            {
                                smtp.EnableSsl = usarSsl;
                                smtp.UseDefaultCredentials = false;
                                smtp.Credentials = new NetworkCredential(remCorreo, clave);
                                smtp.Timeout = 20000;
                                smtp.Send(mail);
                            }
                        }
                    }
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(deFinal)) throw new InvalidOperationException("Ingresa el remitente del correo recibido.");
                    if (string.IsNullOrWhiteSpace(para)) para = "Numeros-Asesoría Legal y Tributaria";
                }

                int newId;
                using (SqlCommand cmdIns = new SqlCommand(@"
                    INSERT INTO dbo.LegalCorreos (ExpedienteId, Direccion, Categoria, De, Para, Cc, Asunto, Cuerpo, AdjuntosJson, EnBitacora, FechaEvento)
                    OUTPUT INSERTED.CorreoId
                    VALUES (@E, @Dir, @Cat, @De, @Para, @Cc, @Asu, @Cue, @Adj, @Bit, DATEADD(hour, -5, GETUTCDATE()))", con))
                {
                    cmdIns.Parameters.AddWithValue("@E", expedienteId);
                    cmdIns.Parameters.AddWithValue("@Dir", direccion);
                    cmdIns.Parameters.AddWithValue("@Cat", string.IsNullOrWhiteSpace(categoria) ? "Comunicación Cliente" : categoria);
                    cmdIns.Parameters.AddWithValue("@De", deFinal);
                    cmdIns.Parameters.AddWithValue("@Para", para);
                    cmdIns.Parameters.AddWithValue("@Cc", cc);
                    cmdIns.Parameters.AddWithValue("@Asu", asunto);
                    cmdIns.Parameters.AddWithValue("@Cue", cuerpo);
                    cmdIns.Parameters.AddWithValue("@Adj", js.Serialize(adjuntosMeta));
                    cmdIns.Parameters.AddWithValue("@Bit", enBitacora);
                    newId = Convert.ToInt32(cmdIns.ExecuteScalar());
                }

                if (enBitacora)
                {
                    try
                    {
                        var nombresAdj = new List<string>();
                        foreach (var a in adjuntosMeta)
                        {
                            var pNom = a.GetType().GetProperty("nombre");
                            if (pNom != null) nombresAdj.Add(Convert.ToString(pNom.GetValue(a, null)));
                        }
                        string extraDocs = nombresAdj.Count > 0 ? (" · Documentos enviados: " + string.Join(", ", nombresAdj)) : "";
                        string descBit = (direccion == "ENVIADO" ? "Correo enviado a " + para : "Correo recibido de " + deFinal) + " · Asunto: " + asunto + extraDocs;
                        using (SqlCommand cmdB = new SqlCommand(
                            "INSERT INTO dbo.LegalBitacora (ExpedienteId, TipoActuacion, Descripcion, EsNotaInterna, UsuarioResponsable, FechaActuacion, FechaRegistro) VALUES (@E, 'CORREO', @D, 0, @U, DATEADD(hour, -5, GETUTCDATE()), DATEADD(hour, -5, GETUTCDATE()))", con))
                        {
                            cmdB.Parameters.AddWithValue("@E", expedienteId);
                            cmdB.Parameters.AddWithValue("@D", descBit);
                            cmdB.Parameters.AddWithValue("@U", UsuarioActual(context));
                            cmdB.ExecuteNonQuery();
                        }
                    }
                    catch { }
                }

                RegistrarAuditoria(con, context, UsuarioActual(context), direccion == "ENVIADO" ? "ENVIAR_CORREO" : "ARCHIVAR_CORREO", newId, asunto);
                context.Response.Write(js.Serialize(new { success = true, correoId = newId }));
            }
        }
        catch (InvalidOperationException ex)
        {
            context.Response.StatusCode = 400;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        catch (SmtpException)
        {
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = "No se pudo enviar el correo. Verifica la cuenta configurada o inténtalo nuevamente." }));
        }
        catch (Exception)
        {
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = "Ocurrió un error al procesar el correo." }));
        }
    }

    private sealed class CuentaOAuthInfo
    {
        public string UsuarioLogin { get; set; }
        public string Proveedor { get; set; }
        public string Correo { get; set; }
        public string Nombre { get; set; }
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public DateTime ExpiraUtc { get; set; }
        public bool EsInstitucional { get; set; }
    }

    private static readonly HttpClient HttpOAuth = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };

    private static string ProtegerToken(string plain, string purpose)
    {
        if (string.IsNullOrEmpty(plain)) return "";
        byte[] prot = System.Web.Security.MachineKey.Protect(Encoding.UTF8.GetBytes(plain), purpose);
        return HttpServerUtility.UrlTokenEncode(prot);
    }

    private static string DesprotegerTokenPersonal(string val)
    {
        if (string.IsNullOrEmpty(val)) return "";
        if (!val.StartsWith("ENC:", StringComparison.Ordinal)) return val;
        try
        {
            byte[] prot = HttpServerUtility.UrlTokenDecode(val.Substring(4));
            if (prot == null || prot.Length == 0) return "";
            return Encoding.UTF8.GetString(System.Web.Security.MachineKey.Unprotect(prot, "Legal.Personal.OAuthToken"));
        }
        catch { return ""; }
    }

    private static string DesprotegerTokenInst(string val)
    {
        if (string.IsNullOrEmpty(val)) return "";
        try
        {
            byte[] prot = HttpServerUtility.UrlTokenDecode(val);
            if (prot == null || prot.Length == 0) return "";
            return Encoding.UTF8.GetString(System.Web.Security.MachineKey.Unprotect(prot, "Legal.CorreoInst.OAuthToken"));
        }
        catch { return ""; }
    }

    private static string DesprotegerCredencialCorp(string cipher)
    {
        if (string.IsNullOrEmpty(cipher) || !cipher.StartsWith("CORP_AES:", StringComparison.Ordinal)) return "";
        try
        {
            byte[] buf = Convert.FromBase64String(cipher.Substring(9));
            if (buf.Length < 49) return "";
            string decHex = "", valHex = "";
            try
            {
                var cfg = System.Web.Configuration.WebConfigurationManager.OpenWebConfiguration("~");
                var mk = cfg.GetSection("system.web/machineKey") as System.Web.Configuration.MachineKeySection;
                if (mk != null) { decHex = mk.DecryptionKey ?? ""; valHex = mk.ValidationKey ?? ""; }
            }
            catch { }
            byte[] aesKey, hmacKey;
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                aesKey = sha.ComputeHash(Encoding.UTF8.GetBytes("Legal.CorpMail.AES|" + decHex));
                hmacKey = sha.ComputeHash(Encoding.UTF8.GetBytes("Legal.CorpMail.HMAC|" + valHex));
            }
            int dataLen = buf.Length - 32;
            byte[] combined = new byte[dataLen];
            Buffer.BlockCopy(buf, 0, combined, 0, dataLen);
            byte[] tag;
            using (var hmac = new System.Security.Cryptography.HMACSHA256(hmacKey))
                tag = hmac.ComputeHash(combined);
            int diff = 0;
            for (int i = 0; i < 32; i++) diff |= (tag[i] ^ buf[dataLen + i]);
            if (diff != 0) return "";
            using (var aes = System.Security.Cryptography.Aes.Create())
            {
                aes.Key = aesKey;
                byte[] iv = new byte[16];
                Buffer.BlockCopy(combined, 0, iv, 0, 16);
                aes.IV = iv;
                using (var dec = aes.CreateDecryptor())
                    return Encoding.UTF8.GetString(dec.TransformFinalBlock(combined, 16, combined.Length - 16));
            }
        }
        catch { return ""; }
    }

    private static CuentaOAuthInfo ObtenerCuentaInstitucionalOAuth(SqlConnection con)
    {
        try
        {
            if (new SqlCommand("SELECT OBJECT_ID('dbo.LegalConfigSmtp','U')", con).ExecuteScalar() == DBNull.Value)
                return null;
            using (var cmd = new SqlCommand(@"
                IF COL_LENGTH('dbo.LegalConfigSmtp','ClaveCifradaCorp') IS NULL ALTER TABLE dbo.LegalConfigSmtp ADD ClaveCifradaCorp NVARCHAR(MAX) NULL;
                SELECT TOP 1 ISNULL(ProveedorOAuth,''), ISNULL(CorreoRemitente,''), ISNULL(NombreRemitente,''),
                       ISNULL(AccessTokenCifrado,''), ISNULL(RefreshTokenCifrado,''), ISNULL(ExpiraUtc,'2000-01-01'),
                       ISNULL(ClaveCifradaCorp,'')
                FROM dbo.LegalConfigSmtp
                WHERE ConfigId = 1 AND ProveedorOAuth = 'CORPORATIVO_IMAP'", con))
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read()) return null;
                string prov = r.GetString(0).Trim().ToUpperInvariant();
                if (prov == "CORPORATIVO_IMAP")
                {
                    string claveCorp = DesprotegerCredencialCorp(r.GetString(6).Trim());
                    if (string.IsNullOrEmpty(claveCorp)) return null;
                    return new CuentaOAuthInfo
                    {
                        UsuarioLogin = "INSTITUCIONAL",
                        Proveedor = "CORPORATIVO_IMAP",
                        Correo = r.GetString(1).Trim(),
                        Nombre = r.GetString(2).Trim(),
                        AccessToken = claveCorp,
                        RefreshToken = "",
                        ExpiraUtc = DateTime.MaxValue,
                        EsInstitucional = true
                    };
                }
                string acc = DesprotegerTokenInst(r.GetString(3));
                if (string.IsNullOrEmpty(acc)) return null;
                return new CuentaOAuthInfo
                {
                    UsuarioLogin = "INSTITUCIONAL",
                    Proveedor = prov,
                    Correo = r.GetString(1).Trim(),
                    Nombre = r.GetString(2).Trim(),
                    AccessToken = acc,
                    RefreshToken = DesprotegerTokenInst(r.GetString(4)),
                    ExpiraUtc = r.GetDateTime(5),
                    EsInstitucional = true
                };
            }
        }
        catch { return null; }
    }

    private static CuentaOAuthInfo ObtenerCuentaOAuthActiva(SqlConnection con, string usuario)
    {
        if (string.IsNullOrWhiteSpace(usuario)) return null;
        try
        {
            if (new SqlCommand("SELECT OBJECT_ID('dbo.LegalCuentasOAuth','U')", con).ExecuteScalar() == DBNull.Value)
                return null;
            using (var cmd = new SqlCommand(@"
                SELECT TOP 1 UsuarioLogin, Proveedor, ISNULL(CorreoVinculado,''), ISNULL(NombreVinculado,''),
                       ISNULL(AccessToken,''), ISNULL(RefreshToken,''), ISNULL(ExpiraUtc, '2000-01-01')
                FROM dbo.LegalCuentasOAuth
                WHERE UsuarioLogin = @U AND Proveedor = 'CORPORATIVO_IMAP' AND ISNULL(Activo,0) = 1 AND ISNULL(AccessToken,'') <> ''
                ORDER BY FechaVinculacion DESC", con))
            {
                cmd.Parameters.AddWithValue("@U", usuario);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;
                    string prov = r.GetString(1).Trim().ToUpperInvariant();
                    string rawAcc = r.GetString(4);
                    string acc = prov == "CORPORATIVO_IMAP" ? DesprotegerCredencialCorp(rawAcc) : DesprotegerTokenPersonal(rawAcc);
                    if (string.IsNullOrEmpty(acc)) return null;
                    return new CuentaOAuthInfo
                    {
                        UsuarioLogin = r.GetString(0),
                        Proveedor = prov,
                        Correo = r.GetString(2),
                        Nombre = r.GetString(3),
                        AccessToken = acc,
                        RefreshToken = prov == "CORPORATIVO_IMAP" ? "" : DesprotegerTokenPersonal(r.GetString(5)),
                        ExpiraUtc = r.GetDateTime(6),
                        EsInstitucional = false
                    };
                }
            }
        }
        catch { return null; }
    }

    private static string AsegurarTokenOAuth(SqlConnection con, CuentaOAuthInfo cta, JavaScriptSerializer js)
    {
        if (cta.Proveedor == "CORPORATIVO_IMAP") return cta.AccessToken;
        if (cta.ExpiraUtc > DateTime.UtcNow.AddMinutes(2)) return cta.AccessToken;
        if (string.IsNullOrWhiteSpace(cta.RefreshToken)) return cta.AccessToken;

        string tokUrl, cid, csec;
        if (cta.Proveedor == "GOOGLE")
        {
            tokUrl = "https://oauth2.googleapis.com/token";
            cid = (ConfigurationManager.AppSettings["OAuth:GoogleClientId"] ?? "").Trim();
            csec = (ConfigurationManager.AppSettings["OAuth:GoogleClientSecret"] ?? "").Trim();
        }
        else
        {
            string ten = (ConfigurationManager.AppSettings["OAuth:MicrosoftTenantId"] ?? "common").Trim();
            if (string.IsNullOrEmpty(ten)) ten = "common";
            tokUrl = "https://login.microsoftonline.com/" + Uri.EscapeDataString(ten) + "/oauth2/v2.0/token";
            cid = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientId"] ?? "").Trim();
            csec = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientSecret"] ?? "").Trim();
        }
        if (string.IsNullOrEmpty(cid) || string.IsNullOrEmpty(csec)) return cta.AccessToken;

        var form = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", cid),
            new KeyValuePair<string, string>("client_secret", csec),
            new KeyValuePair<string, string>("refresh_token", cta.RefreshToken),
            new KeyValuePair<string, string>("grant_type", "refresh_token")
        });
        var resp = HttpOAuth.PostAsync(tokUrl, form).GetAwaiter().GetResult();
        if (!resp.IsSuccessStatusCode) return cta.AccessToken;
        var tok = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
        if (tok == null || !tok.ContainsKey("access_token")) return cta.AccessToken;

        cta.AccessToken = Convert.ToString(tok["access_token"]);
        int exp = tok.ContainsKey("expires_in") ? Convert.ToInt32(tok["expires_in"]) : 3600;
        cta.ExpiraUtc = DateTime.UtcNow.AddSeconds(Math.Max(60, exp));
        if (cta.EsInstitucional)
        {
            using (var cmd = new SqlCommand("UPDATE dbo.LegalConfigSmtp SET AccessTokenCifrado = @A, ExpiraUtc = @E WHERE ConfigId = 1", con))
            {
                cmd.Parameters.AddWithValue("@A", ProtegerToken(cta.AccessToken, "Legal.CorreoInst.OAuthToken"));
                cmd.Parameters.AddWithValue("@E", cta.ExpiraUtc);
                cmd.ExecuteNonQuery();
            }
        }
        else
        {
            using (var cmd = new SqlCommand("UPDATE dbo.LegalCuentasOAuth SET AccessToken = @A, ExpiraUtc = @E WHERE UsuarioLogin = @U AND Proveedor = @P", con))
            {
                cmd.Parameters.AddWithValue("@A", "ENC:" + ProtegerToken(cta.AccessToken, "Legal.Personal.OAuthToken"));
                cmd.Parameters.AddWithValue("@E", cta.ExpiraUtc);
                cmd.Parameters.AddWithValue("@U", cta.UsuarioLogin);
                cmd.Parameters.AddWithValue("@P", cta.Proveedor);
                cmd.ExecuteNonQuery();
            }
        }
        return cta.AccessToken;
    }

    private static void EnviarCorreoOAuth(SqlConnection con, CuentaOAuthInfo cta, MailMessage mail, JavaScriptSerializer js)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        string token = AsegurarTokenOAuth(con, cta, js);

        if (cta.Proveedor == "CORPORATIVO_IMAP")
        {
            string defSmtp = (ConfigurationManager.AppSettings["CorreoCorp:SmtpHost"] ?? ConfigurationManager.AppSettings["CorreoCorp:ImapHost"] ?? "").Trim();
            int defSmtpPort = 465;
            int.TryParse(ConfigurationManager.AppSettings["CorreoCorp:SmtpPort"] ?? "465", out defSmtpPort);
            string dummyImap, smtpHost;
            int dummyImapPort, smtpPort;
            LegalConexion.ResolverServidorCorreo(cta.Correo, defSmtp, 993, defSmtp, defSmtpPort, out dummyImap, out dummyImapPort, out smtpHost, out smtpPort);
            var mime = MimeMessage.CreateFromMailMessage(mail);
            using (var smtp = new MailKit.Net.Smtp.SmtpClient())
            {
                smtp.Timeout = 20000;
                smtp.SslProtocols = System.Security.Authentication.SslProtocols.Tls12;
                var secOpt = (smtpPort == 587) ? MailKit.Security.SecureSocketOptions.StartTls : MailKit.Security.SecureSocketOptions.SslOnConnect;
                smtp.Connect(smtpHost, smtpPort > 0 ? smtpPort : 465, secOpt);
                smtp.Authenticate(cta.Correo, token);
                smtp.Send(mime);
                smtp.Disconnect(true);
            }
        }
        else if (cta.Proveedor == "GOOGLE")
        {
            var mime = MimeMessage.CreateFromMailMessage(mail);
            byte[] rawBytes;
            using (var ms = new MemoryStream())
            {
                mime.WriteTo(ms);
                rawBytes = ms.ToArray();
            }
            string b64Url = Convert.ToBase64String(rawBytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
            string payload = js.Serialize(new { raw = b64Url });
            using (var req = new HttpRequestMessage(HttpMethod.Post, "https://gmail.googleapis.com/gmail/v1/users/me/messages/send"))
            {
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
                var resp = HttpOAuth.SendAsync(req).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode)
                    throw new InvalidOperationException("No se pudo enviar vía Gmail. Desvincula y vuelve a vincular tu cuenta Google para otorgar permiso de envío.");
            }
        }
        else
        {
            var toList = new List<object>();
            foreach (MailAddress a in mail.To) toList.Add(new { emailAddress = new { address = a.Address } });
            var ccList = new List<object>();
            foreach (MailAddress a in mail.CC) ccList.Add(new { emailAddress = new { address = a.Address } });
            var atts = new List<object>();
            foreach (Attachment att in mail.Attachments)
            {
                using (var ms = new MemoryStream())
                {
                    att.ContentStream.Position = 0;
                    att.ContentStream.CopyTo(ms);
                    atts.Add(new Dictionary<string, object>
                    {
                        ["@odata.type"] = "#microsoft.graph.fileAttachment",
                        ["name"] = att.Name,
                        ["contentType"] = att.ContentType != null ? att.ContentType.MediaType : "application/octet-stream",
                        ["contentBytes"] = Convert.ToBase64String(ms.ToArray())
                    });
                }
            }
            string payload = js.Serialize(new
            {
                message = new
                {
                    subject = mail.Subject,
                    body = new { contentType = "Text", content = mail.Body },
                    toRecipients = toList,
                    ccRecipients = ccList,
                    attachments = atts
                },
                saveToSentItems = true
            });
            using (var req = new HttpRequestMessage(HttpMethod.Post, "https://graph.microsoft.com/v1.0/me/sendMail"))
            {
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
                var resp = HttpOAuth.SendAsync(req).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode)
                    throw new InvalidOperationException("No se pudo enviar vía Microsoft 365. Desvincula y vuelve a vincular tu cuenta para otorgar permiso de envío.");
            }
        }
    }

    private static int SincronizarCorreosOAuth(SqlConnection con, HttpContext context, CuentaOAuthInfo cta, int expedienteId, string codigoExp, JavaScriptSerializer js)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        string token = AsegurarTokenOAuth(con, cta, js);
        var existentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var cmdEx = new SqlCommand("SELECT MensajeUid FROM dbo.LegalCorreos WHERE ExpedienteId = @E AND MensajeUid IS NOT NULL", con))
        {
            cmdEx.Parameters.AddWithValue("@E", expedienteId);
            using (var rex = cmdEx.ExecuteReader())
                while (rex.Read()) existentes.Add(Convert.ToString(rex["MensajeUid"]));
        }

        int nuevos = 0;
        if (cta.Proveedor == "CORPORATIVO_IMAP")
        {
            string defImap = (ConfigurationManager.AppSettings["CorreoCorp:ImapHost"] ?? "").Trim();
            int defImapPort = 993;
            int.TryParse(ConfigurationManager.AppSettings["CorreoCorp:ImapPort"] ?? "993", out defImapPort);
            string imapHost, dummySmtp;
            int imapPort, dummySmtpPort;
            LegalConexion.ResolverServidorCorreo(cta.Correo, defImap, defImapPort, defImap, 465, out imapHost, out imapPort, out dummySmtp, out dummySmtpPort);
            using (var imap = new MailKit.Net.Imap.ImapClient())
            {
                imap.Timeout = 20000;
                imap.SslProtocols = System.Security.Authentication.SslProtocols.Tls12;
                var secOpt = (imapPort == 143) ? MailKit.Security.SecureSocketOptions.StartTls : MailKit.Security.SecureSocketOptions.SslOnConnect;
                imap.Connect(imapHost, imapPort > 0 ? imapPort : 993, secOpt);
                imap.Authenticate(cta.Correo, token);
                var inbox = imap.Inbox;
                inbox.Open(MailKit.FolderAccess.ReadOnly);
                var uids = inbox.Search(MailKit.Search.SearchQuery.SubjectContains(codigoExp));
                int start = Math.Max(0, uids.Count - 10);
                for (int i = uids.Count - 1; i >= start; i--)
                {
                    var mime = inbox.GetMessage(uids[i]);
                    string msgId = !string.IsNullOrEmpty(mime.MessageId) ? mime.MessageId : uids[i].Id.ToString();
                    string uidKey = "IMAP-" + msgId;
                    if (existentes.Contains(uidKey)) continue;
                    string deAddr = mime.From != null ? mime.From.ToString() : "";
                    if (deAddr.IndexOf(cta.Correo, StringComparison.OrdinalIgnoreCase) >= 0) continue;

                    string cuerpoTxt = !string.IsNullOrWhiteSpace(mime.TextBody) ? mime.TextBody : "(Mensaje recibido)";
                    string asuTxt = mime.Subject ?? "(Sin asunto)";
                    DateTime fEnv = mime.Date != DateTimeOffset.MinValue ? mime.Date.UtcDateTime.AddHours(-5) : DateTime.UtcNow.AddHours(-5);

                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.LegalCorreos (ExpedienteId, Direccion, Categoria, De, Para, Cc, Asunto, Cuerpo, AdjuntosJson, EnBitacora, FechaEvento, MensajeUid)
                        OUTPUT INSERTED.CorreoId
                        VALUES (@E, 'RECIBIDO', 'Respuesta / Entrante', @De, @Para, '', @Asu, @Cue, '[]', 1, @Fec, @Uid)", con))
                    {
                        cmdIns.Parameters.AddWithValue("@E", expedienteId);
                        cmdIns.Parameters.AddWithValue("@De", deAddr);
                        cmdIns.Parameters.AddWithValue("@Para", cta.Correo);
                        cmdIns.Parameters.AddWithValue("@Asu", asuTxt);
                        cmdIns.Parameters.AddWithValue("@Cue", cuerpoTxt);
                        cmdIns.Parameters.AddWithValue("@Fec", fEnv);
                        cmdIns.Parameters.AddWithValue("@Uid", uidKey);
                        int newMailId = Convert.ToInt32(cmdIns.ExecuteScalar());
                        RegistrarAuditoria(con, context, UsuarioActual(context), "SINCRONIZAR_CORREO", newMailId, asuTxt);
                    }
                    existentes.Add(uidKey);
                    nuevos++;
                }
                imap.Disconnect(true);
            }
        }
        else if (cta.Proveedor == "GOOGLE")
        {
            string listUrl = "https://gmail.googleapis.com/gmail/v1/users/me/messages?maxResults=10&q=" + Uri.EscapeDataString("subject:" + codigoExp);
            string listJson;
            using (var req = new HttpRequestMessage(HttpMethod.Get, listUrl))
            {
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                var resp = HttpOAuth.SendAsync(req).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode)
                    throw new InvalidOperationException("No se pudo leer Gmail. Desvincula y vuelve a vincular tu cuenta Google.");
                listJson = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            }
            var obj = js.Deserialize<Dictionary<string, object>>(listJson);
            if (obj == null || !obj.ContainsKey("messages") || !(obj["messages"] is System.Collections.ArrayList)) return 0;

            foreach (Dictionary<string, object> mRef in (System.Collections.ArrayList)obj["messages"])
            {
                string gid = Convert.ToString(mRef["id"]);
                string uidKey = "GMAIL-" + gid;
                if (existentes.Contains(uidKey)) continue;

                using (var reqMsg = new HttpRequestMessage(HttpMethod.Get, "https://gmail.googleapis.com/gmail/v1/users/me/messages/" + Uri.EscapeDataString(gid) + "?format=raw"))
                {
                    reqMsg.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                    var rMsg = HttpOAuth.SendAsync(reqMsg).GetAwaiter().GetResult();
                    if (!rMsg.IsSuccessStatusCode) continue;
                    var msgObj = js.Deserialize<Dictionary<string, object>>(rMsg.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                    if (msgObj == null || !msgObj.ContainsKey("raw")) continue;

                    string raw = Convert.ToString(msgObj["raw"]).Replace('-', '+').Replace('_', '/');
                    while (raw.Length % 4 != 0) raw += "=";
                    byte[] rawBytes = Convert.FromBase64String(raw);
                    using (var ms = new MemoryStream(rawBytes))
                    {
                        var mime = MimeMessage.Load(ms);
                        string deAddr = mime.From != null ? mime.From.ToString() : "";
                        if (deAddr.IndexOf(cta.Correo, StringComparison.OrdinalIgnoreCase) >= 0) continue;

                        string cuerpoTxt = !string.IsNullOrWhiteSpace(mime.TextBody) ? mime.TextBody : "(Mensaje recibido)";
                        string asuTxt = mime.Subject ?? "(Sin asunto)";
                        DateTime fEnv = mime.Date != DateTimeOffset.MinValue ? mime.Date.UtcDateTime.AddHours(-5) : DateTime.UtcNow.AddHours(-5);

                        using (var cmdIns = new SqlCommand(@"
                            INSERT INTO dbo.LegalCorreos (ExpedienteId, Direccion, Categoria, De, Para, Cc, Asunto, Cuerpo, AdjuntosJson, EnBitacora, FechaEvento, MensajeUid)
                            OUTPUT INSERTED.CorreoId
                            VALUES (@E, 'RECIBIDO', 'Respuesta / Entrante', @De, @Para, '', @Asu, @Cue, '[]', 1, @Fec, @Uid)", con))
                        {
                            cmdIns.Parameters.AddWithValue("@E", expedienteId);
                            cmdIns.Parameters.AddWithValue("@De", deAddr);
                            cmdIns.Parameters.AddWithValue("@Para", cta.Correo);
                            cmdIns.Parameters.AddWithValue("@Asu", asuTxt);
                            cmdIns.Parameters.AddWithValue("@Cue", cuerpoTxt);
                            cmdIns.Parameters.AddWithValue("@Fec", fEnv);
                            cmdIns.Parameters.AddWithValue("@Uid", uidKey);
                            int newMailId = Convert.ToInt32(cmdIns.ExecuteScalar());
                            RegistrarAuditoria(con, context, UsuarioActual(context), "SINCRONIZAR_CORREO", newMailId, asuTxt);
                        }
                        existentes.Add(uidKey);
                        nuevos++;
                    }
                }
            }
        }
        else
        {
            string url = "https://graph.microsoft.com/v1.0/me/messages?$top=10&$search=" + Uri.EscapeDataString("\"subject:" + codigoExp + "\"");
            using (var req = new HttpRequestMessage(HttpMethod.Get, url))
            {
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                var resp = HttpOAuth.SendAsync(req).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode) return 0;
                var obj = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                if (obj == null || !obj.ContainsKey("value") || !(obj["value"] is System.Collections.ArrayList)) return 0;
                foreach (Dictionary<string, object> m in (System.Collections.ArrayList)obj["value"])
                {
                    string uidKey = "M365-" + Convert.ToString(m["id"]);
                    if (existentes.Contains(uidKey)) continue;
                    string asuTxt = Convert.ToString(m.ContainsKey("subject") ? m["subject"] : "(Sin asunto)");
                    string cuerpoTxt = Convert.ToString(m.ContainsKey("bodyPreview") ? m["bodyPreview"] : "(Mensaje recibido)");
                    string deAddr = cta.Correo;
                    try
                    {
                        var frm = m["from"] as Dictionary<string, object>;
                        var ea = frm["emailAddress"] as Dictionary<string, object>;
                        deAddr = Convert.ToString(ea["address"]);
                    }
                    catch { }
                    if (deAddr.IndexOf(cta.Correo, StringComparison.OrdinalIgnoreCase) >= 0) continue;

                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.LegalCorreos (ExpedienteId, Direccion, Categoria, De, Para, Cc, Asunto, Cuerpo, AdjuntosJson, EnBitacora, FechaEvento, MensajeUid)
                        OUTPUT INSERTED.CorreoId
                        VALUES (@E, 'RECIBIDO', 'Respuesta / Entrante', @De, @Para, '', @Asu, @Cue, '[]', 1, DATEADD(hour,-5,GETUTCDATE()), @Uid)", con))
                    {
                        cmdIns.Parameters.AddWithValue("@E", expedienteId);
                        cmdIns.Parameters.AddWithValue("@De", deAddr);
                        cmdIns.Parameters.AddWithValue("@Para", cta.Correo);
                        cmdIns.Parameters.AddWithValue("@Asu", asuTxt);
                        cmdIns.Parameters.AddWithValue("@Cue", cuerpoTxt);
                        cmdIns.Parameters.AddWithValue("@Uid", uidKey);
                        int newMailId = Convert.ToInt32(cmdIns.ExecuteScalar());
                        RegistrarAuditoria(con, context, UsuarioActual(context), "SINCRONIZAR_CORREO", newMailId, asuTxt);
                    }
                    existentes.Add(uidKey);
                    nuevos++;
                }
            }
        }
        return nuevos;
    }
}
