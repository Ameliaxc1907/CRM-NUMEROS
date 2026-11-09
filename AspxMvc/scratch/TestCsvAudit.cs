using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace TestScript
{
    class Program
    {
        static void Main(string[] args)
        {
            string dir = @"C:\Users\ameli\Desktop\Mayores_Abril_2026_Formato_Alternativo";
            var files = Directory.GetFiles(dir, "*.csv");

            foreach (var f in files)
            {
                Console.WriteLine("\n=======================================================");
                Console.WriteLine("Probando archivo: " + Path.GetFileName(f));
                Console.WriteLine("=======================================================");

                byte[] bytes = File.ReadAllBytes(f);
                string encodingName;
                var lineas = LeerLineasCsv(bytes, out encodingName);
                Console.WriteLine("Codificación: " + encodingName + " | Total líneas: " + lineas.Count);

                char delim = DetectarDelimitador(lineas);
                Console.WriteLine("Delimitador detectado: '" + delim + "'");

                var matriz = new List<string[]>();
                foreach (var l in lineas) matriz.Add(ParsearLineaCsv(l, delim));

                Console.WriteLine("Columnas en cabecera: " + matriz[0].Length);
                Console.WriteLine("Encabezados: " + string.Join(" | ", matriz[0]));

                int colFecha, colDetalle, colDebe, colHaber, colSaldo, colCodigo, colNombre, colRubro;
                int headerRow = DetectarColumnasEncabezado(matriz, out colFecha, out colDetalle, out colDebe, out colHaber, out colSaldo, out colCodigo, out colNombre, out colRubro);

                Console.WriteLine(string.Format("Mapeo: HeaderRow={0}, Fecha={1}, Debe={2}, Haber={3}, Saldo={4}, Cod={5}, Nom={6}, Rubro={7}",
                    headerRow, colFecha, colDebe, colHaber, colSaldo, colCodigo, colNombre, colRubro));

                // Probar extracción de filas
                var cuentas = new Dictionary<string, List<Tuple<DateTime, decimal, decimal, decimal, string>>>();
                int leidas = 0, rechazadas = 0;

                for (int r = headerRow + 1; r < matriz.Count; r++)
                {
                    var fila = matriz[r];
                    if (colFecha < 0 || colFecha >= fila.Length) continue;

                    string textFecha = fila[colFecha];
                    DateTime dt;
                    if (!TryParseFecha(textFecha, out dt))
                    {
                        rechazadas++;
                        continue;
                    }

                    leidas++;
                    string cCod = (colCodigo >= 0 && colCodigo < fila.Length) ? fila[colCodigo].Trim() : "S/C";
                    string cNom = (colNombre >= 0 && colNombre < fila.Length) ? fila[colNombre].Trim() : "Cuenta";
                    string clave = cCod + "|" + cNom;

                    decimal debe = (colDebe >= 0 && colDebe < fila.Length) ? ParseDecimal(fila[colDebe]) : 0m;
                    decimal haber = (colHaber >= 0 && colHaber < fila.Length) ? ParseDecimal(fila[colHaber]) : 0m;
                    decimal saldo = (colSaldo >= 0 && colSaldo < fila.Length) ? ParseDecimal(fila[colSaldo]) : 0m;
                    string det = (colDetalle >= 0 && colDetalle < fila.Length) ? fila[colDetalle].Trim() : "";

                    if (!cuentas.ContainsKey(clave)) cuentas[clave] = new List<Tuple<DateTime, decimal, decimal, decimal, string>>();
                    cuentas[clave].Add(Tuple.Create(dt, debe, haber, saldo, det));
                }

                Console.WriteLine(string.Format("Filas leídas: {0}, Rechazadas: {1}, Cuentas detectadas: {2}", leidas, rechazadas, cuentas.Count));
                foreach (var c in cuentas)
                {
                    Console.WriteLine(string.Format("  - Cuenta: {0} ({1} movs) | Debe: {2:N2} | Haber: {3:N2} | Saldo: {4:N2}",
                        c.Key, c.Value.Count, c.Value.Sum(m => m.Item2), c.Value.Sum(m => m.Item3), c.Value.Last().Item4));
                }
            }
        }

        static List<string> LeerLineasCsv(byte[] buffer, out string encodingName)
        {
            var lineas = new List<string>();
            encodingName = "UTF-8";

            if (buffer == null || buffer.Length == 0) return lineas;

            // Detectar y saltar BOM UTF-8 (0xEF, 0xBB, 0xBF)
            int offset = 0;
            if (buffer.Length >= 3 && buffer[0] == 0xEF && buffer[1] == 0xBB && buffer[2] == 0xBF)
            {
                offset = 3;
                encodingName = "UTF-8 con BOM";
            }

            using (var ms = new MemoryStream(buffer, offset, buffer.Length - offset))
            using (var reader = new StreamReader(ms, Encoding.UTF8, true))
            {
                string l;
                while ((l = reader.ReadLine()) != null)
                {
                    if (!string.IsNullOrWhiteSpace(l))
                    {
                        // Limpiar posible BOM residual al inicio de la primera línea
                        if (lineas.Count == 0 && l.Length > 0 && l[0] == '\uFEFF')
                            l = l.Substring(1);
                        lineas.Add(l.TrimEnd());
                    }
                }
            }

            if (lineas.Count < 2)
            {
                encodingName = "Windows-1252 / ISO-8859-1";
                using (var ms = new MemoryStream(buffer))
                using (var reader = new StreamReader(ms, Encoding.GetEncoding("iso-8859-1")))
                {
                    string l;
                    while ((l = reader.ReadLine()) != null)
                    {
                        if (!string.IsNullOrWhiteSpace(l)) lineas.Add(l.TrimEnd());
                    }
                }
            }

            return lineas;
        }

        static char DetectarDelimitador(List<string> lineas)
        {
            char[] candidatos = { ';', '\t', '|', ',' };
            int filasVerificar = Math.Min(lineas.Count, 6);

            char mejorDelim = ';';
            int maxColsConsistentes = 0;

            foreach (char c in candidatos)
            {
                int colsFila0 = ContarColumnasCsv(lineas[0], c);
                if (colsFila0 <= 1) continue;

                bool consistente = true;
                for (int i = 1; i < filasVerificar; i++)
                {
                    int cols = ContarColumnasCsv(lineas[i], c);
                    if (cols != colsFila0)
                    {
                        consistente = false;
                        break;
                    }
                }

                if (consistente && colsFila0 > maxColsConsistentes)
                {
                    maxColsConsistentes = colsFila0;
                    mejorDelim = c;
                }
            }

            if (maxColsConsistentes > 1) return mejorDelim;

            // Fallback: conteo simple en fila 0
            int cntPuntoComa = lineas[0].Count(c => c == ';');
            int cntTab = lineas[0].Count(c => c == '\t');
            int cntPipe = lineas[0].Count(c => c == '|');
            int cntComa = lineas[0].Count(c => c == ',');

            if (cntTab > cntPuntoComa && cntTab > cntComa) return '\t';
            if (cntPipe > cntPuntoComa && cntPipe > cntComa) return '|';
            if (cntPuntoComa >= cntComa) return ';';
            return ',';
        }

        static int ContarColumnasCsv(string linea, char delim)
        {
            return ParsearLineaCsv(linea, delim).Length;
        }

        static string[] ParsearLineaCsv(string linea, char delimitador)
        {
            var celdas = new List<string>();
            bool dentroComillas = false;
            var actual = new StringBuilder();

            for (int i = 0; i < linea.Length; i++)
            {
                char c = linea[i];
                if (c == '"')
                {
                    if (dentroComillas && i + 1 < linea.Length && linea[i + 1] == '"')
                    {
                        actual.Append('"');
                        i++;
                    }
                    else
                    {
                        dentroComillas = !dentroComillas;
                    }
                }
                else if (c == delimitador && !dentroComillas)
                {
                    celdas.Add(actual.ToString().Trim());
                    actual.Clear();
                }
                else
                {
                    actual.Append(c);
                }
            }
            celdas.Add(actual.ToString().Trim());
            return celdas.ToArray();
        }

        static int DetectarColumnasEncabezado(List<string[]> matriz, out int colFecha, out int colDetalle, out int colDebe, out int colHaber, out int colSaldo, out int colCodigo, out int colNombre, out int colRubro)
        {
            colFecha = -1; colDetalle = -1; colDebe = -1; colHaber = -1; colSaldo = -1; colCodigo = -1; colNombre = -1; colRubro = -1;
            int headerRow = 0;

            for (int r = 0; r < Math.Min(matriz.Count, 30); r++)
            {
                var fila = matriz[r];
                for (int c = 0; c < fila.Length; c++)
                {
                    string h = fila[c].Trim().ToUpperInvariant();
                    // Normalizar quitando tildes y puntos
                    string hNorm = h.Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U").Replace(".", "");

                    // Fecha
                    if (hNorm.Contains("FECHA") || hNorm.Contains("FEC") || hNorm.Contains("F MOVIMIENTO") || hNorm.Contains("F MOV") || hNorm.Contains("MOVIMIENTO") || hNorm.Contains("F OPERACION") || hNorm.Contains("F EMIS"))
                    {
                        colFecha = c;
                    }
                    // Código cuenta
                    else if (hNorm.Contains("COD AUXILIAR") || hNorm.Contains("CODAUXILIAR") || hNorm.Contains("CODIGO") || hNorm.Contains("COD_CUENTA") || hNorm.Contains("CODIGO CUENTA") || (hNorm.StartsWith("COD") && hNorm.Contains("CTA")))
                    {
                        colCodigo = c;
                    }
                    // Nombre cuenta
                    else if (hNorm.Contains("DENOMINACION") || hNorm.Contains("NOMBRE CUENTA") || hNorm.Contains("NOMBRE_CUENTA") || hNorm.Contains("DESCRIPCION CUENTA") || (hNorm.Contains("NOMBRE") && hNorm.Contains("CTA")))
                    {
                        colNombre = c;
                    }
                    // Rubro sugerido / grupo
                    else if (hNorm.Contains("GRUPO") || hNorm.Contains("RUBRO"))
                    {
                        colRubro = c;
                    }
                    // Detalle / Glosa
                    else if (hNorm.Contains("GLOSA") || hNorm.Contains("CONCEPTO") || hNorm.Contains("DETALLE") || (hNorm.Contains("DESCRIPCION") && !hNorm.Contains("CUENTA")))
                    {
                        colDetalle = c;
                    }
                    // Débito
                    else if (hNorm.Contains("DEBE") || hNorm.Contains("DEBIT") || hNorm.Contains("CARGO"))
                    {
                        colDebe = c;
                    }
                    // Crédito
                    else if ((hNorm.Contains("HABER") || hNorm.Contains("CREDIT") || hNorm.Contains("ABONO")) && !hNorm.Contains("TRIBUTARIO"))
                    {
                        colHaber = c;
                    }
                    // Saldo
                    else if (hNorm.Contains("SALDO"))
                    {
                        colSaldo = c;
                    }
                }

                if (colFecha >= 0 && (colDebe >= 0 || colHaber >= 0))
                {
                    headerRow = r;
                    return headerRow;
                }
            }

            return 0;
        }

        static bool TryParseFecha(string s, out DateTime fecha)
        {
            string[] formatos = { "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "yyyy-MM-dd" };
            return DateTime.TryParseExact(s.Trim(), formatos, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out fecha);
        }

        static decimal ParseDecimal(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0m;
            string limpio = s.Replace("$", "").Replace(" ", "").Trim();
            int lastDot = limpio.LastIndexOf('.');
            int lastComma = limpio.LastIndexOf(',');
            if (lastDot >= 0 && lastComma >= 0)
            {
                if (lastComma > lastDot) limpio = limpio.Replace(".", "").Replace(',', '.');
                else limpio = limpio.Replace(",", "");
            }
            else if (lastComma >= 0 && lastDot < 0)
            {
                limpio = limpio.Replace(',', '.');
            }
            decimal res;
            if (decimal.TryParse(limpio, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out res))
                return res;
            return 0m;
        }
    }
}
