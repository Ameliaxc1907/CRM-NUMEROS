using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ExcelDataReader;
using Newtonsoft.Json;
using OfficeOpenXml;

namespace AspxMvc.GestionTributaria
{
    public sealed class ComprobanteRetencionImportadoDto
    {
        public int OrdenId { get; set; }
        public int ServicioId { get; set; }
        public int AnioFiscal { get; set; }
        public string NumeroComprobante { get; set; }
        public string NumeroAutorizacion { get; set; }
        public DateTime FechaEmision { get; set; }
        public string RucAgente { get; set; }
        public string RazonSocialAgente { get; set; }
        public string IdentificacionContribuyente { get; set; }
        public string CodigoImpuesto { get; set; }
        public string CodigoRetencion { get; set; }
        public string CodDocSustento { get; set; }
        public string NumDocSustento { get; set; }
        public decimal BaseImponible { get; set; }
        public decimal PorcentajeRetencion { get; set; }
        public decimal ValorRetenido { get; set; }
        public string Procedencia { get; set; }
        public string EstadoValidacion { get; set; }
        public string NombreArchivo { get; set; }
        public string HashContenido { get; set; }
        public int UsuarioId { get; set; }
        public string UsuarioNombre { get; set; }
        public DateTime FechaImportacionUtc { get; set; }
    }

    public sealed class ArchivoImportacionRetencionInput
    {
        public string NombreArchivo { get; set; }
        public byte[] Contenido { get; set; }
    }

    public sealed class ResultadoImportacionRetencionesDto
    {
        public int ServicioId { get; set; }
        public int TotalArchivos { get; set; }
        public int Incorporados { get; set; }
        public int DuplicadosOmitidos { get; set; }
        public int DetallesIvaOmitidos { get; set; }
        public int DetallesIsdOmitidos { get; set; }
        public int DetallesAmbiguosOmitidos { get; set; }
        public int Rechazados { get; set; }
        public int PendientesRevision { get; set; }
        public List<int> EjerciciosAfectados { get; set; } = new List<int>();
        public List<string> MensajesError { get; set; } = new List<string>();
        public List<string> Detalles { get; set; } = new List<string>();
    }

    /// <summary>
    /// Servicio reutilizable de lectura e importación masiva de comprobantes de retención
    /// de Impuesto a la Renta (código de impuesto 1) con clasificación por detalle tributario.
    /// Soporta comprobantes mixtos (Renta + IVA + ISD) sin rechazar el XML completo ni incorporar IVA/ISD.
    /// En archivos tabulares exige identificación explícita de impuesto o columnas separadas de Renta.
    /// No modifica Retención IVA ni realiza inserciones SQL directas.
    /// </summary>
    public static class RentaRetencionesImportacionService
    {
        public const int MaxArchivosPorLote = 100;
        public const int MaxEntradasPorZip = 500;
        public const long MaxTamanoArchivoBytes = 25L * 1024L * 1024L;
        public const long MaxTamanoZipDescomprimidoBytes = 100L * 1024L * 1024L;

        public const string ProcedenciaXml = "XML_IMPORTADO";
        public const string ProcedenciaZipXml = "ZIP_XML_IMPORTADO";
        public const string ProcedenciaExcel = "EXCEL_IMPORTADO";
        public const string ProcedenciaCsv = "CSV_IMPORTADO";
        public const string ProcedenciaTxt = "TXT_IMPORTADO";

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // ------------------------------------------------------------------
        // Adaptadores diferenciados por servicio (68 Empresas / 69 Naturales)
        // ------------------------------------------------------------------

        public static ResultadoImportacionRetencionesDto ImportarParaEmpresas(
            ContextoOrdenRentaFlujoDto ctx,
            IEnumerable<ArchivoImportacionRetencionInput> archivos,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion)
        {
            if (ctx == null)
                throw new InvalidOperationException("Contexto de orden de Empresas no válido.");
            if (ctx.ServicioId != OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId)
                throw new InvalidOperationException("La orden no corresponde a Reclamo de Renta Empresas (68).");
            return ImportarInterno(ctx, archivos, esPersonaNatural: false, usuarioId, usuarioNombre, raizAplicacion);
        }

        public static ResultadoImportacionRetencionesDto ImportarParaNaturales(
            ContextoOrdenRentaFlujoDto ctx,
            IEnumerable<ArchivoImportacionRetencionInput> archivos,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion)
        {
            if (ctx == null)
                throw new InvalidOperationException("Contexto de orden de Personas Naturales no válido.");
            if (ctx.ServicioId != OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId)
                throw new InvalidOperationException("La orden no corresponde a Reclamo de Renta Personas Naturales (69).");
            return ImportarInterno(ctx, archivos, esPersonaNatural: true, usuarioId, usuarioNombre, raizAplicacion);
        }

        // ------------------------------------------------------------------
        // Lectura aislada por OrdenId + ServicioId + AnioFiscal
        // ------------------------------------------------------------------

        public static List<ComprobanteRetencionRentaDto> LeerImportadasComoDto(
            int ordenId,
            int servicioId,
            int anioFiscal,
            string raizAplicacion)
        {
            return LeerImportadas(ordenId, servicioId, anioFiscal, raizAplicacion)
                .Select(x => new ComprobanteRetencionRentaDto
                {
                    NumeroComprobante = x.NumeroComprobante ?? string.Empty,
                    NumeroAutorizacion = x.NumeroAutorizacion ?? string.Empty,
                    FechaEmision = x.FechaEmision,
                    RucAgente = x.RucAgente ?? string.Empty,
                    RazonSocialAgente = x.RazonSocialAgente ?? string.Empty,
                    CodigoRetencion = x.CodigoRetencion ?? string.Empty,
                    BaseImponible = decimal.Round(x.BaseImponible, 2),
                    PorcentajeRetencion = decimal.Round(x.PorcentajeRetencion, 2),
                    ValorRetenido = decimal.Round(x.ValorRetenido, 2),
                    Origen = string.IsNullOrWhiteSpace(x.Procedencia) ? ProcedenciaXml : x.Procedencia
                })
                .ToList();
        }

        public static List<ComprobanteRetencionImportadoDto> LeerImportadas(
            int ordenId,
            int servicioId,
            int anioFiscal,
            string raizAplicacion)
        {
            if (ordenId <= 0 || servicioId <= 0 || anioFiscal <= 0 || string.IsNullOrWhiteSpace(raizAplicacion))
                return new List<ComprobanteRetencionImportadoDto>();

            string ruta = RutaArchivoImportadas(ordenId, servicioId, anioFiscal, raizAplicacion);
            if (!File.Exists(ruta))
                return new List<ComprobanteRetencionImportadoDto>();

            try
            {
                string json = File.ReadAllText(ruta, Encoding.UTF8);
                var lista = JsonConvert.DeserializeObject<List<ComprobanteRetencionImportadoDto>>(json);
                return lista ?? new List<ComprobanteRetencionImportadoDto>();
            }
            catch
            {
                return new List<ComprobanteRetencionImportadoDto>();
            }
        }

        public static bool LimpiarImportadasEjercicio(int ordenId, int servicioId, int anioFiscal, string raizAplicacion)
        {
            if (ordenId <= 0 || servicioId <= 0 || anioFiscal <= 0 || string.IsNullOrWhiteSpace(raizAplicacion))
                return false;

            string ruta = RutaArchivoImportadas(ordenId, servicioId, anioFiscal, raizAplicacion);
            if (!File.Exists(ruta))
                return false;

            File.Delete(ruta);
            return true;
        }

        public static string EtiquetaProcedencia(string origen)
        {
            string o = (origen ?? string.Empty).Trim().ToUpperInvariant();
            switch (o)
            {
                case "XML_SRI": return "SRI (XML)";
                case "GTINGRESORETE": return "SRI (CRM)";
                case ProcedenciaXml: return "Importado XML";
                case ProcedenciaZipXml: return "Importado ZIP";
                case ProcedenciaExcel: return "Importado Excel";
                case ProcedenciaCsv: return "Importado CSV";
                case ProcedenciaTxt: return "Importado TXT";
                default: return string.IsNullOrEmpty(o) ? "SRI" : o;
            }
        }

        // ------------------------------------------------------------------
        // Motor interno de importación y deduplicación por detalle tributario
        // ------------------------------------------------------------------

