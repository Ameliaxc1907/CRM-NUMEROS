using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Web;
using Docnet.Core;
using Docnet.Core.Models;
using OfficeOpenXml;
using Tesseract;
using UglyToad.PdfPig;

namespace AspxMvc.GestionTributaria
{
    public enum FormatoDocumentoIva
    {
        Desconocido = 0,
        ExcelXlsx = 1,
        PdfDigital = 2,
        PdfEscaneadoOcr = 3
    }

    [Serializable]
    public sealed class ComprobanteDocumentoIva
    {
        public string OrigenHojaOPagina { get; set; }
        public string RucOEmisor { get; set; }
        public string NumeroComprobante { get; set; }
        public DateTime? Fecha { get; set; }
        public decimal? IvaFacturado { get; set; }
        public decimal? IvaSolicitado { get; set; }
        public decimal? IceSolicitado { get; set; }
        public string TipoGasto { get; set; }
        public bool Incompleto { get; set; }
        public bool Duplicado { get; set; }
        public bool ImporteAmbiguo { get; set; }
        public bool ExcluidoDelTotal { get; set; }
        public string Observacion { get; set; }
    }

    [Serializable]
    public sealed class ResultadoLectorDocumentalIva
    {
        public bool LecturaExitosa { get; set; }
        public string ArchivoOriginal { get; set; }
        public FormatoDocumentoIva FormatoDetectado { get; set; }
        public string EtiquetaFormato { get; set; }
        public int NumeroHojasOPaginas { get; set; }
        public bool UsoOcr { get; set; }
        public string IdentificacionDetectada { get; set; }
        public string PeriodoDetectado { get; set; }
        public decimal? TotalIvaFacturado { get; set; }
        public decimal TotalIvaSolicitado { get; set; }
        public decimal? TotalDeclarado { get; set; }
        public decimal? DiferenciaTotal { get; set; }
        public bool IdentificacionNoCoincide { get; set; }
        public bool PeriodoNoCoincide { get; set; }
        public bool TieneDiscrepanciaBloqueante { get; set; }
        public int FilasNoLeidas { get; set; }
        public List<ComprobanteDocumentoIva> Comprobantes { get; private set; }
        public List<string> Advertencias { get; private set; }
        public List<string> Errores { get; private set; }

        public ResultadoLectorDocumentalIva()
        {
            Comprobantes = new List<ComprobanteDocumentoIva>();
            Advertencias = new List<string>();
            Errores = new List<string>();
        }
    }

    /// <summary>
    /// Motor documental común para lectura de Excel (.xlsx), PDF digital y PDF escaneado (OCR local)
    /// en solicitudes de Devolución de IVA Tercera Edad (Servicio 61). No persiste datos en BD.
    /// </summary>
    public static class LectorDocumentalIvaService
    {
        public const long MaxTamanoBytes = 10L * 1024L * 1024L;
        public const int MaxPaginasPdf = 50;

