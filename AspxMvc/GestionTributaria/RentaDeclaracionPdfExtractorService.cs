using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Docnet.Core;
using Docnet.Core.Models;
using Tesseract;
using UglyToad.PdfPig;

namespace AspxMvc.GestionTributaria
{
    public sealed class CasilleroExtraidoResultado
    {
        public string Casillero { get; set; }
        public string Descripcion { get; set; }
        public decimal? ValorDeclarado { get; set; }
        public bool RequiereRevision { get; set; }
        public string OrigenDato { get; set; }
        public bool EsCalculado { get; set; }
        public bool EsEditableAnalista { get; set; }
        public string CondicionVigencia { get; set; }
    }

    public sealed class ResultadoExtraccionDeclaracionRenta
    {
        public string NombreArchivo { get; set; }
        public string HashSha256 { get; set; }
        public byte[] BytesPdf { get; set; }
        public int NumeroPaginas { get; set; }
        public string OrigenLectura { get; set; }
        public string TipoFormulario { get; set; }
        public bool EsFormularioSociedades { get; set; }
        public bool EsFormularioNaturales { get; set; }
        public string RucExtraido { get; set; }
        public string RazonSocialExtraida { get; set; }
        public int? AnioFiscalDetectado { get; set; }
        public string TipoDeclaracion { get; set; }
        public string NumeroSerial { get; set; }
        public string CodigoVerificador { get; set; }
        public DateTime? FechaRecaudacion { get; set; }
        public List<CasilleroExtraidoResultado> Casilleros { get; private set; }
        public List<string> Errores { get; private set; }
        public List<string> Advertencias { get; private set; }

        public bool EsValido
        {
            get { return Errores.Count == 0; }
        }

        public ResultadoExtraccionDeclaracionRenta()
        {
            Casilleros = new List<CasilleroExtraidoResultado>();
            Errores = new List<string>();
            Advertencias = new List<string>();
            OrigenLectura = "PDF_TEXTO";
        }
    }

    /// <summary>
    /// Lector documental de declaraciones de Impuesto a la Renta en PDF (Formulario 101 Sociedades).
    /// Soporta PDF digital (PdfPig) y PDF escaneado (OCR local vía Docnet + Tesseract).
    /// </summary>
    public static class RentaDeclaracionPdfExtractorService
    {
        public const int MaxBytesPdf = 10 * 1024 * 1024;
        private const int MaxPaginasPdf = 60;

        public static ResultadoExtraccionDeclaracionRenta ProcesarPdf(
            byte[] bytes,
            string nombreArchivo,
            string rucContribuyenteEsperado,
            int anioFiscalEsperado,
            string rutaTessData = null)
        {
            return ProcesarPdf(bytes, nombreArchivo, rucContribuyenteEsperado, anioFiscalEsperado, rutaTessData, TipoContribuyenteRenta.Sociedad);
        }

        public static ResultadoExtraccionDeclaracionRenta ProcesarPdf(
            byte[] bytes,
            string nombreArchivo,
            string rucContribuyenteEsperado,
            int anioFiscalEsperado,
            string rutaTessData,
            TipoContribuyenteRenta tipoContribuyente)
        {
            var res = new ResultadoExtraccionDeclaracionRenta
            {
                NombreArchivo = Path.GetFileName(nombreArchivo ?? "declaracion.pdf"),
                BytesPdf = bytes
            };

            if (bytes == null || bytes.Length == 0)
            {
                res.Errores.Add("El archivo PDF está vacío.");
                return res;
            }
            if (bytes.Length > MaxBytesPdf)
            {
                res.Errores.Add("El archivo supera el tamaño máximo permitido (10 MB).");
                return res;
            }
            string ext = Path.GetExtension(res.NombreArchivo) ?? string.Empty;
            if (!ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                res.Errores.Add("Formato no permitido. Adjunte únicamente archivos PDF.");
                return res;
            }
            if (bytes.Length < 4 || bytes[0] != 0x25 || bytes[1] != 0x50 || bytes[2] != 0x44 || bytes[3] != 0x46)
            {
                res.Errores.Add("El archivo no corresponde a un documento PDF válido o está dañado.");
                return res;
            }

            using (var sha = SHA256.Create())
                res.HashSha256 = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

            List<string> paginasTexto;
            try
            {
                paginasTexto = ExtraerTextoPdfPig(bytes, res);
            }
            catch (Exception ex)
            {
                res.Errores.Add("No se pudo leer la estructura del PDF (archivo dañado o protegido): " + ex.Message);
                return res;
            }

            if (res.Errores.Count > 0) return res;

            string todoTexto = string.Join("\n", paginasTexto);
            bool esDigital = !string.IsNullOrWhiteSpace(todoTexto) && todoTexto.Trim().Length >= 40;

            if (!esDigital)
            {
                res.OrigenLectura = "PDF_OCR";
                res.Advertencias.Add("El PDF no contiene texto seleccionable; se ejecutó OCR local. Revise los casilleros extraídos.");
                paginasTexto = ExtraerTextoOcr(bytes, res, rutaTessData);
                if (res.Errores.Count > 0) return res;
                todoTexto = string.Join("\n", paginasTexto);
            }

            ExtraerMetadatos(todoTexto, res);
            ValidarDocumento(res, rucContribuyenteEsperado, anioFiscalEsperado, tipoContribuyente);
            ExtraerCasilleros(paginasTexto, anioFiscalEsperado, res, tipoContribuyente);

            return res;
        }

