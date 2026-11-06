using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using OfficeOpenXml;

namespace AspxMvc.GestionTributaria
{
    public class ArrastreIvaExtractorService
    {
        private static readonly CultureInfo UsCulture = new CultureInfo("en-US");

        /// <summary>
        /// Extrae comprobantes de retención desde un archivo XML nativo del SRI (comprobanteRetencion).
        /// </summary>
        public List<ArrastreComprobanteDto> ExtraerDesdeXml(string xmlContent, int ordenId, int? expedienteDocumentoId, int usuarioId)
        {
            var comprobantes = new List<ArrastreComprobanteDto>();
            if (string.IsNullOrWhiteSpace(xmlContent))
                return comprobantes;

            try
            {
                // Calcular hash SHA256 del contenido
                string sha256;
                using (var sha = SHA256.Create())
                {
                    byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(xmlContent));
                    var sb = new StringBuilder();
                    foreach (byte b in bytes)
                        sb.Append(b.ToString("x2"));
                    sha256 = sb.ToString();
                }

                // Parsear XML
                XDocument doc = XDocument.Parse(xmlContent);

                // Si el XML está firmado o envuelto en <autorizacion>, extraer el nodo <comprobante>
                XElement root = doc.Root;
                XElement comprobanteNodo = root;

                if (root.Name.LocalName == "autorizacion")
                {
                    var compElem = root.Element("comprobante");
                    if (compElem != null && !string.IsNullOrWhiteSpace(compElem.Value))
                    {
                        comprobanteNodo = XDocument.Parse(compElem.Value).Root;
                    }
                }

                if (comprobanteNodo == null)
                    return comprobantes;

                var infoTributaria = comprobanteNodo.Element("infoTributaria");
                var infoCompRetencion = comprobanteNodo.Element("infoCompRetencion");
                var impuestos = comprobanteNodo.Descendants("impuesto");

                if (infoTributaria == null || infoCompRetencion == null)
                    return comprobantes;

                string rucEmisor = ObtenerValorNodo(infoTributaria, "ruc");
                string razonSocialEmisor = ObtenerValorNodo(infoTributaria, "razonSocial");
                string claveAcceso = ObtenerValorNodo(infoTributaria, "claveAcceso");
                string estab = ObtenerValorNodo(infoTributaria, "estab");
                string ptoEmi = ObtenerValorNodo(infoTributaria, "ptoEmi");
                string secuencial = ObtenerValorNodo(infoTributaria, "secuencial");

                DateTime fechaEmisionRetencion = DateTime.MinValue;
                string fechaStr = ObtenerValorNodo(infoCompRetencion, "fechaEmision");
                DateTime dt;
                if (!string.IsNullOrEmpty(fechaStr))
                {
                    if (DateTime.TryParseExact(fechaStr, new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                        fechaEmisionRetencion = dt;
                    else if (DateTime.TryParse(fechaStr, out dt))
                        fechaEmisionRetencion = dt;
                }

                string periodoFiscalStr = ObtenerValorNodo(infoCompRetencion, "periodoFiscal");
                int fiscalMes = fechaEmisionRetencion != DateTime.MinValue ? fechaEmisionRetencion.Month : 1;
                int fiscalAnio = fechaEmisionRetencion != DateTime.MinValue ? fechaEmisionRetencion.Year : DateTime.Today.Year;

                if (!string.IsNullOrEmpty(periodoFiscalStr) && periodoFiscalStr.Contains("/"))
                {
                    string[] parts = periodoFiscalStr.Split('/');
                    int m, a;
                    if (parts.Length == 2 && int.TryParse(parts[0], out m) && int.TryParse(parts[1], out a))
                    {
                        fiscalMes = m;
                        fiscalAnio = a;
                    }
                }

                foreach (var imp in impuestos)
                {
                    // Código de impuesto 2 corresponde a IVA en retenciones del SRI (1 es Renta, 2 es IVA, 6 es ISD)
                    string codigo = ObtenerValorNodo(imp, "codigo");
                    if (codigo != "2")
                        continue;

                    decimal baseImponible = ParseDecimal(ObtenerValorNodo(imp, "baseImponible"));
                    decimal porcentajeRet = ParseDecimal(ObtenerValorNodo(imp, "porcentajeRetener"));
                    decimal valorRetenido = ParseDecimal(ObtenerValorNodo(imp, "valorRetenido"));

                    string codDocSustento = ObtenerValorNodo(imp, "codDocSustento");
                    string numDocSustento = ObtenerValorNodo(imp, "numDocSustento");
                    DateTime fechaEmisionDocSustento = fechaEmisionRetencion;

                    string fechaSustentoStr = ObtenerValorNodo(imp, "fechaEmisionDocSustento");
                    DateTime dtSustento;
                    if (!string.IsNullOrEmpty(fechaSustentoStr) && DateTime.TryParseExact(fechaSustentoStr, new[] { "dd/MM/yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out dtSustento))
                    {
                        fechaEmisionDocSustento = dtSustento;
                    }

                    string estabFac = "001";
                    string ptoFac = "001";
                    string secFac = "000000001";
                    if (!string.IsNullOrEmpty(numDocSustento) && numDocSustento.Length >= 15)
                    {
                        string cleanDoc = numDocSustento.Replace("-", "");
                        if (cleanDoc.Length >= 15)
                        {
                            estabFac = cleanDoc.Substring(0, 3);
                            ptoFac = cleanDoc.Substring(3, 3);
                            secFac = cleanDoc.Substring(6, 9);
                        }
                    }

                    var dto = new ArrastreComprobanteDto
                    {
                        OrdenId = ordenId,
                        ExpedienteDocumentoId = expedienteDocumentoId,
                        RucEmisor = rucEmisor,
                        RazonSocialEmisor = razonSocialEmisor,
                        TipoComprobanteRetenido = !string.IsNullOrEmpty(codDocSustento) ? codDocSustento : "01",
                        EstablecimientoFactura = estabFac,
                        PuntoEmisionFactura = ptoFac,
                        SecuencialFactura = secFac,
                        FechaEmisionFactura = fechaEmisionDocSustento,

                        EsElectronico = true,
                        ClaveAccesoSRI = claveAcceso,
                        EstablecimientoRetencion = !string.IsNullOrEmpty(estab) ? estab.PadLeft(3, '0') : "001",
                        PuntoEmisionRetencion = !string.IsNullOrEmpty(ptoEmi) ? ptoEmi.PadLeft(3, '0') : "001",
                        SecuencialRetencion = !string.IsNullOrEmpty(secuencial) ? secuencial.PadLeft(9, '0') : "000000001",
                        FechaEmisionRetencion = fechaEmisionRetencion,
                        FechaPagoEfectiva = fechaEmisionRetencion,

                        BaseImponible = baseImponible,
                        PorcentajeRetencion = porcentajeRet,
                        ValorRetenidoTotal = valorRetenido,

                        PeriodoFiscalAnio = fiscalAnio,
                        PeriodoFiscalMes = fiscalMes,
                        EstadoAuditoria = EstadoAuditoriaComprobante.Registrado,
                        HashSha256Documento = sha256,
                        UsuarioCarga = usuarioId,
                        FechaCarga = DateTime.Now
                    };

                    comprobantes.Add(dto);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error al extraer comprobante desde XML: {0}", ex);
            }

            return comprobantes;
        }

        private static string ObtenerValorNodo(XElement contenedor, string nombreNodo)
        {
            if (contenedor == null) return string.Empty;
            var el = contenedor.Element(nombreNodo);
            return el != null ? el.Value.Trim() : string.Empty;
        }

        private static decimal ParseDecimal(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return 0;
            string limpio = texto.Replace("$", "").Replace(" ", "").Trim();
            if (limpio == "-" || limpio == "") return 0;

            int lastDot = limpio.LastIndexOf('.');
            int lastComma = limpio.LastIndexOf(',');
            if (lastDot >= 0 && lastComma >= 0)
            {
                if (lastComma > lastDot)
                    limpio = limpio.Replace(".", "").Replace(',', '.');
                else
                    limpio = limpio.Replace(",", "");
            }
            else if (lastComma >= 0 && lastDot < 0)
            {
                limpio = limpio.Replace(',', '.');
            }

            if (decimal.TryParse(limpio, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal res))
                return res;

            return 0;
        }

        private static decimal ObtenerValorCeldaDecimal(ExcelRange cell)
        {
            if (cell == null || cell.Value == null) return 0;
            if (cell.Value is double d) return Convert.ToDecimal(d);
            if (cell.Value is decimal m) return m;
            if (cell.Value is int i) return i;
            if (cell.Value is long l) return l;
            if (cell.Value is float f) return Convert.ToDecimal(f);
            return ParseDecimal(cell.Text ?? cell.Value.ToString());
        }

        /// <summary>
        /// Extrae comprobantes de retención desde el archivo Excel descargado del SRI (Levantamiento digital de comprobantes).
        /// Reconoce encabezados reales: RUC Agente, Razón Social, Serie, Secuencial, Fecha Emisión, Autorización, Base, Porcentaje y Valor.
        /// </summary>
        public List<ArrastreComprobanteDto> ExtraerDesdeExcelSri(Stream stream, int ordenId, int usuarioId, string nombreArchivo)
        {
            var comprobantes = new List<ArrastreComprobanteDto>();
            if (stream == null || stream.Length == 0) return comprobantes;

            try
            {
                using (var pkg = new ExcelPackage(stream))
                {
                    if (pkg.Workbook.Worksheets.Count == 0) return comprobantes;

                    // Buscar la primera hoja que contenga datos o la hoja Levantamiento / Retenciones
                    ExcelWorksheet ws = pkg.Workbook.Worksheets.FirstOrDefault(w => 
                        w.Name.IndexOf("Levantamiento", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        w.Name.IndexOf("Retenci", StringComparison.OrdinalIgnoreCase) >= 0) ?? pkg.Workbook.Worksheets[1];

                    if (ws == null || ws.Dimension == null) return comprobantes;

                    int totalRows = ws.Dimension.Rows;
                    int totalCols = ws.Dimension.Columns;

                    // 1. Identificar fila de encabezados
                    int headerRow = 0;
                    int colRuc = 0, colRazon = 0, colFecha = 0, colComp = 0, colSec = 0, colAut = 0, colBase = 0, colPorc = 0, colValor = 0;

                    for (int r = 1; r <= Math.Min(totalRows, 25); r++)
                    {
                        for (int c = 1; c <= totalCols; c++)
                        {
                            string val = (ws.Cells[r, c].Text ?? "").Trim().ToUpperInvariant();
                            if (val.Contains("RUC") || val.Contains("IDENTIFICACI")) colRuc = c;
                            else if (val.Contains("RAZON") || val.Contains("RAZÓN") || val.Contains("EMISOR") || val.Contains("NOMBRE")) colRazon = c;
                            else if (val.Contains("FECHA")) colFecha = c;
                            else if (val.Contains("SERIE") || val.Contains("COMPROBANTE")) colComp = c;
                            else if (val.Contains("SECUENCIAL") || val.Contains("NUMERO") || val.Contains("NÚMERO")) colSec = c;
                            else if (val.Contains("AUTORIZA") || val.Contains("CLAVE")) colAut = c;
                            else if (val.Contains("BASE")) colBase = c;
                            else if (val.Contains("%") || val.Contains("PORCENT")) colPorc = c;
                            else if (val.Contains("VALOR") || val.Contains("RETENIDO") || val.Contains("MONTO")) colValor = c;
                        }

                        if (colRuc > 0 && colValor > 0)
                        {
                            headerRow = r;
                            break;
                        }
                    }

                    // Si no se encontró encabezado explícito, usar columnas típicas de reporte SRI
                    if (headerRow == 0)
                    {
                        headerRow = 1;
                        colRuc = 1; colRazon = 2; colComp = 3; colSec = 4; colAut = 5; colFecha = 6; colBase = 7; colPorc = 8; colValor = 9;
                    }

                    for (int r = headerRow + 1; r <= totalRows; r++)
                    {
                        string ruc = (colRuc > 0 ? ws.Cells[r, colRuc].Text : "").Trim();
                        if (string.IsNullOrEmpty(ruc) || ruc.Length < 10) continue;

                        string razon = (colRazon > 0 ? ws.Cells[r, colRazon].Text : "").Trim();
                        string fechaText = (colFecha > 0 ? ws.Cells[r, colFecha].Text : "").Trim();
                        string compNum = (colComp > 0 ? ws.Cells[r, colComp].Text : "").Trim();
                        string secNum = (colSec > 0 ? ws.Cells[r, colSec].Text : "").Trim();
                        string autText = (colAut > 0 ? ws.Cells[r, colAut].Text : "").Trim();
                        decimal baseImp = (colBase > 0 ? ParseDecimal(ws.Cells[r, colBase].Text) : 0);
                        decimal porc = (colPorc > 0 ? ParseDecimal(ws.Cells[r, colPorc].Text) : 0);
                        decimal valRet = (colValor > 0 ? ParseDecimal(ws.Cells[r, colValor].Text) : 0);

                        DateTime fecha = DateTime.Today;
                        if (DateTime.TryParse(fechaText, out DateTime dtParsed))
                        {
                            fecha = dtParsed;
                        }
                        else if (DateTime.TryParseExact(fechaText, new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out dtParsed))
                        {
                            fecha = dtParsed;
                        }

                        string estab = "001", pto = "001", secuencial = "000000001";
                        if (!string.IsNullOrEmpty(compNum) && compNum.Contains("-"))
                        {
                            var parts = compNum.Split('-');
                            if (parts.Length >= 2) estab = parts[0].PadLeft(3, '0');
                            if (parts.Length >= 2) pto = parts[1].PadLeft(3, '0');
                            if (parts.Length >= 3) secuencial = parts[2].PadLeft(9, '0');
                        }
                        else if (!string.IsNullOrEmpty(secNum))
                        {
                            secuencial = secNum.PadLeft(9, '0');
                        }

                        var dto = new ArrastreComprobanteDto
                        {
                            OrdenId = ordenId,
                            RucEmisor = ruc,
                            RazonSocialEmisor = !string.IsNullOrEmpty(razon) ? razon : "Agente SRI",
                            TipoComprobanteRetenido = "01",
                            EstablecimientoRetencion = estab,
                            PuntoEmisionRetencion = pto,
                            SecuencialRetencion = secuencial,
                            FechaEmisionRetencion = fecha,
                            FechaPagoEfectiva = fecha,
                            PeriodoFiscalAnio = fecha.Year,
                            PeriodoFiscalMes = fecha.Month,
                            NumeroAutorizacionSRI = autText,
                            ClaveAccesoSRI = autText.Length == 49 ? autText : null,
                            NumeroAutorizacionFisica = autText.Length != 49 ? autText : null,
                            EsElectronico = autText.Length == 49,
                            TipoEmision = autText.Length == 49 ? "E" : "F",
                            BaseImponible = baseImp,
                            PorcentajeRetencion = porc > 0 ? porc : (baseImp > 0 && valRet > 0 ? Math.Round((valRet / baseImp) * 100m, 2) : 0),
                            ValorRetenidoTotal = valRet,
                            ExisteEnLevantamientoSri = true,
                            ExisteEnXml = false,
                            OrigenDato = "SRI_EXCEL",
                            EstadoAuditoria = EstadoAuditoriaComprobante.Validado,
                            UsuarioCarga = usuarioId,
                            FechaCarga = DateTime.Now
                        };

                        comprobantes.Add(dto);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error al extraer comprobantes desde Excel SRI: {0}", ex);
            }

            return comprobantes;
        }

        /// <summary>
        /// Extrae declaraciones de Formulario 104 tanto desde XML oficial del SRI como desde Excel (plantilla Cadena de IVA o exportaciones tabulares).
        /// </summary>
        public List<ArrastrePeriodoDto> ExtraerFormularios104(Stream stream, string fileName, int ordenId, int usuarioId)
        {
            var periodos = new List<ArrastrePeriodoDto>();
            if (stream == null || string.IsNullOrWhiteSpace(fileName)) return periodos;

            string ext = Path.GetExtension(fileName).ToLowerInvariant();
            if (ext == ".xml")
            {
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string xml = reader.ReadToEnd();
                    periodos = ExtraerFormularios104DesdeXml(xml, ordenId, usuarioId);
                }
            }
            else if (ext == ".xlsx" || ext == ".xlsm" || ext == ".xls")
            {
                periodos = ExtraerFormularios104DesdeExcel(stream, ordenId, usuarioId, fileName);
            }
            else if (ext == ".pdf")
            {
                var pdfService = new ArrastreIvaPdfExtractorService();
                periodos = pdfService.ExtraerFormularios104DesdePdf(stream, ordenId, usuarioId, fileName);
            }

            return periodos;
        }

        /// <summary>
        /// Extrae declaraciones mensuales de Formulario 104 desde archivo XML nativo del SRI (individual o múltiple).
        /// </summary>
        public List<ArrastrePeriodoDto> ExtraerFormularios104DesdeXml(string xmlContent, int ordenId, int usuarioId)
        {
            var lista = new List<ArrastrePeriodoDto>();
            if (string.IsNullOrWhiteSpace(xmlContent)) return lista;

            try
            {
                XDocument doc = XDocument.Parse(xmlContent);
                var root = doc.Root;
                if (root == null) return lista;

                var declElements = root.DescendantsAndSelf()
                    .Where(e => e.Name.LocalName.Equals("declaracion", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (declElements.Count == 0)
                {
                    declElements.Add(root);
                }

                foreach (var decl in declElements)
                {
                    var p = ProcesarNodoDeclaracionXml(decl, ordenId, usuarioId);
                    if (p != null && p.Mes > 0 && p.Anio > 0)
                    {
                        lista.Add(p);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error al extraer Formulario 104 desde XML: {0}", ex);
            }

            return lista;
        }

        /// <summary>
        /// Sobrecarga heredada para compatibilidad: extrae la primera declaración disponible del XML.
        /// </summary>
        public ArrastrePeriodoDto ExtraerFormulario104DesdeXml(string xmlContent, int ordenId, int usuarioId)
        {
            var lista = ExtraerFormularios104DesdeXml(xmlContent, ordenId, usuarioId);
            return lista != null && lista.Count > 0 ? lista[0] : null;
        }

        private ArrastrePeriodoDto ProcesarNodoDeclaracionXml(XElement root, int ordenId, int usuarioId)
        {
            if (root == null) return null;

            var periodo = new ArrastrePeriodoDto
            {
                OrdenId = ordenId,
                UsuarioModifica = usuarioId,
                FechaModificacion = DateTime.Now,
                TipoDeclaracion = "ORIGINAL",
                NumeroFormularioSRI = "Declarado"
            };

            var nodoMes = root.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("mes", StringComparison.OrdinalIgnoreCase) || e.Name.LocalName.Equals("mesFiscal", StringComparison.OrdinalIgnoreCase));
            var nodoAnio = root.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("anio", StringComparison.OrdinalIgnoreCase) || e.Name.LocalName.Equals("anioFiscal", StringComparison.OrdinalIgnoreCase) || e.Name.LocalName.Equals("ejercicioFiscal", StringComparison.OrdinalIgnoreCase));

            if (nodoMes != null && int.TryParse(nodoMes.Value, out int mes)) periodo.Mes = mes;
            if (nodoAnio != null && int.TryParse(nodoAnio.Value, out int anio)) periodo.Anio = anio;

            var nodoNumForm = root.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("numeroAdhesivo", StringComparison.OrdinalIgnoreCase) || e.Name.LocalName.Equals("numeroFormulario", StringComparison.OrdinalIgnoreCase) || e.Name.LocalName.Equals("secuencial", StringComparison.OrdinalIgnoreCase));
            if (nodoNumForm != null && !string.IsNullOrWhiteSpace(nodoNumForm.Value)) periodo.NumeroFormularioSRI = nodoNumForm.Value.Trim();

            var nodoTipo = root.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("tipoDeclaracion", StringComparison.OrdinalIgnoreCase) || e.Name.LocalName.Equals("descripcion", StringComparison.OrdinalIgnoreCase));
            if (nodoTipo != null && !string.IsNullOrWhiteSpace(nodoTipo.Value))
            {
                string t = nodoTipo.Value.ToUpperInvariant();
                periodo.TipoDeclaracion = t.Contains("SUST") ? "SUSTITUTIVA" : "ORIGINAL";
            }

            if (periodo.Anio == 0) periodo.Anio = DateTime.Today.Year;
            if (periodo.Mes == 0) periodo.Mes = 1;
            periodo.NombrePeriodo = string.Format("{0} {1}", new CultureInfo("es-EC").DateTimeFormat.GetMonthName(periodo.Mes), periodo.Anio);

            var casillas = root.Descendants().Where(e =>
                e.Name.LocalName.Equals("casilla", StringComparison.OrdinalIgnoreCase) ||
                e.Name.LocalName.Equals("campo", StringComparison.OrdinalIgnoreCase) ||
                e.Name.LocalName.Equals("detalle", StringComparison.OrdinalIgnoreCase));

            foreach (var c in casillas)
            {
                string codigo = (c.Attribute("id")?.Value ?? c.Attribute("numero")?.Value ?? c.Attribute("codigo")?.Value ?? c.Element("codigo")?.Value ?? c.Element("casilla")?.Value ?? c.Element("campo")?.Value ?? "").Trim();
                string valorStr = (c.Attribute("valor")?.Value ?? c.Element("valor")?.Value ?? c.Value ?? "").Trim();
                decimal val = ParseDecimal(valorStr);
                AsignarCasillaPeriodo(periodo, codigo, val);
            }

            return periodo;
        }

        /// <summary>
        /// Extrae declaraciones mensuales de Formulario 104 desde un libro Excel (formato matricial horizontal o tabular vertical).
        /// </summary>
        public List<ArrastrePeriodoDto> ExtraerFormularios104DesdeExcel(Stream stream, int ordenId, int usuarioId, string fileName)
        {
            var periodos = new List<ArrastrePeriodoDto>();
            if (stream == null || stream.Length == 0) return periodos;

            try
            {
                using (var pkg = new ExcelPackage(stream))
                {
                    if (pkg.Workbook.Worksheets.Count == 0) return periodos;

                    ExcelWorksheet ws = null;
                    foreach (var s in pkg.Workbook.Worksheets)
                    {
                        string nameClean = s.Name.Trim().ToLowerInvariant();
                        if (nameClean.Contains("ingreso") || nameClean.Contains("declaracion") || nameClean.Contains("104"))
                        {
                            ws = s;
                            break;
                        }
                    }
                    if (ws == null) ws = pkg.Workbook.Worksheets[1];
                    if (ws == null || ws.Dimension == null) return periodos;

                    int totalRows = ws.Dimension.Rows;
                    int totalCols = ws.Dimension.Columns;

                    var mesesDict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                    {
                        { "ENERO", 1 }, { "FEBRERO", 2 }, { "MARZO", 3 }, { "ABRIL", 4 },
                        { "MAYO", 5 }, { "JUNIO", 6 }, { "JULIO", 7 }, { "AGOSTO", 8 },
                        { "SEPTIEMBRE", 9 }, { "OCTUBRE", 10 }, { "NOVIEMBRE", 11 }, { "DICIEMBRE", 12 }
                    };

                    // Patrón A: Matriz Horizontal (plantilla oficial CADENA DE IVA CONTABILIDAD)
                    int filaMeses = 0;
                    var colMeses = new List<Tuple<int, int, string>>();

                    for (int r = 1; r <= Math.Min(totalRows, 15); r++)
                    {
                        var encontrados = new List<Tuple<int, int, string>>();
                        for (int c = 1; c <= totalCols; c++)
                        {
                            string cellVal = (ws.Cells[r, c].Text ?? "").Trim();
                            if (mesesDict.ContainsKey(cellVal))
                            {
                                encontrados.Add(Tuple.Create(c, mesesDict[cellVal], cellVal));
                            }
                        }

                        if (encontrados.Count >= 2)
                        {
                            filaMeses = r;
                            colMeses = encontrados;
                            break;
                        }
                    }

                    if (filaMeses > 0 && colMeses.Count > 0)
                    {
                        foreach (var mInfo in colMeses)
                        {
                            int colBase = mInfo.Item1;
                            int mesNum = mInfo.Item2;

                            int anio = 0;
                            for (int r = Math.Max(1, filaMeses - 3); r <= filaMeses; r++)
                            {
                                for (int cOffset = -2; cOffset <= 2; cOffset++)
                                {
                                    int colCheck = colBase + cOffset;
                                    if (colCheck >= 1 && colCheck <= totalCols)
                                    {
                                        string t = (ws.Cells[r, colCheck].Text ?? "").Trim();
                                        if (int.TryParse(t, out int aParsed) && aParsed >= 2000 && aParsed <= 2050)
                                        {
                                            anio = aParsed;
                                            break;
                                        }
                                    }
                                }
                                if (anio > 0) break;
                            }
                            if (anio == 0) anio = DateTime.Today.Year;

                            var p = new ArrastrePeriodoDto
                            {
                                OrdenId = ordenId,
                                Anio = anio,
                                Mes = mesNum,
                                NombrePeriodo = string.Format("{0} {1}", new CultureInfo("es-EC").DateTimeFormat.GetMonthName(mesNum), anio),
                                TipoDeclaracion = "ORIGINAL",
                                NumeroFormularioSRI = "Declarado",
                                UsuarioModifica = usuarioId,
                                FechaModificacion = DateTime.Now
                            };

                            for (int r = filaMeses + 1; r <= Math.Min(totalRows, filaMeses + 75); r++)
                            {
                                string cCode1 = (ws.Cells[r, colBase].Text ?? "").Trim();
                                string cCode2 = colBase + 2 <= totalCols ? (ws.Cells[r, colBase + 2].Text ?? "").Trim() : "";

                                if (!string.IsNullOrEmpty(cCode1))
                                {
                                    decimal val1 = colBase + 1 <= totalCols ? ObtenerValorCeldaDecimal(ws.Cells[r, colBase + 1]) : 0;
                                    AsignarCasillaPeriodo(p, cCode1, val1);
                                }
                                if (!string.IsNullOrEmpty(cCode2))
                                {
                                    decimal val2 = colBase + 3 <= totalCols ? ObtenerValorCeldaDecimal(ws.Cells[r, colBase + 3]) : 0;
                                    AsignarCasillaPeriodo(p, cCode2, val2);
                                }
                            }

                            if (p.Dec411 == 0 && filaMeses == 7)
                            {
                                p.Dec411 = ObtenerValorCeldaDecimal(ws.Cells[10, colBase + 1]);
                                p.Dec419 = ObtenerValorCeldaDecimal(ws.Cells[16, colBase + 1]);
                                p.Dec482 = ObtenerValorCeldaDecimal(ws.Cells[21, colBase + 3]);
                                p.Dec499 = ObtenerValorCeldaDecimal(ws.Cells[26, colBase + 3]);
                                p.Dec510 = ObtenerValorCeldaDecimal(ws.Cells[29, colBase + 1]);
                                p.Dec519 = ObtenerValorCeldaDecimal(ws.Cells[41, colBase + 1]);
                                p.Dec563 = ObtenerValorCeldaDecimal(ws.Cells[47, colBase + 3]);
                                p.Dec564 = ObtenerValorCeldaDecimal(ws.Cells[48, colBase + 3]);
                                p.Dec601 = ObtenerValorCeldaDecimal(ws.Cells[51, colBase + 3]);
                                p.Dec602 = ObtenerValorCeldaDecimal(ws.Cells[52, colBase + 3]);
                                p.Dec605 = ObtenerValorCeldaDecimal(ws.Cells[54, colBase + 3]);
                                p.Dec606 = ObtenerValorCeldaDecimal(ws.Cells[55, colBase + 3]);
                                p.Dec609 = ObtenerValorCeldaDecimal(ws.Cells[56, colBase + 3]);
                                p.Dec613 = ObtenerValorCeldaDecimal(ws.Cells[57, colBase + 3]);
                                p.Dec615 = ObtenerValorCeldaDecimal(ws.Cells[59, colBase + 3]);
                                p.Dec617 = ObtenerValorCeldaDecimal(ws.Cells[60, colBase + 3]);
                                p.Dec620 = ObtenerValorCeldaDecimal(ws.Cells[62, colBase + 3]);
                            }

                            periodos.Add(p);
                        }
                    }
                    else
                    {
                        // Patrón B: Formato Tabular / Filas como Períodos
                        int colPeriodo = 0, colAnio = 0, colMes = 0;
                        var colCasillas = new Dictionary<int, string>();

                        for (int c = 1; c <= totalCols; c++)
                        {
                            string h = (ws.Cells[1, c].Text ?? ws.Cells[2, c].Text ?? "").Trim();
                            if (h.IndexOf("periodo", StringComparison.OrdinalIgnoreCase) >= 0) colPeriodo = c;
                            else if (h.IndexOf("año", StringComparison.OrdinalIgnoreCase) >= 0 || h.IndexOf("anio", StringComparison.OrdinalIgnoreCase) >= 0) colAnio = c;
                            else if (h.IndexOf("mes", StringComparison.OrdinalIgnoreCase) >= 0) colMes = c;
                            else
                            {
                                var mMatch = System.Text.RegularExpressions.Regex.Match(h, @"\b(411|419|482|499|510|519|563|564|601|602|605|606|609|613|615|617|620)\b");
                                if (mMatch.Success)
                                {
                                    colCasillas[c] = mMatch.Value;
                                }
                            }
                        }

                        if (colCasillas.Count >= 3)
                        {
                            int startRow = ws.Cells[1, 1].Text.IndexOf("periodo", StringComparison.OrdinalIgnoreCase) >= 0 ? 2 : 3;
                            for (int r = startRow; r <= totalRows; r++)
                            {
                                int anio = 0, mes = 0;
                                if (colAnio > 0) int.TryParse(ws.Cells[r, colAnio].Text, out anio);
                                if (colMes > 0)
                                {
                                    string mStr = (ws.Cells[r, colMes].Text ?? "").Trim();
                                    if (mesesDict.ContainsKey(mStr)) mes = mesesDict[mStr];
                                    else int.TryParse(mStr, out mes);
                                }
                                if (colPeriodo > 0 && (anio == 0 || mes == 0))
                                {
                                    string pStr = (ws.Cells[r, colPeriodo].Text ?? "").Trim();
                                    foreach (var kvp in mesesDict)
                                    {
                                        if (pStr.IndexOf(kvp.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            mes = kvp.Value;
                                            break;
                                        }
                                    }
                                    var yMatch = System.Text.RegularExpressions.Regex.Match(pStr, @"\b(20\d{2})\b");
                                    if (yMatch.Success) int.TryParse(yMatch.Value, out anio);
                                }

                                if (mes > 0)
                                {
                                    if (anio == 0) anio = DateTime.Today.Year;
                                    var p = new ArrastrePeriodoDto
                                    {
                                        OrdenId = ordenId,
                                        Anio = anio,
                                        Mes = mes,
                                        NombrePeriodo = string.Format("{0} {1}", new CultureInfo("es-EC").DateTimeFormat.GetMonthName(mes), anio),
                                        TipoDeclaracion = "ORIGINAL",
                                        NumeroFormularioSRI = "Declarado",
                                        UsuarioModifica = usuarioId,
                                        FechaModificacion = DateTime.Now
                                    };

                                    foreach (var cKvp in colCasillas)
                                    {
                                        decimal val = ObtenerValorCeldaDecimal(ws.Cells[r, cKvp.Key]);
                                        AsignarCasillaPeriodo(p, cKvp.Value, val);
                                    }

                                    periodos.Add(p);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error al extraer declaraciones de Formulario 104 desde Excel: {0}", ex);
            }

            return periodos;
        }

        private static void AsignarCasillaPeriodo(ArrastrePeriodoDto p, string codigo, decimal val)
        {
            if (p == null || string.IsNullOrEmpty(codigo)) return;
            switch (codigo.Trim())
            {
                case "411": p.Dec411 = val; break;
                case "419": p.Dec419 = val; break;
                case "482": p.Dec482 = val; break;
                case "499": p.Dec499 = val; break;
                case "510": p.Dec510 = val; break;
                case "519": p.Dec519 = val; break;
                case "563": p.Dec563 = val; break;
                case "564": p.Dec564 = val; break;
                case "601": p.Dec601 = val; break;
                case "602": p.Dec602 = val; break;
                case "605": p.Dec605 = val; break;
                case "606": p.Dec606 = val; break;
                case "609": p.Dec609 = val; break;
                case "613": p.Dec613 = val; break;
                case "615": p.Dec615 = val; break;
                case "617": p.Dec617 = val; break;
                case "620": p.Dec620 = val; break;
            }
        }

        /// <summary>
        /// Detecta el rubro contable correspondiente entre los 5 rubros del Análisis de Arrastre IVA:
        /// 1. RETENCIONES_IVA (Activo - Requisito Formal SRI)
        /// 2. IVA_VENTAS (Débito Fiscal - Conciliación Interna)
        /// 3. IVA_COMPRAS (Crédito Adquisiciones - Conciliación Interna)
        /// 4. CREDITO_ADQUISICIONES (Saldo Adquisiciones Casilla 615 - Conciliación Interna)
        /// 5. CREDITO_RETENCIONES (Saldo Retenciones Casilla 617 - Requisito Formal SRI)
        /// Aplica una jerarquía estricta de 4 capas: Código > Nombre de Cuenta > Archivo > Glosa.
        /// Garantiza que menciones de comprobantes de retención en glosas de compras no desvíen la cuenta de Compras.
        /// No realiza defaulting ciego: si no coincide retorna null.
        /// </summary>
        public static string DetectarRubroContable(string codCuenta, string nomCuenta, string nombreArchivo, string muestraDetalle)
        {
            string normalizar(string s)
            {
                if (string.IsNullOrEmpty(s)) return "";
                string texto = s.ToUpperInvariant().Trim();
                texto = texto.Replace('Á', 'A').Replace('É', 'E').Replace('Í', 'I').Replace('Ó', 'O').Replace('Ú', 'U');
                return texto;
            }

            string cod = normalizar(codCuenta);
            string nom = normalizar(nomCuenta);
            string arch = normalizar(nombreArchivo);
            string det = normalizar(muestraDetalle);

            // =========================================================================
            // CAPA 1: CÓDIGO CONTABLE (Certeza técnica por Plan de Cuentas)
            // =========================================================================
            if (!string.IsNullOrEmpty(cod))
            {
                if (cod.StartsWith("1.1.03.04") || cod.StartsWith("1.01.03.04"))
                    return TipoMayorContable.CreditoRetenciones;
                if (cod.StartsWith("1.1.03.03") || cod.StartsWith("1.01.03.03"))
                    return TipoMayorContable.CreditoAdquisiciones;
                if (cod.StartsWith("1.1.03.02") || cod.StartsWith("1.01.03.02") || cod.StartsWith("1.1.04") || cod.StartsWith("1.01.04"))
                    return TipoMayorContable.IvaCompras;
                if (cod.StartsWith("2.1.01.01") || cod.StartsWith("2.01.01.01") || cod.StartsWith("2.1.07") || cod.StartsWith("2.01.07"))
                    return TipoMayorContable.IvaVentas;
                if (cod.StartsWith("2.1.01.05") || cod.StartsWith("2.01.01.05") || cod.StartsWith("1.1.02") || cod.StartsWith("1.01.02"))
                    return TipoMayorContable.RetencionesIva;
            }

            // =========================================================================
            // CAPA 2: NOMBRE DE CUENTA CONTABLE (Jerarquía superior sobre glosas)
            // =========================================================================
            if (!string.IsNullOrEmpty(nom))
            {
                // 2.1. Crédito Tributario por Retenciones
                if (nom.Contains("CREDITO") && (nom.Contains("RETENC") || nom.Contains("RF IVA")))
                    return TipoMayorContable.CreditoRetenciones;

                // 2.2. Crédito Tributario por Adquisiciones
                if (nom.Contains("CREDITO") && (nom.Contains("ADQUISIC") || (nom.Contains("COMPRA") && nom.Contains("SALDO"))))
                    return TipoMayorContable.CreditoAdquisiciones;

                // 2.3. IVA Compras (Crédito fiscal adquisiciones) - Inmune a palabras en glosas de movimiento
                if (nom.Contains("COMPRA") || nom.Contains("IVA COMPRA") || nom.Contains("IVA PAGADO") || nom.Contains("IVA CREDITO") || nom.Contains("IVA EN COMPRA"))
                    return TipoMayorContable.IvaCompras;

                // 2.4. IVA Ventas (Débito fiscal)
                if (nom.Contains("VENTA") || nom.Contains("IVA VENTA") || nom.Contains("DEBITO") || nom.Contains("IVA COBRADO") || nom.Contains("IVA EN VENTA"))
                    return TipoMayorContable.IvaVentas;

                // 2.5. Retenciones en la fuente de IVA efectuadas (Activo)
                if (nom.Contains("RETENC") || nom.Contains("RF IVA") || nom.Contains("RET IVA"))
                    return TipoMayorContable.RetencionesIva;
            }

            // =========================================================================
            // CAPA 3: NOMBRE DEL ARCHIVO (Cuando la cuenta no viene descrita en el Excel)
            // =========================================================================
            if (!string.IsNullOrEmpty(arch))
            {
                if (arch.Contains("CREDITO") && (arch.Contains("RETENC") || arch.Contains("RF")))
                    return TipoMayorContable.CreditoRetenciones;

                if (arch.Contains("ADQUISIC") || (arch.Contains("CREDITO") && arch.Contains("COMPRA")))
                    return TipoMayorContable.CreditoAdquisiciones;

                if (arch.Contains("COMPRA") || arch.Contains("IVA_COMPRA") || arch.Contains("IVA COMPRA"))
                    return TipoMayorContable.IvaCompras;

                if (arch.Contains("VENTA") || arch.Contains("IVA_VENTA") || arch.Contains("DEBITO"))
                    return TipoMayorContable.IvaVentas;

                if (arch.Contains("RETENC") || arch.Contains("RF_IVA") || arch.Contains("RF IVA"))
                    return TipoMayorContable.RetencionesIva;
            }

            // =========================================================================
            // CAPA 4: ANÁLISIS CONTEXTUAL DE GLOSA / DETALLE (Solo desempate de emergencia)
            // =========================================================================
            if (!string.IsNullOrEmpty(det))
            {
                if ((det.Contains("FACTURA CLIENTE") || det.Contains("VENTA") || det.Contains("DEBITO FISCAL")) && !det.Contains("PROVEEDOR") && !det.Contains("COMPRA"))
                    return TipoMayorContable.IvaVentas;

                if (det.Contains("RETENCION IVA RECIBIDA") || det.Contains("COMPROBANTE RETENCION RECIBIDO"))
                    return TipoMayorContable.RetencionesIva;
            }

            return null;
        }

        public static string ObtenerNombreRubro(string tipoMayor)
        {
            if (string.IsNullOrEmpty(tipoMayor)) return "No especificado";
            switch (tipoMayor.Trim().ToUpperInvariant())
            {
                case TipoMayorContable.RetencionesIva:
                    return "1. Retenciones en la Fuente de IVA (Activo)";
                case TipoMayorContable.IvaVentas:
                    return "2. IVA Ventas (Débito Fiscal)";
                case TipoMayorContable.IvaCompras:
                    return "3. IVA Compras (Crédito Adquisiciones)";
                case TipoMayorContable.CreditoAdquisiciones:
                    return "4. Crédito Tributario Adquisiciones";
                case TipoMayorContable.CreditoRetenciones:
                    return "5. Crédito Tributario Retenciones";
                default:
                    return tipoMayor;
            }
        }

        /// <summary>
        /// Extrae y procesa un Mayor Contable desde Excel, agrupando saldos y movimientos por período mensual.
        /// No impone nombres rígidos de cuentas: aplica mapeo heurístico y permite forzar el tipo de mayor y cuenta.
        /// Valida compatibilidad de rubro y evita defaulting ciego.
        /// </summary>
        public List<ArrastreCuentaMayorDto> ExtraerMayorContableDesdeExcel(
            Stream stream, 
            string tipoMayorManual, 
            string codigoCuentaManual, 
            string nombreCuentaManual, 
            int ordenId, 
            int usuarioId, 
            string nombreArchivo)
        {
            var lista = new List<ArrastreCuentaMayorDto>();
            if (stream == null || stream.Length == 0) return lista;

            try
            {
                using (var pkg = new ExcelPackage(stream))
                {
                    if (pkg.Workbook.Worksheets.Count == 0) return lista;
                    var ws = pkg.Workbook.Worksheets[1];
                    if (ws == null || ws.Dimension == null) return lista;

                    int totalRows = ws.Dimension.Rows;
                    int totalCols = ws.Dimension.Columns;

                    // 1. Identificar columnas del movimiento contable
                    int headerRow = 0;
                    int colFecha = 0, colPeriodo = 0, colCodigoCuenta = 0, colNombreCuenta = 0;
                    int colDetalle = 0, colDebe = 0, colHaber = 0, colSaldo = 0;

                    for (int r = 1; r <= Math.Min(totalRows, 25); r++)
                    {
                        for (int c = 1; c <= totalCols; c++)
                        {
                            string h = (ws.Cells[r, c].Text ?? "").Trim().ToUpperInvariant();
                            if (h.Contains("FECHA")) colFecha = c;
                            else if (h.Contains("PERIODO") || h.Contains("PERÍODO")) colPeriodo = c;
                            else if (h.Contains("CODIGOCUENTA") || h.Contains("COD_CUENTA") || h.Contains("CODIGO_CUENTA") || h.Contains("CODIGO CUENTA") || (h.StartsWith("COD") && h.Contains("CTA"))) colCodigoCuenta = c;
                            else if (h.Contains("NOMBRECUENTA") || h.Contains("NOMBRE_CUENTA") || h.Contains("NOMBRE CUENTA") || (h.Contains("NOMBRE") && h.Contains("CTA")) || h.Contains("DESCRIPCION_CUENTA")) colNombreCuenta = c;
                            else if (h.Contains("DETALLE") || h.Contains("CONCEPTO") || h.Contains("GLOSA")) colDetalle = c;
                            else if (h.Contains("DEBE") || h.Contains("DEBITO") || h.Contains("DÉBITO")) colDebe = c;
                            else if (h.Contains("HABER") || h.Contains("CREDITO") || h.Contains("CRÉDITO")) colHaber = c;
                            else if (h.Contains("SALDO")) colSaldo = c;
                        }

                        if (colFecha > 0 && (colDebe > 0 || colHaber > 0))
                        {
                            headerRow = r;
                            break;
                        }
                    }

                    if (headerRow == 0)
                    {
                        headerRow = 1;
                        colFecha = 1; colDetalle = 2; colDebe = 3; colHaber = 4; colSaldo = 5;
                    }

                    // 2. Extraer código y nombre de cuenta reales (sin nombres inventados como 'Mayor Contable 07_...')
                    string codCuentaDetectado = (codigoCuentaManual ?? "").Trim();
                    string nomCuentaDetectado = (nombreCuentaManual ?? "").Trim();

                    // Prioridad A: Columnas explícitas de cuenta en la fila de datos
                    if (string.IsNullOrEmpty(codCuentaDetectado) && colCodigoCuenta > 0)
                    {
                        for (int r = headerRow + 1; r <= Math.Min(totalRows, headerRow + 10); r++)
                        {
                            string val = (ws.Cells[r, colCodigoCuenta].Text ?? "").Trim();
                            if (!string.IsNullOrEmpty(val))
                            {
                                codCuentaDetectado = val;
                                break;
                            }
                        }
                    }

                    if (string.IsNullOrEmpty(nomCuentaDetectado) && colNombreCuenta > 0)
                    {
                        for (int r = headerRow + 1; r <= Math.Min(totalRows, headerRow + 10); r++)
                        {
                            string val = (ws.Cells[r, colNombreCuenta].Text ?? "").Trim();
                            if (!string.IsNullOrEmpty(val))
                            {
                                nomCuentaDetectado = val;
                                break;
                            }
                        }
                    }

                    // Prioridad B: Buscar en encabezados previos a la tabla (formato Mayor de Libro tradicional)
                    if (string.IsNullOrEmpty(codCuentaDetectado) || string.IsNullOrEmpty(nomCuentaDetectado))
                    {
                        for (int r = 1; r < headerRow; r++)
                        {
                            for (int c = 1; c <= totalCols; c++)
                            {
                                string text = (ws.Cells[r, c].Text ?? "").Trim();
                                if (string.IsNullOrEmpty(text)) continue;

                                string textUpper = text.ToUpperInvariant();
                                if (string.IsNullOrEmpty(codCuentaDetectado) && (textUpper.StartsWith("CUENTA:") || textUpper.StartsWith("CODIGO:") || textUpper.StartsWith("CÓDIGO:")))
                                {
                                    string val = text.Substring(text.IndexOf(':') + 1).Trim();
                                    if (!string.IsNullOrEmpty(val)) codCuentaDetectado = val;
                                    else if (c < totalCols) codCuentaDetectado = (ws.Cells[r, c + 1].Text ?? "").Trim();
                                }
                                else if (string.IsNullOrEmpty(nomCuentaDetectado) && (textUpper.StartsWith("NOMBRE:") || textUpper.StartsWith("DESCRIPCION:")))
                                {
                                    string val = text.Substring(text.IndexOf(':') + 1).Trim();
                                    if (!string.IsNullOrEmpty(val)) nomCuentaDetectado = val;
                                    else if (c < totalCols) nomCuentaDetectado = (ws.Cells[r, c + 1].Text ?? "").Trim();
                                }
                            }
                        }
                    }

                    // 3. Obtener muestra de detalle para análisis contextual
                    string muestraDetalle = "";
                    if (colDetalle > 0)
                    {
                        for (int r = headerRow + 1; r <= Math.Min(totalRows, headerRow + 5); r++)
                        {
                            muestraDetalle += " " + (ws.Cells[r, colDetalle].Text ?? "").Trim();
                        }
                    }

                    // 4. Clasificación y Validación del Rubro Contable
                    string detectedRubro = DetectarRubroContable(codCuentaDetectado, nomCuentaDetectado, nombreArchivo, muestraDetalle);

                    string tipoFinal;
                    if (!string.IsNullOrEmpty(tipoMayorManual) && tipoMayorManual != "AUTO")
                    {
                        // Si el usuario seleccionó un rubro explícito, validar compatibilidad
                        if (detectedRubro != null && !string.Equals(detectedRubro, tipoMayorManual, StringComparison.OrdinalIgnoreCase))
                        {
                            string descSeleccionado = ObtenerNombreRubro(tipoMayorManual);
                            string descDetectado = ObtenerNombreRubro(detectedRubro);
                            throw new InvalidOperationException(string.Format(
                                "Incompatibilidad de rubro contable: Ha seleccionado '{0}', pero el contenido del archivo '{1}' corresponde a '{2}' (Cuenta: {3} - {4}). Por favor seleccione el rubro correcto o elija 'Detección Automática'.",
                                descSeleccionado, nombreArchivo, descDetectado, 
                                string.IsNullOrEmpty(codCuentaDetectado) ? "S/C" : codCuentaDetectado,
                                string.IsNullOrEmpty(nomCuentaDetectado) ? "Sin nombre" : nomCuentaDetectado));
                        }
                        tipoFinal = tipoMayorManual;
                    }
                    else
                    {
                        // Detección automática solicitada
                        if (detectedRubro == null)
                        {
                            throw new InvalidOperationException(string.Format(
                                "No se pudo determinar automáticamente el rubro contable del archivo '{0}'. Por favor seleccione manualmente el rubro correspondiente en el menú desplegable.",
                                nombreArchivo));
                        }
                        tipoFinal = detectedRubro;
                    }

                    // Nombres definitivos sin inventar nombres ficticios basados en el archivo
                    if (string.IsNullOrEmpty(nomCuentaDetectado))
                    {
                        nomCuentaDetectado = ObtenerNombreRubro(tipoFinal);
                    }
                    if (string.IsNullOrEmpty(codCuentaDetectado))
                    {
                        codCuentaDetectado = "S/C";
                    }

                    // 5. Agrupar por mes y año
                    var movimientosPorPeriodo = new Dictionary<string, List<Tuple<DateTime, decimal, decimal, decimal>>>();

                    for (int r = headerRow + 1; r <= totalRows; r++)
                    {
                        string fechaText = (colFecha > 0 ? ws.Cells[r, colFecha].Text : "").Trim();
                        if (string.IsNullOrEmpty(fechaText)) continue;

                        DateTime f;
                        if (!DateTime.TryParse(fechaText, out f))
                        {
                            if (!DateTime.TryParseExact(fechaText, new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out f))
                                continue;
                        }

                        decimal debe = (colDebe > 0 ? ParseDecimal(ws.Cells[r, colDebe].Text) : 0);
                        decimal haber = (colHaber > 0 ? ParseDecimal(ws.Cells[r, colHaber].Text) : 0);
                        decimal saldo = (colSaldo > 0 ? ParseDecimal(ws.Cells[r, colSaldo].Text) : 0);

                        string key = string.Format("{0}_{1}", f.Year, f.Month);
                        if (!movimientosPorPeriodo.ContainsKey(key))
                        {
                            movimientosPorPeriodo[key] = new List<Tuple<DateTime, decimal, decimal, decimal>>();
                        }
                        movimientosPorPeriodo[key].Add(Tuple.Create(f, debe, haber, saldo));
                    }

                    foreach (var kvp in movimientosPorPeriodo)
                    {
                        string[] parts = kvp.Key.Split('_');
                        int anio = int.Parse(parts[0]);
                        int mes = int.Parse(parts[1]);
                        var movs = kvp.Value;

                        decimal totalDebe = movs.Sum(m => m.Item2);
                        decimal totalHaber = movs.Sum(m => m.Item3);
                        decimal saldoInicial = movs.First().Item4 - movs.First().Item2 + movs.First().Item3;
                        decimal saldoFinal = movs.Last().Item4;

                        lista.Add(new ArrastreCuentaMayorDto
                        {
                            OrdenId = ordenId,
                            Anio = anio,
                            Mes = mes,
                            TipoMayor = tipoFinal,
                            CodigoCuenta = codCuentaDetectado,
                            NombreCuenta = nomCuentaDetectado,
                            SaldoInicial = saldoInicial,
                            Debitos = totalDebe,
                            Creditos = totalHaber,
                            SaldoFinal = saldoFinal,
                            ArchivoOrigen = nombreArchivo,
                            UsuarioCarga = usuarioId,
                            FechaCarga = DateTime.Now
                        });
                    }
                }
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error al extraer mayor contable desde Excel: {0}", ex);
                throw new ApplicationException("Error al procesar el archivo del mayor contable: " + ex.Message, ex);
            }

            return lista;
        }
    }
}
