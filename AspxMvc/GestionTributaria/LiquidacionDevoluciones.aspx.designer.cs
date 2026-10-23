namespace AspxMvc.GestionTributaria
{
    public partial class LiquidacionDevoluciones
    {
        protected global::System.Web.UI.WebControls.Label lblPorcentajeIva;
        protected global::System.Web.UI.WebControls.Label lblIvaHonorarios;
        protected global::System.Web.UI.WebControls.Label lblTotalHonorarios;
        protected global::System.Web.UI.WebControls.Label lblRetencionProvisional;
        protected global::System.Web.UI.WebControls.Content Content1;
        protected global::System.Web.UI.WebControls.Content Content2;
        protected global::System.Web.UI.WebControls.HiddenField hfIdTramite;
        protected global::System.Web.UI.WebControls.HiddenField hfIdOrden;
        protected global::System.Web.UI.WebControls.HiddenField hfIdVenta;
        protected global::System.Web.UI.WebControls.HiddenField hfIdLiquidacion;
        protected global::System.Web.UI.WebControls.HyperLink lnkVolver;
        protected global::System.Web.UI.WebControls.Label lblMensaje;
        protected global::System.Web.UI.WebControls.Label lblNroProceso;
        protected global::System.Web.UI.WebControls.Label lblTramiteNum;
        protected global::System.Web.UI.WebControls.Label lblCliente;
        protected global::System.Web.UI.WebControls.Label lblRuc;
        protected global::System.Web.UI.WebControls.Label lblNroResolucion;
        protected global::System.Web.UI.WebControls.Label lblFechaResolucion;
        protected global::System.Web.UI.WebControls.Label lblFormaPagoSRI;
        protected global::System.Web.UI.WebControls.Label lblNumeroNotaCreditoSRI;
        protected global::System.Web.UI.WebControls.Label lblCapitalAprobado;
        protected global::System.Web.UI.WebControls.Label lblTotalConIntereses;
        protected global::System.Web.UI.WebControls.Label lblInteresesAprobado;
        protected global::System.Web.UI.WebControls.Label lblCompensacion;
        protected global::System.Web.UI.WebControls.Label lblNetoDevueltoSRI;
        protected global::System.Web.UI.WebControls.DropDownList ddlBaseCalculo;
        protected global::System.Web.UI.WebControls.Label lblMontoBase;
        protected global::System.Web.UI.WebControls.TextBox txtPorcentajePactado;
        protected global::System.Web.UI.WebControls.TextBox txtDescuentoFinanciero;
        protected global::System.Web.UI.WebControls.Button btnCalcularHonorarios;
        protected global::System.Web.UI.WebControls.Label lblHonorariosCalculados;
        protected global::System.Web.UI.WebControls.TextBox txtHonorariosFinal;
        protected global::System.Web.UI.WebControls.TextBox txtMotivoAjuste;
        protected global::System.Web.UI.WebControls.Label lblSubtotalCliente;
        protected global::System.Web.UI.WebControls.Panel pnlEndoso;
        protected global::System.Web.UI.WebControls.TextBox txtNumeroNotaCredito;
        protected global::System.Web.UI.WebControls.TextBox txtCodigoEndoso;
        protected global::System.Web.UI.WebControls.Label lblEstadoBadge;
        protected global::System.Web.UI.WebControls.Label lblAuditoria;
        protected global::System.Web.UI.WebControls.Button btnEmitirLiquidacion;
        protected global::System.Web.UI.WebControls.Button btnRegistrarAceptacion;
        protected global::System.Web.UI.WebControls.Panel pnlDocumentosLiquidacion;
        protected global::System.Web.UI.WebControls.HiddenField hfHojaLiquidacionId;
        protected global::System.Web.UI.WebControls.Button btnGenerarHoja;
        protected global::System.Web.UI.WebControls.Button btnVerificarEndoso;
        protected global::System.Web.UI.WebControls.FileUpload fuFirma;
        protected global::System.Web.UI.WebControls.FileUpload fuEndoso;
        protected global::System.Web.UI.WebControls.CheckBox chkFirmaRevisada;
        protected global::System.Web.UI.WebControls.CheckBox chkEndosoRevisado;
        protected global::System.Web.UI.WebControls.HyperLink lnkHojaLiquidacion;
        protected global::System.Web.UI.WebControls.HyperLink lnkFirmaLiquidacion;
        protected global::System.Web.UI.WebControls.HyperLink lnkEndosoLiquidacion;
        protected global::System.Web.UI.WebControls.Label lblReferenciaHoja;

        // Fase 7: Cruce de Cartera
        protected global::System.Web.UI.WebControls.Panel pnlCruceCartera;
        protected global::System.Web.UI.WebControls.Label lblDisponibleCruce;
        protected global::System.Web.UI.WebControls.GridView gvCarteraCliente;
        protected global::System.Web.UI.WebControls.Panel pnlDeudasYaCompensadas;
        protected global::System.Web.UI.WebControls.GridView gvDeudasCompensadas;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl divAccionCartera;
        protected global::System.Web.UI.WebControls.Button btnAplicarCartera;
        protected global::System.Web.UI.WebControls.Button btnCerrarSinCartera;

        // Fase 7: Factura de Honorarios
        protected global::System.Web.UI.WebControls.Panel pnlFacturaHonorarios;
        protected global::System.Web.UI.WebControls.TextBox txtNumeroFactura;
        protected global::System.Web.UI.WebControls.TextBox txtFechaFactura;
        protected global::System.Web.UI.WebControls.TextBox txtMontoFacturadoHonorarios;
        protected global::System.Web.UI.WebControls.Button btnRegistrarFactura;
        protected global::System.Web.UI.WebControls.Label lblFacturaRegistradaInfo;
    }
}
