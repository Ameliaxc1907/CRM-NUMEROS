using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Security;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;

namespace AspxMvc.Clases
{
    internal sealed class SriComprobantesApiClient
    {
        const string HeaderApiKey = "XApiKey";
        const string ConfigBaseUrl = "SriApiBaseUrl";
        const string ConfigRetencionesBaseUrl = "SriRetencionesApiBaseUrl";
        const string RetencionesBaseUrlLocal = "http://127.0.0.1:8081/";
        const string RutaConsulta = "api/ConsultaComprobantes2/consultar";
        const string ConfigApiKey = "SriApiKey";
        const string ConfigAgentCrmApiKey = "SriAgentCrmApiKey";
        const string ConfigTimeoutMinutes = "SriApiTimeoutMinutes";

        readonly List<Uri> _baseUris;
        readonly string _apiKey;
        readonly TimeSpan _timeout;
        static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore
        };

        internal SriComprobantesApiClient()
        {
            string baseUrl = (ConfigurationManager.AppSettings[ConfigBaseUrl] ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(baseUrl))
                throw new InvalidOperationException("Configure SriApiBaseUrl en Web.config.");

            _baseUris = ObtenerBaseUris(baseUrl);

            int timeoutMinutes;
            if (!int.TryParse((ConfigurationManager.AppSettings[ConfigTimeoutMinutes] ?? "10").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out timeoutMinutes))
                timeoutMinutes = 10;
            if (timeoutMinutes < 10)
                timeoutMinutes = 10;

            _apiKey = (ConfigurationManager.AppSettings[ConfigApiKey] ?? string.Empty).Trim();
            _timeout = TimeSpan.FromMinutes(timeoutMinutes);
        }

