using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace AspxMvc.GestionTributaria
{
    public sealed class ServicioDesgloseDocumentoInput
    {
        public string EmpresaEmisora { get; set; }
        public string TipoRegistro { get; set; }
        public string NumeroDocumento { get; set; }
        public int IdClienteServicio { get; set; }
        public DateTime FechaEmision { get; set; }
        public string ClienteNombre { get; set; }
        public string ClienteIdentificacion { get; set; }
        public string ServicioNombre { get; set; }
        public string LineaServicio { get; set; }
        public decimal DescuentoPorcentaje { get; set; }
        public decimal CargoExtra { get; set; }
        public decimal PorcentajeIva { get; set; }
        public decimal ValorIva { get; set; }
        public decimal RecargoLegal { get; set; }
        public decimal TotalFinal { get; set; }
        public string LogoPathFisico { get; set; }
        public bool EsDocumentoInterno { get; set; }
        public ServicioDesgloseCabeceraDto Desglose { get; set; }
    }

    public static class ServicioDesglosePdfService
    {
        private const float PageW = 595.28f;
        private const float PageH = 841.89f;
        private const float MarginL = 42f;
        private const float MarginR = 42f;
        private const float MarginB = 54f;
        private const float ContentW = PageW - MarginL - MarginR;

        private sealed class PdfImageXObject
        {
            public int Width { get; set; }
            public int Height { get; set; }
            public byte[] CompressedRgb { get; set; }
        }

        public static byte[] GenerarPdf(ServicioDesgloseDocumentoInput input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (input.Desglose == null) throw new ArgumentNullException(nameof(input.Desglose));

            ServicioDesgloseService.Recalcular(input.Desglose);
            var inv = CultureInfo.InvariantCulture;
            string empresa = string.IsNullOrWhiteSpace(input.EmpresaEmisora) ? "NÚMEROS ONE" : input.EmpresaEmisora.Trim();
            string tipo = string.IsNullOrWhiteSpace(input.TipoRegistro) ? "PROPUESTA COMERCIAL" : input.TipoRegistro.Trim().ToUpperInvariant();
            string numero = string.IsNullOrWhiteSpace(input.NumeroDocumento)
                ? (input.IdClienteServicio > 0 ? input.IdClienteServicio.ToString(inv) : "BORRADOR")
                : input.NumeroDocumento.Trim();

            PdfImageXObject logoImg = CargarLogoPdf(input.LogoPathFisico);
            var paginas = new List<StringBuilder>();
            var sb = NuevaPagina(paginas);
            float y = PageH - 38f;

            // Encabezado
            y = DibujarEncabezado(sb, y, empresa, tipo, numero, input.FechaEmision, logoImg != null, input.EsDocumentoInterno, inv);

            // Cliente y Servicio
            y = DibujarSeccionTitulo(sb, y, "INFORMACIÓN DEL CLIENTE Y SERVICIO");
            y = DibujarPar(sb, y, "Cliente:", string.IsNullOrWhiteSpace(input.ClienteNombre) ? "Por definir" : input.ClienteNombre.Trim());
            if (!string.IsNullOrWhiteSpace(input.ClienteIdentificacion))
                y = DibujarPar(sb, y, "Identificación:", input.ClienteIdentificacion.Trim());
            y = DibujarPar(sb, y, "Línea / Servicio:", (input.LineaServicio ?? "").Trim() + " - " + (input.ServicioNombre ?? "").Trim());
            if (!string.IsNullOrWhiteSpace(input.Desglose.DescripcionComercialServicio))
                y = DibujarParrafo(paginas, ref sb, y, "Descripción:", input.Desglose.DescripcionComercialServicio, logoImg != null, empresa, tipo, numero, input.FechaEmision, input.EsDocumentoInterno, inv);

            // Alcance y actividades
            if (!string.IsNullOrWhiteSpace(input.Desglose.AlcanceServicio))
            {
                y -= 6f;
                y = AsegurarEspacio(paginas, ref sb, y, 48f, logoImg != null, empresa, tipo, numero, input.FechaEmision, input.EsDocumentoInterno, inv);
                y = DibujarSeccionTitulo(sb, y, "ALCANCE DEL SERVICIO");
                y = DibujarBloqueTexto(paginas, ref sb, y, input.Desglose.AlcanceServicio, logoImg != null, empresa, tipo, numero, input.FechaEmision, input.EsDocumentoInterno, inv);
            }

            if (!string.IsNullOrWhiteSpace(input.Desglose.ActividadesIncluidas))
            {
                y -= 6f;
                y = AsegurarEspacio(paginas, ref sb, y, 48f, logoImg != null, empresa, tipo, numero, input.FechaEmision, input.EsDocumentoInterno, inv);
                y = DibujarSeccionTitulo(sb, y, "ACTIVIDADES INCLUIDAS");
                y = DibujarBloqueTexto(paginas, ref sb, y, input.Desglose.ActividadesIncluidas, logoImg != null, empresa, tipo, numero, input.FechaEmision, input.EsDocumentoInterno, inv);
            }

            // Detalle económico:
            // - Documento comercial (cliente): muestra ÚNICAMENTE el servicio contratado y su precio total (sin desglose interno).
            // - Documento interno (Cliente 360 / asesores): conserva el desglose completo de conceptos, cantidades, precios, cobrables e informativos.
            y -= 8f;
            y = AsegurarEspacio(paginas, ref sb, y, 90f, logoImg != null, empresa, tipo, numero, input.FechaEmision, input.EsDocumentoInterno, inv);
            y = DibujarSeccionTitulo(sb, y, input.EsDocumentoInterno ? "DESGLOSE ECONÓMICO INTERNO (USO EXCLUSIVO ASESORES)" : "DETALLE ECONÓMICO DEL SERVICIO");

            var filas = new List<Tuple<string, string, string, string>>();
            string descPrincipal = string.IsNullOrWhiteSpace(input.Desglose.DescripcionComercialServicio)
                ? (input.ServicioNombre ?? "Servicio principal")
                : input.Desglose.DescripcionComercialServicio;

            if (input.EsDocumentoInterno)
            {
                filas.Add(Tuple.Create(descPrincipal + " (Precio base)", "1.00", FormatearMoneda(input.Desglose.PrecioPrincipal, inv), FormatearMoneda(input.Desglose.PrecioPrincipal, inv)));
                if (input.Desglose.ServiciosAsociados != null)
                {
                    foreach (var sa in input.Desglose.ServiciosAsociados)
                    {
                        bool esPers = string.Equals(sa.OrigenServicio, "PERSONALIZADO", StringComparison.OrdinalIgnoreCase);
                        string origenTag = esPers ? "PERSONALIZADO" : "CATÁLOGO";
                        string tagAsoc = !sa.Activo
                            ? " [DESACTIVADO]"
                            : (" [ASOCIADO - " + origenTag + (sa.TieneTarifaSistema ? " / TARIFA]" : " / MANUAL]"));
                        string detalle = sa.DescripcionServicio;
                        if (!string.IsNullOrWhiteSpace(sa.DescripcionDetalle))
                            detalle += " (" + sa.DescripcionDetalle + ")";
                        if (!string.IsNullOrWhiteSpace(sa.ObservacionInterna))
                            detalle += " [Obs: " + sa.ObservacionInterna + "]";
                        filas.Add(Tuple.Create(
                            "SERVICIO ASOCIADO: " + detalle + tagAsoc,
                            "1.00",
                            FormatearMoneda(sa.PrecioAplicado, inv),
                            FormatearMoneda(sa.PrecioAplicado, inv)));
                    }
                }
                foreach (var c in input.Desglose.Conceptos)
                {
                    string desc = string.IsNullOrWhiteSpace(c.DescripcionInterna) ? c.DescripcionComercial : c.DescripcionInterna;
                    string tag = !c.Activo ? " [DESACTIVADO]" : (c.EsCobrable ? " [COBRABLE]" : " [INFORMATIVO]");
                    bool esTiempo = string.Equals((c.TipoConcepto ?? "").Trim(), "TIEMPO", StringComparison.OrdinalIgnoreCase);
                    string cantTexto = esTiempo ? (c.Cantidad.ToString("0.00", inv) + " h") : c.Cantidad.ToString("0.00", inv);
                    filas.Add(Tuple.Create(
                        (c.TipoConcepto ?? "ADICIONAL") + ": " + desc + tag,
                        cantTexto,
                        FormatearMoneda(c.PrecioUnitario, inv),
                        FormatearMoneda(c.Subtotal, inv)));
                }
            }
            else
            {
                filas.Add(Tuple.Create(descPrincipal, "1.00", FormatearMoneda(input.Desglose.TotalServicio, inv), FormatearMoneda(input.Desglose.TotalServicio, inv)));
            }

            y = DibujarTablaConceptos(paginas, ref sb, y, filas, logoImg != null, empresa, tipo, numero, input.FechaEmision, input.EsDocumentoInterno, inv);

            // Resumen económico
            y -= 8f;
            y = AsegurarEspacio(paginas, ref sb, y, 100f, logoImg != null, empresa, tipo, numero, input.FechaEmision, input.EsDocumentoInterno, inv);
            y = DibujarResumenEconomico(sb, y, input, inv);

            // Observaciones
            if (!string.IsNullOrWhiteSpace(input.Desglose.ObservacionesComerciales))
            {
                y -= 8f;
                y = AsegurarEspacio(paginas, ref sb, y, 48f, logoImg != null, empresa, tipo, numero, input.FechaEmision, input.EsDocumentoInterno, inv);
                y = DibujarSeccionTitulo(sb, y, "OBSERVACIONES Y CONDICIONES");
                y = DibujarBloqueTexto(paginas, ref sb, y, input.Desglose.ObservacionesComerciales, logoImg != null, empresa, tipo, numero, input.FechaEmision, input.EsDocumentoInterno, inv);
            }

            return CompilarPdf(paginas, logoImg);
        }

        private static StringBuilder NuevaPagina(List<StringBuilder> paginas)
        {
            var sb = new StringBuilder();
            paginas.Add(sb);
            return sb;
        }

        private static float AsegurarEspacio(
            List<StringBuilder> paginas,
            ref StringBuilder sb,
            float y,
            float requerido,
            bool conLogo,
            string empresa,
            string tipo,
            string numero,
            DateTime fecha,
            bool esInterno,
            CultureInfo inv)
        {
            if (y - requerido >= MarginB)
                return y;
            sb = NuevaPagina(paginas);
            float nuevoY = PageH - 38f;
            return DibujarEncabezado(sb, nuevoY, empresa, tipo, numero, fecha, conLogo, esInterno, inv);
        }

        private static float DibujarEncabezado(
            StringBuilder sb,
            float y,
            string empresa,
            string tipo,
            string numero,
            DateTime fecha,
            bool conLogo,
            bool esInterno,
            CultureInfo inv)
        {
            if (conLogo)
            {
                sb.AppendFormat(inv, "q 78 0 0 26 {0:0.##} {1:0.##} cm /Im1 Do Q\n", MarginL, y - 24f);
            }
            float xTit = conLogo ? MarginL + 90f : MarginL;
            Texto(sb, "F2", 13f, xTit, y - 10f, empresa, 0.08f, 0.22f, 0.45f);
            Texto(sb, "F1", 9f, xTit, y - 23f, esInterno ? "Ficha interna de desglose y costos (uso interno)" : "Propuesta comercial de servicios profesionales", 0.35f, 0.40f, 0.48f);

            string badge = (esInterno ? "INTERNO · " : "") + tipo + " #" + numero;
            Texto(sb, "F2", 10f, PageW - MarginR - 190f, y - 10f, badge, 0.08f, 0.22f, 0.45f);
            Texto(sb, "F1", 8.5f, PageW - MarginR - 190f, y - 23f, "Fecha: " + fecha.ToString("dd/MM/yyyy", inv), 0.35f, 0.40f, 0.48f);

            Linea(sb, MarginL, y - 34f, PageW - MarginR, y - 34f, 0.80f, 0.85f, 0.92f, 1.2f);
            return y - 48f;
        }

        private static float DibujarSeccionTitulo(StringBuilder sb, float y, string titulo)
        {
            Rect(sb, MarginL, y - 16f, ContentW, 18f, 0.94f, 0.96f, 0.99f);
            Texto(sb, "F2", 9.5f, MarginL + 6f, y - 11f, titulo, 0.08f, 0.22f, 0.45f);
            return y - 26f;
        }

        private static float DibujarPar(StringBuilder sb, float y, string etiqueta, string valor)
        {
            Texto(sb, "F2", 8.5f, MarginL + 4f, y, etiqueta, 0.25f, 0.30f, 0.38f);
            Texto(sb, "F1", 8.5f, MarginL + 95f, y, Recortar(valor, 85), 0.10f, 0.14f, 0.20f);
            return y - 14f;
        }

        private static float DibujarParrafo(
            List<StringBuilder> paginas,
            ref StringBuilder sb,
            float y,
            string etiqueta,
            string texto,
            bool conLogo,
            string empresa,
            string tipo,
            string numero,
            DateTime fecha,
            bool esInterno,
            CultureInfo inv)
        {
            Texto(sb, "F2", 8.5f, MarginL + 4f, y, etiqueta, 0.25f, 0.30f, 0.38f);
            foreach (string linea in EnvolverTexto(texto, 78))
            {
                y = AsegurarEspacio(paginas, ref sb, y, 16f, conLogo, empresa, tipo, numero, fecha, esInterno, inv);
                Texto(sb, "F1", 8.5f, MarginL + 95f, y, linea, 0.10f, 0.14f, 0.20f);
                y -= 13f;
            }
            return y;
        }

        private static float DibujarBloqueTexto(
            List<StringBuilder> paginas,
            ref StringBuilder sb,
            float y,
            string texto,
            bool conLogo,
            string empresa,
            string tipo,
            string numero,
            DateTime fecha,
            bool esInterno,
            CultureInfo inv)
        {
            foreach (string linea in EnvolverTexto(texto, 95))
            {
                y = AsegurarEspacio(paginas, ref sb, y, 16f, conLogo, empresa, tipo, numero, fecha, esInterno, inv);
                Texto(sb, "F1", 8.5f, MarginL + 4f, y, linea, 0.12f, 0.16f, 0.22f);
                y -= 13f;
            }
            return y;
        }

        private static float DibujarTablaConceptos(
            List<StringBuilder> paginas,
            ref StringBuilder sb,
            float y,
            List<Tuple<string, string, string, string>> filas,
            bool conLogo,
            string empresa,
            string tipo,
            string numero,
            DateTime fecha,
            bool esInterno,
            CultureInfo inv)
        {
            float c1 = MarginL;
            float c2 = MarginL + 300f;
            float c3 = MarginL + 365f;
            float c4 = MarginL + 445f;

            Rect(sb, MarginL, y - 16f, ContentW, 18f, 0.12f, 0.28f, 0.52f);
            Texto(sb, "F2", 8.5f, c1 + 6f, y - 11f, "Concepto / Descripción", 1f, 1f, 1f);
            Texto(sb, "F2", 8.5f, c2 + 4f, y - 11f, "Cantidad", 1f, 1f, 1f);
            Texto(sb, "F2", 8.5f, c3 + 4f, y - 11f, "Valor Unit.", 1f, 1f, 1f);
            Texto(sb, "F2", 8.5f, c4 + 4f, y - 11f, "Total", 1f, 1f, 1f);
            y -= 20f;

            bool par = false;
            foreach (var f in filas)
            {
                var lineasDesc = EnvolverTexto(f.Item1, 56);
                float alto = Math.Max(18f, lineasDesc.Count * 12f + 6f);
                y = AsegurarEspacio(paginas, ref sb, y, alto + 6f, conLogo, empresa, tipo, numero, fecha, esInterno, inv);

                if (par)
                    Rect(sb, MarginL, y - alto + 4f, ContentW, alto, 0.97f, 0.98f, 0.99f);
                par = !par;

                float ty = y - 10f;
                foreach (string ld in lineasDesc)
                {
                    Texto(sb, "F1", 8.2f, c1 + 6f, ty, ld, 0.12f, 0.16f, 0.22f);
                    ty -= 12f;
                }
                Texto(sb, "F1", 8.2f, c2 + 4f, y - 10f, f.Item2, 0.12f, 0.16f, 0.22f);
                Texto(sb, "F1", 8.2f, c3 + 4f, y - 10f, f.Item3, 0.12f, 0.16f, 0.22f);
                Texto(sb, "F2", 8.2f, c4 + 4f, y - 10f, f.Item4, 0.10f, 0.14f, 0.20f);

                Linea(sb, MarginL, y - alto + 4f, PageW - MarginR, y - alto + 4f, 0.88f, 0.91f, 0.95f, 0.5f);
                y -= alto;
            }
            return y - 6f;
        }

        private static float DibujarResumenEconomico(
            StringBuilder sb,
            float y,
            ServicioDesgloseDocumentoInput input,
            CultureInfo inv)
        {
            float boxX = PageW - MarginR - 220f;
            float valX = PageW - MarginR - 75f;

            if (input.EsDocumentoInterno)
            {
                Texto(sb, "F1", 8.5f, boxX, y, "Costos informativos (no cobrables):", 0.55f, 0.35f, 0.05f);
                Texto(sb, "F1", 8.5f, valX, y, FormatearMoneda(input.Desglose.TotalCostosInternos, inv), 0.55f, 0.35f, 0.05f);
                y -= 14f;
            }

            Texto(sb, "F1", 8.5f, boxX, y, "Subtotal servicio:", 0.25f, 0.30f, 0.38f);
            Texto(sb, "F1", 8.5f, valX, y, FormatearMoneda(input.Desglose.TotalServicio, inv), 0.12f, 0.16f, 0.22f);
            y -= 14f;

            if (input.DescuentoPorcentaje > 0m)
            {
                Texto(sb, "F1", 8.5f, boxX, y, "Descuento (" + input.DescuentoPorcentaje.ToString("0.##", inv) + "%):", 0.25f, 0.30f, 0.38f);
                Texto(sb, "F1", 8.5f, valX, y, "Aplicado", 0.12f, 0.16f, 0.22f);
                y -= 14f;
            }

            if (input.CargoExtra > 0m)
            {
                Texto(sb, "F1", 8.5f, boxX, y, "Cargo adicional:", 0.25f, 0.30f, 0.38f);
                Texto(sb, "F1", 8.5f, valX, y, FormatearMoneda(input.CargoExtra, inv), 0.12f, 0.16f, 0.22f);
                y -= 14f;
            }

            Texto(sb, "F1", 8.5f, boxX, y, "IVA (" + input.PorcentajeIva.ToString("0.##", inv) + "%):", 0.25f, 0.30f, 0.38f);
            Texto(sb, "F1", 8.5f, valX, y, FormatearMoneda(input.ValorIva, inv), 0.12f, 0.16f, 0.22f);
            y -= 14f;

            if (input.RecargoLegal > 0m)
            {
                Texto(sb, "F1", 8.5f, boxX, y, "Recargo prioridad:", 0.25f, 0.30f, 0.38f);
                Texto(sb, "F1", 8.5f, valX, y, FormatearMoneda(input.RecargoLegal, inv), 0.12f, 0.16f, 0.22f);
                y -= 14f;
            }

            Rect(sb, boxX - 6f, y - 6f, 226f, 20f, 0.92f, 0.95f, 0.99f);
            Texto(sb, "F2", 10f, boxX, y, "TOTAL FINAL:", 0.08f, 0.22f, 0.45f);
            Texto(sb, "F2", 10f, valX, y, FormatearMoneda(input.TotalFinal, inv), 0.08f, 0.22f, 0.45f);
            return y - 22f;
        }

        private static string FormatearMoneda(decimal valor, CultureInfo inv)
        {
            return "$" + valor.ToString("0.00", inv);
        }

        private static List<string> EnvolverTexto(string texto, int maxChars)
        {
            var res = new List<string>();
            if (string.IsNullOrWhiteSpace(texto))
                return res;

            foreach (string parrafo in texto.Replace("\r\n", "\n").Split('\n'))
            {
                string limpio = parrafo.Trim();
                if (limpio.Length == 0) continue;
                while (limpio.Length > maxChars)
                {
                    int corte = limpio.LastIndexOf(' ', maxChars);
                    if (corte <= 0) corte = maxChars;
                    res.Add(limpio.Substring(0, corte).Trim());
                    limpio = limpio.Substring(corte).Trim();
                }
                if (limpio.Length > 0)
                    res.Add(limpio);
            }
            return res;
        }

        private static string Recortar(string v, int max)
        {
            if (string.IsNullOrEmpty(v)) return string.Empty;
            return v.Length <= max ? v : v.Substring(0, max - 3) + "...";
        }

        private static void Texto(StringBuilder sb, string fuente, float tam, float x, float y, string texto, float r, float g, float b)
        {
            sb.AppendFormat(CultureInfo.InvariantCulture,
                "BT /{0} {1:0.##} Tf {2:0.###} {3:0.###} {4:0.###} rg 1 0 0 1 {5:0.##} {6:0.##} Tm ({7}) Tj ET\n",
                fuente, tam, r, g, b, x, y, EscaparPdf(texto));
        }

        private static void Rect(StringBuilder sb, float x, float y, float w, float h, float r, float g, float b)
        {
            sb.AppendFormat(CultureInfo.InvariantCulture,
                "{0:0.###} {1:0.###} {2:0.###} rg {3:0.##} {4:0.##} {5:0.##} {6:0.##} re f\n",
                r, g, b, x, y, w, h);
        }

        private static void Linea(StringBuilder sb, float x1, float y1, float x2, float y2, float r, float g, float b, float w)
        {
            sb.AppendFormat(CultureInfo.InvariantCulture,
                "{0:0.###} {1:0.###} {2:0.###} RG {3:0.##} w {4:0.##} {5:0.##} m {6:0.##} {7:0.##} l S\n",
                r, g, b, w, x1, y1, x2, y2);
        }

        private static string EscaparPdf(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return string.Empty;
            return texto.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }

        private static PdfImageXObject CargarLogoPdf(string rutaFisica)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(rutaFisica) || !File.Exists(rutaFisica))
                    return null;
                using (var bmp = new Bitmap(rutaFisica))
                {
                    byte[] rgb = new byte[bmp.Width * bmp.Height * 3];
                    int idx = 0;
                    for (int py = 0; py < bmp.Height; py++)
                    {
                        for (int px = 0; px < bmp.Width; px++)
                        {
                            Color c = bmp.GetPixel(px, py);
                            float a = c.A / 255f;
                            rgb[idx++] = (byte)(c.R * a + 255 * (1f - a));
                            rgb[idx++] = (byte)(c.G * a + 255 * (1f - a));
                            rgb[idx++] = (byte)(c.B * a + 255 * (1f - a));
                        }
                    }
                    using (var ms = new MemoryStream())
                    {
                        ms.WriteByte(0x78);
                        ms.WriteByte(0x9C);
                        using (var ds = new DeflateStream(ms, CompressionMode.Compress, true))
                            ds.Write(rgb, 0, rgb.Length);
                        uint adler = CalcularAdler32(rgb);
                        ms.WriteByte((byte)((adler >> 24) & 0xFF));
                        ms.WriteByte((byte)((adler >> 16) & 0xFF));
                        ms.WriteByte((byte)((adler >> 8) & 0xFF));
                        ms.WriteByte((byte)(adler & 0xFF));
                        return new PdfImageXObject { Width = bmp.Width, Height = bmp.Height, CompressedRgb = ms.ToArray() };
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        private static uint CalcularAdler32(byte[] data)
        {
            const uint mod = 65521;
            uint a = 1, b = 0;
            for (int i = 0; i < data.Length; i++)
            {
                a = (a + data[i]) % mod;
                b = (b + a) % mod;
            }
            return (b << 16) | a;
        }

        private static byte[] CompilarPdf(List<StringBuilder> paginas, PdfImageXObject logoImg)
        {
            Encoding enc = Encoding.GetEncoding(1252);
            int font1Id = 3 + paginas.Count * 2;
            int font2Id = font1Id + 1;
            int imgId = logoImg != null ? font2Id + 1 : 0;
            int totalObj = (logoImg != null ? imgId : font2Id) + 1;

            byte[][] objetos = new byte[totalObj][];
            objetos[1] = enc.GetBytes("<< /Type /Catalog /Pages 2 0 R >>");
            string hijos = string.Join(" ", Enumerable.Range(0, paginas.Count).Select(i => (3 + i * 2) + " 0 R"));
            objetos[2] = enc.GetBytes("<< /Type /Pages /Kids [" + hijos + "] /Count " + paginas.Count + " >>");
            string xobjRes = logoImg != null ? string.Format(CultureInfo.InvariantCulture, " /XObject << /Im1 {0} 0 R >>", imgId) : string.Empty;

            for (int i = 0; i < paginas.Count; i++)
            {
                int paginaId = 3 + i * 2;
                int contenidoId = paginaId + 1;
                objetos[paginaId] = enc.GetBytes(string.Format(CultureInfo.InvariantCulture,
                    "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0:0.##} {1:0.##}] /Resources << /Font << /F1 {2} 0 R /F2 {3} 0 R >>{4} >> /Contents {5} 0 R >>",
                    PageW, PageH, font1Id, font2Id, xobjRes, contenidoId));
                byte[] flujo = enc.GetBytes(paginas[i].ToString());
                objetos[contenidoId] = Combinar(enc.GetBytes("<< /Length " + flujo.Length + " >>\nstream\n"), flujo, enc.GetBytes("\nendstream"));
            }

            objetos[font1Id] = enc.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
            objetos[font2Id] = enc.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");

            if (logoImg != null)
            {
                string imgDict = string.Format(CultureInfo.InvariantCulture,
                    "<< /Type /XObject /Subtype /Image /Width {0} /Height {1} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /FlateDecode /Length {2} >>\nstream\n",
                    logoImg.Width, logoImg.Height, logoImg.CompressedRgb.Length);
                objetos[imgId] = Combinar(enc.GetBytes(imgDict), logoImg.CompressedRgb, enc.GetBytes("\nendstream"));
            }

            using (var salida = new MemoryStream())
            {
                Escribir(salida, enc, "%PDF-1.4\n");
                long[] pos = new long[objetos.Length];
                for (int i = 1; i < objetos.Length; i++)
                {
                    pos[i] = salida.Position;
                    Escribir(salida, enc, i + " 0 obj\n");
                    salida.Write(objetos[i], 0, objetos[i].Length);
                    Escribir(salida, enc, "\nendobj\n");
                }
                long xref = salida.Position;
                Escribir(salida, enc, "xref\n0 " + objetos.Length + "\n0000000000 65535 f \n");
                for (int i = 1; i < objetos.Length; i++)
                    Escribir(salida, enc, pos[i].ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
                Escribir(salida, enc, "trailer\n<< /Size " + objetos.Length + " /Root 1 0 R >>\nstartxref\n" + xref + "\n%%EOF");
                return salida.ToArray();
            }
        }

        private static void Escribir(Stream s, Encoding enc, string txt)
        {
            byte[] b = enc.GetBytes(txt);
            s.Write(b, 0, b.Length);
        }

        private static byte[] Combinar(params byte[][] partes)
        {
            int len = partes.Sum(p => p.Length);
            byte[] res = new byte[len];
            int off = 0;
            foreach (var p in partes)
            {
                Buffer.BlockCopy(p, 0, res, off, p.Length);
                off += p.Length;
            }
            return res;
        }
    }
}
