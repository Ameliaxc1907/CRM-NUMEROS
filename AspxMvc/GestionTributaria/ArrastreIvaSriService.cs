using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public sealed class EstadoConsultaSriIvaDto
    {
        public bool EnCurso { get; set; }
        public bool Exitoso { get; set; }
        public bool RequiereRecarga { get; set; }
        public string Mensaje { get; set; }
        public string DetalleTecnico { get; set; }
        public int NuevosIncorporados { get; set; }
        public int ComplementadosDesdeXml { get; set; }
        public int YaExistentesOmitidos { get; set; }
        public int FueraDePeriodo { get; set; }
        public int SinRetencionIva { get; set; }
        public int SinXml { get; set; }
        public int Errores { get; set; }
        public List<string> PeriodosAfectados { get; set; } = new List<string>();
    }

    public static class ArrastreIvaSriService
    {
        private static readonly ConcurrentDictionary<int, byte> ConsultasActivas = new ConcurrentDictionary<int, byte>();
        private const string CachePrefix = "ArrastreIvaSri:";

        public static bool ConsultaEnCurso(int clienteId)
        {
            return clienteId > 0 && ConsultasActivas.ContainsKey(clienteId);
        }

        public static string NormalizarIdentificacionParaConsultaSri(string identificacion, bool esPersonaNatural)
        {
            string id = (identificacion ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(id))
                return string.Empty;

            if (ConsultaIdentificacionService.EsRucValido(id))
                return id;

            if (esPersonaNatural && id.Length == 10 && RdepStore.ValidarCedula(id))
                return id + "001";

            return string.Empty;
        }

        public static EstadoConsultaSriIvaDto ObtenerEstadoConsulta(int ordenId)
        {
            if (ordenId <= 0) return null;
            return HttpRuntime.Cache[CachePrefix + ordenId] as EstadoConsultaSriIvaDto;
        }

        public static void LimpiarBanderaRecarga(int ordenId)
        {
            if (ordenId <= 0) return;
            var estado = ObtenerEstadoConsulta(ordenId);
            if (estado != null && estado.RequiereRecarga)
            {
                estado.RequiereRecarga = false;
                HttpRuntime.Cache.Insert(
                    CachePrefix + ordenId,
                    estado,
                    null,
                    DateTime.UtcNow.AddHours(2),
                    System.Web.Caching.Cache.NoSlidingExpiration);
            }
        }

        public static void IniciarConsultaSri(
            int ordenId,
            int ventaId,
            int clienteId,
            string ruc,
            int usuarioId,
            List<Tuple<int, int>> periodosOrden)
        {
            if (ordenId <= 0)
                throw new InvalidOperationException("El trámite no cuenta con una Orden de Devolución asociada.");
            if (periodosOrden == null || periodosOrden.Count == 0)
                throw new InvalidOperationException("La orden no tiene períodos fiscales configurados para consultar.");
            if (clienteId <= 0 || !ConsultaIdentificacionService.EsRucValido(ruc))
                throw new InvalidOperationException("El contribuyente debe tener un RUC válido para consultar retenciones en el SRI.");

            var endpoints = ObtenerEndpointsCandidatos();
            var peticion = ObtenerPeticionSri(clienteId, ruc);

            if (!ConsultasActivas.TryAdd(clienteId, 0))
                return;

            string claveEstado = CachePrefix + ordenId;
            bool encolada = false;
            try
            {
                HttpRuntime.Cache.Insert(
                    claveEstado,
                    new EstadoConsultaSriIvaDto
                    {
                        EnCurso = true,
                        Exitoso = false,
                        RequiereRecarga = false,
                        Mensaje = "Iniciando la consulta de retenciones de IVA al SRI…"
                    },
                    null,
                    DateTime.UtcNow.AddHours(2),
                    System.Web.Caching.Cache.NoSlidingExpiration);

                var periodosCopia = periodosOrden
                    .Where(p => p != null && p.Item1 > 0 && p.Item2 >= 1 && p.Item2 <= 12)
                    .Distinct()
                    .ToList();

                HostingEnvironment.QueueBackgroundWorkItem(token =>
                    ConsultarPeriodosSriAsync(ordenId, ventaId, clienteId, ruc.Trim(), usuarioId, periodosCopia, endpoints, peticion, claveEstado, token));
                encolada = true;
            }
            finally
            {
                if (!encolada)
                {
                    HttpRuntime.Cache.Remove(claveEstado);
                    ConsultasActivas.TryRemove(clienteId, out _);
                }
            }
        }

        private static List<Uri> ObtenerEndpointsCandidatos()
        {
            var lista = new List<Uri>();
            Uri principal = SriComprobantesApiClient.ObtenerApiRetenciones();
            lista.Add(principal);

            // Si SriRetencionesApiBaseUrl no está configurado explícitamente en Web.config,
            // agregar SriApiBaseUrl como respaldo compatible si apunta a un host/puerto distinto.
            string retencionesExplicita = (ConfigurationManager.AppSettings["SriRetencionesApiBaseUrl"] ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(retencionesExplicita))
            {
                string sriBase = (ConfigurationManager.AppSettings["SriApiBaseUrl"] ?? string.Empty).Trim();
                if (!string.IsNullOrWhiteSpace(sriBase)
                    && Uri.TryCreate(sriBase, UriKind.Absolute, out Uri uriBase)
                    && string.IsNullOrEmpty(uriBase.UserInfo)
                    && (uriBase.Scheme == Uri.UriSchemeHttps || (uriBase.IsLoopback && uriBase.Scheme == Uri.UriSchemeHttp)))
                {
                    var uriFallback = new Uri(uriBase, "api/ConsultaComprobantes2/consultar");
                    if (!lista.Any(u => string.Equals(u.AbsoluteUri, uriFallback.AbsoluteUri, StringComparison.OrdinalIgnoreCase)))
                        lista.Add(uriFallback);
                }
            }

            return lista;
        }

        private static SriConsultaPeticion ObtenerPeticionSri(int clienteId, string ruc)
        {
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            using (var cmd = new SqlCommand(@"
                SELECT TOP (1) NombreUsuario, [Password], adicional
                FROM dbo.CLIENTEPASSWORD
                WHERE idCliente = @cliente AND (Institucion = @institucion OR Institucion = 'SRI')
                  AND NULLIF(LTRIM(RTRIM(NombreUsuario)), '') IS NOT NULL
                  AND NULLIF(LTRIM(RTRIM([Password])), '') IS NOT NULL
                ORDER BY CASE WHEN LTRIM(RTRIM(NombreUsuario)) = @ruc THEN 0 ELSE 1 END,
                         CASE WHEN Institucion = @institucion THEN 0 ELSE 1 END, sec DESC", cn))
            {
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                cmd.Parameters.Add("@ruc", SqlDbType.VarChar, 13).Value = ruc.Trim();
                cmd.Parameters.Add("@institucion", SqlDbType.VarChar, 150).Value = OrdenesDevolucionesService.InstitucionSri;
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        return new SriConsultaPeticion
                        {
                            Usuario = Convert.ToString(rd[0]).Trim(),
                            Password = Convert.ToString(rd[1]),
                            UsuarioAdicional = Convert.ToString(rd[2]).Trim(),
                            TipoComprobante = 6,
                            DescargarXml = true
                        };
                    }
                }
            }

            throw new InvalidOperationException("El cliente no tiene credenciales del SRI completas en su ficha.");
        }

        private static async Task<SriApiConsultaDiaResultado> ConsultarConEndpointsAsync(
            List<Uri> endpoints,
            SriConsultaPeticion peticion,
            int anio,
            int ultimoMes,
            CancellationToken cancelacion,
            List<string> diagnosticosConexion)
        {
            HttpRequestException ultimoErrorHttp = null;
            foreach (var api in endpoints)
            {
                try
                {
                    return await SriComprobantesApiClient
                        .ConsultarRetencionesPorEjercicioAsync(api, peticion, anio, ultimoMes, cancelacion)
                        .ConfigureAwait(false);
                }
                catch (HttpRequestException exHttp)
                {
                    ultimoErrorHttp = exHttp;
                    string detalle = ObtenerMensajeExcepcionSeguro(exHttp);
                    diagnosticosConexion.Add(string.Format(
                        CultureInfo.InvariantCulture,
                        "Endpoint {0} (ejercicio {1}, meses 1..{2}): [{3}] {4}",
                        api.AbsoluteUri,
                        anio,
                        ultimoMes,
                        exHttp.GetType().Name,
                        detalle));
                }
            }

            throw ultimoErrorHttp ?? new HttpRequestException("No hay endpoints SRI configurados.");
        }

        private static async Task ConsultarPeriodosSriAsync(
            int ordenId,
            int ventaId,
            int clienteId,
            string ruc,
            int usuarioId,
            List<Tuple<int, int>> periodosOrden,
            List<Uri> endpoints,
            SriConsultaPeticion peticion,
            string claveEstado,
            CancellationToken cancelacion)
        {
            var resumen = new EstadoConsultaSriIvaDto { EnCurso = true };
            var mensajesPorAnio = new List<string>();
            var periodosAfectados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var diagnosticos = new List<string>();
            bool errorCritico = false;
            int anioActual = 0;
            string etapaActual = "Inicialización";

            try
            {
                DateTime hoy = DateTime.Today;
                var clavesPeriodosPermitidos = new HashSet<string>(
                    periodosOrden.Select(p => string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", p.Item1, p.Item2)),
                    StringComparer.Ordinal);

                var aniosConsultar = periodosOrden
                    .Select(p => p.Item1)
                    .Distinct()
                    .OrderByDescending(a => a)
                    .ToList();

                var extractor = new ArrastreIvaExtractorService();
                var repo = new ArrastreIvaRepository();
                var autorizacionesProcesadas = new HashSet<string>(StringComparer.Ordinal);
                string directorioCache = SriComprobantesXmlCache.ObtenerDirectorioTrabajo(ruc);

                foreach (int anio in aniosConsultar)
                {
                    anioActual = anio;
                    cancelacion.ThrowIfCancellationRequested();
                    if (anio > hoy.Year)
                    {
                        mensajesPorAnio.Add(anio + ": el ejercicio aún no comienza.");
                        continue;
                    }

                    int maxMesOrdenEnAnio = periodosOrden.Where(p => p.Item1 == anio).Max(p => p.Item2);
                    int ultimoMes = anio == hoy.Year ? Math.Min(hoy.Month, maxMesOrdenEnAnio) : maxMesOrdenEnAnio;
                    if (ultimoMes < 1)
                    {
                        mensajesPorAnio.Add(anio + ": los períodos configurados aún no inician.");
                        continue;
                    }

                    etapaActual = "Consulta HTTP al servicio SRI (ejercicio " + anio + ")";
                    ActualizarEstadoParcial(claveEstado,
                        (mensajesPorAnio.Count > 0 ? string.Join(" · ", mensajesPorAnio) + " · " : string.Empty)
                        + "Consultando retenciones de IVA del ejercicio " + anio + "…");

                    var respuesta = await ConsultarConEndpointsAsync(endpoints, peticion, anio, ultimoMes, cancelacion, diagnosticos)
                        .ConfigureAwait(false);

                    if (respuesta.EsErrorCredenciales)
                    {
                        mensajesPorAnio.Add(anio + ": el SRI rechazó las credenciales del contribuyente (HTTP " + respuesta.CodigoEstadoHttp + "). Se detuvo la consulta.");
                        diagnosticos.Add(string.Format(CultureInfo.InvariantCulture, "Etapa={0} | HTTP={1} | Error=Credenciales rechazadas por SRI", etapaActual, respuesta.CodigoEstadoHttp));
                        errorCritico = true;
                        break;
                    }
                    if (respuesta.RequiereVerificacionManual)
                    {
                        mensajesPorAnio.Add(anio + ": el portal del SRI requiere verificación manual / captcha (HTTP " + respuesta.CodigoEstadoHttp + "). La consulta se detuvo.");
                        diagnosticos.Add(string.Format(CultureInfo.InvariantCulture, "Etapa={0} | HTTP={1} | Error=Captcha/Verificación manual", etapaActual, respuesta.CodigoEstadoHttp));
                        errorCritico = true;
                        break;
                    }
                    if (!string.IsNullOrWhiteSpace(respuesta.RUC) && !string.Equals(respuesta.RUC.Trim(), ruc, StringComparison.Ordinal))
                    {
                        mensajesPorAnio.Add(anio + ": el RUC devuelto por el SRI (" + respuesta.RUC.Trim() + ") no coincide con el contribuyente de la orden.");
                        diagnosticos.Add(string.Format(CultureInfo.InvariantCulture, "Etapa={0} | HTTP={1} | Error=RUC mismatch", etapaActual, respuesta.CodigoEstadoHttp));
                        errorCritico = true;
                        break;
                    }

                    etapaActual = "Descarga y procesamiento XML (ejercicio " + anio + ")";
                    int nuevosAnio = 0;
                    int compAnio = 0;
                    int existAnio = 0;
                    int fueraAnio = 0;
                    int sinIvaAnio = 0;
                    int sinXmlAnio = 0;

                    foreach (var compSri in respuesta.Comprobantes ?? Enumerable.Empty<SriComprobante>())
                    {
                        string autorizacion = (compSri.NumeroAutorizacion ?? string.Empty).Trim();
                        if (string.IsNullOrEmpty(autorizacion) || autorizacion.Length != 49 || autorizacion.Any(c => c < '0' || c > '9')
                            || !Uri.TryCreate(compSri.XmlLink, UriKind.Absolute, out Uri referencia) || !referencia.IsFile || referencia.IsUnc
                            || !string.Equals(Path.GetFileName(referencia.LocalPath), autorizacion + ".xml", StringComparison.OrdinalIgnoreCase))
                        {
                            sinXmlAnio++;
                            continue;
                        }

                        if (!autorizacionesProcesadas.Add(autorizacion))
                            continue;

                        string archivo = referencia.LocalPath;
                        if (!File.Exists(archivo))
                        {
                            sinXmlAnio++;
                            continue;
                        }

                        try
                        {
                            string xmlContent = File.ReadAllText(archivo);
                            string msgExtraccion, versionEsquema;
                            bool esIncompleto;
                            var extraidos = extractor.ExtraerDesdeXmlInterno(
                                xmlContent, ordenId, null, usuarioId, out msgExtraccion, out versionEsquema, out esIncompleto);

                            if (extraidos == null || extraidos.Count == 0)
                            {
                                sinIvaAnio++;
                                continue;
                            }

                            bool xmlAportoIva = false;
                            foreach (var comp in extraidos)
                            {
                                if (comp.FechaEmisionRetencion <= DateTime.MinValue)
                                {
                                    resumen.Errores++;
                                    continue;
                                }

                                // Determinar período objetivo respetando exclusivamente los períodos vigentes de la orden
                                string clavePeriodoComp = string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", comp.PeriodoFiscalAnio, comp.PeriodoFiscalMes);
                                string clavePeriodoEmision = string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", comp.FechaEmisionRetencion.Year, comp.FechaEmisionRetencion.Month);

                                if (!clavesPeriodosPermitidos.Contains(clavePeriodoComp))
                                {
                                    if (clavesPeriodosPermitidos.Contains(clavePeriodoEmision))
                                    {
                                        comp.PeriodoFiscalAnio = comp.FechaEmisionRetencion.Year;
                                        comp.PeriodoFiscalMes = comp.FechaEmisionRetencion.Month;
                                        clavePeriodoComp = clavePeriodoEmision;
                                    }
                                    else
                                    {
                                        fueraAnio++;
                                        continue;
                                    }
                                }

                                xmlAportoIva = true;

                                // Verificar existencia previa antes de persistir para garantizar idempotencia
                                // y no sobrescribir comprobantes previamente revisados o aprobados.
                                var existente = repo.BuscarComprobanteExistente(
                                    ordenId,
                                    comp.ClaveAccesoSRI,
                                    comp.RucEmisor,
                                    comp.EstablecimientoRetencion,
                                    comp.PuntoEmisionRetencion,
                                    comp.SecuencialRetencion);

                                if (existente != null)
                                {
                                    if (existente.OrdenId != ordenId)
                                    {
                                        resumen.Errores++;
                                        continue;
                                    }

                                    bool yaRevisadoOAprobado = existente.EsAprobado
                                        || string.Equals(existente.EstadoAuditoria, EstadoAprobacionComprobante.Aprobado, StringComparison.OrdinalIgnoreCase)
                                        || string.Equals(existente.EstadoAuditoria, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase)
                                        || !string.Equals(existente.EstadoConciliacion, EstadoConciliacionComprobante.PendienteRevision, StringComparison.OrdinalIgnoreCase);

                                    if (existente.ExisteEnXml || yaRevisadoOAprobado)
                                    {
                                        existAnio++;
                                        continue;
                                    }

                                    comp.EstadoAuditoria = EstadoAprobacionComprobante.Pendiente;
                                    if (string.IsNullOrEmpty(comp.EstadoConciliacion))
                                        comp.EstadoConciliacion = EstadoConciliacionComprobante.PendienteRevision;

                                    bool actualizado;
                                    int idActualizado = repo.IncorporarComprobante(ordenId, comp, usuarioId, out actualizado);
                                    if (idActualizado > 0)
                                    {
                                        compAnio++;
                                        periodosAfectados.Add(clavePeriodoComp);
                                    }
                                }
                                else
                                {
                                    comp.EstadoAuditoria = EstadoAprobacionComprobante.Pendiente;
                                    if (string.IsNullOrEmpty(comp.EstadoConciliacion))
                                        comp.EstadoConciliacion = EstadoConciliacionComprobante.PendienteRevision;

                                    bool actualizado;
                                    int nuevoId = repo.IncorporarComprobante(ordenId, comp, usuarioId, out actualizado);
                                    if (nuevoId > 0)
                                    {
                                        if (actualizado) compAnio++;
                                        else nuevosAnio++;
                                        periodosAfectados.Add(clavePeriodoComp);
                                    }
                                }
                            }

                            if (xmlAportoIva && !string.IsNullOrEmpty(directorioCache))
                            {
                                string copia = Path.Combine(directorioCache, autorizacion + ".xml");
                                if (!File.Exists(copia))
                                {
                                    try { File.Copy(archivo, copia); }
                                    catch (IOException) when (File.Exists(copia)) { }
                                }
                            }
                        }
                        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Xml.XmlException || ex is InvalidOperationException)
                        {
                            resumen.Errores++;
                            diagnosticos.Add(string.Format(CultureInfo.InvariantCulture, "XML {0}: [{1}] {2}", autorizacion, ex.GetType().Name, ObtenerMensajeExcepcionSeguro(ex)));
                        }
                    }

                    resumen.NuevosIncorporados += nuevosAnio;
                    resumen.ComplementadosDesdeXml += compAnio;
                    resumen.YaExistentesOmitidos += existAnio;
                    resumen.FueraDePeriodo += fueraAnio;
                    resumen.SinRetencionIva += sinIvaAnio;
                    resumen.SinXml += sinXmlAnio;

                    if (!respuesta.Exitoso)
                    {
                        string motivoHttp = respuesta.CodigoEstadoHttp == (int)HttpStatusCode.GatewayTimeout
                            ? "el portal del SRI no respondió a tiempo (HTTP 504)"
                            : "la automatización del SRI no completó la consulta (HTTP " + respuesta.CodigoEstadoHttp + ")";
                        mensajesPorAnio.Add(anio + ": " + motivoHttp
                            + (nuevosAnio > 0 ? ". Se incorporaron " + nuevosAnio + " comprobante(s) de IVA." : "."));
                        diagnosticos.Add(string.Format(CultureInfo.InvariantCulture, "Etapa={0} | HTTP={1} | Estado=No exitoso", etapaActual, respuesta.CodigoEstadoHttp));
                        errorCritico = true;
                        break;
                    }

                    mensajesPorAnio.Add(string.Format(
                        CultureInfo.InvariantCulture,
                        "{0}: {1} nuevo(s) IVA, {2} complementado(s), {3} ya existente(s){4}{5}.",
                        anio,
                        nuevosAnio,
                        compAnio,
                        existAnio,
                        fueraAnio > 0 ? ", " + fueraAnio + " fuera de período" : string.Empty,
                        sinIvaAnio > 0 ? ", " + sinIvaAnio + " sin IVA (Renta/otros)" : string.Empty));
                }

                resumen.Exitoso = !errorCritico;
            }
            catch (OperationCanceledException exCancel) when (cancelacion.IsCancellationRequested)
            {
                string msg = "Consulta interrumpida por cancelación del servidor.";
                mensajesPorAnio.Add(msg);
                diagnosticos.Add("Etapa=" + etapaActual + " | Tipo=" + exCancel.GetType().Name);
                resumen.Exitoso = false;
            }
            catch (OperationCanceledException exTimeout)
            {
                string msg = string.Format(
                    CultureInfo.InvariantCulture,
                    "La automatización del SRI agotó el tiempo de espera en {0} (ejercicio {1}).",
                    etapaActual,
                    anioActual);
                mensajesPorAnio.Add(msg);
                diagnosticos.Add("Etapa=" + etapaActual + " | Tipo=" + exTimeout.GetType().Name + " | " + ObtenerMensajeExcepcionSeguro(exTimeout));
                resumen.Exitoso = false;
            }
            catch (HttpRequestException exHttp)
            {
                string detalle = ObtenerMensajeExcepcionSeguro(exHttp);
                string endpointsTxt = string.Join(", ", endpoints.Select(u => u.AbsoluteUri));
                string msg = string.Format(
                    CultureInfo.InvariantCulture,
                    "No se pudo conectar con el servicio de consulta al SRI ({0}) en {1}: {2}",
                    endpointsTxt,
                    etapaActual,
                    detalle);
                mensajesPorAnio.Add(msg);
                System.Diagnostics.Trace.TraceError(
                    "Consulta retenciones IVA SRI fallida (orden={0}, venta={1}, etapa={2}, endpoints={3}): [{4}] {5}",
                    ordenId, ventaId, etapaActual, endpointsTxt, exHttp.GetType().Name, detalle);
                resumen.Exitoso = false;
            }
            catch (Exception ex)
            {
                string detalle = ObtenerMensajeExcepcionSeguro(ex);
                System.Diagnostics.Trace.TraceError(
                    "Consulta retenciones IVA SRI error (orden={0}, venta={1}, etapa={2}, anio={3}): [{4}] {5}",
                    ordenId, ventaId, etapaActual, anioActual, ex.GetType().Name, detalle);
                mensajesPorAnio.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "Error en {0}: [{1}] {2}",
                    etapaActual,
                    ex.GetType().Name,
                    detalle));
                resumen.Exitoso = false;
            }
            finally
            {
                resumen.EnCurso = false;
                resumen.PeriodosAfectados = periodosAfectados.ToList();
                resumen.RequiereRecarga = (resumen.NuevosIncorporados > 0 || resumen.ComplementadosDesdeXml > 0);
                resumen.DetalleTecnico = diagnosticos.Count > 0 ? string.Join(" | ", diagnosticos) : string.Empty;
                resumen.Mensaje = mensajesPorAnio.Count > 0
                    ? string.Join(" · ", mensajesPorAnio)
                    : "Consulta finalizada sin comprobantes disponibles.";

                HttpRuntime.Cache.Insert(
                    claveEstado,
                    resumen,
                    null,
                    DateTime.UtcNow.AddHours(2),
                    System.Web.Caching.Cache.NoSlidingExpiration);

                ConsultasActivas.TryRemove(clienteId, out _);
            }
        }

        private static string ObtenerMensajeExcepcionSeguro(Exception ex)
        {
            if (ex == null) return string.Empty;
            var partes = new List<string>();
            Exception actual = ex;
            int profundidad = 0;
            while (actual != null && profundidad < 4)
            {
                if (!string.IsNullOrWhiteSpace(actual.Message) && !partes.Contains(actual.Message.Trim()))
                    partes.Add(actual.Message.Trim());
                actual = actual.InnerException;
                profundidad++;
            }
            return string.Join(" -> ", partes);
        }

        private static void ActualizarEstadoParcial(string claveEstado, string mensaje)
        {
            HttpRuntime.Cache.Insert(
                claveEstado,
                new EstadoConsultaSriIvaDto
                {
                    EnCurso = true,
                    Exitoso = false,
                    RequiereRecarga = false,
                    Mensaje = mensaje
                },
                null,
                DateTime.UtcNow.AddHours(2),
                System.Web.Caching.Cache.NoSlidingExpiration);
        }
    }
}