        public static ResultadoLectorDocumentalIva Analizar(
            Stream stream,
            string nombreArchivo,
            string identificacionClienteEsperada = null,
            string periodoEsperado = null,
            string rutaTessData = null)
        {
            var res = new ResultadoLectorDocumentalIva
            {
                ArchivoOriginal = Path.GetFileName(nombreArchivo ?? string.Empty)
            };

            if (stream == null || string.IsNullOrWhiteSpace(res.ArchivoOriginal))
            {
                res.Errores.Add("Seleccione un archivo Excel (.xlsx) o PDF (.pdf) antes de analizar.");
                return res;
            }

            byte[] bytes;
            using (var ms = new MemoryStream())
            {
                stream.CopyTo(ms);
                bytes = ms.ToArray();
            }

            if (bytes.Length == 0)
            {
                res.Errores.Add("El archivo está vacío.");
                return res;
            }
            if (bytes.Length > MaxTamanoBytes)
            {
                res.Errores.Add("El archivo supera el límite máximo permitido de 10 MB.");
                return res;
            }

            string ext = Path.GetExtension(res.ArchivoOriginal).ToLowerInvariant();
            if (ext != ".xlsx" && ext != ".pdf")
            {
                res.Errores.Add("Formato no admitido (" + ext + "). Use archivos .xlsx o .pdf.");
                return res;
            }

            if (ext == ".xlsx")
            {
                if (!EsZipXlsxValido(bytes))
                {
                    res.Errores.Add("El archivo .xlsx está corrupto o su firma binaria no corresponde a un libro Excel válido.");
                    return res;
                }
                res.FormatoDetectado = FormatoDocumentoIva.ExcelXlsx;
                res.EtiquetaFormato = "Excel (.xlsx)";
                try
                {
                    LeerXlsx(bytes, res);
                }
                catch (Exception ex)
                {
                    res.Errores.Add("No se pudo leer el archivo Excel: " + ex.Message);
                }
            }
            else
            {
                if (!EsPdfValido(bytes))
                {
                    res.Errores.Add("El archivo .pdf está corrupto o su cabecera binaria no corresponde a un documento PDF válido.");
                    return res;
                }
                try
                {
                    LeerPdf(bytes, res, identificacionClienteEsperada, periodoEsperado, rutaTessData);
                }
                catch (Exception ex)
                {
                    res.Errores.Add("No se pudo procesar el archivo PDF: " + ex.Message);
                }
            }

            CalcularTotalesYDuplicados(res);
            ValidarIdentificacionPeriodoYReconciliacion(res, identificacionClienteEsperada, periodoEsperado);
            if (res.Errores.Count == 0 && res.Comprobantes.Count == 0)
                res.Advertencias.Add("No se identificaron comprobantes válidos en el documento.");
            res.LecturaExitosa = res.Errores.Count == 0;
            return res;
        }

        private static bool EsZipXlsxValido(byte[] b)
        {
            return b.Length >= 4 && b[0] == 0x50 && b[1] == 0x4B && b[2] == 0x03 && b[3] == 0x04;
        }

        private static bool EsPdfValido(byte[] b)
        {
            return b.Length >= 4 && b[0] == 0x25 && b[1] == 0x50 && b[2] == 0x44 && b[3] == 0x46;
        }

