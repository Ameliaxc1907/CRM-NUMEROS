using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Servicio de extracción y procesamiento de comprobantes de retención en formato PDF.
    /// Soporta PDFs digitales (RIDE oficiales del SRI con texto vectorial) y detecta documentos escaneados.
    /// Implementación 100% administrada en C# sin dependencias externas ni wrappers nativos.
    /// </summary>
    public class ArrastreIvaPdfExtractorService
    {
        private static readonly CultureInfo CulturaEc = new CultureInfo("es-EC");

        /// <summary>
        /// Procesa un archivo PDF de comprobante de retención, clasificándolo y extrayendo sus datos.
        /// Si el documento es un escaneo de imagen sin capa de texto, lo marca para revisión manual del asesor.
        /// </summary>
        public List<ArrastreComprobanteDto> ExtraerDesdePdf(Stream stream, int ordenId, int usuarioId, string nombreArchivo)
        {
            var resultado = new List<ArrastreComprobanteDto>();
            if (stream == null || stream.Length == 0) return resultado;

            try
            {
                byte[] bytes;
                using (var ms = new MemoryStream())
                {
                    stream.CopyTo(ms);
                    bytes = ms.ToArray();
                }

                // Validar Magic Bytes (%PDF = 0x25, 0x50, 0x44, 0x46)
                if (bytes.Length < 4 || bytes[0] != 0x25 || bytes[1] != 0x50 || bytes[2] != 0x44 || bytes[3] != 0x46)
                {
                    throw new InvalidOperationException(string.Format("El archivo '{0}' no es un documento PDF válido (cabecera corrupta).", nombreArchivo));
                }

                // 1. Extraer texto plano de los streams del documento
                string textoCompleto = ExtraerTextoDePdf(bytes);

                // 2. Determinar si es texto seleccionable (Digital RIDE) o documento escaneado
                bool esEscaneado = string.IsNullOrWhiteSpace(textoCompleto) || textoCompleto.Trim().Length < 35;

                if (esEscaneado)
                {
                    // Documento escaneado sin texto extraíble: no insertar registro $0.00 en BD como válido
                    resultado.Add(new ArrastreComprobanteDto
                    {
                        OrdenId = ordenId,
                        RucEmisor = "",
                        RazonSocialEmisor = "PDF ESCANEADO (SIN TEXTO EXTRAÍBLE)",
                        TipoComprobanteRetenido = "07",
                        BaseImponible = 0m,
                        PorcentajeRetencion = 0m,
                        ValorRetenidoTotal = 0m,
                        ExisteEnLevantamientoSri = false,
                        ExisteEnPdf = true,
                        ExisteEnXml = false,
                        EsElectronico = false,
                        TipoEmision = "F",
                        OrigenDato = "PDF_ESCANEO",
                        EstadoAuditoria = EstadoAuditoriaComprobante.Pendiente,
                        ObservacionesAuditoria = "PDF sin capa de texto digital extraíble (" + nombreArchivo + "). Requiere XML o ingreso manual.",
                        UsuarioCarga = usuarioId,
                        FechaCarga = DateTime.Now
                    });

                    return resultado;
                }

                // 3. Extracción de campos clave desde el texto digital RIDE
                string claveAcceso = ExtraerClaveAcceso(textoCompleto);
                string rucEmisor = ExtraerRuc(textoCompleto);
                string secuencial = ExtraerSecuencial(textoCompleto, out string estab, out string pto);
                DateTime fechaEmision = ExtraerFecha(textoCompleto);
                string razonSocial = ExtraerRazonSocial(textoCompleto);

                // La Clave de Acceso SRI (49 dígitos) contiene la identidad oficial e inmutable del comprobante:
                // [0..8]=ddMMyyyy, [8..10]=tipoComp, [10..23]=RUC Emisor, [24..27]=estab, [27..30]=pto, [30..39]=secuencial
                if (claveAcceso.Length == 49)
                {
                    string rucClave = claveAcceso.Substring(10, 13);
                    string estabClave = claveAcceso.Substring(24, 3);
                    string ptoClave = claveAcceso.Substring(27, 3);
                    string secClave = claveAcceso.Substring(30, 9);
                    if (Regex.IsMatch(rucClave, @"^\d{13}$"))
                        rucEmisor = rucClave;
                    estab = estabClave;
                    pto = ptoClave;
                    secuencial = secClave;
                    if (DateTime.TryParseExact(claveAcceso.Substring(0, 8), "ddMMyyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fClave))
                    {
                        fechaEmision = fClave;
                    }
                }

                // Extraer filas de retención de IVA
                var retencionesIva = ExtraerValoresRetencionIva(textoCompleto);

                if (retencionesIva.Count == 0)
                {
                    decimal totalRet = ExtraerMontoTotalRetenido(textoCompleto);
                    decimal baseRet = ExtraerBaseImponible(textoCompleto);
                    if (totalRet > 0m)
                    {
                        decimal porcCalc = baseRet > 0 ? Math.Round((totalRet / baseRet) * 100m, 2) : 0m;
                        retencionesIva.Add(Tuple.Create(baseRet, porcCalc, totalRet));
                    }
                }

                if (retencionesIva.Count == 0)
                {
                    bool soloRenta = ContieneSoloRetencionesRenta(textoCompleto);
                    resultado.Add(new ArrastreComprobanteDto
                    {
                        OrdenId = ordenId,
                        RucEmisor = rucEmisor,
                        RazonSocialEmisor = !string.IsNullOrEmpty(razonSocial) ? razonSocial : "Agente SRI",
                        TipoComprobanteRetenido = "07",
                        EstablecimientoRetencion = estab,
                        PuntoEmisionRetencion = pto,
                        SecuencialRetencion = secuencial,
                        FechaEmisionRetencion = fechaEmision,
                        FechaPagoEfectiva = fechaEmision,
                        PeriodoFiscalAnio = fechaEmision.Year,
                        PeriodoFiscalMes = fechaEmision.Month,
                        NumeroAutorizacionSRI = !string.IsNullOrEmpty(claveAcceso) ? claveAcceso : secuencial,
                        ClaveAccesoSRI = claveAcceso.Length == 49 ? claveAcceso : null,
                        EsElectronico = claveAcceso.Length == 49,
                        TipoEmision = claveAcceso.Length == 49 ? "E" : "F",
                        BaseImponible = 0m,
                        PorcentajeRetencion = 0m,
                        ValorRetenidoTotal = 0m,
                        ExisteEnPdf = true,
                        OrigenDato = soloRenta ? "PDF_SOLO_RENTA" : "PDF_INSUFICIENTE",
                        ObservacionesAuditoria = soloRenta
                            ? "El PDF contiene únicamente retenciones de Impuesto a la Renta (sin IVA)."
                            : "No se pudieron extraer valores de retención IVA del PDF (" + nombreArchivo + ").",
                        UsuarioCarga = usuarioId,
                        FechaCarga = DateTime.Now
                    });
                    return resultado;
                }

                foreach (var ret in retencionesIva)
                {
                    decimal baseImp = ret.Item1;
                    decimal porc = ret.Item2;
                    decimal valorRet = ret.Item3;

                    resultado.Add(new ArrastreComprobanteDto
                    {
                        OrdenId = ordenId,
                        RucEmisor = rucEmisor,
                        RazonSocialEmisor = !string.IsNullOrEmpty(razonSocial) ? razonSocial : "Agente de Retención SRI",
                        TipoComprobanteRetenido = "07",
                        EstablecimientoRetencion = estab,
                        PuntoEmisionRetencion = pto,
                        SecuencialRetencion = secuencial,
                        FechaEmisionRetencion = fechaEmision,
                        FechaPagoEfectiva = fechaEmision,
                        PeriodoFiscalAnio = fechaEmision.Year,
                        PeriodoFiscalMes = fechaEmision.Month,
                        NumeroAutorizacionSRI = !string.IsNullOrEmpty(claveAcceso) ? claveAcceso : secuencial,
                        ClaveAccesoSRI = claveAcceso.Length == 49 ? claveAcceso : null,
                        NumeroAutorizacionFisica = claveAcceso.Length != 49 ? claveAcceso : null,
                        EsElectronico = claveAcceso.Length == 49,
                        TipoEmision = claveAcceso.Length == 49 ? "E" : "F",
                        BaseImponible = baseImp,
                        PorcentajeRetencion = porc,
                        ValorRetenidoTotal = valorRet,
                        ExisteEnLevantamientoSri = false,
                        ExisteEnPdf = true,
                        ExisteEnXml = false,
                        OrigenDato = "PDF_RIDE",
                        EstadoAuditoria = EstadoAprobacionComprobante.Pendiente,
                        ObservacionesAuditoria = "PDF incorporado: " + nombreArchivo,
                        UsuarioCarga = usuarioId,
                        FechaCarga = DateTime.Now
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error al extraer comprobante PDF: {0}", ex);
                throw new ApplicationException("Error al procesar el archivo PDF: " + ex.Message, ex);
            }

            return resultado;
        }

        /// <summary>
        /// Extrae declaraciones mensuales de Formulario 104 desde un archivo PDF oficial del SRI.
        /// Procesa documentos multipágina oficiales (ej. 6 páginas) con todas sus casillas (401..999).
        /// </summary>
        public List<ArrastrePeriodoDto> ExtraerFormularios104DesdePdf(Stream stream, int ordenId, int usuarioId, string fileName)
        {
            var resultado = new List<ArrastrePeriodoDto>();
            if (stream == null || stream.Length == 0) return resultado;

            try
            {
                byte[] bytes;
                using (var ms = new MemoryStream())
                {
                    stream.CopyTo(ms);
                    bytes = ms.ToArray();
                }

                if (bytes.Length < 4 || bytes[0] != 0x25 || bytes[1] != 0x50 || bytes[2] != 0x44 || bytes[3] != 0x46)
                {
                    throw new InvalidOperationException(string.Format("El archivo '{0}' no es un documento PDF válido.", fileName));
                }

                string textoCompleto = ExtraerTextoDePdf(bytes);
                bool esEscaneado = string.IsNullOrWhiteSpace(textoCompleto) || textoCompleto.Trim().Length < 35;

                if (esEscaneado)
                {
                    resultado.Add(new ArrastrePeriodoDto
                    {
                        OrdenId = ordenId,
                        Anio = DateTime.Today.Year,
                        Mes = DateTime.Today.Month,
                        NombrePeriodo = "DECLARACIÓN ESCANEADA (REVISIÓN MANUAL)",
                        TipoDeclaracion = "ORIGINAL",
                        NumeroFormularioSRI = "S/N",
                        EstadoDeclaracion = "ESCANEADO_PENDIENTE",
                        ArchivoOrigen = fileName,
                        PaginasProcesadas = 1,
                        ObservacionesAuditoria = "Documento PDF escaneado sin capa de texto digital seleccionable. Requiere transcripción o validación manual de casillas.",
                        UsuarioModifica = usuarioId,
                        FechaModificacion = DateTime.Now
                    });
                    return resultado;
                }

                // 1. Extraer Metadatos Principales
                string ruc = "";
                var mRuc = Regex.Match(textoCompleto, @"Identificaci\w*:\s*(\d{10,13})", RegexOptions.IgnoreCase);
                if (mRuc.Success) ruc = mRuc.Groups[1].Value.Trim();

                string razonSocial = "";
                var mRazon = Regex.Match(textoCompleto, @"Raz\w*\s+Social:\s*([A-Z0-9\.\,\s\-]+?)(?=\s+Per\w*\s+Fiscal|\s+Tipo|\r|\n|$)", RegexOptions.IgnoreCase);
                if (mRazon.Success) razonSocial = mRazon.Groups[1].Value.Trim();

                // Detección exhaustiva de periodicidad semestral por metadatos explícitos, texto o rango de fechas
                bool esSemestral = false;
                string detalleSemestral = null;
                int semestre = 0;
                int mes = 0;
                int anio = 0;
                string nombreMes = "";

                var dictMeses = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                {
                    { "ENERO", 1 }, { "FEBRERO", 2 }, { "MARZO", 3 }, { "ABRIL", 4 },
                    { "MAYO", 5 }, { "JUNIO", 6 }, { "JULIO", 7 }, { "AGOSTO", 8 },
                    { "SEPTIEMBRE", 9 }, { "OCTUBRE", 10 }, { "NOVIEMBRE", 11 }, { "DICIEMBRE", 12 }
                };

                var mSemestre = Regex.Match(textoCompleto, @"(?:PERIODICIDAD\s*:\s*SEMESTRAL|\bSEMESTRAL\b|(?:PRIMER|SEGUNDO|1ER|2DO|1|2)[\s\-_]*SEMESTRE|SEMESTRE[\s\-_]*(?:1|2|I|II))", RegexOptions.IgnoreCase);
                if (mSemestre.Success)
                {
                    esSemestral = true;
                    detalleSemestral = string.Format("Periodicidad semestral identificada en metadatos del Formulario 104: '{0}'", mSemestre.Value.Trim());
                }

                // 1) Rango explícito de fechas semestrales (ej. 01/01/2022 al 30/06/2022 o 01/07/2023 al 31/12/2023)
                var mRangoSem = Regex.Match(textoCompleto, @"(0?1/0?1/(\d{4})\s*(?:al|a|-)\s*30/0?6/(\d{4})|0?1/0?7/(\d{4})\s*(?:al|a|-)\s*31/12/(\d{4}))", RegexOptions.IgnoreCase);
                if (mRangoSem.Success)
                {
                    esSemestral = true;
                    detalleSemestral = string.Format("Período semestral identificado por rango de fechas: '{0}'", mRangoSem.Value.Trim());
                    if (!string.IsNullOrEmpty(mRangoSem.Groups[2].Value))
                    {
                        int.TryParse(mRangoSem.Groups[2].Value, out anio);
                        semestre = 1;
                    }
                    else if (!string.IsNullOrEmpty(mRangoSem.Groups[4].Value))
                    {
                        int.TryParse(mRangoSem.Groups[4].Value, out anio);
                        semestre = 2;
                    }
                }

                // 2) Etiqueta explícita "Período Fiscal: PRIMER/SEGUNDO SEMESTRE 2022" o "SEMESTRE 1/2/I/II 2022"
                if (anio == 0 || (esSemestral && semestre == 0))
                {
                    var mPerSem = Regex.Match(textoCompleto, @"Per\w*\s+Fiscal:\s*(?:(PRIMER|1ER|1|I)\s*SEMESTRE|(SEGUNDO|2DO|2|II)\s*SEMESTRE|SEMESTRE\s*(1|I|2|II))[\s\-/,]*(\d{4})", RegexOptions.IgnoreCase);
                    if (mPerSem.Success)
                    {
                        esSemestral = true;
                        int.TryParse(mPerSem.Groups[4].Value.Trim(), out anio);
                        if (!string.IsNullOrEmpty(mPerSem.Groups[1].Value))
                            semestre = 1;
                        else if (!string.IsNullOrEmpty(mPerSem.Groups[2].Value))
                            semestre = 2;
                        else
                        {
                            string tok = mPerSem.Groups[3].Value.Trim().ToUpperInvariant();
                            semestre = (tok == "2" || tok == "II") ? 2 : 1;
                        }
                        detalleSemestral = string.Format("Período semestral identificado en Período Fiscal: '{0}'", mPerSem.Value.Trim());
                    }
                }

                // 3) Rango explícito de meses en Período Fiscal: "ENERO - JUNIO 2022" o "JULIO - DICIEMBRE 2022"
                if (anio == 0 || (esSemestral && semestre == 0))
                {
                    var mRangoMes = Regex.Match(textoCompleto, @"Per\w*\s+Fiscal:\s*(?:(ENERO)\s*(?:a|al|-|–|/)\s*(JUNIO)|(JULIO)\s*(?:a|al|-|–|/)\s*(DICIEMBRE))[\s\-/,]*(\d{4})", RegexOptions.IgnoreCase);
                    if (mRangoMes.Success)
                    {
                        esSemestral = true;
                        int.TryParse(mRangoMes.Groups[5].Value.Trim(), out anio);
                        semestre = !string.IsNullOrEmpty(mRangoMes.Groups[1].Value) ? 1 : 2;
                        detalleSemestral = string.Format("Período semestral identificado por rango de meses: '{0}'", mRangoMes.Value.Trim());
                    }
                }

                // 4) Formato estándar "Período Fiscal: <MES> <YYYY>" (mensual o semestral informado por mes inicio/cierre)
                if (anio == 0 || (!esSemestral && mes == 0))
                {
                    var mPeriodo = Regex.Match(textoCompleto, @"Per\w*\s+Fiscal:\s*([A-Za-z]+)\s+(\d{4})", RegexOptions.IgnoreCase);
                    if (mPeriodo.Success)
                    {
                        nombreMes = mPeriodo.Groups[1].Value.Trim().ToUpperInvariant();
                        int.TryParse(mPeriodo.Groups[2].Value.Trim(), out anio);
                        if (dictMeses.ContainsKey(nombreMes))
                            mes = dictMeses[nombreMes];

                        if (esSemestral && semestre == 0 && mes > 0)
                        {
                            semestre = (mes <= 6) ? 1 : 2;
                        }
                    }
                }

                // 5) Si es semestral y aún falta el semestre/año, buscar "PRIMER/SEGUNDO SEMESTRE YYYY" en cuerpo del documento (sin usar fecha de recaudación ni nombre de archivo)
                if (esSemestral && (semestre == 0 || anio == 0))
                {
                    var mSemCuerpo = Regex.Match(textoCompleto, @"(?:(PRIMER|1ER|1|I)\s*SEMESTRE|(SEGUNDO|2DO|2|II)\s*SEMESTRE)[\s\-/,]*(?:DE\s+|DEL\s+)?(\d{4})", RegexOptions.IgnoreCase);
                    if (mSemCuerpo.Success)
                    {
                        if (semestre == 0)
                            semestre = !string.IsNullOrEmpty(mSemCuerpo.Groups[1].Value) ? 1 : 2;
                        if (anio == 0)
                            int.TryParse(mSemCuerpo.Groups[3].Value.Trim(), out anio);
                    }
                }

                // 6) Si es semestral y se conoce el semestre pero no el año, intentar extraer únicamente "Período Fiscal ... YYYY" o "Año/Ejercicio Fiscal: YYYY"
                if (esSemestral && anio == 0)
                {
                    var mAnioFiscal = Regex.Match(textoCompleto, @"(?:Per\w*\s+Fiscal|Ejercicio\s+Fiscal|A\w*o\s+Fiscal)[^\d\r\n]{0,30}(\d{4})", RegexOptions.IgnoreCase);
                    if (mAnioFiscal.Success)
                        int.TryParse(mAnioFiscal.Groups[1].Value.Trim(), out anio);
                }

                // Normalizar representación sin fabricar "enero 2026" cuando el período no es identificable
                int? mesInicio = null;
                int? mesFin = null;
                string nombrePeriodo;
                if (esSemestral)
                {
                    if (semestre == 1)
                    {
                        mes = 1;
                        mesInicio = 1;
                        mesFin = 6;
                    }
                    else if (semestre == 2)
                    {
                        mes = 7;
                        mesInicio = 7;
                        mesFin = 12;
                    }
                    else
                    {
                        mes = 0;
                    }

                    if (anio >= 1990 && (semestre == 1 || semestre == 2))
                    {
                        nombrePeriodo = semestre == 1
                            ? string.Format("Primer semestre {0}", anio)
                            : string.Format("Segundo semestre {0}", anio);
                    }
                    else
                    {
                        nombrePeriodo = "PERIODO SEMESTRAL NO IDENTIFICABLE";
                    }
                }
                else
                {
                    if (anio >= 1990 && mes >= 1 && mes <= 12)
                    {
                        mesInicio = mes;
                        mesFin = mes;
                        nombrePeriodo = string.Format("{0} {1}", new CultureInfo("es-EC").DateTimeFormat.GetMonthName(mes), anio);
                    }
                    else
                    {
                        nombrePeriodo = "PERIODO NO IDENTIFICABLE";
                    }
                }

                string tipoDeclaracion = "ORIGINAL";
                var mTipo = Regex.Match(textoCompleto, @"Tipo\s+Declaraci\w*:\s*([A-Za-z]+)", RegexOptions.IgnoreCase);
                if (mTipo.Success)
                {
                    string t = mTipo.Groups[1].Value.Trim().ToUpperInvariant();
                    tipoDeclaracion = t.Contains("SUST") ? "SUSTITUTIVA" : "ORIGINAL";
                }

                string estadoDeclaracion = "CUMPLIDA";
                var mEstado = Regex.Match(textoCompleto, @"Estado\s+de\s+la\s+Declaraci\w*:\s*([A-Za-z]+)", RegexOptions.IgnoreCase);
                if (mEstado.Success)
                {
                    estadoDeclaracion = mEstado.Groups[1].Value.Trim().ToUpperInvariant();
                }

                string serial = "";
                string codVerificador = "";
                DateTime fechaRecaudacion = DateTime.Today;

                var mHeader = Regex.Match(textoCompleto, @"C\w*DIGO\s+VERIFICADOR.*?N\w*MERO\s+SERIAL.*?FECHA\s+RECAUDACI\w*\s+([A-Z0-9]{10,35})\s+(\d{10,15})\s+([0-3]?[0-9]-[0-1]?[0-9]-\d{4})", RegexOptions.IgnoreCase);
                if (mHeader.Success)
                {
                    codVerificador = mHeader.Groups[1].Value.Trim();
                    serial = mHeader.Groups[2].Value.Trim();
                    DateTime.TryParseExact(mHeader.Groups[3].Value.Trim(), new[] { "dd-MM-yyyy", "d-M-yyyy", "dd/MM/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaRecaudacion);
                }
                else
                {
                    var mSer = Regex.Match(textoCompleto, @"\b(87\d{10})\b");
                    if (mSer.Success) serial = mSer.Groups[1].Value;
                }

                int paginas = Regex.Matches(textoCompleto, @"P\w*GINA", RegexOptions.IgnoreCase).Count;
                if (paginas == 0) paginas = 1;

                // 2. Extraer Casillas del Formulario 104
                var casillas = new Dictionary<string, decimal>();
                var matches = Regex.Matches(textoCompleto, @"\b([1-9]\d{2})\s+(-?\d+[\.,]\d{2,4})\b");
                foreach (Match m in matches)
                {
                    string cas = m.Groups[1].Value;
                    decimal val = ParseDecimal(m.Groups[2].Value);
                    if (!casillas.ContainsKey(cas))
                    {
                        casillas[cas] = val;
                    }
                }

                decimal getVal(string cas) => casillas.ContainsKey(cas) ? casillas[cas] : 0m;

                var jsonParts = new List<string>();
                foreach (var kvp in casillas)
                {
                    jsonParts.Add(string.Format("\"{0}\":{1}", kvp.Key, kvp.Value.ToString(CultureInfo.InvariantCulture)));
                }
                string detalleJson = "{" + string.Join(",", jsonParts) + "}";

                var periodo = new ArrastrePeriodoDto
                {
                    OrdenId = ordenId,
                    Anio = anio,
                    Mes = mes,
                    Semestre = esSemestral ? (byte)semestre : (byte)0,
                    MesInicio = mesInicio.HasValue ? (byte?)mesInicio.Value : null,
                    MesFin = mesFin.HasValue ? (byte?)mesFin.Value : null,
                    NumeroPeriodoSecuencia = mes,
                    NombrePeriodo = nombrePeriodo,
                    NumeroVersion = 1,
                    EsVersionVigente = true,
                    TipoDeclaracion = tipoDeclaracion,
                    NumeroFormularioSRI = !string.IsNullOrEmpty(serial) ? serial : "Declarado",
                    FechaPresentacionSRI = fechaRecaudacion,
                    EstadoDeclaracion = estadoDeclaracion,
                    RucContribuyente = ruc,
                    RazonSocialContribuyente = razonSocial,
                    CodigoVerificadorSRI = codVerificador,
                    ArchivoOrigen = fileName,
                    PaginasProcesadas = paginas,
                    EsPeriodicidadSemestral = esSemestral,
                    DetallePeriodicidad = detalleSemestral,
                    DetalleCasillasJson = detalleJson,

                    // Mapeo exhaustivo de casillas oficiales del Formulario 104
                    Dec411 = getVal("411"),
                    Dec419 = getVal("419"),
                    Dec482 = getVal("482"),
                    Dec499 = getVal("499"),
                    Dec510 = getVal("510"),
                    Dec519 = getVal("519"),
                    Dec563 = casillas.ContainsKey("563") ? casillas["563"] : 1.0000m,
                    Dec564 = getVal("564"),
                    Dec601 = getVal("601"),
                    Dec602 = getVal("602"),
                    Dec605 = getVal("605"),
                    Dec606 = getVal("606"),
                    Dec609 = getVal("609"),
                    Dec613 = getVal("613"),
                    Dec615 = getVal("615"),
                    Dec617 = getVal("617"),
                    Dec620 = getVal("620"),

                    UsuarioModifica = usuarioId,
                    FechaModificacion = DateTime.Now
                };

                resultado.Add(periodo);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error al extraer Formulario 104 desde PDF: {0}", ex);
                throw new ApplicationException("Error al procesar la declaración Formulario 104 en PDF: " + ex.Message, ex);
            }

            return resultado;
        }

        #region Motor de Descompresión y Parseo PDF Nativo

        private sealed class PdfObjectEntry
        {
            public string Dict { get; set; }
            public byte[] Data { get; set; }
            public bool HasStream { get; set; }
        }

        private static Dictionary<int, PdfObjectEntry> ExtraerObjetosPdf(byte[] bytes)
        {
            var mapa = new Dictionary<int, PdfObjectEntry>();
            if (bytes == null || bytes.Length == 0) return mapa;
            string raw = Encoding.GetEncoding("iso-8859-1").GetString(bytes);

            var matches = Regex.Matches(raw, @"\b(?<num>\d+)\s+\d+\s+obj\b");
            for (int i = 0; i < matches.Count; i++)
            {
                if (!int.TryParse(matches[i].Groups["num"].Value, out int objNum)) continue;
                int bodyStart = matches[i].Index + matches[i].Length;
                int nextObj = (i + 1 < matches.Count) ? matches[i + 1].Index : raw.Length;
                int endObj = raw.IndexOf("endobj", bodyStart, StringComparison.Ordinal);
                if (endObj < 0 || endObj > nextObj) endObj = nextObj;

                int streamPos = raw.IndexOf("stream", bodyStart, StringComparison.Ordinal);
                if (streamPos >= 0 && streamPos < endObj)
                {
                    int endStreamPos = raw.IndexOf("endstream", streamPos, StringComparison.Ordinal);
                    if (endStreamPos > streamPos && endStreamPos < endObj)
                    {
                        string dict = raw.Substring(bodyStart, streamPos - bodyStart);
                        int dataStart = streamPos + 6;
                        if (dataStart < bytes.Length && raw[dataStart] == '\r') dataStart++;
                        if (dataStart < bytes.Length && raw[dataStart] == '\n') dataStart++;

                        int dataEnd = endStreamPos;
                        if (dataEnd > dataStart && raw[dataEnd - 1] == '\n') dataEnd--;
                        if (dataEnd > dataStart && raw[dataEnd - 1] == '\r') dataEnd--;

                        byte[] data = new byte[0];
                        int streamLen = dataEnd - dataStart;
                        if (streamLen > 0 && dataStart + streamLen <= bytes.Length)
                        {
                            data = new byte[streamLen];
                            Array.Copy(bytes, dataStart, data, 0, streamLen);
                            if (dict.IndexOf("ASCII85Decode", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                dict.IndexOf("/A85", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                data = DecodificarAscii85(data);
                            }
                            if (dict.IndexOf("FlateDecode", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                data = DescomprimirFlate(data);
                            }
                        }

                        mapa[objNum] = new PdfObjectEntry { Dict = dict, Data = data, HasStream = true };
                        continue;
                    }
                }

                mapa[objNum] = new PdfObjectEntry
                {
                    Dict = raw.Substring(bodyStart, Math.Max(0, endObj - bodyStart)),
                    Data = new byte[0],
                    HasStream = false
                };
            }
            return mapa;
        }

        private static Dictionary<string, Dictionary<string, string>> ConstruirMapaCMapsFuentes(Dictionary<int, PdfObjectEntry> objetos)
        {
            var cmapsPorFuente = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            var cacheCMapObj = new Dictionary<int, Dictionary<string, string>>();
            if (objetos == null || objetos.Count == 0) return cmapsPorFuente;

            foreach (var kv in objetos)
            {
                string dict = kv.Value.Dict ?? "";
                if (dict.IndexOf("/Font", StringComparison.Ordinal) < 0) continue;

                //Caso 1: bloque /Font << /F1 11 0 R /F2 19 0 R >>
                foreach (Match fm in Regex.Matches(dict, @"/(?<fname>[A-Za-z0-9_.+\-]+)\s+(?<fobj>\d+)\s+\d+\s+R\b"))
                {
                    string fname = fm.Groups["fname"].Value;
                    if (!int.TryParse(fm.Groups["fobj"].Value, out int fontObjNum)) continue;
                    if (!objetos.TryGetValue(fontObjNum, out PdfObjectEntry fontObj)) continue;
                    var tu = Regex.Match(fontObj.Dict ?? "", @"/ToUnicode\s+(?<cmapObj>\d+)\s+\d+\s+R\b");
                    if (!tu.Success || !int.TryParse(tu.Groups["cmapObj"].Value, out int cmapObjNum)) continue;

                    if (!cacheCMapObj.TryGetValue(cmapObjNum, out Dictionary<string, string> cmap))
                    {
                        cmap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        if (objetos.TryGetValue(cmapObjNum, out PdfObjectEntry cmapObj) && cmapObj.Data != null && cmapObj.Data.Length > 0)
                        {
                            string cmapText = Encoding.GetEncoding("iso-8859-1").GetString(cmapObj.Data);
                            cmap = ParsearToUnicodeCMap(cmapText);
                        }
                        cacheCMapObj[cmapObjNum] = cmap;
                    }
                    if (cmap.Count > 0 && !cmapsPorFuente.ContainsKey(fname))
                    {
                        cmapsPorFuente[fname] = cmap;
                    }
                }
            }
            return cmapsPorFuente;
        }

        private static Dictionary<string, string> ParsearToUnicodeCMap(string cmapText)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(cmapText)) return map;

            foreach (Match bm in Regex.Matches(cmapText, @"beginbfchar([\s\S]*?)endbfchar"))
            {
                foreach (Match p in Regex.Matches(bm.Groups[1].Value, @"<([0-9A-Fa-f]+)>\s*<([0-9A-Fa-f]+)>"))
                {
                    string src = p.Groups[1].Value.Trim().ToUpperInvariant();
                    string dst = DecodificarHexUnicode(p.Groups[2].Value.Trim());
                    if (!string.IsNullOrEmpty(src)) map[src] = dst;
                }
            }

            foreach (Match rm in Regex.Matches(cmapText, @"beginbfrange([\s\S]*?)endbfrange"))
            {
                foreach (Match p in Regex.Matches(rm.Groups[1].Value, @"<([0-9A-Fa-f]+)>\s*<([0-9A-Fa-f]+)>\s*<([0-9A-Fa-f]+)>"))
                {
                    string sHex = p.Groups[1].Value.Trim().ToUpperInvariant();
                    string eHex = p.Groups[2].Value.Trim().ToUpperInvariant();
                    if (!int.TryParse(sHex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int start) ||
                        !int.TryParse(eHex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int end) ||
                        !int.TryParse(p.Groups[3].Value.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int dstStart))
                    {
                        continue;
                    }
                    int hexLen = sHex.Length;
                    int limit = Math.Min(end, start + 1024);
                    for (int code = start; code <= limit; code++)
                    {
                        string k = code.ToString("X" + hexLen);
                        map[k] = ((char)(dstStart + (code - start))).ToString();
                    }
                }
            }
            return map;
        }

        private static string DecodificarHexUnicode(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex)) return "";
            var sb = new StringBuilder();
            int step = (hex.Length >= 4 && hex.Length % 4 == 0) ? 4 : 2;
            for (int i = 0; i < hex.Length; i += step)
            {
                int take = Math.Min(step, hex.Length - i);
                if (int.TryParse(hex.Substring(i, take), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code))
                {
                    sb.Append((char)code);
                }
            }
            return sb.ToString();
        }

        private static string DecodificarHexConCMap(string hexRaw, Dictionary<string, string> cmap)
        {
            if (string.IsNullOrWhiteSpace(hexRaw)) return "";
            string hex = Regex.Replace(hexRaw, @"\s+", "").ToUpperInvariant();
            if (string.IsNullOrEmpty(hex)) return "";

            var sb = new StringBuilder();
            if (cmap != null && cmap.Count > 0)
            {
                int keyLen = cmap.Keys.First().Length;
                if (keyLen <= 0) keyLen = 4;
                for (int i = 0; i + keyLen <= hex.Length; i += keyLen)
                {
                    string cid = hex.Substring(i, keyLen);
                    if (cmap.TryGetValue(cid, out string uni))
                    {
                        sb.Append(uni);
                    }
                    else if (int.TryParse(cid, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code) && code >= 32 && code <= 126)
                    {
                        sb.Append((char)code);
                    }
                }
                return sb.ToString();
            }

            // Sin CMap: asumir bytes ASCII/Latin-1
            for (int i = 0; i + 2 <= hex.Length; i += 2)
            {
                if (int.TryParse(hex.Substring(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int b) && b >= 32)
                {
                    sb.Append((char)b);
                }
            }
            return sb.ToString();
        }

        public static string ExtraerTextoDePdf(byte[] bytes)
        {
            var sb = new StringBuilder();
            string raw = Encoding.GetEncoding("iso-8859-1").GetString(bytes);
            var objetos = ExtraerObjetosPdf(bytes);
            var cmapsPorFuente = ConstruirMapaCMapsFuentes(objetos);

            int pos = 0;
            int streamPos;
            while ((streamPos = raw.IndexOf("stream", pos, StringComparison.Ordinal)) >= 0)
            {
                int endStreamPos = raw.IndexOf("endstream", streamPos, StringComparison.Ordinal);
                if (endStreamPos <= streamPos) break;

                // Localizar diccionario del objeto
                int dictStart = raw.LastIndexOf("<<", streamPos, StringComparison.Ordinal);
                int dictEnd = raw.LastIndexOf(">>", streamPos, StringComparison.Ordinal);
                string dict = (dictStart >= 0 && dictEnd > dictStart) ? raw.Substring(dictStart, dictEnd - dictStart + 2) : "";

                // Omitir streams binarios de fuentes embebidas (/Length1) o imágenes (/Subtype /Image)
                if (dict.IndexOf("/Length1", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    dict.IndexOf("/Image", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    pos = endStreamPos + 9;
                    continue;
                }

                // Delimitar bytes del stream de datos
                int dataStart = streamPos + 6;
                if (dataStart < bytes.Length && raw[dataStart] == '\r') dataStart++;
                if (dataStart < bytes.Length && raw[dataStart] == '\n') dataStart++;

                int dataEnd = endStreamPos;
                if (dataEnd > dataStart && raw[dataEnd - 1] == '\n') dataEnd--;
                if (dataEnd > dataStart && raw[dataEnd - 1] == '\r') dataEnd--;

                int streamLen = dataEnd - dataStart;
                if (streamLen > 0 && dataStart + streamLen <= bytes.Length)
                {
                    byte[] streamBytes = new byte[streamLen];
                    Array.Copy(bytes, dataStart, streamBytes, 0, streamLen);

                    // 1. Decodificar ASCII85 si aplica
                    if (dict.IndexOf("ASCII85Decode", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        dict.IndexOf("/A85", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        streamBytes = DecodificarAscii85(streamBytes);
                    }

                    // 2. Descomprimir Flate (Zlib / Deflate) si aplica
                    if (dict.IndexOf("FlateDecode", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        streamBytes = DescomprimirFlate(streamBytes);
                    }

                    if (streamBytes != null && streamBytes.Length > 0)
                    {
                        string streamText = Encoding.GetEncoding("iso-8859-1").GetString(streamBytes);
                        ExtraerCadenasTextoPdf(streamText, cmapsPorFuente, sb);
                    }
                }

                pos = endStreamPos + 9;
            }

            return sb.ToString();
        }

        private static byte[] DescomprimirFlate(byte[] input)
        {
            if (input == null || input.Length < 2) return input;
            try
            {
                using (var ms = new MemoryStream(input))
                {
                    // Saltar cabecera zlib RFC 1950 (0x78) si está presente
                    if (input[0] == 0x78)
                    {
                        ms.ReadByte();
                        ms.ReadByte();
                    }

                    using (var ds = new DeflateStream(ms, CompressionMode.Decompress))
                    using (var outMs = new MemoryStream())
                    {
                        ds.CopyTo(outMs);
                        return outMs.ToArray();
                    }
                }
            }
            catch
            {
                return input;
            }
        }

        private static byte[] DecodificarAscii85(byte[] input)
        {
            var outList = new List<byte>();
            uint tuple = 0;
            int count = 0;

            for (int i = 0; i < input.Length; i++)
            {
                char ch = (char)input[i];
                if (ch == '~') break; // Marcador '~>' fin de stream
                if (ch == 'z' && count == 0)
                {
                    outList.AddRange(new byte[] { 0, 0, 0, 0 });
                    continue;
                }
                if (ch < '!' || ch > 'u') continue;

                tuple = tuple * 85 + (uint)(ch - '!');
                count++;
                if (count == 5)
                {
                    outList.Add((byte)((tuple >> 24) & 0xFF));
                    outList.Add((byte)((tuple >> 16) & 0xFF));
                    outList.Add((byte)((tuple >> 8) & 0xFF));
                    outList.Add((byte)(tuple & 0xFF));
                    tuple = 0;
                    count = 0;
                }
            }

            if (count > 0)
            {
                for (int i = count; i < 5; i++)
                {
                    tuple = tuple * 85 + ('u' - '!');
                }
                for (int i = 0; i < count - 1; i++)
                {
                    outList.Add((byte)((tuple >> (24 - i * 8)) & 0xFF));
                }
            }

            return outList.ToArray();
        }

        private static void ExtraerCadenasTextoPdf(string streamText, Dictionary<string, Dictionary<string, string>> cmapsPorFuente, StringBuilder sb)
        {
            if (string.IsNullOrEmpty(streamText)) return;

            string fuenteActual = "";
            // Coincidir cambio de fuente e imprimir cadenas literales o hexadecimales
            var matches = Regex.Matches(
                streamText,
                @"/(?<font>[A-Za-z0-9_.+\-]+)\s+-?\d+(?:\.\d+)?\s+Tf\b|\((?<literal>(?:\\.|[^\\\)])*)\)\s*Tj|<(?<hex>[0-9A-Fa-f\s]+)>\s*Tj|\[(?<array>[^\]]*)\]\s*TJ|'(?<quote>[^']*)'");

            foreach (Match m in matches)
            {
                if (m.Groups["font"].Success)
                {
                    fuenteActual = m.Groups["font"].Value;
                    continue;
                }

                Dictionary<string, string> cmap = null;
                if (!string.IsNullOrEmpty(fuenteActual) && cmapsPorFuente != null)
                {
                    cmapsPorFuente.TryGetValue(fuenteActual, out cmap);
                }

                if (m.Groups["literal"].Success)
                {
                    sb.Append(LimpiarStringPdf(m.Groups["literal"].Value)).Append(" ");
                }
                else if (m.Groups["hex"].Success)
                {
                    sb.Append(DecodificarHexConCMap(m.Groups["hex"].Value, cmap)).Append(" ");
                }
                else if (m.Groups["array"].Success)
                {
                    var arrayMatches = Regex.Matches(m.Groups["array"].Value, @"\((?<item>(?:\\.|[^\\\)])*)\)|<(?<hitem>[0-9A-Fa-f\s]+)>");
                    foreach (Match am in arrayMatches)
                    {
                        if (am.Groups["item"].Success)
                            sb.Append(LimpiarStringPdf(am.Groups["item"].Value));
                        else if (am.Groups["hitem"].Success)
                            sb.Append(DecodificarHexConCMap(am.Groups["hitem"].Value, cmap));
                    }
                    sb.Append(" ");
                }
                else if (m.Groups["quote"].Success)
                {
                    sb.Append(LimpiarStringPdf(m.Groups["quote"].Value)).Append("\n");
                }
            }
        }

        private static string LimpiarStringPdf(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace(@"\n", "\n").Replace(@"\r", "\r").Replace(@"\t", "\t")
                    .Replace(@"\(", "(").Replace(@"\)", ")").Replace(@"\\", @"\")
                    .Replace(@"\363", "ó").Replace(@"\355", "í").Replace(@"\341", "á")
                    .Replace(@"\351", "é").Replace(@"\372", "ú").Replace(@"\361", "ñ")
                    .Replace(@"\301", "Á").Replace(@"\311", "É").Replace(@"\315", "Í")
                    .Replace(@"\323", "Ó").Replace(@"\332", "Ú").Replace(@"\321", "Ñ");
        }

        /// <summary>
        /// Extrae líneas tabulares de un Mayor General en PDF reconstruyendo cada fila por coordenada Y
        /// y separando columnas con '|' cuando el salto horizontal X supera el espaciado normal entre palabras.
        /// Soporta fuentes TrueType/Identity-H con ToUnicode CMap y texto hexadecimal en TJ/Tj.
        /// </summary>
        public static string ExtraerLineasMayorDesdePdf(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return "";
            var sbResultado = new StringBuilder();
            var objetos = ExtraerObjetosPdf(bytes);
            var cmapsPorFuente = ConstruirMapaCMapsFuentes(objetos);
            string raw = Encoding.GetEncoding("iso-8859-1").GetString(bytes);

            int pos = 0;
            int streamPos;
            while ((streamPos = raw.IndexOf("stream", pos, StringComparison.Ordinal)) >= 0)
            {
                int endStreamPos = raw.IndexOf("endstream", streamPos, StringComparison.Ordinal);
                if (endStreamPos <= streamPos) break;

                int dictStart = raw.LastIndexOf("<<", streamPos, StringComparison.Ordinal);
                int dictEnd = raw.LastIndexOf(">>", streamPos, StringComparison.Ordinal);
                string dict = (dictStart >= 0 && dictEnd > dictStart) ? raw.Substring(dictStart, dictEnd - dictStart + 2) : "";

                if (dict.IndexOf("/Length1", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    dict.IndexOf("/Image", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    pos = endStreamPos + 9;
                    continue;
                }

                int dataStart = streamPos + 6;
                if (dataStart < bytes.Length && raw[dataStart] == '\r') dataStart++;
                if (dataStart < bytes.Length && raw[dataStart] == '\n') dataStart++;

                int dataEnd = endStreamPos;
                if (dataEnd > dataStart && raw[dataEnd - 1] == '\n') dataEnd--;
                if (dataEnd > dataStart && raw[dataEnd - 1] == '\r') dataEnd--;

                int streamLen = dataEnd - dataStart;
                if (streamLen > 0 && dataStart + streamLen <= bytes.Length)
                {
                    byte[] streamBytes = new byte[streamLen];
                    Array.Copy(bytes, dataStart, streamBytes, 0, streamLen);

                    if (dict.IndexOf("ASCII85Decode", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        dict.IndexOf("/A85", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        streamBytes = DecodificarAscii85(streamBytes);
                    }
                    if (dict.IndexOf("FlateDecode", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        streamBytes = DescomprimirFlate(streamBytes);
                    }

                    if (streamBytes != null && streamBytes.Length > 0)
                    {
                        string streamText = Encoding.GetEncoding("iso-8859-1").GetString(streamBytes);
                        if (streamText.IndexOf("BT", StringComparison.Ordinal) >= 0 &&
                            (streamText.IndexOf("Tj", StringComparison.Ordinal) >= 0 ||
                             streamText.IndexOf("TJ", StringComparison.Ordinal) >= 0 ||
                             streamText.IndexOf(")'", StringComparison.Ordinal) >= 0))
                        {
                            ReconstruirLineasDeStreamPdf(streamText, cmapsPorFuente, sbResultado);
                        }
                    }
                }

                pos = endStreamPos + 9;
            }

            return sbResultado.ToString();
        }

        private static void ReconstruirLineasDeStreamPdf(string streamText, Dictionary<string, Dictionary<string, string>> cmapsPorFuente, StringBuilder sbResultado)
        {
            var tokens = new List<Tuple<double, double, string>>();
            double cx = 0d;
            double cy = 0d;
            double fontSize = 10d;
            string fuenteActual = "";
            bool yInvertido = false;

            var matches = Regex.Matches(
                streamText,
                @"/(?<font>[A-Za-z0-9_.+\-]+)\s+(?<fsize>-?\d+(?:\.\d+)?)\s+Tf\b|(?<dx>-?\d+(?:\.\d+)?)\s+(?<dy>-?\d+(?:\.\d+)?)\s+Td\b|\b(?<a>-?\d+(?:\.\d+)?)\s+(?<b>-?\d+(?:\.\d+)?)\s+(?<c>-?\d+(?:\.\d+)?)\s+(?<d>-?\d+(?:\.\d+)?)\s+(?<tx>-?\d+(?:\.\d+)?)\s+(?<ty>-?\d+(?:\.\d+)?)\s+(?<mop>Tm|cm)\b|\((?<lit>(?:\\.|[^\\\)])*)\)\s*(?:Tj|')|<(?<hex>[0-9A-Fa-f\s]+)>\s*(?:Tj|')|\[(?<arr>[^\]]*)\]\s*TJ|\bBT\b");

            foreach (Match m in matches)
            {
                if (m.Value == "BT")
                {
                    cx = 0d;
                    cy = 0d;
                }
                else if (m.Groups["font"].Success)
                {
                    fuenteActual = m.Groups["font"].Value;
                    if (double.TryParse(m.Groups["fsize"].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out double fs) && fs > 0d)
                    {
                        fontSize = fs;
                    }
                }
                else if (m.Groups["dx"].Success)
                {
                    if (double.TryParse(m.Groups["dx"].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out double dx) &&
                        double.TryParse(m.Groups["dy"].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out double dy))
                    {
                        cx += dx;
                        cy += dy;
                    }
                }
                else if (m.Groups["mop"].Success)
                {
                    if (double.TryParse(m.Groups["d"].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out double md) && md < 0d)
                    {
                        yInvertido = true;
                    }
                    if (m.Groups["mop"].Value == "Tm" &&
                        double.TryParse(m.Groups["tx"].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out double tx) &&
                        double.TryParse(m.Groups["ty"].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out double ty))
                    {
                        cx = tx;
                        cy = ty;
                    }
                }
                else
                {
                    Dictionary<string, string> cmap = null;
                    if (!string.IsNullOrEmpty(fuenteActual) && cmapsPorFuente != null)
                    {
                        cmapsPorFuente.TryGetValue(fuenteActual, out cmap);
                    }

                    if (m.Groups["lit"].Success)
                    {
                        string txt = DecodificarLiteralPdf(m.Groups["lit"].Value);
                        if (!string.IsNullOrEmpty(txt))
                        {
                            tokens.Add(Tuple.Create(cy, cx, txt));
                        }
                    }
                    else if (m.Groups["hex"].Success)
                    {
                        string txt = DecodificarHexConCMap(m.Groups["hex"].Value, cmap);
                        if (!string.IsNullOrEmpty(txt))
                        {
                            tokens.Add(Tuple.Create(cy, cx, txt));
                        }
                    }
                    else if (m.Groups["arr"].Success)
                    {
                        var sbSeg = new StringBuilder();
                        double segX = cx;
                        foreach (Match am in Regex.Matches(m.Groups["arr"].Value, @"\((?<item>(?:\\.|[^\\\)])*)\)|<(?<hitem>[0-9A-Fa-f\s]+)>|(?<kern>-?\d+(?:\.\d+)?)"))
                        {
                            if (am.Groups["item"].Success)
                            {
                                sbSeg.Append(DecodificarLiteralPdf(am.Groups["item"].Value));
                            }
                            else if (am.Groups["hitem"].Success)
                            {
                                sbSeg.Append(DecodificarHexConCMap(am.Groups["hitem"].Value, cmap));
                            }
                            else if (am.Groups["kern"].Success &&
                                     double.TryParse(am.Groups["kern"].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out double kern) &&
                                     kern <= -800d)
                            {
                                string segTxt = sbSeg.ToString();
                                if (!string.IsNullOrWhiteSpace(segTxt))
                                {
                                    tokens.Add(Tuple.Create(cy, segX, segTxt));
                                }
                                sbSeg.Clear();
                                segX += Math.Max(30d, (-kern / 1000.0) * Math.Max(fontSize, 8d));
                            }
                        }
                        string finalSeg = sbSeg.ToString();
                        if (!string.IsNullOrWhiteSpace(finalSeg))
                        {
                            tokens.Add(Tuple.Create(cy, segX, finalSeg));
                        }
                    }
                }
            }

            if (tokens.Count == 0) return;

            var ordenados = yInvertido
                ? tokens.OrderBy(t => t.Item1).ThenBy(t => t.Item2).ToList()
                : tokens.OrderByDescending(t => t.Item1).ThenBy(t => t.Item2).ToList();

            // Agrupar tokens en la misma fila visual (tolerancia <= 3 pt por ligeras variaciones de fuente/baseline)
            var filas = new List<List<Tuple<double, double, string>>>();
            foreach (var tk in ordenados)
            {
                if (filas.Count == 0 || Math.Abs(tk.Item1 - filas[filas.Count - 1][0].Item1) > 3.0d)
                {
                    filas.Add(new List<Tuple<double, double, string>> { tk });
                }
                else
                {
                    filas[filas.Count - 1].Add(tk);
                }
            }

            foreach (var fila in filas)
            {
                var ordenada = fila.OrderBy(t => t.Item2).ToList();
                var sbLinea = new StringBuilder();
                double prevX = double.NaN;
                foreach (var tk in ordenada)
                {
                    if (!double.IsNaN(prevX) && (tk.Item2 - prevX) > 22d)
                    {
                        sbLinea.Append(" | ");
                    }
                    sbLinea.Append(tk.Item3.Trim());
                    prevX = tk.Item2;
                }
                string linea = sbLinea.ToString().Trim();
                if (!string.IsNullOrEmpty(linea))
                {
                    sbResultado.AppendLine(linea);
                }
            }
        }

        private static string DecodificarLiteralPdf(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string s = Regex.Replace(raw, @"\\([0-7]{1,3})", m =>
            {
                int code = Convert.ToInt32(m.Groups[1].Value, 8);
                return ((char)code).ToString();
            });
            return LimpiarStringPdf(s);
        }

        #endregion

        #region Expresiones Regulares Tributarias SRI (RIDE)

        private static string ExtraerRuc(string texto)
        {
            var m = Regex.Match(texto, @"(?:\bRUC[:\s]*|\bIDENTIFICACI[OÓ]N[:\s]*)(\d{13})\b", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value;

            var mGen = Regex.Match(texto, @"\b([0-2][0-9][0-9]{8}001)\b");
            if (mGen.Success) return mGen.Groups[1].Value;

            return "";
        }

        private static string ExtraerClaveAcceso(string texto)
        {
            var m = Regex.Match(texto, @"\b(\d{49})\b");
            if (m.Success) return m.Groups[1].Value;

            // Algunos PDFs RIDE insertan espacios o saltos de línea dentro de los 49 dígitos
            var mSpaced = Regex.Match(texto, @"(?<!\d)(?:\d[\s\r\n]*){49}(?!\d)");
            if (mSpaced.Success)
            {
                string digits = Regex.Replace(mSpaced.Value, @"\D", "");
                if (digits.Length == 49) return digits;
            }
            return "";
        }

        private static string ExtraerSecuencial(string texto, out string estab, out string pto)
        {
            estab = "001";
            pto = "001";

            var mComp = Regex.Match(texto, @"\b(\d{3})-(\d{3})-(\d{9})\b");
            if (mComp.Success)
            {
                estab = mComp.Groups[1].Value;
                pto = mComp.Groups[2].Value;
                return mComp.Groups[3].Value;
            }

            var mNum = Regex.Match(texto, @"(?:#|N[oOÚú]\.?|N[uú]mero[:\s]*)(\d{1,9})\b", RegexOptions.IgnoreCase);
            if (mNum.Success)
            {
                return mNum.Groups[1].Value.PadLeft(9, '0');
            }

            return "000000001";
        }

        private static DateTime ExtraerFecha(string texto)
        {
            var m = Regex.Match(texto, @"\b([0-3]?[0-9]/[0-1]?[0-9]/\d{4})\b");
            if (m.Success)
            {
                if (DateTime.TryParseExact(m.Groups[1].Value, new[] { "dd/MM/yyyy", "d/M/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
                {
                    return dt;
                }
            }
            return DateTime.Today;
        }

        private static string ExtraerRazonSocial(string texto)
        {
            var m = Regex.Match(texto, @"(?:RAZ[OÓ]N\s+SOCIAL|EMISOR)[:\s]+(.+?)(?:\s+(?:RUC|SUJETO)|\r|\n|$)", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                string r = m.Groups[1].Value.Trim();
                if (!r.StartsWith("RUC", StringComparison.OrdinalIgnoreCase) && r.Length >= 3) return r;
            }
            return "Agente SRI";
        }

        private static List<Tuple<decimal, decimal, decimal>> ExtraerValoresRetencionIva(string texto)
        {
            var lista = new List<Tuple<decimal, decimal, decimal>>();
            if (string.IsNullOrWhiteSpace(texto)) return lista;

            // Patrón 1: "IVA <base> <porc>% <valor>"
            var matches1 = Regex.Matches(texto, @"\bIVA\b[^\r\n\d]{0,40}(\d+(?:[\.,]\d{2}))\s+(\d{1,3}(?:[\.,]\d{1,2})?)\s*%\s*(?:USD|\$)?\s*(\d+(?:[\.,]\d{2}))", RegexOptions.IgnoreCase);
            foreach (Match m in matches1)
            {
                decimal b = ParseDecimal(m.Groups[1].Value);
                decimal p = ParseDecimal(m.Groups[2].Value);
                decimal v = ParseDecimal(m.Groups[3].Value);
                if (v > 0) lista.Add(Tuple.Create(b, p, v));
            }

            if (lista.Count > 0) return lista;

            // Patrón 2: RIDE sin signo '%' junto al porcentaje: "IVA ... 100.00 70 70.00" o "IVA 42.00 70.00 29.40"
            var matches2 = Regex.Matches(texto, @"\bIVA\b[^\r\n\d]{0,45}(\d+(?:[\.,]\d{2}))\s+(10|20|30|70|100)(?:[\.,]00)?\s*(?:USD|\$)?\s*(\d+(?:[\.,]\d{2}))", RegexOptions.IgnoreCase);
            foreach (Match m in matches2)
            {
                decimal b = ParseDecimal(m.Groups[1].Value);
                decimal p = ParseDecimal(m.Groups[2].Value);
                decimal v = ParseDecimal(m.Groups[3].Value);
                if (v > 0) lista.Add(Tuple.Create(b, p, v));
            }

            if (lista.Count > 0) return lista;

            // Patrón 3: Tabla con código de impuesto '2' o código retención IVA seguido de base, porcentaje IVA (10/20/30/70/100) y valor retenido
            var matches3 = Regex.Matches(texto, @"(?:^|\n)\s*2\s+(?:[123789]|10|11)?\s*(\d+(?:[\.,]\d{2}))\s+(10|20|30|70|100)(?:[\.,]00)?\s*%?\s*(\d+(?:[\.,]\d{2}))", RegexOptions.IgnoreCase);
            foreach (Match m in matches3)
            {
                decimal b = ParseDecimal(m.Groups[1].Value);
                decimal p = ParseDecimal(m.Groups[2].Value);
                decimal v = ParseDecimal(m.Groups[3].Value);
                if (v > 0) lista.Add(Tuple.Create(b, p, v));
            }

            return lista;
        }

        private static decimal ExtraerMontoTotalRetenido(string texto)
        {
            var m = Regex.Match(texto, @"(?:IVA\s+RETENIDO|TOTAL\s+RETENCI[OÓ]N\s+IVA|RETENCI[OÓ]N\s+IVA)(?:\s*\([^)]*\))?[:\s]*(?:USD|\$)?\s*(\d+[\.,]\d{2})", RegexOptions.IgnoreCase);
            if (m.Success) return ParseDecimal(m.Groups[1].Value);
            return 0m;
        }

        private static bool ContieneSoloRetencionesRenta(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return false;
            string up = texto.ToUpperInvariant();
            bool tieneRenta = up.Contains("IMPUESTO A LA RENTA") || up.Contains("IMP. RENTA") || Regex.IsMatch(up, @"\bRENTA\b");
            bool tieneRetIva = Regex.IsMatch(up, @"\bRETENCI[OÓ]N\s+IVA\b|\bIVA\s+RETENIDO\b|\bIVA\b\s+\d+[\.,]\d{2}\s+(10|20|30|70|100)");
            return tieneRenta && !tieneRetIva;
        }

        private static decimal ExtraerBaseImponible(string texto)
        {
            var m = Regex.Match(texto, @"(?:BASE\s+IMPONIBLE|BASE)[:\s]*(\d+[\.,]\d{2})", RegexOptions.IgnoreCase);
            if (m.Success) return ParseDecimal(m.Groups[1].Value);
            return 0m;
        }

        private static decimal ParseDecimal(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return 0m;
            string clean = input.Trim().Replace("$", "");

            if (clean.Contains(",") && clean.Contains("."))
            {
                clean = clean.Replace(".", "").Replace(",", ".");
            }
            else if (clean.Contains(","))
            {
                clean = clean.Replace(",", ".");
            }

            if (decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal val))
            {
                return val;
            }
            return 0m;
        }

        #endregion
    }
}