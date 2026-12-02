using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Docnet.Core;
using Docnet.Core.Models;
using ExcelDataReader;
using Tesseract;
using UglyToad.PdfPig;

namespace AspxMvc.GestionTributaria
{
    public sealed class HojaExcelLeida
    {
        public string Nombre { get; set; }
        public List<List<object>> Filas { get; set; } = new List<List<object>>();
    }

    public sealed class ResultadoLecturaUniversalDto
    {
        public string FormatoReal { get; set; }
        public string EstadoLectura { get; set; } // LEIDO_CORRECTAMENTE, LEIDO_CON_ADVERTENCIAS, NO_LEGIBLE, ARCHIVO_VACIO, CORRUPTO, REQUIERE_REVISION_HUMANA
        public decimal ConfianzaLectura { get; set; }
        public string TextoPlano { get; set; }
        public List<string> LineasTexto { get; set; } = new List<string>();
        public List<HojaExcelLeida> HojasExcel { get; set; } = new List<HojaExcelLeida>();
        public int PaginasOHojas { get; set; }
        public bool EsEscaneado { get; set; }
        public List<string> Errores { get; set; } = new List<string>();
        public List<string> Advertencias { get; set; } = new List<string>();
    }

    /// <summary>
    /// Lector técnico universal (Nivel A) para PDF, XLS, XLSX, XLSM, DOCX, PNG y JPG.
    /// Opera en memoria sin modificar ni convertir el archivo original.
    /// </summary>
    public static class DocumentoLecturaUniversalService
    {
        public const string LecturaOk = "LEIDO_CORRECTAMENTE";
        public const string LecturaAdvertencias = "LEIDO_CON_ADVERTENCIAS";
        public const string LecturaNoLegible = "NO_LEGIBLE";
        public const string LecturaVacio = "ARCHIVO_VACIO";
        public const string LecturaCorrupto = "CORRUPTO";
        public const string LecturaRevisionHumana = "REQUIERE_REVISION_HUMANA";

        public static ResultadoLecturaUniversalDto Leer(string nombreArchivo, byte[] bytes, string rutaRaizApp = null)
        {
            var res = new ResultadoLecturaUniversalDto { ConfianzaLectura = 100m };
            string ext = (Path.GetExtension(nombreArchivo ?? string.Empty) ?? string.Empty).Trim().ToLowerInvariant();
            res.FormatoReal = ext.TrimStart('.').ToUpperInvariant();

            if (bytes == null || bytes.Length == 0)
            {
                res.EstadoLectura = LecturaVacio;
                res.ConfianzaLectura = 0m;
                res.Errores.Add("El archivo está vacío (0 bytes).");
                return res;
            }

            if (!ValidarCabeceraReal(ext, bytes, out string formatoDetectado))
            {
                res.FormatoReal = formatoDetectado ?? res.FormatoReal;
                res.EstadoLectura = LecturaCorrupto;
                res.ConfianzaLectura = 0m;
                res.Errores.Add("La firma binaria del archivo no corresponde al formato " + ext + " (archivo corrupto o extensión alterada).");
                return res;
            }

            try
            {
                if (ext == ".xls" || ext == ".xlsx" || ext == ".xlsm")
                    LeerExcel(bytes, res);
                else if (ext == ".pdf")
                    LeerPdf(bytes, res, rutaRaizApp);
                else if (ext == ".docx")
                    LeerDocx(bytes, res);
                else if (ext == ".png" || ext == ".jpg" || ext == ".jpeg")
                    LeerImagenOcr(bytes, res, rutaRaizApp);
                else
                {
                    res.EstadoLectura = LecturaNoLegible;
                    res.ConfianzaLectura = 0m;
                    res.Errores.Add("Formato de archivo no soportado para lectura: " + ext);
                }
            }
            catch (Exception ex)
            {
                res.EstadoLectura = LecturaCorrupto;
                res.ConfianzaLectura = 0m;
                res.Errores.Add("No se pudo abrir o leer el archivo: " + ex.Message);
            }

            return res;
        }