        private static void LeerXlsx(byte[] bytes, ResultadoLectorDocumentalIva res)
        {
            using (var ms = new MemoryStream(bytes))
            using (var pkg = new ExcelPackage(ms))
            {
                res.NumeroHojasOPaginas = pkg.Workbook.Worksheets.Count;
                foreach (var ws in pkg.Workbook.Worksheets)
                {
                    if (ws.Dimension == null) continue;

                    int headerRow = -1;
                    var cols = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    for (int r = 1; r <= Math.Min(10, ws.Dimension.End.Row); r++)
                    {
                        var rowHeaders = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                        for (int c = 1; c <= ws.Dimension.End.Column; c++)
                        {
                            string h = NormalizarEncabezado(ws.Cells[r, c].Text);
                            if (!string.IsNullOrEmpty(h) && !rowHeaders.ContainsKey(h))
                                rowHeaders[h] = c;
                        }
                        int colEm = BuscarColumna(rowHeaders, "RUC", "NOMBRE COMERCIAL", "RAZON SOCIAL");
                        int colCmp = BuscarColumna(rowHeaders, "COMPROBANTE", "FACTURA");
                        int colIv = BuscarColumna(rowHeaders, "IVA SOLICITADO", "IVA FACTURADO", "MONTO IVA");
                        if (rowHeaders.Count >= 3 && colEm > 0 && colCmp > 0 && colIv > 0 && colEm != colCmp && colCmp != colIv)
                        {
                            headerRow = r;
                            cols = rowHeaders;
                            break;
                        }
                    }

                    if (headerRow < 0) continue;

                    int colRuc = BuscarColumna(cols, "RUC");
                    int colNombre = BuscarColumna(cols, "NOMBRE COMERCIAL", "RAZON SOCIAL");
                    int colComp = BuscarColumna(cols, "COMPROBANTE", "FACTURA");
                    int colFecha = BuscarColumna(cols, "FECHA");
                    int colDia = BuscarColumna(cols, "DIA");
                    int colMes = BuscarColumna(cols, "MES");
                    int colAnio = BuscarColumna(cols, "ANO", "AÑO");
                    int colIvaFact = BuscarColumna(cols, "IVA FACTURADO", "MONTO IVA");
                    int colIvaSol = BuscarColumna(cols, "IVA SOLICITADO");
                    int colIceSol = BuscarColumna(cols, "ICE SOLICITADO", "ICE");
                    int colGasto = BuscarColumna(cols, "TIPO DE GASTO", "GASTO");

                    if (colIvaFact <= 0)
                        res.Advertencias.Add("Hoja '" + ws.Name + "': no incluye columna de IVA facturado.");
                    if (colRuc <= 0 && colNombre > 0)
                        res.Advertencias.Add("Hoja '" + ws.Name + "': incluye razón social sin columna RUC proveedor.");

                    for (int r = headerRow + 1; r <= ws.Dimension.End.Row; r++)
                    {
                        var rowTexts = Enumerable.Range(1, ws.Dimension.End.Column).Select(c => ws.Cells[r, c].Text.Trim()).ToList();
                        if (rowTexts.All(string.IsNullOrWhiteSpace)) continue;
                        if (rowTexts.Any(t => t.StartsWith("TOTAL", StringComparison.OrdinalIgnoreCase)
                            || t.StartsWith("NOTA", StringComparison.OrdinalIgnoreCase)))
                            continue;

                        string compRaw = colComp > 0 ? ws.Cells[r, colComp].Text.Trim() : string.Empty;
                        var mSerie = Regex.Match(compRaw, @"\d{3}-\d{3}-\d{6,9}");
                        string comp = mSerie.Success ? mSerie.Value : compRaw;
                        string rucOEmisor = colRuc > 0
                            ? LeerTextoCelda(ws.Cells[r, colRuc])
                            : (colNombre > 0 ? ws.Cells[r, colNombre].Text.Trim() : string.Empty);

                        DateTime? fecha = null;
                        if (colFecha > 0)
                            fecha = ParsearFecha(ws.Cells[r, colFecha].Value, ws.Cells[r, colFecha].Text);
                        else if (colDia > 0 && colMes > 0 && colAnio > 0)
                        {
                            int d, m, a;
                            if (int.TryParse(ws.Cells[r, colDia].Text, out d)
                                && int.TryParse(ws.Cells[r, colMes].Text, out m)
                                && int.TryParse(ws.Cells[r, colAnio].Text, out a)
                                && a >= 2000 && a <= 2100 && m >= 1 && m <= 12 && d >= 1 && d <= 31)
                            {
                                fecha = new DateTime(a, m, d);
                            }
                        }

                        string advF = null, advS = null;
                        decimal? ivaFact = colIvaFact > 0 ? ParsearDecimal(ws.Cells[r, colIvaFact].Value, ws.Cells[r, colIvaFact].Text, out advF) : (decimal?)null;
                        decimal? ivaSol = colIvaSol > 0 ? ParsearDecimal(ws.Cells[r, colIvaSol].Value, ws.Cells[r, colIvaSol].Text, out advS) : (decimal?)null;
                        decimal? iceSol = colIceSol > 0 ? ParsearDecimal(ws.Cells[r, colIceSol].Value, ws.Cells[r, colIceSol].Text, out _) : (decimal?)null;

                        var obs = new List<string>();
                        if (!string.IsNullOrEmpty(advS)) obs.Add(advS);
                        if (ivaFact.HasValue && ivaSol.HasValue && ivaSol.Value > ivaFact.Value)
                            obs.Add("IVA solicitado mayor al IVA facturado.");
                        bool incompleto = string.IsNullOrWhiteSpace(rucOEmisor) || string.IsNullOrWhiteSpace(comp) || !ivaSol.HasValue;
                        if (incompleto && string.IsNullOrEmpty(advS))
                            obs.Add("Registro incompleto.");

                        res.Comprobantes.Add(new ComprobanteDocumentoIva
                        {
                            OrigenHojaOPagina = ws.Name,
                            RucOEmisor = rucOEmisor,
                            NumeroComprobante = comp,
                            Fecha = fecha,
                            IvaFacturado = ivaFact,
                            IvaSolicitado = ivaSol,
                            IceSolicitado = iceSol,
                            TipoGasto = colGasto > 0 ? ws.Cells[r, colGasto].Text.Trim() : string.Empty,
                            Incompleto = incompleto,
                            ImporteAmbiguo = !string.IsNullOrEmpty(advS),
                            Observacion = string.Join(" ", obs)
                        });
                    }
                }
            }
        }

