using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;
using AspxMvc.Clases;
using Newtonsoft.Json;

namespace AspxMvc.GestionTributaria
{
    public sealed class ResultadoLimpiezaRetencionesDto
    {
        public int ArchivosImportadosEliminados { get; set; }
        public int XmlSriEliminados { get; set; }
        public int ConfirmacionesEliminadas { get; set; }
        public int FlagsEliminados { get; set; }
        public int XmlMixtosConservados { get; set; }
    }

    public sealed class RetencionFilaRevisionDto
    {
        public int Indice { get; set; }
        public string NumeroComprobante { get; set; }
        public string NumeroAutorizacion { get; set; }
        public DateTime FechaEmision { get; set; }
        public string RucAgente { get; set; }
        public decimal BaseImponible { get; set; }
        public decimal PorcentajeRetencion { get; set; }
        public decimal ValorRetenido { get; set; }
        public string ObservacionValidacion { get; set; }
        public bool TieneInconsistencia { get; set; }
        public string Origen { get; set; }
        public string RazonSocialAgente { get; set; }
    }

    public sealed class ConfirmacionRetencionesEjercicioDto
    {
        public int OrdenId { get; set; }
        public int VentaId { get; set; }
        public int ClienteId { get; set; }
        public int ServicioId { get; set; }
        public int AnioFiscal { get; set; }
        public int UsuarioId { get; set; }
        public string UsuarioNombre { get; set; }
        public DateTime FechaConfirmacionUtc { get; set; }
        public int CantidadComprobantes { get; set; }
        public decimal TotalBaseImponible { get; set; }
        public decimal TotalRetenciones { get; set; }
        public string HuellaComprobantes { get; set; }
        public List<string> RegistrosIds { get; set; } = new List<string>();
    }

    public sealed class EstadoRetencionesEjercicioDto
    {
        internal List<ComprobanteRetencionRentaDto> LineasExcel { get; set; }
        public int AnioFiscal { get; set; }
        public List<RetencionFilaRevisionDto> Comprobantes { get; set; } = new List<RetencionFilaRevisionDto>();
        public int CantidadComprobantes { get; set; }
        public decimal TotalBaseImponible { get; set; }
        public decimal TotalRetenciones { get; set; }
        public int InconsistenciasCount { get; set; }
        public List<string> Inconsistencias { get; set; } = new List<string>();
        public string HuellaActual { get; set; }
        public ConfirmacionRetencionesEjercicioDto Confirmacion { get; set; }
        public bool ConfirmacionVigente { get; set; }
        public bool RequiereActualizacion { get; set; }
        public DocContableRentaDto DocumentoExcel { get; set; }
        public string EstadoVisual { get; set; }
        public string BadgeCss { get; set; }
        public bool PuedeConfirmar { get { return CantidadComprobantes > 0; } }
        public bool PuedeGenerarExcel { get { return ConfirmacionVigente && (DocumentoExcel == null || DocumentoExcel.EstadoRevision != RentaEmpresasFlujoService.EstadoValidado); } }
    }

    public static class RentaRetencionesRevisionService
    {
        private static readonly ConcurrentDictionary<int, byte> ConsultasActivas = new ConcurrentDictionary<int, byte>();

        public const string EstadoPendienteExtraccion = "PENDIENTE DE EXTRACCIÓN";
        public const string EstadoDatosExtraidos = "DATOS EXTRAÍDOS";
        public const string EstadoPendienteConfirmacion = "PENDIENTE DE CONFIRMACIÓN";
        public const string EstadoConfirmadoAnalista = "CONFIRMADO POR ANALISTA";
        public const string EstadoExcelGenerado = "EXCEL GENERADO";
        public const string EstadoDocumentoEnRevision = "DOCUMENTO EN REVISIÓN";
        public const string EstadoDocumentoValidado = "DOCUMENTO VALIDADO";
        public const string EstadoRequiereActualizacion = "REQUIERE ACTUALIZACIÓN";

        internal static bool ConsultaEnCurso(int clienteId)
        {
            return ConsultasActivas.ContainsKey(clienteId);
        }

        internal static string EstadoConsultaSri(int ordenId)
        {
            return HttpRuntime.Cache["RentaRetencionesSri:" + ordenId] as string ?? string.Empty;
        }

        private static bool IdentificacionesEquivalentes(string a, string b)
        {
            string na = new string((a ?? string.Empty).Where(char.IsDigit).ToArray());
            string nb = new string((b ?? string.Empty).Where(char.IsDigit).ToArray());
            if (string.IsNullOrEmpty(na) || string.IsNullOrEmpty(nb)) return false;
            if (string.Equals(na, nb, StringComparison.Ordinal)) return true;
            if (na.Length == 10 && nb.Length == 13 && nb.EndsWith("001", StringComparison.Ordinal))
                return string.Equals(na, nb.Substring(0, 10), StringComparison.Ordinal);
            if (nb.Length == 10 && na.Length == 13 && na.EndsWith("001", StringComparison.Ordinal))
                return string.Equals(nb, na.Substring(0, 10), StringComparison.Ordinal);
            return false;
        }

        internal static string NormalizarIdentificacionConsultaSri69(string identificacion, int servicioId)
        {
            string id = (identificacion ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(id))
                return string.Empty;

            if (ConsultaIdentificacionService.EsRucValido(id))
                return id;

            if (servicioId == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId)
            {
                string digitos = new string(id.Where(char.IsDigit).ToArray());
                if (digitos.Length == 10 && RdepStore.ValidarCedula(digitos))
                    return digitos + "001";
            }

            return string.Empty;
        }

