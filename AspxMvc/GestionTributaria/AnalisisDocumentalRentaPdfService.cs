using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Genera el reporte PDF profesional del Análisis Documental de Renta Empresas
    /// (Pestaña 1: Declaración SRI + Pestaña 2: Análisis, Ajustes, Diferencias y Observaciones).
    /// </summary>
    public static class AnalisisDocumentalRentaPdfService
    {
        public static byte[] GenerarPdf(
            MatrizAnalisisRentaDto matriz,
            string rucContribuyente,
            string razonSocial,
            string servicioNombre,
            string analistaNombre)
        {
            if (matriz == null) throw new ArgumentNullException(nameof(matriz));

            var lineas = new List<string>();
            var inv = CultureInfo.InvariantCulture;
            string periodosTxt = matriz.Periodos.Count > 0 ? string.Join(", ", matriz.Periodos) : "Sin períodos";

            lineas.Add("CRM NUMEROS - ANALISIS DOCUMENTAL DE IMPUESTO A LA RENTA");
            lineas.Add("================================================================================");
            lineas.Add("Contribuyente: " + Limpiar(razonSocial) + " | RUC: " + Limpiar(rucContribuyente));
            lineas.Add("Servicio: " + Limpiar(servicioNombre) + " | Origen: " + (matriz.OrigenTipo == "ORDEN" ? "Orden #" : "Preanalisis #") + matriz.OrigenId);
            lineas.Add("Ejercicios fiscales: " + periodosTxt);
            lineas.Add("Analista: " + Limpiar(analistaNombre) + " | Fecha generacion: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm", inv));
            lineas.Add("--------------------------------------------------------------------------------");
            lineas.Add("1. DECLARACIONES CARGADAS (TRAZABILIDAD DOCUMENTAL)");

            if (matriz.DocumentosPorAnio.Count == 0)
            {
                lineas.Add("   No se han cargado declaraciones PDF.");
            }
            else
            {
                foreach (var kv in matriz.DocumentosPorAnio.OrderBy(x => x.Key))
                {
                    var d = kv.Value;
                    lineas.Add(string.Format(inv, "   - {0}: {1} | {2} | Form: {3} | Serial: {4} | Estado: {5}",
                        d.AnioFiscal, Limpiar(d.NombreArchivo), Limpiar(d.TipoDeclaracion),
                        Limpiar(d.TipoFormulario), Limpiar(d.NumeroSerial), Limpiar(d.EstadoValidacion)));
                }
            }

            lineas.Add("--------------------------------------------------------------------------------");
            lineas.Add("2. COMPARATIVO POR EJERCICIO: DECLARADO SRI vs ANALISIS Y AJUSTES");

            foreach (int anio in matriz.Periodos)
            {
                lineas.Add("");
                lineas.Add(string.Format(inv, "EJERCICIO FISCAL {0}", anio));
                lineas.Add("Cas. | Concepto                                   | Declarado   | Ajustado    | Dif.");
                lineas.Add("-----+--------------------------------------------+-------------+-------------+----------");

                foreach (var f in matriz.Filas)
                {
                    if (!f.PorAnio.TryGetValue(anio, out var c)) continue;
                    if (c.OrigenDato == "NO_APLICA_ANIO") continue;

                    string decStr = c.ValorDeclarado.HasValue ? c.ValorDeclarado.Value.ToString("N2", inv) : (c.RequiereRevision ? "PEND.REV." : "-");
                    string ajStr = c.ValorAjustado.HasValue ? c.ValorAjustado.Value.ToString("N2", inv) : "-";
                    string difStr = c.Diferencia.HasValue ? c.Diferencia.Value.ToString("N2", inv) : "-";
                    string desc = Truncar(Limpiar(f.Descripcion), 42).PadRight(42);
                    lineas.Add(string.Format(inv, "{0,-4} | {1} | {2,11} | {3,11} | {4,8}",
                        f.Casillero, desc, decStr, ajStr, difStr));

                    if (!string.IsNullOrWhiteSpace(c.Observacion))
                        lineas.Add("       Obs: " + Truncar(Limpiar(c.Observacion), 75) +
                                   (string.IsNullOrWhiteSpace(c.UsuarioModificaNombre) ? "" : " (" + Limpiar(c.UsuarioModificaNombre) + ")"));
                }

                if (matriz.ResumenPorAnio.TryGetValue(anio, out var r))
                {
                    lineas.Add("   RESUMEN " + anio + " -> Saldo favor SRI: USD " + r.SaldoFavorDeclarado.ToString("N2", inv) +
                               " | Saldo favor calculado analisis: USD " + r.SaldoFavorCalculado.ToString("N2", inv) +
                               " | Dif: USD " + r.DiferenciaSaldoFavor.ToString("N2", inv));
                }
            }

            return RenderizarPdfMonoespaciado(lineas);
        }

        private static byte[] RenderizarPdfMonoespaciado(List<string> lineas)
        {
            const int lineasPorPagina = 54;
            var paginas = new List<List<string>>();
            for (int i = 0; i < lineas.Count; i += lineasPorPagina)
                paginas.Add(lineas.Skip(i).Take(lineasPorPagina).ToList());
            if (paginas.Count == 0) paginas.Add(new List<string> { "Sin datos." });

            Encoding enc = Encoding.GetEncoding(1252);
            int fuenteId = 3 + paginas.Count * 2;
            byte[][] objetos = new byte[fuenteId + 1][];
            objetos[1] = enc.GetBytes("<< /Type /Catalog /Pages 2 0 R >>");
            string hijos = string.Join(" ", Enumerable.Range(0, paginas.Count).Select(i => (3 + i * 2) + " 0 R"));
            objetos[2] = enc.GetBytes("<< /Type /Pages /Kids [" + hijos + "] /Count " + paginas.Count + " >>");

            for (int i = 0; i < paginas.Count; i++)
            {
                int paginaId = 3 + i * 2;
                int contenidoId = paginaId + 1;
                objetos[paginaId] = enc.GetBytes("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 " + fuenteId + " 0 R >> >> /Contents " + contenidoId + " 0 R >>");
                var sb = new StringBuilder("BT\n/F1 8 Tf\n36 756 Td\n12 TL\n");
                foreach (string linea in paginas[i])
                    sb.Append('(').Append(EscaparPdf(linea)).Append(") Tj\nT*\n");
                sb.Append("ET");
                byte[] flujo = enc.GetBytes(sb.ToString());
                objetos[contenidoId] = Combinar(enc.GetBytes("<< /Length " + flujo.Length + " >>\nstream\n"), flujo, enc.GetBytes("\nendstream"));
            }
            objetos[fuenteId] = enc.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Courier /Encoding /WinAnsiEncoding >>");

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