        private static void LeerPdf(
            byte[] bytes,
            ResultadoLectorDocumentalIva res,
            string idClienteEsperada,
            string periodoEsperado,
            string rutaTessData)
        {
            var textoPorPagina = new List<string>();
            using (var doc = PdfDocument.Open(bytes))
            {
                res.NumeroHojasOPaginas = doc.NumberOfPages;
                if (res.NumeroHojasOPaginas > MaxPaginasPdf)
                {
                    res.Errores.Add("El PDF supera el límite máximo de " + MaxPaginasPdf + " páginas.");
                    return;
                }
                foreach (var page in doc.GetPages())
                {
                    var words = page.GetWords().ToList();
                    if (words.Count == 0)
                    {
                        textoPorPagina.Add(string.Empty);
                        continue;
                    }
                    var rows = words
                        .GroupBy(w => Math.Round(w.BoundingBox.Bottom / 4.0) * 4.0)
                        .OrderByDescending(g => g.Key)
                        .Select(g => string.Join(" ", g.OrderBy(w => w.BoundingBox.Left).Select(w => w.Text)));
                    textoPorPagina.Add(string.Join("\n", rows));
                }
            }

            string todoTexto = string.Join("\n", textoPorPagina);
            bool esDigital = !string.IsNullOrWhiteSpace(todoTexto) && todoTexto.Trim().Length >= 40;
            if (esDigital)
            {
                res.FormatoDetectado = FormatoDocumentoIva.PdfDigital;
                res.EtiquetaFormato = "PDF digital";
                res.UsoOcr = false;
                for (int i = 0; i < textoPorPagina.Count; i++)
                    ParsearTextoLineas(textoPorPagina[i], "Pág. " + (i + 1), res, idClienteEsperada, periodoEsperado);
                return;
            }

            res.FormatoDetectado = FormatoDocumentoIva.PdfEscaneadoOcr;
            res.EtiquetaFormato = "PDF escaneado (OCR local)";
            res.UsoOcr = true;
            res.Advertencias.Add("El PDF no contiene texto digital seleccionable; se aplicó OCR local. Verifique los valores antes de confirmar.");

            string tessDir = ResolverRutaTessData(rutaTessData);
            if (string.IsNullOrEmpty(tessDir))
            {
                res.Errores.Add("No se encontró el diccionario OCR (App_Data\\tessdata\\spa.traineddata).");
                return;
            }

            ConfigurarRutaNativa();
            using (var engine = new TesseractEngine(tessDir, "spa", EngineMode.Default))
            using (var docReader = DocLib.Instance.GetDocReader(bytes, new PageDimensions(2100, 2970)))
            {
                int paginas = docReader.GetPageCount();
                res.NumeroHojasOPaginas = paginas;
                if (paginas > MaxPaginasPdf)
                {
                    res.Errores.Add("El PDF supera el límite máximo de " + MaxPaginasPdf + " páginas.");
                    return;
                }
                for (int i = 0; i < paginas; i++)
                {
                    using (var pageReader = docReader.GetPageReader(i))
                    {
                        byte[] raw = pageReader.GetImage();
                        int w = pageReader.GetPageWidth();
                        int h = pageReader.GetPageHeight();
                        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                        {
                            var rect = new Rectangle(0, 0, w, h);
                            var bmpData = bmp.LockBits(rect, ImageLockMode.WriteOnly, bmp.PixelFormat);
                            Marshal.Copy(raw, 0, bmpData.Scan0, raw.Length);
                            bmp.UnlockBits(bmpData);
                            using (var ms = new MemoryStream())
                            {
                                bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                                using (var pix = Pix.LoadFromMemory(ms.ToArray()))
                                using (var page = engine.Process(pix))
                                {
                                    ParsearTextoLineas(page.GetText() ?? string.Empty, "OCR Pág. " + (i + 1), res, idClienteEsperada, periodoEsperado);
                                }
                            }
                        }
                    }
                }
            }
        }

