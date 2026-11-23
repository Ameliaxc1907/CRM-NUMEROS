<%@ WebHandler Language="C#" Class="DocumentoExpediente" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class DocumentoExpediente : IHttpHandler, IRequiresSessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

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
                CREATE INDEX IX_LegalDocumentos_ExpedienteId ON dbo.LegalDocumentos (ExpedienteId);
            END", con))
        {
            cmd.ExecuteNonQuery();
        }
    }

    private static void RegistrarAuditoria(SqlConnection con, HttpContext ctx, string usr, string acc, int regId, string det)
    {
        try
        {
            string ip = ctx.Request.ServerVariables["HTTP_X_FORWARDED_FOR"];
            if (string.IsNullOrEmpty(ip)) ip = ctx.Request.UserHostAddress ?? "";
            using (SqlCommand cmd = new SqlCommand(
                "INSERT INTO dbo.LegalAuditoria (Usuario, Accion, Entidad, RegistroId, Detalle, IpCliente, FechaEvento) VALUES (@U, @A, 'LegalDocumentos', @R, @D, @I, DATEADD(hour, -5, GETUTCDATE()))", con))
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

    private static string FormatoTamano(long bytes)
    {
        if (bytes >= 1048576) return (bytes / 1048576.0).ToString("0.0") + " MB";
        if (bytes >= 1024) return (bytes / 1024.0).ToString("0") + " KB";
        return bytes + " B";
    }

    public void ProcessRequest(HttpContext context)
    {
        var js = new JavaScriptSerializer();
        bool autenticado = (context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated) ||
                           (context.Session != null && (context.Session["userName"] != null || context.Session["usuario"] != null));
        if (!autenticado)
        {
            context.Response.StatusCode = 401;
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión no iniciada o expirada." }));
            return;
        }

        string accion = (context.Request.QueryString["accion"] ?? "").Trim().ToLowerInvariant();
        if (accion == "descargar")
        {
            int docId = 0;
            int.TryParse(context.Request.QueryString["documentoId"], out docId);
            if (docId <= 0) { context.Response.StatusCode = 400; return; }
            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();
                AsegurarTabla(con);
                using (SqlCommand cmd = new SqlCommand("SELECT NombreArchivo, ContentType, Contenido FROM dbo.LegalDocumentos WHERE DocumentoId = @Id", con))
                {
                    cmd.Parameters.AddWithValue("@Id", docId);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) { context.Response.StatusCode = 404; return; }
                        string nom = Convert.ToString(r["NombreArchivo"]);
                        string ct = Convert.ToString(r["ContentType"]);
                        byte[] bytes = (byte[])r["Contenido"];
                        context.Response.Clear();
                        context.Response.AddHeader("X-Content-Type-Options", "nosniff");
                        context.Response.ContentType = string.IsNullOrEmpty(ct) ? "application/octet-stream" : ct;
                        context.Response.AddHeader("Content-Disposition", "attachment; filename=\"" + nom.Replace("\"", "") + "\"");
                        context.Response.BinaryWrite(bytes);
                        return;
                    }
                }
            }
        }

        context.Response.ContentType = "application/json; charset=utf-8";
        try
        {
            if (accion == "listar")
            {
                int expId = 0;
                int.TryParse(context.Request.QueryString["expedienteId"], out expId);
                var list = new List<object>();
                using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
                {
                    con.Open();
                    AsegurarTabla(con);
                    using (SqlCommand cmd = new SqlCommand(
                        "SELECT DocumentoId, NombreArchivo, TipoDocumento, Version, SubidoPor, TamanoBytes, FechaSubida FROM dbo.LegalDocumentos WHERE ExpedienteId = @E ORDER BY FechaSubida DESC, DocumentoId DESC", con))
                    {
                        cmd.Parameters.AddWithValue("@E", expId);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                list.Add(new
                                {
                                    id = Convert.ToInt32(r["DocumentoId"]),
                                    nombre = Convert.ToString(r["NombreArchivo"]),
                                    tipo = Convert.ToString(r["TipoDocumento"]),
                                    version = Convert.ToString(r["Version"]),
                                    subidoPor = Convert.ToString(r["SubidoPor"]),
                                    tamano = FormatoTamano(Convert.ToInt64(r["TamanoBytes"])),
                                    fecha = Convert.ToDateTime(r["FechaSubida"]).ToString("dd/MM/yyyy HH:mm")
                                });
                            }
                        }
                    }
                }
                context.Response.Write(js.Serialize(new { success = true, items = list }));
                return;
            }

            if (context.Request.Files != null && context.Request.Files.Count > 0)
            {
                HttpPostedFile file = context.Request.Files[0];
                int expId = 0;
                int.TryParse(context.Request.Form["expedienteId"], out expId);
                string tipo = (context.Request.Form["tipoDocumento"] ?? "Documento").Trim();
                string ver = (context.Request.Form["version"] ?? "v1.0").Trim();
                if (expId <= 0) throw new InvalidOperationException("Expediente inválido.");
                if (file == null || file.ContentLength <= 0) throw new InvalidOperationException("Selecciona un archivo válido.");
                if (file.ContentLength > 15 * 1024 * 1024) throw new InvalidOperationException("El archivo supera el límite de 15 MB.");

                string nom = Path.GetFileName(file.FileName);
                string extArch = Path.GetExtension(nom ?? "").ToLowerInvariant();
                if (extArch == ".exe" || extArch == ".bat" || extArch == ".cmd" || extArch == ".ps1" || extArch == ".vbs" || extArch == ".js" || extArch == ".aspx" || extArch == ".ashx" || extArch == ".ascx" || extArch == ".cs" || extArch == ".dll" || extArch == ".php" || extArch == ".html" || extArch == ".htm" || extArch == ".msi" || extArch == ".scr")
                    throw new InvalidOperationException("Tipo de archivo no permitido por seguridad.");
                byte[] bytes;
                using (var ms = new MemoryStream()) { file.InputStream.CopyTo(ms); bytes = ms.ToArray(); }

                using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
                {
                    con.Open();
                    AsegurarTabla(con);
                    int newId;
                    using (SqlCommand cmd = new SqlCommand(
                        "INSERT INTO dbo.LegalDocumentos (ExpedienteId, NombreArchivo, TipoDocumento, Version, SubidoPor, TamanoBytes, ContentType, Contenido, FechaSubida) OUTPUT INSERTED.DocumentoId VALUES (@E, @N, @T, @V, @S, @B, @C, @D, DATEADD(hour, -5, GETUTCDATE()))", con))
                    {
                        cmd.Parameters.AddWithValue("@E", expId);
                        cmd.Parameters.AddWithValue("@N", nom);
                        cmd.Parameters.AddWithValue("@T", string.IsNullOrEmpty(tipo) ? "Documento" : tipo);
                        cmd.Parameters.AddWithValue("@V", string.IsNullOrEmpty(ver) ? "v1.0" : ver);
                        cmd.Parameters.AddWithValue("@S", UsuarioActual(context));
                        cmd.Parameters.AddWithValue("@B", bytes.Length);
                        cmd.Parameters.AddWithValue("@C", file.ContentType ?? "application/octet-stream");
                        cmd.Parameters.AddWithValue("@D", bytes);
                        newId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    RegistrarAuditoria(con, context, UsuarioActual(context), "SUBIR_DOCUMENTO", newId, nom + " (" + ver + ")");
                    context.Response.Write(js.Serialize(new { success = true, documentoId = newId }));
                }
                return;
            }

            string body;
            using (var sr = new StreamReader(context.Request.InputStream)) body = sr.ReadToEnd();
            var data = js.Deserialize<Dictionary<string, object>>(body);
            string actJson = data != null && data.ContainsKey("accion") ? Convert.ToString(data["accion"]).ToLowerInvariant() : "";
            int idDel = data != null && data.ContainsKey("documentoId") && data["documentoId"] != null ? Convert.ToInt32(data["documentoId"]) : 0;
            if (actJson == "eliminar" && idDel > 0)
            {
                using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
                {
                    con.Open();
                    AsegurarTabla(con);
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalDocumentos WHERE DocumentoId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@Id", idDel);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, UsuarioActual(context), "ELIMINAR_DOCUMENTO", idDel, "Documento eliminado");
                }
                context.Response.Write(js.Serialize(new { success = true }));
                return;
            }
            throw new InvalidOperationException("Solicitud no válida.");
        }
        catch (InvalidOperationException ex)
        {
            context.Response.StatusCode = 400;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        catch (Exception)
        {
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = "Ocurrió un error al procesar el documento." }));
        }
    }
}
