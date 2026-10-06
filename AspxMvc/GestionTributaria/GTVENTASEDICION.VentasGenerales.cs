using System;
using System.Globalization;
using System.Text;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class GTVENTASEDICION
    {
        private string NormalizarNombreServicioEdicion(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;

            string normalizado = texto.Normalize(NormalizationForm.FormD);
            StringBuilder limpio = new StringBuilder();
            foreach (char caracter in normalizado)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
                    limpio.Append(char.ToUpperInvariant(caracter));
            }
            return limpio.ToString();
        }

        private bool EsServicioPagoInmediatoSeleccionado()
        {
            string servicio = ddlServicios.SelectedItem == null ? string.Empty : ddlServicios.SelectedItem.Text;
            string normalizado = NormalizarNombreServicioEdicion(servicio);
            return normalizado.Contains("FACTURACION ELECTRONICA") || normalizado.Contains("PAQUETE DE FACTURACION") ||
                   normalizado.Contains("FIRMA ELECTRONICA");
        }

        private void AplicarRestriccionesPagoServicio()
        {
            bool pagoInmediato = EsServicioPagoInmediatoSeleccionado();
            string seleccionAnterior = ddlCondiciones.SelectedValue;

            if (!pagoInmediato && (ddlCondiciones.Items.FindByValue(CondicionCredito) == null
                || ddlCondiciones.Items.FindByValue(CondicionSinAnticipo) == null))
            {
                cargaCondiciones();
                if (!string.IsNullOrWhiteSpace(seleccionAnterior) &&
                    ddlCondiciones.Items.FindByValue(seleccionAnterior) != null)
                {
                    ddlCondiciones.SelectedValue = seleccionAnterior;
                }
            }

            if (pagoInmediato)
            {
                ListItem credito = ddlCondiciones.Items.FindByValue(CondicionCredito);
                if (credito != null)
                    ddlCondiciones.Items.Remove(credito);
                ListItem sinAnticipo = ddlCondiciones.Items.FindByValue(CondicionSinAnticipo);
                if (sinAnticipo != null)
                    ddlCondiciones.Items.Remove(sinAnticipo);
                if (ddlCondiciones.Items.FindByValue(CondicionContado) != null)
                    ddlCondiciones.SelectedValue = CondicionContado;
            }

            AplicarCondicionPagoEdicion(v.validaNum(lblTotal.Text));
            ConfigurarFacturacionElectronicaEdicion();
        }

        private decimal ObtenerDescuentoPorcentajeEdicion()
        {
            decimal porcentaje = v.validaNum(txtDescuento.Text);
            if (porcentaje < 0m)
                porcentaje = 0m;
            if (porcentaje > 100m)
                porcentaje = 100m;
            txtDescuento.Text = decimal.Round(porcentaje, 2).ToString("0.##");
            return porcentaje;
        }

        private decimal ObtenerBaseImponibleConDescuentoEdicion()
        {
            decimal subtotal = v.validaNum(txtValorSolicitar.Text) + v.validaNum(txtExtra.Text);
            decimal descuento = subtotal * ObtenerDescuentoPorcentajeEdicion() / 100m;
            return decimal.Round(Math.Max(0m, subtotal - descuento), 2);
        }

        protected void txtDescuento_TextChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                return;
            }
            ObtenerDescuentoPorcentajeEdicion();
            calculoTotal();
        }
    }
}
