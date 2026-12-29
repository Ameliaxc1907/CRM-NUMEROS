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
using System.Xml.Linq;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public sealed class AuditoriaClaveAccesoSriIvaDto
    {
        public string ClaveAcceso { get; set; }
        public string FechaEmision { get; set; }
        public string PeriodoFiscalXml { get; set; }
        public int AnioAsignado { get; set; }
        public int MesAsignado { get; set; }
        public string EstadoDescarga { get; set; }
        public string EstadoProcesamiento { get; set; }
        public string EstadoPersistencia { get; set; }
        public string MotivoExclusion { get; set; }
    }

    public enum TipoResultadoConsultaSriIva
    {
        EnCurso = 0,
        Exito = 1,
        Incompleto = 2,
        CredencialesIncorrectas = 3,
        SesionExpirada = 4,
        CaptchaRequerido = 5,
        BloqueoTemporal = 6,
        ErrorConexion = 7,
        ErrorInternoSri500 = 8,
        ServicioNoDisponible = 9,
        ErrorInesperado = 10,
        ConflictoOtraOrden = 11
    }

    public sealed class EstadoConsultaSriIvaDto
    {
        public bool EnCurso { get; set; }
        public bool Exitoso { get; set; }
        public bool RequiereRecarga { get; set; }
        public TipoResultadoConsultaSriIva TipoResultado { get; set; }
        public string TituloMensaje { get; set; }
        public string Mensaje { get; set; }
        public string DetalleTecnico { get; set; }
        public int NuevosIncorporados { get; set; }
        public int ComplementadosDesdeXml { get; set; }
        public int YaExistentesOmitidos { get; set; }
        public int ConflictosOtraOrden { get; set; }
        public int FueraDePeriodo { get; set; }
        public int SinRetencionIva { get; set; }
        public int SinXml { get; set; }
        public int FaltantesSegunSri { get; set; }
        public int Errores { get; set; }
        public int PendientesOConError { get { return SinXml + FaltantesSegunSri + Errores; } }
        public List<int> AniosConsultados { get; set; } = new List<int>();
        public List<int> OrdenesEnConflicto { get; set; } = new List<int>();
        public List<string> PeriodosAfectados { get; set; } = new List<string>();
        public List<AuditoriaClaveAccesoSriIvaDto> TrazabilidadClaves { get; set; } = new List<AuditoriaClaveAccesoSriIvaDto>();
    }

    internal sealed class ResultadoLoteEjercicioIvaDto
    {
        public int Nuevos { get; set; }
        public int Complementados { get; set; }
        public int YaExistentes { get; set; }
        public int ConflictosOtraOrden { get; set; }
        public int FueraDePeriodo { get; set; }
        public int SinIva { get; set; }
        public int SinXml { get; set; }
        public int Errores { get; set; }
        public HashSet<int> OrdenesEnConflicto { get; set; } = new HashSet<int>();
        public HashSet<string> PeriodosAfectados { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public List<AuditoriaClaveAccesoSriIvaDto> Trazabilidad { get; set; } = new List<AuditoriaClaveAccesoSriIvaDto>();
    }

    internal delegate ArrastreComprobanteDto BuscarComprobanteExistenteDelegate(
        int ordenId, string claveAcceso, string rucEmisor, string estab, string pto, string sec);

    internal delegate int IncorporarComprobanteDelegate(
        int ordenId, ArrastreComprobanteDto comp, int usuarioId, out bool actualizado);

    public static class ArrastreIvaSriService
    {
        private static readonly ConcurrentDictionary<int, byte> OrdenesActivas = new ConcurrentDictionary<int, byte>();
        private static readonly ConcurrentDictionary<int, byte> OrdenesEnRecuperacion = new ConcurrentDictionary<int, byte>();
        private const string CachePrefix = "ArrastreIvaSri:";

        public static bool ConsultaOrdenEnCurso(int ordenId)
        {
            return ordenId > 0 && OrdenesActivas.ContainsKey(ordenId);
        }

        public static bool ConsultaEnCurso(int clienteId)
        {
            return false;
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

        internal static bool IdentificacionCorrespondeContribuyente(string identificacionXml, string rucContribuyente)
        {
            string esperado = new string((rucContribuyente ?? string.Empty).Where(char.IsDigit).ToArray());
            if (string.IsNullOrEmpty(esperado))
                return true;

            string sujeto = new string((identificacionXml ?? string.Empty).Where(char.IsDigit).ToArray());
            if (string.IsNullOrEmpty(sujeto))
                return false;

            if (string.Equals(sujeto, esperado, StringComparison.Ordinal))
                return true;

            if (sujeto.Length == 10 && esperado.Length == 13 && esperado.EndsWith("001", StringComparison.Ordinal))
                return string.Equals(sujeto, esperado.Substring(0, 10), StringComparison.Ordinal);

            if (esperado.Length == 10 && sujeto.Length == 13 && sujeto.EndsWith("001", StringComparison.Ordinal))
                return string.Equals(esperado, sujeto.Substring(0, 10), StringComparison.Ordinal);

            return false;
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

        public static bool EsModoAgenteHabilitado()
        {
            string modo = (ConfigurationManager.AppSettings["SriModoEjecucion"] ?? string.Empty).Trim();
            return string.Equals(modo, "Agente", StringComparison.OrdinalIgnoreCase)
                || string.Equals(modo, "AgenteLocal", StringComparison.OrdinalIgnoreCase);
        }

        public static void IniciarConsultaSri(
            int ordenId,
            int ventaId,
            int clienteId,
            string ruc,
            int usuarioId,
            List<Tuple<int, int>> periodosOrden,
            int servicioId = 0)
        {
            if (ordenId <= 0)
                throw new InvalidOperationException("El trámite no cuenta con una Orden de Devolución asociada.");
            if (periodosOrden == null || periodosOrden.Count == 0)
                throw new InvalidOperationException("La orden no tiene períodos fiscales configurados para consultar.");
            if (clienteId <= 0 || !ConsultaIdentificacionService.EsRucValido(ruc))
                throw new InvalidOperationException("El contribuyente debe tener un RUC válido para consultar retenciones en el SRI.");

            var endpoints = ObtenerEndpointsCandidatos();
            var peticion = ObtenerPeticionSri(clienteId, ruc);

            if (!OrdenesActivas.TryAdd(ordenId, 0))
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
                        TipoResultado = TipoResultadoConsultaSriIva.EnCurso,
                        TituloMensaje = "Consultando retenciones en el SRI…",
                        Mensaje = "Iniciando la consulta de retenciones de IVA al SRI…"
                    },
                    null,
                    DateTime.UtcNow.AddHours(2),
                    System.Web.Caching.Cache.NoSlidingExpiration);

                var periodosCopia = periodosOrden
                    .Where(p => p != null && p.Item1 > 0 && p.Item2 >= 1 && p.Item2 <= 12)
                    .Distinct()
                    .ToList();

                if (EsModoAgenteHabilitado() && (servicioId == 66 || servicioId == 67))
                {
                    string raizSitio = HostingEnvironment.MapPath("~/");
                    HostingEnvironment.QueueBackgroundWorkItem(token =>
                        EjecutarConsultaModoAgenteAsync(servicioId, ordenId, clienteId, ruc.Trim(), usuarioId, periodosCopia, peticion, raizSitio, claveEstado, token));
                }
                else
                {
                    HostingEnvironment.QueueBackgroundWorkItem(token =>
                        ConsultarPeriodosSriAsync(ordenId, ventaId, clienteId, ruc.Trim(), usuarioId, periodosCopia, endpoints, peticion, claveEstado, token));
                }
                encolada = true;
            }
            finally
            {
                if (!encolada)
                {
                    HttpRuntime.Cache.Remove(claveEstado);
                    OrdenesActivas.TryRemove(ordenId, out _);
                }
            }
        }

        public sealed class ReferenciaTrabajoAgenteOrdenDto
        {
            public string JobId { get; set; }
            public int ServicioId { get; set; }
            public int OrdenId { get; set; }
            public int ClienteId { get; set; }
            public string Ruc { get; set; }
            public string IdempotencyKey { get; set; }
            public DateTime FechaEncoladoUtc { get; set; }
            public bool Sincronizado { get; set; }
        }

        public static string ConstruirIdempotencyKeyAgente(int servicioId, int ordenId, int clienteId, IEnumerable<Tuple<int, int>> periodos)
        {
            var ordenados = (periodos ?? Enumerable.Empty<Tuple<int, int>>())
                .Where(p => p != null && p.Item1 >= 2015 && p.Item2 >= 1 && p.Item2 <= 12)
                .Distinct()
                .OrderBy(p => p.Item1).ThenBy(p => p.Item2)
                .Select(p => string.Format(CultureInfo.InvariantCulture, "{0}{1:00}", p.Item1, p.Item2));
            return string.Format(CultureInfo.InvariantCulture, "crm-s{0}-ord{1}-c{2}-{3}", servicioId, ordenId, clienteId, string.Join("_", ordenados));
        }

        public static string ObtenerRutaReferenciaTrabajoAgente(string raizSitio, int ordenId)
        {
            return Path.Combine(raizSitio, "Documentos", "OrdenesDevoluciones", ordenId.ToString(CultureInfo.InvariantCulture), "RETENCIONES", "agente_sri_job.json");
        }

        public static void GuardarReferenciaTrabajoAgente(string raizSitio, ReferenciaTrabajoAgenteOrdenDto referencia)
        {
            if (string.IsNullOrWhiteSpace(raizSitio) || referencia == null || referencia.OrdenId <= 0) return;
            string ruta = ObtenerRutaReferenciaTrabajoAgente(raizSitio, referencia.OrdenId);
            string dir = Path.GetDirectoryName(ruta);
            if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
            string tmp = ruta + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tmp, Newtonsoft.Json.JsonConvert.SerializeObject(referencia, Newtonsoft.Json.Formatting.Indented), System.Text.Encoding.UTF8);
                if (File.Exists(ruta)) File.Delete(ruta);
                File.Move(tmp, ruta);
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            }
        }

        public static ReferenciaTrabajoAgenteOrdenDto LeerReferenciaTrabajoAgente(string raizSitio, int ordenId, int servicioId, int clienteId)
        {
            if (string.IsNullOrWhiteSpace(raizSitio) || ordenId <= 0) return null;
            string ruta = ObtenerRutaReferenciaTrabajoAgente(raizSitio, ordenId);
            if (!File.Exists(ruta)) return null;
            try
            {
                var dto = Newtonsoft.Json.JsonConvert.DeserializeObject<ReferenciaTrabajoAgenteOrdenDto>(File.ReadAllText(ruta, System.Text.Encoding.UTF8));
                if (dto == null || dto.OrdenId != ordenId || dto.ClienteId != clienteId || (servicioId > 0 && dto.ServicioId != servicioId))
                    return null;
                return dto;
            }
            catch { return null; }
        }

        /// <summary>
        /// Intenta recuperar en segundo plano (sin bloquear la carga de UI y sin iniciar consultas nuevas al SRI)
        /// un trabajo de agente 66/67 previamente encolado tras un reciclaje de IIS.
        /// </summary>
        public static bool IntentarRecuperarTrabajoAgenteEnSegundoPlano(
            int ordenId,
            int servicioId,
            int clienteId,
            string ruc,
            IEnumerable<Tuple<int, int>> periodosOrden,
            int usuarioId = 0)
        {
            if (!EsModoAgenteHabilitado() || ordenId <= 0 || clienteId <= 0 || (servicioId != 66 && servicioId != 67))
                return false;
            if (string.IsNullOrWhiteSpace(ruc))
                return false;
            if (OrdenesActivas.ContainsKey(ordenId) || ObtenerEstadoConsulta(ordenId) != null)
                return false;

            string raizSitio = HostingEnvironment.MapPath("~/");
            if (string.IsNullOrWhiteSpace(raizSitio))
                return false;

            var periodosCopia = (periodosOrden ?? Enumerable.Empty<Tuple<int, int>>())
                .Where(p => p != null && p.Item1 > 0 && p.Item2 >= 1 && p.Item2 <= 12)
                .Distinct()
                .ToList();

            var refLocal = LeerReferenciaTrabajoAgente(raizSitio, ordenId, servicioId, clienteId);
            if (refLocal != null && refLocal.Sincronizado && periodosCopia.Count == 0)
                return false;

            var ventana = ConstruirVentanaConsultaSri(periodosCopia, DateTime.Today);
            string idempotencyFallback = ventana.Count > 0
                ? ConstruirIdempotencyKeyAgente(servicioId, ordenId, clienteId, ventana)
                : null;

            if (refLocal == null && string.IsNullOrWhiteSpace(idempotencyFallback))
                return false;

            if (!OrdenesEnRecuperacion.TryAdd(ordenId, 0))
                return false;

            string claveEstado = CachePrefix + ordenId;
            string rucTrim = ruc.Trim();
            HostingEnvironment.QueueBackgroundWorkItem(async ct =>
            {
                try
                {
                    using (var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(25)))
                    using (var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token))
                    {
                        await RecuperarYSincronizarTrabajoAgenteInternoAsync(
                            ordenId, servicioId, clienteId, rucTrim, raizSitio, linked.Token,
                            idempotencyFallback, apiBaseUrlOverride: null, apiKeyOverride: null,
                            actualizarEstadoCache: true, claveEstadoCache: claveEstado,
                            usuarioId: usuarioId, periodosOrden: periodosCopia).ConfigureAwait(false);
                    }
                }
                catch
                {
                    // Fallo silencioso y seguro: la pantalla sigue operando normalmente sin lanzar excepciones.
                }
                finally
                {
                    OrdenesEnRecuperacion.TryRemove(ordenId, out _);
                }
            });

            return true;
        }

        /// <summary>
        /// Recupera un trabajo encolado tras un reciclaje del App Pool de IIS (usando referencia local o IdempotencyKey en API)
        /// y sincroniza de forma idempotente los XML confirmados hacia App_Data/SriRecibidos/{RUC}/.
        /// Nunca crea un trabajo nuevo ni dispara una consulta al SRI.
        /// </summary>
        public static async Task<bool> RecuperarYSincronizarTrabajoAgenteAsync(
            int ordenId,
            int servicioId,
            int clienteId,
            string ruc,
            string raizSitio,
            CancellationToken cancelacion,
            string idempotencyKeyFallback = null,
            string apiBaseUrlOverride = null,
            string apiKeyOverride = null,
            int usuarioId = 0,
            List<Tuple<int, int>> periodosOrden = null)
        {
            if (ordenId <= 0 || clienteId <= 0 || (servicioId != 66 && servicioId != 67) || string.IsNullOrWhiteSpace(raizSitio))
                return false;
            if (!OrdenesEnRecuperacion.TryAdd(ordenId, 0))
                return false;
            try
            {
                return await RecuperarYSincronizarTrabajoAgenteInternoAsync(
                    ordenId, servicioId, clienteId, ruc, raizSitio, cancelacion,
                    idempotencyKeyFallback, apiBaseUrlOverride, apiKeyOverride,
                    actualizarEstadoCache: false, claveEstadoCache: null,
                    usuarioId: usuarioId, periodosOrden: periodosOrden).ConfigureAwait(false);
            }
            catch
            {
                return false;
            }
            finally
            {
                OrdenesEnRecuperacion.TryRemove(ordenId, out _);
            }
        }

        internal static EstadoConsultaSriIvaDto ImportarXmlSincronizadosParaOrden(
            int ordenId,
            int usuarioId,
            string ruc,
            IEnumerable<Tuple<int, int>> periodosOrden,
            string directorioCacheCliente,
            BuscarComprobanteExistenteDelegate buscarExistenteOverride = null,
            IncorporarComprobanteDelegate incorporarOverride = null,
            IEnumerable<ArrastreComprobanteDto> existentesInicialesOverride = null)
        {
            var resumen = new EstadoConsultaSriIvaDto
            {
                EnCurso = false,
                Exitoso = true,
                TipoResultado = TipoResultadoConsultaSriIva.Exito,
                AniosConsultados = new List<int>(),
                OrdenesEnConflicto = new List<int>(),
                PeriodosAfectados = new List<string>(),
                TrazabilidadClaves = new List<AuditoriaClaveAccesoSriIvaDto>()
            };

            var listaPeriodos = (periodosOrden ?? Enumerable.Empty<Tuple<int, int>>())
                .Where(p => p != null && p.Item1 > 0 && p.Item2 >= 1 && p.Item2 <= 12)
                .Distinct()
                .ToList();
            if (listaPeriodos.Count == 0 || ordenId <= 0 || string.IsNullOrWhiteSpace(ruc))
                return resumen;

            var clavesPeriodosPermitidos = new HashSet<string>(
                listaPeriodos.Select(p => string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", p.Item1, p.Item2)),
                StringComparer.OrdinalIgnoreCase);

            var anios = ConstruirVentanaConsultaSri(listaPeriodos, DateTime.Today)
                .Select(p => p.Item1)
                .Distinct()
                .OrderBy(a => a)
                .ToList();

            var extractor = new ArrastreIvaExtractorService();
            var repo = (buscarExistenteOverride == null || incorporarOverride == null || existentesInicialesOverride == null)
                ? new ArrastreIvaRepository()
                : null;
            var buscarFn = buscarExistenteOverride ?? repo.BuscarComprobanteExistente;
            var incorporarFn = incorporarOverride ?? repo.IncorporarComprobante;
            var existentes = existentesInicialesOverride ?? repo.ObtenerComprobantes(ordenId);

            var autorizacionesProcesadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var indicePorClave = ConstruirIndicePorClaveAcceso(existentes, ordenId);
            var periodosAfectados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var diagnosticos = new List<string>();

            foreach (int anio in anios)
            {
                resumen.AniosConsultados.Add(anio);
                var consolidados = ConsolidarConXmlLocalesContribuyente(
                    Enumerable.Empty<SriComprobante>(), ruc, anio, directorioCacheCliente);

                var lote = ProcesarLoteComprobantesEjercicio(
                    consolidados,
                    ordenId,
                    usuarioId,
                    ruc,
                    clavesPeriodosPermitidos,
                    autorizacionesProcesadas,
                    indicePorClave,
                    extractor,
                    buscarFn,
                    incorporarFn,
                    directorioCacheCliente,
                    diagnosticos: diagnosticos);

                foreach (var per in lote.PeriodosAfectados)
                    periodosAfectados.Add(per);
                resumen.TrazabilidadClaves.AddRange(lote.Trazabilidad);
                resumen.NuevosIncorporados += lote.Nuevos;
                resumen.ComplementadosDesdeXml += lote.Complementados;
                resumen.YaExistentesOmitidos += lote.YaExistentes;
                resumen.ConflictosOtraOrden += lote.ConflictosOtraOrden;
                foreach (var ordConf in lote.OrdenesEnConflicto)
                {
                    if (!resumen.OrdenesEnConflicto.Contains(ordConf))
                        resumen.OrdenesEnConflicto.Add(ordConf);
                }
                resumen.FueraDePeriodo += lote.FueraDePeriodo;
                resumen.SinRetencionIva += lote.SinIva;
                resumen.SinXml += lote.SinXml;
                resumen.Errores += lote.Errores;
            }

            resumen.PeriodosAfectados = periodosAfectados.OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
            resumen.RequiereRecarga = resumen.NuevosIncorporados > 0 || resumen.ComplementadosDesdeXml > 0;
            resumen.Exitoso = resumen.Errores == 0;
            if (resumen.Errores > 0)
                resumen.TipoResultado = TipoResultadoConsultaSriIva.Incompleto;
            else if (resumen.ConflictosOtraOrden > 0 && resumen.NuevosIncorporados == 0 && resumen.ComplementadosDesdeXml == 0)
                resumen.TipoResultado = TipoResultadoConsultaSriIva.ConflictoOtraOrden;
            return resumen;
        }

        private static async Task<bool> RecuperarYSincronizarTrabajoAgenteInternoAsync(
            int ordenId,
            int servicioId,
            int clienteId,
            string ruc,
            string raizSitio,
            CancellationToken cancelacion,
            string idempotencyKeyFallback,
            string apiBaseUrlOverride,
            string apiKeyOverride,
            bool actualizarEstadoCache,
            string claveEstadoCache,
            int usuarioId = 0,
            List<Tuple<int, int>> periodosOrden = null)
        {
            if (ordenId <= 0 || clienteId <= 0 || (servicioId != 66 && servicioId != 67) || string.IsNullOrWhiteSpace(raizSitio))
                return false;

            string rucLimpio = new string((ruc ?? string.Empty).Where(char.IsDigit).ToArray());
            if (rucLimpio.Length < 10)
                return false;

            var refLocal = LeerReferenciaTrabajoAgente(raizSitio, ordenId, servicioId, clienteId);
            if (refLocal != null && !string.IsNullOrWhiteSpace(refLocal.Ruc))
            {
                string rucRef = new string(refLocal.Ruc.Where(char.IsDigit).ToArray());
                if (rucRef.Length >= 10 && !string.Equals(rucRef.Substring(0, 10), rucLimpio.Substring(0, 10), StringComparison.Ordinal))
                    refLocal = null; // Referencia no corresponde al contribuyente actual
            }

            if (refLocal != null && refLocal.Sincronizado)
            {
                if (actualizarEstadoCache && periodosOrden != null && periodosOrden.Count > 0)
                {
                    string dirClienteYaSync = Path.Combine(raizSitio, "App_Data", "SriRecibidos", rucLimpio);
                    var impYaSync = ImportarXmlSincronizadosParaOrden(
                        ordenId, usuarioId > 0 ? usuarioId : 54, ruc, periodosOrden, dirClienteYaSync);
                    if (!string.IsNullOrWhiteSpace(claveEstadoCache) && impYaSync.RequiereRecarga)
                    {
                        impYaSync.TituloMensaje = "Retenciones importadas desde caché del agente SRI.";
                        impYaSync.Mensaje = string.Format(CultureInfo.InvariantCulture,
                            "Trabajo {0} recuperado. Incorporados: {1}, complementados: {2}, ya existentes: {3}, sin IVA: {4}, fuera de período: {5}, errores: {6}.",
                            refLocal.JobId, impYaSync.NuevosIncorporados, impYaSync.ComplementadosDesdeXml,
                            impYaSync.YaExistentesOmitidos, impYaSync.SinRetencionIva, impYaSync.FueraDePeriodo, impYaSync.Errores);
                        HttpRuntime.Cache.Insert(
                            claveEstadoCache,
                            impYaSync,
                            null,
                            DateTime.UtcNow.AddHours(2),
                            System.Web.Caching.Cache.NoSlidingExpiration);
                    }
                }
                return true;
            }

            SriAgentCrmJobStatusResultado estado = null;
            if (refLocal != null && !string.IsNullOrWhiteSpace(refLocal.JobId))
            {
                estado = await SriComprobantesApiClient.ConsultarEstadoTrabajoAgenteAsync(
                    refLocal.JobId, cancelacion, apiBaseUrlOverride, apiKeyOverride).ConfigureAwait(false);
            }
            else if (!string.IsNullOrWhiteSpace(idempotencyKeyFallback))
            {
                estado = await SriComprobantesApiClient.ConsultarEstadoTrabajoPorIdempotencyAsync(
                    idempotencyKeyFallback, cancelacion, apiBaseUrlOverride, apiKeyOverride).ConfigureAwait(false);
                if (estado != null && estado.Ok && !string.IsNullOrWhiteSpace(estado.JobId))
                {
                    refLocal = new ReferenciaTrabajoAgenteOrdenDto
                    {
                        JobId = estado.JobId,
                        ServicioId = servicioId,
                        OrdenId = ordenId,
                        ClienteId = clienteId,
                        Ruc = (ruc ?? string.Empty).Trim(),
                        IdempotencyKey = idempotencyKeyFallback,
                        FechaEncoladoUtc = DateTime.UtcNow,
                        Sincronizado = false
                    };
                    GuardarReferenciaTrabajoAgente(raizSitio, refLocal);
                }
            }

            if (estado == null || !estado.Ok)
                return false;

            if (string.Equals(estado.Estado, "PENDIENTE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(estado.Estado, "ASIGNADO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(estado.Estado, "EN_PROCESO", StringComparison.OrdinalIgnoreCase))
            {
                if (actualizarEstadoCache && !string.IsNullOrWhiteSpace(claveEstadoCache))
                {
                    HttpRuntime.Cache.Insert(
                        claveEstadoCache,
                        new EstadoConsultaSriIvaDto
                        {
                            EnCurso = true,
                            Exitoso = false,
                            RequiereRecarga = false,
                            TipoResultado = TipoResultadoConsultaSriIva.EnCurso,
                            TituloMensaje = "Consulta en progreso en agente Windows SRI…",
                            Mensaje = "Trabajo recuperado (" + estado.JobId + ", estado: " + estado.Estado + ")."
                        },
                        null,
                        DateTime.UtcNow.AddMinutes(30),
                        System.Web.Caching.Cache.NoSlidingExpiration);
                }
                return false;
            }

            bool esCompletado = string.Equals(estado.Estado, "COMPLETADO", StringComparison.OrdinalIgnoreCase);
            bool esFallidoConDocs = string.Equals(estado.Estado, "FALLIDO", StringComparison.OrdinalIgnoreCase)
                && estado.DocumentReferences != null
                && estado.DocumentReferences.Count > 0;

            if (!esCompletado && !esFallidoConDocs)
                return false;

            string carpetaAppData = Path.Combine(raizSitio, "App_Data", "SriRecibidos");
            var sync = await SriComprobantesApiClient.SincronizarDocumentosTrabajoAgenteAsync(
                estado.JobId, ruc, estado.DocumentReferences, carpetaAppData, cancelacion, apiBaseUrlOverride, apiKeyOverride).ConfigureAwait(false);

            // Solo marcar como sincronizado definitivo cuando el trabajo terminó COMPLETADO
            if (esCompletado && sync.ErroresDescarga == 0 && refLocal != null)
            {
                refLocal.Sincronizado = true;
                GuardarReferenciaTrabajoAgente(raizSitio, refLocal);
            }

            if (actualizarEstadoCache && !string.IsNullOrWhiteSpace(claveEstadoCache) && sync.ErroresDescarga == 0)
            {
                EstadoConsultaSriIvaDto estadoFinal;
                if (periodosOrden != null && periodosOrden.Count > 0)
                {
                    string dirCliente = Path.Combine(carpetaAppData, rucLimpio);
                    estadoFinal = ImportarXmlSincronizadosParaOrden(
                        ordenId, usuarioId > 0 ? usuarioId : 54, ruc, periodosOrden, dirCliente);
                    bool huboIncorporaciones = estadoFinal.NuevosIncorporados > 0
                        || estadoFinal.ComplementadosDesdeXml > 0
                        || sync.Sincronizados > 0;
                    estadoFinal.RequiereRecarga = estadoFinal.RequiereRecarga || huboIncorporaciones;
                    if (!esCompletado)
                    {
                        estadoFinal.Exitoso = false;
                        estadoFinal.TipoResultado = TipoResultadoConsultaSriIva.ErrorInesperado;
                        estadoFinal.TituloMensaje = "Consulta parcial: se importaron períodos completados con períodos pendientes.";
                        string detallePend = !string.IsNullOrWhiteSpace(estado.ErrorMessage)
                            ? estado.ErrorMessage
                            : "Quedaron períodos pendientes por completar.";
                        estadoFinal.Mensaje = string.Format(CultureInfo.InvariantCulture,
                            "Trabajo parcial {0} recuperado. XML sincronizados: {1} (ya existentes: {2}). Incorporados: {3}, complementados: {4}, ya en orden: {5}, sin IVA: {6}, fuera de período: {7}, errores: {8}. Detalle pendiente: {9}",
                            estado.JobId, sync.Sincronizados, sync.DuplicadosOmitidos,
                            estadoFinal.NuevosIncorporados, estadoFinal.ComplementadosDesdeXml,
                            estadoFinal.YaExistentesOmitidos, estadoFinal.SinRetencionIva,
                            estadoFinal.FueraDePeriodo, estadoFinal.Errores, detallePend);
                    }
                    else
                    {
                        estadoFinal.TituloMensaje = estadoFinal.Errores > 0
                            ? "Retenciones sincronizadas con observaciones."
                            : "Retenciones sincronizadas e importadas correctamente.";
                        estadoFinal.Mensaje = string.Format(CultureInfo.InvariantCulture,
                            "Trabajo {0} recuperado. XML sincronizados: {1} (ya existentes: {2}). Incorporados: {3}, complementados: {4}, ya en orden: {5}, sin IVA: {6}, fuera de período: {7}, errores: {8}.",
                            estado.JobId, sync.Sincronizados, sync.DuplicadosOmitidos,
                            estadoFinal.NuevosIncorporados, estadoFinal.ComplementadosDesdeXml,
                            estadoFinal.YaExistentesOmitidos, estadoFinal.SinRetencionIva,
                            estadoFinal.FueraDePeriodo, estadoFinal.Errores);
                    }
                }
                else
                {
                    estadoFinal = new EstadoConsultaSriIvaDto
                    {
                        EnCurso = false,
                        Exitoso = esCompletado,
                        RequiereRecarga = sync.Sincronizados > 0,
                        TipoResultado = esCompletado ? TipoResultadoConsultaSriIva.Exito : TipoResultadoConsultaSriIva.ErrorInesperado,
                        TituloMensaje = esCompletado
                            ? "Retenciones sincronizadas desde el agente SRI."
                            : "Consulta parcial: retenciones sincronizadas con períodos pendientes.",
                        Mensaje = string.Format(CultureInfo.InvariantCulture,
                            "Trabajo {0} recuperado. XML sincronizados: {1}, ya existentes: {2}.",
                            estado.JobId, sync.Sincronizados, sync.DuplicadosOmitidos)
                    };
                }

                HttpRuntime.Cache.Insert(
                    claveEstadoCache,
                    estadoFinal,
                    null,
                    DateTime.UtcNow.AddHours(2),
                    System.Web.Caching.Cache.NoSlidingExpiration);
            }

            return sync.ErroresDescarga == 0;
        }

        private static async Task EjecutarConsultaModoAgenteAsync(
            int servicioId,
            int ordenId,
            int clienteId,
            string ruc,
            int usuarioId,
            List<Tuple<int, int>> periodosOrden,
            SriConsultaPeticion peticion,
            string raizSitio,
            string claveEstado,
            CancellationToken cancelacion)
        {
            try
            {
                var ventana = ConstruirVentanaConsultaSri(periodosOrden, DateTime.Today);
                string idempotencyKey = ConstruirIdempotencyKeyAgente(servicioId, ordenId, clienteId, ventana);
                var enq = await SriComprobantesApiClient.EncolarTrabajoAgente66O67Async(
                    servicioId, ordenId, clienteId, usuarioId, peticion, ventana, cancelacion, idempotencyKey).ConfigureAwait(false);

                if (!enq.Aceptado || string.IsNullOrWhiteSpace(enq.JobId))
                {
                    GuardarEstadoFinalAgente(claveEstado, false, TipoResultadoConsultaSriIva.ErrorInesperado,
                        "No se pudo encolar la consulta en el agente SRI.", enq.Mensaje);
                    return;
                }

                // Persistir referencia liviana durable (sin contraseñas) para sobrevivir a reciclajes de IIS
                var refTrabajo = new ReferenciaTrabajoAgenteOrdenDto
                {
                    JobId = enq.JobId,
                    ServicioId = servicioId,
                    OrdenId = ordenId,
                    ClienteId = clienteId,
                    Ruc = ruc,
                    IdempotencyKey = idempotencyKey,
                    FechaEncoladoUtc = DateTime.UtcNow,
                    Sincronizado = false
                };
                GuardarReferenciaTrabajoAgente(raizSitio, refTrabajo);

                HttpRuntime.Cache.Insert(
                    claveEstado,
                    new EstadoConsultaSriIvaDto
                    {
                        EnCurso = true,
                        Exitoso = false,
                        RequiereRecarga = false,
                        TipoResultado = TipoResultadoConsultaSriIva.EnCurso,
                        TituloMensaje = "Consulta encolada para el agente Windows SRI…",
                        Mensaje = "Esperando ejecución del agente autorizado (Job " + enq.JobId + ")."
                    },
                    null,
                    DateTime.UtcNow.AddHours(2),
                    System.Web.Caching.Cache.NoSlidingExpiration);

                DateTime limite = DateTime.UtcNow.AddMinutes(15);
                SriAgentCrmJobStatusResultado ultimoEstado = null;
                while (DateTime.UtcNow < limite && !cancelacion.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromSeconds(4), cancelacion).ConfigureAwait(false);
                    ultimoEstado = await SriComprobantesApiClient.ConsultarEstadoTrabajoAgenteAsync(enq.JobId, cancelacion).ConfigureAwait(false);
                    if (!ultimoEstado.Ok) continue;

                    if (string.Equals(ultimoEstado.Estado, "COMPLETADO", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(ultimoEstado.Estado, "FALLIDO", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(ultimoEstado.Estado, "EXPIRADO", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(ultimoEstado.Estado, "CANCELADO", StringComparison.OrdinalIgnoreCase))
                    {
                        break;
                    }
                }

                bool esCompletado = ultimoEstado != null && string.Equals(ultimoEstado.Estado, "COMPLETADO", StringComparison.OrdinalIgnoreCase);
                bool esFallidoConDocs = ultimoEstado != null
                    && string.Equals(ultimoEstado.Estado, "FALLIDO", StringComparison.OrdinalIgnoreCase)
                    && ultimoEstado.DocumentReferences != null
                    && ultimoEstado.DocumentReferences.Count > 0;

                if (!esCompletado && !esFallidoConDocs)
                {
                    string detalle = ultimoEstado != null && !string.IsNullOrWhiteSpace(ultimoEstado.ErrorMessage)
                        ? ultimoEstado.ErrorMessage
                        : "El agente no completó la consulta dentro del tiempo esperado.";
                    GuardarEstadoFinalAgente(claveEstado, false, TipoResultadoConsultaSriIva.ErrorInesperado,
                        "La consulta en modo agente no se completó.", detalle);
                    return;
                }

                string carpetaAppData = Path.Combine(raizSitio, "App_Data", "SriRecibidos");
                var sync = await SriComprobantesApiClient.SincronizarDocumentosTrabajoAgenteAsync(
                    enq.JobId, ruc, ultimoEstado.DocumentReferences, carpetaAppData, cancelacion).ConfigureAwait(false);

                // Solo marcar sincronizado definitivo si el trabajo completó 100%
                if (esCompletado && sync.ErroresDescarga == 0)
                {
                    refTrabajo.Sincronizado = true;
                    GuardarReferenciaTrabajoAgente(raizSitio, refTrabajo);
                }

                string rucLimpio = new string((ruc ?? string.Empty).Where(char.IsDigit).ToArray());
                string dirCliente = Path.Combine(carpetaAppData, rucLimpio);
                var imp = ImportarXmlSincronizadosParaOrden(ordenId, usuarioId, ruc, periodosOrden, dirCliente);
                if (!esCompletado)
                {
                    imp.Exitoso = false;
                    imp.TipoResultado = TipoResultadoConsultaSriIva.ErrorInesperado;
                    imp.RequiereRecarga = imp.NuevosIncorporados > 0 || imp.ComplementadosDesdeXml > 0 || sync.Sincronizados > 0;
                    imp.TituloMensaje = "Consulta parcial: se importaron períodos completados con períodos pendientes.";
                    string detallePend = !string.IsNullOrWhiteSpace(ultimoEstado.ErrorMessage)
                        ? ultimoEstado.ErrorMessage
                        : "Quedaron períodos pendientes por completar.";
                    imp.Mensaje = string.Format(CultureInfo.InvariantCulture,
                        "Agente SRI completó parcialmente ({0} XML nuevo(s), {1} ya existente(s), {2} rechazado(s)). Incorporados: {3}, complementados: {4}, ya en orden: {5}, sin IVA: {6}, fuera de período: {7}, errores: {8}. Pendiente: {9}",
                        sync.Sincronizados, sync.DuplicadosOmitidos, sync.Rechazados,
                        imp.NuevosIncorporados, imp.ComplementadosDesdeXml, imp.YaExistentesOmitidos,
                        imp.SinRetencionIva, imp.FueraDePeriodo, imp.Errores, detallePend);
                }
                else
                {
                    imp.Exitoso = sync.ErroresDescarga == 0 && imp.Errores == 0;
                    imp.RequiereRecarga = true;
                    imp.TituloMensaje = imp.Exitoso
                        ? "Retenciones sincronizadas e importadas correctamente."
                        : "Retenciones sincronizadas con observaciones.";
                    imp.Mensaje = string.Format(CultureInfo.InvariantCulture,
                        "Agente SRI completó el trabajo ({0} XML nuevo(s), {1} ya existente(s), {2} rechazado(s)). Incorporados: {3}, complementados: {4}, ya en orden: {5}, sin IVA: {6}, fuera de período: {7}, errores: {8}.",
                        sync.Sincronizados, sync.DuplicadosOmitidos, sync.Rechazados,
                        imp.NuevosIncorporados, imp.ComplementadosDesdeXml, imp.YaExistentesOmitidos,
                        imp.SinRetencionIva, imp.FueraDePeriodo, imp.Errores);
                }

                HttpRuntime.Cache.Insert(
                    claveEstado,
                    imp,
                    null,
                    DateTime.UtcNow.AddHours(2),
                    System.Web.Caching.Cache.NoSlidingExpiration);
            }
            catch (Exception ex)
            {
                GuardarEstadoFinalAgente(claveEstado, false, TipoResultadoConsultaSriIva.ErrorInesperado,
                    "Error en consulta modo agente.", ex.Message);
            }
            finally
            {
                OrdenesActivas.TryRemove(ordenId, out _);
            }
        }

        private static void GuardarEstadoFinalAgente(
            string claveEstado,
            bool exitoso,
            TipoResultadoConsultaSriIva tipo,
            string titulo,
            string mensaje,
            bool requiereRecarga = false)
        {
            HttpRuntime.Cache.Insert(
                claveEstado,
                new EstadoConsultaSriIvaDto
                {
                    EnCurso = false,
                    Exitoso = exitoso,
                    RequiereRecarga = requiereRecarga,
                    TipoResultado = tipo,
                    TituloMensaje = titulo,
                    Mensaje = mensaje
                },
                null,
                DateTime.UtcNow.AddHours(2),
                System.Web.Caching.Cache.NoSlidingExpiration);
        }

        private static List<Uri> ObtenerEndpointsCandidatos()
        {
            var lista = new List<Uri>();
            Uri principal = SriComprobantesApiClient.ObtenerApiRetenciones();
            lista.Add(principal);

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

        internal static List<Tuple<int, int>> ConstruirVentanaConsultaSri(
            IEnumerable<Tuple<int, int>> periodosOrden,
            DateTime hoy)
        {
            var baseOrden = (periodosOrden ?? Enumerable.Empty<Tuple<int, int>>())
                .Where(p => p != null && p.Item1 > 0 && p.Item2 >= 1 && p.Item2 <= 12)
                .Distinct()
                .OrderBy(p => p.Item1)
                .ThenBy(p => p.Item2)
                .ToList();

            var ventana = new HashSet<Tuple<int, int>>(baseOrden);

            // Incluir hasta +1 mes posterior al último período de la orden (si ya transcurrió),
            // para capturar retenciones emitidas dentro de los primeros 5 días del mes siguiente (Art. 50 LRTI)
            // cuyo <periodoFiscal> pertenece al último mes de la orden.
            if (baseOrden.Count > 0)
            {
                var ultimo = baseOrden.Last();
                DateTime mesSiguiente = new DateTime(ultimo.Item1, ultimo.Item2, 1).AddMonths(1);
                if (mesSiguiente.Year < hoy.Year || (mesSiguiente.Year == hoy.Year && mesSiguiente.Month <= hoy.Month))
                    ventana.Add(Tuple.Create(mesSiguiente.Year, mesSiguiente.Month));
            }

            return ventana
                .Where(p => p.Item1 < hoy.Year || (p.Item1 == hoy.Year && p.Item2 <= hoy.Month))
                .OrderBy(p => p.Item1)
                .ThenBy(p => p.Item2)
                .ToList();
        }

        private static async Task<SriApiConsultaDiaResultado> ConsultarConEndpointsAsync(
            List<Uri> endpoints,
            SriConsultaPeticion peticion,
            int anio,
            List<int> mesesSolicitados,
            int maxMesFallbackEjercicio,
            CancellationToken cancelacion,
            List<string> diagnosticosConexion)
        {
            HttpRequestException ultimoErrorHttp = null;
            string rangoMesesTxt = string.Join(",", mesesSolicitados.Select(m => m.ToString("00", CultureInfo.InvariantCulture)));
            bool empiezaDespuesDeEnero = mesesSolicitados.Count > 0 && mesesSolicitados[0] > 1;

            foreach (var api in endpoints)
            {
                for (int intento = 1; intento <= 2; intento++)
                {
                    cancelacion.ThrowIfCancellationRequested();
                    try
                    {
                        var respuesta = await SriComprobantesApiClient
                            .ConsultarRetencionesPorMesesAsync(api, peticion, anio, mesesSolicitados, cancelacion)
                            .ConfigureAwait(false);

                        if (respuesta.EsErrorCredenciales || respuesta.RequiereVerificacionManual || respuesta.EsSesionExpirada || respuesta.EsBloqueoTemporal)
                            return respuesta;

                        bool descargaTruncada = respuesta.TotalReportadoSri.HasValue
                            && respuesta.TotalRecibidosLista < respuesta.TotalReportadoSri.Value;

                        // Si el subconjunto de meses no inicia en enero (ej. Ago-Dic 2025 -> Mes=8) y el servicio externo
                        // devolvió 0 comprobantes, truncado o estado no exitoso, ejecutar rescate automático con el contrato
                        // completo del ejercicio (Mes=1, Periodos=1..maxMes) para garantizar 0% pérdida de comprobantes.
                        if ((empiezaDespuesDeEnero && (respuesta.Comprobantes == null || respuesta.Comprobantes.Count == 0))
                            || descargaTruncada
                            || (!respuesta.Exitoso && !respuesta.ServicioNoDisponible))
                        {
                            diagnosticosConexion.Add(string.Format(
                                CultureInfo.InvariantCulture,
                                "Rescate de cobertura completa en {0} (ejercicio {1}, meses 1..{2}) tras respuesta parcial/vacía en [{3}].",
                                api.AbsoluteUri, anio, maxMesFallbackEjercicio, rangoMesesTxt));

                            await Task.Delay(1000, cancelacion).ConfigureAwait(false);
                            var rescate = await SriComprobantesApiClient
                                .ConsultarRetencionesPorEjercicioAsync(api, peticion, anio, maxMesFallbackEjercicio, cancelacion)
                                .ConfigureAwait(false);

                            if (rescate.EsErrorCredenciales || rescate.EsSesionExpirada || rescate.EsBloqueoTemporal)
                                return rescate;

                            // Combinar sin duplicar comprobantes de ambas respuestas
                            if (respuesta.Comprobantes != null && respuesta.Comprobantes.Count > 0 && rescate.Comprobantes != null)
                            {
                                var clavesRescate = new HashSet<string>(
                                    rescate.Comprobantes
                                        .Where(x => x != null && !string.IsNullOrWhiteSpace(x.NumeroAutorizacion))
                                        .Select(x => x.NumeroAutorizacion.Trim()),
                                    StringComparer.OrdinalIgnoreCase);

                                foreach (var cPrev in respuesta.Comprobantes)
                                {
                                    if (cPrev != null && !string.IsNullOrWhiteSpace(cPrev.NumeroAutorizacion)
                                        && clavesRescate.Add(cPrev.NumeroAutorizacion.Trim()))
                                    {
                                        rescate.Comprobantes.Add(cPrev);
                                    }
                                }
                            }

                            if (rescate.RequiereVerificacionManual)
                                return rescate;

                            if (rescate.Exitoso || (rescate.Comprobantes != null && rescate.Comprobantes.Count > (respuesta.Comprobantes != null ? respuesta.Comprobantes.Count : 0)))
                                return rescate;
                        }

                        if (!respuesta.Exitoso && respuesta.ServicioNoDisponible && intento == 1)
                        {
                            diagnosticosConexion.Add(string.Format(
                                CultureInfo.InvariantCulture,
                                "Reintentando {0} (ejercicio {1}, meses [{2}]) tras HTTP {3}.",
                                api.AbsoluteUri, anio, rangoMesesTxt, respuesta.CodigoEstadoHttp));
                            await Task.Delay(1500, cancelacion).ConfigureAwait(false);
                            continue;
                        }

                        return respuesta;
                    }
                    catch (HttpRequestException exHttp)
                    {
                        ultimoErrorHttp = exHttp;
                        string detalle = ObtenerMensajeExcepcionSeguro(exHttp);
                        diagnosticosConexion.Add(string.Format(
                            CultureInfo.InvariantCulture,
                            "Endpoint {0} (ejercicio {1}, meses [{2}], intento {3}): [{4}] {5}",
                            api.AbsoluteUri,
                            anio,
                            rangoMesesTxt,
                            intento,
                            exHttp.GetType().Name,
                            detalle));

                        if (intento == 1 && endpoints.Count == 1)
                        {
                            await Task.Delay(1200, cancelacion).ConfigureAwait(false);
                            continue;
                        }
                        break;
                    }
                }
            }

            throw ultimoErrorHttp ?? new HttpRequestException("No hay endpoints SRI configurados.");
        }

        internal static bool EsComprobanteYaRevisadoOAprobado(ArrastreComprobanteDto existente)
        {
            if (existente == null) return false;
            return existente.EsAprobado
                || string.Equals(existente.EstadoAuditoria, EstadoAprobacionComprobante.Aprobado, StringComparison.OrdinalIgnoreCase)
                || string.Equals(existente.EstadoAuditoria, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(existente.EstadoConciliacion, EstadoConciliacionComprobante.PendienteRevision, StringComparison.OrdinalIgnoreCase);
        }

        internal static Dictionary<string, ArrastreComprobanteDto> ConstruirIndicePorClaveAcceso(
            IEnumerable<ArrastreComprobanteDto> comprobantesExistentes,
            int ordenId)
        {
            var mapa = new Dictionary<string, ArrastreComprobanteDto>(StringComparer.OrdinalIgnoreCase);
            if (comprobantesExistentes == null) return mapa;

            foreach (var c in comprobantesExistentes)
            {
                if (c == null || c.OrdenId != ordenId) continue;
                string clave = (c.ClaveAccesoSRI ?? string.Empty).Trim();
                if (clave.Length == 49 && !mapa.ContainsKey(clave))
                    mapa[clave] = c;
            }
            return mapa;
        }

        internal static List<SriComprobante> ConsolidarConXmlLocalesContribuyente(
            IEnumerable<SriComprobante> comprobantesApi,
            string rucContribuyente,
            int anioEjercicio,
            params string[] directoriosCacheAdicionales)
        {
            var resultado = new List<SriComprobante>();
            var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var c in comprobantesApi ?? Enumerable.Empty<SriComprobante>())
            {
                if (c == null) continue;
                string aut = (c.NumeroAutorizacion ?? string.Empty).Trim();
                if (!string.IsNullOrEmpty(aut))
                    vistos.Add(aut);
                resultado.Add(c);
            }

            var carpetas = new List<string>();
            if (!string.IsNullOrWhiteSpace(rucContribuyente))
            {
                carpetas.Add(SriComprobantesXmlCache.ObtenerDirectorioTrabajo(rucContribuyente));
                string digitos = new string(rucContribuyente.Where(char.IsDigit).ToArray());
                if (digitos.Length == 13 && digitos.EndsWith("001", StringComparison.Ordinal))
                    carpetas.Add(SriComprobantesXmlCache.ObtenerDirectorioTrabajo(digitos.Substring(0, 10)));
            }
            if (directoriosCacheAdicionales != null)
            {
                foreach (var dirAd in directoriosCacheAdicionales)
                {
                    if (!string.IsNullOrWhiteSpace(dirAd))
                        carpetas.Add(dirAd);
                }
            }

            string anioTxt = anioEjercicio.ToString("0000", CultureInfo.InvariantCulture);
            foreach (string dir in carpetas.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                    continue;

                string[] archivos;
                try { archivos = Directory.GetFiles(dir, "*.xml"); }
                catch { continue; }

                foreach (string xmlPath in archivos)
                {
                    string nombre = Path.GetFileNameWithoutExtension(xmlPath) ?? string.Empty;
                    if (nombre.Length != 49 || nombre.Any(ch => ch < '0' || ch > '9'))
                        continue;

                    // En la clave de acceso SRI (ddMMyyyyTT...), los dígitos 4..7 son el año de emisión
                    // y los dígitos 8..9 son el tipo de comprobante (07 = Comprobante de Retención).
                    if (nombre.Substring(8, 2) != "07")
                        continue;

                    string anioClave = nombre.Substring(4, 4);
                    // Permitir XMLs emitidos en el ejercicio consultado o en enero del año siguiente
                    // (por si su <periodoFiscal> corresponde a diciembre del ejercicio consultado).
                    bool candidatoAnio = string.Equals(anioClave, anioTxt, StringComparison.Ordinal)
                        || (string.Equals(anioClave, (anioEjercicio + 1).ToString("0000", CultureInfo.InvariantCulture))
                            && nombre.Substring(2, 2) == "01");

                    if (!candidatoAnio || !vistos.Add(nombre))
                        continue;

                    resultado.Add(new SriComprobante
                    {
                        NumeroAutorizacion = nombre,
                        XmlLink = new Uri(Path.GetFullPath(xmlPath)).AbsoluteUri
                    });
                }
            }

            return resultado;
        }

        private static bool ExtraerMetadatosSujetoYPeriodoXml(
            string xmlContent,
            out string identificacionSujeto,
            out string periodoFiscalRaw,
            out string fechaEmisionRaw)
        {
            identificacionSujeto = string.Empty;
            periodoFiscalRaw = string.Empty;
            fechaEmisionRaw = string.Empty;

            try
            {
                XDocument doc = XmlLecturaSegura.CargarXDocumentSeguro(xmlContent);
                XElement root = doc.Root;
                if (root == null) return false;

                XElement compNodo = string.Equals(root.Name.LocalName, "comprobanteRetencion", StringComparison.OrdinalIgnoreCase)
                    ? root
                    : null;

                if (compNodo == null)
                {
                    var compElem = root.Descendants().FirstOrDefault(e => string.Equals(e.Name.LocalName, "comprobante", StringComparison.OrdinalIgnoreCase));
                    if (compElem != null && !string.IsNullOrWhiteSpace(compElem.Value))
                    {
                        string inner = compElem.Value.Trim();
                        if (inner.StartsWith("&lt;", StringComparison.OrdinalIgnoreCase))
                            inner = HttpUtility.HtmlDecode(inner);
                        if (inner.StartsWith("<", StringComparison.Ordinal))
                        {
                            XDocument innerDoc = XmlLecturaSegura.CargarXDocumentSeguro(inner);
                            if (innerDoc.Root != null && string.Equals(innerDoc.Root.Name.LocalName, "comprobanteRetencion", StringComparison.OrdinalIgnoreCase))
                                compNodo = innerDoc.Root;
                        }
                    }
                    if (compNodo == null)
                        compNodo = root.Descendants().FirstOrDefault(e => string.Equals(e.Name.LocalName, "comprobanteRetencion", StringComparison.OrdinalIgnoreCase));
                }

                if (compNodo == null) return false;
                var infoComp = compNodo.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "infoCompRetencion", StringComparison.OrdinalIgnoreCase));
                if (infoComp == null) return false;

                var elSujeto = infoComp.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "identificacionSujetoRetenido", StringComparison.OrdinalIgnoreCase));
                var elPer = infoComp.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "periodoFiscal", StringComparison.OrdinalIgnoreCase));
                var elFec = infoComp.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "fechaEmision", StringComparison.OrdinalIgnoreCase));

                identificacionSujeto = elSujeto != null ? (elSujeto.Value ?? string.Empty).Trim() : string.Empty;
                periodoFiscalRaw = elPer != null ? (elPer.Value ?? string.Empty).Trim() : string.Empty;
                fechaEmisionRaw = elFec != null ? (elFec.Value ?? string.Empty).Trim() : string.Empty;
                return true;
            }
            catch
            {
                return false;
            }
        }

        internal static ResultadoLoteEjercicioIvaDto ProcesarLoteComprobantesEjercicio(
            IEnumerable<SriComprobante> comprobantesSri,
            int ordenId,
            int usuarioId,
            string rucContribuyente,
            HashSet<string> clavesPeriodosPermitidos,
            HashSet<string> autorizacionesProcesadas,
            Dictionary<string, ArrastreComprobanteDto> indiceExistentesPorClave,
            ArrastreIvaExtractorService extractor,
            BuscarComprobanteExistenteDelegate buscarExistenteFn,
            IncorporarComprobanteDelegate incorporarFn,
            string directorioCache,
            List<string> diagnosticos,
            Action<int, int> reportarAvance = null)
        {
            var lote = new ResultadoLoteEjercicioIvaDto();
            var lista = (comprobantesSri ?? Enumerable.Empty<SriComprobante>()).ToList();
            int totalLista = lista.Count;
            int idx = 0;

            foreach (var compSri in lista)
            {
                idx++;
                if (reportarAvance != null && (idx == 1 || idx % 25 == 0 || idx == totalLista))
                    reportarAvance(idx, totalLista);

                string autorizacion = (compSri != null ? compSri.NumeroAutorizacion : string.Empty)?.Trim() ?? string.Empty;
                if (string.IsNullOrEmpty(autorizacion) || autorizacion.Length != 49 || autorizacion.Any(c => c < '0' || c > '9')
                    || !Uri.TryCreate(compSri.XmlLink, UriKind.Absolute, out Uri referencia) || !referencia.IsFile || referencia.IsUnc
                    || !string.Equals(Path.GetFileName(referencia.LocalPath), autorizacion + ".xml", StringComparison.OrdinalIgnoreCase))
                {
                    lote.SinXml++;
                    lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                    {
                        ClaveAcceso = autorizacion,
                        EstadoDescarga = "SIN_XML",
                        EstadoProcesamiento = "NO_PROCESADO",
                        EstadoPersistencia = "PENDIENTE_DESCARGA",
                        MotivoExclusion = "Referencia XML ausente o inválida."
                    });
                    continue;
                }

                if (!autorizacionesProcesadas.Add(autorizacion))
                    continue;

                string archivo = referencia.LocalPath;
                var infoArchivo = new FileInfo(archivo);
                if (!infoArchivo.Exists || infoArchivo.Length <= 0)
                {
                    lote.SinXml++;
                    lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                    {
                        ClaveAcceso = autorizacion,
                        EstadoDescarga = "ARCHIVO_NO_DISPONIBLE",
                        EstadoProcesamiento = "NO_PROCESADO",
                        EstadoPersistencia = "PENDIENTE_DESCARGA",
                        MotivoExclusion = "El archivo XML no existe en disco o está vacío."
                    });
                    continue;
                }

                try
                {
                    // Siempre respaldar en App_Data/SriRecibidos/{RUC} cualquier XML válido de 49 dígitos accesible
                    AsegurarCopiaCacheXml(archivo, directorioCache, autorizacion);

                    // Cortocircuito seguro O(1) únicamente si el comprobante YA está activo en esta misma orden
                    // con respaldo XML (ExisteEnXml = true) o ya fue revisado/aprobado por el asesor.
                    ArrastreComprobanteDto precargado;
                    if (indiceExistentesPorClave != null
                        && indiceExistentesPorClave.TryGetValue(autorizacion, out precargado)
                        && precargado != null
                        && precargado.OrdenId == ordenId
                        && (precargado.ExisteEnXml || EsComprobanteYaRevisadoOAprobado(precargado)))
                    {
                        string clavePerPrecargado = string.Format(
                            CultureInfo.InvariantCulture, "{0:0000}-{1:00}", precargado.PeriodoFiscalAnio, precargado.PeriodoFiscalMes);

                        if (clavesPeriodosPermitidos.Contains(clavePerPrecargado))
                        {
                            lote.YaExistentes++;
                            lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                            {
                                ClaveAcceso = autorizacion,
                                FechaEmision = precargado.FechaEmisionRetencion > DateTime.MinValue ? precargado.FechaEmisionRetencion.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "",
                                PeriodoFiscalXml = string.Format(CultureInfo.InvariantCulture, "{0:00}/{1:0000}", precargado.PeriodoFiscalMes, precargado.PeriodoFiscalAnio),
                                AnioAsignado = precargado.PeriodoFiscalAnio,
                                MesAsignado = precargado.PeriodoFiscalMes,
                                EstadoDescarga = "DESCARGADO",
                                EstadoProcesamiento = "IVA_VALIDO",
                                EstadoPersistencia = "YA_EXISTENTE_EN_ORDEN"
                            });
                        }
                        else
                        {
                            lote.FueraDePeriodo++;
                            lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                            {
                                ClaveAcceso = autorizacion,
                                AnioAsignado = precargado.PeriodoFiscalAnio,
                                MesAsignado = precargado.PeriodoFiscalMes,
                                EstadoDescarga = "DESCARGADO",
                                EstadoProcesamiento = "FUERA_DE_PERIODO",
                                EstadoPersistencia = "EXCLUIDO",
                                MotivoExclusion = "Período " + clavePerPrecargado + " fuera de la orden."
                            });
                        }
                        continue;
                    }

                    string xmlContent = File.ReadAllText(archivo);

                    // Verificar que el XML pertenezca al contribuyente de la orden
                    string idSujetoXml, perFiscalRaw, fechaEmiRaw;
                    if (ExtraerMetadatosSujetoYPeriodoXml(xmlContent, out idSujetoXml, out perFiscalRaw, out fechaEmiRaw)
                        && !string.IsNullOrWhiteSpace(rucContribuyente)
                        && !string.IsNullOrWhiteSpace(idSujetoXml)
                        && !IdentificacionCorrespondeContribuyente(idSujetoXml, rucContribuyente))
                    {
                        lote.Errores++;
                        lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                        {
                            ClaveAcceso = autorizacion,
                            FechaEmision = fechaEmiRaw,
                            PeriodoFiscalXml = perFiscalRaw,
                            EstadoDescarga = "DESCARGADO",
                            EstadoProcesamiento = "RUC_SUJETO_NO_COINCIDE",
                            EstadoPersistencia = "EXCLUIDO",
                            MotivoExclusion = "El sujeto retenido del XML (" + idSujetoXml + ") no corresponde al contribuyente."
                        });
                        continue;
                    }

                    string msgExtraccion, versionEsquema;
                    bool esIncompleto;
                    var extraidos = extractor.ExtraerDesdeXmlInterno(
                        xmlContent, ordenId, null, usuarioId, out msgExtraccion, out versionEsquema, out esIncompleto);

                    if (esIncompleto)
                    {
                        lote.Errores++;
                        if (diagnosticos != null)
                            diagnosticos.Add(string.Format(CultureInfo.InvariantCulture, "XML incompleto {0}: {1}", autorizacion, msgExtraccion ?? "Datos obligatorios faltantes"));
                        lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                        {
                            ClaveAcceso = autorizacion,
                            FechaEmision = fechaEmiRaw,
                            PeriodoFiscalXml = perFiscalRaw,
                            EstadoDescarga = "DESCARGADO",
                            EstadoProcesamiento = "XML_INCOMPLETO",
                            EstadoPersistencia = "NO_PERSISTIDO",
                            MotivoExclusion = msgExtraccion
                        });
                        continue;
                    }

                    if (extraidos == null || extraidos.Count == 0)
                    {
                        lote.SinIva++;
                        lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                        {
                            ClaveAcceso = autorizacion,
                            FechaEmision = fechaEmiRaw,
                            PeriodoFiscalXml = perFiscalRaw,
                            EstadoDescarga = "DESCARGADO",
                            EstadoProcesamiento = "SIN_RETENCION_IVA",
                            EstadoPersistencia = "EXCLUIDO",
                            MotivoExclusion = msgExtraccion ?? "Solo contiene Impuesto a la Renta u otros conceptos."
                        });
                        continue;
                    }

                    foreach (var comp in extraidos)
                    {
                        if (comp.FechaEmisionRetencion <= DateTime.MinValue)
                        {
                            lote.Errores++;
                            lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                            {
                                ClaveAcceso = autorizacion,
                                PeriodoFiscalXml = perFiscalRaw,
                                EstadoDescarga = "DESCARGADO",
                                EstadoProcesamiento = "FECHA_EMISION_INVALIDA",
                                EstadoPersistencia = "NO_PERSISTIDO",
                                MotivoExclusion = "Fecha de emisión inválida."
                            });
                            continue;
                        }

                        // Respetar estrictamente <periodoFiscal> cuando el XML lo informa de manera válida.
                        // Solo si el XML NO tenía <periodoFiscal> válido (EstadoConciliacion == PeriodoPorVerificar),
                        // se utiliza el año y mes de FechaEmisionRetencion.
                        bool tienePeriodoFiscalExplicito = !string.Equals(
                            comp.EstadoConciliacion,
                            EstadoConciliacionComprobante.PeriodoPorVerificar,
                            StringComparison.OrdinalIgnoreCase)
                            && comp.PeriodoFiscalAnio > 0
                            && comp.PeriodoFiscalMes >= 1
                            && comp.PeriodoFiscalMes <= 12;

                        if (!tienePeriodoFiscalExplicito)
                        {
                            comp.PeriodoFiscalAnio = comp.FechaEmisionRetencion.Year;
                            comp.PeriodoFiscalMes = comp.FechaEmisionRetencion.Month;
                        }

                        string clavePeriodoObjetivo = string.Format(
                            CultureInfo.InvariantCulture, "{0:0000}-{1:00}", comp.PeriodoFiscalAnio, comp.PeriodoFiscalMes);

                        if (!clavesPeriodosPermitidos.Contains(clavePeriodoObjetivo))
                        {
                            lote.FueraDePeriodo++;
                            lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                            {
                                ClaveAcceso = comp.ClaveAccesoSRI ?? autorizacion,
                                FechaEmision = comp.FechaEmisionRetencion.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                                PeriodoFiscalXml = perFiscalRaw,
                                AnioAsignado = comp.PeriodoFiscalAnio,
                                MesAsignado = comp.PeriodoFiscalMes,
                                EstadoDescarga = "DESCARGADO",
                                EstadoProcesamiento = "FUERA_DE_PERIODO",
                                EstadoPersistencia = "EXCLUIDO",
                                MotivoExclusion = "Período fiscal " + clavePeriodoObjetivo + " no pertenece a los períodos vigentes de la orden."
                            });
                            continue;
                        }

                        ArrastreComprobanteDto existente = null;
                        if (indiceExistentesPorClave != null && !string.IsNullOrEmpty(comp.ClaveAccesoSRI))
                            indiceExistentesPorClave.TryGetValue(comp.ClaveAccesoSRI.Trim(), out existente);

                        if (existente == null && buscarExistenteFn != null)
                        {
                            existente = buscarExistenteFn(
                                ordenId,
                                comp.ClaveAccesoSRI,
                                comp.RucEmisor,
                                comp.EstablecimientoRetencion,
                                comp.PuntoEmisionRetencion,
                                comp.SecuencialRetencion);
                        }

                        if (existente != null)
                        {
                            if (existente.OrdenId != ordenId)
                            {
                                lote.ConflictosOtraOrden++;
                                if (existente.OrdenId > 0)
                                    lote.OrdenesEnConflicto.Add(existente.OrdenId);
                                lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                                {
                                    ClaveAcceso = comp.ClaveAccesoSRI ?? autorizacion,
                                    FechaEmision = comp.FechaEmisionRetencion.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                                    PeriodoFiscalXml = perFiscalRaw,
                                    AnioAsignado = comp.PeriodoFiscalAnio,
                                    MesAsignado = comp.PeriodoFiscalMes,
                                    EstadoDescarga = "DESCARGADO",
                                    EstadoProcesamiento = "CONFLICTO_OTRA_ORDEN",
                                    EstadoPersistencia = "NO_PERSISTIDO",
                                    MotivoExclusion = string.Format(
                                        CultureInfo.InvariantCulture,
                                        "Este comprobante ya se encuentra registrado en otra orden (Orden #{0}). No es posible registrarlo nuevamente.",
                                        existente.OrdenId)
                                });
                                continue;
                            }

                            if (existente.ExisteEnXml || EsComprobanteYaRevisadoOAprobado(existente))
                            {
                                lote.YaExistentes++;
                                if (indiceExistentesPorClave != null && !string.IsNullOrEmpty(comp.ClaveAccesoSRI))
                                    indiceExistentesPorClave[comp.ClaveAccesoSRI.Trim()] = existente;

                                lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                                {
                                    ClaveAcceso = comp.ClaveAccesoSRI ?? autorizacion,
                                    FechaEmision = comp.FechaEmisionRetencion.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                                    PeriodoFiscalXml = perFiscalRaw,
                                    AnioAsignado = existente.PeriodoFiscalAnio,
                                    MesAsignado = existente.PeriodoFiscalMes,
                                    EstadoDescarga = "DESCARGADO",
                                    EstadoProcesamiento = "IVA_VALIDO",
                                    EstadoPersistencia = "YA_EXISTENTE_EN_ORDEN"
                                });
                                continue;
                            }

                            comp.EstadoAuditoria = EstadoAprobacionComprobante.Pendiente;
                            if (string.IsNullOrEmpty(comp.EstadoConciliacion))
                                comp.EstadoConciliacion = EstadoConciliacionComprobante.PendienteRevision;

                            bool actualizado;
                            int idActualizado = incorporarFn(ordenId, comp, usuarioId, out actualizado);
                            if (idActualizado > 0)
                            {
                                lote.Complementados++;
                                lote.PeriodosAfectados.Add(clavePeriodoObjetivo);
                                comp.Id = idActualizado;
                                comp.OrdenId = ordenId;
                                comp.ExisteEnXml = true;
                                if (indiceExistentesPorClave != null && !string.IsNullOrEmpty(comp.ClaveAccesoSRI))
                                    indiceExistentesPorClave[comp.ClaveAccesoSRI.Trim()] = comp;

                                lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                                {
                                    ClaveAcceso = comp.ClaveAccesoSRI ?? autorizacion,
                                    FechaEmision = comp.FechaEmisionRetencion.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                                    PeriodoFiscalXml = perFiscalRaw,
                                    AnioAsignado = comp.PeriodoFiscalAnio,
                                    MesAsignado = comp.PeriodoFiscalMes,
                                    EstadoDescarga = "DESCARGADO",
                                    EstadoProcesamiento = "IVA_VALIDO",
                                    EstadoPersistencia = "COMPLEMENTADO_CON_XML"
                                });
                            }
                        }
                        else
                        {
                            comp.EstadoAuditoria = EstadoAprobacionComprobante.Pendiente;
                            if (string.IsNullOrEmpty(comp.EstadoConciliacion))
                                comp.EstadoConciliacion = EstadoConciliacionComprobante.PendienteRevision;

                            bool actualizado;
                            int nuevoId = incorporarFn(ordenId, comp, usuarioId, out actualizado);
                            if (nuevoId > 0)
                            {
                                if (actualizado) lote.Complementados++;
                                else lote.Nuevos++;
                                lote.PeriodosAfectados.Add(clavePeriodoObjetivo);
                                comp.Id = nuevoId;
                                comp.OrdenId = ordenId;
                                comp.ExisteEnXml = true;
                                if (indiceExistentesPorClave != null && !string.IsNullOrEmpty(comp.ClaveAccesoSRI))
                                    indiceExistentesPorClave[comp.ClaveAccesoSRI.Trim()] = comp;

                                lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                                {
                                    ClaveAcceso = comp.ClaveAccesoSRI ?? autorizacion,
                                    FechaEmision = comp.FechaEmisionRetencion.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                                    PeriodoFiscalXml = perFiscalRaw,
                                    AnioAsignado = comp.PeriodoFiscalAnio,
                                    MesAsignado = comp.PeriodoFiscalMes,
                                    EstadoDescarga = "DESCARGADO",
                                    EstadoProcesamiento = "IVA_VALIDO",
                                    EstadoPersistencia = actualizado ? "COMPLEMENTADO_CON_XML" : "PERSISTIDO_NUEVO"
                                });
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    string det = ObtenerMensajeExcepcionSeguro(ex);
                    var matchOrden = System.Text.RegularExpressions.Regex.Match(det, @"Orden\s*#\s*(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (det.IndexOf("otro trámite", StringComparison.OrdinalIgnoreCase) >= 0 || det.IndexOf("otra orden", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        lote.ConflictosOtraOrden++;
                        int ordNum;
                        if (matchOrden.Success && int.TryParse(matchOrden.Groups[1].Value, out ordNum) && ordNum > 0)
                            lote.OrdenesEnConflicto.Add(ordNum);
                    }
                    else if (det.IndexOf("ya se encuentra registrado en este trámite", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        lote.YaExistentes++;
                    }
                    else
                    {
                        lote.Errores++;
                    }
                    if (diagnosticos != null)
                        diagnosticos.Add(string.Format(CultureInfo.InvariantCulture, "XML {0}: [{1}] {2}", autorizacion, ex.GetType().Name, det));
                    lote.Trazabilidad.Add(new AuditoriaClaveAccesoSriIvaDto
                    {
                        ClaveAcceso = autorizacion,
                        EstadoDescarga = "DESCARGADO",
                        EstadoProcesamiento = "ERROR_PROCESAMIENTO",
                        EstadoPersistencia = "NO_PERSISTIDO",
                        MotivoExclusion = det
                    });
                }
            }

            return lote;
        }

        private static void AsegurarCopiaCacheXml(string archivoOrigen, string directorioCache, string autorizacion)
        {
            if (string.IsNullOrEmpty(directorioCache)) return;
            try
            {
                string fullOrigen = Path.GetFullPath(archivoOrigen);
                string copia = Path.GetFullPath(Path.Combine(directorioCache, autorizacion + ".xml"));
                if (string.Equals(fullOrigen, copia, StringComparison.OrdinalIgnoreCase))
                    return;
                SriComprobantesApiClient.CopiarXmlCacheConAutocuracion(fullOrigen, copia);
            }
            catch (IOException)
            {
            }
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
            bool errorCriticoODescargaIncompleta = false;
            int anioActual = 0;
            string etapaActual = "Inicialización";

            try
            {
                DateTime hoy = DateTime.Today;
                var clavesPeriodosPermitidos = new HashSet<string>(
                    periodosOrden.Select(p => string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", p.Item1, p.Item2)),
                    StringComparer.Ordinal);

                var ventanaConsulta = ConstruirVentanaConsultaSri(periodosOrden, hoy);
                var aniosConsultar = ventanaConsulta
                    .Select(p => p.Item1)
                    .Distinct()
                    .OrderByDescending(a => a)
                    .ToList();

                if (aniosConsultar.Count == 0)
                {
                    mensajesPorAnio.Add("Los períodos configurados en la orden aún no inician.");
                    resumen.Exitoso = false;
                    return;
                }

                var extractor = new ArrastreIvaExtractorService();
                var repo = new ArrastreIvaRepository();
                var autorizacionesProcesadas = new HashSet<string>(StringComparer.Ordinal);
                string directorioCache = SriComprobantesXmlCache.ObtenerDirectorioTrabajo(ruc);

                // Precarga única de comprobantes activos de la orden
                etapaActual = "Precarga de comprobantes registrados en la orden";
                var existentesOrden = repo.ObtenerComprobantes(ordenId) ?? new List<ArrastreComprobanteDto>();
                var indicePorClave = ConstruirIndicePorClaveAcceso(existentesOrden, ordenId);

                bool primeraPeticionHttp = true;
                foreach (int anio in aniosConsultar)
                {
                    anioActual = anio;
                    cancelacion.ThrowIfCancellationRequested();

                    var mesesSolicitados = ventanaConsulta
                        .Where(p => p.Item1 == anio)
                        .Select(p => p.Item2)
                        .Distinct()
                        .OrderBy(m => m)
                        .ToList();

                    if (mesesSolicitados.Count == 0)
                        continue;

                    // Breve pausa de aislamiento entre ejercicios consecutivos para que el servicio externo
                    // cierre limpiamente la sesión/navegador del ejercicio anterior.
                    if (!primeraPeticionHttp)
                        await Task.Delay(800, cancelacion).ConfigureAwait(false);
                    primeraPeticionHttp = false;

                    int maxMesFallback = anio == hoy.Year ? Math.Min(hoy.Month, mesesSolicitados.Max()) : Math.Max(12, mesesSolicitados.Max());
                    string etiquetaMeses = mesesSolicitados.Count == 1
                        ? "mes " + mesesSolicitados[0].ToString("00", CultureInfo.InvariantCulture)
                        : string.Format(CultureInfo.InvariantCulture, "meses {0:00}..{1:00} ({2} mes(es))",
                            mesesSolicitados.First(), mesesSolicitados.Last(), mesesSolicitados.Count);

                    etapaActual = string.Format(CultureInfo.InvariantCulture, "Consulta HTTP al servicio SRI (ejercicio {0}, {1})", anio, etiquetaMeses);
                    string prefijoAvance = mensajesPorAnio.Count > 0 ? string.Join(" · ", mensajesPorAnio) + " · " : string.Empty;
                    ActualizarEstadoParcial(claveEstado,
                        prefijoAvance + string.Format(CultureInfo.InvariantCulture, "Consultando SRI (ejercicio {0}, {1})…", anio, etiquetaMeses));

                    var respuesta = await ConsultarConEndpointsAsync(
                        endpoints, peticion, anio, mesesSolicitados, maxMesFallback, cancelacion, diagnosticos)
                        .ConfigureAwait(false);

                    if (respuesta.EsErrorCredenciales)
                    {
                        resumen.TipoResultado = TipoResultadoConsultaSriIva.CredencialesIncorrectas;
                        resumen.TituloMensaje = "No se pudo autenticar en el SRI.";
                        mensajesPorAnio.Add("Las credenciales registradas no son válidas o el SRI rechazó la autenticación (ejercicio " + anio + "). Verifique el usuario y la contraseña e intente nuevamente.");
                        diagnosticos.Add(string.Format(CultureInfo.InvariantCulture, "Etapa={0} | HTTP={1} | Error=Credenciales rechazadas por SRI", etapaActual, respuesta.CodigoEstadoHttp));
                        errorCriticoODescargaIncompleta = true;
                        break;
                    }
                    if (respuesta.EsSesionExpirada)
                    {
                        resumen.TipoResultado = TipoResultadoConsultaSriIva.SesionExpirada;
                        resumen.TituloMensaje = "Sesión expirada en el SRI.";
                        mensajesPorAnio.Add("La sesión con el portal del SRI expiró al consultar el ejercicio " + anio + ". Es necesario volver a autenticar e intentar nuevamente.");
                        diagnosticos.Add(string.Format(CultureInfo.InvariantCulture, "Etapa={0} | HTTP={1} | Error=Sesión expirada", etapaActual, respuesta.CodigoEstadoHttp));
                        errorCriticoODescargaIncompleta = true;
                        break;
                    }
                    if (respuesta.EsBloqueoTemporal)
                    {
                        resumen.TipoResultado = TipoResultadoConsultaSriIva.BloqueoTemporal;
                        resumen.TituloMensaje = "Bloqueo temporal de sesión en el SRI.";
                        mensajesPorAnio.Add("El portal del SRI reportó un bloqueo temporal de sesión o exceso de intentos (ejercicio " + anio + "). Intente nuevamente más tarde.");
                        diagnosticos.Add(string.Format(CultureInfo.InvariantCulture, "Etapa={0} | HTTP={1} | Error=Bloqueo temporal", etapaActual, respuesta.CodigoEstadoHttp));
                        errorCriticoODescargaIncompleta = true;
                        break;
                    }
                    if (!string.IsNullOrWhiteSpace(respuesta.RUC) && !IdentificacionCorrespondeContribuyente(respuesta.RUC, ruc))
                    {
                        resumen.TipoResultado = TipoResultadoConsultaSriIva.ErrorInesperado;
                        resumen.TituloMensaje = "El RUC devuelto por el SRI no coincide con el contribuyente.";
                        mensajesPorAnio.Add("El RUC devuelto por el SRI (" + respuesta.RUC.Trim() + ") no coincide con el contribuyente de la orden.");
                        diagnosticos.Add(string.Format(CultureInfo.InvariantCulture, "Etapa={0} | HTTP={1} | Error=RUC mismatch", etapaActual, respuesta.CodigoEstadoHttp));
                        errorCriticoODescargaIncompleta = true;
                        break;
                    }

                    int faltantesSriAnio = 0;
                    if (respuesta.TotalReportadoSri.HasValue && respuesta.TotalRecibidosLista < respuesta.TotalReportadoSri.Value)
                    {
                        faltantesSriAnio = respuesta.TotalReportadoSri.Value - respuesta.TotalRecibidosLista;
                        diagnosticos.Add(string.Format(
                            CultureInfo.InvariantCulture,
                            "Descarga incompleta en {0}: SRI reportó {1} comprobante(s), recibidos {2}.",
                            anio, respuesta.TotalReportadoSri.Value, respuesta.TotalRecibidosLista));
                    }

                    // Consolidar comprobantes devueltos por la API con cualquier XML previamente descargado
                    // en App_Data/SriRecibidos/{RUC} para este contribuyente y ejercicio.
                    var comprobantesConsolidados = ConsolidarConXmlLocalesContribuyente(
                        respuesta.Comprobantes, ruc, anio, directorioCache);

                    etapaActual = "Descarga y clasificación XML (ejercicio " + anio + ")";
                    var lote = ProcesarLoteComprobantesEjercicio(
                        comprobantesConsolidados,
                        ordenId,
                        usuarioId,
                        ruc,
                        clavesPeriodosPermitidos,
                        autorizacionesProcesadas,
                        indicePorClave,
                        extractor,
                        repo.BuscarComprobanteExistente,
                        repo.IncorporarComprobante,
                        directorioCache,
                        diagnosticos: diagnosticos,
                        reportarAvance: (actual, total) =>
                        {
                            if (total > 10)
                            {
                                ActualizarEstadoParcial(claveEstado,
                                    prefijoAvance + string.Format(
                                        CultureInfo.InvariantCulture,
                                        "Clasificando comprobantes del ejercicio {0} ({1}/{2})…",
                                        anio, actual, total));
                            }
                        });

                    foreach (var per in lote.PeriodosAfectados)
                        periodosAfectados.Add(per);
                    resumen.TrazabilidadClaves.AddRange(lote.Trazabilidad);

                    resumen.NuevosIncorporados += lote.Nuevos;
                    resumen.ComplementadosDesdeXml += lote.Complementados;
                    resumen.YaExistentesOmitidos += lote.YaExistentes;
                    resumen.ConflictosOtraOrden += lote.ConflictosOtraOrden;
                    foreach (var ordConf in lote.OrdenesEnConflicto)
                    {
                        if (!resumen.OrdenesEnConflicto.Contains(ordConf))
                            resumen.OrdenesEnConflicto.Add(ordConf);
                    }
                    resumen.FueraDePeriodo += lote.FueraDePeriodo;
                    resumen.SinRetencionIva += lote.SinIva;
                    resumen.SinXml += lote.SinXml;
                    resumen.FaltantesSegunSri += faltantesSriAnio;
                    resumen.Errores += lote.Errores;

                    int pendientesAnio = faltantesSriAnio + lote.SinXml + lote.Errores;
                    if (pendientesAnio > 0)
                        errorCriticoODescargaIncompleta = true;

                    string sufijoOtraOrden = lote.ConflictosOtraOrden > 0
                        ? string.Format(
                            CultureInfo.InvariantCulture,
                            ", {0} ya registrado(s) en otra orden ({1})",
                            lote.ConflictosOtraOrden,
                            string.Join(", ", lote.OrdenesEnConflicto.Select(o => "Orden #" + o)))
                        : string.Empty;

                    if (respuesta.RequiereVerificacionManual)
                    {
                        string detalleCaptchaSanitizado = SriComprobantesApiClient.SanitizarMensajeDiagnostico(respuesta.Mensaje);
                        bool tieneDetalleCaptcha = !string.IsNullOrWhiteSpace(detalleCaptchaSanitizado)
                            && !detalleCaptchaSanitizado.StartsWith("La API del SRI devolvio ", StringComparison.OrdinalIgnoreCase);
                        int totalProcesadosCaptcha = lote.Nuevos + lote.Complementados + lote.YaExistentes;

                        resumen.TipoResultado = TipoResultadoConsultaSriIva.CaptchaRequerido;
                        resumen.TituloMensaje = totalProcesadosCaptcha > 0
                            ? "Consulta parcial: se procesaron comprobantes completados, pero el SRI requiere CAPTCHA."
                            : "El SRI requiere una validación adicional (CAPTCHA).";

                        string textoCaptcha = totalProcesadosCaptcha > 0
                            ? string.Format(
                                CultureInfo.InvariantCulture,
                                "{0} [PARCIAL - CAPTCHA]: {1} nuevo(s) IVA, {2} complementado(s), {3} ya existente(s){4}{5}{6}. Los períodos no completados quedan pendientes; complete la verificación e intente nuevamente.{7}",
                                anio,
                                lote.Nuevos,
                                lote.Complementados,
                                lote.YaExistentes,
                                sufijoOtraOrden,
                                lote.FueraDePeriodo > 0 ? ", " + lote.FueraDePeriodo + " fuera de período" : string.Empty,
                                lote.SinIva > 0 ? ", " + lote.SinIva + " sin IVA (Renta/otros)" : string.Empty,
                                tieneDetalleCaptcha ? " Detalle API: " + detalleCaptchaSanitizado : string.Empty)
                            : string.Format(
                                CultureInfo.InvariantCulture,
                                "El portal del SRI solicitó verificación manual / CAPTCHA en el ejercicio {0}. Complete la verificación e intente nuevamente.{1}",
                                anio,
                                tieneDetalleCaptcha ? " Detalle API: " + detalleCaptchaSanitizado : string.Empty);

                        mensajesPorAnio.Add(textoCaptcha);
                        diagnosticos.Add(string.Format(
                            CultureInfo.InvariantCulture,
                            "Etapa={0} | HTTP={1} | Error=Captcha/Verificación manual | Procesados={2} nuevos, {3} complementados, {4} existentes, {5} sin IVA, {6} fuera de período",
                            etapaActual, respuesta.CodigoEstadoHttp, lote.Nuevos, lote.Complementados, lote.YaExistentes, lote.SinIva, lote.FueraDePeriodo));
                        errorCriticoODescargaIncompleta = true;
                        break;
                    }

                    if (!respuesta.Exitoso)
                    {
                        string detalleApiSanitizado = SriComprobantesApiClient.SanitizarMensajeDiagnostico(respuesta.Mensaje);
                        bool tieneDetalleUtil = !string.IsNullOrWhiteSpace(detalleApiSanitizado)
                            && !detalleApiSanitizado.StartsWith("La API del SRI devolvio ", StringComparison.OrdinalIgnoreCase);

                        if (respuesta.CodigoEstadoHttp == (int)HttpStatusCode.InternalServerError)
                        {
                            resumen.TipoResultado = TipoResultadoConsultaSriIva.ErrorInternoSri500;
                            resumen.TituloMensaje = "No se pudo completar la consulta en el SRI.";
                            string textoError = tieneDetalleUtil
                                ? string.Format(
                                    CultureInfo.InvariantCulture,
                                    "El servicio del SRI presentó un inconveniente interno al consultar el ejercicio {0}. Detalle API: {2}. Se recuperaron {1} comprobante(s) de IVA; intente nuevamente en unos momentos.",
                                    anio, lote.Nuevos, detalleApiSanitizado)
                                : string.Format(
                                    CultureInfo.InvariantCulture,
                                    "El servicio del SRI presentó un inconveniente interno al consultar el ejercicio {0}. Se recuperaron {1} comprobante(s) de IVA; intente nuevamente en unos momentos.",
                                    anio, lote.Nuevos);
                            mensajesPorAnio.Add(textoError);
                        }
                        else if (respuesta.CodigoEstadoHttp == (int)HttpStatusCode.BadGateway
                            || respuesta.CodigoEstadoHttp == (int)HttpStatusCode.ServiceUnavailable
                            || respuesta.CodigoEstadoHttp == (int)HttpStatusCode.GatewayTimeout)
                        {
                            resumen.TipoResultado = TipoResultadoConsultaSriIva.ServicioNoDisponible;
                            resumen.TituloMensaje = "El servicio del SRI no está disponible temporalmente.";
                            mensajesPorAnio.Add(string.Format(
                                CultureInfo.InvariantCulture,
                                "No fue posible comunicarse con el SRI (servicio no disponible temporalmente en ejercicio {0}). Se recuperaron {1} comprobante(s) de IVA; intente nuevamente en unos minutos.",
                                anio, lote.Nuevos));
                        }
                        else
                        {
                            resumen.TipoResultado = TipoResultadoConsultaSriIva.Incompleto;
                            resumen.TituloMensaje = "Consulta incompleta: se requiere revisión.";
                            mensajesPorAnio.Add(string.Format(
                                CultureInfo.InvariantCulture,
                                "La consulta del ejercicio {0} finalizó de forma incompleta. Se recuperaron {1} comprobante(s) de IVA; puede volver a intentar la consulta.",
                                anio, lote.Nuevos));
                        }
                        diagnosticos.Add(string.Format(
                            CultureInfo.InvariantCulture,
                            "Etapa={0} | HTTP={1} | Estado=No exitoso | Detalle={2}",
                            etapaActual, respuesta.CodigoEstadoHttp, tieneDetalleUtil ? detalleApiSanitizado : "(sin detalle)"));
                        errorCriticoODescargaIncompleta = true;
                        break;
                    }

                    resumen.AniosConsultados.Add(anio);

                    string sufijoPendientes = pendientesAnio > 0
                        ? string.Format(
                            CultureInfo.InvariantCulture,
                            ", {0} con error de descarga/procesamiento",
                            pendientesAnio)
                        : string.Empty;

                    mensajesPorAnio.Add(string.Format(
                        CultureInfo.InvariantCulture,
                        "{0}{1}: {2} nuevo(s) IVA, {3} complementado(s), {4} ya existente(s) en esta orden{5}{6}{7}{8}.",
                        anio,
                        pendientesAnio > 0 ? " [INCOMPLETO]" : string.Empty,
                        lote.Nuevos,
                        lote.Complementados,
                        lote.YaExistentes,
                        sufijoOtraOrden,
                        lote.FueraDePeriodo > 0 ? ", " + lote.FueraDePeriodo + " fuera de período" : string.Empty,
                        lote.SinIva > 0 ? ", " + lote.SinIva + " sin IVA (Renta/otros)" : string.Empty,
                        sufijoPendientes));
                }

                resumen.Exitoso = !errorCriticoODescargaIncompleta;
                if (resumen.Exitoso)
                {
                    if (resumen.ConflictosOtraOrden > 0 && resumen.NuevosIncorporados == 0 && resumen.ComplementadosDesdeXml == 0)
                    {
                        resumen.TipoResultado = TipoResultadoConsultaSriIva.ConflictoOtraOrden;
                        resumen.TituloMensaje = "Comprobante(s) ya registrado(s) en otra orden.";
                    }
                    else if (resumen.NuevosIncorporados == 0 && resumen.ComplementadosDesdeXml == 0)
                    {
                        resumen.TipoResultado = TipoResultadoConsultaSriIva.Exito;
                        resumen.TituloMensaje = "Consulta completada: no se encontraron comprobantes nuevos para incorporar.";
                    }
                    else
                    {
                        resumen.TipoResultado = TipoResultadoConsultaSriIva.Exito;
                        resumen.TituloMensaje = "Consulta de retenciones finalizada correctamente.";
                    }
                }
                else if (resumen.TipoResultado == TipoResultadoConsultaSriIva.EnCurso)
                {
                    resumen.TipoResultado = TipoResultadoConsultaSriIva.Incompleto;
                    resumen.TituloMensaje = "Consulta incompleta: se requiere revisión.";
                }
            }
            catch (OperationCanceledException exCancel) when (cancelacion.IsCancellationRequested)
            {
                resumen.TipoResultado = TipoResultadoConsultaSriIva.Incompleto;
                resumen.TituloMensaje = "Consulta interrumpida.";
                mensajesPorAnio.Add("La consulta fue interrumpida por el servidor. Puede volver a intentarlo.");
                diagnosticos.Add("Etapa=" + etapaActual + " | Tipo=" + exCancel.GetType().Name);
                resumen.Exitoso = false;
            }
            catch (OperationCanceledException exTimeout)
            {
                resumen.TipoResultado = TipoResultadoConsultaSriIva.ServicioNoDisponible;
                resumen.TituloMensaje = "El servicio del SRI agotó el tiempo de espera.";
                mensajesPorAnio.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "El servicio del SRI no respondió a tiempo durante {0} (ejercicio {1}). Intente nuevamente en unos minutos.",
                    etapaActual,
                    anioActual));
                diagnosticos.Add("Etapa=" + etapaActual + " | Tipo=" + exTimeout.GetType().Name + " | " + ObtenerMensajeExcepcionSeguro(exTimeout));
                resumen.Exitoso = false;
            }
            catch (HttpRequestException exHttp)
            {
                string detalle = ObtenerMensajeExcepcionSeguro(exHttp);
                string endpointsTxt = string.Join(", ", endpoints.Select(u => u.AbsoluteUri));
                resumen.TipoResultado = TipoResultadoConsultaSriIva.ErrorConexion;
                resumen.TituloMensaje = "Error de comunicación con el SRI.";
                mensajesPorAnio.Add("No fue posible comunicarse con el SRI. Verifique su conexión e intente nuevamente.");
                diagnosticos.Add(string.Format(CultureInfo.InvariantCulture, "Etapa={0} | Endpoints={1} | [{2}] {3}", etapaActual, endpointsTxt, exHttp.GetType().Name, detalle));
                System.Diagnostics.Trace.TraceError(
                    "Consulta retenciones IVA SRI fallida (orden={0}, venta={1}, etapa={2}, endpoints={3}): [{4}] {5}",
                    ordenId, ventaId, etapaActual, endpointsTxt, exHttp.GetType().Name, detalle);
                resumen.Exitoso = false;
            }
            catch (Exception ex)
            {
                string detalle = ObtenerMensajeExcepcionSeguro(ex);
                resumen.TipoResultado = TipoResultadoConsultaSriIva.ErrorInesperado;
                resumen.TituloMensaje = "Error inesperado al consultar el SRI.";
                System.Diagnostics.Trace.TraceError(
                    "Consulta retenciones IVA SRI error (orden={0}, venta={1}, etapa={2}, anio={3}): [{4}] {5}",
                    ordenId, ventaId, etapaActual, anioActual, ex.GetType().Name, detalle);
                mensajesPorAnio.Add("Ocurrió un error inesperado al procesar la consulta al SRI. Intente nuevamente o revise el registro técnico del servidor.");
                diagnosticos.Add(string.Format(CultureInfo.InvariantCulture, "Etapa={0} | Anio={1} | [{2}] {3}", etapaActual, anioActual, ex.GetType().Name, detalle));
                resumen.Exitoso = false;
            }
            finally
            {
                resumen.EnCurso = false;
                resumen.PeriodosAfectados = periodosAfectados.ToList();
                resumen.RequiereRecarga = (resumen.NuevosIncorporados > 0 || resumen.ComplementadosDesdeXml > 0);
                resumen.DetalleTecnico = diagnosticos.Count > 0 ? string.Join(" · ", diagnosticos) : string.Empty;
                resumen.Mensaje = ConstruirMensajeFinalAsesor(resumen, mensajesPorAnio);

                HttpRuntime.Cache.Insert(
                    claveEstado,
                    resumen,
                    null,
                    DateTime.UtcNow.AddHours(2),
                    System.Web.Caching.Cache.NoSlidingExpiration);

                OrdenesActivas.TryRemove(ordenId, out _);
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

        internal static string ConstruirMensajeFinalAsesor(EstadoConsultaSriIvaDto resumen, List<string> mensajesPorAnio)
        {
            if (resumen == null)
                return string.Empty;

            if (resumen.TipoResultado == TipoResultadoConsultaSriIva.CredencialesIncorrectas
                || resumen.TipoResultado == TipoResultadoConsultaSriIva.SesionExpirada
                || resumen.TipoResultado == TipoResultadoConsultaSriIva.BloqueoTemporal
                || resumen.TipoResultado == TipoResultadoConsultaSriIva.CaptchaRequerido
                || resumen.TipoResultado == TipoResultadoConsultaSriIva.ErrorConexion
                || resumen.TipoResultado == TipoResultadoConsultaSriIva.ErrorInternoSri500
                || resumen.TipoResultado == TipoResultadoConsultaSriIva.ServicioNoDisponible
                || resumen.TipoResultado == TipoResultadoConsultaSriIva.ErrorInesperado)
            {
                return mensajesPorAnio != null && mensajesPorAnio.Count > 0
                    ? string.Join(" ", mensajesPorAnio)
                    : resumen.TituloMensaje;
            }

            string aniosTxt = resumen.AniosConsultados != null && resumen.AniosConsultados.Count > 0
                ? string.Join(", ", resumen.AniosConsultados.OrderByDescending(a => a))
                : "-";
            string ordenesConflictoTxt = resumen.OrdenesEnConflicto != null && resumen.OrdenesEnConflicto.Count > 0
                ? string.Join(", ", resumen.OrdenesEnConflicto.Select(o => "Orden #" + o))
                : "otra orden";

            if (resumen.Exitoso)
            {
                if (resumen.TipoResultado == TipoResultadoConsultaSriIva.ConflictoOtraOrden)
                {
                    if (resumen.ConflictosOtraOrden == 1 && resumen.OrdenesEnConflicto.Count == 1)
                    {
                        return string.Format(
                            CultureInfo.InvariantCulture,
                            "Este comprobante ya se encuentra registrado en otra orden (Orden #{0}). No es posible registrarlo nuevamente.{1}",
                            resumen.OrdenesEnConflicto[0],
                            resumen.FueraDePeriodo > 0 ? " Adicionalmente, " + resumen.FueraDePeriodo + " comprobante(s) estaban fuera de período." : string.Empty);
                    }
                    return string.Format(
                        CultureInfo.InvariantCulture,
                        "Años consultados: {0}. {1} comprobante(s) de IVA ya se encuentran registrados en otra orden ({2}) y no pueden registrarse nuevamente.{3}{4}",
                        aniosTxt,
                        resumen.ConflictosOtraOrden,
                        ordenesConflictoTxt,
                        resumen.YaExistentesOmitidos > 0 ? " " + resumen.YaExistentesOmitidos + " ya existía(n) en esta orden." : string.Empty,
                        resumen.FueraDePeriodo > 0 ? " " + resumen.FueraDePeriodo + " fuera de período." : string.Empty);
                }

                string parteOtraOrden = resumen.ConflictosOtraOrden > 0
                    ? string.Format(CultureInfo.InvariantCulture, ", {0} ya registrado(s) en otra orden ({1})", resumen.ConflictosOtraOrden, ordenesConflictoTxt)
                    : string.Empty;

                return string.Format(
                    CultureInfo.InvariantCulture,
                    "Años consultados: {0}. Se encontraron {1} retención(es) nueva(s) de IVA, {2} complementada(s), {3} ya existente(s) en esta orden{4}, {5} sin IVA (Renta/otros), {6} fuera de período y {7} pendiente(s) de descarga.",
                    aniosTxt,
                    resumen.NuevosIncorporados,
                    resumen.ComplementadosDesdeXml,
                    resumen.YaExistentesOmitidos,
                    parteOtraOrden,
                    resumen.SinRetencionIva,
                    resumen.FueraDePeriodo,
                    resumen.PendientesOConError);
            }

            string detalleAnios = mensajesPorAnio != null && mensajesPorAnio.Count > 0
                ? " Detalle: " + string.Join(" · ", mensajesPorAnio)
                : string.Empty;

            return string.Format(
                CultureInfo.InvariantCulture,
                "Se recuperaron {0} retención(es) nueva(s) de IVA y {1} complementada(s) ({2} ya existente(s) en esta orden{3}), pero quedaron {4} con error de descarga o procesamiento. Puede volver a intentar la consulta.{5}",
                resumen.NuevosIncorporados,
                resumen.ComplementadosDesdeXml,
                resumen.YaExistentesOmitidos,
                resumen.ConflictosOtraOrden > 0 ? ", " + resumen.ConflictosOtraOrden + " en " + ordenesConflictoTxt : string.Empty,
                resumen.PendientesOConError,
                detalleAnios);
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
                    TipoResultado = TipoResultadoConsultaSriIva.EnCurso,
                    TituloMensaje = "Consultando retenciones en el SRI…",
                    Mensaje = mensaje
                },
                null,
                DateTime.UtcNow.AddHours(2),
                System.Web.Caching.Cache.NoSlidingExpiration);
        }
    }
}
