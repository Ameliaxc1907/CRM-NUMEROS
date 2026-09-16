namespace AspxMvc.GestionTributaria
{
    public partial class AnexoPatrimonialAnalisis
    {
        protected global::System.Web.UI.WebControls.Label lblNombreCliente;
        protected global::System.Web.UI.WebControls.Label lblRucCliente;
        protected global::System.Web.UI.WebControls.Label lblAnioFiscal;
        protected global::System.Web.UI.WebControls.Label lblSecServicio;
        protected global::System.Web.UI.WebControls.HyperLink lnkVolverFlujo;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl pillValidacion;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl pillConfirmacion;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl pillArchivo;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl pillFinalizado;
        protected global::System.Web.UI.WebControls.Panel pnlMensajeGeneral;
        protected global::System.Web.UI.WebControls.Label lblMensajeGeneral;
        protected global::System.Web.UI.WebControls.Panel pnlSinServicioAnterior;
        protected global::System.Web.UI.WebControls.Label lblAvisoSinServicioAnterior;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl divReferencia;
        protected global::System.Web.UI.WebControls.Label lblAnioAnteriorTexto;
        protected global::System.Web.UI.WebControls.Label lblDetalleReferencia;
        protected global::System.Web.UI.WebControls.Label lblBadgeReferencia;
        // Categoría A: Dinero e Inversiones
        protected global::System.Web.UI.WebControls.Label lblEstadoDinero;
        protected global::System.Web.UI.WebControls.Button btnGuardarDinero;
        protected global::System.Web.UI.WebControls.Button btnConfirmarDinero;
        protected global::System.Web.UI.WebControls.Repeater rptDinero;
        protected global::System.Web.UI.WebControls.Panel pnlSinDinero;

        // Categoría B: Capital y Participaciones
        protected global::System.Web.UI.WebControls.Label lblEstadoCapital;
        protected global::System.Web.UI.WebControls.Button btnGuardarCapital;
        protected global::System.Web.UI.WebControls.Button btnConfirmarCapital;
        protected global::System.Web.UI.WebControls.Repeater rptCapital;
        protected global::System.Web.UI.WebControls.Panel pnlSinCapital;

        // Categoría C: Cuentas por Cobrar
        protected global::System.Web.UI.WebControls.Label lblEstadoCobrar;
        protected global::System.Web.UI.WebControls.Button btnGuardarCobrar;
        protected global::System.Web.UI.WebControls.Button btnConfirmarCobrar;
        protected global::System.Web.UI.WebControls.Repeater rptCobrar;
        protected global::System.Web.UI.WebControls.Panel pnlSinCobrar;

        // Categoría D: Bienes Muebles
        protected global::System.Web.UI.WebControls.Label lblEstadoMuebles;
        protected global::System.Web.UI.WebControls.Button btnGuardarMuebles;
        protected global::System.Web.UI.WebControls.Button btnConfirmarMuebles;
        protected global::System.Web.UI.WebControls.Repeater rptMuebles;
        protected global::System.Web.UI.WebControls.Panel pnlSinMuebles;

        // Categoría E: Vehículos
        protected global::System.Web.UI.WebControls.Label lblEstadoVehiculos;
        protected global::System.Web.UI.WebControls.Button btnGuardarVehiculos;
        protected global::System.Web.UI.WebControls.Button btnConfirmarVehiculos;
        protected global::System.Web.UI.WebControls.Repeater rptVehiculos;
        protected global::System.Web.UI.WebControls.Panel pnlSinVehiculos;

        // Categoría F: Derechos
        protected global::System.Web.UI.WebControls.Label lblEstadoDerechos;
        protected global::System.Web.UI.WebControls.Button btnGuardarDerechos;
        protected global::System.Web.UI.WebControls.Button btnConfirmarDerechos;
        protected global::System.Web.UI.WebControls.Repeater rptDerechos;
        protected global::System.Web.UI.WebControls.Panel pnlSinDerechos;

        // Categoría G: Inmuebles
        protected global::System.Web.UI.WebControls.Label lblEstadoInmuebles;
        protected global::System.Web.UI.WebControls.Button btnGuardarInmuebles;
        protected global::System.Web.UI.WebControls.Button btnConfirmarInmuebles;
        protected global::System.Web.UI.WebControls.Repeater rptInmuebles;
        protected global::System.Web.UI.WebControls.Panel pnlSinInmuebles;

        // Categoría H: Otros Activos
        protected global::System.Web.UI.WebControls.Label lblEstadoOtrosActivos;
        protected global::System.Web.UI.WebControls.Button btnGuardarOtrosActivos;
        protected global::System.Web.UI.WebControls.Button btnConfirmarOtrosActivos;
        protected global::System.Web.UI.WebControls.Repeater rptOtrosActivos;
        protected global::System.Web.UI.WebControls.Panel pnlSinOtrosActivos;

        // Categoría I: Pasivos
        protected global::System.Web.UI.WebControls.Label lblEstadoPasivos;
        protected global::System.Web.UI.WebControls.Button btnGuardarPasivos;
        protected global::System.Web.UI.WebControls.Button btnConfirmarPasivos;
        protected global::System.Web.UI.WebControls.Repeater rptPasivos;
        protected global::System.Web.UI.WebControls.Panel pnlSinPasivos;

        // Variación Patrimonial
        protected global::System.Web.UI.WebControls.Label lblEstadoVariacion;
        protected global::System.Web.UI.WebControls.Label lblVarPatActual;
        protected global::System.Web.UI.WebControls.Label lblVarPatAnterior;
        protected global::System.Web.UI.WebControls.Label lblVarPatCrecimiento;
        protected global::System.Web.UI.WebControls.Label lblVarPatDecrecimiento;
        protected global::System.Web.UI.WebControls.Panel pnlJustificacionCrecimiento;
        protected global::System.Web.UI.WebControls.DropDownList ddlJustificacionVariacion;
        protected global::System.Web.UI.WebControls.Button btnGuardarJustificacion;
        protected global::System.Web.UI.WebControls.Panel pnlSinJustificacionRequerida;

        // Resumen
        protected global::System.Web.UI.WebControls.Label lblResumenBadge;
        protected global::System.Web.UI.WebControls.Label lblResumenCantDin;
        protected global::System.Web.UI.WebControls.Label lblResumenValDin;
        protected global::System.Web.UI.WebControls.Label lblResumenEstDin;
        protected global::System.Web.UI.WebControls.Label lblResumenCantCap;
        protected global::System.Web.UI.WebControls.Label lblResumenValCap;
        protected global::System.Web.UI.WebControls.Label lblResumenEstCap;
        protected global::System.Web.UI.WebControls.Label lblResumenCantCob;
        protected global::System.Web.UI.WebControls.Label lblResumenValCob;
        protected global::System.Web.UI.WebControls.Label lblResumenEstCob;
        protected global::System.Web.UI.WebControls.Label lblResumenCantMue;
        protected global::System.Web.UI.WebControls.Label lblResumenValMue;
        protected global::System.Web.UI.WebControls.Label lblResumenEstMue;
        protected global::System.Web.UI.WebControls.Label lblResumenCantVeh;
        protected global::System.Web.UI.WebControls.Label lblResumenValVeh;
        protected global::System.Web.UI.WebControls.Label lblResumenEstVeh;
        protected global::System.Web.UI.WebControls.Label lblResumenCantDer;
        protected global::System.Web.UI.WebControls.Label lblResumenValDer;
        protected global::System.Web.UI.WebControls.Label lblResumenEstDer;
        protected global::System.Web.UI.WebControls.Label lblResumenCantInm;
        protected global::System.Web.UI.WebControls.Label lblResumenValInm;
        protected global::System.Web.UI.WebControls.Label lblResumenEstInm;
        protected global::System.Web.UI.WebControls.Label lblResumenCantOtr;
        protected global::System.Web.UI.WebControls.Label lblResumenValOtr;
        protected global::System.Web.UI.WebControls.Label lblResumenEstOtr;
        protected global::System.Web.UI.WebControls.Label lblResumenCantPas;
        protected global::System.Web.UI.WebControls.Label lblResumenValPas;
        protected global::System.Web.UI.WebControls.Label lblResumenEstPas;
        protected global::System.Web.UI.WebControls.Label lblResumenDetVar;
        protected global::System.Web.UI.WebControls.Label lblResumenValVar;
        protected global::System.Web.UI.WebControls.Label lblResumenEstVar;
        protected global::System.Web.UI.WebControls.Label lblAnalisisEstadoTitulo;
        protected global::System.Web.UI.WebControls.Label lblAnalisisEstadoDetalle;
        protected global::System.Web.UI.WebControls.Button btnConfirmarAnalisis;
        protected global::System.Web.UI.WebControls.Button btnConfirmarTodoVacio;

        // Archivo y Finalización
        protected global::System.Web.UI.WebControls.Label lblArchivoBadge;
        protected global::System.Web.UI.WebControls.Label lblNombreArchivoZip;
        protected global::System.Web.UI.WebControls.Label lblNombreArchivoXml;
        protected global::System.Web.UI.WebControls.Button btnDescargarZip;
        protected global::System.Web.UI.WebControls.Label lblFinalizadoBadge;
        protected global::System.Web.UI.WebControls.Button btnFinalizarServicio;
    }
}
