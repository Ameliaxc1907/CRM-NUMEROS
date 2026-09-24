namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class RegistroPago
    {
        protected global::System.Web.UI.WebControls.Label lblSchemaWarning;
        protected global::System.Web.UI.WebControls.Label lblMessage;
        protected global::System.Web.UI.WebControls.TextBox txtCliente;
        protected global::System.Web.UI.WebControls.HiddenField hfClienteId;
        protected global::System.Web.UI.WebControls.Literal litClientesDatalist;
        protected global::System.Web.UI.WebControls.DropDownList ddlDocumento;
        protected global::System.Web.UI.WebControls.Panel pnlSolicitudCobranza;
        protected global::System.Web.UI.WebControls.Label lblSolicitudCobranza;
        protected global::System.Web.UI.WebControls.TextBox txtComentarioSolicitudCobranza;
        protected global::System.Web.UI.WebControls.Button btnEnviarSolicitudCobranza;
        protected global::System.Web.UI.WebControls.TextBox txtFechaPago;
        protected global::System.Web.UI.WebControls.DropDownList ddlMetodoPago;
        protected global::System.Web.UI.WebControls.TextBox txtMonto;
        protected global::System.Web.UI.WebControls.TextBox txtReferencia;
        protected global::System.Web.UI.WebControls.FileUpload fuComprobante;
        protected global::System.Web.UI.WebControls.TextBox txtObservacion;
        protected global::System.Web.UI.WebControls.Button btnGuardar;
        protected global::System.Web.UI.WebControls.Label lblCliente;
        protected global::System.Web.UI.WebControls.Label lblDocumento;
        protected global::System.Web.UI.WebControls.Label lblMontoOriginal;
        protected global::System.Web.UI.WebControls.Label lblSaldoPendiente;
        protected global::System.Web.UI.WebControls.Label lblEstadoDocumento;
        protected global::System.Web.UI.WebControls.Label lblFechaVencimiento;
        protected global::System.Web.UI.WebControls.Label lblDiasMora;
        protected global::System.Web.UI.WebControls.TextBox txtMotivoAnulacion;
        protected global::System.Web.UI.WebControls.GridView gvPagos;
        protected global::System.Web.UI.WebControls.GridView gvPendientesIngresados;
    
        protected global::System.Web.UI.WebControls.TextBox txtClienteGlobal;
        protected global::System.Web.UI.WebControls.HiddenField hfClienteGlobalId;
        protected global::System.Web.UI.WebControls.Literal litClientesGlobalDatalist;
        protected global::System.Web.UI.WebControls.DropDownList ddlServicioPropio;
        protected global::System.Web.UI.WebControls.TextBox txtMontoServicioPropio;
        protected global::System.Web.UI.WebControls.Button btnAgregarServicioPropio;
        protected global::System.Web.UI.WebControls.TextBox txtMontoGlobal;
        protected global::System.Web.UI.WebControls.TextBox txtFechaPagoGlobal;
        protected global::System.Web.UI.WebControls.DropDownList ddlMetodoPagoGlobal;
        protected global::System.Web.UI.WebControls.TextBox txtReferenciaGlobal;
        protected global::System.Web.UI.WebControls.FileUpload fuComprobanteGlobal;
        protected global::System.Web.UI.WebControls.TextBox txtObservacionGlobal;
        protected global::System.Web.UI.WebControls.Label lblSaldoGlobal;
        protected global::System.Web.UI.WebControls.Label lblTotalDistribuido;
        protected global::System.Web.UI.WebControls.Label lblSaldoPorAsignar;
        protected global::System.Web.UI.WebControls.LinkButton btnUsarClienteGlobal;

        protected global::System.Web.UI.WebControls.TextBox txtClienteDestinoGlobal;
        protected global::System.Web.UI.WebControls.HiddenField hfClienteDestinoGlobalId;
        protected global::System.Web.UI.WebControls.Literal litClientesDestinoDatalist;
        protected global::System.Web.UI.WebControls.DropDownList ddlDocumentoDestinoGlobal;
        protected global::System.Web.UI.WebControls.TextBox txtMontoDistribucionGlobal;
        protected global::System.Web.UI.WebControls.Button btnAgregarDistribucionGlobal;
        protected global::System.Web.UI.WebControls.GridView gvDistribucionesGlobales;
        protected global::System.Web.UI.WebControls.Button btnRegistrarPagoGlobal;
    }
}
