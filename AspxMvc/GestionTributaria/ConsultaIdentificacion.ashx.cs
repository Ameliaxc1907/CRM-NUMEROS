using System;
using System.Configuration;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using Newtonsoft.Json.Linq;

namespace AspxMvc.GestionTributaria
{
    public sealed class ConsultaIdentificacionHandler : HttpTaskAsyncHandler, IReadOnlySessionState
    {
        public override async Task ProcessRequestAsync(HttpContext context)
        {
            context.Response.ContentType = "application/json";
            context.Response.TrySkipIisCustomErrors = true;
            context.Response.SuppressFormsAuthenticationRedirect = true;
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();
            context.Response.AddHeader("X-Content-Type-Options", "nosniff");
            int usuario;
            if (context.Session == null || context.Session["userName"] == null
                || !int.TryParse(Convert.ToString(context.Session["userId"]), out usuario) || usuario <= 0)
            { Responder(context, 401, null, "Inicie sesión para consultar la identificación."); return; }
            if (context.Request.HttpMethod != "GET")
            {
                context.Response.AddHeader("Allow", "GET");
                Responder(context, 405, null, "Método no permitido."); return;
            }
            string identificacion = (context.Request.QueryString["identificacion"] ?? "").Trim();
            if (!ConsultaIdentificacionService.EsValida(identificacion))
            { Responder(context, 400, null, "Ingrese una cédula de 10 dígitos o un RUC de 13 dígitos."); return; }
            try
            {
                string nombre = await ConsultaIdentificacionService.ConsultarAsync(identificacion);
                Responder(context, 200, nombre, string.IsNullOrEmpty(nombre)
                    ? "No se encontró el nombre. Puede ingresarlo manualmente." : "Nombre consultado.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Consulta de identificación no disponible ({0}).", ex.GetType().Name);
                Responder(context, 503, null, "No se pudo consultar el nombre. Puede ingresarlo manualmente.");
            }
        }

        private static void Responder(HttpContext context, int estado, string nombre, string mensaje)
        {
            context.Response.StatusCode = estado;
            context.Response.Write(new JavaScriptSerializer().Serialize(new { Nombre = nombre ?? "", Mensaje = mensaje }));
        }
    }

    internal static class ConsultaIdentificacionService
    {
        private static readonly HttpClient Cliente = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
        { Timeout = TimeSpan.FromSeconds(10), MaxResponseContentBufferSize = 1024 * 1024 };

        internal static bool EsValida(string identificacion)
        {
            return identificacion != null && Regex.IsMatch(identificacion, @"\A(?:[0-9]{10}|[0-9]{13})\z");
        }

        internal static async Task<string> ConsultarAsync(string identificacion)
        {
            if (!EsValida(identificacion)) throw new ArgumentException("Identificación no válida.");
            string cache = "ConsultaIdentificacion:Nombre:" + identificacion;
            string nombre = HttpRuntime.Cache[cache] as string;
            if (nombre != null) return nombre;
            nombre = await ConsultarAsync(identificacion, Cliente, ConfigurationManager.AppSettings["ConsultaIdentificacionApiKey"]);
            if (!string.IsNullOrWhiteSpace(nombre))
                HttpRuntime.Cache.Insert(cache, nombre, null, DateTime.UtcNow.AddMinutes(10), System.Web.Caching.Cache.NoSlidingExpiration);
            return nombre;
        }

        internal static async Task<string> ConsultarAsync(string identificacion, HttpClient cliente, string clave)
        {
            if (!EsValida(identificacion)) throw new ArgumentException("Identificación no válida.");
            if (string.IsNullOrWhiteSpace(clave)) throw new InvalidOperationException("Consulta de identificación sin configurar.");
            bool esRuc = identificacion.Length == 13;
            string ruta = esRuc ? "ConsultasDatosSri/RucSri?Ruc=" : "ConsultasDatos/ConsultaCedulaV3?Cedula=";
            string url = "http://nessoftfact-001-site6.atempurl.com/api/" + ruta + identificacion + "&Apikey=" + Uri.EscapeDataString(clave);
            using (var respuesta = await cliente.GetAsync(url))
            {
                respuesta.EnsureSuccessStatusCode();
                JToken datos = JToken.Parse(await respuesta.Content.ReadAsStringAsync());
                JObject persona;
                if (esRuc)
                {
                    persona = datos as JObject;
                    if (persona == null || (string)persona["numeroRuc"] != identificacion) return null;
                }
                else
                {
                    // V3 devuelve ["respuesta", false, [persona]] incluso cuando sí encuentra la cédula.
                    var arreglo = datos as JArray;
                    var personas = arreglo != null && arreglo.Count > 2 ? arreglo[2] as JArray : null;
                    persona = personas == null ? null : personas.OfType<JObject>().FirstOrDefault(p => (string)p["cedula"] == identificacion);
                }
                JToken valor = persona == null ? null : persona[esRuc ? "razonSocial" : "nombre"];
                if (valor == null || valor.Type != JTokenType.String || string.IsNullOrWhiteSpace((string)valor)) return null;
                string nombre = ((string)valor).Trim().ToUpperInvariant();
                return nombre.Length <= 300 ? nombre : nombre.Substring(0, 300);
            }
        }
    }
}
