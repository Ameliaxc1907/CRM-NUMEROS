<%@ WebHandler Language="C#" Class="GuardarSmtp" %>

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using AspxMvc.Legal.Datos;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Security;
using System.Web.SessionState;

public class GuardarSmtp : IHttpHandler, IRequiresSessionState
{
    private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

    static GuardarSmtp()
    {
        try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
    }

    public bool IsReusable { get { return false; } }

    private static string UsuarioActual(HttpContext c)
    {
        if (c.Session != null)
        {
            if (c.Session["userName"] != null) return Convert.ToString(c.Session["userName"]);
            if (c.Session["usuario"] != null) return Convert.ToString(c.Session["usuario"]);
            if (c.Session["userId"] != null) return Convert.ToString(c.Session["userId"]);
        }
        if (c.User != null && c.User.Identity != null && c.User.Identity.IsAuthenticated) return c.User.Identity.Name;
        return "";
    }

    private static string ProtegerToken(string plain)
    {
        if (string.IsNullOrEmpty(plain)) return "";
        byte[] prot = MachineKey.Protect(Encoding.UTF8.GetBytes(plain), "Legal.CorreoInst.OAuthToken");
        return HttpServerUtility.UrlTokenEncode(prot);
    }

    private static string DesprotegerToken(string cipher)
    {
        if (string.IsNullOrEmpty(cipher)) return "";
        try
        {
            byte[] prot = HttpServerUtility.UrlTokenDecode(cipher);
            if (prot == null || prot.Length == 0) return "";
            return Encoding.UTF8.GetString(MachineKey.Unprotect(prot, "Legal.CorreoInst.OAuthToken"));
        }
        catch { return ""; }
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
            IF COL_LENGTH('dbo.LegalConfigSmtp','ClaveCifradaCorp') IS NULL ALTER TABLE dbo.LegalConfigSmtp ADD ClaveCifradaCorp NVARCHAR(MAX) NULL;", con))
        {
            cmd.ExecuteNonQuery();
        }
    }

    public void ProcessRequest(HttpContext context)
    {
        var js = new JavaScriptSerializer();
        string op = (context.Request["op"] ?? "").Trim().ToLowerInvariant();
        string qAcc = (context.Request.QueryString["accion"] ?? "").Trim().ToLowerInvariant();
        string usuario = UsuarioActual(context);

        if (string.IsNullOrWhiteSpace(usuario))
        {
            if (op == "iniciar" || op == "callback")
            {
                EscribirHtmlPopup(context, false, "", "", "Tu sesión en Números - Asesoría Legal y Tributaria expiró. Inicia sesión nuevamente.");
                return;
            }
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.TrySkipIisCustomErrors = true;
            context.Response.SuppressFormsAuthenticationRedirect = true;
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

                string msTenant, msClientId, msClientSecret, ggClientId, ggClientSecret;
                CargarCredencialesApp(con, out msTenant, out msClientId, out msClientSecret, out ggClientId, out ggClientSecret);

                if (op == "iniciar")
                {
                    string prov = (context.Request["prov"] ?? "").Trim().ToUpperInvariant();
                    if (prov != "GOOGLE" && prov != "MICROSOFT")
                    {
                        EscribirHtmlPopup(context, false, prov, "", "Proveedor OAuth no válido.");
                        return;
                    }
                    string redirectUri = ObtenerRedirectUri(context);
                    string state = GenerarStateSeguro();
                    context.Session["LegalCorreoOAuthState"] = state;
                    context.Session["LegalCorreoOAuthProv"] = prov;

                    if (prov == "MICROSOFT")
                    {
                        if (string.IsNullOrEmpty(msClientId) || string.IsNullOrEmpty(msClientSecret))
                        {
                            EscribirHtmlPopup(context, false, prov, "", "La aplicación Microsoft 365 institucional no está configurada en el servidor.");
                            return;
                        }
                        string tenant = string.IsNullOrEmpty(msTenant) ? "common" : msTenant;
                        string scopes = Uri.EscapeDataString("openid profile email offline_access User.Read Mail.Send");
                        string url = "https://login.microsoftonline.com/" + Uri.EscapeDataString(tenant) +
                                     "/oauth2/v2.0/authorize?client_id=" + Uri.EscapeDataString(msClientId) +
                                     "&response_type=code&redirect_uri=" + Uri.EscapeDataString(redirectUri) +
                                     "&response_mode=query&scope=" + scopes +
                                     "&state=" + Uri.EscapeDataString(state) + "&prompt=select_account";
                        context.Response.Redirect(url, false);
                        context.ApplicationInstance.CompleteRequest();
                        return;
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(ggClientId) || string.IsNullOrEmpty(ggClientSecret))
                        {
                            EscribirHtmlPopup(context, false, prov, "", "La aplicación Google Workspace institucional no está configurada en el servidor.");
                            return;
                        }
                        string scopes = Uri.EscapeDataString("openid email profile https://www.googleapis.com/auth/gmail.send");
                        string url = "https://accounts.google.com/o/oauth2/v2/auth?client_id=" + Uri.EscapeDataString(ggClientId) +
                                     "&response_type=code&redirect_uri=" + Uri.EscapeDataString(redirectUri) +
                                     "&scope=" + scopes + "&access_type=offline&prompt=consent select_account&state=" + Uri.EscapeDataString(state);
                        context.Response.Redirect(url, false);
                        context.ApplicationInstance.CompleteRequest();
                        return;
                    }
                }

                if (op == "callback")
                {
                    string err = (context.Request["error"] ?? "").Trim();
                    string code = (context.Request["code"] ?? "").Trim();
                    string state = (context.Request["state"] ?? "").Trim();
                    string expected = Convert.ToString(context.Session["LegalCorreoOAuthState"] ?? "");
                    string prov = Convert.ToString(context.Session["LegalCorreoOAuthProv"] ?? "").ToUpperInvariant();
                    context.Session.Remove("LegalCorreoOAuthState");
                    context.Session.Remove("LegalCorreoOAuthProv");

                    if (!string.IsNullOrEmpty(err))
                    {
                        EscribirHtmlPopup(context, false, prov, "", "Autorización cancelada o denegada.");
                        return;
                    }
                    if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state) || !string.Equals(state, expected, StringComparison.Ordinal))
                    {
                        EscribirHtmlPopup(context, false, prov, "", "Validación de seguridad OAuth inválida.");
                        return;
                    }

