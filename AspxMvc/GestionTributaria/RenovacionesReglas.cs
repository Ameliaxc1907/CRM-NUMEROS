using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AspxMvc.GestionTributaria
{
    internal static class RenovacionesReglas
    {
        internal static DateTime Mes(DateTime fecha) { return new DateTime(fecha.Year, fecha.Month, 1); }

        internal static int Meses(int periodicidad)
        {
            switch (periodicidad)
            {
                case 1: return 1;
                case 2: return 3;
                case 6: return 6;
                case 7: return 12;
                default: return 0;
            }
        }

        internal static IEnumerable<DateTime> Pendientes(DateTime inicio, int periodicidad, DateTime hasta)
        {
            int intervalo = Meses(periodicidad);
            if (intervalo == 0) yield break;
            DateTime origen = Mes(inicio), limite = Mes(hasta);
            for (int n = intervalo; n <= (limite.Year - origen.Year) * 12 + limite.Month - origen.Month; n += intervalo)
                yield return origen.AddMonths(n);
        }

        internal static string Categoria(string servicio)
        {
            var texto = new StringBuilder();
            foreach (char c in (servicio ?? "").Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    texto.Append(char.ToUpperInvariant(c));
            string nombre = texto.ToString().Trim();
            if (nombre == "DECLARACION IVA" || nombre == "DECLARACIONES DE IVA" || nombre == "DECLARACION DE IVA") return "IVA";
            if (nombre == "DECLARACION RENTA" || nombre == "DECLARACION DE RENTA") return "RENTA";
            if (nombre == "NOMINA" || nombre.StartsWith("NOMINA ", StringComparison.Ordinal) || nombre == "ELABORACION DE NOMINA") return "NOMINA";
            if (nombre == "DEVOLUCION IVA TERCERA EDAD" || nombre == "DEVOLUCION DE IVA TERCERA EDAD") return "IVA_TERCERA_EDAD";
            if (nombre == "DEVOLUCION IVA DISCAPACITADOS" || nombre == "DEVOLUCION IVA DISCAPACIDAD" || nombre == "DEVOLUCION DE IVA DISCAPACIDAD") return "IVA_DISCAPACIDAD";
            return "GENERAL";
        }

        internal static string RutaVenta(int renovacion, bool devolucion)
        {
            return "~/GestionTributaria/GTVENTAS.aspx?renovacion=" + renovacion
                + (devolucion ? "&modo=DEVOLUCIONES" : "");
        }
    }
}