        private static bool ValidarCabeceraReal(string ext, byte[] b, out string formato)
        {
            formato = ext.TrimStart('.').ToUpperInvariant();
            if (b.Length < 4) return false;

            if (ext == ".pdf")
            {
                int max = Math.Min(b.Length - 5, 16);
                for (int i = 0; i <= max; i++)
                    if (b[i] == 0x25 && b[i + 1] == 0x50 && b[i + 2] == 0x44 && b[i + 3] == 0x46 && b[i + 4] == 0x2D)
                        return true;
                return false;
            }
            if (ext == ".xlsx" || ext == ".xlsm" || ext == ".docx")
                return b[0] == 0x50 && b[1] == 0x4B && (b[2] == 0x03 || b[2] == 0x05 || b[2] == 0x07);
            if (ext == ".xls")
            {
                // OLE2 BIFF8/BIFF5 (D0 CF 11 E0) o Excel XML/HTML exportado como .xls
                if (b[0] == 0xD0 && b[1] == 0xCF && b[2] == 0x11 && b[3] == 0xE0) return true;
                string head = Encoding.UTF8.GetString(b, 0, Math.Min(b.Length, 256)).TrimStart();
                if (head.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) || head.StartsWith("<html", StringComparison.OrdinalIgnoreCase) || head.StartsWith("<table", StringComparison.OrdinalIgnoreCase))
                {
                    formato = "XLS_TEXT";
                    return true;
                }
                return false;
            }
            if (ext == ".png")
                return b.Length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47;
            if (ext == ".jpg" || ext == ".jpeg")
                return b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF;

            return false;
        }

        private static void LeerExcel(byte[] bytes, ResultadoLecturaUniversalDto res)
        {
            using (var ms = new MemoryStream(bytes, false))
            using (var reader = ExcelReaderFactory.CreateReader(ms))
            {
                var sb = new StringBuilder();
                int totalCeldasUtiles = 0;
                do
                {
                    var hoja = new HojaExcelLeida { Nombre = reader.Name ?? "Hoja" };
                    int rowLimit = 0;
                    while (reader.Read() && rowLimit < 25000)
                    {
                        rowLimit++;
                        var fila = new List<object>(reader.FieldCount);
                        bool tieneDato = false;
                        for (int c = 0; c < reader.FieldCount; c++)
                        {
                            object v = reader.GetValue(c);
                            fila.Add(v);
                            if (v != null && !string.IsNullOrWhiteSpace(Convert.ToString(v, CultureInfo.InvariantCulture)))
                            {
                                tieneDato = true;
                                totalCeldasUtiles++;
                            }
                        }
                        hoja.Filas.Add(fila);
                        if (tieneDato && rowLimit <= 120)
                        {
                            string linea = string.Join(" ", fila.Select(x => Convert.ToString(x ?? string.Empty, CultureInfo.InvariantCulture).Trim()).Where(s => s.Length > 0));
                            if (linea.Length > 0)
                            {
                                sb.AppendLine(linea);
                                res.LineasTexto.Add(linea);
                            }
                        }
                    }
                    if (hoja.Filas.Count > 0)
                        res.HojasExcel.Add(hoja);
                } while (reader.NextResult());

                res.PaginasOHojas = res.HojasExcel.Count;
                res.TextoPlano = sb.ToString();

                if (res.HojasExcel.Count == 0 || totalCeldasUtiles == 0)
                {
                    res.EstadoLectura = LecturaVacio;
                    res.ConfianzaLectura = 0m;
                    res.Errores.Add("El libro de Excel no contiene hojas con datos legibles.");
                    return;
                }

                res.EstadoLectura = res.Advertencias.Count > 0 ? LecturaAdvertencias : LecturaOk;
            }
        }