        internal static void IniciarConsultaSri(ContextoOrdenRentaFlujoDto ctx, string raiz, int usuarioSolicitanteId = 0)
        {
            if (ctx.Periodos.Count == 0)
                throw new InvalidOperationException("La orden no tiene ejercicios fiscales para consultar.");
            bool esNatural = ctx.ServicioId == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId;
            string rucConsulta = NormalizarIdentificacionConsultaSri69(ctx.Ruc, ctx.ServicioId);
            if (string.IsNullOrEmpty(rucConsulta))
                throw new InvalidOperationException(esNatural
                    ? "El cliente debe tener un RUC o cédula válida para consultar retenciones."
                    : "El cliente debe tener un RUC válido para consultar retenciones.");

            bool usarAgente = ArrastreIvaSriService.EsModoAgenteHabilitado();
            Uri api = usarAgente ? null : SriComprobantesApiClient.ObtenerApiRetenciones();

            if (!ConsultasActivas.TryAdd(ctx.ClienteId, 0))
                return;

            string claveEstado = "RentaRetencionesSri:" + ctx.OrdenId;
            bool encolada = false;
            try
            {
                var peticion = ObtenerPeticionSri(ctx.ClienteId, rucConsulta);
                if (esNatural)
                {
                    string usuarioNorm = NormalizarIdentificacionConsultaSri69(peticion.Usuario, ctx.ServicioId);
                    if (!string.IsNullOrEmpty(usuarioNorm))
                        peticion.Usuario = usuarioNorm;
                }

                if (usuarioSolicitanteId <= 0 && HttpContext.Current != null && HttpContext.Current.Session != null)
                {
                    int.TryParse(Convert.ToString(HttpContext.Current.Session["userId"], CultureInfo.InvariantCulture), out usuarioSolicitanteId);
                }
                if (usuarioSolicitanteId <= 0)
                    usuarioSolicitanteId = 1;

                HttpRuntime.Cache.Insert(claveEstado, usarAgente ? "Encolando consulta al agente SRI…" : "Iniciando la consulta al SRI…");
                HostingEnvironment.QueueBackgroundWorkItem(token =>
                    usarAgente
                        ? ConsultarEjerciciosSriAgenteAsync(ctx, rucConsulta, usuarioSolicitanteId, peticion, raiz, claveEstado, token)
                        : ConsultarEjerciciosSri(ctx, rucConsulta, api, peticion, raiz, claveEstado, token));
                encolada = true;
            }
            finally
            {
                if (!encolada)
                {
                    HttpRuntime.Cache.Remove(claveEstado);
                    ConsultasActivas.TryRemove(ctx.ClienteId, out _);
                }
            }
        }

        internal sealed class ReferenciaTrabajoAgenteRentaDto
        {
            public string JobId { get; set; }
            public int ServicioId { get; set; }
            public int OrdenId { get; set; }
            public int ClienteId { get; set; }
            public int AnioFiscal { get; set; }
            public string RucConsulta { get; set; }
            public string IdempotencyKey { get; set; }
            public DateTime FechaEncoladoUtc { get; set; }
            public bool Sincronizado { get; set; }
        }

        internal sealed class ResultadoRecuperacionRentaDto
        {
            public bool Recuperado { get; set; }
            public bool EnCurso { get; set; }
            public bool Exitoso { get; set; }
            public bool EsParcial { get; set; }
            public bool YaSincronizado { get; set; }
            public string EstadoJob { get; set; }
            public int XmlNuevos { get; set; }
            public int XmlDuplicados { get; set; }
            public int ComprobantesRenta { get; set; }
            public string Mensaje { get; set; }
        }

        private static readonly ConcurrentDictionary<string, byte> RecuperacionesAgenteEnCurso =
            new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);

