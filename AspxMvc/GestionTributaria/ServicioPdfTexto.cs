using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace AspxMvc.GestionTributaria
{
    internal static class ServicioPdfTexto
    {
        public static byte[] Crear(List<string> lineas)
        {
            const int lineasPorPagina = 50;
            List<List<string>> paginas = new List<List<string>>();
            for (int i = 0; i < lineas.Count; i += lineasPorPagina)
                paginas.Add(lineas.Skip(i).Take(lineasPorPagina).ToList());
            if (paginas.Count == 0) paginas.Add(new List<string> { "Reporte sin datos." });

            Encoding codificacion = Encoding.GetEncoding(1252);
            int fuenteId = 3 + paginas.Count * 2;
            byte[][] objetos = new byte[fuenteId + 1][];
            objetos[1] = codificacion.GetBytes("<< /Type /Catalog /Pages 2 0 R >>");
            string hijos = string.Join(" ", Enumerable.Range(0, paginas.Count).Select(i => (3 + i * 2) + " 0 R"));
            objetos[2] = codificacion.GetBytes("<< /Type /Pages /Kids [" + hijos + "] /Count " + paginas.Count + " >>");
            for (int i = 0; i < paginas.Count; i++)
            {
                int paginaId = 3 + i * 2;
                int contenidoId = paginaId + 1;
                objetos[paginaId] = codificacion.GetBytes("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 " + fuenteId + " 0 R >> >> /Contents " + contenidoId + " 0 R >>");
                StringBuilder contenido = new StringBuilder("BT\n/F1 10 Tf\n45 755 Td\n13 TL\n");
                foreach (string linea in paginas[i])
                    contenido.Append('(').Append(EscaparPdf(linea)).Append(") Tj\nT*\n");
                contenido.Append("ET");
                byte[] flujo = codificacion.GetBytes(contenido.ToString());
                objetos[contenidoId] = Combinar(codificacion.GetBytes("<< /Length " + flujo.Length + " >>\nstream\n"), flujo, codificacion.GetBytes("\nendstream"));
            }
            objetos[fuenteId] = codificacion.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");

            using (MemoryStream salida = new MemoryStream())
            {
                EscribirPdf(salida, codificacion, "%PDF-1.4\n");
                long[] posiciones = new long[objetos.Length];
                for (int i = 1; i < objetos.Length; i++)
                {
                    posiciones[i] = salida.Position;
                    EscribirPdf(salida, codificacion, i + " 0 obj\n");
                    salida.Write(objetos[i], 0, objetos[i].Length);
                    EscribirPdf(salida, codificacion, "\nendobj\n");
                }
                long inicioXref = salida.Position;
                EscribirPdf(salida, codificacion, "xref\n0 " + objetos.Length + "\n0000000000 65535 f \n");
                for (int i = 1; i < objetos.Length; i++)
                    EscribirPdf(salida, codificacion, posiciones[i].ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
                EscribirPdf(salida, codificacion, "trailer\n<< /Size " + objetos.Length + " /Root 1 0 R >>\nstartxref\n" + inicioXref + "\n%%EOF");
                return salida.ToArray();
            }
        }

        private static string EscaparPdf(string texto)
        {
            return (texto ?? string.Empty).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }

        private static byte[] Combinar(params byte[][] partes)
        {
            int tamano = partes.Sum(a => a.Length);
            byte[] resultado = new byte[tamano];
            int posicion = 0;
            foreach (byte[] parte in partes) { System.Buffer.BlockCopy(parte, 0, resultado, posicion, parte.Length); posicion += parte.Length; }
            return resultado;
        }

        private static void EscribirPdf(Stream destino, Encoding codificacion, string texto)
        {
            byte[] datos = codificacion.GetBytes(texto);
            destino.Write(datos, 0, datos.Length);
        }

    }
}
