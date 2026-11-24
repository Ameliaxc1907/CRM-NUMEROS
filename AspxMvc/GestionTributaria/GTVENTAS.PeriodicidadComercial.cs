using System;
using System.Linq;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc
{
    public partial class GTVENTAS
    {
        private bool UsarPeriodicidadComercial()
        {
            return !EsSolicitudPreanalisisRenta()
                && (string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase) || EsSolicitudRenovacion)
                && !EsModoCotizacion() && PeriodicidadComercialServicio.Opciones(v.validaNumInt(ddlServicios.SelectedValue)) != null;
        }

        private void RecordarPeriodicidadComercial(Datos.GTCLIENTESSERVICIOS venta)
        {
            if (v.validaNumInt(lblIdVenta.Text) != venta.sec) return;
            LimpiarPeriodicidadComercialTemporal();
            ViewState["PeriodicidadServicioOriginal"] = venta.idServicio ?? 0;
            ViewState["PeriodicidadOriginal"] = venta.periodicidad ?? 0;
            ViewState["PeriodicidadOriginalNula"] = !venta.periodicidad.HasValue;
            if (UsarPeriodicidadComercial())
            {
                string valor = (venta.periodicidad ?? 0).ToString();
                if (ddlPeriodicidad.Items.FindByValue(valor) == null)
                {
                    ddlPeriodicidad.Items.Insert(0, new ListItem(venta.periodicidad.HasValue ? "Periodicidad guardada (ID " + valor + ")" : "Sin periodicidad", valor));
                    ViewState["PeriodicidadCatalogoTemporal"] = valor;
                }
                ddlPeriodicidad.SelectedValue = valor;
            }
        }

        private void LimpiarPeriodicidadComercialTemporal()
        {
            string temporal = Convert.ToString(ViewState["PeriodicidadCatalogoTemporal"]);
            if (temporal != "" && ddlPeriodicidad.Items.FindByValue(temporal) != null) ddlPeriodicidad.Items.Remove(ddlPeriodicidad.Items.FindByValue(temporal));
            ViewState.Remove("PeriodicidadCatalogoTemporal");
            if (ddlPeriodicidad.Items.FindByValue("0") != null) ddlPeriodicidad.Items.Remove(ddlPeriodicidad.Items.FindByValue("0"));
        }

        private void PrepararPeriodicidadComercial()
        {
            if (!UsarPeriodicidadComercial())
            {
                infoPeriodicidadComercial.Visible = false;
                pnlContabilidadVentasPanel.FindControl("contabilidadPeriodicidadAnterior").Visible = true;
                if (EsSolicitudPreanalisisRenta())
                    pnlContabilidadVentasPanel.Visible = ddlPeriodicidad.Visible = false;
                return;
            }
            int servicio = v.validaNumInt(ddlServicios.SelectedValue);
            int original = Convert.ToInt32(ViewState["PeriodicidadServicioOriginal"] ?? 0);
            int guardada = Convert.ToInt32(ViewState["PeriodicidadOriginal"] ?? 0);
            if (original == servicio && guardada == 0 && Convert.ToBoolean(ViewState["PeriodicidadOriginalNula"] ?? false)
                && infoPeriodicidadComercial.Seleccion == 0)
            {
                if (ddlPeriodicidad.Items.FindByValue("0") == null) ddlPeriodicidad.Items.Insert(0, new ListItem("Sin periodicidad", "0"));
                ddlPeriodicidad.SelectedValue = "0";
            }
            int seleccion = PeriodicidadComercialServicio.Preparar(ddlPeriodicidad, servicio, original, guardada);
            string historica = original == servicio && guardada == seleccion
                ? (ddlPeriodicidad.SelectedItem == null ? "Sin periodicidad" : ddlPeriodicidad.SelectedItem.Text) : null;
            infoPeriodicidadComercial.Configurar(servicio, seleccion, historica);
            pnlContabilidadVentasPanel.Visible = true;
            pnlContabilidadVentasPanel.FindControl("contabilidadPeriodicidadAnterior").Visible = false;
            ddlPeriodicidad.Visible = true;
            ddlPeriodicidad.Style["display"] = "none";
        }

        protected void PeriodicidadComercialCambio(object sender, EventArgs e)
        {
            if (!UsarPeriodicidadComercial()) return;
            int seleccion = infoPeriodicidadComercial.Seleccion;
            if (PeriodicidadComercialServicio.Opciones(v.validaNumInt(ddlServicios.SelectedValue)).Contains(seleccion)
                && ddlPeriodicidad.Items.FindByValue(seleccion.ToString()) != null)
            {
                ddlPeriodicidad.SelectedValue = seleccion.ToString();
                if (renovacionActual != null) AplicarPeriodicidadRenovacion(renovacionActual, seleccion);
            }
        }

        private bool ValidarPeriodicidadComercial(bool permitirHistorica = true)
        {
            if (!UsarPeriodicidadComercial()) return true;
            bool valida = PeriodicidadComercialServicio.Valida(v.validaNumInt(ddlServicios.SelectedValue),
                v.validaNumInt(ddlPeriodicidad.SelectedValue),
                permitirHistorica ? Convert.ToInt32(ViewState["PeriodicidadServicioOriginal"] ?? 0) : 0,
                Convert.ToInt32(ViewState["PeriodicidadOriginal"] ?? 0));
            if (!valida) mostrarMensaje("SELECCIONE UNA PERIODICIDAD PERMITIDA PARA EL SERVICIO");
            return valida;
        }

        private int? PeriodicidadComercialParaGuardar()
        {
            int seleccion = v.validaNumInt(ddlPeriodicidad.SelectedValue);
            if (UsarPeriodicidadComercial() && seleccion == 0
                && Convert.ToInt32(ViewState["PeriodicidadServicioOriginal"] ?? 0) == v.validaNumInt(ddlServicios.SelectedValue)
                && Convert.ToBoolean(ViewState["PeriodicidadOriginalNula"] ?? false)) return null;
            return seleccion;
        }
    }
}