        internal static string RutaReferenciaAgenteRenta(string raiz, int ordenId, int anio)
        {
            string dir = Path.Combine(raiz, "App_Data", "SriAgentJobs");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, "renta_" + ordenId.ToString(CultureInfo.InvariantCulture) + "_" + anio.ToString(CultureInfo.InvariantCulture) + ".json");
        }

        internal static void GuardarReferenciaAgenteRenta(string raiz, ReferenciaTrabajoAgenteRentaDto dto)
        {
            string path = RutaReferenciaAgenteRenta(raiz, dto.OrdenId, dto.AnioFiscal);
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tmp, JsonConvert.SerializeObject(dto), Encoding.UTF8);
                if (File.Exists(path))
                    File.Delete(path);
                File.Move(tmp, path);
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            }
        }

        internal static ReferenciaTrabajoAgenteRentaDto LeerReferenciaAgenteRenta(string raiz, int ordenId, int anio)
        {
            string path = RutaReferenciaAgenteRenta(raiz, ordenId, anio);
            if (!File.Exists(path)) return null;
            try
            {
                return JsonConvert.DeserializeObject<ReferenciaTrabajoAgenteRentaDto>(File.ReadAllText(path, Encoding.UTF8));
            }
            catch
            {
                return null;
            }
        }

        internal static List<ReferenciaTrabajoAgenteRentaDto> ListarReferenciasAgenteRenta(string raiz, int ordenId)
        {
            var res = new List<ReferenciaTrabajoAgenteRentaDto>();
            string dir = Path.Combine(raiz, "App_Data", "SriAgentJobs");
            if (!Directory.Exists(dir)) return res;
            string prefix = "renta_" + ordenId.ToString(CultureInfo.InvariantCulture) + "_";
            foreach (string file in Directory.GetFiles(dir, prefix + "*.json"))
            {
                try
                {
                    var dto = JsonConvert.DeserializeObject<ReferenciaTrabajoAgenteRentaDto>(File.ReadAllText(file, Encoding.UTF8));
                    if (dto != null && dto.OrdenId == ordenId)
                        res.Add(dto);
                }
                catch { }
            }
            return res.OrderByDescending(x => x.AnioFiscal).ToList();
        }

        internal static void IntentarRecuperarTrabajosPendientesEnSegundoPlano(
            int ordenId,
            int servicioId,
            int clienteId,
            string ruc,
            string raiz)
        {
            if (ordenId <= 0 || clienteId <= 0 || !ArrastreIvaSriService.EsModoAgenteHabilitado())
                return;
            if (ConsultaEnCurso(clienteId))
                return;

            var pendientes = ListarReferenciasAgenteRenta(raiz, ordenId)
                .Where(r => !r.Sincronizado && r.ClienteId == clienteId && r.ServicioId == servicioId)
                .ToList();
            if (pendientes.Count == 0)
                return;

            string rucConsulta = NormalizarIdentificacionConsultaSri69(ruc, servicioId);
            if (string.IsNullOrEmpty(rucConsulta))
                rucConsulta = (ruc ?? string.Empty).Trim();

            HostingEnvironment.QueueBackgroundWorkItem(async token =>
            {
                var msgs = new List<string>();
                foreach (var p in pendientes)
                {
                    if (token.IsCancellationRequested) break;
                    var rec = await IntentarRecuperarTrabajoAgenteAsync(
                        ordenId, servicioId, clienteId, rucConsulta, p.AnioFiscal, raiz, token).ConfigureAwait(false);
                    if (!string.IsNullOrWhiteSpace(rec.Mensaje))
                        msgs.Add(rec.Mensaje);
                }
                if (msgs.Count > 0)
                {
                    HttpRuntime.Cache.Insert(
                        "RentaRetencionesSri:" + ordenId,
                        string.Join(" · ", msgs),
                        null,
                        DateTime.UtcNow.AddHours(2),
                        System.Web.Caching.Cache.NoSlidingExpiration);
                }
            });
        }

        internal static async Task<ResultadoRecuperacionRentaDto> IntentarRecuperarTrabajoAgenteAsync(
            int ordenId,
            int servicioId,
            int clienteId,
            string rucConsulta,
            int anioFiscal,
            string raiz,
            CancellationToken cancelacion,
            string apiBaseUrlOverride = null,
            string apiKeyOverride = null)
        {
            var refLocal = LeerReferenciaAgenteRenta(raiz, ordenId, anioFiscal);
            if (refLocal == null)
                return new ResultadoRecuperacionRentaDto { Recuperado = false, Mensaje = string.Empty };

            if (refLocal.OrdenId != ordenId || refLocal.ServicioId != servicioId || refLocal.ClienteId != clienteId || refLocal.AnioFiscal != anioFiscal)
                return new ResultadoRecuperacionRentaDto { Recuperado = false, Mensaje = "La referencia del trabajo no coincide con la orden/servicio/cliente/ejercicio." };

            if (refLocal.Sincronizado)
            {
                return new ResultadoRecuperacionRentaDto
                {
                    Recuperado = true,
                    YaSincronizado = true,
                    Exitoso = true,
                    EstadoJob = "COMPLETADO",
                    Mensaje = anioFiscal + ": trabajo " + refLocal.JobId + " ya sincronizado."
                };
            }

            string lockKey = ordenId.ToString(CultureInfo.InvariantCulture) + ":" + anioFiscal.ToString(CultureInfo.InvariantCulture) + ":" + (refLocal.JobId ?? refLocal.IdempotencyKey ?? string.Empty);
            if (!RecuperacionesAgenteEnCurso.TryAdd(lockKey, 0))
                return new ResultadoRecuperacionRentaDto { Recuperado = false, EnCurso = true, Mensaje = anioFiscal + ": recuperación ya en curso." };

            try
            {
                SriAgentCrmJobStatusResultado estado = null;
                if (!string.IsNullOrWhiteSpace(refLocal.JobId))
                {
                    estado = await SriComprobantesApiClient.ConsultarEstadoTrabajoAgenteAsync(
                        refLocal.JobId, cancelacion, apiBaseUrlOverride, apiKeyOverride).ConfigureAwait(false);
                }
                else if (!string.IsNullOrWhiteSpace(refLocal.IdempotencyKey))
                {
                    estado = await SriComprobantesApiClient.ConsultarEstadoTrabajoPorIdempotencyAsync(
                        refLocal.IdempotencyKey, cancelacion, apiBaseUrlOverride, apiKeyOverride).ConfigureAwait(false);
                    if (estado != null && estado.Ok && !string.IsNullOrWhiteSpace(estado.JobId))
                    {
                        refLocal.JobId = estado.JobId;
                        GuardarReferenciaAgenteRenta(raiz, refLocal);
                    }
                }

                if (estado == null || !estado.Ok)
                    return new ResultadoRecuperacionRentaDto { Recuperado = false, Mensaje = anioFiscal + ": no se pudo consultar estado del trabajo en la API." };

                string st = (estado.Estado ?? string.Empty).Trim().ToUpperInvariant();
                if (st == "PENDIENTE" || st == "ASIGNADO" || st == "EN_PROCESO")
                {
                    return new ResultadoRecuperacionRentaDto
                    {
                        Recuperado = true,
                        EnCurso = true,
                        Exitoso = false,
                        EstadoJob = st,
                        Mensaje = anioFiscal + ": trabajo " + estado.JobId + " en progreso (" + st + ")."
                    };
                }

                bool esCompletado = st == "COMPLETADO";
                bool esFallidoConDocs = st == "FALLIDO" && estado.DocumentReferences != null && estado.DocumentReferences.Count > 0;
                if (!esCompletado && !esFallidoConDocs)
                {
                    return new ResultadoRecuperacionRentaDto
                    {
                        Recuperado = true,
                        EnCurso = false,
                        Exitoso = false,
                        EstadoJob = st,
                        Mensaje = anioFiscal + ": trabajo " + estado.JobId + " terminó en " + st
                            + (!string.IsNullOrWhiteSpace(estado.ErrorMessage) ? " (" + estado.ErrorMessage + ")." : ".")
                    };
                }

                string rucSync = !string.IsNullOrWhiteSpace(refLocal.RucConsulta) ? refLocal.RucConsulta : rucConsulta;
                string carpetaAppData = Path.Combine(raiz, "App_Data", "SriRecibidos");
                var sync = await SriComprobantesApiClient.SincronizarDocumentosTrabajoAgenteAsync(
                    estado.JobId, rucSync, estado.DocumentReferences, carpetaAppData, cancelacion, apiBaseUrlOverride, apiKeyOverride).ConfigureAwait(false);

                var extraidos = RentaDocumentosGeneracionService.ObtenerRetencionesRentaPorEjercicio(clienteId, rucSync, anioFiscal, raiz);
                int docsRenta = extraidos.Select(x => x.NumeroAutorizacion).Where(a => !string.IsNullOrWhiteSpace(a)).Distinct(StringComparer.OrdinalIgnoreCase).Count();

                if (esCompletado && sync.ErroresDescarga == 0)
                {
                    refLocal.Sincronizado = true;
                    GuardarReferenciaAgenteRenta(raiz, refLocal);
                    RegistrarConsultaExtraccion(ordenId, anioFiscal, raiz);
                    return new ResultadoRecuperacionRentaDto
                    {
                        Recuperado = true,
                        EnCurso = false,
                        Exitoso = true,
                        EstadoJob = st,
                        XmlNuevos = sync.Sincronizados,
                        XmlDuplicados = sync.DuplicadosOmitidos,
                        ComprobantesRenta = docsRenta,
                        Mensaje = anioFiscal + ": " + docsRenta + " comprobante(s) de Renta recuperados (XML nuevos: " + sync.Sincronizados + ", existentes: " + sync.DuplicadosOmitidos + ")."
                    };
                }

                return new ResultadoRecuperacionRentaDto
                {
                    Recuperado = true,
                    EnCurso = false,
                    Exitoso = false,
                    EsParcial = !esCompletado,
                    EstadoJob = st,
                    XmlNuevos = sync.Sincronizados,
                    XmlDuplicados = sync.DuplicadosOmitidos,
                    ComprobantesRenta = docsRenta,
                    Mensaje = anioFiscal + ": recuperación parcial (" + docsRenta + " comprobante(s) de Renta, XML nuevos: " + sync.Sincronizados + ", errores descarga: " + sync.ErroresDescarga + ")."
                        + (!string.IsNullOrWhiteSpace(estado.ErrorMessage) ? " " + estado.ErrorMessage : string.Empty)
                };
            }
            finally
            {
                RecuperacionesAgenteEnCurso.TryRemove(lockKey, out _);
            }
        }

        private static async Task ConsultarEjerciciosSriAgenteAsync(
            ContextoOrdenRentaFlujoDto ctx,
            string rucConsulta,
            int usuarioSolicitanteId,
            SriConsultaPeticion peticion,
            string raiz,
            string claveEstado,
            CancellationToken cancelacion)
        {
            var resultados = new List<string>();
            string carpetaAppData = Path.Combine(raiz, "App_Data", "SriRecibidos");
            try
            {
                DateTime hoy = DateTime.Today;
                foreach (int anio in ctx.Periodos.Distinct().OrderByDescending(a => a))
                {
                    cancelacion.ThrowIfCancellationRequested();
                    if (anio > hoy.Year)
                    {
                        resultados.Add(anio + ": el ejercicio aún no comienza.");
                        continue;
                    }

                    int ultimoMes = anio == hoy.Year ? hoy.Month : 12;
                    var periodos = Enumerable.Range(1, ultimoMes).Select(m => Tuple.Create(anio, m)).ToList();
                    string avances = resultados.Count == 0 ? string.Empty : string.Join(" · ", resultados) + " · ";
                    HttpRuntime.Cache.Insert(claveEstado, avances + "Encolando retenciones Renta " + anio + " en agente SRI…");

                    string idempotencyKey = string.Format(
                        CultureInfo.InvariantCulture,
                        "crm-s{0}-ord{1}-c{2}-{3}",
                        ctx.ServicioId,
                        ctx.OrdenId,
                        ctx.ClienteId,
                        string.Join("_", periodos.Select(p => p.Item1.ToString(CultureInfo.InvariantCulture) + p.Item2.ToString("00", CultureInfo.InvariantCulture))));

                    var enq = await SriComprobantesApiClient.EncolarTrabajoAgenteAsync(
                        ctx.ServicioId,
                        ctx.OrdenId,
                        ctx.ClienteId,
                        usuarioSolicitanteId,
                        peticion,
                        periodos,
                        cancelacion,
                        idempotencyKey).ConfigureAwait(false);

                    if (!enq.Aceptado || string.IsNullOrWhiteSpace(enq.JobId))
                    {
                        resultados.Add(anio + ": no se pudo encolar en el agente SRI (" + enq.Mensaje + ").");
                        break;
                    }

                    var refTrabajo = new ReferenciaTrabajoAgenteRentaDto
                    {
                        JobId = enq.JobId,
                        ServicioId = ctx.ServicioId,
                        OrdenId = ctx.OrdenId,
                        ClienteId = ctx.ClienteId,
                        AnioFiscal = anio,
                        RucConsulta = rucConsulta,
                        IdempotencyKey = idempotencyKey,
                        FechaEncoladoUtc = DateTime.UtcNow,
                        Sincronizado = false
                    };
                    GuardarReferenciaAgenteRenta(raiz, refTrabajo);

                    HttpRuntime.Cache.Insert(claveEstado, avances + "Esperando ejecución del agente SRI para " + anio + " (Job " + enq.JobId + ")…");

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
                        string det = ultimoEstado != null && !string.IsNullOrWhiteSpace(ultimoEstado.ErrorMessage)
                            ? ultimoEstado.ErrorMessage
                            : "el agente no completó la consulta dentro del tiempo esperado.";
                        resultados.Add(anio + ": " + det);
                        break;
                    }

                    var sync = await SriComprobantesApiClient.SincronizarDocumentosTrabajoAgenteAsync(
                        enq.JobId, rucConsulta, ultimoEstado.DocumentReferences, carpetaAppData, cancelacion).ConfigureAwait(false);

                    if (esCompletado && sync.ErroresDescarga == 0)
                    {
                        refTrabajo.Sincronizado = true;
                        GuardarReferenciaAgenteRenta(raiz, refTrabajo);
                        RegistrarConsultaExtraccion(ctx.OrdenId, anio, raiz);
                    }

                    var extraidosRenta = RentaDocumentosGeneracionService.ObtenerRetencionesRentaPorEjercicio(ctx.ClienteId, rucConsulta, anio, raiz);
                    int docsRenta = extraidosRenta.Select(x => x.NumeroAutorizacion).Where(a => !string.IsNullOrWhiteSpace(a)).Distinct(StringComparer.OrdinalIgnoreCase).Count();

                    if (!esCompletado)
                    {
                        resultados.Add(anio + ": consulta parcial en agente (" + sync.Sincronizados + " XML nuevo(s), " + docsRenta + " comprobante(s) de Renta). "
                            + (!string.IsNullOrWhiteSpace(ultimoEstado.ErrorMessage) ? ultimoEstado.ErrorMessage : "Quedaron períodos pendientes."));
                        break;
                    }

                    resultados.Add(anio + ": " + docsRenta + " comprobante(s) de Renta en XML (agente: " + sync.Sincronizados + " nuevo(s), " + sync.DuplicadosOmitidos + " existente(s)).");
                }
            }
            catch (OperationCanceledException) when (cancelacion.IsCancellationRequested)
            {
                resultados.Add("Consulta interrumpida. Vuelva a consultar las retenciones.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Consulta agente retenciones Renta SRI, orden {0}: {1}.", ctx.OrdenId, ex.GetType().Name);
                resultados.Add("La consulta se interrumpió. Los archivos ya descargados quedan disponibles.");
            }
            finally
            {
                HttpRuntime.Cache.Insert(claveEstado, string.Join(" · ", resultados), null, DateTime.UtcNow.AddHours(2), System.Web.Caching.Cache.NoSlidingExpiration);
                ConsultasActivas.TryRemove(ctx.ClienteId, out _);
            }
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
                ORDER BY CASE WHEN LTRIM(RTRIM(NombreUsuario)) = @ruc THEN 0
                              WHEN LEN(@ruc) = 10 AND LTRIM(RTRIM(NombreUsuario)) = (@ruc + '001') THEN 1
                              ELSE 2 END,
                         CASE WHEN Institucion = @institucion THEN 0 ELSE 1 END, sec DESC", cn))
            {
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                cmd.Parameters.Add("@ruc", SqlDbType.VarChar, 13).Value = ruc;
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

        private static async Task ConsultarEjerciciosSri(ContextoOrdenRentaFlujoDto ctx, string rucConsulta, Uri api, SriConsultaPeticion peticion,
            string raiz, string claveEstado, CancellationToken cancelacion)
        {
            var resultados = new List<string>();
            try
            {
                DateTime hoy = DateTime.Today;
                foreach (int anio in ctx.Periodos.Distinct().OrderByDescending(a => a))
                {
                    cancelacion.ThrowIfCancellationRequested();
                    if (anio > hoy.Year)
                    {
                        resultados.Add(anio + ": el ejercicio aún no comienza.");
                        continue;
                    }
                    string avances = resultados.Count == 0 ? string.Empty : string.Join(" · ", resultados) + " · ";
                    HttpRuntime.Cache.Insert(claveEstado, avances + "Consultando retenciones del ejercicio " + anio + "…");
                    int ultimoMes = anio == hoy.Year ? hoy.Month : 12;
                    var respuesta = await SriComprobantesApiClient.ConsultarRetencionesPorEjercicioAsync(api, peticion, anio, ultimoMes, cancelacion)
                        .ConfigureAwait(false);
                    if (respuesta.EsErrorCredenciales)
                    {
                        resultados.Add(anio + ": el SRI rechazó las credenciales. Se detuvo la consulta.");
                        break;
                    }
                    if (respuesta.EsSesionExpirada)
                    {
                        resultados.Add(anio + ": la sesión en el portal del SRI expiró. Vuelva a intentar la consulta.");
                        break;
                    }
                    if (respuesta.EsBloqueoTemporal)
                    {
                        resultados.Add(anio + ": el portal del SRI indicó un bloqueo temporal de la cuenta. Intente nuevamente más tarde.");
                        break;
                    }
                    if (!string.IsNullOrWhiteSpace(respuesta.RUC) && !IdentificacionesEquivalentes(respuesta.RUC, rucConsulta))
                    {
                        resultados.Add(anio + ": el RUC devuelto por el SRI no coincide con el cliente de la orden.");
                        break;
                    }

                    string rucAlmacenamiento = !string.IsNullOrWhiteSpace(respuesta.RUC) && IdentificacionesEquivalentes(respuesta.RUC, rucConsulta)
                        ? respuesta.RUC.Trim()
                        : rucConsulta;
                    int documentos = ConsolidarXmlRetenciones(respuesta.Comprobantes, rucAlmacenamiento, anio, out int sinXml);

                    if (respuesta.RequiereVerificacionManual)
                    {
                        resultados.Add(anio + ": el portal del SRI requiere verificación manual (CAPTCHA). Los períodos no completados quedan pendientes."
                            + (documentos > 0 ? " Se conservaron " + documentos + " comprobante(s) de Renta de períodos completados." : string.Empty));
                        break;
                    }

                    if (!respuesta.Exitoso)
                    {
                        resultados.Add(anio + (respuesta.CodigoEstadoHttp == (int)HttpStatusCode.GatewayTimeout
                            ? ": el portal del SRI no respondió a tiempo."
                            : ": el servicio de consulta del SRI no completó el ejercicio.")
                            + (documentos > 0 ? " Se guardaron " + documentos + " comprobante(s) de Renta." : string.Empty));
                        break;
                    }

                    if (sinXml == 0)
                        RegistrarConsultaExtraccion(ctx.OrdenId, anio, raiz);

                    resultados.Add(anio + ": " + documentos + " comprobante(s) de Renta en XML"
                        + (sinXml > 0 ? " · " + sinXml + " comprobante(s) sin XML accesible desde el servidor" : string.Empty) + ".");
                }
            }
            catch (OperationCanceledException) when (cancelacion.IsCancellationRequested)
            {
                resultados.Add("Consulta interrumpida. Vuelva a consultar las retenciones.");
            }
            catch (OperationCanceledException)
            {
                resultados.Add("El servicio de consulta del SRI agotó el tiempo de espera. Los archivos ya descargados quedan disponibles.");
            }
            catch (HttpRequestException)
            {
                resultados.Add("No se pudo conectar con el servicio de consulta del SRI configurado en el servidor.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Consulta de retenciones SRI, orden {0}: {1}.", ctx.OrdenId, ex.GetType().Name);
                resultados.Add("La consulta se interrumpió. Los archivos ya descargados quedan disponibles.");
            }
            finally
            {
                HttpRuntime.Cache.Insert(claveEstado, string.Join(" · ", resultados), null, DateTime.UtcNow.AddHours(2), System.Web.Caching.Cache.NoSlidingExpiration);
                ConsultasActivas.TryRemove(ctx.ClienteId, out _);
            }
        }

        private static int ConsolidarXmlRetenciones(IEnumerable<SriComprobante> comprobantes, string ruc, int anio, out int sinXml)
        {
            string destino = SriComprobantesXmlCache.ObtenerDirectorioTrabajo(ruc);
            int cantidad = 0;
            sinXml = 0;
            var autorizaciones = new HashSet<string>(StringComparer.Ordinal);
            foreach (var comprobante in comprobantes)
            {
                string autorizacion = comprobante.NumeroAutorizacion;
                if (string.IsNullOrEmpty(autorizacion) || autorizacion.Length != 49 || autorizacion.Any(c => c < '0' || c > '9')
                    || !Uri.TryCreate(comprobante.XmlLink, UriKind.Absolute, out Uri referencia) || !referencia.IsFile || referencia.IsUnc
                    || !string.Equals(Path.GetFileName(referencia.LocalPath), autorizacion + ".xml", StringComparison.OrdinalIgnoreCase))
                {
                    sinXml++;
                    continue;
                }

                if (autorizaciones.Contains(autorizacion))
                    continue;

                string archivo = referencia.LocalPath;
                try
                {
                    var filas = RentaDocumentosGeneracionService.ExtraerRetencionesRentaDesdeXmlContenido(
                        File.ReadAllText(archivo), autorizacion, ruc, anio);
                    if (filas.Count == 0)
                        continue;

                    string copia = Path.Combine(destino, autorizacion + ".xml");
                    SriComprobantesApiClient.CopiarXmlCacheConAutocuracion(archivo, copia);
                    autorizaciones.Add(autorizacion);
                    cantidad++;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Xml.XmlException)
                {
                    sinXml++;
                }
            }
            return cantidad;
        }

        public static EstadoRetencionesEjercicioDto ObtenerEstadoEjercicio(
            int ordenId,
            int ventaId,
            int clienteId,
            string ruc,
            int anioFiscal,
            List<DocContableRentaDto> docsExistentes = null,
            string raizAplicacion = null,
            int servicioId = 0)
        {
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            bool limpiado = ordenId > 0 && ExisteMarcaLimpieza(ordenId, anioFiscal, raiz);
            var extraidos = limpiado
                ? new List<ComprobanteRetencionRentaDto>()
                : RentaDocumentosGeneracionService.ObtenerRetencionesRentaPorEjercicio(clienteId, ruc, anioFiscal, raiz).ToList();

            if (servicioId > 0 && ordenId > 0)
            {
                var importadas = RentaRetencionesImportacionService.LeerImportadasComoDto(ordenId, servicioId, anioFiscal, raiz);
                if (importadas.Count > 0)
                {
                    var conteoExistentes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    foreach (var x in extraidos)
                    {
                        string k = ClaveLineaDeduplicacion(x);
                        int cur;
                        conteoExistentes.TryGetValue(k, out cur);
                        conteoExistentes[k] = cur + 1;
                    }

                    var conteoImportadas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    foreach (var imp in importadas)
                    {
                        string k = ClaveLineaDeduplicacion(imp);
                        int curImp;
                        conteoImportadas.TryGetValue(k, out curImp);
                        curImp++;
                        conteoImportadas[k] = curImp;

                        int curExt;
                        conteoExistentes.TryGetValue(k, out curExt);
                        if (curImp > curExt)
                            extraidos.Add(imp);
                    }
                }
            }

            extraidos = extraidos
                .OrderBy(r => r.FechaEmision)
                .ThenBy(r => r.NumeroComprobante)
                .ToList();

            var filas = new List<RetencionFilaRevisionDto>();
            var inconsistencias = new List<string>();

            for (int i = 0; i < extraidos.Count; i++)
            {
                var r = extraidos[i];
                var obs = new List<string>();
                if (string.IsNullOrWhiteSpace(r.NumeroComprobante)) obs.Add("Sin N.° comprobante");
                if (string.IsNullOrWhiteSpace(r.NumeroAutorizacion)) obs.Add("Sin N.° autorización");
                bool fechaValidaEjercicio = r.FechaEmision != DateTime.MinValue
                    && (r.FechaEmision.Year == anioFiscal
                        || (r.FechaEmision.Year == anioFiscal + 1 && r.FechaEmision.Month == 1));
                if (!fechaValidaEjercicio) obs.Add("Fecha fuera de ejercicio");
                if (string.IsNullOrWhiteSpace(r.RucAgente)) obs.Add("Sin RUC agente");
                if (r.BaseImponible < 0m) obs.Add("Base imponible negativa");
                if (r.PorcentajeRetencion < 0m) obs.Add("Porcentaje negativo");
                if (r.ValorRetenido < 0m)
                {
                    obs.Add("Valor retenido negativo");
                }
                else if (r.ValorRetenido == 0m)
                {
                    decimal esperado = decimal.Round(r.BaseImponible * r.PorcentajeRetencion / 100m, 2);
                    if (r.PorcentajeRetencion > 0m && esperado > 0.01m)
                        obs.Add("Valor retenido = 0 inconsistente con base y porcentaje");
                }

                bool inc = obs.Count > 0;
                if (inc)
                    inconsistencias.Add(string.Format(CultureInfo.InvariantCulture, "Reg. #{0} ({1}): {2}", i + 1, r.NumeroComprobante ?? "S/N", string.Join("; ", obs)));

                string obsFinal = inc
                    ? string.Join("; ", obs)
                    : (r.ValorRetenido == 0m ? "Informativa (retención 0%)" : "OK");

                filas.Add(new RetencionFilaRevisionDto
                {
                    Indice = i + 1,
                    NumeroComprobante = r.NumeroComprobante ?? string.Empty,
                    NumeroAutorizacion = r.NumeroAutorizacion ?? string.Empty,
                    FechaEmision = r.FechaEmision,
                    RucAgente = r.RucAgente ?? string.Empty,
                    BaseImponible = r.BaseImponible,
                    PorcentajeRetencion = r.PorcentajeRetencion,
                    ValorRetenido = r.ValorRetenido,
                    ObservacionValidacion = obsFinal,
                    TieneInconsistencia = inc,
                    Origen = string.IsNullOrWhiteSpace(r.Origen) ? "XML_SRI" : r.Origen,
                    RazonSocialAgente = r.RazonSocialAgente ?? string.Empty
                });
            }

            string huella = CalcularHuella(filas);
            var conf = LeerConfirmacion(ordenId, anioFiscal, raiz);
            bool confVigente = conf != null && string.Equals(conf.HuellaComprobantes, huella, StringComparison.OrdinalIgnoreCase);
            bool reqAct = conf != null && !confVigente;

            var docs = docsExistentes ?? RentaEmpresasFlujoService.ListarDocumentosContables(ordenId);
            var docExcel = docs.FirstOrDefault(d => d.CodigoTipo == "COMPROBANTES_RETENCION" && d.AnioFiscal == anioFiscal && !string.IsNullOrEmpty(d.RutaArchivo));

            string estVisual;
            string badgeCss;
            if (reqAct)
            {
                estVisual = EstadoRequiereActualizacion;
                badgeCss = "ref-badge-err";
            }
            else if (filas.Count == 0 && limpiado)
            {
                estVisual = EstadoPendienteExtraccion;
                badgeCss = "ref-badge-warn";
            }
            else if (docExcel != null && docExcel.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado)
            {
                estVisual = EstadoDocumentoValidado;
                badgeCss = "ref-badge-ok";
            }
            else if (docExcel != null && docExcel.EstadoRevision == RentaEmpresasFlujoService.EstadoEnRevision)
            {
                estVisual = EstadoDocumentoEnRevision;
                badgeCss = "h4-badge-rev";
            }
            else if (docExcel != null && confVigente)
            {
                estVisual = EstadoExcelGenerado;
                badgeCss = "ref-badge-ok";
            }
            else if (confVigente)
            {
                estVisual = EstadoConfirmadoAnalista;
                badgeCss = "ref-badge-ok";
            }
            else if (filas.Count > 0)
            {
                estVisual = EstadoPendienteConfirmacion;
                badgeCss = "h4-badge-load";
            }
            else
            {
                estVisual = TieneMarcaExtraccion(ordenId, anioFiscal, raiz) ? EstadoDatosExtraidos : EstadoPendienteExtraccion;
                badgeCss = "ref-badge-warn";
            }

            return new EstadoRetencionesEjercicioDto
            {
                AnioFiscal = anioFiscal,
                LineasExcel = extraidos,
                Comprobantes = filas,
                CantidadComprobantes = filas.Select(IdentidadComprobante).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                TotalBaseImponible = decimal.Round(filas.Sum(x => x.BaseImponible), 2),
                TotalRetenciones = decimal.Round(filas.Sum(x => x.ValorRetenido), 2),
                InconsistenciasCount = inconsistencias.Count,
                Inconsistencias = inconsistencias,
                HuellaActual = huella,
                Confirmacion = conf,
                ConfirmacionVigente = confVigente,
                RequiereActualizacion = reqAct,
                DocumentoExcel = docExcel,
                EstadoVisual = estVisual,
                BadgeCss = badgeCss
            };
        }

        public static void RegistrarConsultaExtraccion(int ordenId, int anioFiscal, string raizAplicacion = null)
        {
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            string pLimpieza = RutaLimpieza(ordenId, anioFiscal, raiz);
            if (File.Exists(pLimpieza))
                File.Delete(pLimpieza);
            string p = Path.Combine(CarpetaRetenciones(ordenId, raiz), "extraccion_" + anioFiscal.ToString(CultureInfo.InvariantCulture) + ".flag");
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            File.WriteAllText(p, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), Encoding.UTF8);
        }

        public static ConfirmacionRetencionesEjercicioDto ConfirmarRetencionesEjercicio(
            ContextoOrdenRentaFlujoDto ctx,
            int anioFiscal,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion = null)
        {
            if (ctx == null) throw new InvalidOperationException("Contexto de orden no válido.");
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            var estado = ObtenerEstadoEjercicio(ctx.OrdenId, ctx.VentaId, ctx.ClienteId, ctx.Ruc, anioFiscal, null, raiz, ctx.ServicioId);
            if (!estado.PuedeConfirmar)
                throw new InvalidOperationException("No existen comprobantes de retención IR extraídos para confirmar en el ejercicio " + anioFiscal + ".");

            var conf = new ConfirmacionRetencionesEjercicioDto
            {
                OrdenId = ctx.OrdenId,
                VentaId = ctx.VentaId,
                ClienteId = ctx.ClienteId,
                ServicioId = ctx.ServicioId,
                AnioFiscal = anioFiscal,
                UsuarioId = usuarioId,
                UsuarioNombre = usuarioNombre ?? string.Empty,
                FechaConfirmacionUtc = DateTime.UtcNow,
                CantidadComprobantes = estado.CantidadComprobantes,
                TotalBaseImponible = estado.TotalBaseImponible,
                TotalRetenciones = estado.TotalRetenciones,
                HuellaComprobantes = estado.HuellaActual,
                RegistrosIds = estado.Comprobantes
                    .Select(IdentidadComprobante)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList()
            };

            string p = RutaConfirmacion(ctx.OrdenId, anioFiscal, raiz);
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            File.WriteAllText(p, JsonConvert.SerializeObject(conf, Formatting.Indented), Encoding.UTF8);
            return conf;
        }

        public static int GenerarExcelConfirmadoEjercicio(
            ContextoOrdenRentaFlujoDto ctx,
            int anioFiscal,
            decimal? valorDeclarado857,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion = null)
        {
            if (ctx == null) throw new InvalidOperationException("Contexto de orden no válido.");
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            var estado = ObtenerEstadoEjercicio(ctx.OrdenId, ctx.VentaId, ctx.ClienteId, ctx.Ruc, anioFiscal, null, raiz, ctx.ServicioId);
            if (estado.RequiereActualizacion)
                throw new InvalidOperationException("Los comprobantes del ejercicio " + anioFiscal + " cambiaron después de la confirmación. Confirme nuevamente antes de generar el Excel.");
            if (!estado.ConfirmacionVigente)
                throw new InvalidOperationException("Debe confirmar las retenciones del ejercicio " + anioFiscal + " antes de generar el archivo Excel.");

            return RentaDocumentosGeneracionService.GenerarYGuardarDetalleRetencionesExcel(
                ctx, anioFiscal, estado.LineasExcel, valorDeclarado857, usuarioId, usuarioNombre, raiz);
        }

        public static ResultadoLimpiezaRetencionesDto LimpiarRetencionesOrden(
            ContextoOrdenRentaFlujoDto ctx,
            string raizAplicacion = null)
        {
            if (ctx == null || ctx.OrdenId <= 0)
                throw new InvalidOperationException("Contexto de orden no válido.");
            if (ctx.ClienteId > 0 && ConsultaEnCurso(ctx.ClienteId))
                throw new InvalidOperationException("Espere a que termine la consulta al SRI antes de limpiar las retenciones.");

            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            var res = new ResultadoLimpiezaRetencionesDto();
            var periodos = (ctx.Periodos ?? new List<int>()).Where(a => a > 0).Distinct().ToList();

            foreach (int anio in periodos)
            {
                var estadoActual = ObtenerEstadoEjercicio(ctx.OrdenId, ctx.VentaId, ctx.ClienteId, ctx.Ruc, anio, null, raiz, ctx.ServicioId);
                res.XmlSriEliminados += estadoActual.Comprobantes.Count(c =>
                    string.IsNullOrWhiteSpace(c.Origen)
                    || string.Equals(c.Origen, "XML_SRI", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(c.Origen, "GTINGRESORETE", StringComparison.OrdinalIgnoreCase));

                if (ctx.ServicioId > 0 && RentaRetencionesImportacionService.LimpiarImportadasEjercicio(ctx.OrdenId, ctx.ServicioId, anio, raiz))
                    res.ArchivosImportadosEliminados++;

                string pConf = RutaConfirmacion(ctx.OrdenId, anio, raiz);
                if (File.Exists(pConf))
                {
                    File.Delete(pConf);
                    res.ConfirmacionesEliminadas++;
                }

                string pFlag = Path.Combine(CarpetaRetenciones(ctx.OrdenId, raiz), "extraccion_" + anio.ToString(CultureInfo.InvariantCulture) + ".flag");
                if (File.Exists(pFlag))
                {
                    File.Delete(pFlag);
                    res.FlagsEliminados++;
                }

                string pLimp = RutaLimpieza(ctx.OrdenId, anio, raiz);
                Directory.CreateDirectory(Path.GetDirectoryName(pLimp));
                File.WriteAllText(pLimp, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), Encoding.UTF8);
            }

            return res;
        }

        private static string RutaLimpieza(int ordenId, int anioFiscal, string raiz)
        {
            return Path.Combine(CarpetaRetenciones(ordenId, raiz), "limpieza_" + anioFiscal.ToString(CultureInfo.InvariantCulture) + ".flag");
        }

        private static bool ExisteMarcaLimpieza(int ordenId, int anioFiscal, string raiz)
        {
            return File.Exists(RutaLimpieza(ordenId, anioFiscal, raiz));
        }

        private static string ClaveLineaDeduplicacion(ComprobanteRetencionRentaDto item)
        {
            string idComp = string.IsNullOrWhiteSpace(item.NumeroAutorizacion)
                ? ((item.RucAgente ?? string.Empty).Trim() + "|" + (item.NumeroComprobante ?? string.Empty).Trim())
                : item.NumeroAutorizacion.Trim();
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0}|{1}|{2:0.00}|{3:0.00}|{4:0.00}",
                idComp,
                (item.CodigoRetencion ?? string.Empty).Trim(),
                item.BaseImponible,
                item.PorcentajeRetencion,
                item.ValorRetenido);
        }

        private static string IdentidadComprobante(RetencionFilaRevisionDto fila)
        {
            return string.IsNullOrWhiteSpace(fila.NumeroAutorizacion)
                ? fila.RucAgente + "|" + fila.NumeroComprobante : fila.NumeroAutorizacion;
        }

        public static ConfirmacionRetencionesEjercicioDto ObtenerConfirmacionVigente(
            int ordenId,
            int ventaId,
            int clienteId,
            string ruc,
            int anioFiscal,
            string raizAplicacion = null)
        {
            var est = ObtenerEstadoEjercicio(ordenId, ventaId, clienteId, ruc, anioFiscal, null, raizAplicacion);
            return est.ConfirmacionVigente ? est.Confirmacion : null;
        }

        private static ConfirmacionRetencionesEjercicioDto LeerConfirmacion(int ordenId, int anioFiscal, string raiz)
        {
            string p = RutaConfirmacion(ordenId, anioFiscal, raiz);
            if (!File.Exists(p)) return null;
            try { return JsonConvert.DeserializeObject<ConfirmacionRetencionesEjercicioDto>(File.ReadAllText(p, Encoding.UTF8)); }
            catch { return null; }
        }

        private static bool TieneMarcaExtraccion(int ordenId, int anioFiscal, string raiz)
        {
            string p = Path.Combine(CarpetaRetenciones(ordenId, raiz), "extraccion_" + anioFiscal.ToString(CultureInfo.InvariantCulture) + ".flag");
            return File.Exists(p);
        }

        private static string CarpetaRetenciones(int ordenId, string raiz)
        {
            return Path.Combine(raiz, "Documentos", "OrdenesDevoluciones", ordenId.ToString(CultureInfo.InvariantCulture), "RETENCIONES");
        }

        private static string RutaConfirmacion(int ordenId, int anioFiscal, string raiz)
        {
            return Path.Combine(CarpetaRetenciones(ordenId, raiz), "confirmacion_" + anioFiscal.ToString(CultureInfo.InvariantCulture) + ".json");
        }

        private static string CalcularHuella(List<RetencionFilaRevisionDto> filas)
        {
            var sb = new StringBuilder();
            foreach (var f in filas)
            {
                sb.Append(f.NumeroComprobante).Append('|')
                  .Append(f.NumeroAutorizacion).Append('|')
                  .Append(f.FechaEmision.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append('|')
                  .Append(f.RucAgente).Append('|')
                  .Append(f.BaseImponible.ToString("0.00", CultureInfo.InvariantCulture)).Append('|')
                  .Append(f.PorcentajeRetencion.ToString("0.00", CultureInfo.InvariantCulture)).Append('|')
                  .Append(f.ValorRetenido.ToString("0.00", CultureInfo.InvariantCulture)).Append('\n');
            }
            return CalcularSha256(sb.ToString());
        }

        private static string CalcularSha256(string texto)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(texto));
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
