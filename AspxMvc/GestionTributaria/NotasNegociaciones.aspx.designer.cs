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
        protected global::System.Web.UI.WebControls.TextBox txtResCapital;
        protected global::System.Web.UI.WebControls.TextBox txtResTotal;
        protected global::System.Web.UI.WebControls.TextBox txtResInteres;
        protected global::System.Web.UI.WebControls.TextBox txtResCompensada;
        protected global::System.Web.UI.WebControls.TextBox txtResNeto;
        protected global::System.Web.UI.WebControls.DropDownList ddlResFormaPago;
        protected global::System.Web.UI.WebControls.TextBox txtResNotaCredito;
        protected global::System.Web.UI.WebControls.TextBox txtCodigoEndoso;
        protected global::System.Web.UI.WebControls.TextBox txtFechaAcreditacionFinal;
        protected global::System.Web.UI.WebControls.HyperLink lnkIrALiquidacionComercial;

        protected global::System.Web.UI.WebControls.TextBox txtBuscarLoteBolsa;
        protected global::System.Web.UI.WebControls.Label lblMensajeLoteBolsa;
        protected global::System.Web.UI.WebControls.TextBox txtTasaDescuento;
        protected global::System.Web.UI.WebControls.TextBox txtValorDescuento;
        protected global::System.Web.UI.WebControls.TextBox txtFechaLiquidacion;
        protected global::System.Web.UI.WebControls.TextBox txtDiasHastaNeg;
        protected global::System.Web.UI.WebControls.TextBox txtDiasDesdeNeg;
        protected global::System.Web.UI.WebControls.TextBox txtSubtotalALiquidar;
        protected global::System.Web.UI.WebControls.TextBox txtPorcentajeComision;
        protected global::System.Web.UI.WebControls.TextBox txtValorComision;
        protected global::System.Web.UI.WebControls.TextBox txtSubtotal;
        protected global::System.Web.UI.WebControls.TextBox txtSaldoSistema;
        protected global::System.Web.UI.WebControls.TextBox txtValorPendienteNumeros;
        protected global::System.Web.UI.WebControls.TextBox txtLiquidoTransferir;

        protected global::System.Web.UI.WebControls.TextBox txtBanco;
        protected global::System.Web.UI.WebControls.DropDownList ddlTipoCuenta;
        protected global::System.Web.UI.WebControls.TextBox txtNumeroCuenta;
        protected global::System.Web.UI.WebControls.TextBox txtCorreo;
        protected global::System.Web.UI.WebControls.TextBox txtPago1;
        protected global::System.Web.UI.WebControls.TextBox txtFechaPago1;
        protected global::System.Web.UI.WebControls.TextBox txtPago2;
        protected global::System.Web.UI.WebControls.TextBox txtFechaPago2;
        protected global::System.Web.UI.WebControls.TextBox txtSaldo;
        protected global::System.Web.UI.WebControls.TextBox txtIndicadorPendiente;
        protected global::System.Web.UI.WebControls.TextBox txtObservaciones;

        protected global::System.Web.UI.WebControls.Literal litCountFinalizadosForm;
        protected global::System.Web.UI.WebControls.GridView gvHistoricoForm;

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
    }
}
