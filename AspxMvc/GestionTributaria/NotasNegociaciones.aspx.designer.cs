namespace AspxMvc.GestionTributaria
{
    public partial class NotasNegociaciones
    {
        protected global::System.Web.UI.UpdatePanel upGeneral;
        protected global::System.Web.UI.WebControls.Panel pnlMensaje;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl divAlert;
        protected global::System.Web.UI.WebControls.Literal litMensaje;
        protected global::System.Web.UI.WebControls.HiddenField hfTabActiva;
        protected global::System.Web.UI.WebControls.HiddenField hfTramiteId;

        protected global::System.Web.UI.WebControls.Panel pnlTabNotas;
        protected global::System.Web.UI.WebControls.TextBox txtFiltroTexto;
        protected global::System.Web.UI.WebControls.DropDownList ddlFiltroEstado;
        protected global::System.Web.UI.WebControls.DropDownList ddlFiltroServicio;
        protected global::System.Web.UI.WebControls.Button btnBuscar;
        protected global::System.Web.UI.WebControls.Button btnLimpiar;
        protected global::System.Web.UI.WebControls.Literal litCountFinalizados;
        protected global::System.Web.UI.WebControls.GridView gvHistoricoFinalizados;
        protected global::System.Web.UI.WebControls.GridView gvNotas;

        protected global::System.Web.UI.WebControls.Panel pnlDetalleEdicion;
        protected global::System.Web.UI.WebControls.Label lblDetalleTitulo;

        protected global::System.Web.UI.WebControls.TextBox txtResNumero;
        protected global::System.Web.UI.WebControls.TextBox txtResFecha;
        protected global::System.Web.UI.WebControls.TextBox txtResolucionEmision;
        protected global::System.Web.UI.WebControls.TextBox txtResCapital;
        protected global::System.Web.UI.WebControls.TextBox txtResTotal;
        protected global::System.Web.UI.WebControls.TextBox txtResInteres;
        protected global::System.Web.UI.WebControls.TextBox txtResCompensada;
        protected global::System.Web.UI.WebControls.TextBox txtResNeto;
        protected global::System.Web.UI.WebControls.DropDownList ddlResFormaPago;
        protected global::System.Web.UI.WebControls.TextBox txtResNotaCredito;
        protected global::System.Web.UI.WebControls.TextBox txtCodigoEndoso;

        protected global::System.Web.UI.WebControls.TextBox txtBuscarLoteBolsa;
        protected global::System.Web.UI.WebControls.Label lblMensajeLoteBolsa;
        protected global::System.Web.UI.WebControls.TextBox txtTasaDescuento;
        protected global::System.Web.UI.WebControls.TextBox txtValorDescuento;
        protected global::System.Web.UI.WebControls.TextBox txtFechaLiquidacion;
        protected global::System.Web.UI.WebControls.TextBox txtSubtotalALiquidar;
        protected global::System.Web.UI.WebControls.TextBox txtPorcentajeComision;
        protected global::System.Web.UI.WebControls.TextBox txtValorComision;
        protected global::System.Web.UI.WebControls.TextBox txtSubtotal;

        protected global::System.Web.UI.WebControls.Label lblDetalleMensaje;
        protected global::System.Web.UI.WebControls.Button btnGuardarBorrador;
        protected global::System.Web.UI.WebControls.Button btnGuardarYCerrar;
        protected global::System.Web.UI.WebControls.Button btnCancelar;

        protected global::System.Web.UI.WebControls.Panel pnlTabBolsa;
        protected global::System.Web.UI.WebControls.Literal litCountBolsa;
        protected global::System.Web.UI.WebControls.GridView gvBolsa;
        protected global::System.Web.UI.WebControls.TextBox txtBolsaFecha;
        protected global::System.Web.UI.WebControls.TextBox txtBolsaLiquidacionId;
        protected global::System.Web.UI.WebControls.Label lblMensajeBolsaId;
        protected global::System.Web.UI.WebControls.TextBox txtBolsaValorNegociado;
        protected global::System.Web.UI.WebControls.TextBox txtBolsaValorAcreditado;
        protected global::System.Web.UI.WebControls.TextBox txtBolsaTasaNegociada;
        protected global::System.Web.UI.WebControls.TextBox txtBolsaComision;
        protected global::System.Web.UI.WebControls.TextBox txtBolsaTasaAplicable;
        protected global::System.Web.UI.WebControls.Button btnGuardarBolsa;
        protected global::System.Web.UI.WebControls.Panel pnlModalReembolso;
        protected global::System.Web.UI.WebControls.HiddenField hfReembBolsaId;
        protected global::System.Web.UI.WebControls.TextBox txtReembLiqId;
        protected global::System.Web.UI.WebControls.TextBox txtReembFecha;
        protected global::System.Web.UI.WebControls.TextBox txtReembRuc;
        protected global::System.Web.UI.WebControls.TextBox txtReembSerie;
        protected global::System.Web.UI.WebControls.TextBox txtReembNumFac;
        protected global::System.Web.UI.WebControls.TextBox txtReembTarifa;
        protected global::System.Web.UI.WebControls.TextBox txtReembBase;
        protected global::System.Web.UI.WebControls.TextBox txtReembIva;
        protected global::System.Web.UI.WebControls.Button btnCancelarReembolso;
        protected global::System.Web.UI.WebControls.Button btnEmitirReembolso;
        protected global::System.Web.UI.WebControls.Panel pnlModalPagoNeg;
        protected global::System.Web.UI.WebControls.HiddenField hfPagoNegBolsaId;
        protected global::System.Web.UI.WebControls.TextBox txtPagoNegLiqId;
        protected global::System.Web.UI.WebControls.TextBox txtPagoNegFecha;
        protected global::System.Web.UI.WebControls.TextBox txtPagoNegCompraSec;
        protected global::System.Web.UI.WebControls.TextBox txtPagoNegMonto;
        protected global::System.Web.UI.WebControls.DropDownList ddlPagoNegNcSri;
        protected global::System.Web.UI.WebControls.TextBox txtPagoNegObs;
        protected global::System.Web.UI.WebControls.Button btnCancelarPagoNeg;
        protected global::System.Web.UI.WebControls.Button btnGuardarPagoNeg;
        protected global::System.Web.UI.WebControls.TextBox txtNcRucEmisor;
        protected global::System.Web.UI.WebControls.TextBox txtNcRucBenef;
        protected global::System.Web.UI.WebControls.TextBox txtNcNumero;
        protected global::System.Web.UI.WebControls.TextBox txtNcValor;
        protected global::System.Web.UI.WebControls.TextBox txtNcFecha;
        protected global::System.Web.UI.WebControls.TextBox txtNcClaveAcceso;
        protected global::System.Web.UI.WebControls.Button btnRegistrarNcSri;
        protected global::System.Web.UI.WebControls.GridView gvAbonosBolsa;
    }
}
