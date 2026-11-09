using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using AspxMvc.GestionTributaria;

namespace TestScript
{
    class Program
    {
        static void Main(string[] args)
        {
            string txt = "EMPRESA MODELO S.A. CUENTA: 1.01.05.02 RETENCIONES EN LA FUENTE DE IVA 15/01/2026 AS-001 RETENCION IVA EN COMPRAS 1663.92 0.00 1663.92 18/02/2026 AS-002 RETENCION IVA EN COMPRAS 978.46 0.00 2642.38";

            var filas = ParsearTextoPdfMayorMejorado(txt);
            Console.WriteLine("Filas encontradas: " + filas.Count);
            foreach (var f in filas)
            {
                Console.WriteLine("  [" + string.Join(" | ", f) + "]");
            }
        }

        static List<string[]> ParsearTextoPdfMayorMejorado(string textoPdf)
        {
            var filas = new List<string[]>();
            if (string.IsNullOrWhiteSpace(textoPdf)) return filas;

            // Normalizar espacios múltiples
            string texto = Regex.Replace(textoPdf, @"\s+", " ");

            // Buscar cuentas
            var regexCuenta = new Regex(@"(?:CUENTA|CODIGO|CÓDIGO|CTA)[\s:]*([0-9\.\-_]{3,30})(?:\s*[-:]*\s*([^0-9\.,]+?))?(?=\s+\d{2}[/-]\d{2}[/-]\d{4}|\s*CUENTA:|$)", RegexOptions.IgnoreCase);
            
            // Buscar movimientos contables: Fecha, detalle, y montos
            var regexMov = new Regex(@"(\d{2}[/-]\d{2}[/-]\d{4})\s+(.+?)\s+([-\(]?[0-9\.,]+[\)]?)(?:\s+([-\(]?[0-9\.,]+[\)]?))?(?:\s+([-\(]?[0-9\.,]+[\)]?))?(?=\s+\d{2}[/-]\d{2}[/-]\d{4}|\s*CUENTA:|\s*TOTAL|$)", RegexOptions.IgnoreCase);

            string codCuentaActual = "";
            string nomCuentaActual = "";

            // Particionar por ocurrencias de CUENTA o Fecha
            int pos = 0;
            while (pos < texto.Length)
            {
                var matchCta = regexCuenta.Match(texto, pos);
                var matchMov = regexMov.Match(texto, pos);

                if (!matchCta.Success && !matchMov.Success) break;

                // Ver cuál ocurre primero
                if (matchCta.Success && (!matchMov.Success || matchCta.Index <= matchMov.Index))
                {
                    codCuentaActual = matchCta.Groups[1].Value.Trim();
                    nomCuentaActual = matchCta.Groups[2].Success ? matchCta.Groups[2].Value.Trim() : "";
                    filas.Add(new[] { "CUENTA: " + codCuentaActual + " - " + nomCuentaActual });
                    pos = matchCta.Index + matchCta.Length;
                }
                else if (matchMov.Success)
                {
                    string f = matchMov.Groups[1].Value;
                    string det = matchMov.Groups[2].Value.Trim();
                    string m1 = matchMov.Groups[3].Value.Trim();
                    string m2 = matchMov.Groups[4].Success ? matchMov.Groups[4].Value.Trim() : "";
                    string m3 = matchMov.Groups[5].Success ? matchMov.Groups[5].Value.Trim() : "";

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
                    pos = matchMov.Index + matchMov.Length;
                }
            }

            return filas;
        }
    }
}
