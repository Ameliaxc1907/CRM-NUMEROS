<%@ WebHandler Language="C#" Class="VincularCuentaOAuth" %>
<%@ Assembly Name="AspxMvc" %>
<%@ Assembly Name="System.Net.Http, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a" %>

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using AspxMvc.Legal.Datos;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class VincularCuentaOAuth : IHttpHandler, IRequiresSessionState
{
    private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

    static VincularCuentaOAuth()
    {
        try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
    }

    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext context)
    {
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        string op = (context.Request["op"] ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(op))
        {
            if (!string.IsNullOrEmpty(context.Request["state"]) && (!string.IsNullOrEmpty(context.Request["code"]) || !string.IsNullOrEmpty(context.Request["error"])))
                op = "callback";
            else
                op = "estado";
        }
        string usuario = context.Session != null
            ? Convert.ToString(context.Session["userName"] ?? context.Session["usuario"] ?? context.Session["userId"] ?? "").Trim()
            : "";

        if (string.IsNullOrEmpty(usuario))
        {
            if (op == "iniciar" || op == "callback")
            {
                EscribirHtmlPopup(context, false, "", "", "", "Tu sesión en Números - Asesoría Legal y Tributaria expiró. Inicia sesión nuevamente.");
                return;
            }
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.StatusCode = 401;
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión expirada." }));
            return;
        }

        try
        {
            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                AsegurarTabla(con);

                string msTenant, msClientId, msClientSecret, ggClientId, ggClientSecret;
                CargarCredencialesApp(con, out msTenant, out msClientId, out msClientSecret, out ggClientId, out ggClientSecret);

                if (op == "estado")
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    var ms = LeerEstadoCuenta(con, usuario, "MICROSOFT");
                    var gg = LeerEstadoCuenta(con, usuario, "GOOGLE");
                    var cp = LeerEstadoCuenta(con, usuario, "CORPORATIVO_IMAP");
                    string imapHost = (ConfigurationManager.AppSettings["CorreoCorp:ImapHost"] ?? "").Trim();
                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        usuario = usuario,
                        microsoft = new
                        {
                            conectado = ms.Conectado,
                            correo = ms.Correo,
                            nombre = ms.Nombre,
                            fecha = ms.Fecha,
                            appConfigurada = !string.IsNullOrEmpty(msClientId) && !string.IsNullOrEmpty(msClientSecret)
                        },
                        google = new
                        {
                            conectado = gg.Conectado,
                            correo = gg.Correo,
                            nombre = gg.Nombre,
                            fecha = gg.Fecha,
                            appConfigurada = !string.IsNullOrEmpty(ggClientId) && !string.IsNullOrEmpty(ggClientSecret)
                        },
                        corporativo = new
                        {
                            conectado = cp.Conectado,
                            correo = cp.Correo,
                            nombre = cp.Nombre,
                            fecha = cp.Fecha,
                            appConfigurada = !string.IsNullOrEmpty(imapHost)
                        }
                    }));
                    return;
                }

                if (op == "iniciar")
                {
                    string prov = (context.Request["prov"] ?? "").Trim().ToUpperInvariant();
                    if (prov != "MICROSOFT" && prov != "GOOGLE" && prov != "ONEDRIVE_LEGAL")
                    {
                        EscribirHtmlPopup(context, false, prov, "", "", "Proveedor OAuth no válido.");
                        return;
                    }

                    string redirectUri = prov == "ONEDRIVE_LEGAL" ? ObtenerRedirectUriSinQuery(context) : ObtenerRedirectUri(context);
                    string state = GenerarStateSeguro();
                    context.Session["LegalOAuthState"] = state;
                    context.Session["LegalOAuthProv"] = prov;

                    string alcance = (context.Request["alcance"] ?? "ambos").Trim().ToLowerInvariant();
                    if (prov == "MICROSOFT" || prov == "ONEDRIVE_LEGAL")
                    {
                        if (string.IsNullOrEmpty(msClientId) || string.IsNullOrEmpty(msClientSecret))
                        {
                            EscribirHtmlPopup(context, false, prov, "", "",
                                "La integración con Microsoft aún no está habilitada por la administración.");
                            return;
                        }
                        string tenant = prov == "ONEDRIVE_LEGAL" ? "common" : (string.IsNullOrEmpty(msTenant) ? "common" : msTenant);
                        string msScopeStr = prov == "ONEDRIVE_LEGAL"
                            ? "openid profile email offline_access User.Read Files.ReadWrite"
                            : (alcance == "calendario"
                                ? "openid profile email offline_access User.Read Calendars.ReadWrite OnlineMeetings.ReadWrite"
                                : (alcance == "correo"
                                    ? "openid profile email offline_access User.Read Mail.Read Mail.Send"
                                    : "openid profile email offline_access User.Read Calendars.ReadWrite OnlineMeetings.ReadWrite Mail.Read Mail.Send"));
                        string scopes = Uri.EscapeDataString(msScopeStr);
                        string url = "https://login.microsoftonline.com/" + Uri.EscapeDataString(tenant) +
                                     "/oauth2/v2.0/authorize?client_id=" + Uri.EscapeDataString(msClientId) +
                                     "&response_type=code" +
                                     "&redirect_uri=" + Uri.EscapeDataString(redirectUri) +
                                     "&response_mode=query" +
                                     "&scope=" + scopes +
                                     "&state=" + Uri.EscapeDataString(state) +
                                     "&prompt=select_account";
                        context.Response.Redirect(url, false);
                        context.ApplicationInstance.CompleteRequest();
                        return;
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(ggClientId) || string.IsNullOrEmpty(ggClientSecret))
                        {
                            EscribirHtmlPopup(context, false, prov, "", "",
                                "La integración con Google aún no está habilitada por la administración.");
                            return;
                        }
                        string ggScopeStr = alcance == "calendario"
                            ? "openid email profile https://www.googleapis.com/auth/calendar"
                            : (alcance == "correo"
                                ? "openid email profile https://www.googleapis.com/auth/gmail.send https://www.googleapis.com/auth/gmail.readonly"
                                : "openid email profile https://www.googleapis.com/auth/calendar https://www.googleapis.com/auth/gmail.send https://www.googleapis.com/auth/gmail.readonly");
                        string scopes = Uri.EscapeDataString(ggScopeStr);
                        string url = "https://accounts.google.com/o/oauth2/v2/auth?client_id=" + Uri.EscapeDataString(ggClientId) +
                                     "&response_type=code" +
                                     "&redirect_uri=" + Uri.EscapeDataString(redirectUri) +
                                     "&scope=" + scopes +
                                     "&access_type=offline" +
                                     "&prompt=consent select_account" +
                                     "&state=" + Uri.EscapeDataString(state);
                        context.Response.Redirect(url, false);
                        context.ApplicationInstance.CompleteRequest();
                        return;
                    }
                }

                if (op == "callback")
                {
                    string err = (context.Request["error"] ?? "").Trim();
                    if (!string.IsNullOrEmpty(err))
                    {
                        string desc = (context.Request["error_description"] ?? err).Trim();
                        EscribirHtmlPopup(context, false, "", "", "", "Autorización cancelada o rechazada: " + desc);
                        return;
                    }

                    string stateRec = (context.Request["state"] ?? "").Trim();
                    string stateSes = Convert.ToString(context.Session["LegalOAuthState"] ?? "");
                    string prov = Convert.ToString(context.Session["LegalOAuthProv"] ?? "").ToUpperInvariant();
                    context.Session.Remove("LegalOAuthState");
                    context.Session.Remove("LegalOAuthProv");

                    if (string.IsNullOrEmpty(stateRec) || !string.Equals(stateRec, stateSes, StringComparison.Ordinal) || (prov != "MICROSOFT" && prov != "GOOGLE" && prov != "ONEDRIVE_LEGAL"))
                    {
                        EscribirHtmlPopup(context, false, prov, "", "", "Validación de seguridad (state CSRF) inválida o expirada. Intenta nuevamente.");
                        return;
                    }

                    string code = (context.Request["code"] ?? "").Trim();
                    if (string.IsNullOrEmpty(code))
                    {
                        EscribirHtmlPopup(context, false, prov, "", "", "No se recibió el código de autorización.");
                        return;
                    }

                    string redirectUri = prov == "ONEDRIVE_LEGAL" ? ObtenerRedirectUriSinQuery(context) : ObtenerRedirectUri(context);
                    string accessToken, refreshToken, correo, nombre;
                    int expiresIn;

                    if (prov == "MICROSOFT" || prov == "ONEDRIVE_LEGAL")
                    {
                        string tenant = prov == "ONEDRIVE_LEGAL" ? "common" : (string.IsNullOrEmpty(msTenant) ? "common" : msTenant);
                        IntercambiarTokenMicrosoft(tenant, msClientId, msClientSecret, code, redirectUri,
                            out accessToken, out refreshToken, out expiresIn, out correo, out nombre);
                    }
                    else
                    {
                        IntercambiarTokenGoogle(ggClientId, ggClientSecret, code, redirectUri,
                            out accessToken, out refreshToken, out expiresIn, out correo, out nombre);
                    }

                    string usuarioDestino = prov == "ONEDRIVE_LEGAL" ? "__LEGAL_ONEDRIVE__" : usuario;
                    GuardarVinculacion(con, usuarioDestino, prov, correo, nombre, accessToken, refreshToken, expiresIn);
                    RegistrarAuditoria(con, context, usuario, "OAUTH_VINCULAR", prov + ": " + correo);
                    EscribirHtmlPopup(context, true, prov, correo, nombre, "Cuenta vinculada correctamente.");
                    return;
                }

                if (op == "vincular_corp")
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    if (!string.Equals(context.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
                    {
                        context.Response.StatusCode = 405;
                        context.Response.Write(js.Serialize(new { success = false, error = "Método no permitido." }));
                        return;
                    }
                    if (context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated &&
                        (context.User.IsInRole("SoloLectura") || context.User.IsInRole("ReadOnly")))
                        throw new UnauthorizedAccessException("Tu rol no tiene permisos para vincular cuentas.");

                    string correo = (context.Request.Form["correo"] ?? "").Trim();
                    string clave = (context.Request.Form["clave"] ?? "");
                    if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(clave))
                        throw new InvalidOperationException("Ingresa tu correo corporativo y contraseña.");

                    ValidarCorreoCorporativo(correo);
                    ProbarAutenticacionCorporativa(correo, clave);

                    string enc = ProtegerCredencialCorp(clave);
                    using (var cmd = new SqlCommand(@"
                        IF EXISTS (SELECT 1 FROM dbo.LegalCuentasOAuth WHERE UsuarioLogin = @U AND Proveedor = 'CORPORATIVO_IMAP')
                            UPDATE dbo.LegalCuentasOAuth
                            SET CorreoVinculado = @C, NombreVinculado = @N, AccessToken = @A, RefreshToken = '',
                                ExpiraUtc = '2099-12-31', FechaVinculacion = GETUTCDATE(), Activo = 1
                            WHERE UsuarioLogin = @U AND Proveedor = 'CORPORATIVO_IMAP';
                        ELSE
                            INSERT INTO dbo.LegalCuentasOAuth (UsuarioLogin, Proveedor, CorreoVinculado, NombreVinculado, AccessToken, RefreshToken, ExpiraUtc, Activo)
                            VALUES (@U, 'CORPORATIVO_IMAP', @C, @N, @A, '', '2099-12-31', 1);", con))
                    {
                        cmd.Parameters.AddWithValue("@U", usuario);
                        cmd.Parameters.AddWithValue("@C", correo);
                        cmd.Parameters.AddWithValue("@N", usuario);
                        cmd.Parameters.AddWithValue("@A", enc);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, "CORP_VINCULAR", "CORPORATIVO_IMAP · " + correo);
                    context.Response.Write(js.Serialize(new { success = true, correo = correo }));
                    return;
                }

                if (op == "desvincular")
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    if (!string.Equals(context.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
                    {
                        context.Response.StatusCode = 405;
                        context.Response.Write(js.Serialize(new { success = false, error = "Método no permitido." }));
                        return;
                    }
                    string prov = (context.Request["prov"] ?? "").Trim().ToUpperInvariant();
                    if (prov != "MICROSOFT" && prov != "GOOGLE" && prov != "CORPORATIVO_IMAP")
                        throw new InvalidOperationException("Proveedor inválido.");

                    using (var cmd = new SqlCommand(@"
                        UPDATE dbo.LegalCuentasOAuth
                        SET Activo = 0, AccessToken = '', RefreshToken = ''
                        WHERE UsuarioLogin = @U AND Proveedor = @P", con))
                    {
                        cmd.Parameters.AddWithValue("@U", usuario);
                        cmd.Parameters.AddWithValue("@P", prov);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, "OAUTH_DESVINCULAR", prov);
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                throw new InvalidOperationException("Operación no reconocida.");
            }
        }
        catch (Exception ex)
        {
            if (op == "iniciar" || op == "callback")
            {
                EscribirHtmlPopup(context, false, "", "", "", ex.Message);
                return;
            }
            context.Response.TrySkipIisCustomErrors = true;
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.StatusCode = 200;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
    }

    private sealed class CuentaEstado
    {
        public bool Conectado;
        public string Correo = "";
        public string Nombre = "";
        public string Fecha = "";
    }

    private static volatile bool _tokensMigrados = false;

    private static void AsegurarTabla(SqlConnection con)
    {
        using (var cmd = new SqlCommand(@"
            IF OBJECT_ID('dbo.LegalCuentasOAuth', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LegalCuentasOAuth (
                    CuentaId INT IDENTITY(1,1) PRIMARY KEY,
                    UsuarioLogin NVARCHAR(120) NOT NULL,
                    Proveedor NVARCHAR(30) NOT NULL,
                    CorreoVinculado NVARCHAR(180) NULL,
                    NombreVinculado NVARCHAR(180) NULL,
                    AccessToken NVARCHAR(MAX) NULL,
                    RefreshToken NVARCHAR(MAX) NULL,
                    ExpiraUtc DATETIME NULL,
                    FechaVinculacion DATETIME NOT NULL DEFAULT GETUTCDATE(),
                    Activo BIT NOT NULL DEFAULT 1
                );
                CREATE UNIQUE INDEX UX_LegalCuentasOAuth_UsuProv ON dbo.LegalCuentasOAuth(UsuarioLogin, Proveedor);
            END", con))
        {
            cmd.ExecuteNonQuery();
        }
        if (!_tokensMigrados)
        {
            MigrarTokensPlanosSiExisten(con);
            _tokensMigrados = true;
        }
    }

    private static void MigrarTokensPlanosSiExisten(SqlConnection con)
    {
        try
        {
            var pendientes = new List<Tuple<int, string, string>>();
            using (var cmd = new SqlCommand(@"
                SELECT CuentaId, ISNULL(AccessToken,''), ISNULL(RefreshToken,'')
                FROM dbo.LegalCuentasOAuth
                WHERE Proveedor <> 'CORPORATIVO_IMAP'
                  AND ((ISNULL(AccessToken,'') <> '' AND AccessToken NOT LIKE 'ENC:%' AND AccessToken NOT LIKE 'CORP_AES:%')
                    OR (ISNULL(RefreshToken,'') <> '' AND RefreshToken NOT LIKE 'ENC:%' AND RefreshToken NOT LIKE 'CORP_AES:%'))", con))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                    pendientes.Add(Tuple.Create(r.GetInt32(0), r.GetString(1), r.GetString(2)));
            }
            foreach (var p in pendientes)
            {
                string encA = (!string.IsNullOrEmpty(p.Item2) && !p.Item2.StartsWith("ENC:", StringComparison.Ordinal))
                    ? ProtegerTokenPersonal(p.Item2) : p.Item2;
                string encR = (!string.IsNullOrEmpty(p.Item3) && !p.Item3.StartsWith("ENC:", StringComparison.Ordinal))
                    ? ProtegerTokenPersonal(p.Item3) : p.Item3;
                using (var upd = new SqlCommand("UPDATE dbo.LegalCuentasOAuth SET AccessToken = @A, RefreshToken = @R WHERE CuentaId = @Id", con))
                {
                    upd.Parameters.AddWithValue("@A", encA);
                    upd.Parameters.AddWithValue("@R", encR);
                    upd.Parameters.AddWithValue("@Id", p.Item1);
                    upd.ExecuteNonQuery();
                }
            }
            if (pendientes.Count > 0)
            {
                using (var aud = new SqlCommand("INSERT INTO dbo.LegalAuditoria (Usuario, Modulo, Accion, Entidad, RegistroId, Detalle, IpCliente) VALUES ('SISTEMA', 'LEGAL', 'MIGRAR_CIFRADO_TOKENS', 'LegalCuentasOAuth', @C, 'Tokens personales migrados a cifrado', '127.0.0.1')", con))
                {
                    aud.Parameters.AddWithValue("@C", pendientes.Count);
                    aud.ExecuteNonQuery();
                }
            }
        }
        catch { }
    }

    private static void CargarCredencialesApp(SqlConnection con, out string msTenant, out string msClientId, out string msClientSecret, out string ggClientId, out string ggClientSecret)
    {
        msTenant = (ConfigurationManager.AppSettings["OAuth:MicrosoftTenantId"] ?? "").Trim();
        msClientId = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientId"] ?? "").Trim();
        msClientSecret = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientSecret"] ?? "").Trim();
        ggClientId = (ConfigurationManager.AppSettings["OAuth:GoogleClientId"] ?? "").Trim();
        ggClientSecret = (ConfigurationManager.AppSettings["OAuth:GoogleClientSecret"] ?? "").Trim();

        try
        {
            using (var cmd = new SqlCommand(@"
                IF OBJECT_ID('dbo.LegalConfigVideo', 'U') IS NOT NULL
                    SELECT TOP 1 ISNULL(TeamsTenantId,''), ISNULL(TeamsClientId,''), ISNULL(TeamsClientSecret,'') FROM dbo.LegalConfigVideo WHERE ConfigId = 1", con))
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    if (string.IsNullOrEmpty(msTenant)) msTenant = r.GetString(0).Trim();
                    if (string.IsNullOrEmpty(msClientId)) msClientId = r.GetString(1).Trim();
                    if (string.IsNullOrEmpty(msClientSecret)) msClientSecret = r.GetString(2).Trim();
                }
            }
        }
        catch { }
    }

    private static CuentaEstado LeerEstadoCuenta(SqlConnection con, string usuario, string prov)
    {
        var est = new CuentaEstado();
        using (var cmd = new SqlCommand(@"
            SELECT TOP 1 ISNULL(CorreoVinculado,''), ISNULL(NombreVinculado,''), FechaVinculacion, ISNULL(Activo,0)
            FROM dbo.LegalCuentasOAuth
            WHERE UsuarioLogin = @U AND Proveedor = @P", con))
        {
            cmd.Parameters.AddWithValue("@U", usuario);
            cmd.Parameters.AddWithValue("@P", prov);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read() && Convert.ToBoolean(r[3]))
                {
                    est.Conectado = true;
                    est.Correo = Convert.ToString(r[0] ?? "");
                    est.Nombre = Convert.ToString(r[1] ?? "");
                    if (r[2] != DBNull.Value)
                        est.Fecha = Convert.ToDateTime(r[2]).ToLocalTime().ToString("dd/MM/yyyy HH:mm");
                }
            }
        }
        return est;
    }

    private static string ObtenerRedirectUri(HttpContext context)
    {
        Uri req = context.Request.Url;
        string proto = (context.Request.Headers["X-Forwarded-Proto"] ?? "").Split(',')[0].Trim().ToLowerInvariant();
        string scheme = (proto == "https" || proto == "http") ? proto : req.Scheme;
        string appPath = context.Request.ApplicationPath ?? "/";
        if (!appPath.EndsWith("/")) appPath += "/";
        return scheme + "://" + req.Authority + appPath + "Legal/VincularCuentaOAuth.ashx?op=callback";
    }

    private static string ObtenerRedirectUriSinQuery(HttpContext context)
    {
        Uri req = context.Request.Url;
        string proto = (context.Request.Headers["X-Forwarded-Proto"] ?? "").Split(',')[0].Trim().ToLowerInvariant();
        string scheme = (proto == "https" || proto == "http") ? proto : req.Scheme;
        string appPath = context.Request.ApplicationPath ?? "/";
        if (!appPath.EndsWith("/")) appPath += "/";
        return scheme + "://" + req.Authority + appPath + "Legal/VincularCuentaOAuth.ashx";
    }

    private static string GenerarStateSeguro()
    {
        byte[] bytes = new byte[16];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(bytes);
        }
        var sb = new StringBuilder(32);
        foreach (byte b in bytes) sb.Append(b.ToString("x2"));
        return sb.ToString();
    }

    private static void IntercambiarTokenMicrosoft(string tenant, string clientId, string clientSecret, string code, string redirectUri,
        out string accessToken, out string refreshToken, out int expiresIn, out string correo, out string nombre)
    {
        var js = new JavaScriptSerializer();
        var form = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", clientId),
            new KeyValuePair<string, string>("client_secret", clientSecret),
            new KeyValuePair<string, string>("code", code),
            new KeyValuePair<string, string>("redirect_uri", redirectUri),
            new KeyValuePair<string, string>("grant_type", "authorization_code")
        });

        var resp = Http.PostAsync("https://login.microsoftonline.com/" + Uri.EscapeDataString(tenant) + "/oauth2/v2.0/token", form).GetAwaiter().GetResult();
        string body = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("Microsoft OAuth error: " + body);

        var tok = js.Deserialize<Dictionary<string, object>>(body);
        accessToken = tok.ContainsKey("access_token") ? Convert.ToString(tok["access_token"]) : "";
        refreshToken = tok.ContainsKey("refresh_token") ? Convert.ToString(tok["refresh_token"]) : "";
        expiresIn = tok.ContainsKey("expires_in") ? Convert.ToInt32(tok["expires_in"]) : 3600;

        correo = ""; nombre = "";
        using (var req = new HttpRequestMessage(HttpMethod.Get, "https://graph.microsoft.com/v1.0/me"))
        {
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            var meResp = Http.SendAsync(req).GetAwaiter().GetResult();
            if (meResp.IsSuccessStatusCode)
            {
                var me = js.Deserialize<Dictionary<string, object>>(meResp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                nombre = me.ContainsKey("displayName") ? Convert.ToString(me["displayName"] ?? "") : "";
                correo = me.ContainsKey("mail") && me["mail"] != null ? Convert.ToString(me["mail"])
                       : (me.ContainsKey("userPrincipalName") ? Convert.ToString(me["userPrincipalName"] ?? "") : "");
            }
        }
    }

    private static void IntercambiarTokenGoogle(string clientId, string clientSecret, string code, string redirectUri,
        out string accessToken, out string refreshToken, out int expiresIn, out string correo, out string nombre)
    {
        var js = new JavaScriptSerializer();
        var form = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", clientId),
            new KeyValuePair<string, string>("client_secret", clientSecret),
            new KeyValuePair<string, string>("code", code),
            new KeyValuePair<string, string>("redirect_uri", redirectUri),
            new KeyValuePair<string, string>("grant_type", "authorization_code")
        });

        var resp = Http.PostAsync("https://oauth2.googleapis.com/token", form).GetAwaiter().GetResult();
        string body = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("Google OAuth error: " + body);

        var tok = js.Deserialize<Dictionary<string, object>>(body);
        accessToken = tok.ContainsKey("access_token") ? Convert.ToString(tok["access_token"]) : "";
        refreshToken = tok.ContainsKey("refresh_token") ? Convert.ToString(tok["refresh_token"]) : "";
        expiresIn = tok.ContainsKey("expires_in") ? Convert.ToInt32(tok["expires_in"]) : 3600;

        correo = ""; nombre = "";
        using (var req = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v2/userinfo"))
        {
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            var meResp = Http.SendAsync(req).GetAwaiter().GetResult();
            if (meResp.IsSuccessStatusCode)
            {
                var me = js.Deserialize<Dictionary<string, object>>(meResp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                correo = me.ContainsKey("email") ? Convert.ToString(me["email"] ?? "") : "";
                nombre = me.ContainsKey("name") ? Convert.ToString(me["name"] ?? "") : "";
            }
        }
    }

    private static string ProtegerTokenPersonal(string plain)
    {
        if (string.IsNullOrEmpty(plain)) return "";
        byte[] prot = System.Web.Security.MachineKey.Protect(Encoding.UTF8.GetBytes(plain), "Legal.Personal.OAuthToken");
        return "ENC:" + HttpServerUtility.UrlTokenEncode(prot);
    }

    private static void GuardarVinculacion(SqlConnection con, string usuario, string prov, string correo, string nombre, string accessToken, string refreshToken, int expiresIn)
    {
        DateTime expiraUtc = DateTime.UtcNow.AddSeconds(Math.Max(60, expiresIn));
        string encAccess = ProtegerTokenPersonal(accessToken);
        string encRefresh = ProtegerTokenPersonal(refreshToken);
        using (var cmd = new SqlCommand(@"
            IF EXISTS (SELECT 1 FROM dbo.LegalCuentasOAuth WHERE UsuarioLogin = @U AND Proveedor = @P)
            BEGIN
                UPDATE dbo.LegalCuentasOAuth
                SET CorreoVinculado = @C,
                    NombreVinculado = @N,
                    AccessToken = @A,
                    RefreshToken = CASE WHEN @R <> '' THEN @R ELSE RefreshToken END,
                    ExpiraUtc = @E,
                    FechaVinculacion = GETUTCDATE(),
                    Activo = 1
                WHERE UsuarioLogin = @U AND Proveedor = @P
            END
            ELSE
            BEGIN
                INSERT INTO dbo.LegalCuentasOAuth (UsuarioLogin, Proveedor, CorreoVinculado, NombreVinculado, AccessToken, RefreshToken, ExpiraUtc, Activo)
                VALUES (@U, @P, @C, @N, @A, @R, @E, 1)
            END", con))
        {
            cmd.Parameters.AddWithValue("@U", usuario);
            cmd.Parameters.AddWithValue("@P", prov);
            cmd.Parameters.AddWithValue("@C", correo ?? "");
            cmd.Parameters.AddWithValue("@N", nombre ?? "");
            cmd.Parameters.AddWithValue("@A", encAccess);
            cmd.Parameters.AddWithValue("@R", encRefresh);
            cmd.Parameters.AddWithValue("@E", expiraUtc);
            cmd.ExecuteNonQuery();
        }
    }

    private static void ValidarCorreoCorporativo(string correo)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(correo ?? "", @"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$"))
            throw new InvalidOperationException("Ingresa un correo válido.");
        string dom = (ConfigurationManager.AppSettings["CorreoCorp:DominioPermitido"] ?? "").Trim();
        if (!string.IsNullOrEmpty(dom) && !correo.Trim().EndsWith("@" + dom, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Utiliza tu correo corporativo @" + dom + ".");
    }

    private static void ProbarAutenticacionCorporativa(string correo, string clave)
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

        CorreoCorpHelper.ProbarCredenciales(imapHost, imapPort, smtpHost, smtpPort, correo, clave);
    }

    private static string ProtegerCredencialCorp(string plain)
    {
        if (string.IsNullOrEmpty(plain)) return "";
        string decHex = "", valHex = "";
        try
        {
            var cfg = System.Web.Configuration.WebConfigurationManager.OpenWebConfiguration("~");
            var mk = cfg.GetSection("system.web/machineKey") as System.Web.Configuration.MachineKeySection;
            if (mk != null) { decHex = mk.DecryptionKey ?? ""; valHex = mk.ValidationKey ?? ""; }
        }
        catch { }
        byte[] aesKey, hmacKey;
        using (var sha = SHA256.Create())
        {
            aesKey = sha.ComputeHash(Encoding.UTF8.GetBytes("Legal.CorpMail.AES|" + decHex));
            hmacKey = sha.ComputeHash(Encoding.UTF8.GetBytes("Legal.CorpMail.HMAC|" + valHex));
        }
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

    private static void RegistrarAuditoria(SqlConnection con, HttpContext ctx, string usuario, string accion, string detalle)
    {
        try
        {
            using (var cmd = new SqlCommand(@"
                IF OBJECT_ID('dbo.LegalAuditoria', 'U') IS NOT NULL
                    INSERT INTO dbo.LegalAuditoria (Usuario, Modulo, Accion, Entidad, RegistroId, Detalle, IpCliente)
                    VALUES (@U, 'LEGAL', @A, 'LegalCuentasOAuth', 0, @D, @Ip)", con))
            {
                cmd.Parameters.AddWithValue("@U", usuario);
                cmd.Parameters.AddWithValue("@A", accion);
                cmd.Parameters.AddWithValue("@D", detalle ?? "");
                cmd.Parameters.AddWithValue("@Ip", ctx.Request.UserHostAddress ?? "");
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }

    private static void EscribirHtmlPopup(HttpContext context, bool ok, string prov, string correo, string nombre, string mensaje)
    {
        context.Response.ContentType = "text/html; charset=utf-8";
        var js = new JavaScriptSerializer();
        string payloadJson = js.Serialize(new
        {
            type = "legal-oauth-done",
            ok = ok,
            prov = prov ?? "",
            correo = correo ?? "",
            nombre = nombre ?? "",
            mensaje = mensaje ?? ""
        });
        string html = "<!DOCTYPE html><html><head><meta charset='utf-8'><title>Vinculación de cuenta</title>" +
            "<style>body{font-family:'Segoe UI',system-ui,sans-serif;background:#f4f7fb;color:#16222f;display:flex;align-items:center;justify-content:center;min-height:100vh;margin:0;padding:20px;}" +
            ".card{background:#fff;border:1px solid #dde3ea;border-radius:14px;padding:24px;max-width:420px;width:100%;text-align:center;box-shadow:0 8px 24px rgba(13,39,68,.08);}" +
            "h2{margin:0 0 8px;font-size:18px;color:#0d2744;}p{margin:0 0 16px;font-size:14px;color:#4a5a6b;line-height:1.5;}" +
            "button{background:#0d2744;color:#fff;border:none;border-radius:8px;padding:9px 18px;font-size:13.5px;font-weight:600;cursor:pointer;}</style></head><body>" +
            "<div class='card'><h2>" + (ok ? "Cuenta vinculada" : "Aviso de vinculación") + "</h2>" +
            "<p>" + HttpUtility.HtmlEncode(mensaje) + "</p>" +
            "<button type='button' onclick='window.close()'>Cerrar ventana</button></div>" +
            "<script>try{if(window.opener&&!window.opener.closed){window.opener.postMessage(" + payloadJson + ", window.location.origin);}}catch(e){}" +
            (ok ? "setTimeout(function(){window.close();}, 1200);" : "") +
            "</script></body></html>";
        context.Response.Write(html);
    }
}
