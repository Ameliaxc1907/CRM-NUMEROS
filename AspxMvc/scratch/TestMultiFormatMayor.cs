using System;
using System.Collections.Generic;
using System.Globalization;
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
            Console.WriteLine("Prueba de decodificación RK y estructuras BIFF8...");

            // Prueba decodificación RK
            // Caso 1: Entero 100
            uint rkInt = (100 << 2) | 0x02;
            double v1 = DecodeRk(rkInt);
            Console.WriteLine("RK 100 esperado: " + v1);

            // Caso 2: Entero / 100 = 16.63
            uint rkDiv = (1663 << 2) | 0x02 | 0x01;
            double v2 = DecodeRk(rkDiv);
            Console.WriteLine("RK 16.63 esperado: " + v2);

            // Caso 3: Double
            double origDouble = 12345.67;
            long bits = BitConverter.DoubleToInt64Bits(origDouble);
            uint rkDouble = (uint)(bits >> 32) & 0xFFFFFFFC;
            double v3 = DecodeRk(rkDouble);
            Console.WriteLine("RK Double 12345.67 aprox: " + v3);

            // Prueba parsing de líneas PDF Digital
            string pdfSampleText = @"
EMPRESA MODELO S.A.
LIBRO MAYOR GENERAL - ENERO 2026
CUENTA: 1.01.05.01 - CREDITO TRIBUTARIO IVA COMPRAS
01/01/2026  AS-0001  SALDO INICIAL                   0.00       0.00   81,327.55
15/01/2026  AS-0102  FACTURA PROVEEDOR ABC         224.59       0.00   81,552.14
CUENTA: 1.01.05.02 - RETENCIONES EN LA FUENTE DE IVA
18/01/2026  AS-0205  RETENCION CLIENTE 104       1,663.92       0.00    1,663.92
";
            var matrizPdf = ParsearTextoPdfMayor(pdfSampleText);
            Console.WriteLine("PDF Digital filas extraídas: " + matrizPdf.Count);
            foreach (var r in matrizPdf)
            {
                Console.WriteLine("  [" + string.Join(" | ", r) + "]");
            }

            Console.WriteLine("Pruebas completadas exitosamente.");
        }

        static double DecodeRk(uint rk)
        {
            bool isInt = (rk & 0x02) != 0;
            bool div100 = (rk & 0x01) != 0;
            double val;
            if (isInt)
            {
                int intVal = (int)(rk >> 2);
                if ((rk & 0x80000000) != 0) intVal |= unchecked((int)0xC0000000);
                val = intVal;
            }
            else
            {
                long rawBits = ((long)(rk & 0xFFFFFFFC)) << 32;
                val = BitConverter.Int64BitsToDouble(rawBits);
            }
            if (div100) val /= 100.0;
            return val;
        }

        static List<string[]> ParsearTextoPdfMayor(string textoPdf)
        {
            var filas = new List<string[]>();
            if (string.IsNullOrWhiteSpace(textoPdf)) return filas;

            var lineas = textoPdf.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            string codCuentaActual = "";
            string nomCuentaActual = "";

            // Regex para fila contable: Fecha al inicio o entre palabras, seguida de detalle y 1 a 3 montos numéricos al final
            var regexFila = new Regex(@"(\d{2}[/-]\d{2}[/-]\d{4})\s+(.+?)\s+([-\(]?[0-9\.,]+[\)]?)(?:\s+([-\(]?[0-9\.,]+[\)]?))?(?:\s+([-\(]?[0-9\.,]+[\)]?))?\s*$", RegexOptions.Compiled);
            var regexCuenta = new Regex(@"(?:CUENTA|CODIGO|CÓDIGO|CTA)[\s:]*([0-9\.\-_]{3,30})(?:\s*[-:]*\s*(.+))?", RegexOptions.IgnoreCase | RegexOptions.Compiled);

            foreach (var l in lineas)
            {
                string linea = l.Trim();
                if (string.IsNullOrWhiteSpace(linea)) continue;

                var mCta = regexCuenta.Match(linea);
                if (mCta.Success && !linea.Contains("FECHA") && !linea.Contains("SALDO"))
                {
                    codCuentaActual = mCta.Groups[1].Value.Trim();
                    nomCuentaActual = mCta.Groups[2].Success ? mCta.Groups[2].Value.Trim() : "";
                    filas.Add(new[] { "CUENTA: " + codCuentaActual + " - " + nomCuentaActual });
                    continue;
                }

                var mFila = regexFila.Match(linea);
                if (mFila.Success)
                {
                    string f = mFila.Groups[1].Value;
                    string det = mFila.Groups[2].Value.Trim();
                    string m1 = mFila.Groups[3].Value.Trim();
                    string m2 = mFila.Groups[4].Success ? mFila.Groups[4].Value.Trim() : "";
                    string m3 = mFila.Groups[5].Success ? mFila.Groups[5].Value.Trim() : "";

                    string debe = "0", haber = "0", saldo = "0";
                    if (!string.IsNullOrEmpty(m3))
                    {
                        debe = m1; haber = m2; saldo = m3;
                    }
                    else if (!string.IsNullOrEmpty(m2))
                    {
                        debe = m1; haber = m2;
                    }
                    else
                    {
                        debe = m1;
                    }

                    filas.Add(new[] { f, det, debe, haber, saldo, codCuentaActual, nomCuentaActual });
                }
            }

            return filas;
        }
    }
}
