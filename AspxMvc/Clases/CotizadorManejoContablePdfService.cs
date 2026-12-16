using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace AspxMvc.Clases
{
    /// <summary>
    /// Genera el documento PDF comercial (A4) de la Cotización de Manejo Contable
    /// usando escritura vectorial %PDF-1.4 sin dependencias externas.
    /// Excluye costos internos, recargos internos y márgenes de rentabilidad.
    /// </summary>
    public static class CotizadorManejoContablePdfService
    {
        private const float PageW = 595.28f; // A4 portrait
        private const float PageH = 841.89f;
        private const float MarginL = 42f;
        private const float MarginR = 42f;
        private const float MarginB = 54f;
        private const float ContentW = PageW - MarginL - MarginR;

        public static byte[] GenerarPdf(
            CotizacionMcSolicitudDto solicitud,
            CotizacionMcResultadoDto resultado,
            string numeroCotizacion,
            DateTime fechaEmision,
            string empresaEmisora,
            string logoPathFisico)
        {
            if (solicitud == null) throw new ArgumentNullException(nameof(solicitud));
            if (resultado == null) throw new ArgumentNullException(nameof(resultado));

            var inv = CultureInfo.InvariantCulture;
            string empresa = string.IsNullOrWhiteSpace(empresaEmisora) ? "NÚMEROS" : empresaEmisora.Trim();
            string numCot = string.IsNullOrWhiteSpace(numeroCotizacion) ? "BORRADOR" : numeroCotizacion.Trim();

            PdfImageXObject logoImg = CargarLogoPdf(logoPathFisico);
            var paginas = new List<StringBuilder>();
            var sb = NuevaPagina(paginas);
            float y = PageH - 36f;

            // A. Encabezado corporativo
            y = DibujarEncabezado(sb, y, empresa, numCot, fechaEmision, logoImg != null, inv);

            // B. Información del cliente
            y = DibujarSeccionTitulo(sb, y, "INFORMACIÓN DEL CLIENTE");
            y = DibujarDatosCliente(sb, y, solicitud, resultado, inv);

            // C. Detalle de la propuesta (solo operaciones con cantidad > 0)
            y -= 10f;
            y = DibujarSeccionTitulo(sb, y, "DETALLE DE LA PROPUESTA");
            var opsActivas = (resultado.Operaciones ?? new List<OperacionCalculadaMcDto>())
                .Where(o => o.CantidadMensual > 0)
                .ToList();
            y = DibujarTablaPropuesta(paginas, ref sb, y, opsActivas, logoImg != null, empresa, numCot, fechaEmision, inv);

            // D. Resumen económico comercial
            if (y < 145f)
            {
                sb = NuevaPagina(paginas);
                y = PageH - 36f;
                y = DibujarEncabezado(sb, y, empresa, numCot, fechaEmision, logoImg != null, inv);
            }
            y -= 10f;
            y = DibujarSeccionTitulo(sb, y, "RESUMEN ECONÓMICO");
            y = DibujarResumenEconomico(sb, y, resultado, inv);

            // E. Alcance y observaciones
            if (!string.IsNullOrWhiteSpace(solicitud.Observaciones))
            {
                if (y < 120f)
                {
                    sb = NuevaPagina(paginas);
                    y = PageH - 36f;
                    y = DibujarEncabezado(sb, y, empresa, numCot, fechaEmision, logoImg != null, inv);
                }
                y -= 10f;
                y = DibujarSeccionTitulo(sb, y, "ALCANCE Y OBSERVACIONES");
                y = DibujarParrafo(paginas, ref sb, y, solicitud.Observaciones.Trim(), empresa, numCot, fechaEmision, logoImg != null, inv);
            }

            // F. Pie de página en todas las páginas
            int totalPags = paginas.Count;
            for (int i = 0; i < totalPags; i++)
            {
                DibujarPiePagina(paginas[i], empresa, numCot, i + 1, totalPags, inv);
            }

            return CompilarPdf(paginas, logoImg);
        }

        public static string ConstruirNombreArchivo(string razonSocial, string numeroCotizacion)
        {
            string cli = SanitizarSegmentoArchivo(string.IsNullOrWhiteSpace(razonSocial) ? "Cliente" : razonSocial);
            string num = SanitizarSegmentoArchivo(string.IsNullOrWhiteSpace(numeroCotizacion) ? "Borrador" : numeroCotizacion);
            return "Cotizacion_ManejoContable_" + cli + "_" + num + ".pdf";
        }

        private static string SanitizarSegmentoArchivo(string texto)
        {
            var sb = new StringBuilder();
            foreach (char ch in (texto ?? string.Empty).Trim())
            {
                if (char.IsLetterOrDigit(ch))
                    sb.Append(ch);
                else if (ch == ' ' || ch == '-' || ch == '_')
                    sb.Append('_');
            }
            string limpio = sb.ToString().Trim('_');
            while (limpio.Contains("__"))
                limpio = limpio.Replace("__", "_");
            if (limpio.Length > 45)
                limpio = limpio.Substring(0, 45).Trim('_');
            return string.IsNullOrEmpty(limpio) ? "Documento" : limpio;
        }

        private static StringBuilder NuevaPagina(List<StringBuilder> paginas)
        {
            var sb = new StringBuilder();
            paginas.Add(sb);
            return sb;
        }

        private static float DibujarEncabezado(
            StringBuilder sb,
            float y,
            string empresa,
            string numCot,
            DateTime fechaEmision,
            bool tieneLogo,
            CultureInfo inv)
        {
            // Banda azul corporativa superior
            float boxH = 64f;
            float boxY = y - boxH;
            DibujarRect(sb, MarginL, boxY, ContentW, boxH, "0.06 0.30 0.51", "0.06 0.30 0.51");

            float textX = MarginL + 14f;
            if (tieneLogo)
            {
                // Recuadro blanco para logo + imagen Im1
                float logoBoxW = 104f;
                float logoBoxH = 44f;
                float logoX = MarginL + 10f;
                float logoY = boxY + 10f;
                DibujarRect(sb, logoX, logoY, logoBoxW, logoBoxH, "1 1 1", "1 1 1");
                sb.AppendFormat(inv, "q {0:0.##} 0 0 {1:0.##} {2:0.##} {3:0.##} cm /Im1 Do Q\n",
                    logoBoxW - 8f, logoBoxH - 6f, logoX + 4f, logoY + 3f);
                textX = logoX + logoBoxW + 14f;
            }

            DibujarTexto(sb, textX, boxY + 41f, "F2", 14f, "1 1 1", "COTIZACIÓN DE SERVICIOS CONTABLES");
            DibujarTexto(sb, textX, boxY + 25f, "F1", 9.5f, "0.85 0.92 0.98", empresa + " · Manejo Contable");
            DibujarTexto(sb, textX, boxY + 12f, "F1", 8.5f, "0.85 0.92 0.98",
                string.Format(inv, "N° Cotización: {0}   |   Fecha de emisión: {1:dd/MM/yyyy}", numCot, fechaEmision));

            return boxY - 18f;
        }

        private static float DibujarSeccionTitulo(StringBuilder sb, float y, string titulo)
        {
            DibujarRect(sb, MarginL, y - 20f, ContentW, 20f, "0.94 0.96 0.98", "0.82 0.87 0.92");
            DibujarTexto(sb, MarginL + 8f, y - 13.5f, "F2", 9.5f, "0.06 0.30 0.51", titulo);
            return y - 28f;
        }

        private static float DibujarDatosCliente(
            StringBuilder sb,
            float y,
            CotizacionMcSolicitudDto sol,
            CotizacionMcResultadoDto res,
            CultureInfo inv)
        {
            float col1W = ContentW * 0.60f;
            float col2W = ContentW - col1W;
            float rowH = 22f;

            string modTxt = string.Equals(res.Modalidad, ModalidadesManejoContable.Supervision, StringComparison.OrdinalIgnoreCase)
                ? "Manejo Contable con Supervisión"
                : "Manejo Contable Integral";
            string tipoEmp = string.Equals(res.TipoEmpresa, "BIENES", StringComparison.OrdinalIgnoreCase) ? "Bienes" : "Servicios";
            string periodo = string.IsNullOrWhiteSpace(sol.PeriodoCotizacion) ? "-" : sol.PeriodoCotizacion.Trim();

            // Fila 1
            DibujarCeldaPar(sb, MarginL, y, col1W, rowH, "Razón Social / Cliente:", Truncar(sol.NombreCliente ?? "-", 55));
            DibujarCeldaPar(sb, MarginL + col1W, y, col2W, rowH, "RUC / ID:", Truncar(sol.Ruc ?? "-", 25));
            y -= rowH;

            // Fila 2
            DibujarCeldaPar(sb, MarginL, y, col1W, rowH, "Modalidad contratada:", modTxt);
            DibujarCeldaPar(sb, MarginL + col1W, y, col2W, rowH, "Tipo de empresa:", tipoEmp);
            y -= rowH;

            // Fila 3
            DibujarCeldaPar(sb, MarginL, y, col1W, rowH, "Período del servicio:", periodo);
            DibujarCeldaPar(sb, MarginL + col1W, y, col2W, rowH, "Agente de retención:", res.EsAgenteRetencion ? "Sí" : "No");
            y -= rowH;

            return y - 6f;
        }

        private static void DibujarCeldaPar(StringBuilder sb, float x, float yTop, float w, float h, string etiqueta, string valor)
        {
            DibujarRect(sb, x, yTop - h, w, h, "1 1 1", "0.85 0.89 0.94");
            DibujarTexto(sb, x + 7f, yTop - 14f, "F2", 8.2f, "0.28 0.35 0.44", etiqueta);
            DibujarTexto(sb, x + 106f, yTop - 14f, "F1", 8.5f, "0.06 0.09 0.16", valor);
        }

        private static float DibujarTablaPropuesta(
            List<StringBuilder> paginas,
            ref StringBuilder sb,
            float y,
            List<OperacionCalculadaMcDto> ops,
            bool tieneLogo,
            string empresa,
            string numCot,
            DateTime fechaEmision,
            CultureInfo inv)
        {
            float c1 = 148f; // Categoría
            float c2 = ContentW - c1 - 80f - 85f; // Operación
            float c3 = 80f;  // Cantidad
            float c4 = 85f;  // Horas estimadas
            float hdrH = 22f;

            y = DibujarCabeceraTablaPropuesta(sb, y, c1, c2, c3, c4, hdrH);

            if (ops.Count == 0)
            {
                DibujarRect(sb, MarginL, y - 22f, ContentW, 22f, "1 1 1", "0.85 0.89 0.94");
                DibujarTexto(sb, MarginL + 8f, y - 14.5f, "F1", 8.5f, "0.35 0.42 0.50", "No se registraron operaciones mensuales con cantidad mayor a cero.");
                return y - 28f;
            }

            float rowH = 20f;
            for (int i = 0; i < ops.Count; i++)
            {
                if (y - rowH < MarginB + 20f)
                {
                    sb = NuevaPagina(paginas);
                    y = PageH - 36f;
                    y = DibujarEncabezado(sb, y, empresa, numCot, fechaEmision, tieneLogo, inv);
                    y = DibujarSeccionTitulo(sb, y, "DETALLE DE LA PROPUESTA (CONTINUACIÓN)");
                    y = DibujarCabeceraTablaPropuesta(sb, y, c1, c2, c3, c4, hdrH);
                }

                var op = ops[i];
                string fill = (i % 2 == 1) ? "0.97 0.98 0.99" : "1 1 1";
                DibujarRect(sb, MarginL, y - rowH, c1, rowH, fill, "0.85 0.89 0.94");
                DibujarRect(sb, MarginL + c1, y - rowH, c2, rowH, fill, "0.85 0.89 0.94");
                DibujarRect(sb, MarginL + c1 + c2, y - rowH, c3, rowH, fill, "0.85 0.89 0.94");
                DibujarRect(sb, MarginL + c1 + c2 + c3, y - rowH, c4, rowH, fill, "0.85 0.89 0.94");

                DibujarTexto(sb, MarginL + 6f, y - 13.5f, "F2", 7.8f, "0.18 0.25 0.34", Truncar(op.Categoria, 26));
                DibujarTexto(sb, MarginL + c1 + 6f, y - 13.5f, "F1", 8.0f, "0.06 0.09 0.16", Truncar(op.Nombre, 44));
                DibujarTextoDerecha(sb, MarginL + c1 + c2 + c3 - 8f, y - 13.5f, "F1", 8.2f, "0.06 0.09 0.16", op.CantidadMensual.ToString(inv));
                DibujarTextoDerecha(sb, MarginL + ContentW - 8f, y - 13.5f, "F1", 8.2f, "0.06 0.30 0.51", op.HorasTotales.ToString("0.00", inv) + " h");

                y -= rowH;
            }

            return y - 6f;
        }

        private static float DibujarCabeceraTablaPropuesta(StringBuilder sb, float y, float c1, float c2, float c3, float c4, float h)
        {
            string fill = "0.12 0.23 0.54";
            DibujarRect(sb, MarginL, y - h, c1, h, fill, fill);
            DibujarRect(sb, MarginL + c1, y - h, c2, h, fill, fill);
            DibujarRect(sb, MarginL + c1 + c2, y - h, c3, h, fill, fill);
            DibujarRect(sb, MarginL + c1 + c2 + c3, y - h, c4, h, fill, fill);

            DibujarTexto(sb, MarginL + 6f, y - 14.5f, "F2", 8.0f, "1 1 1", "CATEGORÍA");
            DibujarTexto(sb, MarginL + c1 + 6f, y - 14.5f, "F2", 8.0f, "1 1 1", "OPERACIÓN / SERVICIO");
            DibujarTextoDerecha(sb, MarginL + c1 + c2 + c3 - 8f, y - 14.5f, "F2", 8.0f, "1 1 1", "CANT. MES");
            DibujarTextoDerecha(sb, MarginL + ContentW - 8f, y - 14.5f, "F2", 8.0f, "1 1 1", "HORAS EST.");
            return y - h;
        }

        private static float DibujarResumenEconomico(StringBuilder sb, float y, CotizacionMcResultadoDto res, CultureInfo inv)
        {
            float rowH = 24f;
            DibujarRect(sb, MarginL, y - rowH, ContentW, rowH, "1 1 1", "0.85 0.89 0.94");
            DibujarTexto(sb, MarginL + 10f, y - 15.5f, "F1", 9.0f, "0.25 0.32 0.42", "Total de horas mensuales estimadas");
            DibujarTextoDerecha(sb, MarginL + ContentW - 10f, y - 15.5f, "F2", 9.5f, "0.06 0.09 0.16", res.TotalHoras.ToString("0.00", inv) + " horas");
            y -= rowH;

            float heroH = 30f;
            DibujarRect(sb, MarginL, y - heroH, ContentW, heroH, "0.93 0.96 1.00", "0.06 0.30 0.51");
            DibujarTexto(sb, MarginL + 10f, y - 19f, "F2", 10.5f, "0.06 0.30 0.51", "Honorario mensual sugerido");
            DibujarTextoDerecha(sb, MarginL + ContentW - 10f, y - 19f, "F2", 12.5f, "0.06 0.30 0.51", "$" + res.HonorarioMensualSugerido.ToString("#,##0.00", inv));
            y -= heroH;

            return y - 6f;
        }

        private static float DibujarParrafo(
            List<StringBuilder> paginas,
            ref StringBuilder sb,
            float y,
            string texto,
            string empresa,
            string numCot,
            DateTime fechaEmision,
            bool tieneLogo,
            CultureInfo inv)
        {
            var lineas = EnvolverTexto(texto, 95);
            float lineH = 13.5f;
            foreach (var linea in lineas)
            {
                if (y - lineH < MarginB + 16f)
                {
                    sb = NuevaPagina(paginas);
                    y = PageH - 36f;
                    y = DibujarEncabezado(sb, y, empresa, numCot, fechaEmision, tieneLogo, inv);
                    y = DibujarSeccionTitulo(sb, y, "ALCANCE Y OBSERVACIONES (CONTINUACIÓN)");
                }
                DibujarTexto(sb, MarginL + 6f, y - 10f, "F1", 8.8f, "0.15 0.20 0.28", linea);
                y -= lineH;
            }
            return y - 6f;
        }

        private static List<string> EnvolverTexto(string texto, int maxChars)
        {
            var resultado = new List<string>();
            if (string.IsNullOrWhiteSpace(texto)) return resultado;
            foreach (var parrafo in texto.Replace("\r\n", "\n").Split('\n'))
            {
                var palabras = parrafo.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (palabras.Length == 0) { resultado.Add(string.Empty); continue; }
                var actual = new StringBuilder();
                foreach (var p in palabras)
                {
                    if (actual.Length + p.Length + 1 > maxChars && actual.Length > 0)
                    {
                        resultado.Add(actual.ToString());
                        actual.Clear();
                    }
                    if (actual.Length > 0) actual.Append(' ');
                    actual.Append(p);
                }
                if (actual.Length > 0) resultado.Add(actual.ToString());
            }
            return resultado;
        }

        private static void DibujarPiePagina(StringBuilder sb, string empresa, string numCot, int numPag, int totalPags, CultureInfo inv)
        {
            float yLine = 38f;
            sb.AppendFormat(inv, "0.82 0.87 0.92 RG 0.6 w {0:0.##} {1:0.##} m {2:0.##} {1:0.##} l S\n",
                MarginL, yLine, MarginL + ContentW);
            DibujarTexto(sb, MarginL, 24f, "F1", 7.8f, "0.40 0.46 0.54",
                empresa + " · Cotización de Manejo Contable (" + numCot + ")");
            DibujarTextoDerecha(sb, MarginL + ContentW, 24f, "F1", 7.8f, "0.40 0.46 0.54",
                string.Format(inv, "Página {0} de {1}", numPag, totalPags));
        }

        private static void DibujarRect(StringBuilder sb, float x, float y, float w, float h, string fillRgb, string strokeRgb)
        {
            sb.AppendFormat(CultureInfo.InvariantCulture, "{0} rg {1} RG 0.6 w {2:0.##} {3:0.##} {4:0.##} {5:0.##} re B\n",
                fillRgb, strokeRgb, x, y, w, h);
        }

        private static void DibujarTexto(StringBuilder sb, float x, float y, string font, float size, string rgb, string texto)
        {
            sb.AppendFormat(CultureInfo.InvariantCulture, "BT /{0} {1:0.##} Tf {2} rg {3:0.##} {4:0.##} Td ({5}) Tj ET\n",
                font, size, rgb, x, y, EscaparPdf(texto));
        }

        private static void DibujarTextoDerecha(StringBuilder sb, float rightX, float y, string font, float size, string rgb, string texto)
        {
            float anchoAprox = (texto ?? string.Empty).Length * size * 0.52f;
            DibujarTexto(sb, Math.Max(MarginL + 4f, rightX - anchoAprox), y, font, size, rgb, texto);
        }

        private static string EscaparPdf(string s)
        {
            return (s ?? string.Empty).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }

        private static string Truncar(string s, int max)
        {
            string t = (s ?? string.Empty).Trim();
            return t.Length <= max ? t : t.Substring(0, max - 3) + "...";
        }

        private sealed class PdfImageXObject
        {
            public int Width;
            public int Height;
            public byte[] CompressedRgb;
        }

        private static PdfImageXObject CargarLogoPdf(string pathFisico)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(pathFisico) || !File.Exists(pathFisico))
                    return null;

                using (var orig = new Bitmap(pathFisico))
                using (var bmp = new Bitmap(orig.Width, orig.Height, PixelFormat.Format24bppRgb))
                {
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.White);
                        g.DrawImage(orig, 0, 0, orig.Width, orig.Height);
                    }

                    byte[] raw = new byte[bmp.Width * bmp.Height * 3];
                    int idx = 0;
                    for (int py = 0; py < bmp.Height; py++)
                    {
                        for (int px = 0; px < bmp.Width; px++)
                        {
                            Color c = bmp.GetPixel(px, py);
                            raw[idx++] = c.R;
                            raw[idx++] = c.G;
                            raw[idx++] = c.B;
                        }
                    }

                    using (var ms = new MemoryStream())
                    {
                        // Zlib header (0x78 0x9C) + Deflate + Adler32 para /FlateDecode
                        ms.WriteByte(0x78);
                        ms.WriteByte(0x9C);
                        using (var def = new DeflateStream(ms, CompressionLevel.Optimal, true))
                        {
                            def.Write(raw, 0, raw.Length);
                        }
                        uint adler = CalcularAdler32(raw);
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
