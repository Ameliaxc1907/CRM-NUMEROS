<%@ WebHandler Language="C#" Class="GuardarPerfilUsuarioHandler" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using AspxMvc.Legal.Datos;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class GuardarPerfilUsuarioHandler : IHttpHandler, IRequiresSessionState
{
    private static string ObtenerUsuarioLogin(HttpContext context)
    {
        if (context != null && context.Session != null)
        {
            string u = Convert.ToString(context.Session["userName"] ?? context.Session["usuario"] ?? "").Trim();
            if (!string.IsNullOrEmpty(u)) return u;
        }
        return "ADMIN_LEGAL";
    }

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var js = new JavaScriptSerializer { MaxJsonLength = 5242880 };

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
            string usuarioLogin = ObtenerUsuarioLogin(context);

            string accionQ = Convert.ToString(context.Request.QueryString["accion"] ?? "").Trim().ToLowerInvariant();
            if (accionQ == "leernotif" || accionQ == "descartarnotif" || accionQ == "marcartodas" || accionQ == "limpiarnotifs")
            {
                using (SqlConnection con = LegalConexion.ObtenerConexion())
                {
                    con.Open();
                    if (accionQ == "leernotif")
                    {
                        string key = Convert.ToString(context.Request.QueryString["key"] ?? "").Trim();
                        if (!string.IsNullOrEmpty(key))
                        {
                            using (SqlCommand cmd = new SqlCommand(
                                "IF NOT EXISTS (SELECT 1 FROM dbo.LegalNotificacionesLeidas WHERE UsuarioLogin = @U AND NotifKey = @K) " +
                                "INSERT INTO dbo.LegalNotificacionesLeidas (UsuarioLogin, NotifKey, Descartada) VALUES (@U, @K, 0);", con))
                            {
                                cmd.Parameters.AddWithValue("@U", usuarioLogin);
                                cmd.Parameters.AddWithValue("@K", key);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }
                    else if (accionQ == "descartarnotif")
                    {
                        string key = Convert.ToString(context.Request.QueryString["key"] ?? "").Trim();
                        if (!string.IsNullOrEmpty(key))
                        {
                            using (SqlCommand cmd = new SqlCommand(
                                "IF EXISTS (SELECT 1 FROM dbo.LegalNotificacionesLeidas WHERE UsuarioLogin = @U AND NotifKey = @K) " +
                                "UPDATE dbo.LegalNotificacionesLeidas SET Descartada = 1, FechaLectura = GETDATE() WHERE UsuarioLogin = @U AND NotifKey = @K; " +
                                "ELSE INSERT INTO dbo.LegalNotificacionesLeidas (UsuarioLogin, NotifKey, Descartada) VALUES (@U, @K, 1);", con))
                            {
                                cmd.Parameters.AddWithValue("@U", usuarioLogin);
                                cmd.Parameters.AddWithValue("@K", key);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }
                    else if (accionQ == "marcartodas")
                    {
                        string keysRaw = Convert.ToString(context.Request.Form["keys"] ?? context.Request.QueryString["keys"] ?? "");
                        foreach (string kRaw in keysRaw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            string k = kRaw.Trim();
                            if (string.IsNullOrEmpty(k)) continue;
                            using (SqlCommand cmd = new SqlCommand(
                                "IF NOT EXISTS (SELECT 1 FROM dbo.LegalNotificacionesLeidas WHERE UsuarioLogin = @U AND NotifKey = @K) " +
                                "INSERT INTO dbo.LegalNotificacionesLeidas (UsuarioLogin, NotifKey, Descartada) VALUES (@U, @K, 0);", con))
                            {
                                cmd.Parameters.AddWithValue("@U", usuarioLogin);
                                cmd.Parameters.AddWithValue("@K", k);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }
                    else if (accionQ == "limpiarnotifs")
                    {
                        using (SqlCommand cmd = new SqlCommand(
                            "UPDATE dbo.LegalNotificacionesLeidas SET Descartada = 1 WHERE UsuarioLogin = @U", con))
                        {
                            cmd.Parameters.AddWithValue("@U", usuarioLogin);
                            cmd.ExecuteNonQuery();
                        }
                        string keysRaw = Convert.ToString(context.Request.Form["keys"] ?? context.Request.QueryString["keys"] ?? "");
                        foreach (string kRaw in keysRaw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            string k = kRaw.Trim();
                            if (string.IsNullOrEmpty(k)) continue;
                            using (SqlCommand cmdUp = new SqlCommand(
                                "IF EXISTS (SELECT 1 FROM dbo.LegalNotificacionesLeidas WHERE UsuarioLogin = @U AND NotifKey = @K) " +
                                "UPDATE dbo.LegalNotificacionesLeidas SET Descartada = 1, FechaLectura = GETDATE() WHERE UsuarioLogin = @U AND NotifKey = @K; " +
                                "ELSE INSERT INTO dbo.LegalNotificacionesLeidas (UsuarioLogin, NotifKey, Descartada) VALUES (@U, @K, 1);", con))
                            {
                                cmdUp.Parameters.AddWithValue("@U", usuarioLogin);
                                cmdUp.Parameters.AddWithValue("@K", k);
                                cmdUp.ExecuteNonQuery();
                            }
                        }
                    }
                }
                context.Response.Write(js.Serialize(new { success = true, accion = accionQ }));
                return;
            }

            if (string.Equals(context.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                string nombre = "Abg", cargo = "Asistente Legal", iniciales = "BJ", foto = "";
                using (SqlConnection con = LegalConexion.ObtenerConexion())
                {
                    con.Open();
                    using (SqlCommand cmd = new SqlCommand(
                        "SELECT TOP 1 NombreVisible, Cargo, Iniciales, ISNULL(FotoBase64,'') AS FotoBase64 FROM dbo.LegalPerfilesUsuario WHERE UsuarioLogin = @U", con))
                    {
                        cmd.Parameters.AddWithValue("@U", usuarioLogin);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                nombre = Convert.ToString(r["NombreVisible"]);
                                cargo = Convert.ToString(r["Cargo"]);
                                iniciales = Convert.ToString(r["Iniciales"]);
                                foto = Convert.ToString(r["FotoBase64"]);
                            }
                        }
                    }
                }
                context.Response.Write(js.Serialize(new { success = true, nombre = nombre, cargo = cargo, iniciales = iniciales, foto = foto }));
                return;
            }

            string body;
            using (var reader = new StreamReader(context.Request.InputStream))
                body = reader.ReadToEnd();

            var data = js.Deserialize<Dictionary<string, object>>(body);
            string nombreVal = data != null && data.ContainsKey("nombre") ? Convert.ToString(data["nombre"] ?? "").Trim() : "";
            string cargoVal = data != null && data.ContainsKey("cargo") ? Convert.ToString(data["cargo"] ?? "").Trim() : "";
            string inicialesVal = data != null && data.ContainsKey("iniciales") ? Convert.ToString(data["iniciales"] ?? "").Trim() : "";
            string fotoVal = data != null && data.ContainsKey("foto") ? Convert.ToString(data["foto"] ?? "").Trim() : "";
            if (!string.IsNullOrEmpty(fotoVal))
            {
                bool formatoOk = fotoVal.StartsWith("data:image/jpeg;base64,", StringComparison.OrdinalIgnoreCase) ||
                                 fotoVal.StartsWith("data:image/jpg;base64,", StringComparison.OrdinalIgnoreCase) ||
                                 fotoVal.StartsWith("data:image/png;base64,", StringComparison.OrdinalIgnoreCase) ||
                                 fotoVal.StartsWith("data:image/webp;base64,", StringComparison.OrdinalIgnoreCase);
                if (!formatoOk || fotoVal.Length > 350000)
                    throw new InvalidOperationException("Formato o tamaño de imagen no permitido.");
            }

            if (string.IsNullOrWhiteSpace(nombreVal)) nombreVal = "Abg";
            if (string.IsNullOrWhiteSpace(cargoVal)) cargoVal = "Asistente Legal";
            if (string.IsNullOrWhiteSpace(inicialesVal))
                inicialesVal = nombreVal.Length >= 2 ? nombreVal.Substring(0, 2).ToUpperInvariant() : nombreVal.ToUpperInvariant();
            if (inicialesVal.Length > 4) inicialesVal = inicialesVal.Substring(0, 4);

            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                string sql = @"
                    IF EXISTS (SELECT 1 FROM dbo.LegalPerfilesUsuario WHERE UsuarioLogin = @U)
                        UPDATE dbo.LegalPerfilesUsuario
                        SET NombreVisible = @N, Cargo = @C, Iniciales = @I, FotoBase64 = @F, FechaActualizacion = GETDATE()
                        WHERE UsuarioLogin = @U;
                    ELSE
                        INSERT INTO dbo.LegalPerfilesUsuario (UsuarioLogin, NombreVisible, Cargo, Iniciales, FotoBase64)
                        VALUES (@U, @N, @C, @I, @F);";

                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@U", usuarioLogin);
                    cmd.Parameters.AddWithValue("@N", nombreVal);
                    cmd.Parameters.AddWithValue("@C", cargoVal);
                    cmd.Parameters.AddWithValue("@I", inicialesVal);
                    cmd.Parameters.AddWithValue("@F", string.IsNullOrEmpty(fotoVal) ? (object)DBNull.Value : fotoVal);
                    cmd.ExecuteNonQuery();
                }
            }

            context.Response.Write(js.Serialize(new
            {
                success = true,
                nombre = nombreVal,
                cargo = cargoVal,
                iniciales = inicialesVal,
                foto = fotoVal
            }));
        }
        catch (InvalidOperationException ex)
        {
            context.Response.StatusCode = 400;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        catch (Exception)
        {
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = "Ocurrió un error al procesar la solicitud." }));
        }
    }

    public bool IsReusable { get { return false; } }
}
