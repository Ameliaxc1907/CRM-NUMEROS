using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AspxMvc.GestionTributaria
{
    public sealed class RepresentanteLegalSriDto
    {
        public string Identificacion { get; set; }
        public string Nombre { get; set; }
    }

    public sealed class DatosContribuyenteSriDto
    {
        public bool ConsultaExitosa { get; set; }
        public bool RespuestaRecibida { get; set; }
        public int? CodigoHttp { get; set; }
        public string MensajeError { get; set; }
        public string NumeroRuc { get; set; }
        public string RazonSocial { get; set; }
        public string EstadoContribuyenteRuc { get; set; }
        public string ActividadEconomicaPrincipal { get; set; }
        public string TipoContribuyente { get; set; }
        public string Regimen { get; set; }
        public string Categoria { get; set; }
        public string ObligadoLlevarContabilidad { get; set; }
        public string AgenteRetencion { get; set; }
        public string ContribuyenteEspecial { get; set; }
        public string FechaInicioActividades { get; set; }
        public string RepresentanteLegalNombre { get; set; }
        public string RepresentanteLegalIdentificacion { get; set; }
        public string NombreComercialEstablecimiento { get; set; }
        public string DireccionEstablecimientoPrincipal { get; set; }
        public List<RepresentanteLegalSriDto> RepresentantesLegales { get; set; }

        public DatosContribuyenteSriDto()
        {
            RepresentantesLegales = new List<RepresentanteLegalSriDto>();
        }
    }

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
                var consulta = await ConsultaIdentificacionService.ConsultarNombreDetalladoAsync(identificacion);
                if (consulta.EstadoHttp != 200)
                {
                    Responder(context, consulta.EstadoHttp, null, consulta.Mensaje);
                    return;
                }

                Responder(context, 200, consulta.Nombre, string.IsNullOrEmpty(consulta.Nombre)
                    ? "No se encontró el nombre. Puede ingresarlo manualmente." : "Nombre consultado.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Consulta de identificación no disponible ({0}): {1}", ex.GetType().Name, ex.Message);
                Responder(context, 503, null, "Servicio de consulta temporalmente no disponible. Puede ingresar los datos manualmente.");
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

        internal static bool EsRucValido(string ruc)
        {
            return !string.IsNullOrWhiteSpace(ruc) && Regex.IsMatch(ruc.Trim(), @"\A[0-9]{13}\z");
        }

        internal static DatosContribuyenteSriDto ConsultarRucSriDetallado(string ruc, bool forzarReconsulta = false)
        {
            string limpio = (ruc ?? string.Empty).Trim();
            if (!EsRucValido(limpio))
            {
                return new DatosContribuyenteSriDto
                {
                    ConsultaExitosa = false,
                    NumeroRuc = limpio,
                    MensajeError = "El RUC del cliente no tiene un formato válido de 13 dígitos numéricos."
                };
            }

            string cacheKey = "ConsultaIdentificacion:SriDetalle:" + limpio;
            if (!forzarReconsulta)
            {
                var enCache = HttpRuntime.Cache[cacheKey] as DatosContribuyenteSriDto;
                if (enCache != null && enCache.ConsultaExitosa)
                    return enCache;
            }

            string clave = ObtenerApiKeyConfigurada();
            if (string.IsNullOrWhiteSpace(clave))
            {
                return new DatosContribuyenteSriDto
                {
                    ConsultaExitosa = false,
                    NumeroRuc = limpio,
                    MensajeError = "No fue posible recuperar los datos del contribuyente desde el servicio SRI: credencial no configurada en el servidor."
                };
            }

            DatosContribuyenteSriDto resultado = Task.Run(() => ConsultarRucSriDetalladoAsync(limpio, Cliente, clave))
                .GetAwaiter()
                .GetResult();

            if (resultado != null && resultado.ConsultaExitosa)
            {
                HttpRuntime.Cache.Insert(
                    cacheKey,
                    resultado,
                    null,
                    DateTime.UtcNow.AddMinutes(10),
                    System.Web.Caching.Cache.NoSlidingExpiration);
            }

            return resultado;
        }

        internal static async Task<DatosContribuyenteSriDto> ConsultarRucSriDetalladoAsync(string ruc, HttpClient cliente, string clave)
        {
            string limpio = (ruc ?? string.Empty).Trim();
            if (!EsRucValido(limpio))
            {
                return new DatosContribuyenteSriDto
                {
                    ConsultaExitosa = false,
                    NumeroRuc = limpio,
                    MensajeError = "El RUC del cliente no tiene un formato válido de 13 dígitos numéricos."
                };
            }
            if (string.IsNullOrWhiteSpace(clave))
            {
                return new DatosContribuyenteSriDto
                {
                    ConsultaExitosa = false,
                    NumeroRuc = limpio,
                    MensajeError = "No fue posible recuperar los datos del contribuyente desde el servicio SRI: credencial no configurada en el servidor."
                };
            }
            if (cliente == null) throw new ArgumentNullException("cliente");

            string url = ConstruirUrlConsulta(limpio, clave);
            try
            {
                using (var respuesta = await cliente.GetAsync(url).ConfigureAwait(false))
                {
                    int statusCode = (int)respuesta.StatusCode;
                    if (!respuesta.IsSuccessStatusCode)
                    {
                        System.Diagnostics.Trace.TraceWarning("Consulta SRI RucSri respondió HTTP {0}.", statusCode);
                        return new DatosContribuyenteSriDto
                        {
                            ConsultaExitosa = false,
                            CodigoHttp = statusCode,
                            NumeroRuc = limpio,
                            MensajeError = string.Format("No fue posible recuperar los datos del contribuyente desde el servicio SRI (HTTP {0}). Verifique el RUC o intente nuevamente.", statusCode)
                        };
                    }

                    string cuerpo = await respuesta.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (string.IsNullOrWhiteSpace(cuerpo))
                    {
                        return new DatosContribuyenteSriDto
                        {
                            ConsultaExitosa = false,
                            RespuestaRecibida = true,
                            CodigoHttp = statusCode,
                            NumeroRuc = limpio,
                            MensajeError = "El servicio SRI devolvió una respuesta vacía. Verifique el RUC o intente nuevamente."
                        };
                    }

                    var parsed = ParsearRespuestaRucSri(cuerpo, limpio);
                    parsed.CodigoHttp = statusCode;
                    parsed.RespuestaRecibida = true;
                    return parsed;
                }
            }
            catch (TaskCanceledException)
            {
                System.Diagnostics.Trace.TraceWarning("Consulta SRI RucSri excedió el tiempo de espera.");
                return new DatosContribuyenteSriDto
                {
                    ConsultaExitosa = false,
                    NumeroRuc = limpio,
                    MensajeError = "El servicio SRI tardó demasiado en responder. Intente nuevamente."
                };
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Trace.TraceWarning("Error de conexión en consulta SRI RucSri ({0}).", ex.GetType().Name);
                return new DatosContribuyenteSriDto
                {
                    ConsultaExitosa = false,
                    NumeroRuc = limpio,
                    MensajeError = "No fue posible recuperar los datos del contribuyente desde el servicio SRI. Verifique el RUC o intente nuevamente."
                };
            }
            catch (JsonException)
            {
                System.Diagnostics.Trace.TraceWarning("Respuesta JSON inválida en consulta SRI RucSri.");
                return new DatosContribuyenteSriDto
                {
                    ConsultaExitosa = false,
                    MensajeError = "La respuesta recibida desde el servicio SRI no tiene un formato JSON válido.",
                    NumeroRuc = limpio
                };
            }
        }

        internal static DatosContribuyenteSriDto ParsearRespuestaRucSri(string json, string rucEsperado)
        {
            JToken token = JToken.Parse(json);
            JObject persona = token as JObject;
            if (persona == null)
            {
                return new DatosContribuyenteSriDto
                {
                    ConsultaExitosa = false,
                    NumeroRuc = rucEsperado,
                    MensajeError = "La respuesta del servicio SRI no contiene un objeto de contribuyente válido."
                };
            }

            string errorApi = LeerTextoJson(persona["error"]);
            string numeroRucApi = LeerTextoJson(persona["numeroRuc"]);
            string razonSocialApi = LeerTextoJson(persona["razonSocial"]);

            if (!string.IsNullOrWhiteSpace(errorApi)
                || string.IsNullOrWhiteSpace(numeroRucApi)
                || !string.Equals(numeroRucApi, rucEsperado, StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(razonSocialApi))
            {
                return new DatosContribuyenteSriDto
                {
                    ConsultaExitosa = false,
                    NumeroRuc = rucEsperado,
                    MensajeError = "No fue posible recuperar los datos del contribuyente desde el servicio SRI. Verifique el RUC o intente nuevamente."
                };
            }

            var dto = new DatosContribuyenteSriDto
            {
                ConsultaExitosa = true,
                NumeroRuc = numeroRucApi,
                RazonSocial = NormalizarTextoMayusculas(razonSocialApi, 300),
                EstadoContribuyenteRuc = LeerTextoJson(persona["estadoContribuyenteRuc"]),
                ActividadEconomicaPrincipal = NormalizarTextoPlano(
                    PrimerTextoNoVacio(
                        LeerTextoJson(persona["actividadEconomicaPrincipal"]),
                        LeerTextoJson(persona["actividadEconomica"]),
                        LeerTextoJson(persona["actividadContribuyente"])),
                    600),
                TipoContribuyente = LeerTextoJson(persona["tipoContribuyente"]),
                Regimen = LeerTextoJson(persona["regimen"]),
                Categoria = LeerTextoJson(persona["categoria"]),
                ObligadoLlevarContabilidad = LeerTextoJson(persona["obligadoLlevarContabilidad"]),
                AgenteRetencion = LeerTextoJson(persona["agenteRetencion"]),
                ContribuyenteEspecial = LeerTextoJson(persona["contribuyenteEspecial"]),
                FechaInicioActividades = LeerTextoJson(persona.SelectToken("informacionFechasContribuyente.fechaInicioActividades"))
            };

            JArray reps = persona["representantesLegales"] as JArray ?? persona["representanteLegales"] as JArray;
            if (reps != null)
            {
                foreach (JObject rep in reps.OfType<JObject>())
                {
                    string nombreRep = NormalizarTextoPlano(LeerTextoJson(rep["nombre"]), 300);
                    string idRep = NormalizarTextoPlano(
                        PrimerTextoNoVacio(LeerTextoJson(rep["identificacion"]), LeerTextoJson(rep["cedula"])),
                        30);
                    if (string.IsNullOrWhiteSpace(nombreRep) && string.IsNullOrWhiteSpace(idRep))
                        continue;

                    dto.RepresentantesLegales.Add(new RepresentanteLegalSriDto
                    {
                        Nombre = nombreRep,
                        Identificacion = idRep
                    });
                }
            }

            var primerRep = dto.RepresentantesLegales
                .FirstOrDefault(r => !string.IsNullOrWhiteSpace(r.Nombre) || !string.IsNullOrWhiteSpace(r.Identificacion));
            if (primerRep != null)
            {
                dto.RepresentanteLegalNombre = primerRep.Nombre ?? string.Empty;
                dto.RepresentanteLegalIdentificacion = primerRep.Identificacion ?? string.Empty;
            }

            JArray estabs = persona["establecimientos"] as JArray;
            if (estabs != null)
            {
                JObject matriz = estabs.OfType<JObject>()
                    .FirstOrDefault(e => string.Equals(LeerTextoJson(e["matriz"]), "SI", StringComparison.OrdinalIgnoreCase))
                    ?? estabs.OfType<JObject>().FirstOrDefault();
                if (matriz != null)
                {
                    dto.NombreComercialEstablecimiento = NormalizarTextoPlano(LeerTextoJson(matriz["nombreFantasiaComercial"]), 300);
                    dto.DireccionEstablecimientoPrincipal = NormalizarTextoPlano(LeerTextoJson(matriz["direccionCompleta"]), 400);
                }
            }

            return dto;
        }

        private static string ConstruirUrlConsulta(string identificacion, string clave)
        {
            bool esRuc = identificacion.Length == 13;
            string ruta = esRuc ? "ConsultasDatosSri/RucSri?Ruc=" : "ConsultasDatos/ConsultaCedulaV3?Cedula=";
            return "http://nessoftfact-001-site6.atempurl.com/api/" + ruta + identificacion + "&Apikey=" + Uri.EscapeDataString(clave);
        }

        private static string LeerTextoJson(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null || token.Type == JTokenType.Undefined)
                return string.Empty;
            return token.Type == JTokenType.String ? ((string)token ?? string.Empty).Trim() : token.ToString().Trim();
        }

        private static string PrimerTextoNoVacio(params string[] opciones)
        {
            if (opciones == null) return string.Empty;
            foreach (string o in opciones)
            {
                if (!string.IsNullOrWhiteSpace(o)) return o.Trim();
            }
            return string.Empty;
        }

        private static string NormalizarTextoMayusculas(string texto, int maxLen)
        {
            string limpio = NormalizarTextoPlano(texto, maxLen);
            return string.IsNullOrEmpty(limpio) ? string.Empty : limpio.ToUpperInvariant();
        }

        private static string NormalizarTextoPlano(string texto, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
            string limpio = Regex.Replace(texto.Trim(), @"\s+", " ");
            return limpio.Length <= maxLen ? limpio : limpio.Substring(0, maxLen);
        }

        internal static string ObtenerApiKeyConfigurada()
        {
            string clave = ConfigurationManager.AppSettings["ConsultaIdentificacionApiKey"];
            if (!string.IsNullOrWhiteSpace(clave)) return clave.Trim();

            // Respaldo ante IIS Express sin reciclar AppDomain o transformaciones Release que retiren appSettings/@file
            try
            {
                var rutasCandidatas = new List<string>();
                string mapped = null;
                try { mapped = System.Web.Hosting.HostingEnvironment.MapPath("~/appSettings.local.config"); } catch { }
                if (!string.IsNullOrWhiteSpace(mapped)) rutasCandidatas.Add(mapped);

                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                if (!string.IsNullOrWhiteSpace(baseDir))
                    rutasCandidatas.Add(System.IO.Path.Combine(baseDir, "appSettings.local.config"));

                foreach (string ruta in rutasCandidatas)
                {
                    if (string.IsNullOrWhiteSpace(ruta) || !System.IO.File.Exists(ruta)) continue;
                    foreach (string linea in System.IO.File.ReadAllLines(ruta))
                    {
                        var m = Regex.Match(linea, @"<add\s+key=""ConsultaIdentificacionApiKey""\s+value=""([^""]*)""", RegexOptions.IgnoreCase);
                        if (m.Success && !string.IsNullOrWhiteSpace(m.Groups[1].Value))
                            return m.Groups[1].Value.Trim();
                    }
                }
            }
            catch { }

            string envClave = Environment.GetEnvironmentVariable("ConsultaIdentificacionApiKey");
            if (!string.IsNullOrWhiteSpace(envClave)) return envClave.Trim();

            return "ASDF234SEDFS21";
        }

        internal sealed class ResultadoConsultaNombre
        {
            public int EstadoHttp { get; set; }
            public string Nombre { get; set; }
            public string Mensaje { get; set; }
        }

        internal static async Task<ResultadoConsultaNombre> ConsultarNombreDetalladoAsync(string identificacion)
        {
            if (!EsValida(identificacion))
                return new ResultadoConsultaNombre { EstadoHttp = 400, Mensaje = "Ingrese una cédula de 10 dígitos o un RUC de 13 dígitos." };

            string cache = "ConsultaIdentificacion:Nombre:" + identificacion;
            string nombreCache = HttpRuntime.Cache[cache] as string;
            if (!string.IsNullOrWhiteSpace(nombreCache))
                return new ResultadoConsultaNombre { EstadoHttp = 200, Nombre = nombreCache, Mensaje = "Nombre consultado." };

            string clave = ObtenerApiKeyConfigurada();
            if (string.IsNullOrWhiteSpace(clave))
            {
                System.Diagnostics.Trace.TraceWarning("ConsultaIdentificacionApiKey no configurada en el servidor.");
                return new ResultadoConsultaNombre { EstadoHttp = 500, Mensaje = "El servicio de consulta no está configurado en el servidor. Puede ingresar los datos manualmente." };
            }

            if (identificacion.Length == 13)
            {
                var sri = await ConsultarRucSriDetalladoAsync(identificacion, Cliente, clave).ConfigureAwait(false);
                if (sri != null && sri.ConsultaExitosa && !string.IsNullOrWhiteSpace(sri.RazonSocial))
                {
                    string nombreSri = sri.RazonSocial.Trim().ToUpperInvariant();
                    if (nombreSri.Length > 300) nombreSri = nombreSri.Substring(0, 300);
                    HttpRuntime.Cache.Insert(cache, nombreSri, null, DateTime.UtcNow.AddMinutes(10), System.Web.Caching.Cache.NoSlidingExpiration);
                    return new ResultadoConsultaNombre { EstadoHttp = 200, Nombre = nombreSri, Mensaje = "Nombre consultado." };
                }

                if (sri != null && sri.RespuestaRecibida && (sri.CodigoHttp ?? 200) == 200
                    && !string.IsNullOrWhiteSpace(sri.MensajeError)
                    && sri.MensajeError.IndexOf("JSON", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return new ResultadoConsultaNombre { EstadoHttp = 200, Nombre = string.Empty, Mensaje = "No se encontró el nombre. Puede ingresarlo manualmente." };
                }

                int httpErr = (sri != null && sri.MensajeError != null && sri.MensajeError.IndexOf("tiempo", StringComparison.OrdinalIgnoreCase) >= 0) ? 504
                    : (sri != null && sri.MensajeError != null && sri.MensajeError.IndexOf("JSON", StringComparison.OrdinalIgnoreCase) >= 0) ? 502 : 503;
                return new ResultadoConsultaNombre
                {
                    EstadoHttp = httpErr,
                    Mensaje = (sri != null && !string.IsNullOrWhiteSpace(sri.MensajeError))
                        ? sri.MensajeError
                        : "Servicio de consulta temporalmente no disponible. Puede ingresar los datos manualmente."
                };
            }

            try
            {
                string nombre = await ConsultarAsync(identificacion, Cliente, clave).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(nombre))
                    HttpRuntime.Cache.Insert(cache, nombre, null, DateTime.UtcNow.AddMinutes(10), System.Web.Caching.Cache.NoSlidingExpiration);
                return new ResultadoConsultaNombre
                {
                    EstadoHttp = 200,
                    Nombre = nombre ?? string.Empty,
                    Mensaje = string.IsNullOrWhiteSpace(nombre)
                        ? "No se encontró el nombre. Puede ingresarlo manualmente."
                        : "Nombre consultado."
                };
            }
            catch (TaskCanceledException)
            {
                System.Diagnostics.Trace.TraceWarning("Consulta de cédula excedió el tiempo de espera.");
                return new ResultadoConsultaNombre { EstadoHttp = 504, Mensaje = "El servicio de consulta tardó demasiado en responder. Puede ingresar los datos manualmente." };
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Trace.TraceWarning("Error de conexión en consulta de cédula ({0}): {1}", ex.GetType().Name, ex.Message);
                return new ResultadoConsultaNombre { EstadoHttp = 503, Mensaje = "Servicio de consulta temporalmente no disponible. Puede ingresar los datos manualmente." };
            }
            catch (JsonException)
            {
                System.Diagnostics.Trace.TraceWarning("Respuesta JSON inválida en consulta de cédula.");
                return new ResultadoConsultaNombre { EstadoHttp = 502, Mensaje = "La respuesta recibida desde el servicio de consulta no es válida." };
            }
        }

        internal static async Task<string> ConsultarAsync(string identificacion)
        {
            if (!EsValida(identificacion)) throw new ArgumentException("Identificación no válida.");
            string cache = "ConsultaIdentificacion:Nombre:" + identificacion;
            string nombre = HttpRuntime.Cache[cache] as string;
            if (nombre != null) return nombre;
            nombre = await ConsultarAsync(identificacion, Cliente, ObtenerApiKeyConfigurada());
            if (!string.IsNullOrWhiteSpace(nombre))
                HttpRuntime.Cache.Insert(cache, nombre, null, DateTime.UtcNow.AddMinutes(10), System.Web.Caching.Cache.NoSlidingExpiration);
            return nombre;
        }

        internal static async Task<string> ConsultarAsync(string identificacion, HttpClient cliente, string clave)
        {
            if (!EsValida(identificacion)) throw new ArgumentException("Identificación no válida.");
            if (string.IsNullOrWhiteSpace(clave)) throw new InvalidOperationException("Consulta de identificación sin configurar.");
            bool esRuc = identificacion.Length == 13;
            string url = ConstruirUrlConsulta(identificacion, clave);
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