        private static ResultadoImportacionRetencionesDto ImportarInterno(
            ContextoOrdenRentaFlujoDto ctx,
            IEnumerable<ArchivoImportacionRetencionInput> archivos,
            bool esPersonaNatural,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion)
        {
            var res = new ResultadoImportacionRetencionesDto { ServicioId = ctx.ServicioId };
            var listaArchivos = (archivos ?? Enumerable.Empty<ArchivoImportacionRetencionInput>()).ToList();
            if (listaArchivos.Count == 0)
            {
                res.MensajesError.Add("No se recibieron archivos para importar.");
                return res;
            }
            if (listaArchivos.Count > MaxArchivosPorLote)
            {
                res.MensajesError.Add("Se superó el límite máximo de " + MaxArchivosPorLote + " archivos por lote.");
                res.Rechazados = listaArchivos.Count;
                return res;
            }
            if (ctx.Periodos == null || ctx.Periodos.Count == 0)
            {
                res.MensajesError.Add("La orden no tiene ejercicios fiscales configurados.");
                res.Rechazados = listaArchivos.Count;
                return res;
            }

            var periodosOrden = new HashSet<int>(ctx.Periodos);
            string rucContribuyente = NormalizarDigitos(ctx.Ruc);

            var importadasPorAnio = new Dictionary<int, List<ComprobanteRetencionImportadoDto>>();
            var clavesDetalleExistentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var clavesSinSustentoExistentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (int anio in periodosOrden)
            {
                var prevImportadas = LeerImportadas(ctx.OrdenId, ctx.ServicioId, anio, raizAplicacion);
                importadasPorAnio[anio] = prevImportadas;
                foreach (var p in prevImportadas)
                {
                    clavesDetalleExistentes.Add(ClaveDetalleUnica(p.NumeroAutorizacion, p.RucAgente, p.NumeroComprobante, p.CodigoImpuesto, p.CodigoRetencion, p.NumDocSustento, p.FechaEmision, p.BaseImponible, p.PorcentajeRetencion, p.ValorRetenido));
                    clavesSinSustentoExistentes.Add(ClaveDetalleSinSustento(p.NumeroAutorizacion, p.RucAgente, p.NumeroComprobante, p.CodigoRetencion, p.FechaEmision, p.BaseImponible, p.PorcentajeRetencion, p.ValorRetenido));
                }

                var existentesSri = RentaDocumentosGeneracionService.ObtenerRetencionesRentaPorEjercicio(ctx.ClienteId, ctx.Ruc, anio, raizAplicacion);
                foreach (var e in existentesSri)
                {
                    clavesSinSustentoExistentes.Add(ClaveDetalleSinSustento(e.NumeroAutorizacion, e.RucAgente, e.NumeroComprobante, e.CodigoRetencion, e.FechaEmision, e.BaseImponible, e.PorcentajeRetencion, e.ValorRetenido));
                    clavesSinSustentoExistentes.Add(ClaveDetalleSinSustento(e.NumeroAutorizacion, e.RucAgente, e.NumeroComprobante, string.Empty, e.FechaEmision, e.BaseImponible, e.PorcentajeRetencion, e.ValorRetenido));
                }
            }

            var nuevosPorAnio = new Dictionary<int, List<ComprobanteRetencionImportadoDto>>();

            foreach (var arch in listaArchivos)
            {
                res.TotalArchivos++;
                string nombre = Path.GetFileName(arch?.NombreArchivo ?? string.Empty);
                if (string.IsNullOrWhiteSpace(nombre) || arch.Contenido == null || arch.Contenido.Length == 0)
                {
                    res.Rechazados++;
                    res.MensajesError.Add((string.IsNullOrWhiteSpace(nombre) ? "Archivo" : nombre) + ": archivo vacío o no legible.");
                    continue;
                }
                if (arch.Contenido.LongLength > MaxTamanoArchivoBytes)
                {
                    res.Rechazados++;
                    res.MensajesError.Add(nombre + ": supera el tamaño máximo permitido de 25 MB.");
                    continue;
                }

                string ext = Path.GetExtension(nombre).ToLowerInvariant();
                List<ComprobanteRetencionImportadoDto> candidatos;

                if (ext == ".xml")
                {
                    candidatos = ExtraerDesdeXmlBytes(arch.Contenido, nombre, ProcedenciaXml, rucContribuyente, esPersonaNatural, periodosOrden, res);
                }
                else if (ext == ".zip")
                {
                    candidatos = ExtraerDesdeZipBytes(arch.Contenido, nombre, rucContribuyente, esPersonaNatural, periodosOrden, res);
                }
                else if (ext == ".xlsx" || ext == ".xls")
                {
                    candidatos = ExtraerDesdeExcelBytes(arch.Contenido, nombre, rucContribuyente, esPersonaNatural, periodosOrden, res);
                }
                else if (ext == ".csv" || ext == ".txt")
                {
                    string proc = ext == ".csv" ? ProcedenciaCsv : ProcedenciaTxt;
                    candidatos = ExtraerDesdeTextoBytes(arch.Contenido, nombre, proc, rucContribuyente, esPersonaNatural, periodosOrden, res);
                }
                else
                {
                    res.Rechazados++;
                    res.MensajesError.Add(nombre + ": formato no soportado. Use .xml, .zip, .xlsx, .xls, .csv o .txt.");
                    continue;
                }

                foreach (var c in candidatos)
                {
                    if (!periodosOrden.Contains(c.AnioFiscal))
                    {
                        res.Rechazados++;
                        res.MensajesError.Add(nombre + ": comprobante " + c.NumeroComprobante + " corresponde al ejercicio " + c.AnioFiscal + ", fuera de los períodos de la orden.");
                        continue;
                    }
                    if (!string.IsNullOrEmpty(c.IdentificacionContribuyente) && !IdentificacionesCompatibles(c.IdentificacionContribuyente, rucContribuyente, esPersonaNatural))
                    {
                        res.Rechazados++;
                        res.MensajesError.Add(nombre + ": comprobante " + c.NumeroComprobante + " pertenece a otro contribuyente (" + c.IdentificacionContribuyente + ").");
                        continue;
                    }
                    if (c.ValorRetenido < 0m || c.BaseImponible < 0m || c.PorcentajeRetencion < 0m)
                    {
                        res.Rechazados++;
                        res.MensajesError.Add(nombre + ": comprobante " + c.NumeroComprobante + " contiene valores negativos inválidos.");
                        continue;
                    }
                    bool esLineaInformativaCero = false;
                    if (c.ValorRetenido == 0m)
                    {
                        decimal esperado = decimal.Round(c.BaseImponible * c.PorcentajeRetencion / 100m, 2);
                        if (c.PorcentajeRetencion > 0m && esperado > 0.01m)
                        {
                            res.Rechazados++;
                            res.MensajesError.Add(nombre + ": comprobante " + c.NumeroComprobante + " tiene valor retenido 0 inconsistente con base y porcentaje.");
                            continue;
                        }
                        esLineaInformativaCero = true;
                    }

                    // Deduplicación a nivel de detalle tributario (una autorización puede tener varios detalles de Renta distintos)
                    string kDetalle = ClaveDetalleUnica(c.NumeroAutorizacion, c.RucAgente, c.NumeroComprobante, c.CodigoImpuesto, c.CodigoRetencion, c.NumDocSustento, c.FechaEmision, c.BaseImponible, c.PorcentajeRetencion, c.ValorRetenido);
                    string kSinSust = ClaveDetalleSinSustento(c.NumeroAutorizacion, c.RucAgente, c.NumeroComprobante, c.CodigoRetencion, c.FechaEmision, c.BaseImponible, c.PorcentajeRetencion, c.ValorRetenido);
                    string kSinCod = ClaveDetalleSinSustento(c.NumeroAutorizacion, c.RucAgente, c.NumeroComprobante, string.Empty, c.FechaEmision, c.BaseImponible, c.PorcentajeRetencion, c.ValorRetenido);

                    bool esDuplicado = clavesDetalleExistentes.Contains(kDetalle)
                        || (string.IsNullOrEmpty(c.NumDocSustento) && clavesSinSustentoExistentes.Contains(kSinSust))
                        || (string.IsNullOrEmpty(c.NumDocSustento) && clavesSinSustentoExistentes.Contains(kSinCod));

                    if (!esDuplicado && !string.IsNullOrEmpty(c.NumDocSustento))
                    {
                        // Si ya vino del SRI sin numDocSustento pero con exactamente la misma línea (codRet, fecha, base, pct, valRet)
                        if (clavesSinSustentoExistentes.Contains(kSinSust) || clavesSinSustentoExistentes.Contains(kSinCod))
                        {
                            // Solo considerar duplicado si el registro previo no tiene un NumDocSustento distinto
                            esDuplicado = !clavesDetalleExistentes.Any(k => k.StartsWith(NormalizarDigitos(c.NumeroAutorizacion) + "|", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(c.NumeroAutorizacion));
                        }
                    }

                    if (esDuplicado)
                    {
                        res.DuplicadosOmitidos++;
                        continue;
                    }

                    c.OrdenId = ctx.OrdenId;
                    c.ServicioId = ctx.ServicioId;
                    c.UsuarioId = usuarioId;
                    c.UsuarioNombre = usuarioNombre ?? string.Empty;
                    c.FechaImportacionUtc = DateTime.UtcNow;
                    c.EstadoValidacion = esLineaInformativaCero ? "INFORMATIVA (0%)" : "PENDIENTE DE REVISIÓN";

                    clavesDetalleExistentes.Add(kDetalle);
                    clavesSinSustentoExistentes.Add(kSinSust);

                    List<ComprobanteRetencionImportadoDto> bucket;
                    if (!nuevosPorAnio.TryGetValue(c.AnioFiscal, out bucket))
                    {
                        bucket = new List<ComprobanteRetencionImportadoDto>();
                        nuevosPorAnio[c.AnioFiscal] = bucket;
                    }
                    bucket.Add(c);
                    res.Incorporados++;
                    res.PendientesRevision++;
                }
            }

            foreach (var kv in nuevosPorAnio)
            {
                int anio = kv.Key;
                var existentes = importadasPorAnio[anio];
                existentes.AddRange(kv.Value);
                GuardarImportadas(ctx.OrdenId, ctx.ServicioId, anio, existentes, raizAplicacion);
                res.EjerciciosAfectados.Add(anio);
                res.Detalles.Add("Ejercicio " + anio + ": " + kv.Value.Count + " detalle(s) de Renta incorporado(s).");
            }

            res.EjerciciosAfectados = res.EjerciciosAfectados.OrderBy(a => a).ToList();
            return res;
        }

        // ------------------------------------------------------------------
        // Extracción XML por detalle tributario (v1.0.0 y v2.0.0, soporta mixtos)
        // ------------------------------------------------------------------

        private static List<ComprobanteRetencionImportadoDto> ExtraerDesdeXmlBytes(
            byte[] contenido,
            string nombreArchivo,
            string procedencia,
            string rucContribuyente,
            bool esPersonaNatural,
            HashSet<int> periodosOrden,
            ResultadoImportacionRetencionesDto res)
        {
            string enc;
            string xmlText = DecodificarTexto(contenido, out enc);
            string hash = CalcularSha256(contenido);
            return ExtraerDesdeXmlTexto(xmlText, hash, nombreArchivo, procedencia, rucContribuyente, esPersonaNatural, periodosOrden, res);
        }

        public static List<ComprobanteRetencionImportadoDto> ExtraerDesdeXmlTexto(
            string xmlText,
            string hashContenido,
            string nombreArchivo,
            string procedencia,
            string rucContribuyente,
            bool esPersonaNatural,
            HashSet<int> periodosOrden,
            ResultadoImportacionRetencionesDto res)
        {
            var lista = new List<ComprobanteRetencionImportadoDto>();
            if (string.IsNullOrWhiteSpace(xmlText))
            {
                res.Rechazados++;
                res.MensajesError.Add(nombreArchivo + ": contenido XML vacío.");
                return lista;
            }

            XDocument doc;
            try
            {
                doc = AspxMvc.Clases.XmlLecturaSegura.CargarXDocumentSeguro(xmlText.TrimStart('\uFEFF', ' ', '\t', '\r', '\n'));
            }
            catch (Exception ex)
            {
                res.Rechazados++;
                res.MensajesError.Add(nombreArchivo + ": XML inválido (" + ex.Message + ").");
                return lista;
            }

            XElement root = doc.Root;
            if (root == null)
            {
                res.Rechazados++;
                res.MensajesError.Add(nombreArchivo + ": XML sin nodo raíz.");
                return lista;
            }

            string estadoAut = ObtenerValor(root, "estado");
            if (!string.IsNullOrEmpty(estadoAut)
                && (estadoAut.IndexOf("ANULAD", StringComparison.OrdinalIgnoreCase) >= 0
                    || estadoAut.IndexOf("NO AUTORIZ", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                res.Rechazados++;
                res.MensajesError.Add(nombreArchivo + ": comprobante en estado '" + estadoAut + "' (no utilizable).");
                return lista;
            }

            string numAutWrapper = ObtenerValor(root, "numeroAutorizacion");
            var nodosComp = new List<XElement>();

            if (EsLocal(root, "comprobanteRetencion"))
            {
                nodosComp.Add(root);
            }
            else
            {
                var auts = EsLocal(root, "autorizacion")
                    ? new List<XElement> { root }
                    : root.Descendants().Where(e => EsLocal(e, "autorizacion")).ToList();

                foreach (var aut in auts)
                {
                    string inner = ObtenerValor(aut, "comprobante");
                    if (string.IsNullOrWhiteSpace(inner)) continue;
                    string decoded = inner.Trim();
                    if (decoded.StartsWith("&lt;", StringComparison.Ordinal))
                        decoded = System.Web.HttpUtility.HtmlDecode(decoded);
                    try
                    {
                        var innerDoc = AspxMvc.Clases.XmlLecturaSegura.CargarXDocumentSeguro(decoded);
                        if (innerDoc.Root != null)
                        {
                            if (EsLocal(innerDoc.Root, "comprobanteRetencion"))
                                nodosComp.Add(innerDoc.Root);
                            else
                                nodosComp.AddRange(innerDoc.Root.Descendants().Where(e => EsLocal(e, "comprobanteRetencion")));
                        }
                    }
                    catch { }
                }

                if (nodosComp.Count == 0)
                    nodosComp.AddRange(root.Descendants().Where(e => EsLocal(e, "comprobanteRetencion")));
            }

            if (nodosComp.Count == 0)
            {
                var infoTribRoot = root.DescendantsAndSelf().FirstOrDefault(e => EsLocal(e, "infoTributaria"));
                string codDocRoot = infoTribRoot != null ? ObtenerValor(infoTribRoot, "codDoc") : string.Empty;
                res.Rechazados++;
                if (!string.IsNullOrEmpty(codDocRoot) && codDocRoot != "07")
                    res.MensajesError.Add(nombreArchivo + ": el documento es tipo '" + codDocRoot + "', no un comprobante de retención (07).");
                else
                    res.MensajesError.Add(nombreArchivo + ": no se encontró un nodo comprobanteRetencion válido.");
                return lista;
            }

            foreach (var comp in nodosComp)
            {
                var infoTrib = comp.Elements().FirstOrDefault(e => EsLocal(e, "infoTributaria"));
                var infoComp = comp.Elements().FirstOrDefault(e => EsLocal(e, "infoCompRetencion"));
                if (infoTrib == null || infoComp == null)
                {
                    res.Rechazados++;
                    res.MensajesError.Add(nombreArchivo + ": falta infoTributaria o infoCompRetencion.");
                    continue;
                }

                string codDoc = ObtenerValor(infoTrib, "codDoc");
                if (!string.IsNullOrEmpty(codDoc) && codDoc != "07")
                {
                    res.Rechazados++;
                    res.MensajesError.Add(nombreArchivo + ": tipo de documento " + codDoc + " distinto de 07 (Retención).");
                    continue;
                }

                string idSujeto = NormalizarDigitos(ObtenerValor(infoComp, "identificacionSujetoRetenido"));
                if (!string.IsNullOrEmpty(rucContribuyente) && !IdentificacionesCompatibles(idSujeto, rucContribuyente, esPersonaNatural))
                {
                    res.Rechazados++;
                    res.MensajesError.Add(nombreArchivo + ": el sujeto retenido (" + (string.IsNullOrEmpty(idSujeto) ? "vacío" : idSujeto) + ") no coincide con el contribuyente de la orden.");
                    continue;
                }

                string fechaStr = ObtenerValor(infoComp, "fechaEmision");
                DateTime fechaEmi;
                if (!IntentarParsearFecha(fechaStr, out fechaEmi))
                {
                    res.Rechazados++;
                    res.MensajesError.Add(nombreArchivo + ": fecha de emisión inválida ('" + fechaStr + "').");
                    continue;
                }

                int anioPeriodo = RentaDocumentosGeneracionService.ExtraerAnioDesdePeriodoFiscal(ObtenerValor(infoComp, "periodoFiscal"));
                int anioFiscalResuelto = anioPeriodo > 0 ? anioPeriodo : fechaEmi.Year;

                if (periodosOrden != null && periodosOrden.Count > 0 && !periodosOrden.Contains(anioFiscalResuelto))
                {
                    res.Rechazados++;
                    res.MensajesError.Add(nombreArchivo + ": el ejercicio fiscal " + anioFiscalResuelto + " no pertenece a los períodos de la orden.");
                    continue;
                }

                string estab = ObtenerValor(infoTrib, "estab").PadLeft(3, '0');
                string pto = ObtenerValor(infoTrib, "ptoEmi").PadLeft(3, '0');
                string sec = ObtenerValor(infoTrib, "secuencial").PadLeft(9, '0');
                string numComp = estab + "-" + pto + "-" + sec;
                string rucAgente = NormalizarDigitos(ObtenerValor(infoTrib, "ruc"));
                string razonAgente = ObtenerValor(infoTrib, "razonSocial").Trim();
                string numAut = !string.IsNullOrEmpty(numAutWrapper) ? numAutWrapper : ObtenerValor(infoTrib, "claveAcceso");
                numAut = NormalizarDigitos(numAut);

                int countRenta = 0;
                int countRentaCeroVacio = 0;
                int countIva = 0;
                int countIsd = 0;
                int countAmbiguo = 0;

                // 1. Esquema v1.0.0 (<impuestos><impuesto>...)
                var nodoImpuestos = comp.Elements().FirstOrDefault(e => EsLocal(e, "impuestos"));
                if (nodoImpuestos != null)
                {
                    foreach (var imp in nodoImpuestos.Elements().Where(e => EsLocal(e, "impuesto")))
                    {
                        ProcesarDetalleXml(
                            imp,
                            ObtenerValor(imp, "codDocSustento"),
                            ObtenerValor(imp, "numDocSustento"),
                            numComp, numAut, fechaEmi, anioFiscalResuelto, rucAgente, razonAgente, idSujeto,
                            procedencia, nombreArchivo, hashContenido,
                            lista, ref countRenta, ref countRentaCeroVacio, ref countIva, ref countIsd, ref countAmbiguo);
                    }
                }

                // 2. Esquema v2.0.0 (<docsSustento><docSustento><retenciones><retencion>...)
                var nodoDocs = comp.Elements().FirstOrDefault(e => EsLocal(e, "docsSustento"));
                if (nodoDocs != null)
                {
                    foreach (var docSus in nodoDocs.Elements().Where(e => EsLocal(e, "docSustento")))
                    {
                        string codDocSus = ObtenerValor(docSus, "codDocSustento");
                        string numDocSus = ObtenerValor(docSus, "numDocSustento");
                        var nodoRets = docSus.Elements().FirstOrDefault(e => EsLocal(e, "retenciones"));
                        if (nodoRets == null) continue;
                        foreach (var ret in nodoRets.Elements().Where(e => EsLocal(e, "retencion")))
                        {
                            ProcesarDetalleXml(
                                ret, codDocSus, numDocSus,
                                numComp, numAut, fechaEmi, anioFiscalResuelto, rucAgente, razonAgente, idSujeto,
                                procedencia, nombreArchivo, hashContenido,
                                lista, ref countRenta, ref countRentaCeroVacio, ref countIva, ref countIsd, ref countAmbiguo);
                        }
                    }
                }

                res.DetallesIvaOmitidos += countIva;
                res.DetallesIsdOmitidos += countIsd;
                res.DetallesAmbiguosOmitidos += countAmbiguo;

                if (countRenta > 0 && (countIva > 0 || countIsd > 0 || countAmbiguo > 0))
                {
                    var partes = new List<string>();
                    if (countIva > 0) partes.Add(countIva + " IVA");
                    if (countIsd > 0) partes.Add(countIsd + " ISD");
                    if (countAmbiguo > 0) partes.Add(countAmbiguo + " no clasificado(s)");
                    res.Detalles.Add(nombreArchivo + ": comprobante mixto — se seleccionaron " + countRenta + " detalle(s) de Renta y se omitieron " + string.Join(", ", partes) + ".");
                }
                else if (countRenta == 0)
                {
                    if (countRentaCeroVacio > 0)
                    {
                        res.Detalles.Add(nombreArchivo + ": contiene únicamente " + countRentaCeroVacio + " línea(s) informativa(s) de Renta con base y valor $0,00 (sin retención efectiva).");
                    }
                    else
                    {
                        res.Rechazados++;
                        if (countIva > 0 && countIsd == 0 && countAmbiguo == 0)
                            res.MensajesError.Add(nombreArchivo + ": contiene únicamente " + countIva + " retención(es) de IVA (código 2); no contiene retenciones de Renta (código 1).");
                        else if (countIsd > 0 && countIva == 0 && countAmbiguo == 0)
                            res.MensajesError.Add(nombreArchivo + ": contiene únicamente " + countIsd + " retención(es) de ISD (código 6); no contiene retenciones de Renta (código 1).");
                        else if (countAmbiguo > 0)
                            res.MensajesError.Add(nombreArchivo + ": " + countAmbiguo + " detalle(s) sin código de impuesto válido (requiere revisión manual; no se infirió Renta).");
                        else
                            res.MensajesError.Add(nombreArchivo + ": no se encontraron detalles de retención de Impuesto a la Renta (código 1).");
                    }
                }
            }

            return lista;
        }

        private static void ProcesarDetalleXml(
            XElement nodo,
            string codDocSustento,
            string numDocSustento,
            string numComp,
            string numAut,
            DateTime fechaEmi,
            int anioFiscalResuelto,
            string rucAgente,
            string razonAgente,
            string idSujeto,
            string procedencia,
            string nombreArchivo,
            string hashContenido,
            List<ComprobanteRetencionImportadoDto> salida,
            ref int countRenta,
            ref int countRentaCeroVacio,
            ref int countIva,
            ref int countIsd,
            ref int countAmbiguo)
        {
            string codImp = ObtenerValor(nodo, "codigo").Trim();
            if (codImp == "2") { countIva++; return; }
            if (codImp == "6") { countIsd++; return; }
            if (codImp != "1") { countAmbiguo++; return; }

            decimal baseImp = ParseDecimal(ObtenerValor(nodo, "baseImponible"));
            decimal pct = ParseDecimal(ObtenerValor(nodo, "porcentajeRetener"));
            decimal valRet = ParseDecimal(ObtenerValor(nodo, "valorRetenido"));
            string codRet = ObtenerValor(nodo, "codigoRetencion").Trim();
            if (valRet == 0m && baseImp == 0m) { countRentaCeroVacio++; return; }

            countRenta++;
            salida.Add(new ComprobanteRetencionImportadoDto
            {
                AnioFiscal = anioFiscalResuelto,
                NumeroComprobante = numComp,
                NumeroAutorizacion = numAut,
                FechaEmision = fechaEmi,
                RucAgente = rucAgente,
                RazonSocialAgente = razonAgente,
                IdentificacionContribuyente = idSujeto,
                CodigoImpuesto = "1",
                CodigoRetencion = codRet,
                CodDocSustento = (codDocSustento ?? string.Empty).Trim(),
                NumDocSustento = (numDocSustento ?? string.Empty).Trim(),
                BaseImponible = decimal.Round(baseImp, 2),
                PorcentajeRetencion = decimal.Round(pct, 2),
                ValorRetenido = decimal.Round(valRet, 2),
                Procedencia = procedencia,
                NombreArchivo = nombreArchivo,
                HashContenido = hashContenido
            });
        }

        // ------------------------------------------------------------------
        // Extracción ZIP segura (sin extracción a disco / protección Zip-Slip)
        // ------------------------------------------------------------------

        private static List<ComprobanteRetencionImportadoDto> ExtraerDesdeZipBytes(
            byte[] contenido,
            string nombreZip,
            string rucContribuyente,
            bool esPersonaNatural,
            HashSet<int> periodosOrden,
            ResultadoImportacionRetencionesDto res)
        {
            var lista = new List<ComprobanteRetencionImportadoDto>();
            try
            {
                using (var ms = new MemoryStream(contenido))
                using (var archive = new ZipArchive(ms, ZipArchiveMode.Read, leaveOpen: false))
                {
                    if (archive.Entries.Count > MaxEntradasPorZip)
                    {
                        res.Rechazados++;
                        res.MensajesError.Add(nombreZip + ": excede el límite máximo de " + MaxEntradasPorZip + " entradas por ZIP.");
                        return lista;
                    }

                    long bytesAcumulados = 0;
                    int xmlsEncontrados = 0;

                    foreach (var entry in archive.Entries)
                    {
                        string fullName = entry.FullName ?? string.Empty;
                        if (fullName.EndsWith("/") || fullName.EndsWith("\\"))
                            continue;

                        if (fullName.Contains("..") || Path.IsPathRooted(fullName) || fullName.StartsWith("/") || fullName.StartsWith("\\"))
                        {
                            res.Rechazados++;
                            res.MensajesError.Add(nombreZip + ": entrada insegura bloqueada (" + fullName + ").");
                            continue;
                        }

                        if (!entry.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                            continue;

                        xmlsEncontrados++;
                        using (var entryStream = entry.Open())
                        using (var entryMs = new MemoryStream())
                        {
                            byte[] buffer = new byte[8192];
                            int leidos;
                            bool excedio = false;
                            while ((leidos = entryStream.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                bytesAcumulados += leidos;
                                if (bytesAcumulados > MaxTamanoZipDescomprimidoBytes)
                                {
                                    excedio = true;
                                    break;
                                }
                                entryMs.Write(buffer, 0, leidos);
                            }
                            if (excedio)
                            {
                                res.Rechazados++;
                                res.MensajesError.Add(nombreZip + ": se excedió el tamaño máximo descomprimido (100 MB).");
                                break;
                            }

                            byte[] xmlBytes = entryMs.ToArray();
                            string entryId = nombreZip + "/" + Path.GetFileName(entry.Name);
                            lista.AddRange(ExtraerDesdeXmlBytes(xmlBytes, entryId, ProcedenciaZipXml, rucContribuyente, esPersonaNatural, periodosOrden, res));
                        }
                    }

                    if (xmlsEncontrados == 0)
                    {
                        res.Rechazados++;
                        res.MensajesError.Add(nombreZip + ": el archivo ZIP no contiene comprobantes .xml.");
                    }
                }
            }
            catch (InvalidDataException ex)
            {
                res.Rechazados++;
                res.MensajesError.Add(nombreZip + ": archivo ZIP corrupto o no válido (" + ex.Message + ").");
            }
            catch (Exception ex)
            {
                res.Rechazados++;
                res.MensajesError.Add(nombreZip + ": error al leer archivo ZIP (" + ex.Message + ").");
            }
            return lista;
        }

        // ------------------------------------------------------------------
        // Extracción Excel (.xlsx / .xls)
        // ------------------------------------------------------------------

        private static List<ComprobanteRetencionImportadoDto> ExtraerDesdeExcelBytes(
            byte[] contenido,
            string nombreArchivo,
            string rucContribuyente,
            bool esPersonaNatural,
            HashSet<int> periodosOrden,
            ResultadoImportacionRetencionesDto res)
        {
            var filasTotales = new List<string[]>();
            string ext = Path.GetExtension(nombreArchivo).ToLowerInvariant();
            string hash = CalcularSha256(contenido);

            try
            {
                if (ext == ".xlsx")
                {
                    using (var ms = new MemoryStream(contenido))
                    using (var pkg = new ExcelPackage(ms))
                    {
                        var ws = pkg.Workbook.Worksheets.FirstOrDefault();
                        if (ws == null || ws.Dimension == null)
                        {
                            res.Rechazados++;
                            res.MensajesError.Add(nombreArchivo + ": el archivo Excel no contiene hojas con datos.");
                            return new List<ComprobanteRetencionImportadoDto>();
                        }

                        int rows = ws.Dimension.End.Row;
                        int cols = ws.Dimension.End.Column;
                        for (int r = 1; r <= rows; r++)
                        {
                            var fila = new string[cols];
                            for (int c = 1; c <= cols; c++)
                            {
                                var val = ws.Cells[r, c].Value;
                                if (val is DateTime dt)
                                    fila[c - 1] = dt.ToString("dd/MM/yyyy", Inv);
                                else if (val is decimal || val is double || val is float)
                                    fila[c - 1] = Convert.ToDecimal(val, Inv).ToString(Inv);
                                else
                                    fila[c - 1] = (ws.Cells[r, c].Text ?? Convert.ToString(val) ?? string.Empty).Trim();
                            }
                            filasTotales.Add(fila);
                        }
                    }
                }
                else
                {
                    using (var ms = new MemoryStream(contenido))
                    using (var reader = ExcelReaderFactory.CreateReader(ms))
                    {
                        do
                        {
                            while (reader.Read())
                            {
                                var fila = new string[reader.FieldCount];
                                for (int c = 0; c < reader.FieldCount; c++)
                                {
                                    object v = reader.GetValue(c);
                                    if (v is DateTime dt)
                                        fila[c] = dt.ToString("dd/MM/yyyy", Inv);
                                    else if (v is decimal || v is double || v is float)
                                        fila[c] = Convert.ToDecimal(v, Inv).ToString(Inv);
                                    else
                                        fila[c] = Convert.ToString(v, Inv)?.Trim() ?? string.Empty;
                                }
                                filasTotales.Add(fila);
                            }
                            break;
                        } while (reader.NextResult());
                    }
                }
            }
            catch (Exception ex)
            {
                res.Rechazados++;
                res.MensajesError.Add(nombreArchivo + ": no se pudo leer el archivo Excel (" + ex.Message + ").");
                return new List<ComprobanteRetencionImportadoDto>();
            }

            return ExtraerDesdeMatrizTabular(filasTotales, hash, nombreArchivo, ProcedenciaExcel, rucContribuyente, esPersonaNatural, periodosOrden, res);
        }

        // ------------------------------------------------------------------
        // Extracción CSV / TXT
        // ------------------------------------------------------------------

        private static List<ComprobanteRetencionImportadoDto> ExtraerDesdeTextoBytes(
            byte[] contenido,
            string nombreArchivo,
            string procedencia,
            string rucContribuyente,
            bool esPersonaNatural,
            HashSet<int> periodosOrden,
            ResultadoImportacionRetencionesDto res)
        {
            string enc;
            string texto = DecodificarTexto(contenido, out enc);
            if (string.IsNullOrWhiteSpace(texto))
            {
                res.Rechazados++;
                res.MensajesError.Add(nombreArchivo + ": el archivo está vacío.");
                return new List<ComprobanteRetencionImportadoDto>();
            }

            var lineas = texto
                .Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToArray();

            if (lineas.Length < 2)
            {
                res.Rechazados++;
                res.MensajesError.Add(nombreArchivo + ": el archivo no contiene encabezado ni filas de datos.");
                return new List<ComprobanteRetencionImportadoDto>();
            }

            char delim = DetectarDelimitador(lineas, nombreArchivo);
            var filas = lineas.Select(l => ParsearLineaDelim(l, delim)).ToList();
            string hash = CalcularSha256(contenido);
            return ExtraerDesdeMatrizTabular(filas, hash, nombreArchivo, procedencia, rucContribuyente, esPersonaNatural, periodosOrden, res);
        }

        private static List<ComprobanteRetencionImportadoDto> ExtraerDesdeMatrizTabular(
            List<string[]> filas,
            string hashContenido,
            string nombreArchivo,
            string procedencia,
            string rucContribuyente,
            bool esPersonaNatural,
            HashSet<int> periodosOrden,
            ResultadoImportacionRetencionesDto res)
        {
            var salida = new List<ComprobanteRetencionImportadoDto>();
            if (filas == null || filas.Count < 2)
            {
                res.Rechazados++;
                res.MensajesError.Add(nombreArchivo + ": estructura insuficiente (se requiere encabezado y al menos una fila).");
                return salida;
            }

            int headerRow = -1;
            int colRuc = -1, colRazon = -1, colComp = -1, colSec = -1, colAut = -1,
                colFecha = -1, colReceptor = -1, colImpuesto = -1, colCodRet = -1,
                colBase = -1, colPorc = -1, colValorRet = -1,
                colBaseRenta = -1, colPorcRenta = -1, colValorRenta = -1, colValorIva = -1,
                colEstab = -1, colPto = -1, colNumDoc = -1, colTipo = -1, colSustento = -1;

            int[] colCodB = new[] { -1, -1, -1, -1 };
            int[] colBaseB = new[] { -1, -1, -1, -1 };
            int[] colPorcB = new[] { -1, -1, -1, -1 };
            int[] colValB = new[] { -1, -1, -1, -1 };
            int[] colSustB = new[] { -1, -1, -1, -1 };

            for (int r = 0; r < Math.Min(filas.Count, 25); r++)
            {
                var celdas = filas[r];
                int ruc = -1, razon = -1, comp = -1, sec = -1, aut = -1, fec = -1,
                    rec = -1, imp = -1, codRet = -1, bas = -1, por = -1, val = -1,
                    basR = -1, porR = -1, valR = -1, valIva = -1,
                    estab = -1, pto = -1, ndoc = -1, tipo = -1, sust = -1;
                var cB = new[] { -1, -1, -1, -1 };
                var bB = new[] { -1, -1, -1, -1 };
                var pB = new[] { -1, -1, -1, -1 };
                var vB = new[] { -1, -1, -1, -1 };
                var sB = new[] { -1, -1, -1, -1 };

                for (int c = 0; c < celdas.Length; c++)
                {
                    string norm = NormalizarEncabezado(celdas[c]);
                    if (string.IsNullOrEmpty(norm)) continue;

                    if (norm == "CODIGO1" || norm == "CODIGO2" || norm == "CODIGO3" || norm == "CODIGO4") { cB[norm[norm.Length - 1] - '1'] = c; continue; }
                    if (norm == "BASEIMPONIBLE1" || norm == "BASEIMPONIBLE2" || norm == "BASEIMPONIBLE3" || norm == "BASEIMPONIBLE4") { bB[norm[norm.Length - 1] - '1'] = c; continue; }
                    if (norm == "PORRET1" || norm == "PORRET2" || norm == "PORRET3" || norm == "PORRET4") { pB[norm[norm.Length - 1] - '1'] = c; continue; }
                    if (norm == "VALORRET1" || norm == "VALORRET2" || norm == "VALORRET3" || norm == "VALORRET4") { vB[norm[norm.Length - 1] - '1'] = c; continue; }
                    if (norm == "NUMDOCSUSTENTO1" || norm == "NUMDOCSUSTENTO2" || norm == "NUMDOCSUSTENTO3" || norm == "NUMDOCSUSTENTO4") { sB[norm[norm.Length - 1] - '1'] = c; continue; }

                    // Columnas específicas separadas de Renta / IVA
                    if ((norm.Contains("RENTA") || norm.EndsWith("_IR") || norm == "IR_RETENIDO" || norm == "RET_IR") && (norm.Contains("VAL") || norm.Contains("RETEN") || norm.Contains("RET")))
                    {
                        if (norm.Contains("BASE")) basR = c;
                        else if (norm.Contains("PORC") || norm.Contains("%")) porR = c;
                        else valR = c;
                        continue;
                    }
                    if (norm.Contains("BASE") && norm.Contains("RENTA")) { basR = c; continue; }
                    if ((norm.Contains("PORC") || norm.Contains("%")) && norm.Contains("RENTA")) { porR = c; continue; }
                    if (norm.Contains("IVA") && (norm.Contains("VAL") || norm.Contains("RETEN") || norm.Contains("RET"))) { valIva = c; continue; }

                    if (norm == "RUC_EMISOR" || norm == "RUCEMISOR" || norm == "RUC_AGENTE" || norm == "RUC_DEL_AGENTE" || norm == "RUC") ruc = c;
                    else if (norm == "RAZON_SOCIAL_EMISOR" || norm == "RAZONSOCIALEMISOR" || norm == "RAZON_SOCIAL" || norm == "EMISOR" || norm == "AGENTE" || norm == "NOMBRE_AGENTE") razon = c;
                    else if (norm == "TIPO_COMPROBANTE" || norm == "TIPOCOMPROB" || norm == "TIPO") tipo = c;
                    else if (norm == "ESTAB") estab = c;
                    else if (norm == "PUNTOEMISION" || norm == "PUNTO_EMISION") pto = c;
                    else if (norm == "NUMERODOCUMENTO" || norm == "NUMERO_DOCUMENTO") ndoc = c;
                    else if (norm == "NUMDOCSUSTENTO" || norm == "NUM_DOC_SUSTENTO" || norm == "DOCUMENTO_SUSTENTO") sust = c;
                    else if (norm == "SERIE_COMPROBANTE" || norm.Contains("COMPROBANTE") || norm.Contains("SERIE")) { if (comp < 0) comp = c; }
                    else if (norm.Contains("SECUENCIAL") || norm == "NUMERO" || norm == "NRO") { if (comp < 0) comp = c; else if (sec < 0) sec = c; }
                    else if (norm == "CLAVE_ACCESO" || norm == "CLAVEACCESO" || norm.Contains("CLAVE_DE_ACCESO") || (norm.Contains("AUTORIZ") && !norm.Contains("FECHA"))) { if (aut < 0) aut = c; }
                    else if ((norm == "FECHA_EMISION" || norm == "FECHAEMISION" || norm == "FECHA") && fec < 0) fec = c;
                    else if (norm == "IDENTIFICACION_RECEPTOR" || norm == "RUC_RECEPTOR" || norm == "RUCRECEPTOR" || norm == "IDENTIFICACIONSUJETORET" || norm.Contains("SUJETO_RET")) { if (rec < 0) rec = c; }
                    else if (norm.Contains("IMPUESTO") || norm.Contains("TRIBUTO") || norm == "TIPO_RETENCION" || norm == "COD_IMPUESTO" || norm == "CODIGO_IMPUESTO") imp = c;
                    else if (norm == "CODIGO_RETENCION" || norm == "CODIGORETENCION" || norm == "COD_RETENCION") codRet = c;
                    else if (norm.Contains("BASE") && bas < 0) bas = c;
                    else if ((norm.Contains("PORCENT") || norm.Contains("%")) && por < 0) por = c;
                    else if ((norm.Contains("RETENIDO") || norm == "VALOR_RET" || norm == "VAL_RET" || norm == "VALOR_RETENCION" || norm == "VALOR" || norm == "MONTO") && val < 0) val = c;
                }

                bool esXmlToXls = ruc >= 0 && fec >= 0 && aut >= 0 && (vB[0] >= 0 || cB[0] >= 0) && estab >= 0 && pto >= 0 && ndoc >= 0;
                bool esColumnasSeparadas = (ruc >= 0 || comp >= 0 || aut >= 0) && fec >= 0 && (valR >= 0 || valIva >= 0);
                bool esListado = (ruc >= 0 || comp >= 0 || aut >= 0) && (val >= 0 || vB[0] >= 0) && fec >= 0;
                if (esXmlToXls || esColumnasSeparadas || esListado)
                {
                    headerRow = r;
                    colRuc = ruc; colRazon = razon; colComp = comp; colSec = sec; colAut = aut;
                    colFecha = fec; colReceptor = rec; colImpuesto = imp; colCodRet = codRet;
                    colBase = bas; colPorc = por; colValorRet = val;
                    colBaseRenta = basR; colPorcRenta = porR; colValorRenta = valR; colValorIva = valIva;
                    colEstab = estab; colPto = pto; colNumDoc = ndoc; colTipo = tipo; colSustento = sust;
                    colCodB = cB; colBaseB = bB; colPorcB = pB; colValB = vB; colSustB = sB;
                    break;
                }
            }

            if (headerRow < 0)
            {
                res.Rechazados++;
                res.MensajesError.Add(nombreArchivo + ": no se reconocieron encabezados de retenciones (se requieren fecha, comprobante/autorización/RUC y valor retenido o columnas de Renta).");
                return salida;
            }

            bool usaColumnasSeparadas = colValorRenta >= 0 || colValorIva >= 0;
            bool usaBloques = !usaColumnasSeparadas && colValB[0] >= 0 && colValorRet < 0;

            int ivaArch = 0, isdArch = 0, ambArch = 0;

            for (int r = headerRow + 1; r < filas.Count; r++)
            {
                var row = filas[r];
                if (row == null || row.All(string.IsNullOrWhiteSpace)) continue;

                string primera = (Celda(row, 0) + " " + Celda(row, 1)).ToUpperInvariant();
                if (primera.Contains("TOTAL GENERAL") || primera.Trim() == "TOTAL") continue;

                if (colTipo >= 0)
                {
                    string tipoVal = Celda(row, colTipo).ToUpperInvariant();
                    if (!string.IsNullOrWhiteSpace(tipoVal)
                        && !tipoVal.Contains("RET")
                        && tipoVal != "07"
                        && tipoVal != "7")
                        continue;
                }

                string fechaStr = Celda(row, colFecha);
                DateTime fechaEmi;
                if (!IntentarParsearFecha(fechaStr, out fechaEmi))
                {
                    res.Rechazados++;
                    res.MensajesError.Add(nombreArchivo + " fila " + (r + 1) + ": fecha inválida ('" + fechaStr + "').");
                    continue;
                }

                string idRec = NormalizarDigitos(Celda(row, colReceptor));
                if (!string.IsNullOrEmpty(idRec) && !string.IsNullOrEmpty(rucContribuyente) && !IdentificacionesCompatibles(idRec, rucContribuyente, esPersonaNatural))
                {
                    res.Rechazados++;
                    res.MensajesError.Add(nombreArchivo + " fila " + (r + 1) + ": contribuyente (" + idRec + ") no coincide con la orden.");
                    continue;
                }

                if (periodosOrden != null && periodosOrden.Count > 0 && !periodosOrden.Contains(fechaEmi.Year))
                {
                    res.Rechazados++;
                    res.MensajesError.Add(nombreArchivo + " fila " + (r + 1) + ": ejercicio " + fechaEmi.Year + " fuera de la orden.");
                    continue;
                }

                string rucAgente = NormalizarDigitos(Celda(row, colRuc));
                string razonAgente = Celda(row, colRazon).Trim();
                string numAut = NormalizarDigitos(Celda(row, colAut));
                string numComp = ConstruirNumeroComprobante(row, colComp, colSec, colEstab, colPto, colNumDoc);
                string numSust = Celda(row, colSustento).Trim();

                if (usaColumnasSeparadas)
                {
                    decimal valIva = colValorIva >= 0 ? ParseDecimal(Celda(row, colValorIva)) : 0m;
                    if (valIva > 0m) ivaArch++;

                    decimal valRenta = colValorRenta >= 0 ? ParseDecimal(Celda(row, colValorRenta)) : 0m;
                    if (valRenta <= 0m) continue;

                    decimal baseR = colBaseRenta >= 0 ? ParseDecimal(Celda(row, colBaseRenta)) : ParseDecimal(Celda(row, colBase));
                    decimal pctR = colPorcRenta >= 0 ? ParseDecimal(Celda(row, colPorcRenta)) : ParseDecimal(Celda(row, colPorc));

                    salida.Add(new ComprobanteRetencionImportadoDto
                    {
                        AnioFiscal = fechaEmi.Year,
                        NumeroComprobante = numComp,
                        NumeroAutorizacion = numAut,
                        FechaEmision = fechaEmi,
                        RucAgente = rucAgente,
                        RazonSocialAgente = razonAgente,
                        IdentificacionContribuyente = idRec,
                        CodigoImpuesto = "1",
                        CodigoRetencion = Celda(row, colCodRet).Trim(),
                        NumDocSustento = numSust,
                        BaseImponible = decimal.Round(baseR, 2),
                        PorcentajeRetencion = decimal.Round(pctR, 2),
                        ValorRetenido = decimal.Round(valRenta, 2),
                        Procedencia = procedencia,
                        NombreArchivo = nombreArchivo,
                        HashContenido = hashContenido
                    });
                }
                else if (usaBloques)
                {
                    for (int b = 0; b < 4; b++)
                    {
                        if (colValB[b] < 0) continue;
                        decimal valRet = ParseDecimal(Celda(row, colValB[b]));
                        if (valRet <= 0m) continue;
                        string codB = Celda(row, colCodB[b]).Trim();
                        string clase = ClasificarCodigoImpuestoTabular(codB);
                        if (clase == "IVA") { ivaArch++; continue; }
                        if (clase == "ISD") { isdArch++; continue; }
                        if (clase != "RENTA") { ambArch++; continue; }

                        salida.Add(new ComprobanteRetencionImportadoDto
                        {
                            AnioFiscal = fechaEmi.Year,
                            NumeroComprobante = numComp,
                            NumeroAutorizacion = numAut,
                            FechaEmision = fechaEmi,
                            RucAgente = rucAgente,
                            RazonSocialAgente = razonAgente,
                            IdentificacionContribuyente = idRec,
                            CodigoImpuesto = "1",
                            CodigoRetencion = codB == "1" ? string.Empty : codB,
                            NumDocSustento = Celda(row, colSustB[b]).Trim(),
                            BaseImponible = decimal.Round(ParseDecimal(Celda(row, colBaseB[b])), 2),
                            PorcentajeRetencion = decimal.Round(ParseDecimal(Celda(row, colPorcB[b])), 2),
                            ValorRetenido = decimal.Round(valRet, 2),
                            Procedencia = procedencia,
                            NombreArchivo = nombreArchivo,
                            HashContenido = hashContenido
                        });
                    }
                }
                else
                {
                    // Columna genérica VALOR_RETENIDO: exigir identificación explícita de impuesto (no inferir Renta)
                    if (colImpuesto < 0)
                    {
                        ambArch++;
                        res.MensajesError.Add(nombreArchivo + " fila " + (r + 1) + ": no se pudo determinar el impuesto (falta columna de impuesto/tipo o columnas separadas de Renta/IVA). Requiere revisión manual.");
                        continue;
                    }

                    string impVal = Celda(row, colImpuesto).Trim();
                    string clase = ClasificarCodigoImpuestoTabular(impVal);
                    if (clase == "IVA") { ivaArch++; continue; }
                    if (clase == "ISD") { isdArch++; continue; }
                    if (clase != "RENTA")
                    {
                        ambArch++;
                        res.MensajesError.Add(nombreArchivo + " fila " + (r + 1) + ": impuesto '" + (string.IsNullOrEmpty(impVal) ? "vacío" : impVal) + "' ambiguo o no reconocido. No se importó como Renta.");
                        continue;
                    }

                    decimal valRet = ParseDecimal(Celda(row, colValorRet));
                    if (valRet <= 0m) continue;

                    salida.Add(new ComprobanteRetencionImportadoDto
                    {
                        AnioFiscal = fechaEmi.Year,
                        NumeroComprobante = numComp,
                        NumeroAutorizacion = numAut,
                        FechaEmision = fechaEmi,
                        RucAgente = rucAgente,
                        RazonSocialAgente = razonAgente,
                        IdentificacionContribuyente = idRec,
                        CodigoImpuesto = "1",
                        CodigoRetencion = Celda(row, colCodRet).Trim(),
                        NumDocSustento = numSust,
                        BaseImponible = decimal.Round(ParseDecimal(Celda(row, colBase)), 2),
                        PorcentajeRetencion = decimal.Round(ParseDecimal(Celda(row, colPorc)), 2),
                        ValorRetenido = decimal.Round(valRet, 2),
                        Procedencia = procedencia,
                        NombreArchivo = nombreArchivo,
                        HashContenido = hashContenido
                    });
                }
            }

            res.DetallesIvaOmitidos += ivaArch;
            res.DetallesIsdOmitidos += isdArch;
            res.DetallesAmbiguosOmitidos += ambArch;

            if (salida.Count > 0 && (ivaArch > 0 || isdArch > 0 || ambArch > 0))
            {
                var partes = new List<string>();
                if (ivaArch > 0) partes.Add(ivaArch + " IVA");
                if (isdArch > 0) partes.Add(isdArch + " ISD");
                if (ambArch > 0) partes.Add(ambArch + " ambiguo(s)");
                res.Detalles.Add(nombreArchivo + ": se incorporaron " + salida.Count + " registro(s) de Renta y se omitieron " + string.Join(", ", partes) + ".");
            }
            else if (salida.Count == 0 && (ivaArch > 0 || isdArch > 0))
            {
                res.Detalles.Add(nombreArchivo + ": no contiene registros de Renta (solo se encontraron " + ivaArch + " IVA / " + isdArch + " ISD).");
            }
            else if (salida.Count == 0 && ambArch == 0 && res.MensajesError.Count == 0)
            {
                res.Rechazados++;
                res.MensajesError.Add(nombreArchivo + ": no se encontraron registros de retención de Impuesto a la Renta válidos.");
            }
            return salida;
        }

        private static string ClasificarCodigoImpuestoTabular(string valor)
        {
            string v = (valor ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(v)) return "AMBIGUO";

            if (v == "1" || v == "RENTA" || v == "IR" || v.Contains("IMPUESTO A LA RENTA") || v.Contains("RETENCION RENTA") || v.Contains("RET_RENTA"))
                return "RENTA";

            if (v == "2" || v == "IVA" || v.Contains("VALOR AGREGADO") || v.Contains("RETENCION IVA") || v.Contains("RET_IVA"))
                return "IVA";

            if (v == "6" || v == "ISD" || v.Contains("SALIDA DE DIVISAS"))
                return "ISD";

            return "AMBIGUO";
        }

        // ------------------------------------------------------------------
        // Utilidades internas
        // ------------------------------------------------------------------

        private static string RutaArchivoImportadas(int ordenId, int servicioId, int anioFiscal, string raiz)
        {
            return Path.Combine(
                raiz,
                "Documentos",
                "OrdenesDevoluciones",
                ordenId.ToString(Inv),
                "RETENCIONES",
                "importadas_s" + servicioId.ToString(Inv) + "_" + anioFiscal.ToString(Inv) + ".json");
        }

        private static void GuardarImportadas(int ordenId, int servicioId, int anioFiscal, List<ComprobanteRetencionImportadoDto> lista, string raiz)
        {
            string ruta = RutaArchivoImportadas(ordenId, servicioId, anioFiscal, raiz);
            Directory.CreateDirectory(Path.GetDirectoryName(ruta));
            File.WriteAllText(ruta, JsonConvert.SerializeObject(lista, Formatting.Indented), Encoding.UTF8);
        }

        private static bool IdentificacionesCompatibles(string a, string b, bool permitirEquivalenciaCedulaRuc)
        {
            string na = NormalizarDigitos(a);
            string nb = NormalizarDigitos(b);
            if (string.IsNullOrEmpty(na) || string.IsNullOrEmpty(nb)) return false;
            if (string.Equals(na, nb, StringComparison.Ordinal)) return true;
            if (permitirEquivalenciaCedulaRuc)
            {
                if (na.Length == 10 && nb.Length == 13 && nb.EndsWith("001", StringComparison.Ordinal))
                    return string.Equals(na, nb.Substring(0, 10), StringComparison.Ordinal);
                if (nb.Length == 10 && na.Length == 13 && na.EndsWith("001", StringComparison.Ordinal))
                    return string.Equals(nb, na.Substring(0, 10), StringComparison.Ordinal);
            }
            return false;
        }

        private static string ClaveDetalleUnica(
            string aut, string rucAg, string numComp, string codImp, string codRet,
            string numDocSust, DateTime fecha, decimal baseImp, decimal pct, decimal valRet)
        {
            string autN = NormalizarDigitos(aut);
            string idComp = !string.IsNullOrEmpty(autN) ? autN : (NormalizarDigitos(rucAg) + "|" + (numComp ?? string.Empty).Trim());
            return string.Format(Inv, "{0}|{1}|{2}|{3}|{4:yyyy-MM-dd}|{5:0.00}|{6:0.00}|{7:0.00}",
                idComp,
                (codImp ?? "1").Trim(),
                (codRet ?? string.Empty).Trim(),
                NormalizarDigitos(numDocSust),
                fecha, baseImp, pct, valRet);
        }

        private static string ClaveDetalleSinSustento(
            string aut, string rucAg, string numComp, string codRet,
            DateTime fecha, decimal baseImp, decimal pct, decimal valRet)
        {
            string autN = NormalizarDigitos(aut);
            string idComp = !string.IsNullOrEmpty(autN) ? autN : (NormalizarDigitos(rucAg) + "|" + (numComp ?? string.Empty).Trim());
            return string.Format(Inv, "{0}|{1}|{2:yyyy-MM-dd}|{3:0.00}|{4:0.00}|{5:0.00}",
                idComp, (codRet ?? string.Empty).Trim(), fecha, baseImp, pct, valRet);
        }

        private static string ConstruirNumeroComprobante(string[] row, int colComp, int colSec, int colEstab, int colPto, int colNumDoc)
        {
            if (colEstab >= 0 && colPto >= 0 && colNumDoc >= 0)
            {
                string e = NormalizarDigitos(Celda(row, colEstab)).PadLeft(3, '0');
                string p = NormalizarDigitos(Celda(row, colPto)).PadLeft(3, '0');
                string n = NormalizarDigitos(Celda(row, colNumDoc)).PadLeft(9, '0');
                if (n != "000000000") return e + "-" + p + "-" + n;
            }
            string raw = Celda(row, colComp).Trim();
            string sec = Celda(row, colSec).Trim();
            if (!string.IsNullOrEmpty(raw) && !string.IsNullOrEmpty(sec) && !raw.Contains(sec))
                raw = raw.TrimEnd('-') + "-" + sec;
            string dig = NormalizarDigitos(raw);
            if (dig.Length == 15)
                return dig.Substring(0, 3) + "-" + dig.Substring(3, 3) + "-" + dig.Substring(6, 9);
            return raw;
        }

        private static string Celda(string[] row, int idx)
        {
            if (row == null || idx < 0 || idx >= row.Length) return string.Empty;
            return row[idx] ?? string.Empty;
        }

        private static bool EsLocal(XElement el, string name)
        {
            return el != null && string.Equals(el.Name.LocalName, name, StringComparison.OrdinalIgnoreCase);
        }

        private static string ObtenerValor(XElement contenedor, string nombreNodo)
        {
            var el = contenedor.Elements().FirstOrDefault(e => EsLocal(e, nombreNodo));
            if (el == null)
                el = contenedor.DescendantsAndSelf().FirstOrDefault(e => EsLocal(e, nombreNodo));
            return el != null ? (el.Value ?? string.Empty).Trim() : string.Empty;
        }

        private static string NormalizarDigitos(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return new string(s.Where(char.IsDigit).ToArray());
        }

        private static string NormalizarEncabezado(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
            string t = texto.Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(t.Length);
            foreach (char ch in t)
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark) continue;
                if (char.IsLetterOrDigit(ch) || ch == '%') sb.Append(ch);
                else if (ch == ' ' || ch == '_' || ch == '-' || ch == '.') sb.Append('_');
            }
            return Regex.Replace(sb.ToString(), "_+", "_").Trim('_');
        }

        private static string DecodificarTexto(byte[] buffer, out string codificacion)
        {
            if (buffer.Length >= 3 && buffer[0] == 0xEF && buffer[1] == 0xBB && buffer[2] == 0xBF)
            {
                codificacion = "UTF-8-BOM";
                return Encoding.UTF8.GetString(buffer, 3, buffer.Length - 3);
            }
            try
            {
                var utf8Strict = new UTF8Encoding(false, true);
                codificacion = "UTF-8";
                return utf8Strict.GetString(buffer);
            }
            catch
            {
                codificacion = "Windows-1252";
                return Encoding.GetEncoding(1252).GetString(buffer);
            }
        }

        private static char DetectarDelimitador(string[] lineas, string nombreArchivo)
        {
            string muestra = string.Join("\n", lineas.Take(5));
            int tabs = muestra.Count(c => c == '\t');
            int semis = muestra.Count(c => c == ';');
            int commas = muestra.Count(c => c == ',');
            int pipes = muestra.Count(c => c == '|');
            if (tabs >= semis && tabs >= commas && tabs >= pipes && tabs > 0) return '\t';
            if (semis >= commas && semis >= pipes && semis > 0) return ';';
            if (pipes >= commas && pipes > 0) return '|';
            if (commas > 0) return ',';
            return Path.GetExtension(nombreArchivo).Equals(".txt", StringComparison.OrdinalIgnoreCase) ? '\t' : ';';
        }

        private static string[] ParsearLineaDelim(string linea, char delim)
        {
            var result = new List<string>();
            var sb = new StringBuilder();
            bool enComillas = false;
            for (int i = 0; i < linea.Length; i++)
            {
                char ch = linea[i];
                if (ch == '"')
                {
                    if (enComillas && i + 1 < linea.Length && linea[i + 1] == '"') { sb.Append('"'); i++; }
                    else enComillas = !enComillas;
                }
                else if (ch == delim && !enComillas)
                {
                    result.Add(sb.ToString().Trim());
                    sb.Clear();
                }
                else sb.Append(ch);
            }
            result.Add(sb.ToString().Trim());
            return result.ToArray();
        }

        private static bool IntentarParsearFecha(string s, out DateTime fecha)
        {
            fecha = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(s)) return false;
            string t = s.Trim();
            if (t.Length > 10 && t.Contains(" ")) t = t.Substring(0, t.IndexOf(' '));
            string[] formatos = { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "d-M-yyyy", "yyyy/MM/dd" };
            if (DateTime.TryParseExact(t, formatos, Inv, DateTimeStyles.None, out fecha))
                return fecha.Year >= 2000 && fecha.Year <= 2100;
            if (DateTime.TryParse(s.Trim(), new CultureInfo("es-EC"), DateTimeStyles.None, out fecha))
                return fecha.Year >= 2000 && fecha.Year <= 2100;
            return DateTime.TryParse(s.Trim(), Inv, DateTimeStyles.None, out fecha) && fecha.Year >= 2000 && fecha.Year <= 2100;
        }

        private static decimal ParseDecimal(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return 0m;
            string s = texto.Trim().Replace("$", "").Replace("%", "").Replace(" ", "");
            if (s.Contains(",") && s.Contains("."))
            {
                if (s.LastIndexOf(',') > s.LastIndexOf('.'))
                    s = s.Replace(".", "").Replace(",", ".");
                else
                    s = s.Replace(",", "");
            }
            else if (s.Contains(","))
            {
                int idx = s.LastIndexOf(',');
                if (s.Length - idx - 1 <= 2) s = s.Replace(",", ".");
                else s = s.Replace(",", "");
            }
            decimal v;
            return decimal.TryParse(s, NumberStyles.Any, Inv, out v) ? v : 0m;
        }

        private static string CalcularSha256(byte[] bytes)
        {
            using (var sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
