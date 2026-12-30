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
using System.Web.Hosting;
using Docnet.Core;
using Docnet.Core.Models;
using Newtonsoft.Json;
using Tesseract;
using UglyToad.PdfPig;

namespace AspxMvc.GestionTributaria
{
    public sealed class Formulario107ExtraidoDto
    {
        public int? AnioFiscalDetectado { get; set; }
        public string RucEmpleador { get; set; }
        public string NombreEmpleador { get; set; }
        public string IdentificacionTrabajador { get; set; }
        public string NombreTrabajador { get; set; }
        public decimal? IngresosGravados { get; set; }
        public decimal? AportePersonalIess { get; set; }
        public decimal? ImpuestoCausado { get; set; }
        public decimal? RetencionesEfectuadas { get; set; }
        public string OrigenLectura { get; set; }
        public List<string> Errores { get; private set; }
        public List<string> Advertencias { get; private set; }

        public bool EsValido { get { return Errores.Count == 0; } }

        public Formulario107ExtraidoDto()
        {
            OrigenLectura = "PDF_TEXTO";
            Errores = new List<string>();
            Advertencias = new List<string>();
        }
    }

    public sealed class RespaldoRelacionDependenciaItemDto
    {
        public string Id { get; set; }
        public string OrigenTipo { get; set; } // ORDEN | PREANALISIS
        public int OrigenId { get; set; }
        public int AnioFiscal { get; set; }
        public string TipoRespaldo { get; set; } // FORMULARIO_107 | RDEP_COMPLEMENTARIO
        public string RucEmpleador { get; set; }
        public string NombreEmpleador { get; set; }
        public string IdentificacionTrabajador { get; set; }
        public string NombreTrabajador { get; set; }
        public decimal? IngresosGravados { get; set; }
        public decimal? AportePersonalIess { get; set; }
        public decimal? ImpuestoCausado { get; set; }
        public decimal? RetencionesEfectuadas { get; set; }
        public string NombreArchivo { get; set; }
        public string RutaArchivo { get; set; }
        public string HashSha256 { get; set; }
        public long TamanoBytes { get; set; }
        public string OrigenLectura { get; set; }
        public string EstadoRevision { get; set; } // CARGADO | VALIDADO | OBSERVADO
        public string ObservacionesAnalista { get; set; }
        public int UsuarioCargaId { get; set; }
        public string UsuarioCargaNombre { get; set; }
        public DateTime FechaCargaUtc { get; set; }
        public int? UsuarioRevisaId { get; set; }
        public string UsuarioRevisaNombre { get; set; }
        public DateTime? FechaRevisionUtc { get; set; }
        public int Version { get; set; }
        public bool EsActivo { get; set; }
    }

    public sealed class ExpedienteRelacionDependenciaStoreDto
    {
        public Dictionary<int, bool> TieneDependenciaPorAnio { get; set; } = new Dictionary<int, bool>();
        public List<RespaldoRelacionDependenciaItemDto> Documentos { get; set; } = new List<RespaldoRelacionDependenciaItemDto>();
    }

    public sealed class ArchivoDependenciaDescargaDto
    {
        public string NombreArchivo { get; set; }
        public byte[] Bytes { get; set; }
    }

    public sealed class ConciliacionDependenciaEjercicioDto
    {
        public int AnioFiscal { get; set; }
        public bool TieneRelacionDependencia { get; set; }
        public decimal RetencionesDeclaradas846 { get; set; }
        public decimal TotalRetenciones107 { get; set; }
        public decimal Diferencia846 { get { return RetencionesDeclaradas846 - TotalRetenciones107; } }
        public int CantidadFormularios107 { get; set; }
        public int Cantidad107Validados { get; set; }
        public int CantidadRdepComplementarios { get; set; }
        public List<RespaldoRelacionDependenciaItemDto> Formularios107 { get; set; } = new List<RespaldoRelacionDependenciaItemDto>();
        public List<RespaldoRelacionDependenciaItemDto> RespaldosRdep { get; set; } = new List<RespaldoRelacionDependenciaItemDto>();
        public List<string> Alertas { get; set; } = new List<string>();
        public string EstadoConciliacion
        {
            get
            {
                if (!TieneRelacionDependencia && CantidadFormularios107 == 0 && RetencionesDeclaradas846 <= 0m)
                    return "SIN_INFORMACION";
                if (CantidadFormularios107 == 0)
                    return "PENDIENTE_REVISION";
                if (Math.Abs(TotalRetenciones107 - RetencionesDeclaradas846) > 0.01m)
                    return "DIFERENCIA_DETECTADA";
                if (Formularios107 != null && Formularios107.Any(x => x.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado))
                    return "PENDIENTE_REVISION";
                return "COINCIDENTE";
            }
        }
    }

