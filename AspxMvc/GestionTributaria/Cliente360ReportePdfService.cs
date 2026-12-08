using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Generador PDF dedicado para el Reporte Cliente 360.
    /// Encapsulado para no afectar ServicioPdfTexto ni otros reportes del CRM.
    /// </summary>
    internal static class Cliente360ReportePdfService
    {
        private const float PageW = 595f;
        private const float PageH = 842f;
        private const float MarginL = 36f;
        private const float MarginR = 36f;
        private const float ContentW = PageW - MarginL - MarginR; // 523pt
        private const float TopYFirst = PageH - 34f;
        private const float TopYCont = PageH - 56f;
        private const float BottomLimit = 48f;

        private sealed class PdfDocBuilder
        {
            public readonly List<StringBuilder> Paginas = new List<StringBuilder>();
            public readonly CultureInfo Inv = CultureInfo.InvariantCulture;
            public StringBuilder Actual;
            public float Y;
            public string ClienteHeaderCorto;
            public string FechaEmisionTexto;
            public int ClienteId;
            public byte[] LogoJpeg;
            public int LogoW;
            public int LogoH;

            public void NuevaPagina(bool esPrimera = false)
            {
                Actual = new StringBuilder();
                Paginas.Add(Actual);
                Y = esPrimera ? TopYFirst : TopYCont;
            }
        }

        internal static byte[] Generar(
            int clienteId,
            DataRow cliente,
            string totalFacturado,
            string totalPagado,
            string pendienteCobro,
            string resumenFiltros,
            DataTable servicios,
            DataTable atenciones,
            Func<object, string> formatearFechaServicio,
            Func<object, string> formatearMoneda,
            string rutaLogoFisica = null)
        {
            if (cliente == null) throw new ArgumentNullException(nameof(cliente));

            var doc = new PdfDocBuilder
            {
                ClienteId = clienteId,
                FechaEmisionTexto = DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                ClienteHeaderCorto = Truncar(Limpiar(cliente["Nombre"]) + " (#" + clienteId + ")", 56)
            };

            CargarLogoJpeg(rutaLogoFisica, out doc.LogoJpeg, out doc.LogoW, out doc.LogoH);
            doc.NuevaPagina(true);

            // 1. Portada / Encabezado principal + Datos del cliente
            DibujarEncabezadoPrincipal(doc, cliente, resumenFiltros);

            // 2. Resumen financiero
            DibujarResumenFinanciero(doc, totalFacturado, totalPagado, pendienteCobro);

            // 3. Servicios y trámites
            DibujarSeccionServicios(doc, servicios, formatearFechaServicio, formatearMoneda);

            // 4. Gestiones
            DibujarSeccionGestiones(doc, atenciones);

            // 5. Encabezados (páginas 2+) y pies de página (Página X de Y)
            EstamparEncabezadosYPies(doc);

            return CompilarPdf(doc);
        }

        private static void DibujarEncabezadoPrincipal(PdfDocBuilder doc, DataRow cliente, string resumenFiltros)
        {
            float bannerH = 48f;
            float top = doc.Y;
            DibujarRect(doc.Actual, MarginL, top - bannerH, ContentW, bannerH, "0.07 0.22 0.56", "0.07 0.22 0.56");

            float textLeft = MarginL + 14f;
            if (doc.LogoJpeg != null && doc.LogoW > 0 && doc.LogoH > 0)
            {
                float maxH = 30f;
                float drawW = doc.LogoW * (maxH / doc.LogoH);
                if (drawW > 90f) { drawW = 90f; maxH = doc.LogoH * (90f / doc.LogoW); }
                float logoX = MarginL + 12f;
                float logoY = top - bannerH + (bannerH - maxH) / 2f;
                DibujarRect(doc.Actual, logoX - 3f, logoY - 2f, drawW + 6f, maxH + 4f, "1 1 1", "1 1 1");
                doc.Actual.AppendFormat(doc.Inv, "q {0:0.##} 0 0 {1:0.##} {2:0.##} {3:0.##} cm /Im1 Do Q\n",
                    drawW, maxH, logoX, logoY);
                textLeft = logoX + drawW + 14f;
            }

            DibujarTexto(doc.Actual, textLeft, top - 21f, "F2", 14f, "1 1 1", "REPORTE CLIENTE 360");
            DibujarTexto(doc.Actual, textLeft, top - 35f, "F1", 8f, "0.86 0.91 1",
                Truncar("Fecha de emision: " + doc.FechaEmisionTexto + "   |   " + Limpiar(resumenFiltros), 78));

            doc.Y = top - bannerH - 10f;

            // Caja de datos del cliente
            string nombre = Limpiar(cliente["Nombre"]);
            string ident = Limpiar(cliente["Identificacion"]);
            string correo = Limpiar(cliente["Correo"]);
            string telefono = Limpiar(cliente["Telefono"]);
            string direccion = Limpiar(cliente["Direccion"]);

            var dirLineas = EnvolverTexto(direccion, 48);
            float boxH = 58f + Math.Max(1, dirLineas.Count) * 11f;
            float boxTop = doc.Y;

            DibujarRect(doc.Actual, MarginL, boxTop - boxH, ContentW, boxH, "0.97 0.98 1", "0.80 0.85 0.94");
            DibujarRect(doc.Actual, MarginL, boxTop - 18f, ContentW, 18f, "0.91 0.94 0.99", "0.80 0.85 0.94");
            DibujarTexto(doc.Actual, MarginL + 10f, boxTop - 12.5f, "F2", 8.5f, "0.06 0.14 0.49",
                "DATOS DEL CLIENTE (#" + doc.ClienteId + ")");

            float col1X = MarginL + 10f;
            float col2X = MarginL + 275f;
            float rowY = boxTop - 31f;

            DibujarCampo(doc.Actual, col1X, rowY, "Cliente:", Truncar(nombre, 40));
            DibujarCampo(doc.Actual, col2X, rowY, "Identificacion:", Truncar(ident, 30));
            rowY -= 14f;
            DibujarCampo(doc.Actual, col1X, rowY, "Correo:", Truncar(correo, 40));
            DibujarCampo(doc.Actual, col2X, rowY, "Telefono:", Truncar(telefono, 30));
            rowY -= 14f;
            DibujarTexto(doc.Actual, col1X, rowY, "F2", 7.8f, "0.25 0.32 0.56", "Direccion:");
            for (int i = 0; i < dirLineas.Count; i++)
                DibujarTexto(doc.Actual, col1X + 48f, rowY - i * 11f, "F1", 7.8f, "0.08 0.12 0.22", dirLineas[i]);

            doc.Y = boxTop - boxH - 12f;
        }

        private static void DibujarResumenFinanciero(PdfDocBuilder doc, string facturado, string pagado, string pendiente)
        {
            float cardW = (ContentW - 16f) / 3f;
            float cardH = 42f;
            float top = doc.Y;

            DibujarTarjetaFinanciera(doc.Actual, MarginL, top, cardW, cardH, "TOTAL FACTURADO", Limpiar(facturado), "0.07 0.22 0.56");
            DibujarTarjetaFinanciera(doc.Actual, MarginL + cardW + 8f, top, cardW, cardH, "TOTAL PAGADO", Limpiar(pagado), "0.06 0.54 0.35");
            DibujarTarjetaFinanciera(doc.Actual, MarginL + (cardW + 8f) * 2f, top, cardW, cardH, "PENDIENTE DE COBRO", Limpiar(pendiente), "0.71 0.33 0.04");

            doc.Y = top - cardH - 16f;
        }

        private static void DibujarTarjetaFinanciera(StringBuilder sb, float x, float top, float w, float h, string titulo, string valor, string acentoRgb)
        {
            DibujarRect(sb, x, top - h, w, h, "1 1 1", "0.80 0.85 0.94");
            DibujarRect(sb, x, top - h, 3.5f, h, acentoRgb, acentoRgb);
            DibujarTexto(sb, x + 10f, top - 14f, "F2", 7f, "0.33 0.40 0.58", titulo);
            DibujarTexto(sb, x + 10f, top - 31f, "F2", 12f, acentoRgb, Truncar(valor, 22));
        }

        private static void DibujarSeccionServicios(
            PdfDocBuilder doc,
            DataTable servicios,
            Func<object, string> formatearFecha,
            Func<object, string> formatearMoneda)
        {
            int count = servicios == null ? 0 : servicios.Rows.Count;
            AsegurarEspacio(doc, 54f);
            DibujarTituloSeccion(doc, "SERVICIOS Y TRAMITES", count + (count == 1 ? " registro" : " registros"));

            if (count == 0)
            {
                DibujarCajaVacia(doc, "Sin servicios ni tramites registrados.");
                return;
            }

            float[] cols = { 76f, 223f, 84f, 70f, 70f };
            string[] hdrs = { "FECHA", "SERVICIO / TRAMITE", "ESTADO", "VALOR", "SALDO" };
            bool[] rightAlign = { false, false, false, true, true };

            DibujarEncabezadoTabla(doc, cols, hdrs, rightAlign);

            for (int r = 0; r < count; r++)
            {
                DataRow row = servicios.Rows[r];
                string fecha = Limpiar(formatearFecha(row["Fecha"]));
                string servicio = Limpiar(row["Servicio"]);
                string estado = Limpiar(row["Estado"]);
                string valor = Limpiar(formatearMoneda(row["Valor"]));
                string saldo = Limpiar(formatearMoneda(row["Saldo"]));

                var lineasServ = EnvolverTexto(servicio, 44);
                var lineasEst = EnvolverTexto(estado, 15);
                int maxLineas = Math.Max(1, Math.Max(lineasServ.Count, lineasEst.Count));
                float rowH = Math.Max(18f, 8f + maxLineas * 10.5f);

                if (doc.Y - rowH < BottomLimit)
                {
                    doc.NuevaPagina(false);
                    DibujarEncabezadoTabla(doc, cols, hdrs, rightAlign);
                }

                string fill = (r % 2 == 1) ? "0.97 0.98 1" : "1 1 1";
                float x = MarginL;
                for (int c = 0; c < cols.Length; c++)
                {
                    DibujarRect(doc.Actual, x, doc.Y - rowH, cols[c], rowH, fill, "0.84 0.88 0.94");
                    x += cols[c];
                }

                float textY = doc.Y - 11.5f;
                DibujarTexto(doc.Actual, MarginL + 5f, textY, "F1", 7.4f, "0.25 0.32 0.45", Truncar(fecha, 16));
                for (int i = 0; i < lineasServ.Count; i++)
                    DibujarTexto(doc.Actual, MarginL + cols[0] + 5f, textY - i * 10.5f, "F2", 7.6f, "0.06 0.14 0.35", lineasServ[i]);

                string estRgb = ColorEstado(estado);
                for (int i = 0; i < lineasEst.Count; i++)
                    DibujarTexto(doc.Actual, MarginL + cols[0] + cols[1] + 5f, textY - i * 10.5f, "F2", 7.2f, estRgb, lineasEst[i]);

                DibujarTextoDerecha(doc.Actual, MarginL + cols[0] + cols[1] + cols[2] + cols[3] - 6f, textY, "F1", 7.6f, "0.08 0.12 0.22", valor);
                DibujarTextoDerecha(doc.Actual, MarginL + ContentW - 6f, textY, "F2", 7.6f,
                    saldo != "$0,00" && saldo != "$0.00" ? "0.71 0.33 0.04" : "0.06 0.54 0.35", saldo);

                doc.Y -= rowH;
            }

            doc.Y -= 14f;
        }

        private static void DibujarSeccionGestiones(PdfDocBuilder doc, DataTable atenciones)
        {
            int count = atenciones == null ? 0 : atenciones.Rows.Count;
            AsegurarEspacio(doc, 60f);
            DibujarTituloSeccion(doc, "GESTIONES", count + (count == 1 ? " registro" : " registros"));

            if (count == 0)
            {
                DibujarCajaVacia(doc, "Sin gestiones registradas.");
                return;
            }

            float[] cols = { 76f, 92f, 155f, 118f, 82f };
            string[] hdrs = { "FECHA", "TIPO", "GESTION / TITULO", "RESPONSABLE", "ESTADO" };
            bool[] rightAlign = { false, false, false, false, false };

            DibujarEncabezadoTabla(doc, cols, hdrs, rightAlign);

            for (int r = 0; r < count; r++)
            {
                DataRow row = atenciones.Rows[r];
                string fecha = Limpiar(row["Fecha"]);
                string origen = Limpiar(row["Origen"]);
                string naturaleza = Limpiar(row["Naturaleza"]);
                string canal = Limpiar(row["Canal / Tipo"]);
                string estado = Limpiar(row["Estado"]);
                string autor = Limpiar(row["Autor"]);
                string contexto = Convert.ToString(row["Contexto / Venta"]).Trim();
                string titulo = Convert.ToString(row["Título"]).Trim();
                string contenido = Convert.ToString(row["Contenido"]).Trim();
                string acuerdos = Convert.ToString(row["Acuerdos"]).Trim();

                string tipoTxt = (naturaleza != "-" ? naturaleza + " - " : "") + canal;
                string tituloTxt = !string.IsNullOrWhiteSpace(titulo) ? titulo : origen;

                var lTipo = EnvolverTexto(tipoTxt, 18);
                var lTit = EnvolverTexto(tituloTxt, 30);
                var lAut = EnvolverTexto(autor, 22);
                int maxRowL = Math.Max(1, Math.Max(lTipo.Count, Math.Max(lTit.Count, lAut.Count)));
                float mainH = Math.Max(18f, 8f + maxRowL * 10f);

                var detLineas = new List<string>();
                if (!string.IsNullOrWhiteSpace(origen) && origen != "-")
                    detLineas.AddRange(EnvolverTexto("Origen: " + origen, 96));
                if (!string.IsNullOrWhiteSpace(contexto))
                    detLineas.AddRange(EnvolverTexto("Contexto: " + contexto, 96));
                if (!string.IsNullOrWhiteSpace(contenido))
                    detLineas.AddRange(EnvolverTexto("Detalle: " + contenido, 96));
                if (!string.IsNullOrWhiteSpace(acuerdos))
                    detLineas.AddRange(EnvolverTexto("Acuerdos: " + acuerdos, 96));

                float detH = detLineas.Count > 0 ? (8f + detLineas.Count * 10f) : 0f;
                float totalBlockH = mainH + detH;

                if (doc.Y - totalBlockH < BottomLimit)
                {
                    if (totalBlockH <= (TopYCont - BottomLimit - 24f))
                    {
                        doc.NuevaPagina(false);
                        DibujarEncabezadoTabla(doc, cols, hdrs, rightAlign);
                    }
                    else if (doc.Y - mainH < BottomLimit)
                    {
                        doc.NuevaPagina(false);
                        DibujarEncabezadoTabla(doc, cols, hdrs, rightAlign);
                    }
                }

                string fill = (r % 2 == 1) ? "0.97 0.98 1" : "1 1 1";
                float x = MarginL;
                for (int c = 0; c < cols.Length; c++)
                {
                    DibujarRect(doc.Actual, x, doc.Y - mainH, cols[c], mainH, fill, "0.84 0.88 0.94");
                    x += cols[c];
                }

                float textY = doc.Y - 11.5f;
                DibujarTexto(doc.Actual, MarginL + 5f, textY, "F1", 7.2f, "0.25 0.32 0.45", Truncar(fecha, 16));
                for (int i = 0; i < lTipo.Count; i++)
                    DibujarTexto(doc.Actual, MarginL + cols[0] + 5f, textY - i * 10f, "F1", 7.2f, "0.10 0.16 0.30", lTipo[i]);
                for (int i = 0; i < lTit.Count; i++)
                    DibujarTexto(doc.Actual, MarginL + cols[0] + cols[1] + 5f, textY - i * 10f, "F2", 7.4f, "0.06 0.14 0.35", lTit[i]);
                for (int i = 0; i < lAut.Count; i++)
                    DibujarTexto(doc.Actual, MarginL + cols[0] + cols[1] + cols[2] + 5f, textY - i * 10f, "F1", 7.2f, "0.15 0.22 0.35", lAut[i]);
                DibujarTexto(doc.Actual, MarginL + cols[0] + cols[1] + cols[2] + cols[3] + 5f, textY, "F2", 7.2f, ColorEstado(estado), Truncar(estado, 16));

                doc.Y -= mainH;

                if (detLineas.Count > 0)
                {
                    int idx = 0;
                    while (idx < detLineas.Count)
                    {
                        float disp = doc.Y - BottomLimit;
                        int caben = Math.Max(1, (int)((disp - 8f) / 10f));
                        if (disp < 20f)
                        {
                            doc.NuevaPagina(false);
                            DibujarEncabezadoTabla(doc, cols, hdrs, rightAlign);
                            disp = doc.Y - BottomLimit;
                            caben = Math.Max(1, (int)((disp - 8f) / 10f));
                        }
                        int tomar = Math.Min(detLineas.Count - idx, caben);
                        float hBloque = 8f + tomar * 10f;
                        DibujarRect(doc.Actual, MarginL, doc.Y - hBloque, ContentW, hBloque, "0.98 0.99 1", "0.84 0.88 0.94");
                        for (int k = 0; k < tomar; k++)
                            DibujarTexto(doc.Actual, MarginL + 12f, doc.Y - 11f - k * 10f, "F1", 7.2f, "0.24 0.30 0.42", detLineas[idx + k]);
                        doc.Y -= hBloque;
                        idx += tomar;
                    }
                }
            }
        }

        private static void EstamparEncabezadosYPies(PdfDocBuilder doc)
        {
            int total = doc.Paginas.Count;
            for (int i = 0; i < total; i++)
            {
                var p = doc.Paginas[i];
                if (i > 0)
                {
                    float hdrY = PageH - 34f;
                    DibujarTexto(p, MarginL, hdrY, "F2", 8f, "0.07 0.22 0.56", "REPORTE CLIENTE 360");
                    DibujarTextoDerecha(p, MarginL + ContentW, hdrY, "F1", 8f, "0.35 0.42 0.56", doc.ClienteHeaderCorto);
                    DibujarLinea(p, MarginL, hdrY - 5f, MarginL + ContentW, hdrY - 5f, "0.80 0.85 0.94");
                }

                float ftrY = 26f;
                DibujarLinea(p, MarginL, ftrY + 11f, MarginL + ContentW, ftrY + 11f, "0.80 0.85 0.94");
                DibujarTexto(p, MarginL, ftrY, "F1", 7.5f, "0.38 0.45 0.58",
                    "Emitido: " + doc.FechaEmisionTexto + "   |   Documento: Cliente 360 #" + doc.ClienteId);
                DibujarTextoDerecha(p, MarginL + ContentW, ftrY, "F2", 7.5f, "0.25 0.32 0.48",
                    "Pagina " + (i + 1) + " de " + total);
            }
        }

        private static void DibujarTituloSeccion(PdfDocBuilder doc, string titulo, string badge)
        {
            DibujarTexto(doc.Actual, MarginL, doc.Y - 11f, "F2", 10.5f, "0.07 0.22 0.56", titulo);
            if (!string.IsNullOrWhiteSpace(badge))
                DibujarTextoDerecha(doc.Actual, MarginL + ContentW, doc.Y - 11f, "F1", 8f, "0.35 0.42 0.56", badge);
            DibujarLinea(doc.Actual, MarginL, doc.Y - 15f, MarginL + ContentW, doc.Y - 15f, "0.07 0.22 0.56");
            doc.Y -= 22f;
        }

        private static void DibujarEncabezadoTabla(PdfDocBuilder doc, float[] cols, string[] hdrs, bool[] rightAlign)
        {
            float h = 19f;
            float x = MarginL;
            for (int i = 0; i < cols.Length; i++)
            {
                DibujarRect(doc.Actual, x, doc.Y - h, cols[i], h, "0.91 0.94 0.99", "0.76 0.82 0.92");
                if (rightAlign[i])
                    DibujarTextoDerecha(doc.Actual, x + cols[i] - 6f, doc.Y - 12.5f, "F2", 7.2f, "0.07 0.20 0.49", hdrs[i]);
                else
                    DibujarTexto(doc.Actual, x + 5f, doc.Y - 12.5f, "F2", 7.2f, "0.07 0.20 0.49", hdrs[i]);
                x += cols[i];
            }
            doc.Y -= h;
        }

        private static void DibujarCajaVacia(PdfDocBuilder doc, string mensaje)
        {
            float h = 24f;
            DibujarRect(doc.Actual, MarginL, doc.Y - h, ContentW, h, "0.98 0.99 1", "0.84 0.88 0.94");
            DibujarTexto(doc.Actual, MarginL + 10f, doc.Y - 15f, "F1", 8f, "0.42 0.48 0.60", mensaje);
            doc.Y -= (h + 12f);
        }

        private static void AsegurarEspacio(PdfDocBuilder doc, float requerido)
        {
            if (doc.Y - requerido < BottomLimit)
                doc.NuevaPagina(false);
        }

        private static string ColorEstado(string estado)
        {
            string e = (estado ?? string.Empty).ToUpperInvariant();
            if (e.Contains("RESUELT") || e.Contains("PAGAD") || e.Contains("VALIDAD") || e.Contains("PROCESAD"))
                return "0.06 0.48 0.30";
            if (e.Contains("PEND") || e.Contains("SEGUIMIENTO"))
                return "0.68 0.36 0.04";
            if (e.Contains("RECHAZ") || e.Contains("ANUL"))
                return "0.70 0.14 0.12";
            return "0.18 0.26 0.46";
        }

        private static void DibujarCampo(StringBuilder sb, float x, float y, string etiqueta, string valor)
        {
            DibujarTexto(sb, x, y, "F2", 7.8f, "0.25 0.32 0.56", etiqueta);
            DibujarTexto(sb, x + 64f, y, "F1", 7.8f, "0.08 0.12 0.22", valor);
        }

        private static void DibujarRect(StringBuilder sb, float x, float y, float w, float h, string fillRgb, string strokeRgb)
        {
            sb.AppendFormat(CultureInfo.InvariantCulture, "{0} rg {1} RG 0.5 w {2:0.##} {3:0.##} {4:0.##} {5:0.##} re B\n",
                fillRgb, strokeRgb, x, y, w, h);
        }

        private static void DibujarLinea(StringBuilder sb, float x1, float y1, float x2, float y2, string rgb)
        {
            sb.AppendFormat(CultureInfo.InvariantCulture, "{0} RG 0.7 w {1:0.##} {2:0.##} m {3:0.##} {4:0.##} l S\n",
                rgb, x1, y1, x2, y2);
        }

        private static void DibujarTexto(StringBuilder sb, float x, float y, string font, float size, string rgb, string texto)
        {
            sb.AppendFormat(CultureInfo.InvariantCulture, "BT /{0} {1:0.##} Tf {2} rg {3:0.##} {4:0.##} Td ({5}) Tj ET\n",
                font, size, rgb, x, y, EscaparPdf(texto));
        }

        private static void DibujarTextoDerecha(StringBuilder sb, float rightX, float y, string font, float size, string rgb, string texto)
        {
            float anchoEst = (texto ?? string.Empty).Length * size * (font == "F2" ? 0.52f : 0.48f);
            DibujarTexto(sb, Math.Max(MarginL, rightX - anchoEst), y, font, size, rgb, texto);
        }

        private static List<string> EnvolverTexto(string texto, int maxChars)
        {
            var res = new List<string>();
            string limpio = (texto ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
            if (string.IsNullOrEmpty(limpio)) { res.Add("-"); return res; }
            while (limpio.Length > maxChars)
            {
                int corte = limpio.LastIndexOf(' ', maxChars);
                if (corte <= 0) corte = maxChars;
                res.Add(limpio.Substring(0, corte).Trim());
                limpio = limpio.Substring(corte).Trim();
            }
            if (limpio.Length > 0) res.Add(limpio);
            return res;
        }

        private static void CargarLogoJpeg(string rutaLogoFisica, out byte[] jpegBytes, out int width, out int height)
        {
            jpegBytes = null;
            width = 0;
            height = 0;
            if (string.IsNullOrWhiteSpace(rutaLogoFisica) || !File.Exists(rutaLogoFisica)) return;
            try
            {
                using (var src = new Bitmap(rutaLogoFisica))
                using (var rgb = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb))
                using (var g = Graphics.FromImage(rgb))
                using (var ms = new MemoryStream())
                {
                    g.Clear(Color.White);
                    g.DrawImage(src, 0, 0, src.Width, src.Height);
                    rgb.Save(ms, ImageFormat.Jpeg);
                    jpegBytes = ms.ToArray();
                    width = src.Width;
                    height = src.Height;
                }
            }
            catch
            {
                jpegBytes = null;
            }
        }

        private static byte[] CompilarPdf(PdfDocBuilder doc)
        {
            Encoding enc = Encoding.GetEncoding(1252);
            bool tieneLogo = doc.LogoJpeg != null && doc.LogoJpeg.Length > 0;
            int font1Id = 3 + doc.Paginas.Count * 2;
            int font2Id = font1Id + 1;
            int imgId = tieneLogo ? font2Id + 1 : 0;
            int totalObjs = (tieneLogo ? imgId : font2Id) + 1;

            byte[][] objetos = new byte[totalObjs][];
            objetos[1] = enc.GetBytes("<< /Type /Catalog /Pages 2 0 R >>");
            string hijos = string.Join(" ", Enumerable.Range(0, doc.Paginas.Count).Select(i => (3 + i * 2) + " 0 R"));
            objetos[2] = enc.GetBytes("<< /Type /Pages /Kids [" + hijos + "] /Count " + doc.Paginas.Count + " >>");

            string xobjRes = tieneLogo ? (" /XObject << /Im1 " + imgId + " 0 R >>") : string.Empty;
            for (int i = 0; i < doc.Paginas.Count; i++)
            {
                int paginaId = 3 + i * 2;
                int contenidoId = paginaId + 1;
                objetos[paginaId] = enc.GetBytes(string.Format(CultureInfo.InvariantCulture,
                    "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0:0} {1:0}] /Resources << /Font << /F1 {2} 0 R /F2 {3} 0 R >>{4} >> /Contents {5} 0 R >>",
                    PageW, PageH, font1Id, font2Id, xobjRes, contenidoId));
                byte[] flujo = enc.GetBytes(doc.Paginas[i].ToString());
                objetos[contenidoId] = Combinar(enc.GetBytes("<< /Length " + flujo.Length + " >>\nstream\n"), flujo, enc.GetBytes("\nendstream"));
            }

            objetos[font1Id] = enc.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
            objetos[font2Id] = enc.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");
            if (tieneLogo)
            {
                objetos[imgId] = Combinar(
                    enc.GetBytes(string.Format(CultureInfo.InvariantCulture,
                        "<< /Type /XObject /Subtype /Image /Width {0} /Height {1} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {2} >>\nstream\n",
                        doc.LogoW, doc.LogoH, doc.LogoJpeg.Length)),
                    doc.LogoJpeg,
                    enc.GetBytes("\nendstream"));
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

        private static string EscaparPdf(string s)
        {
            return (s ?? string.Empty).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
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

        private static string Limpiar(object valor)
        {
            string txt = Convert.ToString(valor);
            if (string.IsNullOrWhiteSpace(txt)) return "-";
            return txt.Replace("\r", " ").Replace("\n", " ").Trim();
        }

        private static string Truncar(string txt, int max)
        {
            if (string.IsNullOrEmpty(txt)) return string.Empty;
            return txt.Length <= max ? txt : txt.Substring(0, max - 2) + "..";
        }
    }
}
