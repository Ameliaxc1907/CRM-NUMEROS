using System;
using System.Linq;
using System.Web.UI.WebControls;

namespace AspxMvc
{
    public partial class GTVENTAS
    {
        private static readonly decimal[] TarifasAnexoGastosPersonales = { 35m, 38m, 43m, 60m };

        protected override void OnPreRender(EventArgs e)
        {
            AplicarPresentacionAnexoGastosPersonales();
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

        private void AplicarPresentacionAnexoGastosPersonales()
        {
            if (!EsAnexoGastosPersonalesSeleccionado())
                return;

            decimal tarifaSeleccionada = v.validaNum(ddlCotParam1.SelectedValue);
            if (!TarifasAnexoGastosPersonales.Contains(tarifaSeleccionada))
                tarifaSeleccionada = v.validaNum(txtValorSolicitar.Text);
            if (!TarifasAnexoGastosPersonales.Contains(tarifaSeleccionada))
                tarifaSeleccionada = TarifasAnexoGastosPersonales[0];

            pnlCotizacionParametros.Visible = true;
            lblCotizacionParametrosTitulo.Text = "Configuración del servicio";
            lblCotParam1.Text = "Tipo de servicio / plan";
            lblCotParam1.Visible = true;

            ddlCotParam1.Items.Clear();
            ddlCotParam1.Items.Add(new ListItem("Básica · 0 cargas", FormatoCotizacion(35m)));
            ddlCotParam1.Items.Add(new ListItem("Intermedia · 1 a 3 cargas", FormatoCotizacion(38m)));
            ddlCotParam1.Items.Add(new ListItem("Completa · 4 a 5 cargas", FormatoCotizacion(43m)));
            ddlCotParam1.Items.Add(new ListItem("Especial · enfermedad", FormatoCotizacion(60m)));
            ddlCotParam1.SelectedValue = FormatoCotizacion(tarifaSeleccionada);
            ddlCotParam1.Visible = true;

            lblCotParam2.Visible = false;
            ddlCotParam2.Items.Clear();
            ddlCotParam2.Visible = false;

            lblPeriodo.Text = "Configuración fiscal";
            lblAnioInicio.Text = "Año fiscal:";
            lblPeriodo.Visible = true;
            lblAnioInicio.Visible = true;
            txtAnioInicio.Visible = true;

            txtValorSolicitar.Text = FormatoCotizacion(tarifaSeleccionada);
            calculoTotal();
        }
    }
}