    public sealed class AnalisisPrevioDependenciaDto
    {
        public string TipoDetectado { get; set; }
        public string NivelConfianza { get; set; }
        public string MensajeDeteccion { get; set; }
        public int? AnioFiscalDetectado { get; set; }
        public string RucEmpleador { get; set; }
        public string NombreEmpleador { get; set; }
        public string IdentificacionTrabajador { get; set; }
        public string NombreTrabajador { get; set; }
        public decimal? IngresosGravados { get; set; }
        public decimal? AportePersonalIess { get; set; }
        public decimal? ImpuestoCausado { get; set; }
        public decimal? RetencionesEfectuadas { get; set; }
        public string OrigenLectura { get; set; }
        public List<string> Errores { get; private set; }
        public List<string> Advertencias { get; private set; }
        public bool EsValido { get { return Errores.Count == 0; } }

        public AnalisisPrevioDependenciaDto()
        {
            TipoDetectado = RentaFormulario107Service.TipoNoIdentificado;
            NivelConfianza = "BAJA";
            OrigenLectura = "PDF_TEXTO";
            Errores = new List<string>();
            Advertencias = new List<string>();
        }
    }

    public sealed class BorradorPreviewDependenciaDto
    {
        public string Token { get; set; }
        public string NombreArchivo { get; set; }
        public byte[] Bytes { get; set; }
    }

    /// <summary>
    /// Gestión documental, extracción PDF y conciliación del Formulario 107 y respaldo RDEP
    /// complementario para Reclamo de Renta Personas Naturales (servicio 69).
    /// </summary>
    public static class RentaFormulario107Service
    {
        public const string TipoFormulario107 = "FORMULARIO_107";
        public const string TipoRdepComplementario = "RDEP_COMPLEMENTARIO";
        public const string TipoNoIdentificado = "NO_IDENTIFICADO";
        public const int MaxBytesArchivo = 15 * 1024 * 1024;
        private static readonly object StoreLock = new object();

        public static AnalisisPrevioDependenciaDto AnalizarDocumentoPrevio(
            byte[] bytes,
            string nombreArchivo,
            string identificacionContribuyenteEsperada,
            int anioFiscalEsperado,
            string rutaTessData = null)
        {
            var res = new AnalisisPrevioDependenciaDto();
            if (bytes == null || bytes.Length == 0)
            {
                res.Errores.Add("Seleccione o arrastre un archivo PDF válido.");
                return res;
            }
            if (bytes.Length > MaxBytesArchivo)
            {
                res.Errores.Add("El archivo supera el tamaño máximo permitido (15 MB).");
                return res;
            }
            string ext = Path.GetExtension(nombreArchivo ?? string.Empty) ?? string.Empty;
            if (!ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                res.Errores.Add("Formato no válido. Adjunte el documento en formato PDF.");
                return res;
            }
            if (bytes.Length < 4 || bytes[0] != 0x25 || bytes[1] != 0x50 || bytes[2] != 0x44 || bytes[3] != 0x46)
            {
                res.Errores.Add("El archivo no corresponde a un PDF válido.");
                return res;
            }

            List<string> paginas;
            try
            {
                paginas = ExtraerTextoPdfPig(bytes);
            }
            catch (Exception ex)
            {
                res.Errores.Add("No se pudo leer el PDF: " + ex.Message);
                return res;
            }

            var extTemp = new Formulario107ExtraidoDto();
            string todo = string.Join("\n", paginas);
            if (string.IsNullOrWhiteSpace(todo) || todo.Trim().Length < 30)
            {
                extTemp.OrigenLectura = "PDF_OCR";
                paginas = ExtraerTextoOcr(bytes, rutaTessData, extTemp);
                todo = string.Join("\n", paginas);
            }
            res.OrigenLectura = extTemp.OrigenLectura;

            string norm = NormalizarTextoBusqueda(todo);
            bool esF107 = norm.Contains("FORMULARIO 107")
                || norm.Contains("F-107")
                || norm.Contains("COMPROBANTE DE RETENCIONES EN LA FUENTE")
                || (norm.Contains("SUELDOS Y SALARIOS") && norm.Contains("APORTE PERSONAL"))
                || (norm.Contains("407") && norm.Contains("301") && norm.Contains("351"));
            bool esRdep = !esF107 && (norm.Contains("ANEXO RDEP")
                || norm.Contains("ANEXO DE RETENCIONES EN LA FUENTE BAJO RELACION")
                || norm.Contains("RESUMEN RDEP")
                || norm.Contains("RDEP"));

            if (esF107)
            {
                res.TipoDetectado = TipoFormulario107;
                res.NivelConfianza = "ALTA";
                res.MensajeDeteccion = "Documento identificado automáticamente como Formulario 107.";
            }
            else if (esRdep)
            {
                res.TipoDetectado = TipoRdepComplementario;
                res.NivelConfianza = "ALTA";
                res.MensajeDeteccion = "Documento identificado automáticamente como respaldo RDEP complementario.";
            }
            else
            {
                res.TipoDetectado = TipoNoIdentificado;
                res.NivelConfianza = "BAJA";
                res.MensajeDeteccion = "No fue posible reconocer automáticamente el tipo de documento. Seleccione manualmente si es Formulario 107 o RDEP y complete los datos faltantes.";
            }

            AnalizarTextoFormulario107(todo, extTemp);
            ValidarFormulario107(extTemp, identificacionContribuyenteEsperada, anioFiscalEsperado);

            res.AnioFiscalDetectado = extTemp.AnioFiscalDetectado;
            res.RucEmpleador = extTemp.RucEmpleador;
            res.NombreEmpleador = extTemp.NombreEmpleador;
            res.IdentificacionTrabajador = extTemp.IdentificacionTrabajador;
            res.NombreTrabajador = extTemp.NombreTrabajador;
            res.IngresosGravados = extTemp.IngresosGravados;
            res.AportePersonalIess = extTemp.AportePersonalIess;
            res.ImpuestoCausado = extTemp.ImpuestoCausado;
            res.RetencionesEfectuadas = extTemp.RetencionesEfectuadas;
            foreach (var err in extTemp.Errores) res.Errores.Add(err);
            foreach (var adv in extTemp.Advertencias) res.Advertencias.Add(adv);
            return res;
        }

