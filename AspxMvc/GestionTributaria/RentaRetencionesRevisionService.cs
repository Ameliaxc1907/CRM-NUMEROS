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
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;
using AspxMvc.Clases;
using Newtonsoft.Json;

namespace AspxMvc.GestionTributaria
{
    public sealed class RetencionFilaRevisionDto
    {
        internal string ClaveAjuste { get; set; }
        internal decimal BaseOriginal { get; set; }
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
        internal Dictionary<string, decimal> AjustesBase { get; set; }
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
        public bool PuedeConfirmar { get { return CantidadComprobantes > 0 && InconsistenciasCount == 0; } }
        public bool PuedeEditarBase { get { return CantidadComprobantes > 0 && (DocumentoExcel == null || DocumentoExcel.EstadoRevision != RentaEmpresasFlujoService.EstadoValidado); } }
        public bool PuedeGenerarExcel { get { return ConfirmacionVigente && InconsistenciasCount == 0 && (DocumentoExcel == null || DocumentoExcel.EstadoRevision != RentaEmpresasFlujoService.EstadoValidado); } }
    }

    public static class RentaRetencionesRevisionService
    {
        private static readonly ConcurrentDictionary<int, byte> ConsultasActivas = new ConcurrentDictionary<int, byte>();
        private static readonly object BloqueoAjustesBase = new object();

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

