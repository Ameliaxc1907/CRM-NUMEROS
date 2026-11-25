using System;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc.Controls
{
    public partial class PeriodicidadServicioInfo : UserControl
    {
        protected RadioButtonList opciones;
        protected Label historica;
        public event EventHandler SeleccionCambiada;
        public int Seleccion { get { int id; return int.TryParse(opciones.SelectedValue, out id) ? id : 0; } }

        public void Configurar(int servicio, int seleccion, string periodicidadGuardada)
        {
            int[] permitidas = PeriodicidadComercialServicio.Opciones(servicio);
            Visible = permitidas != null;
            if (permitidas == null) return;
            opciones.Items.Clear();
            foreach (int id in permitidas.OrderBy(id => id == 4 ? int.MaxValue : id))
            {
                string nombre = PeriodicidadComercialServicio.Nombre(id);
                string icono = "<svg width='18' height='18' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' aria-hidden='true'><rect x='4' y='5' width='16' height='15' rx='2'/><path d='M8 3v4M16 3v4M4 10h16'/></svg>";
                opciones.Items.Add(new ListItem("<span class='periodicidad-icono'>" + icono + "</span><span>" + nombre
                    + "</span><span class='periodicidad-descripcion'>" + PeriodicidadComercialServicio.Descripcion(id) + "</span>", id.ToString()));
            }
            if (permitidas.Contains(seleccion)) opciones.SelectedValue = seleccion.ToString();
            historica.Visible = !permitidas.Contains(seleccion) && periodicidadGuardada != null;
            historica.Text = HttpUtility.HtmlEncode("Periodicidad guardada: " + periodicidadGuardada + ". Se conserva mientras no seleccione una nueva opción.");
        }

        public void MostrarDetallePeriodo(string texto, bool esError)
        {
            if (historica == null) return;
            historica.Visible = !string.IsNullOrWhiteSpace(texto);
            historica.Text = HttpUtility.HtmlEncode(texto ?? string.Empty);
            historica.Style["display"] = historica.Visible ? "block" : "none";
            historica.Style["margin-top"] = "8px";
            historica.Style["padding"] = "8px 10px";
            historica.Style["border-radius"] = "6px";
            historica.Style["font-weight"] = "600";
            historica.Style["background"] = esError ? "#fef2f2" : "#eff6ff";
            historica.Style["border"] = esError ? "1px solid #fecaca" : "1px solid #bfdbfe";
            historica.Style["color"] = esError ? "#b91c1c" : "#1e3a8a";
        }

        protected void SeleccionCambio(object sender, EventArgs e)
        {
            if (SeleccionCambiada != null) SeleccionCambiada(this, e);
        }
    }
}