        private static void LeerPdf(byte[] bytes, ResultadoLecturaUniversalDto res, string rutaRaizApp)
        {
            var sb = new StringBuilder();
            int paginas = 0;
            using (var doc = PdfDocument.Open(bytes))
            {
                paginas = doc.NumberOfPages;
                for (int i = 1; i <= doc.NumberOfPages; i++)
                {
                    string txt = doc.GetPage(i).Text ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(txt))
                    {
                        sb.AppendLine(txt);
                        foreach (string ln in txt.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                            if (!string.IsNullOrWhiteSpace(ln)) res.LineasTexto.Add(ln.Trim());
                    }
                }
            }

            res.PaginasOHojas = paginas;
            res.TextoPlano = sb.ToString().Trim();

            if (paginas == 0)
            {
                res.EstadoLectura = LecturaVacio;
                res.ConfianzaLectura = 0m;
                res.Errores.Add("El PDF no contiene páginas.");
                return;
            }

            if (res.TextoPlano.Length >= Math.Max(30, paginas * 25))
            {
                res.EstadoLectura = LecturaOk;
                return;
            }

            // PDF escaneado o con texto insuficiente: intentar OCR local (reutilizando helper de IVA/Renta)
            res.EsEscaneado = true;
            string tessDir = LectorDocumentalIvaService.ResolverRutaTessData(rutaRaizApp);
            if (string.IsNullOrEmpty(tessDir))
            {
                res.EstadoLectura = LecturaRevisionHumana;
                res.ConfianzaLectura = 0m;
                res.Advertencias.Add("PDF escaneado sin texto digital y sin diccionario OCR local disponible; requiere revisión humana.");
                return;
            }

            LectorDocumentalIvaService.ConfigurarRutaNativa();
            var sbOcr = new StringBuilder();
            double sumConf = 0;
            int pagOcr = Math.Min(paginas, 15);
            using (var engine = new TesseractEngine(tessDir, "spa", EngineMode.Default))
            using (var docReader = DocLib.Instance.GetDocReader(bytes, new PageDimensions(1650, 2338)))
            {
                for (int i = 0; i < pagOcr; i++)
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
                                    sumConf += page.GetMeanConfidence();
                                    string t = page.GetText() ?? string.Empty;
                                    sbOcr.AppendLine(t);
                                    foreach (string ln in t.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                                        if (!string.IsNullOrWhiteSpace(ln)) res.LineasTexto.Add(ln.Trim());
                                }
                            }
                        }
                    }
                }
            }

            res.TextoPlano = sbOcr.ToString().Trim();
            decimal conf = pagOcr > 0 ? decimal.Round((decimal)(sumConf / pagOcr) * 100m, 2) : 0m;
            res.ConfianzaLectura = conf;
            if (res.TextoPlano.Length < 25 || conf < 55m)
            {
                res.EstadoLectura = LecturaRevisionHumana;
                res.Advertencias.Add("PDF escaneado leído por OCR con confianza " + conf.ToString("N0", CultureInfo.InvariantCulture) + "%; requiere verificación humana.");
            }
            else
            {
                res.EstadoLectura = LecturaAdvertencias;
                res.Advertencias.Add("PDF escaneado procesado con OCR local (confianza " + conf.ToString("N0", CultureInfo.InvariantCulture) + "%).");
            }
        }

        private static void LeerDocx(byte[] bytes, ResultadoLecturaUniversalDto res)
        {
            using (var ms = new MemoryStream(bytes, false))
            using (var doc = WordprocessingDocument.Open(ms, false))
            {
                if (doc.MainDocumentPart == null || doc.MainDocumentPart.Document == null || doc.MainDocumentPart.Document.Body == null)
                {
                    res.EstadoLectura = LecturaCorrupto;
                    res.ConfianzaLectura = 0m;
                    res.Errores.Add("El documento Word no contiene cuerpo principal.");
                    return;
                }
                var sb = new StringBuilder();
                foreach (var p in doc.MainDocumentPart.Document.Body.Descendants<Paragraph>())
                {
                    string t = (p.InnerText ?? string.Empty).Trim();
                    if (t.Length > 0)
                    {
                        sb.AppendLine(t);
                        res.LineasTexto.Add(t);
                    }
                }
                res.PaginasOHojas = 1;
                res.TextoPlano = sb.ToString().Trim();
                if (res.TextoPlano.Length == 0)
                {
                    res.EstadoLectura = LecturaVacio;
                    res.ConfianzaLectura = 0m;
                    res.Errores.Add("El documento Word no contiene texto legible.");
                    return;
                }
                res.EstadoLectura = LecturaOk;
            }
        }

        private static void LeerImagenOcr(byte[] bytes, ResultadoLecturaUniversalDto res, string rutaRaizApp)
        {
            res.EsEscaneado = true;
            res.PaginasOHojas = 1;
            string tessDir = LectorDocumentalIvaService.ResolverRutaTessData(rutaRaizApp);
            if (string.IsNullOrEmpty(tessDir))
            {
                res.EstadoLectura = LecturaRevisionHumana;
                res.ConfianzaLectura = 0m;
                res.Advertencias.Add("Imagen sin diccionario OCR local disponible; requiere revisión humana.");
                return;
            }

            LectorDocumentalIvaService.ConfigurarRutaNativa();
            using (var engine = new TesseractEngine(tessDir, "spa", EngineMode.Default))
            using (var pix = Pix.LoadFromMemory(bytes))
            using (var page = engine.Process(pix))
            {
                decimal conf = decimal.Round((decimal)page.GetMeanConfidence() * 100m, 2);
                res.ConfianzaLectura = conf;
                res.TextoPlano = (page.GetText() ?? string.Empty).Trim();
                foreach (string ln in res.TextoPlano.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    if (!string.IsNullOrWhiteSpace(ln)) res.LineasTexto.Add(ln.Trim());

                if (res.TextoPlano.Length < 20 || conf < 55m)
                {
                    res.EstadoLectura = LecturaRevisionHumana;
                    res.Advertencias.Add("Imagen leída por OCR con confianza " + conf.ToString("N0", CultureInfo.InvariantCulture) + "%; requiere revisión humana.");
                }
                else
                {
                    res.EstadoLectura = LecturaAdvertencias;
                    res.Advertencias.Add("Imagen procesada mediante OCR local (confianza " + conf.ToString("N0", CultureInfo.InvariantCulture) + "%).");
                }
            }
        }
    }
}
