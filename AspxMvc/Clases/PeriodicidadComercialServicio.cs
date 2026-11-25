using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI.WebControls;

namespace AspxMvc.Clases
{
    public static class PeriodicidadComercialServicio
    {
        private static readonly Dictionary<int, int[]> Reglas = new Dictionary<int, int[]>
        {
            { 88, new[] { 1, 4 } }, { 82, new[] { 7 } },
            { 85, new[] { 1, 4 } }, { 86, new[] { 1, 4 } }, { 87, new[] { 1, 4 } },
            { 51, new[] { 7, 4 } }, { 52, new[] { 7, 4 } }, { 53, new[] { 7, 4 } }, { 58, new[] { 7, 4 } },
            { 60, new[] { 7, 4, 2, 6 } }, { 61, new[] { 7, 4, 2, 6 } },
            { 73, new[] { 7, 4 } }, { 74, new[] { 7, 4 } }, { 97, new[] { 7, 4 } },
            { 66, new[] { 4, 6, 7 } }, { 67, new[] { 4, 6, 7 } }, { 68, new[] { 4, 7 } }, { 69, new[] { 4, 7 } },
            { 70, new[] { 1, 4 } }
        };

        public static int[] Opciones(int servicio)
        {
            int[] opciones;
            return Reglas.TryGetValue(servicio, out opciones) ? (int[])opciones.Clone() : null;
        }

        public static bool Valida(int servicio, int periodicidad, int servicioOriginal, int periodicidadOriginal)
        {
            int[] opciones = Opciones(servicio);
            return opciones == null || opciones.Contains(periodicidad)
                || (servicioOriginal == servicio && periodicidadOriginal == periodicidad);
        }

        public static string Nombre(int id)
        {
            switch (id)
            {
                case 1: return "Mensual";
                case 4: return "Ocasional";
                case 2: return "Trimestral";
                case 6: return "Semestral";
                case 7: return "Anual";
                default: return "";
            }
        }

        public static string Descripcion(int id)
        {
            switch (id)
            {
                case 1: return "Servicio generado cada mes.";
                case 4: return "Servicio para un período específico.";
                case 2: return "Servicio generado cada tres meses.";
                case 6: return "Servicio generado cada seis meses.";
                case 7: return "Servicio generado cada año.";
                default: return "";
            }
        }

        public static int Preparar(DropDownList periodicidades, int servicio, int servicioOriginal, int periodicidadOriginal)
        {
            int[] opciones = Opciones(servicio);
            int actual;
            int.TryParse(periodicidades.SelectedValue, out actual);
            if (opciones == null) return actual;
            if (!Valida(servicio, actual, servicioOriginal, periodicidadOriginal))
            {
                if (periodicidades.Items.FindByValue("0") == null) periodicidades.Items.Insert(0, new ListItem("Seleccione periodicidad", "0"));
                periodicidades.SelectedValue = "0";
                actual = 0;
            }
            if (actual == 0 && opciones.Length == 1 && servicioOriginal != servicio)
            {
                string valor = opciones[0].ToString();
                if (periodicidades.Items.FindByValue(valor) != null)
                {
                    periodicidades.SelectedValue = valor;
                    actual = opciones[0];
                }
            }
            return actual;
        }
    }
}
