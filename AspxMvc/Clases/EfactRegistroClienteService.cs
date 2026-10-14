using System;
using System.Globalization;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AspxMvc.Clases
{
    internal static class EfactRegistroClienteService
    {
        internal const string Endpoint = "https://efact.numericasoftware.com/api/register";
        internal const string VendedorUrl = "https://efact.numericasoftware.com/register?vendedor=N%C3%BAmerosasesor%C3%ADaleg";
        private static readonly HttpClient Cliente = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        private static readonly object LogLock = new object();

        internal static string RutaLog
        {
            get { return Path.Combine(System.Web.Hosting.HostingEnvironment.IsHosted ? HttpRuntime.AppDomainAppPath : AppDomain.CurrentDomain.BaseDirectory,
                "App_Data", "Efact", "efact-" + DateTime.UtcNow.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log"); }
        }

        private static string TextoSeguroLog(string texto, JObject solicitud)
        {
            if (string.IsNullOrEmpty(texto)) return texto;
            try
            {
                JToken contenido = JToken.Parse(texto);
                var contenedor = contenido as JContainer;
                if (contenedor != null)
                    foreach (JProperty propiedad in contenedor.Descendants().OfType<JProperty>().ToArray())
                        if (new[] { "password", "token", "accesstoken", "access_token", "refreshtoken", "refresh_token", "authorization", "secret", "clave", "contrasena", "contraseña", "api_key", "apikey" }
                            .Contains(propiedad.Name.ToLowerInvariant())) propiedad.Value = "[oculto]";
                texto = contenido.ToString(Formatting.None);
            }
            catch (JsonReaderException) { }
            if (solicitud != null)
                foreach (string valor in solicitud.Properties().Where(p => p.Value.Type == JTokenType.String)
                    .SelectMany(p => new[] { (string)p.Value, ((string)p.Value).Trim() })
                    .Where(v => !string.IsNullOrEmpty(v)).Distinct().OrderByDescending(v => v.Length))
                    texto = texto.Replace(JsonConvert.ToString(valor), JsonConvert.ToString("[dato omitido]"))
                        .Replace(valor, "[dato omitido]");
            return texto.Length <= 6000 ? texto : texto.Substring(0, 6000) + " [truncado]";
        }

        internal static void RegistrarLog(string referencia, string etapa, int clienteId,
            JObject solicitud = null, string detalle = null, int? http = null)
        {
            try
            {
                JObject resumen = null;
                if (solicitud != null)
                {
                    resumen = (JObject)solicitud.DeepClone();
                    foreach (JProperty campo in resumen.Properties())
                        if (campo.Name != "tipoCliente" && campo.Name != "tipoDocumento" && campo.Name != "vendedorUrl")
                            campo.Value = string.IsNullOrWhiteSpace((string)campo.Value) ? "[vacío]" : "[presente; oculto]";
                }
                var entrada = new JObject
                {
                    ["utc"] = DateTime.UtcNow.ToString("o"), ["referencia"] = referencia,
                    ["etapa"] = etapa, ["clienteId"] = clienteId, ["metodo"] = "POST", ["url"] = Endpoint,
                    ["http"] = http, ["solicitud"] = resumen, ["detalle"] = TextoSeguroLog(detalle, solicitud)
                };
                lock (LogLock)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(RutaLog));
                    File.AppendAllText(RutaLog, entrada.ToString(Formatting.None) + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("No se pudo escribir el log Efact {0}: {1}", referencia, ex.GetType().Name);
            }
        }

        internal static string TipoDocumento(string codigo, string descripcion)
        {
            string texto = new string((descripcion ?? "").Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).ToUpperInvariant();
            string valor = (codigo ?? "").Trim().ToUpperInvariant();
            if (texto.Contains("PASAP") || texto.Contains("EXTER") || texto.Contains("EXTRAN") || valor == "PASAPORTE" || valor == "EXTERIOR") return "EXTERIOR";
            if (texto.Contains("RUC") || valor == "RUC") return "RUC";
            if (texto.Contains("CED") || valor == "CEDULA") return "CEDULA";
            if (valor == "04" || valor == "01") return "RUC";
            if (valor == "05" || valor == "02") return "CEDULA";
            if (valor == "06") return "EXTERIOR";
            throw new InvalidOperationException("Seleccione cédula, RUC o identificación del exterior para Efact.");
        }

        internal static JObject CrearSolicitud(int tipoCliente, string nombres, string apellidos, string razonSocial,
            string email, string direccion, string celular, string tipoDocumento, string identificacion, string password)
        {
            if (tipoCliente != 1 && tipoCliente != 2) throw new InvalidOperationException("Seleccione persona natural o empresa para Efact.");
            if (tipoDocumento != "CEDULA" && tipoDocumento != "RUC" && tipoDocumento != "EXTERIOR")
                throw new InvalidOperationException("El documento no es válido para Efact.");
            if (tipoCliente == 2 && tipoDocumento == "CEDULA")
                throw new InvalidOperationException("Para una empresa seleccione RUC o identificación del exterior.");
            if (string.IsNullOrWhiteSpace(password)) throw new InvalidOperationException("La contraseña para crear el usuario en Efact es obligatoria.");
            if (password.Length > 50) throw new InvalidOperationException("La contraseña de Efact no puede superar los 50 caracteres admitidos por las credenciales del CRM.");
            string[] requeridos = tipoCliente == 1
                ? new[] { nombres, apellidos, email, direccion, celular, identificacion }
                : new[] { razonSocial, email, direccion, celular, identificacion };
            if (requeridos.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException("Complete nombre y apellidos o razón social, correo, dirección, celular e identificación para registrar en Efact.");

            var solicitud = new JObject();
            if (tipoCliente == 1)
            {
                solicitud["nombres"] = nombres.Trim();
                solicitud["apellidos"] = apellidos.Trim();
            }
            else solicitud["razonSocial"] = razonSocial.Trim();
            solicitud["email"] = email.Trim();
            solicitud["direccion"] = direccion.Trim();
            solicitud["celular"] = celular.Trim();
            solicitud["tipoDocumento"] = tipoDocumento;
            solicitud["identificacion"] = identificacion.Trim();
            solicitud["password"] = password;
            solicitud["tipoCliente"] = tipoCliente;
            solicitud["vendedorUrl"] = VendedorUrl;
            return solicitud;
        }

        internal static Task RegistrarAsync(JObject solicitud)
        {
            return RegistrarAsync(solicitud, Cliente);
        }

        internal static Task RegistrarAsync(JObject solicitud, string referencia, int clienteId)
        {
            return RegistrarAsync(solicitud, Cliente, referencia, clienteId);
        }

        private static string ObtenerMensajeError(string contenido)
        {
            if (string.IsNullOrWhiteSpace(contenido)) return "";
            try
            {
                JToken respuesta = JToken.Parse(contenido);
                JObject objeto = respuesta as JObject;
                var mensajes = objeto == null ? new[] { respuesta } : new[]
                {
                    objeto["message"], objeto["mensaje"], objeto["error"],
                    objeto["errors"], objeto["errores"], objeto["detail"]
                };
                return string.Join(" ", mensajes.Where(t => t != null)
                    .SelectMany(t => t is JContainer ? ((JContainer)t).Descendants() : new[] { t })
                    .Where(t => t.Type == JTokenType.String).Select(t => (string)t)
                    .Where(t => !string.IsNullOrWhiteSpace(t)).Distinct());
            }
            catch (JsonReaderException)
            {
                return contenido.TrimStart().StartsWith("<", StringComparison.Ordinal) ? "" : contenido.Trim();
            }
        }

        internal static Task RegistrarAsync(JObject solicitud, HttpClient cliente)
        {
            return RegistrarAsync(solicitud, cliente, Guid.NewGuid().ToString("N"), 0);
        }

        private static async Task RegistrarAsync(JObject solicitud, HttpClient cliente, string referencia, int clienteId)
        {
            RegistrarLog(referencia, "POST_INICIO", clienteId, solicitud);
            try
            {
                using (var peticion = new HttpRequestMessage(HttpMethod.Post, Endpoint))
                {
                    peticion.Content = new StringContent(solicitud.ToString(Formatting.None), Encoding.UTF8, "application/json");
                    peticion.Headers.Accept.ParseAdd("application/json");
                    using (var respuesta = await cliente.SendAsync(peticion).ConfigureAwait(false))
                    {
                        string contenido = respuesta.Content == null ? "" : await respuesta.Content.ReadAsStringAsync().ConfigureAwait(false);
                        RegistrarLog(referencia, "POST_RESPUESTA", clienteId, solicitud, contenido, (int)respuesta.StatusCode);
                        bool rechazo = false;
                        try
                        {
                            JObject resultado = JObject.Parse(contenido);
                            rechazo = resultado["success"] != null && resultado["success"].Type == JTokenType.Boolean
                                && !(bool)resultado["success"];
                        }
                        catch (JsonReaderException) { }
                        if (!respuesta.IsSuccessStatusCode || rechazo)
                        {
                            string mensaje = ObtenerMensajeError(contenido);
                            string password = (string)solicitud["password"];
                            if (!string.IsNullOrEmpty(password)) mensaje = mensaje.Replace(password, "[oculta]");
                            throw new InvalidOperationException("Efact no confirmó el registro (HTTP " + (int)respuesta.StatusCode + ")."
                                + (mensaje == "" ? "" : " " + mensaje));
                        }
                    }
                }
            }
            catch (TaskCanceledException)
            {
                RegistrarLog(referencia, "POST_TIMEOUT", clienteId);
                throw new InvalidOperationException("Efact no respondió a tiempo. Compruebe si el usuario se creó antes de reintentar.");
            }
            catch (HttpRequestException)
            {
                RegistrarLog(referencia, "POST_CONEXION_ERROR", clienteId);
                throw new InvalidOperationException("No fue posible conectar con Efact. Compruebe el registro antes de reintentar.");
            }
        }
    }
}
