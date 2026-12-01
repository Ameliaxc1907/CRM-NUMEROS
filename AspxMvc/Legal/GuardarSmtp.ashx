<%@ WebHandler Language="C#" Class="GuardarSmtp" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class GuardarSmtp : IHttpHandler, IRequiresSessionState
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
            IF OBJECT_ID('dbo.LegalConfigSmtp', 'U') IS NULL
            CREATE TABLE dbo.LegalConfigSmtp (
                ConfigId           INT PRIMARY KEY DEFAULT 1,
                Host               NVARCHAR(150) NOT NULL,
                Puerto             INT NOT NULL DEFAULT 587,
                CorreoRemitente    NVARCHAR(150) NOT NULL,
                NombreRemitente    NVARCHAR(150) NOT NULL DEFAULT 'Numeros-Asesoría Legal y Tributaria',
                ClaveApp           NVARCHAR(250) NOT NULL,
                UsarSsl            BIT NOT NULL DEFAULT 1,
                FechaActualizacion DATETIME NOT NULL DEFAULT GETDATE()
            );", con))
        {
            cmd.ExecuteNonQuery();
        }
    }

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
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
            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();
                AsegurarTabla(con);

                string qAcc = (context.Request.QueryString["accion"] ?? "").Trim().ToLowerInvariant();
                if (qAcc == "obtener")
                {
                    using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 Host, Puerto, CorreoRemitente, NombreRemitente, CASE WHEN LEN(ISNULL(ClaveApp,'')) > 0 THEN 1 ELSE 0 END AS TieneClave, UsarSsl FROM dbo.LegalConfigSmtp WHERE ConfigId = 1", con))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            context.Response.Write(js.Serialize(new
                            {
                                success = true,
                                host = Convert.ToString(r["Host"]),
                                puerto = Convert.ToInt32(r["Puerto"]),
                                correo = Convert.ToString(r["CorreoRemitente"]),
                                nombre = Convert.ToString(r["NombreRemitente"]),
                                tieneClave = Convert.ToInt32(r["TieneClave"]) == 1,
                                usarSsl = Convert.ToBoolean(r["UsarSsl"])
                            }));
                            return;
                        }
                    }
                    context.Response.Write(js.Serialize(new { success = true, host = "smtp.gmail.com", puerto = 587, correo = "", nombre = "Numeros-Asesoría Legal y Tributaria", tieneClave = false, usarSsl = true }));
                    return;
                }

                string body;
                using (var sr = new StreamReader(context.Request.InputStream)) body = sr.ReadToEnd();
                var data = js.Deserialize<Dictionary<string, object>>(body);

                string host = data != null && data.ContainsKey("host") ? Convert.ToString(data["host"] ?? "").Trim() : "";
                int puerto = data != null && data.ContainsKey("puerto") && data["puerto"] != null ? Convert.ToInt32(data["puerto"]) : 587;
                string correo = data != null && data.ContainsKey("correo") ? Convert.ToString(data["correo"] ?? "").Trim() : "";
                string nombre = data != null && data.ContainsKey("nombre") ? Convert.ToString(data["nombre"] ?? "").Trim() : "Numeros-Asesoría Legal y Tributaria";
                string clave = data != null && data.ContainsKey("clave") ? Convert.ToString(data["clave"] ?? "").Replace(" ", "").Trim() : "";
                bool usarSsl = data == null || !data.ContainsKey("usarSsl") || data["usarSsl"] == null || Convert.ToBoolean(data["usarSsl"]);

                if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(correo))
                    throw new InvalidOperationException("Servidor SMTP y correo remitente son obligatorios.");

                bool existe = false;
                using (SqlCommand cmdEx = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalConfigSmtp WHERE ConfigId = 1", con))
                    existe = Convert.ToInt32(cmdEx.ExecuteScalar()) > 0;

                if (!existe && string.IsNullOrWhiteSpace(clave))
                    throw new InvalidOperationException("Ingresa la contraseña de aplicación SMTP.");

                if (existe)
                {
                    string sqlUpd = "UPDATE dbo.LegalConfigSmtp SET Host = @H, Puerto = @P, CorreoRemitente = @C, NombreRemitente = @N, UsarSsl = @S, FechaActualizacion = GETDATE()"
                                  + (string.IsNullOrWhiteSpace(clave) ? "" : ", ClaveApp = @K")
                                  + " WHERE ConfigId = 1";
                    using (SqlCommand cmd = new SqlCommand(sqlUpd, con))
                    {
                        cmd.Parameters.AddWithValue("@H", host);
                        cmd.Parameters.AddWithValue("@P", puerto > 0 ? puerto : 587);
                        cmd.Parameters.AddWithValue("@C", correo);
                        cmd.Parameters.AddWithValue("@N", string.IsNullOrWhiteSpace(nombre) ? "Numeros-Asesoría Legal y Tributaria" : nombre);
                        cmd.Parameters.AddWithValue("@S", usarSsl);
                        if (!string.IsNullOrWhiteSpace(clave)) cmd.Parameters.AddWithValue("@K", clave);
                        cmd.ExecuteNonQuery();
                    }
                }
                else
                {
                    using (SqlCommand cmd = new SqlCommand(
                        "INSERT INTO dbo.LegalConfigSmtp (ConfigId, Host, Puerto, CorreoRemitente, NombreRemitente, ClaveApp, UsarSsl) VALUES (1, @H, @P, @C, @N, @K, @S)", con))
                    {
                        cmd.Parameters.AddWithValue("@H", host);
                        cmd.Parameters.AddWithValue("@P", puerto > 0 ? puerto : 587);
                        cmd.Parameters.AddWithValue("@C", correo);
                        cmd.Parameters.AddWithValue("@N", string.IsNullOrWhiteSpace(nombre) ? "Numeros-Asesoría Legal y Tributaria" : nombre);
                        cmd.Parameters.AddWithValue("@K", clave);
                        cmd.Parameters.AddWithValue("@S", usarSsl);
                        cmd.ExecuteNonQuery();
                    }
                }

                try
                {
                    string ip = context.Request.ServerVariables["HTTP_X_FORWARDED_FOR"] ?? context.Request.UserHostAddress ?? "";
                    using (SqlCommand cmdA = new SqlCommand(
                        "INSERT INTO dbo.LegalAuditoria (Usuario, Accion, Entidad, RegistroId, Detalle, IpCliente) VALUES (@U, 'CONFIGURAR_SMTP', 'Configuración', 1, @D, @I)", con))
                    {
                        cmdA.Parameters.AddWithValue("@U", UsuarioActual(context));
                        cmdA.Parameters.AddWithValue("@D", correo + " (" + host + ":" + puerto + ")");
                        cmdA.Parameters.AddWithValue("@I", ip);
                        cmdA.ExecuteNonQuery();
                    }
                }
                catch { }

                context.Response.Write(js.Serialize(new { success = true, correo = correo }));
            }
        }
        catch (InvalidOperationException ex)
        {
            context.Response.StatusCode = 400;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        catch (Exception)
        {
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = "Ocurrió un error al guardar la configuración SMTP." }));
        }
    }
}