        private static string NormalizarTextoBusqueda(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            string s = raw.ToUpperInvariant();
            s = s.Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U");
            return s;
        }

        public static string GuardarBorradorPreview(string origenTipo, int origenId, string nombreArchivo, byte[] bytes, string raizAplicacion)
        {
            string dir = Path.Combine(ResolverDirectorio(origenTipo, origenId, raizAplicacion), "_preview");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string token = Guid.NewGuid().ToString("N");
            string metaPath = Path.Combine(dir, token + ".json");
            string pdfPath = Path.Combine(dir, token + ".pdf");
            File.WriteAllBytes(pdfPath, bytes);
            File.WriteAllText(metaPath, JsonConvert.SerializeObject(new { NombreArchivo = Path.GetFileName(nombreArchivo ?? "documento.pdf") }), System.Text.Encoding.UTF8);
            return token;
        }

        public static BorradorPreviewDependenciaDto ObtenerBorradorPreview(string origenTipo, int origenId, string token, string raizAplicacion)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;
            string cleanToken = new string(token.Where(char.IsLetterOrDigit).ToArray());
            if (string.IsNullOrEmpty(cleanToken)) return null;
            string dir = Path.Combine(ResolverDirectorio(origenTipo, origenId, raizAplicacion), "_preview");
            string metaPath = Path.Combine(dir, cleanToken + ".json");
            string pdfPath = Path.Combine(dir, cleanToken + ".pdf");
            if (!File.Exists(pdfPath)) return null;
            string nombre = "documento.pdf";
            if (File.Exists(metaPath))
            {
                try
                {
                    dynamic obj = JsonConvert.DeserializeObject(File.ReadAllText(metaPath, System.Text.Encoding.UTF8));
                    if (obj != null && obj.NombreArchivo != null) nombre = (string)obj.NombreArchivo;
                }
                catch { }
            }
            return new BorradorPreviewDependenciaDto
            {
                Token = cleanToken,
                NombreArchivo = nombre,
                Bytes = File.ReadAllBytes(pdfPath)
            };
        }

        public static void EliminarBorradorPreview(string origenTipo, int origenId, string token, string raizAplicacion)
        {
            if (string.IsNullOrWhiteSpace(token)) return;
            string cleanToken = new string(token.Where(char.IsLetterOrDigit).ToArray());
            if (string.IsNullOrEmpty(cleanToken)) return;
            string dir = Path.Combine(ResolverDirectorio(origenTipo, origenId, raizAplicacion), "_preview");
            string metaPath = Path.Combine(dir, cleanToken + ".json");
            string pdfPath = Path.Combine(dir, cleanToken + ".pdf");
            if (File.Exists(metaPath)) File.Delete(metaPath);
            if (File.Exists(pdfPath)) File.Delete(pdfPath);
        }

