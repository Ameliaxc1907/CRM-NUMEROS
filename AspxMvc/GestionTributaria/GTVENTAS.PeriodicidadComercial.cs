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
            return !EsSolicitudPreanalisisReclamo()
                && (string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase) || EsSolicitudRenovacion || EsFlujoVentaDefinitivaOContinuacionPreanalisis())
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
                var pnlAnterior = pnlContabilidadVentasPanel.FindControl("contabilidadPeriodicidadAnterior");
                if (pnlAnterior != null) pnlAnterior.Visible = !EsSolicitudPreanalisisReclamo();
                if (EsSolicitudPreanalisisReclamo())
                {
                    pnlContabilidadVentasPanel.Visible = false;
                    ddlPeriodicidad.Visible = false;
                }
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
                ActualizarMensajeCoherenciaPeriodicidadDefinitiva(seleccion, true);
            }
        }

        private bool ActualizarMensajeCoherenciaPeriodicidadDefinitiva(int seleccion, bool mostrarAlerta = false)
        {
            if (!EsVentaDefinitivaRetencionIva())
                return true;

            try
            {
                int a1, m1, a2, m2;
                DateTime fDesde, fHasta;
                string aIni = txtAnioInicio != null ? txtAnioInicio.SelectedValue : string.Empty;
                string mIni = ddlMesInicio != null ? ddlMesInicio.SelectedValue : string.Empty;
                string aFin = txtAnioFinal != null ? txtAnioFinal.SelectedValue : string.Empty;
                string mFin = ddlMesFinal != null ? ddlMesFinal.SelectedValue : string.Empty;
                GestionTributaria.OrdenesDevolucionesGestionService.ValidarYConstruirPeriodoRetencionIva(
                    v.validaNumInt(ddlServicios.SelectedValue), aIni, mIni, aFin, mFin,
                    out a1, out m1, out a2, out m2, out fDesde, out fHasta);

                string detalleSemestre;
                GestionTributaria.OrdenesDevolucionesGestionService.ValidarCoherenciaPeriodoYPeriodicidad(
                    v.validaNumInt(ddlServicios.SelectedValue), seleccion, fDesde, fHasta, out detalleSemestre);
                infoPeriodicidadComercial.MostrarDetallePeriodo("Período fiscal transferido del preanálisis: " + detalleSemestre, false);
                return true;
            }
            catch (Exception ex)
            {
                infoPeriodicidadComercial.MostrarDetallePeriodo(ex.Message, true);
                if (mostrarAlerta) mostrarMensaje(ex.Message);
                return false;
            }
        }

        private bool ValidarPeriodicidadComercial(bool permitirHistorica = true)
        {
            if (!UsarPeriodicidadComercial()) return true;
            int srvId = v.validaNumInt(ddlServicios.SelectedValue);
            int sel = v.validaNumInt(ddlPeriodicidad.SelectedValue);
            bool valida = PeriodicidadComercialServicio.Valida(srvId, sel,
                permitirHistorica ? Convert.ToInt32(ViewState["PeriodicidadServicioOriginal"] ?? 0) : 0,
                Convert.ToInt32(ViewState["PeriodicidadOriginal"] ?? 0));
            if (!valida)
            {
                mostrarMensaje("SELECCIONE UNA PERIODICIDAD PERMITIDA PARA EL SERVICIO");
                return false;
            }
            return ActualizarMensajeCoherenciaPeriodicidadDefinitiva(sel, true);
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