        internal static Uri ObtenerApiRetenciones()
        {
            string configurada = ConfigurationManager.AppSettings[ConfigRetencionesBaseUrl];
            string baseUrl = string.IsNullOrWhiteSpace(configurada) ? RetencionesBaseUrlLocal : configurada.Trim();
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out Uri uri)
                || !string.IsNullOrEmpty(uri.UserInfo)
                || (uri.Scheme != Uri.UriSchemeHttps && !(uri.IsLoopback && uri.Scheme == Uri.UriSchemeHttp)))
                throw new InvalidOperationException("Configure SriRetencionesApiBaseUrl con la dirección HTTPS o local de la automatización de IVA.");

            return new Uri(uri, RutaConsulta);
        }

        internal static async Task<SriApiConsultaDiaResultado> ConsultarRetencionesPorEjercicioAsync(
            Uri api, SriConsultaPeticion peticion, int anio, int ultimoMes, CancellationToken cancelacion)
        {
            string ejercicio = anio.ToString(CultureInfo.InvariantCulture);
            string cuerpo = JsonConvert.SerializeObject(new
            {
                peticion.Usuario,
                peticion.UsuarioAdicional,
                peticion.Password,
                Dia = 0,
                Anio = ejercicio,
                Mes = 1,
                Comprobante = peticion.TipoComprobante,
                XMLpdf = peticion.DescargarXml,
                Periodos = Enumerable.Range(1, ultimoMes).Select(mes => new { Anio = ejercicio, Mes = mes })
            });

            var resultado = new SriApiConsultaDiaResultado { Comprobantes = new List<SriComprobante>() };
            using (var handler = new HttpClientHandler { AllowAutoRedirect = false, UseProxy = !api.IsLoopback })
            using (var client = new HttpClient(handler) { Timeout = TimeSpan.FromHours(1) })
            using (var request = new HttpRequestMessage(HttpMethod.Post, api))
            {
                request.Content = new StringContent(cuerpo, Encoding.UTF8, "application/json");
                AplicarApiKey(request, (ConfigurationManager.AppSettings[ConfigApiKey] ?? string.Empty).Trim());
                using (var response = await client.SendAsync(request, cancelacion).ConfigureAwait(false))
                {
                    resultado.CodigoEstadoHttp = (int)response.StatusCode;
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!response.IsSuccessStatusCode)
                    {
                        string detalleBody = ExtraerMensajeRespuestaDetallado(body, response.StatusCode);
                        resultado.EsErrorCredenciales = EsErrorCredenciales(detalleBody, response.StatusCode);
                        resultado.EsSesionExpirada = EsSesionExpirada(detalleBody);
                        resultado.EsBloqueoTemporal = EsBloqueoTemporal(detalleBody);
                        resultado.RequiereVerificacionManual = response.StatusCode == HttpStatusCode.Conflict || EsCaptchaRequerido(detalleBody);
                        resultado.ServicioNoDisponible = response.StatusCode == HttpStatusCode.BadGateway
                            || response.StatusCode == HttpStatusCode.ServiceUnavailable
                            || response.StatusCode == HttpStatusCode.GatewayTimeout
                            || response.StatusCode == HttpStatusCode.InternalServerError;
                        resultado.Mensaje = ExtraerMensajeRespuesta(body, response.StatusCode);
                        return resultado;
                    }

                    return ParsearRespuestaExitosaJson(body, response.StatusCode);
                }
            }
        }

        internal static async Task<SriApiConsultaDiaResultado> ConsultarRetencionesPorMesesAsync(
            Uri api, SriConsultaPeticion peticion, int anio, IEnumerable<int> meses, CancellationToken cancelacion)
        {
            var mesesOrdenados = (meses ?? Enumerable.Empty<int>())
                .Where(m => m >= 1 && m <= 12)
                .Distinct()
                .OrderBy(m => m)
                .ToList();

            if (mesesOrdenados.Count == 0)
            {
                return new SriApiConsultaDiaResultado
                {
                    Exitoso = true,
                    SinDatos = true,
                    Comprobantes = new List<SriComprobante>()
                };
            }

            string ejercicio = anio.ToString(CultureInfo.InvariantCulture);
            string cuerpo = JsonConvert.SerializeObject(new
            {
                peticion.Usuario,
                peticion.UsuarioAdicional,
                peticion.Password,
                Dia = 0,
                Anio = ejercicio,
                Mes = mesesOrdenados[0],
                Comprobante = peticion.TipoComprobante,
                XMLpdf = peticion.DescargarXml,
                Periodos = mesesOrdenados.Select(mes => new { Anio = ejercicio, Mes = mes })
            });

            var resultado = new SriApiConsultaDiaResultado { Comprobantes = new List<SriComprobante>() };
            using (var handler = new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                UseProxy = !api.IsLoopback,
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            })
            using (var client = new HttpClient(handler) { Timeout = TimeSpan.FromHours(1) })
            using (var request = new HttpRequestMessage(HttpMethod.Post, api))
            {
                request.Content = new StringContent(cuerpo, Encoding.UTF8, "application/json");
                AplicarApiKey(request, (ConfigurationManager.AppSettings[ConfigApiKey] ?? string.Empty).Trim());
                using (var response = await client.SendAsync(request, cancelacion).ConfigureAwait(false))
                {
                    resultado.CodigoEstadoHttp = (int)response.StatusCode;
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!response.IsSuccessStatusCode)
                    {
                        string detalleBody = ExtraerMensajeRespuestaDetallado(body, response.StatusCode);
                        resultado.Mensaje = ExtraerMensajeRespuesta(body, response.StatusCode);
                        resultado.EsErrorCredenciales = EsErrorCredenciales(detalleBody, response.StatusCode);
                        resultado.EsSesionExpirada = EsSesionExpirada(detalleBody);
                        resultado.EsBloqueoTemporal = EsBloqueoTemporal(detalleBody);
                        resultado.RequiereVerificacionManual = response.StatusCode == HttpStatusCode.Conflict || EsCaptchaRequerido(detalleBody);
                        resultado.ServicioNoDisponible = response.StatusCode == HttpStatusCode.BadGateway
                            || response.StatusCode == HttpStatusCode.ServiceUnavailable
                            || response.StatusCode == HttpStatusCode.GatewayTimeout
                            || response.StatusCode == HttpStatusCode.InternalServerError;
                        return resultado;
                    }

                    return ParsearRespuestaExitosaJson(body, response.StatusCode);
                }
            }
        }

        /// <summary>
        /// Encola un trabajo autorizado para servicios 66 o 67 en POST /SriAgent/jobs/enqueue,
        /// enviando las credenciales obtenidas desde dbo.CLIENTEPASSWORD únicamente por HTTPS y en memoria.
        /// No altera el flujo síncrono/asíncrono existente de ArrastreIvaSriService.
        /// </summary>
        internal static string ObtenerCrmApiKeyAgente(string apiKeyOverride = null)
        {
            if (!string.IsNullOrWhiteSpace(apiKeyOverride))
                return apiKeyOverride.Trim();
            // Clave dedicada exclusiva para endpoints /SriAgent/* (no mezcla SriApiKey tradicional).
            return (ConfigurationManager.AppSettings[ConfigAgentCrmApiKey] ?? string.Empty).Trim();
        }

        internal static async Task<SriAgentEnqueueResultado> EncolarTrabajoAgente66O67Async(
            int servicioId,
            int ordenId,
            int clienteId,
            int usuarioSolicitanteId,
            SriConsultaPeticion peticion,
            IEnumerable<Tuple<int, int>> periodos,
            CancellationToken cancelacion,
            string idempotencyKey = null,
            string apiBaseUrlOverride = null,
            string apiKeyOverride = null)
        {
            if (servicioId != 66 && servicioId != 67)
                throw new InvalidOperationException("Solo se autoriza encolar servicios 66 y 67.");
            if (ordenId <= 0 || clienteId <= 0 || usuarioSolicitanteId <= 0)
                throw new InvalidOperationException("OrdenId, ClienteId y UsuarioSolicitanteId son obligatorios.");
            if (peticion == null || string.IsNullOrWhiteSpace(peticion.Usuario) || string.IsNullOrWhiteSpace(peticion.Password))
                throw new InvalidOperationException("Credenciales SRI incompletas.");

            var listaPeriodos = (periodos ?? Enumerable.Empty<Tuple<int, int>>())
                .Where(p => p != null && p.Item1 >= 2015 && p.Item2 >= 1 && p.Item2 <= 12)
                .Distinct()
                .OrderBy(p => p.Item1).ThenBy(p => p.Item2)
                .ToList();
            if (listaPeriodos.Count == 0)
                throw new InvalidOperationException("Se requiere al menos un período fiscal válido.");

            return await EnviarEncoladoAgenteAsync(
                servicioId, ordenId, clienteId, usuarioSolicitanteId, peticion, listaPeriodos, cancelacion, idempotencyKey, 0, apiBaseUrlOverride, apiKeyOverride).ConfigureAwait(false);
        }

        internal static async Task<SriAgentEnqueueResultado> EncolarTrabajoAgenteAsync(
            int servicioId,
            int ordenId,
            int clienteId,
            int usuarioSolicitanteId,
            SriConsultaPeticion peticion,
            IEnumerable<Tuple<int, int>> periodos,
            CancellationToken cancelacion,
            string idempotencyKey = null,
            int dia = 0,
            string apiBaseUrlOverride = null,
            string apiKeyOverride = null)
        {
            if (servicioId != 66 && servicioId != 67 && servicioId != 68 && servicioId != 69 && servicioId != 0)
                throw new InvalidOperationException("ServicioId fuera de alcance para agente SRI.");
            if (servicioId != 0 && (ordenId <= 0 || clienteId <= 0 || usuarioSolicitanteId <= 0))
                throw new InvalidOperationException("OrdenId, ClienteId y UsuarioSolicitanteId son obligatorios.");
            if (servicioId == 0 && (clienteId <= 0 || ordenId < 0 || usuarioSolicitanteId < 0))
                throw new InvalidOperationException("ClienteId (> 0) es obligatorio para Declaración de IVA.");
            if (peticion == null || string.IsNullOrWhiteSpace(peticion.Usuario) || string.IsNullOrWhiteSpace(peticion.Password))
                throw new InvalidOperationException("Credenciales SRI incompletas.");

            var listaPeriodos = (periodos ?? Enumerable.Empty<Tuple<int, int>>())
                .Where(p => p != null && p.Item1 >= 2015 && p.Item2 >= 1 && p.Item2 <= 12)
                .Distinct()
                .OrderBy(p => p.Item1).ThenBy(p => p.Item2)
                .ToList();
            if (listaPeriodos.Count == 0)
                throw new InvalidOperationException("Se requiere al menos un período fiscal válido.");

            return await EnviarEncoladoAgenteAsync(
                servicioId, ordenId, clienteId, usuarioSolicitanteId, peticion, listaPeriodos, cancelacion, idempotencyKey, dia, apiBaseUrlOverride, apiKeyOverride).ConfigureAwait(false);
        }

        private static async Task<SriAgentEnqueueResultado> EnviarEncoladoAgenteAsync(
            int servicioId,
            int ordenId,
            int clienteId,
            int usuarioSolicitanteId,
            SriConsultaPeticion peticion,
            List<Tuple<int, int>> listaPeriodos,
            CancellationToken cancelacion,
            string idempotencyKey,
            int dia,
            string apiBaseUrlOverride,
            string apiKeyOverride)
        {
            var endpoint = ConstruirEndpointAgente("SriAgent/jobs/enqueue", apiBaseUrlOverride);
            string cuerpo = JsonConvert.SerializeObject(new
            {
                ServicioId = servicioId,
                OrdenId = ordenId,
                ClienteId = clienteId,
                UsuarioSolicitanteId = usuarioSolicitanteId,
                TipoComprobante = 6,
                Dia = dia,
                Anio = listaPeriodos[0].Item1.ToString(CultureInfo.InvariantCulture),
                Mes = listaPeriodos[0].Item2,
                Periodos = listaPeriodos.Select(p => new { anio = p.Item1.ToString(CultureInfo.InvariantCulture), mes = p.Item2 }),
                DescargarXml = true,
                IdempotencyKey = idempotencyKey,
                Credenciales = new
                {
                    Usuario = peticion.Usuario.Trim(),
                    Password = peticion.Password,
                    UsuarioAdicional = peticion.UsuarioAdicional
                }
            });

            using (var handler = new HttpClientHandler { AllowAutoRedirect = false, UseProxy = !endpoint.IsLoopback })
            using (var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) })
            using (var request = new HttpRequestMessage(HttpMethod.Post, endpoint))
            {
                request.Content = new StringContent(cuerpo, Encoding.UTF8, "application/json");
                AplicarApiKey(request, ObtenerCrmApiKeyAgente(apiKeyOverride));
                using (var response = await client.SendAsync(request, cancelacion).ConfigureAwait(false))
                {
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var res = new SriAgentEnqueueResultado { CodigoEstadoHttp = (int)response.StatusCode };
                    if (!response.IsSuccessStatusCode)
                    {
                        res.Aceptado = false;
                        res.Mensaje = ExtraerMensajeRespuesta(body, response.StatusCode);
                        return res;
                    }

                    var json = JObject.Parse(body);
                    res.Aceptado = (bool?)json.GetValue("accepted", StringComparison.OrdinalIgnoreCase) ?? false;
                    res.JobId = (string)json.GetValue("jobId", StringComparison.OrdinalIgnoreCase) ?? string.Empty;
                    res.Estado = (string)json.GetValue("estado", StringComparison.OrdinalIgnoreCase) ?? string.Empty;
                    res.Mensaje = (string)json.GetValue("message", StringComparison.OrdinalIgnoreCase) ?? string.Empty;
                    return res;
                }
            }
        }

        internal static async Task<SriAgentCrmJobStatusResultado> ConsultarEstadoTrabajoAgenteAsync(
            string jobId,
            CancellationToken cancelacion,
            string apiBaseUrlOverride = null,
            string apiKeyOverride = null)
        {
            Uri endpoint = ConstruirEndpointAgente("SriAgent/jobs/" + Uri.EscapeDataString(jobId) + "/crm-status", apiBaseUrlOverride);
            return await ConsultarEstadoEndpointAgenteAsync(endpoint, jobId, cancelacion, apiKeyOverride).ConfigureAwait(false);
        }

        internal static async Task<SriAgentCrmJobStatusResultado> ConsultarEstadoTrabajoPorIdempotencyAsync(
            string idempotencyKey,
            CancellationToken cancelacion,
            string apiBaseUrlOverride = null,
            string apiKeyOverride = null)
        {
            Uri endpoint = ConstruirEndpointAgente("SriAgent/jobs/by-idempotency/" + Uri.EscapeDataString(idempotencyKey), apiBaseUrlOverride);
            return await ConsultarEstadoEndpointAgenteAsync(endpoint, string.Empty, cancelacion, apiKeyOverride).ConfigureAwait(false);
        }

        private static async Task<SriAgentCrmJobStatusResultado> ConsultarEstadoEndpointAgenteAsync(
            Uri endpoint,
            string jobIdFallback,
            CancellationToken cancelacion,
            string apiKeyOverride)
        {
            string apiKey = ObtenerCrmApiKeyAgente(apiKeyOverride);

            using (var handler = new HttpClientHandler { AllowAutoRedirect = false, UseProxy = !endpoint.IsLoopback })
            using (var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) })
            using (var request = new HttpRequestMessage(HttpMethod.Get, endpoint))
            {
                AplicarApiKey(request, apiKey);
                using (var response = await client.SendAsync(request, cancelacion).ConfigureAwait(false))
                {
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var res = new SriAgentCrmJobStatusResultado
                    {
                        CodigoEstadoHttp = (int)response.StatusCode,
                        DocumentReferences = new List<string>()
                    };
                    if (!response.IsSuccessStatusCode)
                    {
                        res.Ok = false;
                        res.ErrorMessage = ExtraerMensajeRespuesta(body, response.StatusCode);
                        return res;
                    }

                    var json = JObject.Parse(body);
                    res.Ok = true;
                    res.JobId = (string)json.GetValue("jobId", StringComparison.OrdinalIgnoreCase) ?? jobIdFallback;
                    res.Estado = (string)json.GetValue("estado", StringComparison.OrdinalIgnoreCase) ?? string.Empty;
                    res.ResultSummary = (string)json.GetValue("resultSummary", StringComparison.OrdinalIgnoreCase) ?? string.Empty;
                    res.ErrorCode = (string)json.GetValue("errorCode", StringComparison.OrdinalIgnoreCase) ?? string.Empty;
                    res.ErrorMessage = (string)json.GetValue("errorMessageSanitized", StringComparison.OrdinalIgnoreCase) ?? string.Empty;
                    var refs = json.GetValue("documentReferences", StringComparison.OrdinalIgnoreCase) as JArray;
                    if (refs != null)
                    {
                        foreach (var r in refs)
                        {
                            string s = Convert.ToString(r, CultureInfo.InvariantCulture);
                            if (!string.IsNullOrWhiteSpace(s))
                                res.DocumentReferences.Add(s.Trim());
                        }
                    }
                    return res;
                }
            }
        }

        /// <summary>
        /// Sincroniza documentos XML confirmados desde la API ({ContentRootPath}/recibidos/{RUC}/{Clave49}.xml)
        /// hacia App_Data/SriRecibidos/{RUC}/{Clave49}.xml con verificación SHA-256, deduplicación y escritura atómica.
        /// </summary>
        internal static async Task<SriAgentSyncDocumentosResultado> SincronizarDocumentosTrabajoAgenteAsync(
            string jobId,
            string rucEsperado,
            IEnumerable<string> referencias,
            string carpetaAppDataSriRecibidos,
            CancellationToken cancelacion,
            string apiBaseUrlOverride = null,
            string apiKeyOverride = null)
        {
            var res = new SriAgentSyncDocumentosResultado();
            string rucLimpio = new string((rucEsperado ?? string.Empty).Where(char.IsDigit).ToArray());
            if (rucLimpio.Length < 10 || string.IsNullOrWhiteSpace(carpetaAppDataSriRecibidos))
                return res;

            string base10Esperado = rucLimpio.Substring(0, 10);
            string destinoCliente = System.IO.Path.Combine(carpetaAppDataSriRecibidos, rucLimpio);
            System.IO.Directory.CreateDirectory(destinoCliente);

            string apiKey = ObtenerCrmApiKeyAgente(apiKeyOverride);

            foreach (string rawRef in (referencias ?? Enumerable.Empty<string>()).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                cancelacion.ThrowIfCancellationRequested();
                string norm = (rawRef ?? string.Empty).Replace('\\', '/').Trim();
                string fileName = System.IO.Path.GetFileName(norm);
                string clave = System.IO.Path.GetFileNameWithoutExtension(fileName ?? string.Empty);
                if (string.IsNullOrWhiteSpace(clave) || clave.Length != 49 || !clave.All(char.IsDigit))
                {
                    res.Rechazados++;
                    continue;
                }

                string archivoDestino = System.IO.Path.Combine(destinoCliente, clave + ".xml");
                if (System.IO.File.Exists(archivoDestino) && EsArchivoXmlRetencionValido(archivoDestino))
                {
                    res.DuplicadosOmitidos++;
                    continue;
                }

                Uri endpoint = ConstruirEndpointAgente(
                    "SriAgent/jobs/" + Uri.EscapeDataString(jobId) + "/documents/" + Uri.EscapeDataString(clave),
                    apiBaseUrlOverride);

                using (var handler = new HttpClientHandler { AllowAutoRedirect = false, UseProxy = !endpoint.IsLoopback })
                using (var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) })
                using (var request = new HttpRequestMessage(HttpMethod.Get, endpoint))
                {
                    AplicarApiKey(request, apiKey);
                    using (var response = await client.SendAsync(request, cancelacion).ConfigureAwait(false))
                    {
                        if (!response.IsSuccessStatusCode)
                        {
                            res.ErroresDescarga++;
                            continue;
                        }

                        string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        var json = JObject.Parse(body);
                        string rucDoc = new string((((string)json.GetValue("rucCliente", StringComparison.OrdinalIgnoreCase)) ?? string.Empty).Where(char.IsDigit).ToArray());
                        string shaRemoto = (((string)json.GetValue("sha256Hex", StringComparison.OrdinalIgnoreCase)) ?? string.Empty).Trim().ToLowerInvariant();
                        string xmlContent = ((string)json.GetValue("xmlContent", StringComparison.OrdinalIgnoreCase)) ?? string.Empty;

                        if (rucDoc.Length < 10 || !string.Equals(rucDoc.Substring(0, 10), base10Esperado, StringComparison.Ordinal))
                        {
                            res.Rechazados++;
                            continue;
                        }

                        byte[] xmlBytes = Encoding.UTF8.GetBytes(xmlContent);
                        string shaLocal;
                        using (var sha = System.Security.Cryptography.SHA256.Create())
                        {
                            shaLocal = BitConverter.ToString(sha.ComputeHash(xmlBytes)).Replace("-", string.Empty).ToLowerInvariant();
                        }
                        if (string.IsNullOrWhiteSpace(shaRemoto) || !string.Equals(shaLocal, shaRemoto, StringComparison.Ordinal))
                        {
                            res.Rechazados++;
                            continue;
                        }

                        string tempPath = System.IO.Path.Combine(destinoCliente, clave + "." + Guid.NewGuid().ToString("N") + ".tmp");
                        try
                        {
                            System.IO.File.WriteAllBytes(tempPath, xmlBytes);
                            if (!EsArchivoXmlRetencionValido(tempPath))
                            {
                                res.Rechazados++;
                                continue;
                            }
                            if (System.IO.File.Exists(archivoDestino))
                            {
                                res.DuplicadosOmitidos++;
                                continue;
                            }
                            System.IO.File.Move(tempPath, archivoDestino);
                            res.Sincronizados++;
                        }
                        finally
                        {
                            try { if (System.IO.File.Exists(tempPath)) System.IO.File.Delete(tempPath); } catch { }
                        }
                    }
                }
            }

            return res;
        }

        private static Uri ConstruirEndpointAgente(string relativePath, string apiBaseUrlOverride)
        {
            string baseUrl = (apiBaseUrlOverride ?? ConfigurationManager.AppSettings[ConfigBaseUrl] ?? string.Empty).Trim();
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out Uri uriBase)
                || !string.IsNullOrEmpty(uriBase.UserInfo)
                || (uriBase.Scheme != Uri.UriSchemeHttps && !(uriBase.IsLoopback && uriBase.Scheme == Uri.UriSchemeHttp)))
            {
                throw new InvalidOperationException("Configure SriApiBaseUrl con una URL HTTPS válida.");
            }
            return new Uri(uriBase.AbsoluteUri.EndsWith("/") ? uriBase : new Uri(uriBase.AbsoluteUri + "/"), relativePath);
        }

        internal static SriApiConsultaDiaResultado ParsearRespuestaExitosaJson(string body, HttpStatusCode statusCode)
        {
            var resultado = new SriApiConsultaDiaResultado
            {
                CodigoEstadoHttp = (int)statusCode,
                Comprobantes = new List<SriComprobante>()
            };

            var json = JObject.Parse(body);
            string estado = (string)json.GetValue("mensaje", StringComparison.OrdinalIgnoreCase);
            string detalle = (string)json.GetValue("detalle", StringComparison.OrdinalIgnoreCase);
            string textoClasificacion = ExtraerMensajeRespuestaDetallado(body, statusCode);
            JToken lista = json.GetValue("listaComprobantes", StringComparison.OrdinalIgnoreCase);
            JToken numCompToken = json.GetValue("numeroComprobantes", StringComparison.OrdinalIgnoreCase);
            if (numCompToken != null)
            {
                string textoNum = Convert.ToString(numCompToken, CultureInfo.InvariantCulture) ?? string.Empty;
                var matchNum = System.Text.RegularExpressions.Regex.Match(textoNum, @"\d+");
                int totalReportado;
                if (matchNum.Success && int.TryParse(matchNum.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out totalReportado) && totalReportado >= 0)
                    resultado.TotalReportadoSri = totalReportado;
            }

            resultado.Mensaje = CombinarMensajeYDetalle(estado, detalle);
            resultado.EsErrorCredenciales = EsErrorCredenciales(textoClasificacion, statusCode);
            resultado.EsSesionExpirada = EsSesionExpirada(textoClasificacion);
            resultado.EsBloqueoTemporal = EsBloqueoTemporal(textoClasificacion);
            resultado.RequiereVerificacionManual = EsCaptchaRequerido(textoClasificacion);
            resultado.SinDatos = EsRespuestaSinDatos(estado, statusCode);

            string estadoLower = (estado ?? string.Empty).Trim().ToLowerInvariant();
            bool indicaFalloParcial = estadoLower.Contains("incomplet")
                || estadoLower.Contains("parcial")
                || estadoLower.Contains("timeout")
                || estadoLower.Contains("error");

            resultado.Exitoso = !indicaFalloParcial
                && !resultado.EsErrorCredenciales
                && !resultado.RequiereVerificacionManual
                && !resultado.EsSesionExpirada
                && !resultado.EsBloqueoTemporal
                && (string.IsNullOrWhiteSpace(estado)
                    || estado.StartsWith("Proceso completo", StringComparison.OrdinalIgnoreCase)
                    || resultado.SinDatos);
            resultado.Exitoso = resultado.Exitoso && (lista is JArray || resultado.SinDatos);
            resultado.RUC = (string)json.GetValue("ruc", StringComparison.OrdinalIgnoreCase);

            if (lista is JArray)
            {
                var items = lista.ToObject<List<SriApiComprobanteDto>>(JsonSerializer.Create(JsonSettings));
                resultado.TotalRecibidosLista = items != null ? items.Count : 0;
                if (items != null)
                    resultado.Comprobantes.AddRange(items.Select(MapearComprobante).Where(item => item != null));
            }

            return resultado;
        }

        internal static bool EsArchivoXmlRetencionValido(string rutaArchivo)
        {
            if (string.IsNullOrWhiteSpace(rutaArchivo) || !System.IO.File.Exists(rutaArchivo))
                return false;
            try
            {
                var info = new System.IO.FileInfo(rutaArchivo);
                if (info.Length <= 0)
                    return false;

                System.Xml.Linq.XDocument doc = XmlLecturaSegura.CargarXDocumentDesdeArchivoSeguro(rutaArchivo);
                if (doc == null || doc.Root == null)
                    return false;

                string rootName = doc.Root.Name.LocalName;
                if (string.Equals(rootName, "comprobanteRetencion", StringComparison.OrdinalIgnoreCase))
                    return true;

                if (string.Equals(rootName, "autorizacion", StringComparison.OrdinalIgnoreCase))
                {
                    var compNode = doc.Root.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "comprobante", StringComparison.OrdinalIgnoreCase));
                    if (compNode == null || string.IsNullOrWhiteSpace(compNode.Value))
                        return false;

                    var innerDoc = XmlLecturaSegura.CargarXDocumentSeguro(compNode.Value.Trim());
                    return innerDoc != null && innerDoc.Root != null
                        && string.Equals(innerDoc.Root.Name.LocalName, "comprobanteRetencion", StringComparison.OrdinalIgnoreCase);
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        internal static bool CopiarXmlCacheConAutocuracion(string archivoOrigen, string archivoDestino)
        {
            if (string.IsNullOrWhiteSpace(archivoOrigen) || string.IsNullOrWhiteSpace(archivoDestino))
                return false;
            if (!EsArchivoXmlRetencionValido(archivoOrigen))
                return false;

            if (System.IO.File.Exists(archivoDestino) && EsArchivoXmlRetencionValido(archivoDestino))
                return false;

            string dir = System.IO.Path.GetDirectoryName(archivoDestino);
            if (!string.IsNullOrEmpty(dir))
                System.IO.Directory.CreateDirectory(dir);

            string tempPath = System.IO.Path.Combine(
                dir ?? string.Empty,
                "." + System.IO.Path.GetFileName(archivoDestino) + "." + Guid.NewGuid().ToString("N") + ".tmp");

            try
            {
                System.IO.File.Copy(archivoOrigen, tempPath, true);
                if (!EsArchivoXmlRetencionValido(tempPath))
                    return false;

                if (!System.IO.File.Exists(archivoDestino))
                {
                    try
                    {
                        System.IO.File.Move(tempPath, archivoDestino);
                        return true;
                    }
                    catch (System.IO.IOException)
                    {
                        if (System.IO.File.Exists(archivoDestino) && EsArchivoXmlRetencionValido(archivoDestino))
                            return false;
                    }
                }

                System.IO.File.Copy(tempPath, archivoDestino, true);
                return true;
            }
            catch (System.IO.IOException)
            {
                return false;
            }
            finally
            {
                try
                {
                    if (System.IO.File.Exists(tempPath))
                        System.IO.File.Delete(tempPath);
                }
                catch { }
            }
        }

        static List<Uri> ObtenerBaseUris(string baseUrlConfigurada)
        {
            List<Uri> uris = new List<Uri>();
            AgregarUriSiValida(uris, baseUrlConfigurada);

            foreach (string fallback in new[]
            {
                "http://localhost:5276/",
                "http://127.0.0.1:5276/",
                "https://localhost:7233/",
                "https://127.0.0.1:7233/",
                "http://localhost:5283/",
                "http://127.0.0.1:5283/"
            })
            {
                AgregarUriSiValida(uris, fallback);
            }

            if (uris.Count == 0)
                throw new InvalidOperationException("La configuracion SriApiBaseUrl no es valida.");

            return uris;
        }

        static void AgregarUriSiValida(List<Uri> uris, string valor)
        {
            Uri uri;
            if (!Uri.TryCreate((valor ?? string.Empty).Trim(), UriKind.Absolute, out uri))
                return;

            if (uris.Any(a => string.Equals(a.AbsoluteUri, uri.AbsoluteUri, StringComparison.OrdinalIgnoreCase)))
                return;

            uris.Add(uri);
        }

        internal async Task<SriApiConsultaDiaResultado> ConsultarDiaAsync(
            string usuario,
            string usuarioAdicional,
            string password,
            int anio,
            int mes,
            int dia,
            int comprobante,
            bool xmlpdf,
            CancellationToken cancelacion)
        {
            SriApiConsultaDiaResultado resultado = new SriApiConsultaDiaResultado
            {
                Dia = dia,
                Comprobantes = new List<SriComprobante>()
            };

            try
            {
                List<string> erroresTransporte = new List<string>();
                foreach (Uri baseUri in _baseUris)
                {
                    try
                    {
                        Uri requestUri = ConstruirUriConsulta(baseUri, usuario, usuarioAdicional, password, anio, mes, dia, comprobante, xmlpdf);
                        using (HttpClient client = CrearHttpClient())
                        using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, requestUri))
                        {
                            AplicarApiKey(request, _apiKey);
                            HttpResponseMessage response = await client.SendAsync(request, cancelacion).ConfigureAwait(false);
                            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                            resultado.CodigoEstadoHttp = (int)response.StatusCode;
                            resultado.Mensaje = ExtraerMensajeRespuesta(body, response.StatusCode);

                            if (!response.IsSuccessStatusCode)
                            {
                                resultado.EsErrorCredenciales = EsErrorCredenciales(resultado.Mensaje, response.StatusCode);
                                resultado.RequiereVerificacionManual = response.StatusCode == HttpStatusCode.Conflict;
                                resultado.ServicioNoDisponible = response.StatusCode == HttpStatusCode.BadGateway
                                    || response.StatusCode == HttpStatusCode.ServiceUnavailable
                                    || response.StatusCode == HttpStatusCode.GatewayTimeout
                                    || response.StatusCode == HttpStatusCode.InternalServerError;
                                resultado.SinDatos = EsRespuestaSinDatos(resultado.Mensaje, response.StatusCode);
                                return resultado;
                            }

                            if (string.IsNullOrWhiteSpace(body))
                            {
                                resultado.SinDatos = true;
                                resultado.Mensaje = "Respuesta vacia.";
                                return resultado;
                            }

                            SriApiUsuarioDto dto = JsonConvert.DeserializeObject<SriApiUsuarioDto>(body, JsonSettings);
                            if (dto == null)
                            {
                                resultado.Mensaje = "JSON invalido o vacio.";
                                return resultado;
                            }

                            resultado.RUC = ValorPrimeroNoVacio(dto.RUC, dto.Ruc, dto.ruc);
                            resultado.RazonSocial = ValorPrimeroNoVacio(dto.RazonSocial, dto.razonSocial);

                            foreach (SriApiComprobanteDto item in dto.ListaComprobantesNormalizada())
                            {
                                SriComprobante comprobanteMapeado = MapearComprobante(item);
                                if (comprobanteMapeado == null)
                                    continue;

                                resultado.Comprobantes.Add(comprobanteMapeado);
                            }

                            resultado.SinDatos = resultado.Comprobantes.Count == 0;
                            resultado.Exitoso = true;
                            resultado.Mensaje = resultado.SinDatos ? "Sin documentos." : string.Empty;
                            return resultado;
                        }
                    }
                    catch (HttpRequestException ex)
                    {
                        erroresTransporte.Add(string.IsNullOrWhiteSpace(ex.Message) ? "No fue posible conectar con la API del SRI." : ex.Message);
                    }
                    catch (TaskCanceledException ex) when (!cancelacion.IsCancellationRequested)
                    {
                        erroresTransporte.Add("Timeout al consultar la API del SRI.");
                        resultado.Excepcion = ex;
                    }
                }

                resultado.ServicioNoDisponible = true;
                resultado.Mensaje = erroresTransporte.FirstOrDefault() ?? "No fue posible conectar con la API del SRI.";
                return resultado;
            }
            catch (TaskCanceledException ex) when (!cancelacion.IsCancellationRequested)
            {
                resultado.Mensaje = "Timeout al consultar la API del SRI.";
                resultado.Excepcion = ex;
                return resultado;
            }
            catch (JsonException ex)
            {
                resultado.Mensaje = "JSON invalido devuelto por la API del SRI.";
                resultado.Excepcion = ex;
                return resultado;
            }
            catch (Exception ex) when (!cancelacion.IsCancellationRequested)
            {
                resultado.Mensaje = string.IsNullOrWhiteSpace(ex.Message) ? "Error al consultar la API del SRI." : ex.Message;
                resultado.Excepcion = ex;
                return resultado;
            }
        }

        internal async Task<SriApiConsultaMesResultado> ConsultarMesAsync(
            string usuario,
            string usuarioAdicional,
            string password,
            int anio,
            int mes,
            int comprobante,
            bool descargarXml,
            bool descargarPdf,
            CancellationToken cancelacion,
            Action<DateTime> informarFecha,
            bool detenerSiServicioNoDisponible)
        {
            SriApiConsultaMesResultado resultado = new SriApiConsultaMesResultado
            {
                Anio = anio,
                Mes = mes,
                Comprobantes = new List<SriComprobante>(),
                ErroresPorDia = new List<SriApiErrorDia>()
            };

            descargarXml = true;
            descargarPdf = false;

            int ultimoDia = DateTime.DaysInMonth(anio, mes);
            DateTime hoy = DateTime.Today;
            if (anio == hoy.Year && mes == hoy.Month)
                ultimoDia = Math.Min(ultimoDia, hoy.Day);

            if (ultimoDia <= 0)
            {
                resultado.Mensaje = "El periodo consultado todavia no tiene dias transcurridos.";
                return resultado;
            }

            resultado.TotalDiasConsultados = ultimoDia;

            Dictionary<string, SriComprobante> acumulados = new Dictionary<string, SriComprobante>(StringComparer.OrdinalIgnoreCase);
            Dictionary<int, SriApiEstadoDia> estadosPorDia = new Dictionary<int, SriApiEstadoDia>();

            if (descargarXml)
            {
                bool detener = await EjecutarRecorridoMensualAsync(
                    resultado,
                    acumulados,
                    estadosPorDia,
                    usuario,
                    usuarioAdicional,
                    password,
                    anio,
                    mes,
                    comprobante,
                    true,
                    ultimoDia,
                    cancelacion,
                    informarFecha,
                    detenerSiServicioNoDisponible).ConfigureAwait(false);
                if (detener)
                    return FinalizarResultadoMensual(resultado, acumulados, estadosPorDia);
            }

            if (descargarPdf)
            {
                bool detener = await EjecutarRecorridoMensualAsync(
                    resultado,
                    acumulados,
                    estadosPorDia,
                    usuario,
                    usuarioAdicional,
                    password,
                    anio,
                    mes,
                    comprobante,
                    false,
                    ultimoDia,
                    cancelacion,
                    informarFecha,
                    detenerSiServicioNoDisponible).ConfigureAwait(false);
                if (detener)
                    return FinalizarResultadoMensual(resultado, acumulados, estadosPorDia);
            }

            return FinalizarResultadoMensual(resultado, acumulados, estadosPorDia);
        }

        async Task<bool> EjecutarRecorridoMensualAsync(
            SriApiConsultaMesResultado resultado,
            Dictionary<string, SriComprobante> acumulados,
            Dictionary<int, SriApiEstadoDia> estadosPorDia,
            string usuario,
            string usuarioAdicional,
            string password,
            int anio,
            int mes,
            int comprobante,
            bool xmlpdf,
            int ultimoDia,
            CancellationToken cancelacion,
            Action<DateTime> informarFecha,
            bool detenerSiServicioNoDisponible)
        {
            for (int dia = 1; dia <= ultimoDia; dia++)
            {
                cancelacion.ThrowIfCancellationRequested();
                informarFecha?.Invoke(new DateTime(anio, mes, dia));
                SriApiConsultaDiaResultado respuestaDia = await ConsultarDiaAsync(
                    usuario,
                    usuarioAdicional,
                    password,
                    anio,
                    mes,
                    dia,
                    comprobante,
                    xmlpdf,
                    cancelacion).ConfigureAwait(false);

                SriApiEstadoDia estadoDia;
                if (!estadosPorDia.TryGetValue(dia, out estadoDia))
                {
                    estadoDia = new SriApiEstadoDia();
                    estadosPorDia[dia] = estadoDia;
                }

                if (!string.IsNullOrWhiteSpace(respuestaDia.RUC))
                    resultado.RUC = respuestaDia.RUC;
                if (!string.IsNullOrWhiteSpace(respuestaDia.RazonSocial))
                    resultado.RazonSocial = respuestaDia.RazonSocial;

                if (respuestaDia.Exitoso)
                {
                    estadoDia.TuvoExito = true;
                    if (respuestaDia.Comprobantes.Count > 0)
                        estadoDia.TuvoDatos = true;

                    foreach (SriComprobante comprobanteDia in respuestaDia.Comprobantes)
                    {
                        if (comprobanteDia == null)
                            continue;

                        string clave = string.IsNullOrWhiteSpace(comprobanteDia.NumeroAutorizacion)
                            ? Guid.NewGuid().ToString("N")
                            : comprobanteDia.NumeroAutorizacion.Trim();

                        SriComprobante acumulado;
                        if (!acumulados.TryGetValue(clave, out acumulado))
                        {
                            acumulados[clave] = comprobanteDia;
                            continue;
                        }

                        UnirComprobantes(acumulado, comprobanteDia);
                    }

                    if (xmlpdf)
                        resultado.TotalXmlProcesados += respuestaDia.Comprobantes.Count;
                    else
                        resultado.TotalPdfProcesados += respuestaDia.Comprobantes.Count;
                }
                else if (respuestaDia.SinDatos)
                {
                    estadoDia.TuvoExito = true;
                }
                else
                {
                    estadoDia.TuvoError = true;
                    string mensaje = string.IsNullOrWhiteSpace(respuestaDia.Mensaje)
                        ? "Error consultando la API."
                        : respuestaDia.Mensaje;

                    resultado.ErroresPorDia.Add(new SriApiErrorDia
                    {
                        Fecha = new DateTime(anio, mes, dia),
                        Mensaje = (xmlpdf ? "XML" : "PDF") + ": " + mensaje
                    });

                    if (respuestaDia.EsErrorCredenciales)
                    {
                        resultado.DetenerPorCredenciales = true;
                        resultado.Mensaje = "Credenciales SRI incorrectas o rechazadas por la API.";
                        return true;
                    }
                    if (respuestaDia.RequiereVerificacionManual)
                    {
                        resultado.RequiereVerificacionManual = true;
                        return true;
                    }
                    if (detenerSiServicioNoDisponible && respuestaDia.ServicioNoDisponible)
                    {
                        resultado.ServicioNoDisponible = true;
                        resultado.PortalSinRespuesta = respuestaDia.CodigoEstadoHttp == (int)HttpStatusCode.GatewayTimeout;
                        return true;
                    }
                }
            }

            return false;
        }

        SriApiConsultaMesResultado FinalizarResultadoMensual(
            SriApiConsultaMesResultado resultado,
            Dictionary<string, SriComprobante> acumulados,
            Dictionary<int, SriApiEstadoDia> estadosPorDia)
        {
            resultado.TotalDiasConsultados = estadosPorDia.Count;
            foreach (var estadoDia in estadosPorDia.Values)
            {
                if (estadoDia.TuvoDatos)
                {
                    resultado.DiasExitosos++;
                    continue;
                }

                if (estadoDia.TuvoError && !estadoDia.TuvoExito)
                {
                    resultado.DiasConError++;
                    continue;
                }

                resultado.DiasSinDatos++;
            }

            resultado.Comprobantes = acumulados.Values
                .OrderByDescending(a => ParsearFechaOrden(a == null ? string.Empty : a.FechaEmision))
                .ThenByDescending(a => a == null ? string.Empty : a.NumeroAutorizacion)
                .ToList();
            resultado.TotalComprobantesEncontrados = resultado.Comprobantes.Count;
            return resultado;
        }

        static void UnirComprobantes(SriComprobante destino, SriComprobante origen)
        {
            if (destino == null || origen == null)
                return;

            destino.RucEmisor = ValorPrimeroNoVacio(destino.RucEmisor, origen.RucEmisor);
            destino.RazonSocial = ValorPrimeroNoVacio(destino.RazonSocial, origen.RazonSocial);
            destino.Identificacion = ValorPrimeroNoVacio(destino.Identificacion, origen.Identificacion);
            destino.TipoDocumento = ValorPrimeroNoVacio(destino.TipoDocumento, origen.TipoDocumento);
            destino.Serie = ValorPrimeroNoVacio(destino.Serie, origen.Serie);
            destino.NumeroDocumento = ValorPrimeroNoVacio(destino.NumeroDocumento, origen.NumeroDocumento);
            destino.NumeroFacturaVisible = ValorPrimeroNoVacio(destino.NumeroFacturaVisible, origen.NumeroFacturaVisible);
            destino.NumeroAutorizacion = ValorPrimeroNoVacio(destino.NumeroAutorizacion, origen.NumeroAutorizacion);
            destino.FechaEmision = ValorPrimeroNoVacio(destino.FechaEmision, origen.FechaEmision);
            destino.FechaAutorizacion = ValorPrimeroNoVacio(destino.FechaAutorizacion, origen.FechaAutorizacion);
            destino.Concepto = ValorPrimeroNoVacio(destino.Concepto, origen.Concepto);
            destino.XmlLink = ValorPrimeroNoVacio(destino.XmlLink, origen.XmlLink);
            destino.PdfLink = ValorPrimeroNoVacio(destino.PdfLink, origen.PdfLink);
            destino.idDetalle = ValorPrimeroNoVacio(destino.idDetalle, origen.idDetalle);
            destino.FacturaCabezera = destino.FacturaCabezera ?? origen.FacturaCabezera;
            destino.comRetencion = destino.comRetencion ?? origen.comRetencion;
            destino.comNotaCredito = destino.comNotaCredito ?? origen.comNotaCredito;
            destino.BaseCero = destino.BaseCero == 0m ? origen.BaseCero : destino.BaseCero;
            destino.BaseIva = destino.BaseIva == 0m ? origen.BaseIva : destino.BaseIva;
            destino.Iva = destino.Iva == 0m ? origen.Iva : destino.Iva;
            destino.ImporteTotal = destino.ImporteTotal == 0m ? origen.ImporteTotal : destino.ImporteTotal;
            destino.Impuestos = destino.Impuestos == 0m ? origen.Impuestos : destino.Impuestos;
            destino.Total = destino.Total == 0m ? origen.Total : destino.Total;

            if ((destino.ImpuestosDocumento == null || destino.ImpuestosDocumento.Count == 0) &&
                origen.ImpuestosDocumento != null && origen.ImpuestosDocumento.Count > 0)
                destino.ImpuestosDocumento = origen.ImpuestosDocumento;

            if ((destino.ConceptosDetalle == null || destino.ConceptosDetalle.Count == 0) &&
                origen.ConceptosDetalle != null && origen.ConceptosDetalle.Count > 0)
                destino.ConceptosDetalle = origen.ConceptosDetalle;
        }

        HttpClient CrearHttpClient()
        {
            HttpClientHandler handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };
            handler.ServerCertificateCustomValidationCallback = (request, certificate, chain, errors) =>
            {
                if (errors == SslPolicyErrors.None)
                    return true;

                Uri uri = request == null ? null : request.RequestUri;
                return uri != null &&
                       (string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(uri.Host, "127.0.0.1", StringComparison.OrdinalIgnoreCase));
            };

            HttpClient client = new HttpClient(handler);
            client.Timeout = _timeout;
            return client;
        }

        Uri ConstruirUriConsulta(Uri baseUri, string usuario, string usuarioAdicional, string password, int anio, int mes, int dia, int comprobante, bool xmlpdf)
        {
            UriBuilder builder = new UriBuilder(new Uri(baseUri, RutaConsulta));
            var query = HttpUtility.ParseQueryString(string.Empty);
            query["usuario"] = (usuario ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(usuarioAdicional))
                query["usuarioAdicional"] = usuarioAdicional.Trim();
            query["password"] = password ?? string.Empty;
            query["dia"] = dia.ToString(CultureInfo.InvariantCulture);
            query["anio"] = anio.ToString(CultureInfo.InvariantCulture);
            query["mes"] = mes.ToString(CultureInfo.InvariantCulture);
            query["comprobante"] = comprobante.ToString(CultureInfo.InvariantCulture);
            query["xmlpdf"] = xmlpdf ? "true" : "false";
            builder.Query = query.ToString();
            return builder.Uri;
        }

        static void AplicarApiKey(HttpRequestMessage request, string apiKey)
        {
            if (request == null || string.IsNullOrWhiteSpace(apiKey))
                return;

            request.Headers.Remove(HeaderApiKey);
            request.Headers.TryAddWithoutValidation(HeaderApiKey, apiKey);
        }

        static SriComprobante MapearComprobante(SriApiComprobanteDto dto)
        {
            if (dto == null)
                return null;

            SriComprobante comprobante = new SriComprobante
            {
                RazonSocial = ValorPrimeroNoVacio(dto.RazonSocial, dto.razonSocial),
                TipoDocumento = ValorPrimeroNoVacio(dto.TipoDocumento, dto.tipoDocumento),
                NumeroAutorizacion = ValorPrimeroNoVacio(dto.NumeroAutorizacion, dto.numeroAutorizacion),
                FechaEmision = NormalizarFecha(ValorPrimeroNoVacio(dto.FechaEmision, dto.fechaEmision)),
                FechaAutorizacion = NormalizarFecha(ValorPrimeroNoVacio(dto.FechaAutorizacion, dto.fechaAutorizacion)),
                ImporteTotal = dto.ImporteTotal ?? dto.importeTotal ?? 0m,
                Impuestos = dto.Impuestos ?? dto.impuestos ?? 0m,
                Total = dto.Total ?? dto.total ?? 0m,
                XmlLink = NormalizarReferenciaArchivo(ValorPrimeroNoVacio(dto.XmlLink, dto.xmlLink)),
                PdfLink = NormalizarReferenciaArchivo(ValorPrimeroNoVacio(dto.PdfLink, dto.pdfLink)),
                idDetalle = ValorPrimeroNoVacio(dto.idDetalle, dto.IdDetalle),
                FacturaCabezera = dto.FacturaCabezera ?? dto.facturaCabezera,
                comRetencion = dto.ComRetencion ?? dto.comRetencion,
                comNotaCredito = dto.ComNotaCredito ?? dto.comNotaCredito
            };

            CompletarDesdeEstructuras(comprobante);
            CompletarDesdeExtensionData(comprobante, dto);
            CompletarDatosCalculados(comprobante);

            if (string.IsNullOrWhiteSpace(comprobante.NumeroAutorizacion) &&
                string.IsNullOrWhiteSpace(comprobante.NumeroDocumento) &&
                string.IsNullOrWhiteSpace(comprobante.RazonSocial))
                return null;

            return comprobante;
        }

        static void CompletarDesdeEstructuras(SriComprobante comprobante)
        {
            if (comprobante == null)
                return;

            if (comprobante.FacturaCabezera != null && comprobante.FacturaCabezera.InfoTributariaFactura != null)
            {
                SriInfoTributariaFactura infoTrib = comprobante.FacturaCabezera.InfoTributariaFactura;
                comprobante.RucEmisor = ValorPrimeroNoVacio(comprobante.RucEmisor, infoTrib.Ruc);
                comprobante.RazonSocial = ValorPrimeroNoVacio(comprobante.RazonSocial, infoTrib.RazonSocial);
                comprobante.Serie = ValorPrimeroNoVacio(comprobante.Serie, (infoTrib.Estab ?? string.Empty) + (infoTrib.PtoEmi ?? string.Empty));
                comprobante.NumeroDocumento = ValorPrimeroNoVacio(comprobante.NumeroDocumento, infoTrib.Secuencial);
                if (string.IsNullOrWhiteSpace(comprobante.NumeroFacturaVisible) && !string.IsNullOrWhiteSpace(infoTrib.Secuencial))
                    comprobante.NumeroFacturaVisible = FormatearNumeroVisible(infoTrib.Estab, infoTrib.PtoEmi, infoTrib.Secuencial);
            }

            if (comprobante.FacturaCabezera != null && comprobante.FacturaCabezera.InfoFactura != null)
            {
                SriInfoFactura infoFactura = comprobante.FacturaCabezera.InfoFactura;
                comprobante.FechaEmision = ValorPrimeroNoVacio(comprobante.FechaEmision, infoFactura.FechaEmision);

                decimal baseSinImpuestos;
                if (decimal.TryParse((infoFactura.TotalSinImpuestos ?? string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out baseSinImpuestos))
                    comprobante.ImporteTotal = comprobante.ImporteTotal == 0m ? baseSinImpuestos : comprobante.ImporteTotal;

                if (infoFactura.TotalConImpuestos != null && infoFactura.TotalConImpuestos.TotalImpuesto != null)
                {
                    SriTotalImpuestoFactura impuesto = infoFactura.TotalConImpuestos.TotalImpuesto;
                    decimal baseImponible;
                    decimal valor;
                    decimal tarifa;
                    decimal.TryParse((impuesto.BaseImponible ?? string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out baseImponible);
                    decimal.TryParse((impuesto.Valor ?? string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out valor);
                    decimal.TryParse((impuesto.Tarifa ?? string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out tarifa);

                    comprobante.ImpuestosDocumento = new List<SriImpuestoDocumento>
                    {
                        new SriImpuestoDocumento
                        {
                            CodigoPorcentaje = tarifa == 0m ? "0" : tarifa.ToString(CultureInfo.InvariantCulture),
                            BaseImponible = baseImponible,
                            Valor = valor,
                            Tarifa = tarifa
                        }
                    };
                }

                if (comprobante.FacturaCabezera.DetallesFactura != null && comprobante.FacturaCabezera.DetallesFactura.DetalleFacturas != null)
                {
                    List<string> conceptos = comprobante.FacturaCabezera.DetallesFactura.DetalleFacturas
                        .Where(a => a != null && !string.IsNullOrWhiteSpace(a.Descripcion))
                        .Select(a => a.Descripcion.Trim())
                        .Distinct()
                        .ToList();
                    if (conceptos.Count > 0)
                    {
                        comprobante.ConceptosDetalle = conceptos;
                        comprobante.Concepto = ValorPrimeroNoVacio(comprobante.Concepto, string.Join(" | ", conceptos.ToArray()));
                    }
                }
            }

            if (comprobante.comNotaCredito != null && comprobante.comNotaCredito.InfoTributaria != null)
            {
                SriInfoTributariaNotaCredito infoTrib = comprobante.comNotaCredito.InfoTributaria;
                comprobante.RucEmisor = ValorPrimeroNoVacio(comprobante.RucEmisor, infoTrib.Ruc);
                comprobante.RazonSocial = ValorPrimeroNoVacio(comprobante.RazonSocial, infoTrib.RazonSocial);
                comprobante.Serie = ValorPrimeroNoVacio(comprobante.Serie, (infoTrib.Estab ?? string.Empty) + (infoTrib.PtoEmi ?? string.Empty));
                comprobante.NumeroDocumento = ValorPrimeroNoVacio(comprobante.NumeroDocumento, infoTrib.Secuencial);
                if (string.IsNullOrWhiteSpace(comprobante.NumeroFacturaVisible) && !string.IsNullOrWhiteSpace(infoTrib.Secuencial))
                    comprobante.NumeroFacturaVisible = FormatearNumeroVisible(infoTrib.Estab, infoTrib.PtoEmi, infoTrib.Secuencial);
            }

            if (comprobante.comNotaCredito != null && comprobante.comNotaCredito.InfoNotaCredito != null)
            {
                SriInfoNotaCredito infoNota = comprobante.comNotaCredito.InfoNotaCredito;
                comprobante.FechaEmision = ValorPrimeroNoVacio(comprobante.FechaEmision, infoNota.FechaEmision);
                comprobante.Concepto = ValorPrimeroNoVacio(comprobante.Concepto, infoNota.Motivo);
            }

            if (comprobante.comRetencion != null && comprobante.comRetencion.InfoTributaria != null)
            {
                SriInfoTributariaRetencion infoTrib = comprobante.comRetencion.InfoTributaria;
                comprobante.RucEmisor = ValorPrimeroNoVacio(comprobante.RucEmisor, infoTrib.Ruc);
                comprobante.RazonSocial = ValorPrimeroNoVacio(comprobante.RazonSocial, infoTrib.RazonSocial, infoTrib.NombreComercial);
                comprobante.Serie = ValorPrimeroNoVacio(comprobante.Serie, (infoTrib.Estab ?? string.Empty) + (infoTrib.PtoEmi ?? string.Empty));
                comprobante.NumeroDocumento = ValorPrimeroNoVacio(comprobante.NumeroDocumento, infoTrib.Secuencial);
                if (string.IsNullOrWhiteSpace(comprobante.NumeroFacturaVisible) && !string.IsNullOrWhiteSpace(infoTrib.Secuencial))
                    comprobante.NumeroFacturaVisible = FormatearNumeroVisible(infoTrib.Estab, infoTrib.PtoEmi, infoTrib.Secuencial);
            }

            if (comprobante.comRetencion != null && comprobante.comRetencion.InfoCompRetencion != null)
                comprobante.FechaEmision = ValorPrimeroNoVacio(comprobante.FechaEmision, comprobante.comRetencion.InfoCompRetencion.FechaEmision);
        }

        static void CompletarDesdeExtensionData(SriComprobante comprobante, SriApiComprobanteDto dto)
        {
            if (comprobante == null || dto == null)
                return;

            if (string.IsNullOrWhiteSpace(comprobante.RucEmisor))
                comprobante.RucEmisor = ExtraerTextoExtension(dto, "ruc", "Ruc", "rucEmisor", "RucEmisor");
            if (string.IsNullOrWhiteSpace(comprobante.Identificacion))
                comprobante.Identificacion = ExtraerTextoExtension(dto, "identificacionComprador", "IdentificacionComprador", "identificacion", "Identificacion");
            if (string.IsNullOrWhiteSpace(comprobante.Serie))
                comprobante.Serie = LimpiarSoloDigitos(ExtraerTextoExtension(dto, "serie", "Serie"));
            if (string.IsNullOrWhiteSpace(comprobante.NumeroDocumento))
                comprobante.NumeroDocumento = LimpiarSoloDigitos(ExtraerTextoExtension(dto, "numeroDocumento", "NumeroDocumento", "secuencial", "Secuencial"));
            if (string.IsNullOrWhiteSpace(comprobante.NumeroFacturaVisible))
                comprobante.NumeroFacturaVisible = ValorPrimeroNoVacio(
                    ExtraerTextoExtension(dto, "numeroComprobante", "NumeroComprobante"),
                    FormatearNumeroVisibleDesdeSerie(comprobante.Serie, comprobante.NumeroDocumento));
            if (string.IsNullOrWhiteSpace(comprobante.Concepto))
                comprobante.Concepto = ExtraerTextoExtension(dto, "concepto", "Concepto", "motivo", "Motivo", "descripcion", "Descripcion");
        }

        static void CompletarDatosCalculados(SriComprobante comprobante)
        {
            if (comprobante == null)
                return;

            if (comprobante.ImporteTotal == 0m && comprobante.Total > 0m && comprobante.Impuestos > 0m)
                comprobante.ImporteTotal = Math.Max(0m, comprobante.Total - comprobante.Impuestos);

            if (comprobante.Total == 0m)
            {
                if (comprobante.ImporteTotal > 0m || comprobante.Impuestos > 0m)
                    comprobante.Total = comprobante.ImporteTotal + comprobante.Impuestos;
            }

            if (comprobante.ImpuestosDocumento == null || comprobante.ImpuestosDocumento.Count == 0)
            {
                comprobante.ImpuestosDocumento = new List<SriImpuestoDocumento>();
                decimal baseImponible = comprobante.ImporteTotal;
                decimal valorImpuesto = comprobante.Impuestos;

                if (baseImponible > 0m || valorImpuesto > 0m)
                {
                    decimal tarifa = baseImponible == 0m ? 0m : Math.Round((valorImpuesto / baseImponible) * 100m, 2);
                    comprobante.ImpuestosDocumento.Add(new SriImpuestoDocumento
                    {
                        CodigoPorcentaje = tarifa == 0m ? "0" : tarifa.ToString(CultureInfo.InvariantCulture),
                        BaseImponible = baseImponible,
                        Valor = valorImpuesto,
                        Tarifa = tarifa
                    });
                }
            }

            if (comprobante.BaseCero == 0m && comprobante.BaseIva == 0m && comprobante.ImporteTotal > 0m)
            {
                if (comprobante.Impuestos > 0m)
                    comprobante.BaseIva = comprobante.ImporteTotal;
                else
                    comprobante.BaseCero = comprobante.ImporteTotal;
            }

            if (comprobante.Iva == 0m && comprobante.Impuestos > 0m)
                comprobante.Iva = comprobante.Impuestos;

            if (string.IsNullOrWhiteSpace(comprobante.Identificacion))
                comprobante.Identificacion = comprobante.RucEmisor;
        }

        static string ExtraerTextoExtension(SriApiComprobanteDto dto, params string[] claves)
        {
            if (dto == null || dto.ExtraData == null)
                return string.Empty;

            foreach (string clave in claves ?? new string[0])
            {
                if (string.IsNullOrWhiteSpace(clave))
                    continue;

                JToken token;
                if (!dto.ExtraData.TryGetValue(clave, out token) || token == null || token.Type == JTokenType.Null)
                    continue;

                string texto = token.Type == JTokenType.String ? token.ToString() : token.ToString(Formatting.None);
                if (!string.IsNullOrWhiteSpace(texto))
                    return texto.Trim();
            }

            return string.Empty;
        }

        private static string CombinarMensajeYDetalle(string mensaje, string detalle)
        {
            string m = (mensaje ?? string.Empty).Trim();
            string d = (detalle ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(m)) return d;
            if (string.IsNullOrEmpty(d)) return m;
            if (string.Equals(m, d, StringComparison.OrdinalIgnoreCase)) return m;
            if (m.IndexOf(d, StringComparison.OrdinalIgnoreCase) >= 0) return m;
            if (d.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0) return d;
            return m + " | " + d;
        }

        internal static string SanitizarMensajeDiagnostico(string mensaje)
        {
            if (string.IsNullOrWhiteSpace(mensaje))
                return string.Empty;

            string s = mensaje.Trim();
            // Cortar stack traces si existen
            int idxStack = s.IndexOf(" at ", StringComparison.Ordinal);
            if (idxStack < 0) idxStack = s.IndexOf(" en ", StringComparison.Ordinal);
            if (idxStack > 20 && (s.IndexOf(".cs:line", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf(".cs:línea", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("System.", idxStack, StringComparison.Ordinal) >= 0))
                s = s.Substring(0, idxStack).Trim();

            // Ocultar secretos, tokens, cookies, claves y cabeceras
            s = System.Text.RegularExpressions.Regex.Replace(s, @"(?i)(password|passwd|pwd|clave|token|cookie|set-cookie|xapikey|api[-_]?key|authorization)\s*[:=]\s*[^\s;,&""']+", "$1=***");
            // Ocultar rutas físicas Windows y Unix
            s = System.Text.RegularExpressions.Regex.Replace(s, @"[A-Za-z]:\\[^\s;,""'<>|]+", "[RUTA_REDACTADA]");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"/(?:var|home|app|etc|usr|tmp|inetpub|opt)/[^\s;,""'<>|]+", "[RUTA_REDACTADA]");
            // Ocultar claves de acceso (49 dígitos) antes que RUC/cédula (10-13 dígitos)
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\b\d{49}\b", "[CLAVE_REDACTADA]");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\b\d{10,13}\b", "[ID_REDACTADO]");
            // Evitar cualquier fragmento XML o etiqueta
            s = System.Text.RegularExpressions.Regex.Replace(s, @"<[^>]{1,200}>", "[XML_OMITIDO]");
            // Normalizar espacios
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\s+", " ").Trim();

            if (s.Length > 280)
                s = s.Substring(0, 279).TrimEnd() + "…";
            return s;
        }

        static string ExtraerMensajeRespuesta(string body, HttpStatusCode statusCode)
        {
            string mensajeBase = "La API del SRI devolvio " + ((int)statusCode).ToString(CultureInfo.InvariantCulture) + ".";
            if (string.IsNullOrWhiteSpace(body))
                return mensajeBase;

            try
            {
                JObject json = JObject.Parse(body);
                foreach (string clave in new[] { "detalle", "Detalle", "mensaje", "Mensaje", "message", "Message", "error", "Error" })
                {
                    string valor = (json[clave] ?? string.Empty).ToString().Trim();
                    if (!string.IsNullOrWhiteSpace(valor))
                        return valor;
                }
            }
            catch
            {
            }

            return body.Trim();
        }

        static string NormalizarTextoSinTildes(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return string.Empty;

            return valor.Trim().ToLowerInvariant()
                .Replace("á", "a").Replace("é", "e").Replace("í", "i")
                .Replace("ó", "o").Replace("ú", "u").Replace("ü", "u")
                .Replace("ñ", "n");
        }

        static string ExtraerMensajeRespuestaDetallado(string body, HttpStatusCode statusCode)
        {
            if (string.IsNullOrWhiteSpace(body))
                return ExtraerMensajeRespuesta(body, statusCode);

            try
            {
                JObject json = JObject.Parse(body);
                var partes = new List<string>();
                foreach (string clave in new[] { "detalle", "Detalle", "mensaje", "Mensaje", "message", "Message", "error", "Error" })
                {
                    string valor = (json[clave] ?? string.Empty).ToString().Trim();
                    if (!string.IsNullOrWhiteSpace(valor) && !partes.Contains(valor))
                        partes.Add(valor);
                }
                if (partes.Count > 0)
                    return string.Join(" | ", partes);
            }
            catch
            {
            }

            return body.Trim();
        }

        internal static bool EsErrorCredenciales(string mensaje, HttpStatusCode statusCode)
        {
            if (statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden)
                return true;

            string texto = NormalizarTextoSinTildes(mensaje);
            if (texto.Length == 0)
                return false;

            return texto.Contains("usuario no encontrado") ||
                   texto.Contains("usuario o clave") ||
                   texto.Contains("usuario o contrasena") ||
                   texto.Contains("usuario y password son requeridos") ||
                   texto.Contains("usuario y contrasena") ||
                   texto.Contains("clave incorrect") ||
                   texto.Contains("clave inval") ||
                   texto.Contains("contrasena incorrect") ||
                   texto.Contains("contrasena inval") ||
                   texto.Contains("password incorrect") ||
                   texto.Contains("credenciales sri incorrectas") ||
                   texto.Contains("credenciales sri rechazadas") ||
                   texto.Contains("credenciales incorrect") ||
                   texto.Contains("credenciales inval") ||
                   texto.Contains("credenciales no valid") ||
                   texto.Contains("error de autenticacion") ||
                   texto.Contains("autenticacion fallid") ||
                   texto.Contains("fallo de autenticacion") ||
                   texto.Contains("no se pudo autenticar") ||
                   texto.Contains("login fallid") ||
                   texto.Contains("datos de ingreso incorrect") ||
                   texto.Contains("clave de acceso al portal") ||
                   (texto.Contains("sri") && texto.Contains("rechazo") && (texto.Contains("usuario") || texto.Contains("clave") || texto.Contains("contrasena") || texto.Contains("credencial")));
        }

        internal static bool EsSesionExpirada(string mensaje)
        {
            string texto = NormalizarTextoSinTildes(mensaje);
            if (texto.Length == 0) return false;
            return texto.Contains("sesion expirad") ||
                   texto.Contains("sesion caducad") ||
                   texto.Contains("session expired") ||
                   texto.Contains("vuelva a iniciar sesion") ||
                   texto.Contains("sesion cerrada");
        }

        internal static bool EsBloqueoTemporal(string mensaje)
        {
            string texto = NormalizarTextoSinTildes(mensaje);
            if (texto.Length == 0) return false;
            return texto.Contains("bloqueo temporal") ||
                   texto.Contains("bloqueada temporalmente") ||
                   texto.Contains("cuenta bloqueada") ||
                   texto.Contains("demasiados intentos") ||
                   texto.Contains("intente mas tarde");
        }

        internal static bool EsCaptchaRequerido(string mensaje)
        {
            string texto = NormalizarTextoSinTildes(mensaje);
            if (texto.Length == 0) return false;
            return texto.Contains("captcha") ||
                   texto.Contains("verificacion manual") ||
                   texto.Contains("validacion adicional") ||
                   texto.Contains("no soy un robot");
        }

        static bool EsRespuestaSinDatos(string mensaje, HttpStatusCode statusCode)
        {
            string texto = (mensaje ?? string.Empty).Trim().ToLowerInvariant();
            return statusCode == HttpStatusCode.NotFound ||
                   texto.Contains("sin documentos") ||
                   texto.Contains("sin datos") ||
                   texto.Contains("no existen datos") ||
                   texto.Contains("no se encontraron documentos");
        }

        static string NormalizarReferenciaArchivo(string valor)
        {
            string limpio = (valor ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(limpio))
                return string.Empty;

            Uri uri;
            if (Uri.TryCreate(limpio, UriKind.Absolute, out uri))
                return uri.AbsoluteUri;

            if (limpio.Contains(@":\") || limpio.StartsWith(@"\\", StringComparison.Ordinal))
                return limpio;

            return limpio;
        }

        static string NormalizarFecha(string valor)
        {
            DateTime fecha;
            return DateTime.TryParse(valor, out fecha)
                ? fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                : (valor ?? string.Empty).Trim();
        }

        static DateTime ParsearFechaOrden(string fecha)
        {
            DateTime valor;
            if (DateTime.TryParse(fecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out valor))
                return valor;
            if (DateTime.TryParse(fecha, new CultureInfo("es-EC"), DateTimeStyles.None, out valor))
                return valor;
            return DateTime.MinValue;
        }

        static string ValorPrimeroNoVacio(params string[] valores)
        {
            foreach (string valor in valores ?? new string[0])
            {
                if (!string.IsNullOrWhiteSpace(valor))
                    return valor.Trim();
            }

            return string.Empty;
        }

        static string FormatearNumeroVisible(string estab, string ptoEmi, string secuencial)
        {
            if (string.IsNullOrWhiteSpace(estab) && string.IsNullOrWhiteSpace(ptoEmi) && string.IsNullOrWhiteSpace(secuencial))
                return string.Empty;

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0}-{1}-{2}",
                estab ?? string.Empty,
                ptoEmi ?? string.Empty,
                secuencial ?? string.Empty).Trim('-');
        }

        static string FormatearNumeroVisibleDesdeSerie(string serie, string numeroDocumento)
        {
            string serieLimpia = LimpiarSoloDigitos(serie);
            if (serieLimpia.Length < 6 || string.IsNullOrWhiteSpace(numeroDocumento))
                return string.Empty;

            return FormatearNumeroVisible(
                serieLimpia.Substring(0, 3),
                serieLimpia.Substring(3, 3),
                LimpiarSoloDigitos(numeroDocumento));
        }

        static string LimpiarSoloDigitos(string valor)
        {
            return string.IsNullOrWhiteSpace(valor)
                ? string.Empty
                : new string(valor.Where(char.IsDigit).ToArray());
        }
    }

    [Serializable]
    internal sealed class SriApiConsultaDiaResultado
    {
        public int Dia { get; set; }
        public bool Exitoso { get; set; }
        public bool SinDatos { get; set; }
        public bool EsErrorCredenciales { get; set; }
        public bool EsSesionExpirada { get; set; }
        public bool EsBloqueoTemporal { get; set; }
        public bool RequiereVerificacionManual { get; set; }
        public bool ServicioNoDisponible { get; set; }
        public int CodigoEstadoHttp { get; set; }
        public int? TotalReportadoSri { get; set; }
        public int TotalRecibidosLista { get; set; }
        public string Mensaje { get; set; }
        public string RUC { get; set; }
        public string RazonSocial { get; set; }
        public Exception Excepcion { get; set; }
        public List<SriComprobante> Comprobantes { get; set; }
    }

    [Serializable]
    internal sealed class SriApiConsultaMesResultado
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
        public string RUC { get; set; }
        public string RazonSocial { get; set; }
        public string Mensaje { get; set; }
        public bool DetenerPorCredenciales { get; set; }
        public bool RequiereVerificacionManual { get; set; }
        public bool ServicioNoDisponible { get; set; }
        public bool PortalSinRespuesta { get; set; }
        public int TotalDiasConsultados { get; set; }
        public int DiasExitosos { get; set; }
        public int DiasSinDatos { get; set; }
        public int DiasConError { get; set; }
        public int TotalComprobantesEncontrados { get; set; }
        public int TotalXmlProcesados { get; set; }
        public int TotalPdfProcesados { get; set; }
        public List<SriApiErrorDia> ErroresPorDia { get; set; }
        public List<SriComprobante> Comprobantes { get; set; }
    }

    [Serializable]
    internal sealed class SriApiErrorDia
    {
        public DateTime Fecha { get; set; }
        public string Mensaje { get; set; }
    }

    sealed class SriApiEstadoDia
    {
        public bool TuvoExito { get; set; }
        public bool TuvoDatos { get; set; }
        public bool TuvoError { get; set; }
    }

    internal sealed class SriApiUsuarioDto
    {
        public string RUC { get; set; }
        public string Ruc { get; set; }
        public string ruc { get; set; }
        public string RazonSocial { get; set; }
        public string razonSocial { get; set; }
        public string NumeroComprobantes { get; set; }
        public string numeroComprobantes { get; set; }
        public List<SriApiComprobanteDto> ListaComprobantes { get; set; }
        public List<SriApiComprobanteDto> listaComprobantes { get; set; }

        public IEnumerable<SriApiComprobanteDto> ListaComprobantesNormalizada()
        {
            return (ListaComprobantes ?? listaComprobantes) ?? new List<SriApiComprobanteDto>();
        }
    }

    internal sealed class SriApiComprobanteDto
    {
        public string RazonSocial { get; set; }
        public string razonSocial { get; set; }
        public string TipoDocumento { get; set; }
        public string tipoDocumento { get; set; }
        public string NumeroAutorizacion { get; set; }
        public string numeroAutorizacion { get; set; }
        public string FechaEmision { get; set; }
        public string fechaEmision { get; set; }
        public string FechaAutorizacion { get; set; }
        public string fechaAutorizacion { get; set; }
        public decimal? ImporteTotal { get; set; }
        public decimal? importeTotal { get; set; }
        public decimal? Impuestos { get; set; }
        public decimal? impuestos { get; set; }
        public decimal? Total { get; set; }
        public decimal? total { get; set; }
        public string XmlLink { get; set; }
        public string xmlLink { get; set; }
        public string PdfLink { get; set; }
        public string pdfLink { get; set; }
        public string IdDetalle { get; set; }
        public string idDetalle { get; set; }
        public SriFacturaXml FacturaCabezera { get; set; }
        public SriFacturaXml facturaCabezera { get; set; }
        public SriComprobanteRetencion ComRetencion { get; set; }
        public SriComprobanteRetencion comRetencion { get; set; }
        public SriNotaCredito ComNotaCredito { get; set; }
        public SriNotaCredito comNotaCredito { get; set; }

        [JsonExtensionData]
        public IDictionary<string, JToken> ExtraData { get; set; }
    }

    internal sealed class SriAgentEnqueueResultado
    {
        public bool Aceptado { get; set; }
        public int CodigoEstadoHttp { get; set; }
        public string JobId { get; set; }
        public string Estado { get; set; }
        public string Mensaje { get; set; }
    }

    internal sealed class SriAgentCrmJobStatusResultado
    {
        public bool Ok { get; set; }
        public int CodigoEstadoHttp { get; set; }
        public string JobId { get; set; }
        public string Estado { get; set; }
        public string ResultSummary { get; set; }
        public string ErrorCode { get; set; }
        public string ErrorMessage { get; set; }
        public List<string> DocumentReferences { get; set; }
    }

    internal sealed class SriAgentSyncDocumentosResultado
    {
        public int Sincronizados { get; set; }
        public int DuplicadosOmitidos { get; set; }
        public int Rechazados { get; set; }
        public int ErroresDescarga { get; set; }
    }
}
