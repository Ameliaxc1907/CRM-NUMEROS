using System;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class GTVENTASEDICION
    {
        private static readonly decimal[] TarifasAnexoGastosPersonales = { 35m, 38m, 43m, 60m };

        protected override void OnPreRender(EventArgs e)
        {
            PrepararEdicionAnexoGastosPersonales();
            PrepararAnexoPatrimonialEnPreRender();
            base.OnPreRender(e);
        }

        private bool EsAnexoGastosPersonalesSeleccionado()
        {
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            if (idServicio == 0)
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTSERVICIOS servicio = contexto.GTSERVICIOS.SingleOrDefault(item => item.idServicio == idServicio);
                if (servicio == null)
                    return false;

                string nombre = (servicio.descripcion ?? string.Empty).ToUpperInvariant();
                return nombre.Contains("ANEXO")
                    && nombre.Contains("GASTOS")
                    && nombre.Contains("PERSONALES");
            }
        }

        private void PrepararEdicionAnexoGastosPersonales()
        {
            bool esAnexo = EsAnexoGastosPersonalesSeleccionado();
            pnlAnexoGastos.Visible = esAnexo;
            if (!esAnexo)
            {
                ddlAnexoGastosPlan.Items.Clear();
                return;
            }

            lblPeriodo.Text = "Configuración fiscal";
            lblAnioInicio.Text = "Año fiscal:";
            lblPeriodo.Visible = true;
            lblAnioInicio.Visible = true;
            txtAnioInicio.Visible = true;

            if (ddlAnexoGastosPlan.Items.Count > 0)
                return;

            decimal valorActual = v.validaNum(txtValorSolicitar.Text);
            ddlAnexoGastosPlan.Items.Add(new ListItem("Básica · 0 cargas", "35"));
            ddlAnexoGastosPlan.Items.Add(new ListItem("Intermedia · 1 a 3 cargas", "38"));
            ddlAnexoGastosPlan.Items.Add(new ListItem("Completa · 4 a 5 cargas", "43"));
            ddlAnexoGastosPlan.Items.Add(new ListItem("Especial · enfermedad", "60"));

            decimal tarifaCoincidente = TarifasAnexoGastosPersonales.FirstOrDefault(tarifa => tarifa == valorActual);
            if (tarifaCoincidente > 0m)
            {
                ddlAnexoGastosPlan.SelectedValue = tarifaCoincidente.ToString("0.##", CultureInfo.InvariantCulture);
                return;
            }

            if (valorActual > 0m)
            {
                string valorAnterior = valorActual.ToString("0.##", CultureInfo.InvariantCulture);
                ddlAnexoGastosPlan.Items.Insert(0,
                    new ListItem("Valor anterior · $" + valorActual.ToString("0.00") + " (seleccione un plan para actualizar)", valorAnterior));
                ddlAnexoGastosPlan.SelectedIndex = 0;
                return;
            }

            ddlAnexoGastosPlan.SelectedValue = "35";
            txtValorSolicitar.Text = "35";
            calculoTotal();
        }

        protected void anexoGastosPlan_Changed(object sender, EventArgs e)
        {
            if (!EsAnexoGastosPersonalesSeleccionado())
                return;

            txtValorSolicitar.Text = ddlAnexoGastosPlan.SelectedValue;
            calculoTotal();
        }
    }
}