        private static List<string> ExtraerTextoPdfPig(byte[] bytes, ResultadoExtraccionDeclaracionRenta res)
        {
            var paginas = new List<string>();
            using (var doc = PdfDocument.Open(bytes))
            {
                res.NumeroPaginas = doc.NumberOfPages;
                if (res.NumeroPaginas > MaxPaginasPdf)
                {
                    res.Errores.Add("El PDF supera el límite máximo de " + MaxPaginasPdf + " páginas.");
                    return paginas;
                }
                foreach (var page in doc.GetPages())
                {
                    var words = page.GetWords().ToList();
                    if (words.Count == 0)
                    {
                        paginas.Add(string.Empty);
                        continue;
                    }
                    var rows = words
                        .GroupBy(w => Math.Round(w.BoundingBox.Bottom / 4.0) * 4.0)
                        .OrderByDescending(g => g.Key)
                        .Select(g => string.Join(" ", g.OrderBy(w => w.BoundingBox.Left).Select(w => w.Text)));
                    paginas.Add(string.Join("\n", rows));
                }
            }
            return paginas;
        }

        private static List<string> ExtraerTextoOcr(byte[] bytes, ResultadoExtraccionDeclaracionRenta res, string rutaTessData)
        {
            var paginas = new List<string>();
            string tessDir = LectorDocumentalIvaService.ResolverRutaTessData(rutaTessData);
            if (string.IsNullOrEmpty(tessDir))
            {
                res.Errores.Add("El PDF es escaneado y no se encontró el diccionario OCR (App_Data\\tessdata\\spa.traineddata).");
                return paginas;
            }

            LectorDocumentalIvaService.ConfigurarRutaNativa();
            using (var engine = new TesseractEngine(tessDir, "spa", EngineMode.Default))
            using (var docReader = DocLib.Instance.GetDocReader(bytes, new PageDimensions(2100, 2970)))
            {
                int total = docReader.GetPageCount();
                res.NumeroPaginas = total;
                if (total > MaxPaginasPdf)
                {
                    res.Errores.Add("El PDF supera el límite máximo de " + MaxPaginasPdf + " páginas.");
                    return paginas;
                }
                for (int i = 0; i < total; i++)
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
                                    paginas.Add(page.GetText() ?? string.Empty);
                                }
                            }
                        }
                    }
                }
            }
            return paginas;
        }

        private static void ExtraerMetadatos(string texto, ResultadoExtraccionDeclaracionRenta res)
        {
            if (string.IsNullOrWhiteSpace(texto)) return;

            if (Regex.IsMatch(texto, @"1021\s*-\s*DECLARACI[ÓO]N\s+DE\s+IMPUESTO\s+A\s+LA\s+RENTA\s+SOCIEDADES|FORMULARIO\s+101|RENTA\s+SOCIEDADES", RegexOptions.IgnoreCase))
            {
                res.TipoFormulario = "101 / 1021 (Sociedades)";
                res.EsFormularioSociedades = true;
            }
            else if (Regex.IsMatch(texto, @"FORMULARIO\s+102A|102A\s*-|NO\s+OBLIGAD[OA]S\s+A\s+LLEVAR\s+CONTABILIDAD|1012\s*-\s*DECLARACI[ÓO]N", RegexOptions.IgnoreCase))
            {
                res.TipoFormulario = "102A (Personas Naturales No Obligadas)";
                res.EsFormularioNaturales = true;
            }
            else if (Regex.IsMatch(texto, @"FORMULARIO\s+102\b|102\s*-|1011\s*-|OBLIGAD[OA]S\s+A\s+LLEVAR\s+CONTABILIDAD|PERSONAS\s+NATURALES", RegexOptions.IgnoreCase))
            {
                res.TipoFormulario = "102 (Personas Naturales Obligadas)";
                res.EsFormularioNaturales = true;
            }

            var mRuc = Regex.Match(texto, @"Identificaci[óo]n:\s*(\d{10,13})\b", RegexOptions.IgnoreCase);
            if (!mRuc.Success)
                mRuc = Regex.Match(texto, @"\b(\d{10}001)\b");
            if (mRuc.Success)
                res.RucExtraido = mRuc.Groups[1].Value.Trim();

            var mRazon = Regex.Match(texto, @"(?:Raz[óo]n\s+Social|Apellidos\s+y\s+Nombres):\s*([^\r\n]+)", RegexOptions.IgnoreCase);
            if (mRazon.Success)
                res.RazonSocialExtraida = mRazon.Groups[1].Value.Trim();

            var mAnio = Regex.Match(texto, @"(?:Per[ií]odo|Ejercicio)\s+Fiscal:\s*(?:A[ÑN]O\s*)?(\d{4})\b", RegexOptions.IgnoreCase);
            if (mAnio.Success && int.TryParse(mAnio.Groups[1].Value, out int anio))
                res.AnioFiscalDetectado = anio;

            var mTipo = Regex.Match(texto, @"Tipo\s+Declaraci[óo]n:\s*(ORIGINAL|SUSTITUTIVA)\b", RegexOptions.IgnoreCase);
            if (mTipo.Success)
                res.TipoDeclaracion = mTipo.Groups[1].Value.Trim().ToUpperInvariant();

            var mSerial = Regex.Match(texto, @"\b(\d{12})\b");
            if (mSerial.Success) res.NumeroSerial = mSerial.Groups[1].Value;

            var mVerif = Regex.Match(texto, @"\b(SRIDEC[A-Z0-9]+)\b", RegexOptions.IgnoreCase);
            if (mVerif.Success) res.CodigoVerificador = mVerif.Groups[1].Value.ToUpperInvariant();

            var mFecha = Regex.Match(texto, @"\b(\d{2}-\d{2}-\d{4})\b");
            if (mFecha.Success && DateTime.TryParseExact(mFecha.Groups[1].Value, "dd-MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fRec))
                res.FechaRecaudacion = fRec;
        }

        private static void ValidarDocumento(ResultadoExtraccionDeclaracionRenta res, string rucEsperado, int anioEsperado, TipoContribuyenteRenta tipoEsperado)
        {
            if (tipoEsperado == TipoContribuyenteRenta.Sociedad)
            {
                if (res.EsFormularioNaturales)
                    res.Errores.Add("El PDF corresponde a una declaración de Personas Naturales. Esta solicitud es de Reclamo de Renta Empresas (Formulario 101 / 1021).");
                else if (!res.EsFormularioSociedades)
                    res.Errores.Add("No se pudo confirmar que el PDF corresponda al Formulario 101 / 1021 de Impuesto a la Renta Sociedades.");
            }
            else
            {
                if (res.EsFormularioSociedades)
                    res.Errores.Add("El PDF corresponde a una declaración de Sociedades (Formulario 101 / 1021). Esta solicitud es de Reclamo de Renta Naturales (Formulario 102 / 102A).");
                else if (!res.EsFormularioNaturales)
                    res.Errores.Add("No se pudo confirmar que el PDF corresponda al Formulario 102 o 102A de Impuesto a la Renta Personas Naturales.");
            }

            string rucEsp = (rucEsperado ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(rucEsp))
            {
                if (string.IsNullOrEmpty(res.RucExtraido))
                    res.Advertencias.Add("No se pudo identificar automáticamente la identificación en el documento; verifique que corresponda a " + rucEsp + ".");
                else if (!IdentificacionCoincide(res.RucExtraido, rucEsp, tipoEsperado))
                    res.Errores.Add("La identificación del documento (" + res.RucExtraido + ") no coincide con el contribuyente de la solicitud (" + rucEsp + ").");
            }

            if (anioEsperado > 0)
            {
                if (!res.AnioFiscalDetectado.HasValue)
                    res.Advertencias.Add("No se pudo detectar automáticamente el ejercicio fiscal del documento; verifique que corresponda al año " + anioEsperado + ".");
                else if (res.AnioFiscalDetectado.Value != anioEsperado)
                    res.Errores.Add("El ejercicio fiscal del documento (" + res.AnioFiscalDetectado.Value + ") no coincide con el período seleccionado (" + anioEsperado + ").");
            }
        }

        private static bool IdentificacionCoincide(string extraido, string esperado, TipoContribuyenteRenta tipo)
        {
            if (string.Equals(extraido, esperado, StringComparison.Ordinal)) return true;
            if (tipo == TipoContribuyenteRenta.PersonaNatural && extraido.Length >= 10 && esperado.Length >= 10)
            {
                string baseExt = extraido.Length == 13 && extraido.EndsWith("001", StringComparison.Ordinal) ? extraido.Substring(0, 10) : extraido;
                string baseEsp = esperado.Length == 13 && esperado.EndsWith("001", StringComparison.Ordinal) ? esperado.Substring(0, 10) : esperado;
                return string.Equals(baseExt, baseEsp, StringComparison.Ordinal);
            }
            return false;
        }

        private static void ExtraerCasilleros(List<string> paginasTexto, int anioFiscal, ResultadoExtraccionDeclaracionRenta res, TipoContribuyenteRenta tipoContribuyente)
        {
            var catalogo = RentaCasilleroCatalogo.ObtenerCatalogo(tipoContribuyente, anioFiscal, res.TipoFormulario);
            var lineas = paginasTexto
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .SelectMany(p => p.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                .ToList();

            foreach (var def in catalogo)
            {
                var item = new CasilleroExtraidoResultado
                {
                    Casillero = def.Casillero,
                    Descripcion = def.Descripcion,
                    EsCalculado = def.EsCalculado,
                    EsEditableAnalista = def.EsEditableAnalista,
                    CondicionVigencia = def.CondicionVigencia
                };

                var codigos = new List<string> { def.Casillero };
                if (def.AliasCasillero != null) codigos.AddRange(def.AliasCasillero);

                decimal? encontrado = BuscarValorCasillero(lineas, codigos, def.PatronesTexto, tipoContribuyente);
                if (encontrado.HasValue)
                {
                    item.ValorDeclarado = encontrado.Value;
                    item.RequiereRevision = false;
                    item.OrigenDato = res.OrigenLectura;
                }
                else if (!def.EsVigenteEn(anioFiscal))
                {
                    item.ValorDeclarado = null;
                    item.RequiereRevision = false;
                    item.OrigenDato = "NO_APLICA_ANIO";
                }
                else
                {
                    item.ValorDeclarado = null;
                    item.RequiereRevision = true;
                    item.OrigenDato = "PENDIENTE_REVISION";
                    res.Advertencias.Add("Casillero " + def.Casillero + " (" + def.Descripcion + ") no pudo extraerse con certeza y quedó marcado para revisión manual.");
                }

                res.Casilleros.Add(item);
            }
        }

        private static decimal? BuscarValorCasillero(List<string> lineas, List<string> codigos, string[] patronesTexto, TipoContribuyenteRenta tipoContribuyente)
        {
            if (tipoContribuyente == TipoContribuyenteRenta.Sociedad)
            {
                const string patronNumeroSoc = @"(?:[$USD\s]*)?([0-9]{1,3}(?:[.,][0-9]{3})*(?:[.,][0-9]{1,2})|[0-9]+(?:[.,][0-9]{1,2})?)";

                foreach (string linea in lineas)
                {
                    foreach (string codigo in codigos)
                    {
                        // 1. Formato clásico SRI: descripción + código + valor inmediato (ej. "Saldo utilidad gravable 849 80,152.47")
                        string patronDirecto = @"\b" + Regex.Escape(codigo) + @"\s+" + patronNumeroSoc + @"(?:\s|$)";
                        var m = Regex.Match(linea, patronDirecto, RegexOptions.IgnoreCase);

                        // 2. Formato tabular: código al inicio + descripción + valor al final (ej. "849 Saldo utilidad gravable 80,152.47")
                        if (!m.Success)
                        {
                            string patronTabular = @"^\s*" + Regex.Escape(codigo) + @"\b.+\s" + patronNumeroSoc + @"\s*$";
                            m = Regex.Match(linea, patronTabular, RegexOptions.IgnoreCase);
                        }

                        if (!m.Success) continue;

                        if (patronesTexto != null && patronesTexto.Length > 0)
                        {
                            bool coincideTexto = patronesTexto.Any(p => Regex.IsMatch(linea, p, RegexOptions.IgnoreCase));
                            if (!coincideTexto)
                            {
                                // Aceptar si el código es >= 800 (sección de liquidación IR única)
                                if (int.TryParse(codigo, out int num) && num < 800)
                                    continue;
                            }
                        }

                        decimal? parsed = ParsearImporteFlexible(m.Groups[1].Value);
                        if (parsed.HasValue)
                            return parsed.Value;
                    }
                }
                return null;
            }

            const string patronNumero = @"(?:[$USD\s]*)?(-?[0-9]{1,3}(?:[.,][0-9]{3})*(?:[.,][0-9]{1,2})|-?[0-9]+(?:[.,][0-9]{1,2})?)";

            decimal? coincidenciaSinPatron = null;
            foreach (string linea in lineas)
            {
                foreach (string codigo in codigos)
                {
                    // 1. Formato clásico SRI: descripción + código + valor inmediato (ej. "Impuesto a la Renta causado 839 100.00")
                    string patronDirecto = @"\b" + Regex.Escape(codigo) + @"\s+" + patronNumero + @"(?:\s|$)";
                    var m = Regex.Match(linea, patronDirecto, RegexOptions.IgnoreCase);

                    // 2. Formato tabular: código al inicio + descripción + valor al final
                    if (!m.Success)
                    {
                        string patronTabular = @"^\s*" + Regex.Escape(codigo) + @"\b.+\s" + patronNumero + @"\s*$";
                        m = Regex.Match(linea, patronTabular, RegexOptions.IgnoreCase);
                    }

                    if (!m.Success) continue;

                    decimal? parsed = ParsearImporteFlexible(m.Groups[1].Value);
                    if (!parsed.HasValue) continue;

                    if (patronesTexto != null && patronesTexto.Length > 0)
                    {
                        bool coincideTexto = patronesTexto.Any(p => Regex.IsMatch(linea, p, RegexOptions.IgnoreCase));
                        if (coincideTexto)
                            return parsed.Value;

                        if (int.TryParse(codigo, out int num) && num >= 800 && !coincidenciaSinPatron.HasValue)
                            coincidenciaSinPatron = parsed.Value;
                        continue;
                    }

                    return parsed.Value;
                }
            }
            return coincidenciaSinPatron;
        }

        private static decimal? ParsearImporteFlexible(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string s = raw.Trim();
            int lastDot = s.LastIndexOf('.');
            int lastComma = s.LastIndexOf(',');

            if (lastDot >= 0 && lastComma >= 0)
            {
                // El último separador es el decimal
                if (lastComma > lastDot)
                    s = s.Replace(".", "").Replace(",", ".");
                else
                    s = s.Replace(",", "");
            }
            else if (lastComma >= 0)
            {
                int decLen = s.Length - lastComma - 1;
                s = (decLen == 1 || decLen == 2) ? s.Replace(",", ".") : s.Replace(",", "");
            }
            else if (lastDot >= 0)
            {
                int decLen = s.Length - lastDot - 1;
                if (decLen == 3 && s.Count(c => c == '.') >= 1 && s.Length > 4)
                    s = s.Replace(".", "");
            }

            return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal valor)
                ? (decimal?)decimal.Round(valor, 2)
                : null;
        }
    }
}
