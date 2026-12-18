using System;
using System.Collections.Generic;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Security;

namespace AspxMvc.Clases
{
    /// <summary>
    /// Respalda y restaura las variables esenciales de sesión usando una cookie cifrada con MachineKey,
    /// evitando cierres de sesión inesperados ante reciclajes de IIS o cambios de instancia en la nube.
    /// </summary>
    public static class SesionPersistenteHelper
    {
        private const string CookieName = "CRM_SESION_DATA";
        private const string CookieModuloName = "CRM_SESION_MOD";
        private const string Purpose = "CrmSesionPersistenteV1";

        private static readonly string[] IntKeys = { "userId", "idEmpresa", "idSucursal", "idBodega", "tipouser", "caja" };
        private static readonly string[] StrKeys = { "userName", "modulo", "sucursal", "ambiente", "emision", "serie", "serieCompras", "serieGuia", "serieNotasCred" };

        public static bool EsRutaExcluida(string appRelativePath)
        {
            if (string.IsNullOrEmpty(appRelativePath)) return false;
            string p = appRelativePath.ToUpperInvariant();
            return p.Contains("INGRESOSISTEMA") || p.Contains("/CUENTA/SALIR") || p.Contains("/CUENTA/CERRARSESION");
        }

        public static void SincronizarCookieSiNecesario(HttpContext ctx)
        {
            if (ctx == null || ctx.Session == null || ctx.Session["userName"] == null) return;
            try
            {
                string moduloActual = Convert.ToString(ctx.Session["modulo"] ?? string.Empty);
                var cData = ctx.Request.Cookies[CookieName];
                var cMod = ctx.Request.Cookies[CookieModuloName];
                if (cData != null && !string.IsNullOrEmpty(cData.Value) && cMod != null && string.Equals(cMod.Value, moduloActual, StringComparison.Ordinal))
                    return;

                EmitirCookie(ctx);
            }
            catch { }
        }

        public static void EmitirCookie(HttpContext ctx)
        {
            if (ctx == null || ctx.Session == null || ctx.Session["userName"] == null) return;
            try
            {
                var data = new Dictionary<string, object>();
                foreach (string k in StrKeys)
                {
                    if (ctx.Session[k] != null) data[k] = Convert.ToString(ctx.Session[k]);
                }
                foreach (string k in IntKeys)
                {
                    if (ctx.Session[k] != null) data[k] = Convert.ToInt32(ctx.Session[k]);
                }
                if (ctx.Session["online"] != null) data["online"] = ctx.Session["online"];
                data["exp"] = DateTime.UtcNow.AddHours(10).Ticks;

                string json = new JavaScriptSerializer().Serialize(data);
                byte[] protectedBytes = MachineKey.Protect(Encoding.UTF8.GetBytes(json), Purpose);
                string token = HttpServerUtility.UrlTokenEncode(protectedBytes);

                bool secure = ctx.Request != null && ctx.Request.IsSecureConnection;
                var cookie = new HttpCookie(CookieName, token)
                {
                    HttpOnly = true,
                    Secure = secure,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTime.UtcNow.AddHours(10),
                    Path = "/"
                };
                var modCookie = new HttpCookie(CookieModuloName, Convert.ToString(ctx.Session["modulo"] ?? string.Empty))
                {
                    HttpOnly = true,
                    Secure = secure,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTime.UtcNow.AddHours(10),
                    Path = "/"
                };
                ctx.Response.Cookies.Set(cookie);
                ctx.Response.Cookies.Set(modCookie);
            }
            catch { }
        }

        public static bool IntentarRestaurarSesion(HttpContext ctx)
        {
            if (ctx == null || ctx.Session == null || ctx.Session["userName"] != null) return false;
            try
            {
                var cookie = ctx.Request.Cookies[CookieName];
                if (cookie == null || string.IsNullOrEmpty(cookie.Value)) return false;

                byte[] protectedBytes = HttpServerUtility.UrlTokenDecode(cookie.Value);
                if (protectedBytes == null || protectedBytes.Length == 0) return false;

                byte[] plainBytes = MachineKey.Unprotect(protectedBytes, Purpose);
                if (plainBytes == null || plainBytes.Length == 0) return false;

                string json = Encoding.UTF8.GetString(plainBytes);
                var data = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
                if (data == null || !data.ContainsKey("userName") || !data.ContainsKey("exp")) return false;

                long expTicks = Convert.ToInt64(data["exp"]);
                if (expTicks <= DateTime.UtcNow.Ticks) return false;

                foreach (string k in StrKeys)
                {
                    if (data.ContainsKey(k) && data[k] != null) ctx.Session[k] = Convert.ToString(data[k]);
                }
                foreach (string k in IntKeys)
                {
                    if (data.ContainsKey(k) && data[k] != null) ctx.Session[k] = Convert.ToInt32(data[k]);
                }
                if (data.ContainsKey("online") && data["online"] != null) ctx.Session["online"] = data["online"];
                ctx.Session.Timeout = 480;
                return ctx.Session["userName"] != null;
            }
            catch
            {
                return false;
            }
        }

        public static void LimpiarCookie(HttpContext ctx)
        {
            if (ctx == null || ctx.Response == null) return;
            try
            {
                foreach (string name in new[] { CookieName, CookieModuloName })
                {
                    var expired = new HttpCookie(name, string.Empty)
                    {
                        HttpOnly = true,
                        Expires = DateTime.UtcNow.AddDays(-1),
                        Path = "/"
                    };
                    ctx.Response.Cookies.Set(expired);
                }
            }
            catch { }
        }
    }
}