                    string redirectUri = ObtenerRedirectUri(context);
                    string accessToken, refreshToken, correo, nombre;
                    int expiresIn;
                    if (prov == "MICROSOFT")
                        IntercambiarMicrosoft(msTenant, msClientId, msClientSecret, code, redirectUri, out accessToken, out refreshToken, out expiresIn, out correo, out nombre);
                    else
                        IntercambiarGoogle(ggClientId, ggClientSecret, code, redirectUri, out accessToken, out refreshToken, out expiresIn, out correo, out nombre);

                    GuardarOAuthInstitucional(con, prov, correo, nombre, accessToken, refreshToken, expiresIn);
                    RegistrarAuditoria(con, context, usuario, "VINCULAR_CORREO_INST", prov + " · " + correo);
                    EscribirHtmlPopup(context, true, prov, correo, "Correo institucional autorizado correctamente.");
                    return;
                }

                context.Response.ContentType = "application/json; charset=utf-8";

                if (qAcc == "obtener" || op == "estado")
                {
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT TOP 1 ISNULL(Host,''), ISNULL(Puerto,587), ISNULL(CorreoRemitente,''), ISNULL(NombreRemitente,''),
                               CASE WHEN LEN(ISNULL(ClaveApp,'')) > 0 THEN 1 ELSE 0 END AS TieneClave,
                               ISNULL(UsarSsl,1), ISNULL(ProveedorOAuth,''),
                               CASE WHEN LEN(ISNULL(AccessTokenCifrado,'')) > 0 THEN 1 ELSE 0 END AS TieneOAuth,
                               ISNULL(ClaveCifradaCorp,'') AS ClaveCifradaCorp
                        FROM dbo.LegalConfigSmtp WHERE ConfigId = 1", con))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            string prov = Convert.ToString(r[6]).Trim().ToUpperInvariant();
                            bool tieneOAuth = Convert.ToInt32(r[7]) == 1 && (prov == "GOOGLE" || prov == "MICROSOFT");
                            bool tieneCorp = prov == "CORPORATIVO_IMAP" &&
                                !string.IsNullOrWhiteSpace(Convert.ToString(r[2])) &&
                                !string.IsNullOrWhiteSpace(DesprotegerCredencialCorp(Convert.ToString(r[8])));
                            bool tieneClave = Convert.ToInt32(r[4]) == 1;
                            string correo = Convert.ToString(r[2]).Trim();
                            bool esCorreoDev = string.Equals(correo, "abgnumber7@gmail.com", StringComparison.OrdinalIgnoreCase);
                            bool hayConexion = tieneOAuth || tieneCorp;
                            context.Response.Write(js.Serialize(new
                            {
                                success = true,
                                correo = (!hayConexion && esCorreoDev) ? "" : correo,
                                nombre = Convert.ToString(r[3]),
                                tieneClave = tieneClave,
                                oauthConectado = hayConexion,
                                corpConectado = tieneCorp,
                                proveedorOAuth = prov,
                                conectado = hayConexion,
                                googleAppOk = !string.IsNullOrEmpty(ggClientId) && !string.IsNullOrEmpty(ggClientSecret),
                                microsoftAppOk = !string.IsNullOrEmpty(msClientId) && !string.IsNullOrEmpty(msClientSecret)
                            }));
                            return;
                        }
                    }
                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        correo = "",
                        nombre = "Números - Asesoría Legal y Tributaria",
                        tieneClave = false,
                        oauthConectado = false,
                        corpConectado = false,
                        proveedorOAuth = "",
                        conectado = false,
                        googleAppOk = !string.IsNullOrEmpty(ggClientId) && !string.IsNullOrEmpty(ggClientSecret),
                        microsoftAppOk = !string.IsNullOrEmpty(msClientId) && !string.IsNullOrEmpty(msClientSecret)
                    }));
                    return;
                }

                if (context.Request.HttpMethod != "POST")
                {
                    context.Response.StatusCode = 405;
                    return;
                }

                if (op == "vincular_corp")
                {
                    if (context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated &&
                        (context.User.IsInRole("SoloLectura") || context.User.IsInRole("ReadOnly")))
                        throw new UnauthorizedAccessException("Tu rol no tiene permisos para configurar el correo institucional.");

                    string correo = (context.Request.Form["correo"] ?? "").Trim();
                    string clave = (context.Request.Form["clave"] ?? "");
                    string nombre = (context.Request.Form["nombre"] ?? "").Trim();
                    if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(clave))
                        throw new InvalidOperationException("Ingresa el correo corporativo y su contraseña.");
                    if (string.Equals(correo, "abgnumber7@gmail.com", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("No se permiten cuentas de prueba.");
                    string dom = (ConfigurationManager.AppSettings["CorreoCorp:DominioPermitido"] ?? "").Trim();
                    if (!string.IsNullOrEmpty(dom) && !correo.EndsWith("@" + dom, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Ingresa una cuenta corporativa @" + dom + ".");

                    ProbarCredencialesCorpMailKit(correo, clave);
                    string enc = ProtegerCredencialCorp(clave);
                    if (string.IsNullOrWhiteSpace(nombre)) nombre = "Números - Asesoría Legal y Tributaria";

                    using (var cmd = new SqlCommand(@"
                        IF EXISTS (SELECT 1 FROM dbo.LegalConfigSmtp WHERE ConfigId = 1)
                            UPDATE dbo.LegalConfigSmtp
                            SET Host = '', ClaveApp = '', CorreoRemitente = @C, NombreRemitente = @N,
                                ProveedorOAuth = 'CORPORATIVO_IMAP', AccessTokenCifrado = NULL, RefreshTokenCifrado = NULL,
                                ExpiraUtc = NULL, ClaveCifradaCorp = @K, FechaActualizacion = GETDATE()
                            WHERE ConfigId = 1;
                        ELSE
                            INSERT INTO dbo.LegalConfigSmtp (ConfigId, Host, Puerto, CorreoRemitente, NombreRemitente, ClaveApp, UsarSsl, ProveedorOAuth, ClaveCifradaCorp)
                            VALUES (1, '', 465, @C, @N, '', 1, 'CORPORATIVO_IMAP', @K);", con))
                    {
                        cmd.Parameters.AddWithValue("@C", correo);
                        cmd.Parameters.AddWithValue("@N", nombre);
                        cmd.Parameters.AddWithValue("@K", enc);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, "VINCULAR_CORREO_INST_CORP", "CORPORATIVO_IMAP · " + correo);
                    context.Response.Write(js.Serialize(new { success = true, correo = correo }));
                    return;
                }

                if (op == "desvincular")
                {
                    using (var cmd = new SqlCommand(@"
                        IF EXISTS (SELECT 1 FROM dbo.LegalConfigSmtp WHERE ConfigId = 1)
                            UPDATE dbo.LegalConfigSmtp
                            SET ProveedorOAuth = NULL, AccessTokenCifrado = NULL, RefreshTokenCifrado = NULL, ExpiraUtc = NULL,
                                ClaveCifradaCorp = NULL, CorreoRemitente = '', ClaveApp = '', FechaActualizacion = GETDATE()
                            WHERE ConfigId = 1;", con))
                        cmd.ExecuteNonQuery();
                    RegistrarAuditoria(con, context, usuario, "DESVINCULAR_CORREO_INST", "Correo institucional desvinculado");
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                if (op == "probar")
                {
                    string prov = "", encAcc = "", encRef = "", correo = "", encCorp = "";
                    DateTime exp = DateTime.MinValue;
                    using (var cmd = new SqlCommand("SELECT TOP 1 ISNULL(ProveedorOAuth,''), ISNULL(AccessTokenCifrado,''), ISNULL(RefreshTokenCifrado,''), ISNULL(ExpiraUtc,'2000-01-01'), ISNULL(CorreoRemitente,''), ISNULL(ClaveCifradaCorp,'') FROM dbo.LegalConfigSmtp WHERE ConfigId = 1", con))
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            prov = Convert.ToString(r[0]).Trim().ToUpperInvariant();
                            encAcc = Convert.ToString(r[1]).Trim();
                            encRef = Convert.ToString(r[2]).Trim();
                            exp = Convert.ToDateTime(r[3]);
                            correo = Convert.ToString(r[4]).Trim();
                            encCorp = Convert.ToString(r[5]).Trim();
                        }
                    }
                    if (prov == "CORPORATIVO_IMAP")
                    {
                        string claveCorp = DesprotegerCredencialCorp(encCorp);
                        if (string.IsNullOrEmpty(correo) || string.IsNullOrEmpty(claveCorp))
                            throw new InvalidOperationException("Vuelve a vincular el correo corporativo.");
                        ProbarCredencialesCorpMailKit(correo, claveCorp);
                        context.Response.Write(js.Serialize(new { success = true, mensaje = "Conexión corporativa verificada con " + correo }));
                        return;
                    }
                    if (string.IsNullOrEmpty(prov) || string.IsNullOrEmpty(encAcc))
                        throw new InvalidOperationException("Primero autoriza una cuenta institucional.");

                    string tok = DesprotegerToken(encAcc);
                    if (exp <= DateTime.UtcNow.AddMinutes(2))
                    {
                        string refTok = DesprotegerToken(encRef);
                        if (!string.IsNullOrEmpty(refTok))
                            tok = RefrescarToken(con, prov, refTok, msTenant, msClientId, msClientSecret, ggClientId, ggClientSecret);
                    }
                    string checkUrl = prov == "GOOGLE" ? "https://www.googleapis.com/oauth2/v2/userinfo" : "https://graph.microsoft.com/v1.0/me";
                    using (var req = new HttpRequestMessage(HttpMethod.Get, checkUrl))
                    {
                        req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tok);
                        var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                        if (!resp.IsSuccessStatusCode) throw new InvalidOperationException("La autorización expiró. Vuelve a conectar el correo institucional.");
                    }
                    context.Response.Write(js.Serialize(new { success = true, mensaje = "Conexión verificada correctamente con " + correo }));
                    return;
                }

                if (op == "guardar_nombre")
                {
                    string nombre = (context.Request["nombre"] ?? "").Trim();
                    if (string.IsNullOrWhiteSpace(nombre)) nombre = "Números - Asesoría Legal y Tributaria";
                    using (var cmd = new SqlCommand(@"
                        IF EXISTS (SELECT 1 FROM dbo.LegalConfigSmtp WHERE ConfigId = 1)
                            UPDATE dbo.LegalConfigSmtp SET NombreRemitente = @N, FechaActualizacion = GETDATE() WHERE ConfigId = 1;
                        ELSE
                            INSERT INTO dbo.LegalConfigSmtp (ConfigId, Host, Puerto, CorreoRemitente, NombreRemitente, ClaveApp, UsarSsl) VALUES (1, '', 587, '', @N, '', 1);", con))
                    {
                        cmd.Parameters.AddWithValue("@N", nombre);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, "ACTUALIZAR_CORREO_INST", "Nombre remitente: " + nombre);
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                string body;
                using (var sr = new StreamReader(context.Request.InputStream)) body = sr.ReadToEnd();
                var data = js.Deserialize<Dictionary<string, object>>(body);
                string nomBody = data != null && data.ContainsKey("nombre") ? Convert.ToString(data["nombre"] ?? "").Trim() : "Números - Asesoría Legal y Tributaria";
                using (var cmdN = new SqlCommand("UPDATE dbo.LegalConfigSmtp SET NombreRemitente = @N, FechaActualizacion = GETDATE() WHERE ConfigId = 1", con))
                {
                    cmdN.Parameters.AddWithValue("@N", string.IsNullOrWhiteSpace(nomBody) ? "Números - Asesoría Legal y Tributaria" : nomBody);
                    cmdN.ExecuteNonQuery();
                }
                context.Response.Write(js.Serialize(new { success = true }));
            }
        }
        catch (Exception ex)
        {
            if (op == "iniciar" || op == "callback")
            {
                EscribirHtmlPopup(context, false, "", "", ex.Message);
                return;
            }
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.TrySkipIisCustomErrors = true;
            context.Response.StatusCode = 400;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
    }

    private static void CargarCredencialesApp(SqlConnection con, out string msTenant, out string msClientId, out string msClientSecret, out string ggClientId, out string ggClientSecret)
    {
        msTenant = (ConfigurationManager.AppSettings["OAuth:MicrosoftTenantId"] ?? "").Trim();
        msClientId = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientId"] ?? "").Trim();
        msClientSecret = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientSecret"] ?? "").Trim();
        ggClientId = (ConfigurationManager.AppSettings["OAuth:GoogleClientId"] ?? "").Trim();
        ggClientSecret = (ConfigurationManager.AppSettings["OAuth:GoogleClientSecret"] ?? "").Trim();
        if (string.IsNullOrEmpty(msClientId) || string.IsNullOrEmpty(msClientSecret))
        {
            try
            {
                using (var cmd = new SqlCommand("IF OBJECT_ID('dbo.LegalConfigVideo','U') IS NOT NULL SELECT TOP 1 ISNULL(TeamsTenantId,''), ISNULL(TeamsClientId,''), ISNULL(TeamsClientSecret,'') FROM dbo.LegalConfigVideo WHERE ConfigId = 1", con))
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        if (string.IsNullOrEmpty(msTenant)) msTenant = Convert.ToString(r[0]).Trim();
                        if (string.IsNullOrEmpty(msClientId)) msClientId = Convert.ToString(r[1]).Trim();
                        if (string.IsNullOrEmpty(msClientSecret)) msClientSecret = Convert.ToString(r[2]).Trim();
                    }
                }
            }
            catch { }
        }
    }

    private static string ObtenerRedirectUri(HttpContext context)
    {
        Uri u = context.Request.Url;
        return u.Scheme + "://" + u.Authority + VirtualPathUtility.ToAbsolute("~/Legal/GuardarSmtp.ashx") + "?op=callback";
    }

    private static string GenerarStateSeguro()
    {
        byte[] buf = new byte[24];
        using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(buf);
        return Convert.ToBase64String(buf).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    private static void IntercambiarMicrosoft(string tenant, string clientId, string clientSecret, string code, string redirectUri,
        out string accessToken, out string refreshToken, out int expiresIn, out string correo, out string nombre)
    {
        var js = new JavaScriptSerializer();
        string tokUrl = "https://login.microsoftonline.com/" + Uri.EscapeDataString(string.IsNullOrEmpty(tenant) ? "common" : tenant) + "/oauth2/v2.0/token";
        var resp = Http.PostAsync(tokUrl, new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", clientId),
            new KeyValuePair<string, string>("client_secret", clientSecret),
            new KeyValuePair<string, string>("code", code),
            new KeyValuePair<string, string>("redirect_uri", redirectUri),
            new KeyValuePair<string, string>("grant_type", "authorization_code")
        })).GetAwaiter().GetResult();
        if (!resp.IsSuccessStatusCode) throw new InvalidOperationException("Microsoft rechazó la autorización del correo institucional.");
        var tok = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
        accessToken = tok.ContainsKey("access_token") ? Convert.ToString(tok["access_token"]) : "";
        refreshToken = tok.ContainsKey("refresh_token") ? Convert.ToString(tok["refresh_token"]) : "";
        expiresIn = tok.ContainsKey("expires_in") ? Convert.ToInt32(tok["expires_in"]) : 3600;
        correo = ""; nombre = "Números - Asesoría Legal y Tributaria";
        using (var req = new HttpRequestMessage(HttpMethod.Get, "https://graph.microsoft.com/v1.0/me"))
        {
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            var rMe = Http.SendAsync(req).GetAwaiter().GetResult();
            if (rMe.IsSuccessStatusCode)
            {
                var me = js.Deserialize<Dictionary<string, object>>(rMe.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                correo = Convert.ToString(me.ContainsKey("mail") && me["mail"] != null ? me["mail"] : (me.ContainsKey("userPrincipalName") ? me["userPrincipalName"] : ""));
                if (me.ContainsKey("displayName") && me["displayName"] != null) nombre = Convert.ToString(me["displayName"]);
            }
        }
    }

    private static void IntercambiarGoogle(string clientId, string clientSecret, string code, string redirectUri,
        out string accessToken, out string refreshToken, out int expiresIn, out string correo, out string nombre)
    {
        var js = new JavaScriptSerializer();
        var resp = Http.PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", clientId),
            new KeyValuePair<string, string>("client_secret", clientSecret),
            new KeyValuePair<string, string>("code", code),
            new KeyValuePair<string, string>("redirect_uri", redirectUri),
            new KeyValuePair<string, string>("grant_type", "authorization_code")
        })).GetAwaiter().GetResult();
        if (!resp.IsSuccessStatusCode) throw new InvalidOperationException("Google rechazó la autorización del correo institucional.");
        var tok = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
        accessToken = tok.ContainsKey("access_token") ? Convert.ToString(tok["access_token"]) : "";
        refreshToken = tok.ContainsKey("refresh_token") ? Convert.ToString(tok["refresh_token"]) : "";
        expiresIn = tok.ContainsKey("expires_in") ? Convert.ToInt32(tok["expires_in"]) : 3600;
        correo = ""; nombre = "Números - Asesoría Legal y Tributaria";
        using (var req = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v2/userinfo"))
        {
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            var rMe = Http.SendAsync(req).GetAwaiter().GetResult();
            if (rMe.IsSuccessStatusCode)
            {
                var me = js.Deserialize<Dictionary<string, object>>(rMe.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                correo = me.ContainsKey("email") ? Convert.ToString(me["email"]) : "";
                if (me.ContainsKey("name") && me["name"] != null) nombre = Convert.ToString(me["name"]);
            }
        }
    }

    private static string RefrescarToken(SqlConnection con, string prov, string refreshTok, string msTenant, string msClientId, string msClientSecret, string ggClientId, string ggClientSecret)
    {
        var js = new JavaScriptSerializer();
        string tokUrl = prov == "GOOGLE"
            ? "https://oauth2.googleapis.com/token"
            : "https://login.microsoftonline.com/" + Uri.EscapeDataString(string.IsNullOrEmpty(msTenant) ? "common" : msTenant) + "/oauth2/v2.0/token";
        var resp = Http.PostAsync(tokUrl, new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", prov == "GOOGLE" ? ggClientId : msClientId),
            new KeyValuePair<string, string>("client_secret", prov == "GOOGLE" ? ggClientSecret : msClientSecret),
            new KeyValuePair<string, string>("refresh_token", refreshTok),
            new KeyValuePair<string, string>("grant_type", "refresh_token")
        })).GetAwaiter().GetResult();
        if (!resp.IsSuccessStatusCode) throw new InvalidOperationException("No se pudo renovar el token del correo institucional.");
        var tok = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
        string nuevo = tok.ContainsKey("access_token") ? Convert.ToString(tok["access_token"]) : "";
        int exp = tok.ContainsKey("expires_in") ? Convert.ToInt32(tok["expires_in"]) : 3600;
        if (!string.IsNullOrEmpty(nuevo))
        {
            using (var cmd = new SqlCommand("UPDATE dbo.LegalConfigSmtp SET AccessTokenCifrado = @A, ExpiraUtc = @E WHERE ConfigId = 1", con))
            {
                cmd.Parameters.AddWithValue("@A", ProtegerToken(nuevo));
                cmd.Parameters.AddWithValue("@E", DateTime.UtcNow.AddSeconds(Math.Max(300, exp - 120)));
                cmd.ExecuteNonQuery();
            }
        }
        return nuevo;
    }

    private static void GuardarOAuthInstitucional(SqlConnection con, string prov, string correo, string nombre, string accessToken, string refreshToken, int expiresIn)
    {
        DateTime expira = DateTime.UtcNow.AddSeconds(Math.Max(300, expiresIn - 120));
        using (var cmd = new SqlCommand(@"
            IF EXISTS (SELECT 1 FROM dbo.LegalConfigSmtp WHERE ConfigId = 1)
                UPDATE dbo.LegalConfigSmtp
                SET CorreoRemitente = @C,
                    NombreRemitente = COALESCE(NULLIF(NombreRemitente,''), @N),
                    ProveedorOAuth = @P, AccessTokenCifrado = @A,
                    RefreshTokenCifrado = CASE WHEN @R <> '' THEN @R ELSE RefreshTokenCifrado END,
                    ExpiraUtc = @E, FechaActualizacion = GETDATE()
                WHERE ConfigId = 1;
            ELSE
                INSERT INTO dbo.LegalConfigSmtp (ConfigId, Host, Puerto, CorreoRemitente, NombreRemitente, ClaveApp, UsarSsl, ProveedorOAuth, AccessTokenCifrado, RefreshTokenCifrado, ExpiraUtc)
                VALUES (1, '', 587, @C, @N, '', 1, @P, @A, @R, @E);", con))
        {
            cmd.Parameters.AddWithValue("@C", correo ?? "");
            cmd.Parameters.AddWithValue("@N", string.IsNullOrWhiteSpace(nombre) ? "Números - Asesoría Legal y Tributaria" : nombre);
            cmd.Parameters.AddWithValue("@P", prov);
            cmd.Parameters.AddWithValue("@A", ProtegerToken(accessToken));
            cmd.Parameters.AddWithValue("@R", ProtegerToken(refreshToken));
            cmd.Parameters.AddWithValue("@E", expira);
            cmd.ExecuteNonQuery();
        }
    }

    private static void RegistrarAuditoria(SqlConnection con, HttpContext ctx, string usr, string acc, string det)
    {
        try
        {
            string ip = ctx.Request.ServerVariables["HTTP_X_FORWARDED_FOR"] ?? ctx.Request.UserHostAddress ?? "";
            using (SqlCommand cmdA = new SqlCommand(
                "INSERT INTO dbo.LegalAuditoria (Usuario, Accion, Entidad, RegistroId, Detalle, IpCliente) VALUES (@U, @A, 'Configuración', 1, @D, @I)", con))
            {
                cmdA.Parameters.AddWithValue("@U", usr);
                cmdA.Parameters.AddWithValue("@A", acc);
                cmdA.Parameters.AddWithValue("@D", det ?? "");
                cmdA.Parameters.AddWithValue("@I", ip);
                cmdA.ExecuteNonQuery();
            }
        }
        catch { }
    }

    private static void ProbarCredencialesCorpMailKit(string correo, string clave)
    {
        string defImap = (ConfigurationManager.AppSettings["CorreoCorp:ImapHost"] ?? "").Trim();
        int defImapPort = 993;
        int.TryParse(ConfigurationManager.AppSettings["CorreoCorp:ImapPort"] ?? "993", out defImapPort);
        string defSmtp = (ConfigurationManager.AppSettings["CorreoCorp:SmtpHost"] ?? defImap).Trim();
        int defSmtpPort = 465;
        int.TryParse(ConfigurationManager.AppSettings["CorreoCorp:SmtpPort"] ?? "465", out defSmtpPort);
        string imapHost, smtpHost;
        int imapPort, smtpPort;
        LegalConexion.ResolverServidorCorreo(correo, defImap, defImapPort, defSmtp, defSmtpPort, out imapHost, out imapPort, out smtpHost, out smtpPort);
        if (string.IsNullOrEmpty(imapHost) || string.IsNullOrEmpty(smtpHost))
            throw new InvalidOperationException("El servidor de correo corporativo no está configurado en el servidor.");

        using (var imap = new MailKit.Net.Imap.ImapClient())
        {
            imap.Timeout = 15000;
            imap.SslProtocols = System.Security.Authentication.SslProtocols.Tls12;
            imap.Connect(imapHost, imapPort > 0 ? imapPort : 993, MailKit.Security.SecureSocketOptions.SslOnConnect);
            imap.Authenticate(correo, clave);
            imap.Disconnect(true);
        }
        using (var smtp = new MailKit.Net.Smtp.SmtpClient())
        {
            smtp.Timeout = 15000;
            smtp.SslProtocols = System.Security.Authentication.SslProtocols.Tls12;
            var secOpt = (smtpPort == 587) ? MailKit.Security.SecureSocketOptions.StartTls : MailKit.Security.SecureSocketOptions.SslOnConnect;
            smtp.Connect(smtpHost, smtpPort > 0 ? smtpPort : 465, secOpt);
            smtp.Authenticate(correo, clave);
            smtp.Disconnect(true);
        }
    }

    private static void ObtenerClavesCorp(out byte[] aesKey, out byte[] hmacKey)
    {
        string decHex = "", valHex = "";
        try
        {
            var cfg = System.Web.Configuration.WebConfigurationManager.OpenWebConfiguration("~");
            var mk = cfg.GetSection("system.web/machineKey") as System.Web.Configuration.MachineKeySection;
            if (mk != null) { decHex = mk.DecryptionKey ?? ""; valHex = mk.ValidationKey ?? ""; }
        }
        catch { }
        using (var sha = SHA256.Create())
        {
            aesKey = sha.ComputeHash(Encoding.UTF8.GetBytes("Legal.CorpMail.AES|" + decHex));
            hmacKey = sha.ComputeHash(Encoding.UTF8.GetBytes("Legal.CorpMail.HMAC|" + valHex));
        }
    }

    private static string ProtegerCredencialCorp(string plain)
    {
        if (string.IsNullOrEmpty(plain)) return "";
        byte[] aesKey, hmacKey;
        ObtenerClavesCorp(out aesKey, out hmacKey);
        using (var aes = Aes.Create())
        {
            aes.Key = aesKey;
            aes.GenerateIV();
            byte[] plainBytes = Encoding.UTF8.GetBytes(plain);
            byte[] cipherBytes;
            using (var enc = aes.CreateEncryptor())
                cipherBytes = enc.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
            byte[] combined = new byte[aes.IV.Length + cipherBytes.Length];
            Buffer.BlockCopy(aes.IV, 0, combined, 0, aes.IV.Length);
            Buffer.BlockCopy(cipherBytes, 0, combined, aes.IV.Length, cipherBytes.Length);
            byte[] tag;
            using (var hmac = new HMACSHA256(hmacKey))
                tag = hmac.ComputeHash(combined);
            byte[] finalBuf = new byte[combined.Length + tag.Length];
            Buffer.BlockCopy(combined, 0, finalBuf, 0, combined.Length);
            Buffer.BlockCopy(tag, 0, finalBuf, combined.Length, tag.Length);
            return "CORP_AES:" + Convert.ToBase64String(finalBuf);
        }
    }

    private static string DesprotegerCredencialCorp(string cipher)
    {
        if (string.IsNullOrEmpty(cipher) || !cipher.StartsWith("CORP_AES:", StringComparison.Ordinal)) return "";
        try
        {
            byte[] buf = Convert.FromBase64String(cipher.Substring(9));
            if (buf.Length < 49) return "";
            byte[] aesKey, hmacKey;
            ObtenerClavesCorp(out aesKey, out hmacKey);
            int dataLen = buf.Length - 32;
            byte[] combined = new byte[dataLen];
            Buffer.BlockCopy(buf, 0, combined, 0, dataLen);
            byte[] tag;
            using (var hmac = new HMACSHA256(hmacKey))
                tag = hmac.ComputeHash(combined);
            int diff = 0;
            for (int i = 0; i < 32; i++) diff |= (tag[i] ^ buf[dataLen + i]);
            if (diff != 0) return "";
            using (var aes = Aes.Create())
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

    private static void EscribirHtmlPopup(HttpContext context, bool ok, string prov, string correo, string mensaje)
    {
        context.Response.ContentType = "text/html; charset=utf-8";
        var js = new JavaScriptSerializer();
        string payload = js.Serialize(new { type = "legal-correo-oauth-done", ok = ok, prov = prov, correo = correo, mensaje = mensaje });
        context.Response.Write("<!DOCTYPE html><html><head><meta charset='utf-8'><title>Correo institucional</title></head>" +
            "<body style='font-family:Segoe UI,sans-serif;text-align:center;padding:36px;color:#0F172A;'>" +
            "<p>" + HttpUtility.HtmlEncode(mensaje) + "</p>" +
            "<script>if(window.opener){window.opener.postMessage(" + payload + ", window.location.origin);} window.close();</script>" +
            "</body></html>");
    }
}