        internal static string ResolverRutaTessData(string rutaExplicita)
        {
            if (!string.IsNullOrWhiteSpace(rutaExplicita) && File.Exists(Path.Combine(rutaExplicita, "spa.traineddata")))
                return rutaExplicita;
            if (HttpContext.Current != null && HttpContext.Current.Server != null)
            {
                string mapped = HttpContext.Current.Server.MapPath("~/App_Data/tessdata");
                if (File.Exists(Path.Combine(mapped, "spa.traineddata"))) return mapped;
            }
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string p1 = Path.Combine(baseDir, "App_Data", "tessdata");
            if (File.Exists(Path.Combine(p1, "spa.traineddata"))) return p1;
            string p2 = Path.Combine(baseDir, "tessdata");
            if (File.Exists(Path.Combine(p2, "spa.traineddata"))) return p2;
            return null;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool SetDllDirectory(string lpPathName);

        internal static void ConfigurarRutaNativa()
        {
            string binDir = HttpRuntime.AppDomainAppId != null ? HttpRuntime.BinDirectory : AppDomain.CurrentDomain.BaseDirectory;
            if (!string.IsNullOrWhiteSpace(binDir) && Directory.Exists(binDir))
            {
                string archDir = Path.Combine(binDir, IntPtr.Size == 8 ? "x64" : "x86");
                if (Directory.Exists(archDir))
                    SetDllDirectory(archDir);
                TesseractEnviornment.CustomSearchPath = binDir;
            }
        }

        private static void ParsearTextoLineas(
            string texto,
            string origen,
            ResultadoLectorDocumentalIva res,
            string idEsperada,
            string periodoEsperado)
        {
            string src = texto ?? string.Empty;
            if (string.IsNullOrEmpty(res.IdentificacionDetectada))
            {
                var mId = Regex.Match(src, @"Identificaci[oó]n[^:\r\n]*:\s*(\d{10,13})\b", RegexOptions.IgnoreCase);
                if (!mId.Success)
                    mId = Regex.Match(src, @"Identificaci[oó]n[^\r\n]*[\r\n]+\s*(\d{10,13})\b", RegexOptions.IgnoreCase);
                if (mId.Success)
                    res.IdentificacionDetectada = mId.Groups[1].Value;
            }
            if (string.IsNullOrEmpty(res.PeriodoDetectado))
            {
                var mPer = Regex.Match(src, @"Per[ií]odo[^:\r\n]*:\s*([A-Za-záéíóúñ]+\s+\d{4})", RegexOptions.IgnoreCase);
                if (mPer.Success)
                    res.PeriodoDetectado = mPer.Groups[1].Value.Trim();
            }
            if (!res.TotalDeclarado.HasValue)
            {
                var mTot = Regex.Match(src, @"Total\s+solicitado[\s\r\n:]*?(?:USD|\$)?\s*(\d+(?:[.,]\d{1,2}))", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                if (mTot.Success)
                {
                    string advTot;
                    decimal? totDecl = ParsearDecimal(null, mTot.Groups[1].Value, out advTot);
                    if (totDecl.HasValue)
                        res.TotalDeclarado = totDecl.Value;
                }
            }

            foreach (string rawLine in src.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line) || Regex.IsMatch(line, @"^\d+\s*/\s*\d+$"))
                    continue;

                var m = Regex.Match(
                    line,
                    @"^(?:\d+\s+)?(?<ruc>\d{13})\s+(?<comp>\d{3}-\d{3}-\d{1,9})\s+(?<fecha>(?:\d{2}/\d{2}/\d{4}|\d{4}-\d{2}-\d{2}))\s+\$?\s*(?<m1>[^\s]+)(?:\s+\$?\s*(?<m2>[^\s]+))?(?:\s+(?<gasto>.+))?$");
                if (m.Success)
                {
                    string m1Raw = m.Groups["m1"].Value;
                    string m2Raw = m.Groups["m2"].Success ? m.Groups["m2"].Value : null;
                    string gastoRest = m.Groups["gasto"].Success ? m.Groups["gasto"].Value.Trim() : string.Empty;
                    bool m2EsImporte = !string.IsNullOrEmpty(m2Raw) &&
                        (Regex.IsMatch(m2Raw, @"^[\$\d]") || string.Equals(m2Raw, "NaN", StringComparison.OrdinalIgnoreCase));

                    string advF = null, advS = null;
                    decimal? fact = null;
                    decimal? sol;
                    string tipoGasto;
                    if (m2EsImporte)
                    {
                        fact = ParsearDecimal(null, m1Raw, out advF);
                        sol = ParsearDecimal(null, m2Raw, out advS);
                        tipoGasto = gastoRest;
                    }
                    else
                    {
                        sol = ParsearDecimal(null, m1Raw, out advS);
                        tipoGasto = string.IsNullOrEmpty(m2Raw)
                            ? gastoRest
                            : (m2Raw + (string.IsNullOrEmpty(gastoRest) ? string.Empty : " " + gastoRest)).Trim();
                    }

                    bool ambiguo = !string.IsNullOrEmpty(advF) || !string.IsNullOrEmpty(advS);
                    var obs = new List<string>();
                    if (!string.IsNullOrEmpty(advF)) obs.Add(advF);
                    if (!string.IsNullOrEmpty(advS)) obs.Add(advS);
                    if (fact.HasValue && sol.HasValue && sol.Value > fact.Value)
                        obs.Add("IVA solicitado mayor al IVA facturado.");

                    res.Comprobantes.Add(new ComprobanteDocumentoIva
                    {
                        OrigenHojaOPagina = origen,
                        RucOEmisor = m.Groups["ruc"].Value,
                        NumeroComprobante = m.Groups["comp"].Value,
                        Fecha = ParsearFecha(null, m.Groups["fecha"].Value),
                        IvaFacturado = fact,
                        IvaSolicitado = sol,
                        TipoGasto = tipoGasto,
                        ImporteAmbiguo = ambiguo,
                        Incompleto = ambiguo || !sol.HasValue,
                        Observacion = string.Join(" ", obs)
                    });
                }
                else if (line.IndexOf("AMBIGU", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    res.Advertencias.Add("Importe ambiguo detectado en " + origen + ": " + line);
                }
                else if (Regex.IsMatch(line, @"\b\d{13}\b") || Regex.IsMatch(line, @"\b\d{3}-\d{3}-\d{1,9}\b"))
                {
                    res.FilasNoLeidas++;
                }
            }
        }

        private static void ValidarIdentificacionPeriodoYReconciliacion(
            ResultadoLectorDocumentalIva res,
            string idEsperada,
            string periodoEsperado)
        {
            if (!string.IsNullOrWhiteSpace(res.IdentificacionDetectada) &&
                !string.IsNullOrWhiteSpace(idEsperada) &&
                !IdentificacionCoincide(res.IdentificacionDetectada, idEsperada))
            {
                res.IdentificacionNoCoincide = true;
                res.Advertencias.Add("La identificación detectada (" + res.IdentificacionDetectada + ") no coincide con el cliente de la orden (" + idEsperada + ").");
            }

            var fechas = res.Comprobantes.Where(c => c.Fecha.HasValue).Select(c => c.Fecha.Value.Date).ToList();
            if (string.IsNullOrWhiteSpace(res.PeriodoDetectado) && fechas.Count > 0)
            {
                DateTime minF = fechas.Min();
                DateTime maxF = fechas.Max();
                res.PeriodoDetectado = minF.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + " a " + maxF.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            }

            if (!string.IsNullOrWhiteSpace(periodoEsperado))
            {
                DateTime expIni, expFin;
                if (TryParsePeriodoEsperado(periodoEsperado, out expIni, out expFin))
                {
                    if (fechas.Count > 0 && fechas.Any(f => f < expIni || f > expFin))
                    {
                        res.PeriodoNoCoincide = true;
                        res.Advertencias.Add("El período de los comprobantes (" + res.PeriodoDetectado + ") no coincide con el período de la orden (" + periodoEsperado + ").");
                    }
                    else if (fechas.Count == 0 && !string.IsNullOrWhiteSpace(res.PeriodoDetectado))
                    {
                        DateTime detIni, detFin;
                        if (TryParsePeriodoEsperado(res.PeriodoDetectado, out detIni, out detFin))
                        {
                            if (detIni < expIni || detFin > expFin)
                            {
                                res.PeriodoNoCoincide = true;
                                res.Advertencias.Add("El período detectado (" + res.PeriodoDetectado + ") difiere del período de la orden (" + periodoEsperado + ").");
                            }
                        }
                        else if (!string.Equals(res.PeriodoDetectado, periodoEsperado, StringComparison.OrdinalIgnoreCase))
                        {
                            res.PeriodoNoCoincide = true;
                            res.Advertencias.Add("El período detectado (" + res.PeriodoDetectado + ") difiere del período de la orden (" + periodoEsperado + ").");
                        }
                    }
                }
                else if (!string.IsNullOrWhiteSpace(res.PeriodoDetectado) &&
                         !string.Equals(res.PeriodoDetectado, periodoEsperado, StringComparison.OrdinalIgnoreCase))
                {
                    res.PeriodoNoCoincide = true;
                    res.Advertencias.Add("El período detectado (" + res.PeriodoDetectado + ") difiere del período de la orden (" + periodoEsperado + ").");
                }
            }

            if (res.TotalDeclarado.HasValue)
            {
                decimal diff = decimal.Round(res.TotalDeclarado.Value - res.TotalIvaSolicitado, 2);
                res.DiferenciaTotal = diff;
                if (diff != 0m)
                {
                    res.Advertencias.Add("El total declarado en el documento (USD " + res.TotalDeclarado.Value.ToString("N2", CultureInfo.InvariantCulture) + ") no coincide con la suma de comprobantes extraídos (USD " + res.TotalIvaSolicitado.ToString("N2", CultureInfo.InvariantCulture) + "). Diferencia: USD " + Math.Abs(diff).ToString("N2", CultureInfo.InvariantCulture) + ".");
                }
            }

            if (res.FilasNoLeidas > 0)
            {
                res.Advertencias.Add("Se detectaron " + res.FilasNoLeidas + " fila(s) con formato de comprobante que no pudieron leerse completamente.");
            }

            res.TieneDiscrepanciaBloqueante =
                res.Errores.Count > 0 ||
                res.Comprobantes.Count == 0 ||
                res.IdentificacionNoCoincide ||
                res.PeriodoNoCoincide ||
                res.FilasNoLeidas > 0 ||
                (res.DiferenciaTotal.HasValue && res.DiferenciaTotal.Value != 0m);
        }

        private static bool TryParsePeriodoEsperado(string texto, out DateTime inicio, out DateTime fin)
        {
            inicio = DateTime.MinValue;
            fin = DateTime.MinValue;
            string s = (texto ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(s)) return false;

            var mRango = Regex.Match(s, @"(\d{2}/\d{2}/\d{4})\s*(?:a|al|-|–)\s*(\d{2}/\d{2}/\d{4})", RegexOptions.IgnoreCase);
            if (mRango.Success &&
                DateTime.TryParseExact(mRango.Groups[1].Value, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out inicio) &&
                DateTime.TryParseExact(mRango.Groups[2].Value, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out fin))
            {
                return true;
            }

            var mMes = Regex.Match(s, @"^([A-Za-záéíóúñ]+)\s+(\d{4})$", RegexOptions.IgnoreCase);
            if (mMes.Success)
            {
                int anio;
                if (int.TryParse(mMes.Groups[2].Value, out anio))
                {
                    string mes = NormalizarEncabezado(mMes.Groups[1].Value);
                    var meses = new[] { "", "ENERO", "FEBRERO", "MARZO", "ABRIL", "MAYO", "JUNIO", "JULIO", "AGOSTO", "SEPTIEMBRE", "OCTUBRE", "NOVIEMBRE", "DICIEMBRE" };
                    int idx = Array.IndexOf(meses, mes);
                    if (idx >= 1 && idx <= 12)
                    {
                        inicio = new DateTime(anio, idx, 1);
                        fin = inicio.AddMonths(1).AddDays(-1);
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool IdentificacionCoincide(string detectada, string esperada)
        {
            string a = (detectada ?? string.Empty).Trim();
            string b = (esperada ?? string.Empty).Trim();
            if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return true;
            if (a.Length >= 10 && b.Length >= 10)
                return string.Equals(a.Substring(0, 10), b.Substring(0, 10), StringComparison.OrdinalIgnoreCase);
            return false;
        }

        private static void CalcularTotalesYDuplicados(ResultadoLectorDocumentalIva res)
        {
            var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            decimal sumFact = 0m;
            decimal sumSol = 0m;
            bool tieneFact = false;

            foreach (var c in res.Comprobantes)
            {
                string key = (c.RucOEmisor ?? string.Empty).Trim() + "|" + (c.NumeroComprobante ?? string.Empty).Trim();
                if (!string.IsNullOrWhiteSpace(c.NumeroComprobante) && !vistos.Add(key))
                {
                    c.Duplicado = true;
                    c.ExcluidoDelTotal = true;
                    c.Observacion = (string.IsNullOrWhiteSpace(c.Observacion) ? "" : c.Observacion + " ") + "Comprobante duplicado (excluido del total).";
                    res.Advertencias.Add("Comprobante duplicado excluido del total: " + key);
                }
                if (c.ImporteAmbiguo || c.Incompleto)
                    c.ExcluidoDelTotal = true;

                if (!c.ExcluidoDelTotal)
                {
                    if (c.IvaFacturado.HasValue)
                    {
                        sumFact += c.IvaFacturado.Value;
                        tieneFact = true;
                    }
                    if (c.IvaSolicitado.HasValue)
                        sumSol += c.IvaSolicitado.Value;
                }
            }

            res.TotalIvaFacturado = tieneFact ? (decimal?)decimal.Round(sumFact, 2) : null;
            res.TotalIvaSolicitado = decimal.Round(sumSol, 2);
        }

        private static string NormalizarEncabezado(string s)
        {
            return Regex.Replace((s ?? string.Empty).Trim().ToUpperInvariant()
                .Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U"), @"\s+", " ");
        }

        private static int BuscarColumna(Dictionary<string, int> headers, params string[] keys)
        {
            foreach (var k in keys)
                foreach (var kv in headers)
                    if (kv.Key.Contains(k)) return kv.Value;
            return 0;
        }

        private static string LeerTextoCelda(ExcelRange cell)
        {
            if (cell.Value == null) return string.Empty;
            if (cell.Value is double d) return d.ToString("0", CultureInfo.InvariantCulture);
            return Convert.ToString(cell.Value, CultureInfo.InvariantCulture)?.Trim() ?? string.Empty;
        }

        private static DateTime? ParsearFecha(object val, string txt)
        {
            if (val is DateTime dt) return dt;
            if (val is double oa) return DateTime.FromOADate(oa);
            DateTime parsed;
            if (DateTime.TryParseExact((txt ?? string.Empty).Trim(),
                new[] { "dd/MM/yyyy", "yyyy-MM-dd", "dd-MM-yyyy" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                return parsed;
            return null;
        }

        private static decimal? ParsearDecimal(object val, string txt, out string advertencia)
        {
            advertencia = null;
            if (val is decimal dec) return decimal.Round(dec, 2);
            if (val is double dbl) return decimal.Round((decimal)dbl, 2);
            if (val is int i) return (decimal)i;
            string s = (txt ?? string.Empty).Replace("$", "").Replace("USD", "").Trim();
            if (string.IsNullOrEmpty(s) || string.Equals(s, "NaN", StringComparison.OrdinalIgnoreCase))
                return null;
            if (s.Contains(",") && s.Contains("."))
            {
                if (Regex.IsMatch(s, @"\A\d{1,3}(?:,\d{3})+\.\d{1,2}\z")) s = s.Replace(",", "");
                else if (Regex.IsMatch(s, @"\A\d{1,3}(?:\.\d{3})+,\d{1,2}\z")) s = s.Replace(".", "").Replace(",", ".");
                else { advertencia = "Importe ambiguo (" + txt + ")."; return null; }
            }
            else if (s.Contains(","))
            {
                s = s.Replace(",", ".");
            }
            decimal parsed;
            if (!decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out parsed) || parsed < 0m)
            {
                advertencia = "Importe no numérico o inválido (" + txt + ").";
                return null;
            }
            return decimal.Round(parsed, 2);
        }
    }
}