        public static Formulario107ExtraidoDto ExtraerFormulario107Pdf(
            byte[] bytes,
            string nombreArchivo,
            string identificacionContribuyenteEsperada,
            int anioFiscalEsperado,
            string rutaTessData = null)
        {
            var res = new Formulario107ExtraidoDto();
            if (bytes == null || bytes.Length == 0)
            {
                res.Errores.Add("El archivo del Formulario 107 está vacío.");
                return res;
            }
            if (bytes.Length > MaxBytesArchivo)
            {
                res.Errores.Add("El archivo supera el tamaño máximo permitido (15 MB).");
                return res;
            }
            string ext = Path.GetExtension(nombreArchivo ?? string.Empty) ?? string.Empty;
            if (!ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                res.Errores.Add("El Formulario 107 debe adjuntarse en formato PDF.");
                return res;
            }
            if (bytes.Length < 4 || bytes[0] != 0x25 || bytes[1] != 0x50 || bytes[2] != 0x44 || bytes[3] != 0x46)
            {
                res.Errores.Add("El archivo no corresponde a un PDF válido.");
                return res;
            }

            List<string> paginas;
            try
            {
                paginas = ExtraerTextoPdfPig(bytes);
            }
            catch (Exception ex)
            {
                res.Errores.Add("No se pudo leer el PDF del Formulario 107: " + ex.Message);
                return res;
            }

            string todo = string.Join("\n", paginas);
            if (string.IsNullOrWhiteSpace(todo) || todo.Trim().Length < 30)
            {
                res.OrigenLectura = "PDF_OCR";
                paginas = ExtraerTextoOcr(bytes, rutaTessData, res);
                if (!res.EsValido) return res;
                todo = string.Join("\n", paginas);
            }

            AnalizarTextoFormulario107(todo, res);
            ValidarFormulario107(res, identificacionContribuyenteEsperada, anioFiscalEsperado);
            return res;
        }

