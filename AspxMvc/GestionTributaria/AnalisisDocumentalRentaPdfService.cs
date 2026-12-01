using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Genera el reporte PDF en formato Excel ("1. DIAGNOSTICO RENTA-ISD SOCIEDADES")
    /// para Pestaña 1 (Declaración SRI) y Pestaña 2 (Análisis y Ajustes), en orientación horizontal.
    /// </summary>
    public static class AnalisisDocumentalRentaPdfService
    {
        private const float PageW = 842f;
        private const float PageH = 595f;
        private const float MarginL = 28f;
        private const float MarginR = 28f;
        private const float ContentW = PageW - MarginL - MarginR;

        public static byte[] GenerarPdf(
            MatrizAnalisisRentaDto matriz,
            string rucContribuyente,
            string razonSocial,
            string servicioNombre,
            string analistaNombre)
        {
            if (matriz == null) throw new ArgumentNullException(nameof(matriz));

            var inv = CultureInfo.InvariantCulture;
            var paginas = new List<StringBuilder>();
            var sb = NuevaPagina(paginas);
            float y = PageH - 28f;

            // Banner Turquesa + Versión
            y = DibujarEncabezadoExcel(sb, y, razonSocial, rucContribuyente, servicioNombre, matriz.Periodos, analistaNombre);

            // 1. DECLARACIÓN SRI (Matriz consolidada multi-ejercicio)
            y = DibujarTituloSeccion(sb, y, "1. DECLARACION SRI (VALORES ORIGINALES EXTRAIDOS)");
            y = DibujarMatrizExcel(paginas, ref sb, y, matriz, false, inv);

            // 2. ANÁLISIS Y AJUSTES (Nueva página para comparativo SRI vs Ajustado)
            sb = NuevaPagina(paginas);
            y = PageH - 28f;
            y = DibujarEncabezadoExcel(sb, y, razonSocial, rucContribuyente, servicioNombre, matriz.Periodos, analistaNombre);
            y = DibujarTituloSeccion(sb, y, "2. ANALISIS Y AJUSTES (COMPARATIVO SRI VS ANALISTA)");
            y = DibujarMatrizExcel(paginas, ref sb, y, matriz, true, inv);

            // Trazabilidad documental
            if (y < 110f)
            {
                sb = NuevaPagina(paginas);
                y = PageH - 36f;
            }
            y -= 8f;
            DibujarTexto(sb, MarginL, y, "F2", 8.5f, "0.05 0.09 0.16", "DECLARACIONES CARGADAS:");
            y -= 13f;
            if (matriz.DocumentosPorAnio.Count == 0)
            {
                DibujarTexto(sb, MarginL, y, "F1", 7.5f, "0.28 0.33 0.41", "Sin declaraciones PDF cargadas.");
            }
            else
            {
                foreach (var d in matriz.DocumentosPorAnio.Values.OrderBy(x => x.AnioFiscal))
                {
                    if (y < 36f)
                    {
                        sb = NuevaPagina(paginas);
                        y = PageH - 36f;
                    }
                    string docLine = string.Format(inv, "{0}: {1} | {2} | Form: {3} | Serial: {4} | Estado: {5}",
                        d.AnioFiscal, Limpiar(d.NombreArchivo), Limpiar(d.TipoDeclaracion),
                        Limpiar(d.TipoFormulario), Limpiar(d.NumeroSerial), Limpiar(d.EstadoValidacion));
                    DibujarTexto(sb, MarginL, y, "F1", 7.2f, "0.10 0.15 0.22", Truncar(docLine, 125));
                    y -= 11f;
                }
            }

            return CompilarPdf(paginas);
        }

        private static StringBuilder NuevaPagina(List<StringBuilder> paginas)
        {
            var sb = new StringBuilder();
            paginas.Add(sb);
            return sb;
        }

        private static float DibujarEncabezadoExcel(
            StringBuilder sb, float y, string razonSocial, string ruc,
            string servicioNombre, List<int> periodos, string analista)
        {
            float bannerH = 26f;
            DibujarRect(sb, MarginL, y - bannerH, ContentW, bannerH, "0.00 0.60 0.80", "0.00 0.48 0.64");
            DibujarTexto(sb, MarginL + 10f, y - 17f, "F2", 9.5f, "1 1 1",
                "LEVANTAMIENTO DE LA INFORMACION REPORTADA EN LA DECLARACION DE IMPUESTO A LA RENTA");
            DibujarTexto(sb, MarginL + ContentW - 76f, y - 17f, "F2", 9.0f, "1 1 1", "VERSION 2.0");
            y -= bannerH + 4f;

            float razonH = 18f;
            DibujarRect(sb, MarginL, y - razonH, ContentW, razonH, "0.85 0.85 0.85", "0.28 0.33 0.41");
            DibujarTexto(sb, MarginL + 8f, y - 12.5f, "F2", 8.0f, "0 0 0",
                "RAZON SOCIAL: " + Truncar(Limpiar(razonSocial), 95));
            y -= razonH;

            float metaH = 16f;
            DibujarRect(sb, MarginL, y - metaH, ContentW, metaH, "0.97 0.98 0.99", "0.28 0.33 0.41");
            string periodosTxt = periodos != null && periodos.Count > 0 ? string.Join(", ", periodos) : "-";
            string metaTxt = string.Format(CultureInfo.InvariantCulture,
                "RUC: {0}  |  SERVICIO: {1}  |  EJERCICIOS: {2}  |  ANALISTA: {3}  |  FECHA: {4:dd/MM/yyyy HH:mm}",
                Limpiar(ruc), Truncar(Limpiar(servicioNombre), 28), periodosTxt, Truncar(Limpiar(analista), 24), DateTime.Now);
            DibujarTexto(sb, MarginL + 8f, y - 11f, "F1", 7.2f, "0.06 0.09 0.16", Truncar(metaTxt, 130));
            return y - metaH - 8f;
        }

        private static float DibujarTituloSeccion(StringBuilder sb, float y, string titulo)
        {
            DibujarTexto(sb, MarginL, y, "F2", 8.5f, "0.00 0.48 0.64", titulo);
            return y - 10f;
        }

        private static float DibujarMatrizExcel(
            List<StringBuilder> paginas, ref StringBuilder sb, float y,
            MatrizAnalisisRentaDto matriz, bool modoAnalisis, CultureInfo inv)
        {
            var anios = matriz.Periodos.Count > 0 ? matriz.Periodos : new List<int> { DateTime.Today.Year };
            float casW = 44f;
            float yearAreaW = Math.Min(ContentW * 0.56f, anios.Count * (modoAnalisis ? 128f : 78f));
            float conceptW = ContentW - casW - yearAreaW;
            if (conceptW < 210f)
            {
                conceptW = 210f;
                yearAreaW = ContentW - casW - conceptW;
            }
            float perYearW = yearAreaW / anios.Count;

            Action<StringBuilder, float> drawHeader = (target, topY) =>
            {
                float hdrH = 18f;
                DibujarRect(target, MarginL, topY - hdrH, conceptW, hdrH, "0.00 0.60 0.80", "0.06 0.09 0.16");
                DibujarTexto(target, MarginL + 6f, topY - 12.5f, "F2", 7.5f, "1 1 1", "CONCEPTO");
                DibujarRect(target, MarginL + conceptW, topY - hdrH, casW, hdrH, "0.00 0.60 0.80", "0.06 0.09 0.16");
                DibujarTexto(target, MarginL + conceptW + 5f, topY - 12.5f, "F2", 7.2f, "1 1 1", "CASILLA");
                for (int i = 0; i < anios.Count; i++)
                {
                    float x = MarginL + conceptW + casW + i * perYearW;
                    DibujarRect(target, x, topY - hdrH, perYearW, hdrH, "0.00 0.60 0.80", "0.06 0.09 0.16");
                    string hdrTxt = modoAnalisis ? (anios[i] + " (SRI / Aj. / Dif.)") : anios[i].ToString(inv);
                    DibujarTexto(target, x + 5f, topY - 12.5f, "F2", 7.0f, "1 1 1", Truncar(hdrTxt, 24));
                }
            };

            drawHeader(sb, y);
            y -= 18f;

            float rowH = 14f;
            foreach (var f in matriz.Filas)
            {
                string secHdr = f.Casillero == "862"
                    ? "(-) CREDITO TRIBUTARIO GENERADO POR IMPUESTO A LA SALIDA DE DIVISAS"
                    : (f.Casillero == "401" ? "INFORMACION DECLARACION MICROEMPRESAS" : null);

                if (!string.IsNullOrEmpty(secHdr))
                {
                    if (y - rowH < 36f)
                    {
                        sb = NuevaPagina(paginas);
                        y = PageH - 32f;
                        drawHeader(sb, y);
                        y -= 18f;
                    }
                    DibujarRect(sb, MarginL, y - rowH, ContentW, rowH, "1 1 1", "0.06 0.09 0.16");
                    DibujarTexto(sb, MarginL + 6f, y - 10f, "F2", 7.2f, "0 0 0", secHdr);
                    y -= rowH;
                }

                if (y - rowH < 36f)
                {
                    sb = NuevaPagina(paginas);
                    y = PageH - 32f;
                    drawHeader(sb, y);
                    y -= 18f;
                }

                string fillRgb = ColorFilaExcel(f.Casillero, f.EsCalculado);
                string font = (f.Casillero == "857" || f.Casillero == "861" || f.Casillero == "866" || f.Casillero == "870" || f.EsCalculado) ? "F2" : "F1";
                int maxDescChars = Math.Max(36, (int)(conceptW / 4.1f));

                DibujarRect(sb, MarginL, y - rowH, conceptW, rowH, fillRgb, "0.28 0.33 0.41");
                DibujarTexto(sb, MarginL + 5f, y - 10f, font, 6.8f, "0 0 0", Truncar(Limpiar(f.Descripcion), maxDescChars));

                DibujarRect(sb, MarginL + conceptW, y - rowH, casW, rowH, fillRgb, "0.28 0.33 0.41");
                DibujarTexto(sb, MarginL + conceptW + 12f, y - 10f, "F2", 7.0f, "0 0 0", Limpiar(f.Casillero));

                for (int i = 0; i < anios.Count; i++)
                {
                    float x = MarginL + conceptW + casW + i * perYearW;
                    DibujarRect(sb, x, y - rowH, perYearW, rowH, fillRgb, "0.28 0.33 0.41");
                    f.PorAnio.TryGetValue(anios[i], out var c);
                    string cellTxt;
                    if (c == null || c.OrigenDato == "NO_APLICA_ANIO")
                        cellTxt = "N/A";
                    else if (!modoAnalisis)
                        cellTxt = c.RequiereRevision ? "Pend." : (c.ValorDeclarado.HasValue ? c.ValorDeclarado.Value.ToString("N2", inv) : "-");
                    else
                    {
                        string s1 = c.ValorDeclarado.HasValue ? c.ValorDeclarado.Value.ToString("N2", inv) : "-";
                        string s2 = c.ValorAjustado.HasValue ? c.ValorAjustado.Value.ToString("N2", inv) : "-";
                        string s3 = c.Diferencia.HasValue ? c.Diferencia.Value.ToString("N2", inv) : "-";
                        cellTxt = s1 + " | " + s2 + " | " + s3;
                    }
                    DibujarTexto(sb, x + 5f, y - 10f, font, 6.6f, "0 0 0", Truncar(cellTxt, 26));
                }

                y -= rowH;
            }

            // Fila final gris: VALOR QUE SE CONSIDERA COMO CREDITO TRIBUTARIO
            if (y - 16f < 34f)
            {
                sb = NuevaPagina(paginas);
                y = PageH - 32f;
            }
            float sumH = 16f;
            DibujarRect(sb, MarginL, y - sumH, conceptW + casW, sumH, "0.85 0.85 0.85", "0.06 0.09 0.16");
            DibujarTexto(sb, MarginL + 5f, y - 11f, "F2", 7.2f, "0 0 0", "VALOR QUE SE CONSIDERA COMO CREDITO TRIBUTARIO");
            for (int i = 0; i < anios.Count; i++)
            {
                float x = MarginL + conceptW + casW + i * perYearW;
                DibujarRect(sb, x, y - sumH, perYearW, sumH, "0.85 0.85 0.85", "0.06 0.09 0.16");
                matriz.ResumenPorAnio.TryGetValue(anios[i], out var r);
                string val = r == null ? "-" : (modoAnalisis
                    ? string.Format(inv, "{0:N2} | {1:N2} | {2:N2}", r.SaldoFavorDeclarado, r.SaldoFavorCalculado, r.DiferenciaSaldoFavor)
                    : r.SaldoFavorDeclarado.ToString("N2", inv));
                DibujarTexto(sb, x + 5f, y - 11f, "F2", 6.8f, "0 0 0", Truncar(val, 26));
            }
            return y - sumH - 8f;
        }

        private static string ColorFilaExcel(string casillero, bool esCalculado)
        {
            if (casillero == "857" || casillero == "866") return "1.00 0.75 0.00";
            if (casillero == "861") return "1.00 1.00 0.60";
            if (casillero == "870") return "0.57 0.82 0.31";
            return esCalculado ? "0.95 0.96 0.98" : "1.00 1.00 1.00";
        }

        private static void DibujarRect(StringBuilder sb, float x, float y, float w, float h, string fillRgb, string strokeRgb)
        {
            var inv = CultureInfo.InvariantCulture;
            sb.AppendFormat(inv, "{0} rg {1} RG 0.6 w {2:0.##} {3:0.##} {4:0.##} {5:0.##} re B\n",
                fillRgb, strokeRgb, x, y, w, h);
        }

        private static void DibujarTexto(StringBuilder sb, float x, float y, string font, float size, string rgb, string texto)
        {
            var inv = CultureInfo.InvariantCulture;
            sb.AppendFormat(inv, "BT /{0} {1:0.##} Tf {2} rg {3:0.##} {4:0.##} Td ({5}) Tj ET\n",
                font, size, rgb, x, y, EscaparPdf(texto));
        }

        private static byte[] CompilarPdf(List<StringBuilder> paginas)
        {
            Encoding enc = Encoding.GetEncoding(1252);
            int font1Id = 3 + paginas.Count * 2;
            int font2Id = font1Id + 1;
            byte[][] objetos = new byte[font2Id + 1][];
            objetos[1] = enc.GetBytes("<< /Type /Catalog /Pages 2 0 R >>");
            string hijos = string.Join(" ", Enumerable.Range(0, paginas.Count).Select(i => (3 + i * 2) + " 0 R"));
            objetos[2] = enc.GetBytes("<< /Type /Pages /Kids [" + hijos + "] /Count " + paginas.Count + " >>");

            for (int i = 0; i < paginas.Count; i++)
            {
                int paginaId = 3 + i * 2;
                int contenidoId = paginaId + 1;
                objetos[paginaId] = enc.GetBytes(string.Format(CultureInfo.InvariantCulture,
                    "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0:0} {1:0}] /Resources << /Font << /F1 {2} 0 R /F2 {3} 0 R >> >> /Contents {4} 0 R >>",
                    PageW, PageH, font1Id, font2Id, contenidoId));
                byte[] flujo = enc.GetBytes(paginas[i].ToString());
                objetos[contenidoId] = Combinar(enc.GetBytes("<< /Length " + flujo.Length + " >>\nstream\n"), flujo, enc.GetBytes("\nendstream"));
            }
            objetos[font1Id] = enc.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
            objetos[font2Id] = enc.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");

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

        private static string Limpiar(string txt)
        {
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
