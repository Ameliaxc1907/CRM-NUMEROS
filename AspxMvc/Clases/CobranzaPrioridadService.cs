using System;
using System.Data;

namespace AspxMvc.Clases
{
    public class CobranzaPrioridadService
    {
        public void AplicarPrioridad(DataTable cartera)
        {
            if (cartera == null)
                return;

            AsegurarColumna(cartera, "PuntajePrioridad", typeof(decimal), 0m);
            AsegurarColumna(cartera, "NivelPrioridad", typeof(string), "BAJO");
            AsegurarColumna(cartera, "MotivoPrioridad", typeof(string), string.Empty);

            foreach (DataRow row in cartera.Rows)
            {
                decimal puntaje = 0m;
                string motivo = string.Empty;

                string estadoPromesa = LeerTexto(row, "EstadoPromesa").ToUpperInvariant();
                string estadoAcuerdo = LeerTexto(row, "EstadoAcuerdo").ToUpperInvariant();
                int diasMora = LeerEntero(row, "DiasMora");
                decimal saldoPendiente = LeerDecimal(row, "SaldoPendiente");
                int documentosPendientes = LeerEntero(row, "DocumentosPendientesCliente");
                DateTime? fechaUltimaGestion = LeerFecha(row, "FechaUltimaGestion");
                string tipoCliente = LeerTexto(row, "TipoCliente").ToUpperInvariant();

                if (estadoPromesa == "INCUMPLIDA")
                {
                    puntaje += 1000m;
                    motivo += "Promesa incumplida. ";
                }

                if (estadoAcuerdo == "INCUMPLIDO")
                {
                    puntaje += 900m;
                    motivo += "Acuerdo incumplido. ";
                }

                if (diasMora > 0)
                {
                    puntaje += 500m;
                    puntaje += diasMora * 2m;
                    motivo += "Mora de " + diasMora + " dias. ";
                }

                if (saldoPendiente > 0)
                    puntaje += Math.Round(saldoPendiente / 100m, 2);

                if (!fechaUltimaGestion.HasValue || (DateTime.Now.Date - fechaUltimaGestion.Value.Date).TotalDays >= 7)
                {
                    puntaje += 150m;
                    motivo += "Sin gestion reciente. ";
                }

                if (documentosPendientes >= 2)
                {
                    puntaje += 200m;
                    motivo += "Multiples documentos pendientes. ";
                }

                if (tipoCliente.Contains("ESTRATEG") || tipoCliente.Contains("PREMIUM") || tipoCliente.Contains("CORPORAT"))
                {
                    puntaje += 250m;
                    motivo += "Cliente estrategico. ";
                }

                row["PuntajePrioridad"] = puntaje;
                row["NivelPrioridad"] = ObtenerNivel(puntaje, diasMora);
                row["MotivoPrioridad"] = motivo.Trim();
            }
        }

        private static void AsegurarColumna(DataTable tabla, string nombre, Type tipo, object valorDefault)
        {
            if (!tabla.Columns.Contains(nombre))
            {
                DataColumn column = new DataColumn(nombre, tipo);
                column.DefaultValue = valorDefault;
                tabla.Columns.Add(column);
            }
        }

        private static int LeerEntero(DataRow row, string columna)
        {
            if (!row.Table.Columns.Contains(columna) || row[columna] == DBNull.Value)
                return 0;

            int valor;
            int.TryParse(Convert.ToString(row[columna]), out valor);
            return valor;
        }

        private static decimal LeerDecimal(DataRow row, string columna)
        {
            if (!row.Table.Columns.Contains(columna) || row[columna] == DBNull.Value)
                return 0m;

            decimal valor;
            decimal.TryParse(Convert.ToString(row[columna]), out valor);
            return valor;
        }

        private static string LeerTexto(DataRow row, string columna)
        {
            if (!row.Table.Columns.Contains(columna) || row[columna] == DBNull.Value)
                return string.Empty;

            return Convert.ToString(row[columna]).Trim();
        }

        private static DateTime? LeerFecha(DataRow row, string columna)
        {
            if (!row.Table.Columns.Contains(columna) || row[columna] == DBNull.Value)
                return null;

            DateTime valor;
            if (DateTime.TryParse(Convert.ToString(row[columna]), out valor))
                return valor;

            return null;
        }

        public string ObtenerNivel(decimal puntaje, int diasMora)
        {
            if (puntaje >= 1500m)
                return "CRITICO";
            if (puntaje >= 900m)
                return "ALTO";
            if (diasMora > 0 || puntaje >= 500m)
                return "MEDIO";
            return "BAJO";
        }
    }
}