        internal static void IniciarConsultaSri(ContextoOrdenRentaFlujoDto ctx, string raiz)
        {
            if (ctx.Periodos.Count == 0)
                throw new InvalidOperationException("La orden no tiene ejercicios fiscales para consultar.");
            if (!ConsultaIdentificacionService.EsRucValido(ctx.Ruc))
                throw new InvalidOperationException("El cliente debe tener un RUC válido para consultar retenciones.");
            Uri api = SriComprobantesApiClient.ObtenerApiRetenciones();

            if (!ConsultasActivas.TryAdd(ctx.ClienteId, 0))
                return;

            string claveEstado = "RentaRetencionesSri:" + ctx.OrdenId;
            bool encolada = false;
            try
            {
                var peticion = ObtenerPeticionSri(ctx.ClienteId, ctx.Ruc);
                HttpRuntime.Cache.Insert(claveEstado, "Iniciando la consulta al SRI…");
                HostingEnvironment.QueueBackgroundWorkItem(token => ConsultarEjerciciosSri(ctx, api, peticion, raiz, claveEstado, token));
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

        private static async Task ConsultarEjerciciosSri(ContextoOrdenRentaFlujoDto ctx, Uri api, SriConsultaPeticion peticion,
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
                    if (respuesta.RequiereVerificacionManual)
                    {
                        resultados.Add(anio + ": el portal del SRI requiere completar una verificación manual. La búsqueda se detuvo.");
                        break;
                    }
                    if (!string.IsNullOrWhiteSpace(respuesta.RUC) && !string.Equals(respuesta.RUC.Trim(), ctx.Ruc, StringComparison.Ordinal))
                    {
                        resultados.Add(anio + ": el RUC devuelto por el SRI no coincide con el cliente de la orden.");
                        break;
                    }

                    int documentos = ConsolidarXmlRetenciones(respuesta.Comprobantes, ctx.Ruc, anio, out int sinXml);
                    if (!respuesta.Exitoso)
                    {
                        resultados.Add(anio + (respuesta.CodigoEstadoHttp == (int)HttpStatusCode.GatewayTimeout
                            ? ": el portal del SRI no respondió a tiempo."
                            : ": la automatización de IVA no completó la consulta.")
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
                resultados.Add("La automatización de IVA agotó el tiempo de espera. Los archivos ya descargados quedan disponibles.");
            }
            catch (HttpRequestException)
            {
                resultados.Add("No se pudo conectar con la automatización de IVA configurada en el servidor.");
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
                    if (!File.Exists(copia))
                    {
                        try { File.Copy(archivo, copia); }
                        catch (IOException) when (File.Exists(copia)) { }
                    }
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
            string raizAplicacion = null)
        {
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            var extraidos = RentaDocumentosGeneracionService.ObtenerRetencionesRentaPorEjercicio(clienteId, ruc, anioFiscal, raiz)
                .OrderBy(r => r.FechaEmision)
                .ThenBy(r => r.NumeroComprobante)
                .ToList();

            var filas = new List<RetencionFilaRevisionDto>();
            var inconsistencias = new List<string>();
            var ajustes = LeerAjustesBase(ordenId, anioFiscal, raiz);
            var repeticiones = new Dictionary<string, int>(StringComparer.Ordinal);

            for (int i = 0; i < extraidos.Count; i++)
            {
                var r = extraidos[i];
                string datosLinea = JsonConvert.SerializeObject(new object[] {
                    r.NumeroAutorizacion, r.NumeroComprobante, r.FechaEmision, r.RucAgente,
                    r.BaseImponible, r.PorcentajeRetencion, r.ValorRetenido
                });
                repeticiones.TryGetValue(datosLinea, out int repeticion);
                repeticiones[datosLinea] = repeticion + 1;
                string claveAjuste = CalcularSha256(datosLinea + "|" + repeticion.ToString(CultureInfo.InvariantCulture));
                decimal baseOriginal = r.BaseImponible;
                if (ajustes.TryGetValue(claveAjuste, out decimal baseAjustada))
                    r.BaseImponible = baseAjustada;
                var obs = new List<string>();
                if (string.IsNullOrWhiteSpace(r.NumeroComprobante)) obs.Add("Sin N.° comprobante");
                if (string.IsNullOrWhiteSpace(r.NumeroAutorizacion)) obs.Add("Sin N.° autorización");
                if (r.FechaEmision == DateTime.MinValue || r.FechaEmision.Year != anioFiscal) obs.Add("Fecha fuera de ejercicio");
                if (string.IsNullOrWhiteSpace(r.RucAgente)) obs.Add("Sin RUC agente");
                if (r.ValorRetenido <= 0m) obs.Add("Valor retenido <= 0");
                if (r.BaseImponible < 0m) obs.Add("Base imponible negativa");

                bool inc = obs.Count > 0;
                if (inc)
                    inconsistencias.Add(string.Format(CultureInfo.InvariantCulture, "Reg. #{0} ({1}): {2}", i + 1, r.NumeroComprobante ?? "S/N", string.Join("; ", obs)));

                filas.Add(new RetencionFilaRevisionDto
                {
                    ClaveAjuste = claveAjuste,
                    BaseOriginal = baseOriginal,
                    Indice = i + 1,
                    NumeroComprobante = r.NumeroComprobante ?? string.Empty,
                    NumeroAutorizacion = r.NumeroAutorizacion ?? string.Empty,
                    FechaEmision = r.FechaEmision,
                    RucAgente = r.RucAgente ?? string.Empty,
                    BaseImponible = r.BaseImponible,
                    PorcentajeRetencion = r.PorcentajeRetencion,
                    ValorRetenido = r.ValorRetenido,
                    ObservacionValidacion = inc ? string.Join("; ", obs) : "OK",
                    TieneInconsistencia = inc
                });
            }

            string huella = CalcularHuella(filas);
            var conf = LeerConfirmacion(ordenId, anioFiscal, raiz);
            bool confVigente = conf != null && string.Equals(conf.HuellaComprobantes, huella, StringComparison.OrdinalIgnoreCase) && inconsistencias.Count == 0;
            bool reqAct = conf != null && !string.Equals(conf.HuellaComprobantes, huella, StringComparison.OrdinalIgnoreCase);

            var docs = docsExistentes ?? RentaEmpresasFlujoService.ListarDocumentosContables(ordenId);
            var docExcel = docs.FirstOrDefault(d => d.CodigoTipo == "COMPROBANTES_RETENCION" && d.AnioFiscal == anioFiscal && !string.IsNullOrEmpty(d.RutaArchivo));

            string estVisual;
            string badgeCss;
            if (reqAct)
            {
                estVisual = EstadoRequiereActualizacion;
                badgeCss = "ref-badge-err";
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
                AjustesBase = ajustes,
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

        internal static int GuardarAjustesBase(ContextoOrdenRentaFlujoDto ctx, int anio, string huella,
            Dictionary<string, string> cambios, string raiz)
        {
            if (cambios == null || cambios.Count == 0)
                return 0;

            lock (BloqueoAjustesBase)
            {
                var estado = ObtenerEstadoEjercicio(ctx.OrdenId, ctx.VentaId, ctx.ClienteId, ctx.Ruc, anio, null, raiz);
                if (!estado.PuedeEditarBase)
                    throw new InvalidOperationException("La base imponible de este ejercicio no está disponible para edición.");
                if (!string.Equals(estado.HuellaActual, huella, StringComparison.Ordinal))
                    throw new InvalidOperationException("Las retenciones cambiaron. Actualice la vista antes de guardar los ajustes.");

                var filas = estado.Comprobantes.ToDictionary(f => f.ClaveAjuste, StringComparer.Ordinal);
                var ajustes = estado.AjustesBase;
                foreach (var cambio in cambios)
                {
                    if (!filas.TryGetValue(cambio.Key, out var fila))
                        throw new InvalidOperationException("Uno de los comprobantes modificados no pertenece al ejercicio.");
                    string valor = (cambio.Value ?? string.Empty).Trim();
                    if (!Regex.IsMatch(valor, @"^[0-9]{1,12}([.,][0-9]{1,2})?\z", RegexOptions.CultureInvariant))
                        throw new InvalidOperationException("Ingrese una base imponible válida, con hasta dos decimales, para el comprobante " + fila.NumeroComprobante + ".");

                    decimal monto = decimal.Parse(valor.Replace(',', '.'), CultureInfo.InvariantCulture);
                    if (monto == fila.BaseOriginal)
                        ajustes.Remove(cambio.Key);
                    else
                        ajustes[cambio.Key] = monto;
                }

                string ruta = RutaAjustesBase(ctx.OrdenId, anio, raiz);
                Directory.CreateDirectory(Path.GetDirectoryName(ruta));
                string temporal = ruta + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllText(temporal, JsonConvert.SerializeObject(ajustes), Encoding.UTF8);
                    if (File.Exists(ruta))
                        File.Replace(temporal, ruta, null);
                    else
                        File.Move(temporal, ruta);
                }
                finally
                {
                    if (File.Exists(temporal))
                        File.Delete(temporal);
                }
                return cambios.Count;
            }
        }

        private static Dictionary<string, decimal> LeerAjustesBase(int ordenId, int anio, string raiz)
        {
            string ruta = RutaAjustesBase(ordenId, anio, raiz);
            if (!File.Exists(ruta))
                return new Dictionary<string, decimal>(StringComparer.Ordinal);

            // Permite reemplazar el archivo de forma atómica mientras una vista lo lee.
            using (var fs = File.Open(ruta, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            using (var reader = new StreamReader(fs, Encoding.UTF8))
                return JsonConvert.DeserializeObject<Dictionary<string, decimal>>(reader.ReadToEnd())
                    ?? new Dictionary<string, decimal>(StringComparer.Ordinal);
        }

        private static string RutaAjustesBase(int ordenId, int anio, string raiz)
        {
            return Path.Combine(raiz, "App_Data", "RentaRetenciones", ordenId.ToString(CultureInfo.InvariantCulture),
                "base_" + anio.ToString(CultureInfo.InvariantCulture) + ".json");
        }

        public static void RegistrarConsultaExtraccion(int ordenId, int anioFiscal, string raizAplicacion = null)
        {
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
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
            var estado = ObtenerEstadoEjercicio(ctx.OrdenId, ctx.VentaId, ctx.ClienteId, ctx.Ruc, anioFiscal, null, raiz);
            if (estado.CantidadComprobantes == 0)
                throw new InvalidOperationException("No existen comprobantes de retención IR extraídos para confirmar en el ejercicio " + anioFiscal + ".");
            if (estado.InconsistenciasCount > 0)
                throw new InvalidOperationException("Existen " + estado.InconsistenciasCount + " inconsistencias en los comprobantes del ejercicio " + anioFiscal + ". Corrija o depure la fuente antes de confirmar.");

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
            var estado = ObtenerEstadoEjercicio(ctx.OrdenId, ctx.VentaId, ctx.ClienteId, ctx.Ruc, anioFiscal, null, raiz);
            if (estado.RequiereActualizacion)
                throw new InvalidOperationException("Los comprobantes del ejercicio " + anioFiscal + " cambiaron después de la confirmación. Confirme nuevamente antes de generar el Excel.");
            if (!estado.ConfirmacionVigente)
                throw new InvalidOperationException("Debe confirmar las retenciones del ejercicio " + anioFiscal + " antes de generar el archivo Excel.");

            return RentaDocumentosGeneracionService.GenerarYGuardarDetalleRetencionesExcel(
                ctx, anioFiscal, estado.LineasExcel, valorDeclarado857, usuarioId, usuarioNombre, raiz);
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
