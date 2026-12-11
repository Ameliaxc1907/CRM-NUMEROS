<%@ WebHandler Language="C#" Class="SatjeOperacion" %>
<%@ Assembly Name="AspxMvc" %>

using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using AspxMvc.Legal.Datos;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Security;
using System.Web.SessionState;
using MimeKit;

public class SatjeOperacion : IHttpHandler, IRequiresSessionState
{
    private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };

    static SatjeOperacion()
    {
        try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
    }

    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext context)
    {
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        string op = (context.Request["op"] ?? "estado").Trim().ToLowerInvariant();
        string usuario = context.Session != null
            ? Convert.ToString(context.Session["userName"] ?? context.Session["usuario"] ?? context.Session["userId"] ?? "").Trim()
            : "";

        if (string.IsNullOrEmpty(usuario))
        {
            if (op == "iniciar" || op == "callback")
            {
                EscribirHtmlPopup(context, false, "", "", "Tu sesión en Números - Asesoría Legal y Tributaria expiró. Inicia sesión nuevamente.");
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
                AsegurarTablasSatje(con);

                string msTenant, msClientId, msClientSecret, ggClientId, ggClientSecret;
                CargarCredencialesApp(con, out msTenant, out msClientId, out msClientSecret, out ggClientId, out ggClientSecret);

                if (op == "estado")
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    var cfg = LeerConfigSatje(con);
                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        casillero = cfg.Casillero,
                        correoConfigurado = cfg.CorreoConfigurado,
                        activo = cfg.Activo,
                        proveedor = cfg.Proveedor,
                        correoVinculado = cfg.CorreoVinculado,
                        conectado = cfg.Conectado,
                        syncAutomatica = cfg.SyncAutomatica,
                        ultimaSincronizacion = cfg.UltimaSincronizacion.HasValue ? cfg.UltimaSincronizacion.Value.ToString("dd/MM/yyyy HH:mm") : "",
                        ultimoError = cfg.UltimoError,
                        googleAppOk = !string.IsNullOrEmpty(ggClientId) && !string.IsNullOrEmpty(ggClientSecret),
                        microsoftAppOk = !string.IsNullOrEmpty(msClientId) && !string.IsNullOrEmpty(msClientSecret)
                    }));
                    return;
                }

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
                    context.Session["LegalSatjeOAuthState"] = state;
                    context.Session["LegalSatjeOAuthProv"] = prov;

                    if (prov == "MICROSOFT")
                    {
                        if (string.IsNullOrEmpty(msClientId) || string.IsNullOrEmpty(msClientSecret))
                        {
                            EscribirHtmlPopup(context, false, prov, "", "La aplicación Microsoft 365 institucional no está configurada en el servidor.");
                            return;
                        }
                        string tenant = string.IsNullOrEmpty(msTenant) ? "common" : msTenant;
                        string scopes = Uri.EscapeDataString("openid profile email offline_access User.Read Mail.Read");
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
                            EscribirHtmlPopup(context, false, prov, "", "La aplicación Google Workspace institucional no está configurada en el servidor.");
                            return;
                        }
                        string scopes = Uri.EscapeDataString("openid email profile https://www.googleapis.com/auth/gmail.readonly");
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
                    string code = (context.Request["code"] ?? "").Trim();
                    string state = (context.Request["state"] ?? "").Trim();
                    string expectedState = Convert.ToString(context.Session["LegalSatjeOAuthState"] ?? "");
                    string prov = Convert.ToString(context.Session["LegalSatjeOAuthProv"] ?? "").ToUpperInvariant();
                    context.Session.Remove("LegalSatjeOAuthState");
                    context.Session.Remove("LegalSatjeOAuthProv");

                    if (!string.IsNullOrEmpty(err))
                    {
                        EscribirHtmlPopup(context, false, prov, "", "Autorización cancelada o denegada (" + err + ").");
                        return;
                    }
                    if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state) || !string.Equals(state, expectedState, StringComparison.Ordinal))
                    {
                        EscribirHtmlPopup(context, false, prov, "", "Validación de seguridad OAuth inválida. Inténtalo nuevamente.");
                        return;
                    }

                    string redirectUri = ObtenerRedirectUri(context);
                    string accessToken, refreshToken, correo;
                    int expiresIn;
                    if (prov == "MICROSOFT")
                        IntercambiarCodigoMicrosoft(msTenant, msClientId, msClientSecret, code, redirectUri, out accessToken, out refreshToken, out expiresIn, out correo);
                    else
                        IntercambiarCodigoGoogle(ggClientId, ggClientSecret, code, redirectUri, out accessToken, out refreshToken, out expiresIn, out correo);

                    GuardarOAuthSatje(con, prov, correo, accessToken, refreshToken, expiresIn);
                    RegistrarAuditoria(con, context, usuario, "VINCULAR_SATJE_OAUTH", "LegalConfigSatje", 1, prov + " · " + correo);
                    EscribirHtmlPopup(context, true, prov, correo, "Buzón SATJE autorizado correctamente.");
                    return;
                }

                context.Response.ContentType = "application/json; charset=utf-8";

                if (op == "listar")
                {
                    var items = ListarNotificaciones(con);
                    context.Response.Write(js.Serialize(new { success = true, notificaciones = items }));
                    return;
                }

                if (context.Request.HttpMethod != "POST")
                {
                    context.Response.StatusCode = 405;
                    context.Response.Write(js.Serialize(new { success = false, error = "Método no permitido." }));
                    return;
                }

                if (!PuedeOperar(context.User))
                    throw new UnauthorizedAccessException("Tu rol no tiene permisos para modificar la configuración o plazos SATJE.");

                if (op == "vincular_corp")
                {
                    string correo = (context.Request.Form["correo"] ?? "").Trim();
                    string clave = (context.Request.Form["clave"] ?? "");
                    if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(clave))
                        throw new InvalidOperationException("Ingresa el correo corporativo y su contraseña.");
                    if (string.Equals(correo, "abgnumber7@gmail.com", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("No se permiten cuentas de prueba.");
                    string dom = (ConfigurationManager.AppSettings["CorreoCorp:DominioPermitido"] ?? "").Trim();
                    if (!string.IsNullOrEmpty(dom) && !correo.EndsWith("@" + dom, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Ingresa una cuenta corporativa @" + dom + ".");

                    ProbarImapSatjeCorp(correo, clave);
                    string enc = ProtegerToken(clave);
                    using (var cmd = new SqlCommand(@"
                        IF EXISTS (SELECT 1 FROM dbo.LegalConfigSatje WHERE ConfigId = 1)
                            UPDATE dbo.LegalConfigSatje
                            SET ProveedorOAuth = 'CORPORATIVO_IMAP', CorreoVinculado = @C,
                                CorreoNotificaciones = COALESCE(NULLIF(CorreoNotificaciones,''), @C),
                                AccessTokenCifrado = NULL, RefreshTokenCifrado = NULL, ExpiraUtc = NULL,
                                ClaveCifradaCorp = @K, Activo = 1, UltimoError = NULL, FechaActualizacion = GETDATE()
                            WHERE ConfigId = 1;
                        ELSE
                            INSERT INTO dbo.LegalConfigSatje (ConfigId, CorreoNotificaciones, Activo, ProveedorOAuth, CorreoVinculado, ClaveCifradaCorp)
                            VALUES (1, @C, 1, 'CORPORATIVO_IMAP', @C, @K);", con))
                    {
                        cmd.Parameters.AddWithValue("@C", correo);
                        cmd.Parameters.AddWithValue("@K", enc);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, "VINCULAR_SATJE_CORP", "LegalConfigSatje", 1, "CORPORATIVO_IMAP · " + correo);
                    context.Response.Write(js.Serialize(new { success = true, correo = correo }));
                    return;
                }

                if (op == "desvincular")
                {
                    using (var cmd = new SqlCommand(@"
                        IF EXISTS (SELECT 1 FROM dbo.LegalConfigSatje WHERE ConfigId = 1)
                            UPDATE dbo.LegalConfigSatje
                            SET ProveedorOAuth = NULL, CorreoVinculado = NULL, AccessTokenCifrado = NULL, RefreshTokenCifrado = NULL,
                                ClaveCifradaCorp = NULL, ExpiraUtc = NULL, Activo = 0, UltimoError = NULL, FechaActualizacion = GETDATE()
                            WHERE ConfigId = 1;", con))
                    {
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, "DESVINCULAR_SATJE_OAUTH", "LegalConfigSatje", 1, "Buzón institucional desvinculado");
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                if (op == "probar")
                {
                    var cfg = LeerConfigSatje(con);
                    if (!cfg.Conectado)
                        throw new InvalidOperationException("Primero autoriza el buzón institucional SATJE.");

                    if (cfg.Proveedor == "CORPORATIVO_IMAP")
                    {
                        ProbarImapSatjeCorp(cfg.CorreoVinculado, cfg.ClaveCorp);
                        RegistrarAuditoria(con, context, usuario, "PROBAR_SATJE", "LegalConfigSatje", 1, "Conexión IMAP verificada: " + cfg.CorreoVinculado);
                        context.Response.Write(js.Serialize(new { success = true, correo = cfg.CorreoVinculado, mensaje = "Conexión corporativa verificada con " + cfg.CorreoVinculado }));
                        return;
                    }

                    string token = RefrescarTokenSiNecesario(con, cfg, msTenant, msClientId, msClientSecret, ggClientId, ggClientSecret);
                    string correoVerificado = ProbarBuzon(cfg.Proveedor, token, cfg.CorreoVinculado);
                    RegistrarAuditoria(con, context, usuario, "PROBAR_SATJE", "LegalConfigSatje", 1, "Conexión verificada: " + correoVerificado);
                    context.Response.Write(js.Serialize(new { success = true, correo = correoVerificado, mensaje = "Conexión verificada correctamente con " + correoVerificado }));
                    return;
                }

                if (op == "sincronizar")
                {
                    bool auto = (context.Request["auto"] ?? "") == "1";
                    var cfg = LeerConfigSatje(con);
                    if (!cfg.Conectado || !cfg.Activo)
                    {
                        context.Response.Write(js.Serialize(new { success = false, omitido = true, error = "Buzón SATJE pendiente de vinculación." }));
                        return;
                    }
                    if (auto && !cfg.SyncAutomatica)
                    {
                        context.Response.Write(js.Serialize(new { success = true, omitido = true, nuevos = 0 }));
                        return;
                    }
                    if (auto && cfg.UltimaSincronizacion.HasValue && (DateTime.Now - cfg.UltimaSincronizacion.Value).TotalMinutes < 10)
                    {
                        context.Response.Write(js.Serialize(new { success = true, omitido = true, nuevos = 0 }));
                        return;
                    }

                    int nuevos = SincronizarBuzonSatje(con, context, usuario, cfg, msTenant, msClientId, msClientSecret, ggClientId, ggClientSecret);
                    context.Response.Write(js.Serialize(new { success = true, nuevos = nuevos }));
                    return;
                }

                if (op == "confirmar_plazo")
                {
                    int id = 0;
                    int.TryParse(context.Request["id"] ?? "0", out id);
                    string fechaStr = (context.Request["fechaLimite"] ?? "").Trim();
                    string titulo = (context.Request["titulo"] ?? "").Trim();
                    if (id <= 0) throw new InvalidOperationException("Notificación inválida.");

                    DateTime fLim;
                    if (!DateTime.TryParse(fechaStr, out fLim))
                        throw new InvalidOperationException("Indica una fecha límite válida.");

                    ConfirmarPlazoHumano(con, context, usuario, id, fLim.Date, titulo);
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                if (op == "descartar_plazo")
                {
                    int id = 0;
                    int.TryParse(context.Request["id"] ?? "0", out id);
                    if (id <= 0) throw new InvalidOperationException("Notificación inválida.");
                    using (var cmd = new SqlCommand("UPDATE dbo.LegalNotificacionesSatje SET Estado = 'REVISADO' WHERE NotificacionId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                throw new InvalidOperationException("Operación SATJE no reconocida.");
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
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
    }

    private sealed class SatjeConfigInfo
    {
        public string Casillero = "";
        public string CorreoConfigurado = "";
        public bool Activo = false;
        public string Proveedor = "";
        public string CorreoVinculado = "";
        public string AccessToken = "";
        public string RefreshToken = "";
        public string ClaveCorp = "";
        public DateTime ExpiraUtc = DateTime.MinValue;
        public bool SyncAutomatica = true;
        public DateTime? UltimaSincronizacion = null;
        public string UltimoError = "";
        public bool Conectado { get { return !string.IsNullOrEmpty(Proveedor) && (!string.IsNullOrEmpty(AccessToken) || (Proveedor == "CORPORATIVO_IMAP" && !string.IsNullOrEmpty(ClaveCorp))); } }
    }

    private static bool PuedeOperar(System.Security.Principal.IPrincipal user)
    {
        if (user != null && user.Identity != null && user.Identity.IsAuthenticated)
        {
            if (user.IsInRole("SoloLectura") || user.IsInRole("ReadOnly")) return false;
        }
        return true;
    }

    private static void ObtenerClavesCifrado(out byte[] aesKey, out byte[] hmacKey)
    {
        string decHex = "", valHex = "";
        try
        {
            var cfg = System.Web.Configuration.WebConfigurationManager.OpenWebConfiguration("~");
            var mk = cfg.GetSection("system.web/machineKey") as System.Web.Configuration.MachineKeySection;
            if (mk != null)
            {
                decHex = mk.DecryptionKey ?? "";
                valHex = mk.ValidationKey ?? "";
            }
        }
        catch { }
        using (var sha = SHA256.Create())
        {
            aesKey = sha.ComputeHash(Encoding.UTF8.GetBytes("Legal.SATJE.AES|" + decHex));
            hmacKey = sha.ComputeHash(Encoding.UTF8.GetBytes("Legal.SATJE.HMAC|" + valHex));
        }
    }

    private static string ProtegerToken(string plain)
    {
        if (string.IsNullOrEmpty(plain)) return "";
        byte[] aesKey, hmacKey;
        ObtenerClavesCifrado(out aesKey, out hmacKey);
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
            return "AES:" + Convert.ToBase64String(finalBuf);
        }
    }

    private static string DesprotegerToken(string cipher)
    {
        if (string.IsNullOrEmpty(cipher)) return "";
        if (cipher.StartsWith("AES:", StringComparison.Ordinal))
        {
            try
            {
                byte[] buf = Convert.FromBase64String(cipher.Substring(4));
                if (buf.Length < 49) return "";
                byte[] aesKey, hmacKey;
                ObtenerClavesCifrado(out aesKey, out hmacKey);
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
        try
        {
            byte[] prot = HttpServerUtility.UrlTokenDecode(cipher);
            if (prot == null || prot.Length == 0) return "";
            byte[] plain = MachineKey.Unprotect(prot, "Legal.SATJE.OAuthToken");
            return Encoding.UTF8.GetString(plain);
        }
        catch { return ""; }
    }

    private static void AsegurarTablasSatje(SqlConnection con)
    {
        using (var cmd = new SqlCommand(@"
            IF OBJECT_ID('dbo.LegalConfigSatje', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LegalConfigSatje (
                    ConfigId INT PRIMARY KEY,
                    CasilleroNumero NVARCHAR(80) NULL,
                    CorreoNotificaciones NVARCHAR(180) NULL,
                    Activo BIT NOT NULL DEFAULT 0,
                    FechaActualizacion DATETIME NOT NULL DEFAULT GETDATE()
                );
            END
            IF COL_LENGTH('dbo.LegalConfigSatje','ProveedorOAuth') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD ProveedorOAuth NVARCHAR(20) NULL;
            IF COL_LENGTH('dbo.LegalConfigSatje','CorreoVinculado') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD CorreoVinculado NVARCHAR(180) NULL;
            IF COL_LENGTH('dbo.LegalConfigSatje','AccessTokenCifrado') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD AccessTokenCifrado NVARCHAR(MAX) NULL;
            IF COL_LENGTH('dbo.LegalConfigSatje','RefreshTokenCifrado') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD RefreshTokenCifrado NVARCHAR(MAX) NULL;
            IF COL_LENGTH('dbo.LegalConfigSatje','ExpiraUtc') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD ExpiraUtc DATETIME NULL;
            IF COL_LENGTH('dbo.LegalConfigSatje','SyncAutomatica') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD SyncAutomatica BIT NOT NULL DEFAULT 1;
            IF COL_LENGTH('dbo.LegalConfigSatje','UltimaSincronizacion') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD UltimaSincronizacion DATETIME NULL;
            IF COL_LENGTH('dbo.LegalConfigSatje','UltimoError') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD UltimoError NVARCHAR(300) NULL;
            IF COL_LENGTH('dbo.LegalConfigSatje','SyncEnProgreso') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD SyncEnProgreso BIT NOT NULL DEFAULT 0;
            IF COL_LENGTH('dbo.LegalConfigSatje','SyncInicioUtc') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD SyncInicioUtc DATETIME NULL;
            IF COL_LENGTH('dbo.LegalConfigSatje','Reintentos') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD Reintentos INT NOT NULL DEFAULT 0;
            IF COL_LENGTH('dbo.LegalConfigSatje','ClaveCifradaCorp') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD ClaveCifradaCorp NVARCHAR(MAX) NULL;

            IF OBJECT_ID('dbo.LegalNotificacionesSatje', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LegalNotificacionesSatje (
                    NotificacionId INT IDENTITY(1,1) PRIMARY KEY,
                    MensajeUid NVARCHAR(160) NOT NULL UNIQUE,
                    NumeroProceso NVARCHAR(80) NULL,
                    ExpedienteId INT NULL,
                    Titulo NVARCHAR(260) NOT NULL,
                    Resumen NVARCHAR(1000) NULL,
                    Remitente NVARCHAR(180) NULL,
                    FechaNotificacion DATETIME NOT NULL,
                    PlazoDetectadoDias INT NULL,
                    FechaLimitePropuesta DATE NULL,
                    PlazoConfirmado BIT NOT NULL DEFAULT 0,
                    ConfirmadoPor NVARCHAR(120) NULL,
                    FechaConfirmacion DATETIME NULL,
                    Estado NVARCHAR(30) NOT NULL DEFAULT 'PENDIENTE',
                    EnlaceUrl NVARCHAR(300) NULL,
                    FechaRegistro DATETIME NOT NULL DEFAULT DATEADD(hour, -5, GETUTCDATE())
                );
            END", con))
        {
            cmd.ExecuteNonQuery();
        }
    }

    private static SatjeConfigInfo LeerConfigSatje(SqlConnection con)
    {
        var cfg = new SatjeConfigInfo();
        using (var cmd = new SqlCommand(@"
            SELECT TOP 1 ISNULL(CasilleroNumero,''), ISNULL(CorreoNotificaciones,''), ISNULL(Activo,0),
                   ISNULL(ProveedorOAuth,''), ISNULL(CorreoVinculado,''), ISNULL(AccessTokenCifrado,''),
                   ISNULL(RefreshTokenCifrado,''), ISNULL(ExpiraUtc,'2000-01-01'), ISNULL(SyncAutomatica,1),
                   UltimaSincronizacion, ISNULL(UltimoError,''), ISNULL(ClaveCifradaCorp,'')
            FROM dbo.LegalConfigSatje WHERE ConfigId = 1", con))
        using (var r = cmd.ExecuteReader())
        {
            if (r.Read())
            {
                cfg.Casillero = Convert.ToString(r[0]).Trim();
                cfg.CorreoConfigurado = Convert.ToString(r[1]).Trim();
                cfg.Activo = Convert.ToBoolean(r[2]);
                cfg.Proveedor = Convert.ToString(r[3]).Trim().ToUpperInvariant();
                cfg.CorreoVinculado = Convert.ToString(r[4]).Trim();
                cfg.AccessToken = DesprotegerToken(Convert.ToString(r[5]).Trim());
                cfg.RefreshToken = DesprotegerToken(Convert.ToString(r[6]).Trim());
                cfg.ExpiraUtc = Convert.ToDateTime(r[7]);
                cfg.SyncAutomatica = Convert.ToBoolean(r[8]);
                cfg.UltimaSincronizacion = r[9] != DBNull.Value ? (DateTime?)Convert.ToDateTime(r[9]) : null;
                cfg.UltimoError = Convert.ToString(r[10]).Trim();
                cfg.ClaveCorp = DesprotegerToken(Convert.ToString(r[11]).Trim());
            }
        }
        return cfg;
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
        string appPath = VirtualPathUtility.ToAbsolute("~/Legal/SatjeOperacion.ashx");
        return u.Scheme + "://" + u.Authority + appPath + "?op=callback";
    }

    private static string GenerarStateSeguro()
    {
        byte[] buf = new byte[24];
        using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(buf);
        return Convert.ToBase64String(buf).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    private static void IntercambiarCodigoMicrosoft(string tenant, string clientId, string clientSecret, string code, string redirectUri,
        out string accessToken, out string refreshToken, out int expiresIn, out string correo)
    {
        var js = new JavaScriptSerializer();
        string t = string.IsNullOrEmpty(tenant) ? "common" : tenant;
        string tokUrl = "https://login.microsoftonline.com/" + Uri.EscapeDataString(t) + "/oauth2/v2.0/token";
        var form = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", clientId),
            new KeyValuePair<string, string>("client_secret", clientSecret),
            new KeyValuePair<string, string>("code", code),
            new KeyValuePair<string, string>("redirect_uri", redirectUri),
            new KeyValuePair<string, string>("grant_type", "authorization_code")
        });
        var resp = Http.PostAsync(tokUrl, form).GetAwaiter().GetResult();
        string body = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        if (!resp.IsSuccessStatusCode) throw new InvalidOperationException("Microsoft rechazó la autorización del buzón.");

        var tok = js.Deserialize<Dictionary<string, object>>(body);
        accessToken = tok.ContainsKey("access_token") ? Convert.ToString(tok["access_token"]) : "";
        refreshToken = tok.ContainsKey("refresh_token") ? Convert.ToString(tok["refresh_token"]) : "";
        expiresIn = tok.ContainsKey("expires_in") ? Convert.ToInt32(tok["expires_in"]) : 3600;
        correo = "";

        using (var req = new HttpRequestMessage(HttpMethod.Get, "https://graph.microsoft.com/v1.0/me"))
        {
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            var rMe = Http.SendAsync(req).GetAwaiter().GetResult();
            if (rMe.IsSuccessStatusCode)
            {
                var me = js.Deserialize<Dictionary<string, object>>(rMe.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                correo = Convert.ToString(me.ContainsKey("mail") && me["mail"] != null ? me["mail"] : (me.ContainsKey("userPrincipalName") ? me["userPrincipalName"] : ""));
            }
        }
    }

    private static void IntercambiarCodigoGoogle(string clientId, string clientSecret, string code, string redirectUri,
        out string accessToken, out string refreshToken, out int expiresIn, out string correo)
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
        if (!resp.IsSuccessStatusCode) throw new InvalidOperationException("Google rechazó la autorización del buzón.");

        var tok = js.Deserialize<Dictionary<string, object>>(body);
        accessToken = tok.ContainsKey("access_token") ? Convert.ToString(tok["access_token"]) : "";
        refreshToken = tok.ContainsKey("refresh_token") ? Convert.ToString(tok["refresh_token"]) : "";
        expiresIn = tok.ContainsKey("expires_in") ? Convert.ToInt32(tok["expires_in"]) : 3600;
        correo = "";

        using (var req = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v2/userinfo"))
        {
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            var rMe = Http.SendAsync(req).GetAwaiter().GetResult();
            if (rMe.IsSuccessStatusCode)
            {
                var me = js.Deserialize<Dictionary<string, object>>(rMe.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                correo = me.ContainsKey("email") ? Convert.ToString(me["email"]) : "";
            }
        }
    }

    private static void GuardarOAuthSatje(SqlConnection con, string prov, string correo, string accessToken, string refreshToken, int expiresIn)
    {
        DateTime expira = DateTime.UtcNow.AddSeconds(Math.Max(300, expiresIn - 120));
        string encAccess = ProtegerToken(accessToken);
        string encRefresh = ProtegerToken(refreshToken);

        using (var cmd = new SqlCommand(@"
            IF EXISTS (SELECT 1 FROM dbo.LegalConfigSatje WHERE ConfigId = 1)
                UPDATE dbo.LegalConfigSatje
                SET ProveedorOAuth = @P, CorreoVinculado = @C,
                    CorreoNotificaciones = COALESCE(NULLIF(CorreoNotificaciones,''), @C),
                    AccessTokenCifrado = @A,
                    RefreshTokenCifrado = CASE WHEN @R <> '' THEN @R ELSE RefreshTokenCifrado END,
                    ExpiraUtc = @E, Activo = 1, UltimoError = NULL, FechaActualizacion = GETDATE()
                WHERE ConfigId = 1;
            ELSE
                INSERT INTO dbo.LegalConfigSatje (ConfigId, CorreoNotificaciones, Activo, ProveedorOAuth, CorreoVinculado, AccessTokenCifrado, RefreshTokenCifrado, ExpiraUtc)
                VALUES (1, @C, 1, @P, @C, @A, @R, @E);", con))
        {
            cmd.Parameters.AddWithValue("@P", prov);
            cmd.Parameters.AddWithValue("@C", correo ?? "");
            cmd.Parameters.AddWithValue("@A", encAccess);
            cmd.Parameters.AddWithValue("@R", encRefresh);
            cmd.Parameters.AddWithValue("@E", expira);
            cmd.ExecuteNonQuery();
        }
    }

    private static string RefrescarTokenSiNecesario(SqlConnection con, SatjeConfigInfo cfg, string msTenant, string msClientId, string msClientSecret, string ggClientId, string ggClientSecret)
    {
        if (cfg.ExpiraUtc > DateTime.UtcNow.AddMinutes(2) && !string.IsNullOrEmpty(cfg.AccessToken))
            return cfg.AccessToken;
        if (string.IsNullOrEmpty(cfg.RefreshToken))
            return cfg.AccessToken;

        var js = new JavaScriptSerializer();
        string tokUrl = cfg.Proveedor == "GOOGLE"
            ? "https://oauth2.googleapis.com/token"
            : "https://login.microsoftonline.com/" + Uri.EscapeDataString(string.IsNullOrEmpty(msTenant) ? "common" : msTenant) + "/oauth2/v2.0/token";

        var pairs = new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("client_id", cfg.Proveedor == "GOOGLE" ? ggClientId : msClientId),
            new KeyValuePair<string, string>("client_secret", cfg.Proveedor == "GOOGLE" ? ggClientSecret : msClientSecret),
            new KeyValuePair<string, string>("refresh_token", cfg.RefreshToken),
            new KeyValuePair<string, string>("grant_type", "refresh_token")
        };
        var resp = Http.PostAsync(tokUrl, new FormUrlEncodedContent(pairs)).GetAwaiter().GetResult();
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("El token OAuth del buzón SATJE expiró. Reautoriza la cuenta institucional.");

        var tok = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
        string nuevoAccess = tok.ContainsKey("access_token") ? Convert.ToString(tok["access_token"]) : "";
        int expiresIn = tok.ContainsKey("expires_in") ? Convert.ToInt32(tok["expires_in"]) : 3600;
        if (string.IsNullOrEmpty(nuevoAccess)) return cfg.AccessToken;

        cfg.AccessToken = nuevoAccess;
        cfg.ExpiraUtc = DateTime.UtcNow.AddSeconds(Math.Max(300, expiresIn - 120));
        using (var cmd = new SqlCommand("UPDATE dbo.LegalConfigSatje SET AccessTokenCifrado = @A, ExpiraUtc = @E WHERE ConfigId = 1", con))
        {
            cmd.Parameters.AddWithValue("@A", ProtegerToken(nuevoAccess));
            cmd.Parameters.AddWithValue("@E", cfg.ExpiraUtc);
            cmd.ExecuteNonQuery();
        }
        return nuevoAccess;
    }

    private static string ProbarBuzon(string prov, string token, string correoDef)
    {
        var js = new JavaScriptSerializer();
        if (prov == "GOOGLE")
        {
            using (var req = new HttpRequestMessage(HttpMethod.Get, "https://gmail.googleapis.com/gmail/v1/users/me/profile"))
            {
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode) throw new InvalidOperationException("No se pudo conectar con el buzón Gmail autorizado.");
                var obj = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                return obj != null && obj.ContainsKey("emailAddress") ? Convert.ToString(obj["emailAddress"]) : correoDef;
            }
        }
        else
        {
            using (var req = new HttpRequestMessage(HttpMethod.Get, "https://graph.microsoft.com/v1.0/me/mailFolders/inbox"))
            {
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode) throw new InvalidOperationException("No se pudo conectar con el buzón Microsoft 365 autorizado.");
                return correoDef;
            }
        }
    }

    private static void ProbarImapSatjeCorp(string correo, string clave)
    {
        string defImap = (ConfigurationManager.AppSettings["CorreoCorp:ImapHost"] ?? "").Trim();
        int defImapPort = 993;
        int.TryParse(ConfigurationManager.AppSettings["CorreoCorp:ImapPort"] ?? "993", out defImapPort);
        string imapHost, dummySmtp;
        int imapPort, dummySmtpPort;
        LegalConexion.ResolverServidorCorreo(correo, defImap, defImapPort, defImap, 465, out imapHost, out imapPort, out dummySmtp, out dummySmtpPort);
        if (string.IsNullOrEmpty(imapHost))
            throw new InvalidOperationException("El servidor de correo corporativo no está configurado en el servidor.");

        using (var imap = new MailKit.Net.Imap.ImapClient())
        {
            imap.Timeout = 15000;
            imap.SslProtocols = System.Security.Authentication.SslProtocols.Tls12;
            imap.Connect(imapHost, imapPort > 0 ? imapPort : 993, MailKit.Security.SecureSocketOptions.SslOnConnect);
            imap.Authenticate(correo, clave);
            imap.Disconnect(true);
        }
    }

    private static int SincronizarBuzonSatje(SqlConnection con, HttpContext context, string usuario, SatjeConfigInfo cfg,
        string msTenant, string msClientId, string msClientSecret, string ggClientId, string ggClientSecret)
    {
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        var existentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var cmdEx = new SqlCommand("SELECT MensajeUid FROM dbo.LegalNotificacionesSatje", con))
        using (var rex = cmdEx.ExecuteReader())
            while (rex.Read()) existentes.Add(Convert.ToString(rex[0]));

        int nuevos = 0;
        if (cfg.Proveedor == "CORPORATIVO_IMAP")
        {
            string defImap = (ConfigurationManager.AppSettings["CorreoCorp:ImapHost"] ?? "").Trim();
            int defImapPort = 993;
            int.TryParse(ConfigurationManager.AppSettings["CorreoCorp:ImapPort"] ?? "993", out defImapPort);
            string imapHost, dummySmtp;
            int imapPort, dummySmtpPort;
            LegalConexion.ResolverServidorCorreo(cfg.CorreoVinculado, defImap, defImapPort, defImap, 465, out imapHost, out imapPort, out dummySmtp, out dummySmtpPort);
            using (var imap = new MailKit.Net.Imap.ImapClient())
            {
                imap.Timeout = 20000;
                imap.SslProtocols = System.Security.Authentication.SslProtocols.Tls12;
                imap.Connect(imapHost, imapPort > 0 ? imapPort : 993, MailKit.Security.SecureSocketOptions.SslOnConnect);
                imap.Authenticate(cfg.CorreoVinculado, cfg.ClaveCorp);
                var inbox = imap.Inbox;
                inbox.Open(MailKit.FolderAccess.ReadOnly);
                var q = MailKit.Search.SearchQuery.DeliveredAfter(DateTime.UtcNow.AddDays(-14));
                var uids = inbox.Search(q);
                int start = Math.Max(0, uids.Count - 25);
                for (int i = uids.Count - 1; i >= start; i--)
                {
                    var uidObj = uids[i];
                    var msg = inbox.GetMessage(uidObj);
                    string rawId = !string.IsNullOrWhiteSpace(msg.MessageId) ? msg.MessageId : uidObj.Id.ToString();
                    string uid = "IMAP-" + rawId;
                    if (uid.Length > 155) uid = uid.Substring(0, 155);
                    if (existentes.Contains(uid)) continue;

                    string tit = string.IsNullOrWhiteSpace(msg.Subject) ? "Notificación SATJE" : msg.Subject.Trim();
                    string cue = !string.IsNullOrWhiteSpace(msg.TextBody) ? msg.TextBody : (msg.HtmlBody ?? "");
                    cue = Regex.Replace(cue, "<[^>]+>", " ").Trim();
                    string combined = (tit + " " + cue).ToLowerInvariant();
                    if (!combined.Contains("satje") && !combined.Contains("funcion judicial") && !combined.Contains("función judicial") && !combined.Contains("casillero") && !combined.Contains("providencia"))
                        continue;
                    if (cue.Length > 900) cue = cue.Substring(0, 900);
                    string de = msg.From != null ? msg.From.ToString() : "";
                    DateTime fec = msg.Date != DateTimeOffset.MinValue ? msg.Date.UtcDateTime.AddHours(-5) : DateTime.UtcNow.AddHours(-5);
                    if (InsertarNotificacionSatje(con, uid, tit, cue, de, fec)) nuevos++;
                    existentes.Add(uid);
                }
                imap.Disconnect(true);
            }
        }
        else if (cfg.Proveedor == "GOOGLE")
        {
            string token = RefrescarTokenSiNecesario(con, cfg, msTenant, msClientId, msClientSecret, ggClientId, ggClientSecret);
            string q = "(satje OR \"funcion judicial\" OR \"casillero judicial\" OR providencia OR citacion)";
            string listUrl = "https://gmail.googleapis.com/gmail/v1/users/me/messages?maxResults=15&q=" + Uri.EscapeDataString(q);
            using (var req = new HttpRequestMessage(HttpMethod.Get, listUrl))
            {
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode) throw new InvalidOperationException("Error al consultar mensajes en Gmail SATJE.");
                var obj = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                if (obj != null && obj.ContainsKey("messages") && obj["messages"] is ArrayList)
                {
                    foreach (Dictionary<string, object> mRef in (ArrayList)obj["messages"])
                    {
                        string gid = Convert.ToString(mRef["id"]);
                        string uid = "GMAIL-" + gid;
                        if (existentes.Contains(uid)) continue;

                        using (var reqMsg = new HttpRequestMessage(HttpMethod.Get, "https://gmail.googleapis.com/gmail/v1/users/me/messages/" + Uri.EscapeDataString(gid) + "?format=raw"))
                        {
                            reqMsg.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                            var rMsg = Http.SendAsync(reqMsg).GetAwaiter().GetResult();
                            if (!rMsg.IsSuccessStatusCode) continue;
                            var msgObj = js.Deserialize<Dictionary<string, object>>(rMsg.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                            if (msgObj == null || !msgObj.ContainsKey("raw")) continue;

                            string raw = Convert.ToString(msgObj["raw"]).Replace('-', '+').Replace('_', '/');
                            while (raw.Length % 4 != 0) raw += "=";
                            using (var ms = new MemoryStream(Convert.FromBase64String(raw)))
                            {
                                var mime = MimeMessage.Load(ms);
                                string tit = string.IsNullOrWhiteSpace(mime.Subject) ? "Notificación SATJE" : mime.Subject.Trim();
                                string cue = !string.IsNullOrWhiteSpace(mime.TextBody) ? mime.TextBody : (mime.HtmlBody ?? "");
                                cue = Regex.Replace(cue, "<[^>]+>", " ").Trim();
                                if (cue.Length > 900) cue = cue.Substring(0, 900);
                                string de = mime.From != null ? mime.From.ToString() : "";
                                DateTime fec = mime.Date != DateTimeOffset.MinValue ? mime.Date.UtcDateTime.AddHours(-5) : DateTime.UtcNow.AddHours(-5);
                                if (InsertarNotificacionSatje(con, uid, tit, cue, de, fec)) nuevos++;
                                existentes.Add(uid);
                            }
                        }
                    }
                }
            }
        }
        else
        {
            string token = RefrescarTokenSiNecesario(con, cfg, msTenant, msClientId, msClientSecret, ggClientId, ggClientSecret);
            string url = "https://graph.microsoft.com/v1.0/me/messages?$top=15&$search=" + Uri.EscapeDataString("\"satje OR funcion judicial OR casillero\"");
            using (var req = new HttpRequestMessage(HttpMethod.Get, url))
            {
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode) throw new InvalidOperationException("Error al consultar mensajes en Microsoft 365 SATJE.");
                var obj = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                if (obj != null && obj.ContainsKey("value") && obj["value"] is ArrayList)
                {
                    foreach (Dictionary<string, object> m in (ArrayList)obj["value"])
                    {
                        string uid = "M365-" + Convert.ToString(m["id"]);
                        if (existentes.Contains(uid)) continue;
                        string tit = Convert.ToString(m.ContainsKey("subject") ? m["subject"] : "Notificación SATJE");
                        string cue = Convert.ToString(m.ContainsKey("bodyPreview") ? m["bodyPreview"] : "");
                        if (cue.Length > 900) cue = cue.Substring(0, 900);
                        string de = "";
                        try
                        {
                            var frm = m["from"] as Dictionary<string, object>;
                            var ea = frm["emailAddress"] as Dictionary<string, object>;
                            de = Convert.ToString(ea["address"]);
                        }
                        catch { }
                        DateTime fec = DateTime.UtcNow.AddHours(-5);
                        if (m.ContainsKey("receivedDateTime") && m["receivedDateTime"] != null)
                        {
                            DateTime parsed;
                            if (DateTime.TryParse(Convert.ToString(m["receivedDateTime"]), out parsed)) fec = parsed.ToUniversalTime().AddHours(-5);
                        }
                        if (InsertarNotificacionSatje(con, uid, tit, cue, de, fec)) nuevos++;
                        existentes.Add(uid);
                    }
                }
            }
        }

        using (var cmdUpd = new SqlCommand("UPDATE dbo.LegalConfigSatje SET UltimaSincronizacion = DATEADD(hour, -5, GETUTCDATE()), UltimoError = NULL WHERE ConfigId = 1", con))
            cmdUpd.ExecuteNonQuery();

        if (nuevos > 0)
            RegistrarAuditoria(con, context, usuario, "SINCRONIZAR_SATJE", "LegalNotificacionesSatje", nuevos, "Nuevas notificaciones SATJE: " + nuevos);

        return nuevos;
    }

    private static bool InsertarNotificacionSatje(SqlConnection con, string uid, string titulo, string resumen, string remitente, DateTime fecha)
    {
        string texto = titulo + " " + resumen;
        string numProceso = "";
        var mProc = Regex.Match(texto, @"\b\d{5}-\d{4}-\d{4,6}[A-Z]?\b");
        if (mProc.Success) numProceso = mProc.Value;

        int? expId = null;
        string enlace = "Asuntos.aspx";
        if (!string.IsNullOrEmpty(numProceso))
        {
            using (var cmdExp = new SqlCommand(@"
                SELECT TOP 1 ExpedienteId, ISNULL(CodigoIdentificador,'')
                FROM dbo.LegalExpedientes
                WHERE ISNULL(NumeroProceso,'') = @P
                   OR CodigoIdentificador LIKE '%' + @P + '%'
                   OR Titulo LIKE '%' + @P + '%'", con))
            {
                cmdExp.Parameters.AddWithValue("@P", numProceso);
                using (var re = cmdExp.ExecuteReader())
                {
                    if (re.Read())
                    {
                        expId = Convert.ToInt32(re[0]);
                        string cod = Convert.ToString(re[1]).Trim();
                        enlace = "FichaAsunto.aspx?id=" + HttpUtility.UrlEncode(string.IsNullOrEmpty(cod) ? ("EXP-" + expId.Value) : cod);
                    }
                }
            }
        }

        int? plazoDias = null;
        DateTime? fechaPropuesta = null;
        var mPlazo = Regex.Match(texto, @"\b(?:t[eé]rmino|plazo)\s+de\s+(\d{1,3})\s+d[ií]as\b", RegexOptions.IgnoreCase);
        if (mPlazo.Success)
        {
            int d;
            if (int.TryParse(mPlazo.Groups[1].Value, out d) && d > 0 && d <= 365)
            {
                plazoDias = d;
                fechaPropuesta = fecha.Date.AddDays(d);
            }
        }

        using (var cmd = new SqlCommand(@"
            IF NOT EXISTS (SELECT 1 FROM dbo.LegalNotificacionesSatje WHERE MensajeUid = @Uid)
            INSERT INTO dbo.LegalNotificacionesSatje (MensajeUid, NumeroProceso, ExpedienteId, Titulo, Resumen, Remitente, FechaNotificacion, PlazoDetectadoDias, FechaLimitePropuesta, EnlaceUrl)
            VALUES (@Uid, @Proc, @Exp, @Tit, @Res, @Rem, @Fec, @Plz, @FecLim, @Url);", con))
        {
            cmd.Parameters.AddWithValue("@Uid", uid);
            cmd.Parameters.AddWithValue("@Proc", string.IsNullOrEmpty(numProceso) ? (object)DBNull.Value : numProceso);
            cmd.Parameters.AddWithValue("@Exp", expId.HasValue ? (object)expId.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@Tit", titulo.Length > 255 ? titulo.Substring(0, 255) : titulo);
            cmd.Parameters.AddWithValue("@Res", resumen ?? "");
            cmd.Parameters.AddWithValue("@Rem", remitente ?? "");
            cmd.Parameters.AddWithValue("@Fec", fecha);
            cmd.Parameters.AddWithValue("@Plz", plazoDias.HasValue ? (object)plazoDias.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@FecLim", fechaPropuesta.HasValue ? (object)fechaPropuesta.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@Url", enlace);
            return cmd.ExecuteNonQuery() > 0;
        }
    }

    private static List<object> ListarNotificaciones(SqlConnection con)
    {
        var list = new List<object>();
        using (var cmd = new SqlCommand(@"
            SELECT TOP 20 n.NotificacionId, ISNULL(n.NumeroProceso,''), ISNULL(n.ExpedienteId,0), n.Titulo, ISNULL(n.Resumen,''),
                   n.FechaNotificacion, n.PlazoDetectadoDias, n.FechaLimitePropuesta, ISNULL(n.PlazoConfirmado,0),
                   ISNULL(n.Estado,'PENDIENTE'), ISNULL(n.EnlaceUrl,'Asuntos.aspx'), ISNULL(e.CodigoIdentificador,'')
            FROM dbo.LegalNotificacionesSatje n
            LEFT JOIN dbo.LegalExpedientes e ON e.ExpedienteId = n.ExpedienteId
            ORDER BY n.FechaNotificacion DESC, n.NotificacionId DESC", con))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                list.Add(new
                {
                    id = Convert.ToInt32(r[0]),
                    numeroProceso = Convert.ToString(r[1]),
                    expedienteId = Convert.ToInt32(r[2]),
                    titulo = Convert.ToString(r[3]),
                    resumen = Convert.ToString(r[4]),
                    fecha = Convert.ToDateTime(r[5]).ToString("dd/MM/yyyy HH:mm"),
                    plazoDias = r[6] != DBNull.Value ? Convert.ToInt32(r[6]) : 0,
                    fechaLimitePropuesta = r[7] != DBNull.Value ? Convert.ToDateTime(r[7]).ToString("yyyy-MM-dd") : "",
                    plazoConfirmado = Convert.ToBoolean(r[8]),
                    estado = Convert.ToString(r[9]),
                    enlace = Convert.ToString(r[10]),
                    expedienteCodigo = Convert.ToString(r[11])
                });
            }
        }
        return list;
    }

    private static void ConfirmarPlazoHumano(SqlConnection con, HttpContext context, string usuario, int notificacionId, DateTime fechaLimite, string tituloCustom)
    {
        int expId = 0;
        string titNotif = "";
        string numProc = "";
        bool yaConfirmado = false;

        using (var cmd = new SqlCommand("SELECT ISNULL(ExpedienteId,0), Titulo, ISNULL(NumeroProceso,''), ISNULL(PlazoConfirmado,0) FROM dbo.LegalNotificacionesSatje WHERE NotificacionId = @Id", con))
        {
            cmd.Parameters.AddWithValue("@Id", notificacionId);
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read()) throw new InvalidOperationException("Notificación SATJE no encontrada.");
                expId = Convert.ToInt32(r[0]);
                titNotif = Convert.ToString(r[1]);
                numProc = Convert.ToString(r[2]);
                yaConfirmado = Convert.ToBoolean(r[3]);
            }
        }
        if (yaConfirmado) throw new InvalidOperationException("Este plazo ya fue confirmado anteriormente.");

        string titTarea = !string.IsNullOrWhiteSpace(tituloCustom)
            ? tituloCustom
            : ("Plazo SATJE" + (string.IsNullOrEmpty(numProc) ? "" : (" (" + numProc + ")")) + ": " + titNotif);
        if (titTarea.Length > 200) titTarea = titTarea.Substring(0, 200);

        using (var tx = con.BeginTransaction())
        {
            try
            {
                using (var cmdUpd = new SqlCommand(@"
                    UPDATE dbo.LegalNotificacionesSatje
                    SET PlazoConfirmado = 1, ConfirmadoPor = @U, FechaConfirmacion = DATEADD(hour, -5, GETUTCDATE()),
                        FechaLimitePropuesta = @F, Estado = 'CONFIRMADO'
                    WHERE NotificacionId = @Id", con, tx))
                {
                    cmdUpd.Parameters.AddWithValue("@U", usuario);
                    cmdUpd.Parameters.AddWithValue("@F", fechaLimite);
                    cmdUpd.Parameters.AddWithValue("@Id", notificacionId);
                    cmdUpd.ExecuteNonQuery();
                }

                using (var cmdT = new SqlCommand(@"
                    IF OBJECT_ID('dbo.LegalTareas','U') IS NOT NULL
                    INSERT INTO dbo.LegalTareas (ExpedienteId, Titulo, Responsable, Prioridad, Estado, FechaVencimiento)
                    VALUES (@E, @T, @R, 'Alta', 'Pendiente', @F);", con, tx))
                {
                    cmdT.Parameters.AddWithValue("@E", expId > 0 ? (object)expId : DBNull.Value);
                    cmdT.Parameters.AddWithValue("@T", titTarea);
                    cmdT.Parameters.AddWithValue("@R", usuario);
                    cmdT.Parameters.AddWithValue("@F", fechaLimite);
                    cmdT.ExecuteNonQuery();
                }
                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }
        RegistrarAuditoria(con, context, usuario, "CONFIRMAR_PLAZO_SATJE", "LegalNotificacionesSatje", notificacionId, fechaLimite.ToString("yyyy-MM-dd") + " · " + titTarea);
    }

    private static void RegistrarAuditoria(SqlConnection con, HttpContext ctx, string usr, string acc, string ent, int regId, string det)
    {
        try
        {
            string ip = ctx.Request.ServerVariables["HTTP_X_FORWARDED_FOR"] ?? ctx.Request.UserHostAddress ?? "";
            using (var cmd = new SqlCommand(
                "INSERT INTO dbo.LegalAuditoria (Usuario, Accion, Entidad, RegistroId, Detalle, IpCliente, FechaEvento) VALUES (@U, @A, @E, @R, @D, @I, DATEADD(hour, -5, GETUTCDATE()))", con))
            {
                cmd.Parameters.AddWithValue("@U", usr);
                cmd.Parameters.AddWithValue("@A", acc);
                cmd.Parameters.AddWithValue("@E", ent);
                cmd.Parameters.AddWithValue("@R", regId);
                cmd.Parameters.AddWithValue("@D", det ?? "");
                cmd.Parameters.AddWithValue("@I", ip);
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }

    private static void EscribirHtmlPopup(HttpContext context, bool ok, string prov, string correo, string mensaje)
    {
        context.Response.ContentType = "text/html; charset=utf-8";
        var js = new JavaScriptSerializer();
        string payload = js.Serialize(new { type = "legal-satje-oauth-done", ok = ok, prov = prov, correo = correo, mensaje = mensaje });
        context.Response.Write("<!DOCTYPE html><html><head><meta charset='utf-8'><title>Buzón SATJE</title></head>" +
            "<body style='font-family:Segoe UI,sans-serif;text-align:center;padding:36px;color:#0F172A;'>" +
            "<p>" + HttpUtility.HtmlEncode(mensaje) + "</p>" +
            "<script>if(window.opener){window.opener.postMessage(" + payload + ", window.location.origin);} window.close();</script>" +
            "</body></html>");
    }
}
