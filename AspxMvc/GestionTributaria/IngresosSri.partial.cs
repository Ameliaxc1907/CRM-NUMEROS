using System;
using System.Globalization;
using System.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class Ingresos
    {
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (!IsPostBack)
                AplicarPrefillSriIngresos();
        }

        void AplicarPrefillSriIngresos()
        {
            var prefill = Session[Clases.SriComprobantesClient.SessionPrefillKey] as Clases.SriDocumentoPrefill;
            if (prefill == null || prefill.TipoComprobante != 6)
                return;

            txtSerieRet.Text = prefill.Serie;
            txtNumCompr.Text = prefill.NumeroDocumento;
            txtRucAgenteRet.Text = prefill.Ruc;
            txtRazonSocialRet.Text = prefill.RazonSocial;
            txtSerieFacRet.Text = prefill.SerieDocumentoRelacionado;
            txtFacturaAsociadaRet.Text = prefill.NumeroDocumentoRelacionado;
            txtBaseImp.Text = NormalizarNumeroSri(prefill.BaseRetRenta);
            txtPorRetRenta.Text = NormalizarNumeroSri(prefill.PorcentajeRetRenta);
            txtValorRet.Text = NormalizarNumeroSri(prefill.ValorRetRenta);
            txtBaseIva.Text = NormalizarNumeroSri(prefill.BaseIva);
            txtPorRetIva.Text = NormalizarNumeroSri(prefill.PorcentajeRetIva);
            txtValorRetIva.Text = NormalizarNumeroSri(prefill.ValorRetIva);
            txtFechaEmi.SelectedDate = ParsearFechaSri(prefill.FechaEmision);

            Session.Remove(Clases.SriComprobantesClient.SessionPrefillKey);
            ScriptManager.RegisterStartupScript(this, GetType(), "sriIngresosRet", "alert('Documento SRI cargado en Retencion de Ingresos. Revise los campos y luego grabe.');", true);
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
    }
}
