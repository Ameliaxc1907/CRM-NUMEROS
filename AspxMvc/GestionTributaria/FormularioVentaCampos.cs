using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    internal static class FormularioVentaCampos
    {
        private static IEnumerable<Control> ControlesConfiguracion(IEnumerable<Control> controles)
        {
            foreach (Control control in controles.Where(c => c.Visible))
            {
                if (control is TextBox || control is ListControl || control is CheckBox || control is HtmlInputRadioButton || control is HiddenField)
                    yield return control;
                else
                    foreach (Control hijo in ControlesConfiguracion(control.Controls.Cast<Control>()))
                        yield return hijo;
            }
        }

        internal static void CapturarConfiguracion(Dictionary<string, string> campos, params Control[] paneles)
        {
            foreach (Control control in ControlesConfiguracion(paneles))
            {
                var texto = control as TextBox;
                var lista = control as ListControl;
                var opcion = control as CheckBox;
                if (texto != null && texto.TextMode != TextBoxMode.Password && !texto.ReadOnly)
                    campos[control.ID] = texto.Text;
                else if (lista != null)
                    campos[control.ID] = lista is CheckBoxList
                        ? new JavaScriptSerializer().Serialize(lista.Items.Cast<ListItem>().Where(i => i.Selected).Select(i => i.Value).ToArray())
                        : lista.SelectedValue;
                else if (opcion != null)
                    campos[control.ID] = opcion.Checked ? "1" : "0";
                else if (control is HtmlInputRadioButton)
                    campos[control.ID] = ((HtmlInputRadioButton)control).Checked ? "1" : "0";
                else if (control is HiddenField)
                    campos[control.ID] = ((HiddenField)control).Value;
            }
        }

        internal static void RestaurarConfiguracion(Dictionary<string, string> campos, params Control[] paneles)
        {
            if (campos.Count == 0) return;
            foreach (Control control in ControlesConfiguracion(paneles))
            {
                string valor;
                if (!campos.TryGetValue(control.ID, out valor)) continue;
                var texto = control as TextBox;
                var lista = control as ListControl;
                var opcion = control as CheckBox;
                if (texto != null && texto.TextMode != TextBoxMode.Password && !texto.ReadOnly)
                    texto.Text = valor;
                else if (lista is CheckBoxList)
                {
                    var seleccionados = new HashSet<string>(new JavaScriptSerializer().Deserialize<string[]>(valor));
                    foreach (ListItem item in lista.Items) item.Selected = seleccionados.Contains(item.Value);
                }
                else if (lista != null && (valor.Length == 0 || lista.Items.FindByValue(valor) != null))
                {
                    lista.ClearSelection();
                    if (lista.Items.FindByValue(valor) != null) lista.SelectedValue = valor;
                }
                else if (opcion != null)
                    opcion.Checked = valor == "1";
                else if (control is HtmlInputRadioButton)
                    ((HtmlInputRadioButton)control).Checked = valor == "1";
                else if (control is HiddenField)
                    ((HiddenField)control).Value = valor;
            }
        }

        internal static Dictionary<int, bool> CapturarRequisitos(RadGrid grid)
        {
            var requisitos = new Dictionary<int, bool>();
            if (!grid.Visible) return requisitos;
            foreach (GridDataItem fila in grid.Items)
            {
                var si = (RadioButton)fila.FindControl("rdgSI");
                var na = (RadioButton)fila.FindControl("rdgNA");
                int id;
                if ((si.Checked || na.Checked) && int.TryParse(Convert.ToString(fila.GetDataKeyValue("Id")), out id) && id > 0)
                    requisitos[id] = si.Checked;
            }
            return requisitos;
        }

        internal static void RestaurarRequisitos(RadGrid grid, IDictionary<int, bool> requisitos, bool naPorDefecto)
        {
            foreach (GridDataItem fila in grid.Items)
            {
                var si = (RadioButton)fila.FindControl("rdgSI");
                var na = (RadioButton)fila.FindControl("rdgNA");
                int id;
                bool estado = false;
                bool guardado = int.TryParse(Convert.ToString(fila.GetDataKeyValue("Id")), out id)
                    && requisitos.TryGetValue(id, out estado);
                si.Checked = guardado && estado;
                na.Checked = guardado ? !estado : naPorDefecto;
            }
        }
    }
}
