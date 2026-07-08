using System;
using System.Globalization;
using System.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class Compras
    {
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (!IsPostBack)
                AplicarPrefillSriCompras();
        }

        void AplicarPrefillSriCompras()
        {
            var prefill = Session[Clases.SriComprobantesClient.SessionPrefillKey] as Clases.SriDocumentoPrefill;
            if (prefill == null)
                return;

            if (prefill.TipoComprobante == 1)
            {
                txtSerie.Text = prefill.Serie;
                txtNumFac.Text = prefill.NumeroDocumento;
                txtRuc.Text = prefill.Ruc;
                txtRazonSocial.Text = prefill.RazonSocial;
                txtConcepto.Text = prefill.Concepto;
                txtBase.Text = NormalizarNumeroSri(prefill.BaseImponible);
                txtIva.Text = NormalizarNumeroSri(prefill.ValorImpuesto);
                SeleccionarValor(ddlTarifa, prefill.Tarifa);
                txtFechaEmi0.SelectedDate = ParsearFechaSri(prefill.FechaEmision);
                Session.Remove(Clases.SriComprobantesClient.SessionPrefillKey);
                ScriptManager.RegisterStartupScript(this, GetType(), "sriComprasFactura", "alert('Documento SRI cargado en Compras. Revise los campos y luego grabe.');", true);
                return;
            }

            if (prefill.TipoComprobante == 3)
            {
                txtSerieNC.Text = prefill.Serie;
                txtNumNC.Text = prefill.NumeroDocumento;
                txtNumIdenNC.Text = prefill.Ruc;
                txtRazonNC.Text = prefill.RazonSocial;
                txtConceptoNC.Text = prefill.Concepto;
                txtSerieFacNC.Text = prefill.SerieDocumentoRelacionado;
                txtNumFacNC.Text = prefill.NumeroDocumentoRelacionado;
                txtBaseNC.Text = NormalizarNumeroSri(prefill.BaseImponible);
                txtIvaNC.Text = NormalizarNumeroSri(prefill.ValorImpuesto);
                SeleccionarValor(ddlTarifaNC, prefill.Tarifa);
                txtFechaNC.SelectedDate = ParsearFechaSri(prefill.FechaEmision);
                Session.Remove(Clases.SriComprobantesClient.SessionPrefillKey);
                ScriptManager.RegisterStartupScript(this, GetType(), "sriComprasNc", "alert('Documento SRI cargado en Nota de credito de Compras. Revise los campos y luego grabe.');", true);
            }
        }

        DateTime? ParsearFechaSri(string fecha)
        {
            DateTime valor;
            if (DateTime.TryParseExact(fecha ?? string.Empty, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out valor))
                return valor;
            if (DateTime.TryParse(fecha, out valor))
                return valor;
            return null;
        }

        string NormalizarNumeroSri(string valor)
        {
            decimal numero;
            if (decimal.TryParse((valor ?? string.Empty).Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out numero))
                return decimal.Round(numero, 2).ToString(CultureInfo.InvariantCulture);
            return string.IsNullOrWhiteSpace(valor) ? "0" : valor;
        }

        void SeleccionarValor(System.Web.UI.WebControls.DropDownList lista, string valor)
        {
            if (lista == null || string.IsNullOrWhiteSpace(valor))
                return;

            var item = lista.Items.FindByValue(valor);
            if (item != null)
            {
                lista.SelectedValue = valor;
                return;
            }

            decimal numero;
            if (decimal.TryParse(valor.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out numero))
            {
                string entero = decimal.Truncate(numero) == numero
                    ? numero.ToString("0", CultureInfo.InvariantCulture)
                    : numero.ToString("0.##", CultureInfo.InvariantCulture);
                item = lista.Items.FindByValue(entero);
                if (item != null)
                    lista.SelectedValue = entero;
            }
        }
    }
}
