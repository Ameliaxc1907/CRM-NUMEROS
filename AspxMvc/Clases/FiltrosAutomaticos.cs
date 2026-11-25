using System;
using System.Collections.Generic;
using System.Web.UI;
using Newtonsoft.Json;
using Telerik.Web.UI;

namespace AspxMvc.Clases
{
    internal static class FiltrosAutomaticos
    {
        internal static string Texto(Page pagina, Control control, string actual)
        {
            string resultado = actual ?? string.Empty;
            string datos = pagina.Request.Form["crmFiltrosTexto"];
            if (!string.IsNullOrEmpty(datos) && datos.Length <= 16000)
            {
                try
                {
                    var textos = JsonConvert.DeserializeObject<Dictionary<string, string>>(datos);
                    string texto;
                    if (textos != null && textos.TryGetValue(control.ClientID, out texto) && texto != null)
                        resultado = texto.Length > 120 ? texto.Substring(0, 120) : texto;
                }
                catch (JsonException) { }
            }

            var autoComplete = control as RadAutoCompleteBox;
            if (autoComplete != null && !string.IsNullOrWhiteSpace(autoComplete.EmptyMessage) &&
                string.Equals(resultado.Trim(), autoComplete.EmptyMessage.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            return resultado;
        }

        internal static string ReglasGrids(Control raiz)
        {
            var reglas = new Dictionary<string, Dictionary<string, int>>();
            Agregar(raiz, reglas);
            return JsonConvert.SerializeObject(reglas);
        }

        private static void Agregar(Control control, Dictionary<string, Dictionary<string, int>> reglas)
        {
            var grid = control as RadGrid;
            if (grid != null && grid.AllowFilteringByColumn)
            {
                var columnas = new Dictionary<string, int>();
                foreach (GridColumn columna in grid.MasterTableView.RenderColumns)
                    columnas[columna.UniqueName] = (int)(columna.CurrentFilterFunction == GridKnownFunction.NoFilter
                            ? columna.DataType == typeof(string) ? GridKnownFunction.Contains : GridKnownFunction.EqualTo
                            : columna.CurrentFilterFunction);
                reglas[grid.ClientID] = columnas;
                return;
            }
            foreach (Control hijo in control.Controls) Agregar(hijo, reglas);
        }
    }
}