        private static List<string> ExtraerTextoPdfPig(byte[] bytes)
        {
            var paginas = new List<string>();
            using (var doc = PdfDocument.Open(bytes))
            {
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

        private static List<string> ExtraerTextoOcr(byte[] bytes, string rutaTessData, Formulario107ExtraidoDto res)
        {
            var paginas = new List<string>();
            string tessDir = LectorDocumentalIvaService.ResolverRutaTessData(rutaTessData);
            if (string.IsNullOrEmpty(tessDir))
            {
                res.Advertencias.Add("PDF escaneado sin diccionario OCR disponible; revise los valores manualmente.");
                res.OrigenLectura = "MANUAL";
                return paginas;
            }

            LectorDocumentalIvaService.ConfigurarRutaNativa();
            using (var engine = new TesseractEngine(tessDir, "spa", EngineMode.Default))
            using (var docReader = DocLib.Instance.GetDocReader(bytes, new PageDimensions(2100, 2970)))
            {
                int total = Math.Min(docReader.GetPageCount(), 10);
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
                                    paginas.Add(page.GetText() ?? string.Empty);
                            }
                        }
                    }
                }
            }
            return paginas;
        }

        private static void AnalizarTextoFormulario107(string texto, Formulario107ExtraidoDto res)
        {
            if (string.IsNullOrWhiteSpace(texto)) return;

            var mAnio = Regex.Match(texto, @"(?:Ejercicio\s+Fiscal|A[ñn]o|Per[ií]odo)\s*:?\s*(20\d{2})\b", RegexOptions.IgnoreCase);
            if (mAnio.Success && int.TryParse(mAnio.Groups[1].Value, out int anio))
                res.AnioFiscalDetectado = anio;

            var mRucEmp = Regex.Match(texto, @"(?:RUC\s+Empleador|105\s+RUC|RUC\s*:)\s*(\d{13})\b", RegexOptions.IgnoreCase);
            if (!mRucEmp.Success)
                mRucEmp = Regex.Match(texto, @"\b(\d{10}001)\b");
            if (mRucEmp.Success)
                res.RucEmpleador = mRucEmp.Groups[1].Value.Trim();

            var mNomEmp = Regex.Match(texto, @"(?:Raz[óo]n\s+Social(?:\s+o\s+Nombres)?(?:\s+del\s+Empleador)?|106\s+Raz[óo]n\s+Social)\s*:?\s*([^\r\n]+)", RegexOptions.IgnoreCase);
            if (mNomEmp.Success)
                res.NombreEmpleador = mNomEmp.Groups[1].Value.Trim();

            var mCedTrab = Regex.Match(texto, @"(?:C[ée]dula|201\s+C[ée]dula|Identificaci[óo]n\s+del\s+Trabajador|Pasaporte)\s*:?\s*(\d{10,13})\b", RegexOptions.IgnoreCase);
            if (mCedTrab.Success)
                res.IdentificacionTrabajador = mCedTrab.Groups[1].Value.Trim();

            var mNomTrab = Regex.Match(texto, @"(?:Apellidos\s+y\s+Nombres\s+del\s+Trabajador|202\s+Apellidos\s+y\s+Nombres|Nombre\s+del\s+Trabajador)\s*:?\s*([^\r\n]+)", RegexOptions.IgnoreCase);
            if (mNomTrab.Success)
                res.NombreTrabajador = mNomTrab.Groups[1].Value.Trim();

            res.IngresosGravados = BuscarImportePorPatrones(texto, new[]
            {
                @"(?:Subtotal\s+ingresos\s+gravados|Ingresos\s+gravados|Sueldos\s+y\s+salarios|301|349)"
            });
            res.AportePersonalIess = BuscarImportePorPatrones(texto, new[]
            {
                @"(?:Aporte\s+personal\s+(?:al\s+)?IESS|351)"
            });
            res.ImpuestoCausado = BuscarImportePorPatrones(texto, new[]
            {
                @"(?:Impuesto\s+a\s+la\s+renta\s+causado|403)"
            });
            res.RetencionesEfectuadas = BuscarImportePorPatrones(texto, new[]
            {
                @"(?:Valor\s+del\s+impuesto\s+retenido\s+y\s+asumido|Impuesto\s+a\s+la\s+renta\s+retenido|Retenciones\s+efectuadas|407|405)"
            });
        }

        private static decimal? BuscarImportePorPatrones(string texto, string[] patrones)
        {
            const string num = @"([0-9]{1,3}(?:[.,][0-9]{3})*(?:[.,][0-9]{1,2})|[0-9]+(?:[.,][0-9]{1,2})?)";
            var lineas = texto.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string linea in lineas)
            {
                foreach (string p in patrones)
                {
                    var m = Regex.Match(linea, p + @"[^\d\r\n]{0,40}(?:[$USD\s]*)" + num + @"(?:\s|$)", RegexOptions.IgnoreCase);
                    if (!m.Success) continue;
                    string raw = m.Groups[1].Value.Replace(",", "");
                    if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal d))
                        return decimal.Round(d, 2);
                }
            }
            return null;
        }

        private static void ValidarFormulario107(Formulario107ExtraidoDto res, string identEsperada, int anioEsperado)
        {
            string esp = (identEsperada ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(esp) && !string.IsNullOrEmpty(res.IdentificacionTrabajador))
            {
                string baseEsp = esp.Length == 13 && esp.EndsWith("001", StringComparison.Ordinal) ? esp.Substring(0, 10) : esp;
                string baseExt = res.IdentificacionTrabajador.Length == 13 && res.IdentificacionTrabajador.EndsWith("001", StringComparison.Ordinal)
                    ? res.IdentificacionTrabajador.Substring(0, 10)
                    : res.IdentificacionTrabajador;
                if (!string.Equals(baseEsp, baseExt, StringComparison.Ordinal))
                    res.Errores.Add("El Formulario 107 corresponde al trabajador con identificación " + res.IdentificacionTrabajador + ", distinto al contribuyente (" + esp + ").");
            }

            if (anioEsperado > 0 && res.AnioFiscalDetectado.HasValue && res.AnioFiscalDetectado.Value != anioEsperado)
                res.Errores.Add("El Formulario 107 corresponde al ejercicio fiscal " + res.AnioFiscalDetectado.Value + ", diferente al ejercicio seleccionado (" + anioEsperado + ").");
        }

        private static string ResolverDirectorio(string origenTipo, int origenId, string raizAplicacion)
        {
            string baseDir = !string.IsNullOrWhiteSpace(raizAplicacion)
                ? raizAplicacion
                : (HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory);
            string sub = string.Equals(origenTipo, AnalisisDocumentalRentaService.OrigenPreanalisis, StringComparison.OrdinalIgnoreCase)
                ? Path.Combine("Documentos", "PreanalisisRenta", origenId.ToString(CultureInfo.InvariantCulture), "RDEP")
                : Path.Combine("Documentos", "OrdenesDevoluciones", origenId.ToString(CultureInfo.InvariantCulture), "RENTA_NATURALES", "RDEP");
            string dir = Path.Combine(baseDir, sub);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return dir;
        }

        private static string ResolverRutaStore(string origenTipo, int origenId, string raizAplicacion)
        {
            return Path.Combine(ResolverDirectorio(origenTipo, origenId, raizAplicacion), "rdep_respaldos.json");
        }

        public static ExpedienteRelacionDependenciaStoreDto CargarStore(string origenTipo, int origenId, string raizAplicacion)
        {
            if (origenId <= 0) return new ExpedienteRelacionDependenciaStoreDto();
            string ruta = ResolverRutaStore(origenTipo, origenId, raizAplicacion);
            lock (StoreLock)
            {
                if (!File.Exists(ruta)) return new ExpedienteRelacionDependenciaStoreDto();
                try
                {
                    return JsonConvert.DeserializeObject<ExpedienteRelacionDependenciaStoreDto>(File.ReadAllText(ruta))
                        ?? new ExpedienteRelacionDependenciaStoreDto();
                }
                catch
                {
                    return new ExpedienteRelacionDependenciaStoreDto();
                }
            }
        }

        private static void GuardarStore(string origenTipo, int origenId, ExpedienteRelacionDependenciaStoreDto store, string raizAplicacion)
        {
            string ruta = ResolverRutaStore(origenTipo, origenId, raizAplicacion);
            lock (StoreLock)
            {
                File.WriteAllText(ruta, JsonConvert.SerializeObject(store, Formatting.Indented));
            }
        }

        public static void GuardarIndicadorDependencia(string origenTipo, int origenId, int anioFiscal, bool tieneDependencia, string raizAplicacion)
        {
            if (origenId <= 0 || anioFiscal <= 0) return;
            var store = CargarStore(origenTipo, origenId, raizAplicacion);
            store.TieneDependenciaPorAnio[anioFiscal] = tieneDependencia;
            GuardarStore(origenTipo, origenId, store, raizAplicacion);
        }

        public static RespaldoRelacionDependenciaItemDto GuardarDocumentoDependencia(
            string origenTipo,
            int origenId,
            int anioFiscal,
            string tipoRespaldo,
            string nombreArchivo,
            byte[] bytes,
            string identificacionContribuyente,
            string rucEmpleadorManual,
            string nombreEmpleadorManual,
            decimal? retencionesManual,
            bool permitirReemplazo,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion,
            string rutaTessData = null,
            decimal? ingresosManual = null,
            decimal? aporteIessManual = null,
            decimal? impuestoCausadoManual = null)
        {
            if (origenId <= 0 || anioFiscal <= 0)
                throw new InvalidOperationException("Origen y ejercicio fiscal son obligatorios.");
            if (bytes == null || bytes.Length == 0)
                throw new InvalidOperationException("Adjunte un archivo válido.");
            if (bytes.Length > MaxBytesArchivo)
                throw new InvalidOperationException("El archivo supera el límite máximo permitido (15 MB).");

            string tipoNorm = string.Equals(tipoRespaldo, TipoRdepComplementario, StringComparison.OrdinalIgnoreCase)
                ? TipoRdepComplementario
                : TipoFormulario107;

            string nombreLimpio = Path.GetFileName(nombreArchivo ?? "documento.pdf");
            string ext = (Path.GetExtension(nombreLimpio) ?? string.Empty).ToLowerInvariant();

            Formulario107ExtraidoDto ext107 = null;
            if (tipoNorm == TipoFormulario107)
            {
                ext107 = ExtraerFormulario107Pdf(bytes, nombreLimpio, identificacionContribuyente, anioFiscal, rutaTessData);
                if (!ext107.EsValido)
                    throw new InvalidOperationException(string.Join(" ", ext107.Errores));
            }
            else if (ext != ".pdf" && ext != ".xml" && ext != ".xlsx" && ext != ".xls" && ext != ".zip")
            {
                throw new InvalidOperationException("Formato no permitido para respaldo RDEP (" + ext + "). Use PDF, XML, Excel o ZIP.");
            }

            string hashSha;
            using (var sha = SHA256.Create())
                hashSha = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

            var store = CargarStore(origenTipo, origenId, raizAplicacion);
            if (store.Documentos.Any(d => d.EsActivo && d.AnioFiscal == anioFiscal && string.Equals(d.HashSha256, hashSha, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Este mismo archivo ya fue cargado para el ejercicio " + anioFiscal + ". No se permiten documentos duplicados.");

            string rucEmp = !string.IsNullOrWhiteSpace(rucEmpleadorManual) ? rucEmpleadorManual.Trim() : (ext107 != null ? (ext107.RucEmpleador ?? string.Empty) : string.Empty);
            string nomEmp = !string.IsNullOrWhiteSpace(nombreEmpleadorManual) ? nombreEmpleadorManual.Trim() : (ext107 != null ? (ext107.NombreEmpleador ?? string.Empty) : string.Empty);
            decimal? retVal = retencionesManual.HasValue ? retencionesManual : (ext107 != null ? ext107.RetencionesEfectuadas : null);

            if (tipoNorm == TipoFormulario107 && string.IsNullOrWhiteSpace(nomEmp) && string.IsNullOrWhiteSpace(rucEmp))
                nomEmp = "Empleador " + Path.GetFileNameWithoutExtension(nombreLimpio);

            // Control de reemplazo por empleador + ejercicio (permite varios empleadores en el mismo ejercicio)
            var existenteMismoEmpleador = store.Documentos.FirstOrDefault(d =>
                d.EsActivo && d.AnioFiscal == anioFiscal && d.TipoRespaldo == tipoNorm
                && ((!string.IsNullOrWhiteSpace(rucEmp) && string.Equals(d.RucEmpleador, rucEmp, StringComparison.OrdinalIgnoreCase))
                    || (string.IsNullOrWhiteSpace(rucEmp) && string.Equals(d.NombreEmpleador, nomEmp, StringComparison.OrdinalIgnoreCase))));

            int version = 1;
            if (existenteMismoEmpleador != null)
            {
                if (!permitirReemplazo)
                    throw new InvalidOperationException("Ya existe un " + (tipoNorm == TipoFormulario107 ? "Formulario 107" : "respaldo RDEP") + " activo para ese empleador en " + anioFiscal + ". Marque 'Reemplazar' para actualizarlo.");
                existenteMismoEmpleador.EsActivo = false;
                version = existenteMismoEmpleador.Version + 1;
            }

            string shortHash = hashSha.Substring(0, 12);
            string fileDisk = string.Format(CultureInfo.InvariantCulture, "{0}_{1}_{2}{3}", tipoNorm, anioFiscal, shortHash, ext);
            int cliF107 = string.Equals(origenTipo, AnalisisDocumentalRentaService.OrigenOrden, StringComparison.OrdinalIgnoreCase)
                ? AspxMvc.Clases.OneDriveStorageService.ResolverClientePorOrden(origenId)
                : 0;
            string rutaNube = cliF107 > 0
                ? AspxMvc.Clases.OneDriveStorageService.SubirBytesCliente(cliF107, "RENTA", fileDisk, bytes)
                : AspxMvc.Clases.OneDriveStorageService.SubirBytesSinCliente("RENTA", "RDEP", fileDisk, bytes);

            var item = new RespaldoRelacionDependenciaItemDto
            {
                Id = Guid.NewGuid().ToString("N"),
                OrigenTipo = origenTipo,
                OrigenId = origenId,
                AnioFiscal = anioFiscal,
                TipoRespaldo = tipoNorm,
                RucEmpleador = rucEmp,
                NombreEmpleador = nomEmp,
                IdentificacionTrabajador = ext107 != null ? ext107.IdentificacionTrabajador : identificacionContribuyente,
                NombreTrabajador = ext107 != null ? ext107.NombreTrabajador : string.Empty,
                IngresosGravados = ingresosManual.HasValue ? ingresosManual : (ext107 != null ? ext107.IngresosGravados : null),
                AportePersonalIess = aporteIessManual.HasValue ? aporteIessManual : (ext107 != null ? ext107.AportePersonalIess : null),
                ImpuestoCausado = impuestoCausadoManual.HasValue ? impuestoCausadoManual : (ext107 != null ? ext107.ImpuestoCausado : null),
                RetencionesEfectuadas = retVal,
                NombreArchivo = nombreLimpio,
                RutaArchivo = rutaNube,
                HashSha256 = hashSha,
                TamanoBytes = bytes.LongLength,
                OrigenLectura = ext107 != null ? ext107.OrigenLectura : "ADJUNTO",
                EstadoRevision = RentaEmpresasFlujoService.EstadoCargado,
                UsuarioCargaId = usuarioId,
                UsuarioCargaNombre = usuarioNombre,
                FechaCargaUtc = DateTime.UtcNow,
                Version = version,
                EsActivo = true
            };

            if (tipoNorm == TipoFormulario107)
                store.TieneDependenciaPorAnio[anioFiscal] = true;
            store.Documentos.Add(item);
            try
            {
                GuardarStore(origenTipo, origenId, store, raizAplicacion);
            }
            catch
            {
                AspxMvc.Clases.OneDriveStorageService.EliminarSiExiste(rutaNube);
                throw;
            }
            return item;
        }

        public static void ActualizarRevisionDocumento(
            string origenTipo,
            int origenId,
            string itemId,
            string nuevoEstado,
            string observacion,
            decimal? retencionesEditadas,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion)
        {
            string estadoNorm = (nuevoEstado ?? string.Empty).Trim().ToUpperInvariant();
            if (estadoNorm != RentaEmpresasFlujoService.EstadoValidado && estadoNorm != RentaEmpresasFlujoService.EstadoObservado)
                throw new InvalidOperationException("El estado de revisión debe ser VALIDADO u OBSERVADO.");

            var store = CargarStore(origenTipo, origenId, raizAplicacion);
            var item = store.Documentos.FirstOrDefault(d => d.EsActivo && string.Equals(d.Id, itemId, StringComparison.OrdinalIgnoreCase));
            if (item == null)
                throw new InvalidOperationException("No se encontró el documento de relación de dependencia.");

            if (!AspxMvc.Clases.OneDriveStorageService.EsReferencia(item.RutaArchivo))
            {
                string fis = Cliente360DocumentosService.ResolverRuta(item.RutaArchivo, raizAplicacion);
                if (string.IsNullOrWhiteSpace(fis) || !File.Exists(fis))
                    throw new InvalidOperationException("No se encontró el archivo físico en el servidor.");
            }

            item.EstadoRevision = estadoNorm;
            if (!string.IsNullOrWhiteSpace(observacion))
                item.ObservacionesAnalista = observacion.Trim();
            if (retencionesEditadas.HasValue)
                item.RetencionesEfectuadas = retencionesEditadas.Value;
            item.UsuarioRevisaId = usuarioId;
            item.UsuarioRevisaNombre = usuarioNombre;
            item.FechaRevisionUtc = DateTime.UtcNow;
            GuardarStore(origenTipo, origenId, store, raizAplicacion);
        }

        public static ConciliacionDependenciaEjercicioDto ObtenerConciliacionEjercicio(
            string origenTipo,
            int origenId,
            int anioFiscal,
            decimal retencionesDeclaradas846,
            string raizAplicacion)
        {
            var store = CargarStore(origenTipo, origenId, raizAplicacion);
            var activosAnio = store.Documentos.Where(d => d.EsActivo && d.AnioFiscal == anioFiscal).ToList();
            var f107 = activosAnio.Where(d => d.TipoRespaldo == TipoFormulario107).ToList();
            var rdep = activosAnio.Where(d => d.TipoRespaldo == TipoRdepComplementario).ToList();

            bool tieneDep = (store.TieneDependenciaPorAnio.TryGetValue(anioFiscal, out bool flag) && flag)
                || retencionesDeclaradas846 > 0m
                || f107.Count > 0;

            decimal suma107 = f107.Sum(x => x.RetencionesEfectuadas ?? 0m);
            var res = new ConciliacionDependenciaEjercicioDto
            {
                AnioFiscal = anioFiscal,
                TieneRelacionDependencia = tieneDep,
                RetencionesDeclaradas846 = retencionesDeclaradas846,
                TotalRetenciones107 = suma107,
                CantidadFormularios107 = f107.Count,
                Cantidad107Validados = f107.Count(x => x.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado),
                CantidadRdepComplementarios = rdep.Count,
                Formularios107 = f107,
                RespaldosRdep = rdep
            };

            if (tieneDep && f107.Count == 0)
            {
                res.Alertas.Add("Se indicó relación de dependencia (o casillero 846 > 0) en " + anioFiscal + " sin Formulario(s) 107 cargados.");
            }
            else if (f107.Count > 0 && retencionesDeclaradas846 > 0m && Math.Abs(suma107 - retencionesDeclaradas846) > 0.01m)
            {
                res.Alertas.Add(string.Format(CultureInfo.InvariantCulture,
                    "Diferencia entre Formulario(s) 107 ($ {0:N2}) y casillero 846 declarado ($ {1:N2}): $ {2:N2}. Revise sin duplicar retenciones.",
                    suma107, retencionesDeclaradas846, retencionesDeclaradas846 - suma107));
            }
            if (rdep.Any(x => x.RetencionesEfectuadas.HasValue) && f107.Count > 0)
            {
                decimal sumaRdep = rdep.Sum(x => x.RetencionesEfectuadas ?? 0m);
                if (sumaRdep > 0m && Math.Abs(sumaRdep - suma107) > 0.01m)
                    res.Alertas.Add(string.Format(CultureInfo.InvariantCulture,
                        "El respaldo RDEP complementario ($ {0:N2}) difiere de la suma de Formularios 107 ($ {1:N2}).", sumaRdep, suma107));
            }

            return res;
        }

        public static ArchivoDependenciaDescargaDto ObtenerArchivoDocumento(
            string origenTipo,
            int origenId,
            string itemId,
            string raizAplicacion)
        {
            var store = CargarStore(origenTipo, origenId, raizAplicacion);
            var item = store.Documentos.FirstOrDefault(d => d.EsActivo && string.Equals(d.Id, itemId, StringComparison.OrdinalIgnoreCase));
            if (item == null || string.IsNullOrWhiteSpace(item.RutaArchivo)) return null;

            byte[] bytesDoc;
            if (AspxMvc.Clases.OneDriveStorageService.EsReferencia(item.RutaArchivo))
            {
                bytesDoc = AspxMvc.Clases.OneDriveStorageService.DescargarBytes(item.RutaArchivo);
            }
            else
            {
                string fis = Cliente360DocumentosService.ResolverRuta(item.RutaArchivo, raizAplicacion);
                if (string.IsNullOrWhiteSpace(fis) || !File.Exists(fis)) return null;
                bytesDoc = File.ReadAllBytes(fis);
            }

            return new ArchivoDependenciaDescargaDto
            {
                NombreArchivo = string.IsNullOrWhiteSpace(item.NombreArchivo) ? "respaldo_dependencia.pdf" : item.NombreArchivo,
                Bytes = bytesDoc
            };
        }
    }
}
