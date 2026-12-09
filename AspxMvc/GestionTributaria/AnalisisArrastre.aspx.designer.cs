//------------------------------------------------------------------------------
// <generado automáticamente>
//     Este código fue generado por una herramienta.
//
//     Los cambios en este archivo podrían causar un comportamiento incorrecto y se perderán si
//     se vuelve a generar el código. 
// </generado automáticamente>
//------------------------------------------------------------------------------

namespace AspxMvc.GestionTributaria
{
    public partial class AnalisisArrastre
    {
        protected global::System.Web.UI.WebControls.Panel pnlExito;
        protected global::System.Web.UI.WebControls.Label lblExito;
        protected global::System.Web.UI.WebControls.HyperLink lnkIrAnalisis;

        protected global::System.Web.UI.WebControls.Panel pnlError;
        protected global::System.Web.UI.WebControls.Label lblError;
        protected global::System.Web.UI.WebControls.HyperLink lnkVolverError;

        protected global::System.Web.UI.WebControls.Panel pnlContenido;

        // Pestañas (Tabs de las 8 Hojas del Excel)
        protected global::System.Web.UI.WebControls.LinkButton lnkTabIngreso;
        protected global::System.Web.UI.WebControls.LinkButton lnkTabDiferencias;
        protected global::System.Web.UI.WebControls.LinkButton lnkTabAnalisisAut;
        protected global::System.Web.UI.WebControls.LinkButton lnkTabLevantamiento;
        protected global::System.Web.UI.WebControls.LinkButton lnkTabResumen;
        protected global::System.Web.UI.WebControls.LinkButton lnkTabTablas;
        protected global::System.Web.UI.WebControls.LinkButton lnkTabCalculoReal;
        protected global::System.Web.UI.WebControls.LinkButton lnkTabDecRecalculada;

        // Pestañas Legadas (Compatibilidad)
        protected global::System.Web.UI.WebControls.LinkButton lnkTabTramite;
        protected global::System.Web.UI.WebControls.LinkButton lnkTabDocumentos;
        protected global::System.Web.UI.WebControls.LinkButton lnkTabMayores;
        protected global::System.Web.UI.WebControls.LinkButton lnkTabCadena;

        // Paneles de las 8 Hojas del Excel
        protected global::System.Web.UI.WebControls.Panel pnlTabIngreso;
        protected global::System.Web.UI.WebControls.Panel pnlTabDiferencias;
        protected global::System.Web.UI.WebControls.Panel pnlTabAnalisisAut;
        protected global::System.Web.UI.WebControls.Panel pnlTabLevantamiento;
        protected global::System.Web.UI.WebControls.Panel pnlTabResumen;
        protected global::System.Web.UI.WebControls.Panel pnlTabTablas;
        protected global::System.Web.UI.WebControls.Panel pnlTabCalculoReal;
        protected global::System.Web.UI.WebControls.Panel pnlTabDecRecalculada;

        // Paneles Legados (Compatibilidad)
        protected global::System.Web.UI.WebControls.Panel pnlTabTramite;
        protected global::System.Web.UI.WebControls.Panel pnlTabDocumentos;
        protected global::System.Web.UI.WebControls.Panel pnlTabMayores;
        protected global::System.Web.UI.WebControls.Panel pnlTabCadena;

        // Controles de Hoja 1: INGRESO
        protected global::System.Web.UI.WebControls.Literal litMatrizIngresoHorizontal;
        protected global::System.Web.UI.WebControls.Panel pnlSinDeclaraciones104;
        protected global::System.Web.UI.WebControls.Label lblPeriodoRangoGuia;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl tblIngresoDeclaraciones;
        protected global::System.Web.UI.WebControls.Panel pnlMensajeMatrizIngreso;
        protected global::System.Web.UI.WebControls.Literal litIconoMensajeMatriz;
        protected global::System.Web.UI.WebControls.Label lblMensajeMatrizIngreso;
        protected global::System.Web.UI.WebControls.Button btnGuardarModificacionesMatriz;
        protected global::System.Web.UI.WebControls.Button btnDescargarMatrizIngresoExcel;
        protected global::System.Web.UI.WebControls.Button btnRestaurarDeclaracionSri;
        protected global::System.Web.UI.WebControls.Button btnRetirarDeclaracion;
        protected global::System.Web.UI.WebControls.HiddenField hfCambiosManualesIngreso;
        protected global::System.Web.UI.WebControls.HiddenField hfDeclaracionPendienteJson;
        protected global::System.Web.UI.WebControls.Panel pnlModalRetirarDeclaracion;
        protected global::System.Web.UI.WebControls.LinkButton lnkCerrarModalRetirar;
        protected global::System.Web.UI.WebControls.DropDownList ddlPeriodoRetirar;
        protected global::System.Web.UI.WebControls.Button btnCancelarRetiro;
        protected global::System.Web.UI.WebControls.Button btnConfirmarRetiro;

        // Controles de Hoja 2: DIFERENCIAS
        protected global::System.Web.UI.WebControls.Literal litMatrizDiferenciasHorizontal;
        protected global::System.Web.UI.WebControls.Repeater rptDiferencias;
        protected global::System.Web.UI.WebControls.Panel pnlSinDiferencias;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl tblDiferencias;

        // Controles de Hoja 3: ANÁLISIS AUT.
        protected global::System.Web.UI.WebControls.Literal litAyudaContextualAnalisisAut;
        protected global::System.Web.UI.WebControls.Literal litMatrizAnalisisAutHorizontal;
        protected global::System.Web.UI.WebControls.Literal litAntecedenteSaldoInicialSoporte;
        protected global::System.Web.UI.WebControls.DropDownList ddlIngresoCreditoInicialManual;
        protected global::System.Web.UI.WebControls.TextBox txtValorCreditoInicialConsiderar;
        protected global::System.Web.UI.WebControls.Button btnGuardarConsideraciones;
        protected global::System.Web.UI.WebControls.Literal litResumenRetencionesHorizontal;
        protected global::System.Web.UI.WebControls.Repeater rptAnalisisAut;
        protected global::System.Web.UI.WebControls.Panel pnlSinAnalisisAut;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl tblAnalisisAut;

        // Controles de Hoja 7: CÁLCULO REAL
        protected global::System.Web.UI.WebControls.Repeater rptCalculoReal;
        protected global::System.Web.UI.WebControls.Panel pnlSinCalculoReal;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl tblCalculoReal;
        protected global::System.Web.UI.WebControls.Panel pnlAlertaComprobantesCalculoReal;
        protected global::System.Web.UI.WebControls.Literal litAlertaComprobantesCalculoReal;

        // Controles de Hoja 8: DEC. RECALCULADA
        protected global::System.Web.UI.WebControls.DropDownList ddlPeriodoDecRecalculada;
        protected global::System.Web.UI.WebControls.Repeater rptDecRecalculada;
        protected global::System.Web.UI.WebControls.Panel pnlSinDecRecalculada;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl tblDecRecalculada;

        // Pasos de Guía Metodológica
        protected global::System.Web.UI.WebControls.Label lblStatusPasoIngreso;
        protected global::System.Web.UI.WebControls.Label lblStatusPasoLevantamiento;
        protected global::System.Web.UI.WebControls.Label lblStatusPasoCotejo;
        protected global::System.Web.UI.WebControls.Label lblStatusPasoCadena;
        protected global::System.Web.UI.WebControls.Label lblStatusPasoResumen;

        // Pestaña 1: Trámite
        protected global::System.Web.UI.WebControls.Label lblClienteNombre;
        protected global::System.Web.UI.WebControls.Label lblClienteIdentificacion;
        protected global::System.Web.UI.WebControls.Label lblClienteTipo;
        protected global::System.Web.UI.WebControls.Label lblObligacionContable;

        protected global::System.Web.UI.WebControls.Label lblEtapaSriEstado;
        protected global::System.Web.UI.WebControls.Label lblEtapaMayoresEstado;
        protected global::System.Web.UI.WebControls.Label lblEtapaConcilEstado;
        protected global::System.Web.UI.WebControls.Label lblEtapaResumenEstado;

        protected global::System.Web.UI.WebControls.Label lblVentaId;
        protected global::System.Web.UI.WebControls.Label lblProceso;
        protected global::System.Web.UI.WebControls.Label lblCotizacion;
        protected global::System.Web.UI.WebControls.Label lblServicio;
        protected global::System.Web.UI.WebControls.Label lblPeriodoDesde;
        protected global::System.Web.UI.WebControls.Label lblPeriodoHasta;
        protected global::System.Web.UI.WebControls.Label lblFechaVenta;

        protected global::System.Web.UI.WebControls.Label lblValorReclamo;
        protected global::System.Web.UI.WebControls.Label lblPrecio;
        protected global::System.Web.UI.WebControls.Label lblTasa;
        protected global::System.Web.UI.WebControls.Label lblIva;
        protected global::System.Web.UI.WebControls.Label lblTotal;
        protected global::System.Web.UI.WebControls.Label lblAnticipo;
        protected global::System.Web.UI.WebControls.Label lblCondicionPago;

        protected global::System.Web.UI.WebControls.Label lblOrdenId;
        protected global::System.Web.UI.WebControls.Label lblOrdenEstado;
        protected global::System.Web.UI.WebControls.Label lblOrdenFecha;

        // Pestaña 1: Declaraciones Formulario 104 y Vista Previa
        protected global::System.Web.UI.WebControls.FileUpload fuFormulario104;
        protected global::System.Web.UI.WebControls.Button btnCargarForm104;
        protected global::System.Web.UI.WebControls.Label lblMensajeForm104;
        protected global::System.Web.UI.WebControls.Repeater rptPeriodos104Resumen;

        protected global::System.Web.UI.WebControls.Panel pnlVistaPreviaDeclaracion;
        protected global::System.Web.UI.WebControls.Label lblPrevTitulo;
        protected global::System.Web.UI.WebControls.Label lblPrevBadgeEstado;
        protected global::System.Web.UI.WebControls.Panel pnlAlertaValidacion;
        protected global::System.Web.UI.WebControls.Label lblMensajeValidacionPrev;
        protected global::System.Web.UI.WebControls.Label lblPrevRuc;
        protected global::System.Web.UI.WebControls.Label lblPrevRazon;
        protected global::System.Web.UI.WebControls.Label lblPrevPeriodo;
        protected global::System.Web.UI.WebControls.Label lblPrevTipoEstado;
        protected global::System.Web.UI.WebControls.Label lblPrevSerial;
        protected global::System.Web.UI.WebControls.Label lblPrevFechaPaginas;
        protected global::System.Web.UI.WebControls.Label lblCas411;
        protected global::System.Web.UI.WebControls.Label lblCas419;
        protected global::System.Web.UI.WebControls.Label lblCas482;
        protected global::System.Web.UI.WebControls.Label lblCas499;
        protected global::System.Web.UI.WebControls.Label lblCas510;
        protected global::System.Web.UI.WebControls.Label lblCas519;
        protected global::System.Web.UI.WebControls.Label lblCas563;
        protected global::System.Web.UI.WebControls.Label lblCas564;
        protected global::System.Web.UI.WebControls.Label lblCas601;
        protected global::System.Web.UI.WebControls.Label lblCas602;
        protected global::System.Web.UI.WebControls.Label lblCas605;
        protected global::System.Web.UI.WebControls.Label lblCas606;
        protected global::System.Web.UI.WebControls.Label lblCas609;
        protected global::System.Web.UI.WebControls.Label lblCas613;
        protected global::System.Web.UI.WebControls.Label lblCas615;
        protected global::System.Web.UI.WebControls.Label lblCas617;
        protected global::System.Web.UI.WebControls.Label lblCas620;
        protected global::System.Web.UI.WebControls.Label lblComprobacionFormula;
        protected global::System.Web.UI.WebControls.Literal litAuditoriaArchivos;
        protected global::System.Web.UI.WebControls.Button btnCancelarVistaPrevia;
        protected global::System.Web.UI.WebControls.Button btnConfirmarIncorporar;

        protected global::System.Web.UI.WebControls.FileUpload fuExcelSri;
        protected global::System.Web.UI.WebControls.Button btnCargarExcelSri;
        protected global::System.Web.UI.WebControls.Label lblMensajeExcelSri;
        protected global::System.Web.UI.WebControls.Button btnConciliarMultiFuente;
        protected global::System.Web.UI.WebControls.Literal litResumenTripartitoKpi;
        protected global::System.Web.UI.WebControls.Repeater rptResumenTripartitoPeriodos;

        protected global::System.Web.UI.WebControls.FileUpload fuXmlRetenciones;
        protected global::System.Web.UI.WebControls.Button btnCargarXml;
        protected global::System.Web.UI.WebControls.Label lblMensajeCargaXml;

        protected global::System.Web.UI.UpdatePanel upRetenciones41;
        protected global::System.Web.UI.WebControls.Button btnConsultarRetencionesSriIva;
        protected global::System.Web.UI.WebControls.Panel pnlEstadoConsultaSriIva;
        protected global::System.Web.UI.WebControls.Literal litEstadoConsultaSriIva;
        protected global::System.Web.UI.Timer tmrConsultaSriIva;
        protected global::System.Web.UI.WebControls.FileUpload fuPdfRetenciones;
        protected global::System.Web.UI.WebControls.Button btnCargarPdf;
        protected global::System.Web.UI.WebControls.Label lblMensajeCargaPdf;
        protected global::System.Web.UI.WebControls.Button btnLimpiarRetenciones;
        protected global::System.Web.UI.WebControls.Label lblMensajeRevisionComprobantes;
        protected global::System.Web.UI.WebControls.Label lblMensajeRevisionTabla;
        protected global::System.Web.UI.WebControls.FileUpload fuCargaMensualBridge;
        protected global::System.Web.UI.WebControls.HiddenField hdnMapaCargaMensual;
        protected global::System.Web.UI.WebControls.HiddenField hdnPeriodoVaciarCola;
        protected global::System.Web.UI.WebControls.HiddenField hdnIdsSeleccionados41;
        protected global::System.Web.UI.WebControls.HiddenField hdnMesesAbiertos41;
        protected global::System.Web.UI.WebControls.HiddenField hdnScrollPos41;
        protected global::System.Web.UI.WebControls.Button btnProcesarCargaMensual;
        protected global::System.Web.UI.WebControls.Button btnVaciarColaMensual;
        protected global::System.Web.UI.WebControls.Button btnGuardarIncompleto;
        protected global::System.Web.UI.WebControls.Button btnAprobarTodo;
        protected global::System.Web.UI.WebControls.Literal litTotalElegiblesGlobal41;
        protected global::System.Web.UI.WebControls.Label lblMensajeCargaMensual;

        protected global::System.Web.UI.WebControls.Panel pnlSinComprobantes;
        protected global::System.Web.UI.WebControls.Repeater rptComprobantesPorMes;
        protected global::System.Web.UI.WebControls.Panel pnlHistorialRechazados;
        protected global::System.Web.UI.WebControls.Literal litHistorialRechazados;

        protected global::System.Web.UI.WebControls.TextBox txtManRuc;
        protected global::System.Web.UI.WebControls.TextBox txtManRazon;
        protected global::System.Web.UI.WebControls.TextBox txtManRetencion;
        protected global::System.Web.UI.WebControls.TextBox txtManAutorizacion;
        protected global::System.Web.UI.WebControls.TextBox txtManFecha;
        protected global::System.Web.UI.WebControls.TextBox txtManBase;
        protected global::System.Web.UI.WebControls.DropDownList ddlManPorc;
        protected global::System.Web.UI.WebControls.TextBox txtManValor;
        protected global::System.Web.UI.WebControls.Button btnAgregarManual;

        // Pestaña 3: Mayores Contables (5 Mayores)
        protected global::System.Web.UI.WebControls.Repeater rptResumen5Mayores;

        protected global::System.Web.UI.WebControls.FileUpload fuMayorContable;
        protected global::System.Web.UI.WebControls.DropDownList ddlTipoMayor;
        protected global::System.Web.UI.WebControls.TextBox txtCodigoCuentaMapeo;
        protected global::System.Web.UI.WebControls.TextBox txtNombreCuentaMapeo;
        protected global::System.Web.UI.WebControls.Button btnCargarMayor;
        protected global::System.Web.UI.WebControls.Label lblMensajeMayor;

        protected global::System.Web.UI.WebControls.Panel pnlPreviewMayor;
        protected global::System.Web.UI.WebControls.Label lblPreviewArchivoInfo;
        protected global::System.Web.UI.WebControls.Literal litPreviewKpiResumen;
        protected global::System.Web.UI.WebControls.Literal litGuiaCertezaYRango;
        protected global::System.Web.UI.WebControls.Literal litConfirmacionImpacto;
        protected global::System.Web.UI.WebControls.DropDownList ddlColFecha;
        protected global::System.Web.UI.WebControls.DropDownList ddlColDetalle;
        protected global::System.Web.UI.WebControls.DropDownList ddlColDebe;
        protected global::System.Web.UI.WebControls.DropDownList ddlColHaber;
        protected global::System.Web.UI.WebControls.DropDownList ddlColSaldo;
        protected global::System.Web.UI.WebControls.DropDownList ddlColCodigo;
        protected global::System.Web.UI.WebControls.DropDownList ddlColNombre;
        protected global::System.Web.UI.WebControls.Button btnRehomologarColumnas;
        protected global::System.Web.UI.WebControls.Literal litTablaCuentasPreview;
        protected global::System.Web.UI.WebControls.Panel pnlDetalleMayoresMensuales;
        protected global::System.Web.UI.WebControls.Literal litDetalleMayoresMensuales;
        protected global::System.Web.UI.WebControls.Literal litAyudaContextualLevantamiento;
        protected global::System.Web.UI.WebControls.Button btnConfirmarIncorporarMayor;
        protected global::System.Web.UI.WebControls.Button btnDescartarPreviewMayor;
        protected global::System.Web.UI.WebControls.Panel pnlHistorialMayoresFueraRango;
        protected global::System.Web.UI.WebControls.Literal litMayoresFueraRango;

        protected global::System.Web.UI.WebControls.Panel pnlSinMayores;
        protected global::System.Web.UI.WebControls.Panel pnlSeccionMayoresContables;
        protected global::System.Web.UI.WebControls.Panel pnlAlertaMayoresPnIndeterminada;
        protected global::System.Web.UI.WebControls.Repeater rptMayoresCargados;

        // Pestaña 4: Cadena y Conciliación
        protected global::System.Web.UI.WebControls.CheckBox chkObligadoContabilidad;
        protected global::System.Web.UI.WebControls.Panel pnlEstadoCriterioContable;
        protected global::System.Web.UI.WebControls.Literal litEstadoCriterioContable;
        protected global::System.Web.UI.WebControls.Button btnRecalcularCadena;
        protected global::System.Web.UI.WebControls.Repeater rptCadenaPeriodos;

        protected global::System.Web.UI.WebControls.Panel pnlSinCadena;
        protected global::System.Web.UI.WebControls.Label lblSinCadenaMensaje;
        protected global::System.Web.UI.WebControls.Panel pnlCadenaConDatos;

        protected global::System.Web.UI.WebControls.Repeater rptConciliacionDetalle;
        protected global::System.Web.UI.WebControls.DropDownList ddlPeriodoValidar;
        protected global::System.Web.UI.WebControls.TextBox txtJustificacionAsesor;
        protected global::System.Web.UI.WebControls.Button btnValidarPeriodo;
        protected global::System.Web.UI.WebControls.Label lblMensajeValidacion;

        // Pestaña 5: Resumen y Liquidación
        protected global::System.Web.UI.WebControls.Label lblKpiRecuperable;
        protected global::System.Web.UI.WebControls.Label lblKpiElegible;
        protected global::System.Web.UI.WebControls.Label lblKpiMaduracion;
        protected global::System.Web.UI.WebControls.Label lblKpiPresuncion;

        protected global::System.Web.UI.WebControls.Label lblSaldoDeclaradoFin;
        protected global::System.Web.UI.WebControls.Label lblSaldoAuditadoFin;
        protected global::System.Web.UI.WebControls.Label lblAjustePrudencialFin;

        protected global::System.Web.UI.WebControls.Label lblResumenImpuestoResultante;
        protected global::System.Web.UI.WebControls.Label lblResumenSaldoInicial;
        protected global::System.Web.UI.WebControls.Label lblResumenRetencionesValidas;
        protected global::System.Web.UI.WebControls.Label lblResumenTotalSolicitar;
        protected global::System.Web.UI.WebControls.Label lblResumenRemanenteProximo;

        protected global::System.Web.UI.WebControls.Label lblAdvertenciaFinal;
        protected global::System.Web.UI.WebControls.Button btnDescargarEstructura;

        // Acciones globales
        protected global::System.Web.UI.WebControls.Button btnContinuarFlujo;
        protected global::System.Web.UI.WebControls.HyperLink lnkVolver;

        // Hoja 9: Entregables y Cierre
        protected global::System.Web.UI.WebControls.LinkButton lnkTabEntregables;
        protected global::System.Web.UI.WebControls.Panel pnlTabEntregables;
        protected global::System.Web.UI.WebControls.Label lblBadgeEstadoValidacion;
        protected global::System.Web.UI.WebControls.Label lblBadgeEstadoExpediente;
        protected global::System.Web.UI.WebControls.Panel pnlBloqueosCierre;
        protected global::System.Web.UI.WebControls.Repeater rptBloqueos;
        protected global::System.Web.UI.WebControls.Panel pnlAdvertenciasCierre;
        protected global::System.Web.UI.WebControls.Repeater rptAdvertencias;
        protected global::System.Web.UI.WebControls.Label lblPeriodosAnalizados;
        protected global::System.Web.UI.WebControls.Label lblRangoPeriodos;
        protected global::System.Web.UI.WebControls.Label lblRetencionesAprobadasTotal;
        protected global::System.Web.UI.WebControls.Label lblComprobantesAprobadosConteo;
        protected global::System.Web.UI.WebControls.Label lblSaldoFinalFondo615;
        protected global::System.Web.UI.WebControls.Label lblSaldoFinalFondo617;
        protected global::System.Web.UI.WebControls.Label lblCreditoElegibleDevolucion;
        protected global::System.Web.UI.WebControls.Button btnDescargarReporteConsolidadoExcel;
        protected global::System.Web.UI.WebControls.Button btnDescargarListadoRetencionesExcel;
        protected global::System.Web.UI.WebControls.Button btnDescargarListadoRetencionesCsv;
        protected global::System.Web.UI.WebControls.Button btnDescargarBorradorSolicitudExcel;
        protected global::System.Web.UI.WebControls.Repeater rptDocumentosExpediente;
        protected global::System.Web.UI.WebControls.Panel pnlExpedienteAbierto;
        protected global::System.Web.UI.WebControls.TextBox txtObservacionesCierre;
        protected global::System.Web.UI.WebControls.Button btnCerrarExpediente;
        protected global::System.Web.UI.WebControls.Panel pnlExpedienteCerrado;
        protected global::System.Web.UI.WebControls.Label lblFechaCierreExp;
        protected global::System.Web.UI.WebControls.Label lblUsuarioCierreExp;
        protected global::System.Web.UI.WebControls.Label lblObservacionesCierreExp;
        protected global::System.Web.UI.WebControls.Label lblHashControlCierreExp;
        protected global::System.Web.UI.WebControls.TextBox txtObservacionesReapertura;
        protected global::System.Web.UI.WebControls.Button btnReabrirExpediente;
        protected global::System.Web.UI.WebControls.Label lblSolCondicionContable;
        protected global::System.Web.UI.WebControls.Label lblSolFormatoSeleccionado;
        protected global::System.Web.UI.WebControls.Panel pnlAlertaPnCondicionNoDeterminada;
        protected global::System.Web.UI.WebControls.Literal litVentaIdAlerta;
        protected global::System.Web.UI.WebControls.Panel pnlInfoPnNoObligada;
        protected global::System.Web.UI.WebControls.TextBox txtSolRucSujeto;
        protected global::System.Web.UI.WebControls.TextBox txtSolRazonSocial;
        protected global::System.Web.UI.WebControls.TextBox txtSolCedulaRepresentante;
        protected global::System.Web.UI.WebControls.TextBox txtSolNombreRepresentante;
        protected global::System.Web.UI.WebControls.TextBox txtSolRucContador;
        protected global::System.Web.UI.WebControls.TextBox txtSolNombreContador;
        protected global::System.Web.UI.WebControls.TextBox txtSolEmail;
        protected global::System.Web.UI.WebControls.TextBox txtSolTelefono;
        protected global::System.Web.UI.WebControls.TextBox txtSolDireccion;
        protected global::System.Web.UI.WebControls.TextBox txtSolCiudad;
        protected global::System.Web.UI.WebControls.TextBox txtSolFechaPresentacion;
        protected global::System.Web.UI.WebControls.TextBox txtSolBanco;
        protected global::System.Web.UI.WebControls.DropDownList ddlSolTipoCuenta;
        protected global::System.Web.UI.WebControls.TextBox txtSolNumeroCuenta;
        protected global::System.Web.UI.WebControls.TextBox txtSolMontoSolicitado;
        protected global::System.Web.UI.WebControls.Label lblSolMontoLetras;
        protected global::System.Web.UI.WebControls.TextBox txtSolExplicacion;
        protected global::System.Web.UI.WebControls.Panel pnlSolAlertaValidacion;
        protected global::System.Web.UI.WebControls.Label lblSolAlertaValidacion;
        protected global::System.Web.UI.WebControls.Button btnDescargarSolicitudOficialDocx;
        protected global::System.Web.UI.WebControls.Button btnGenerarPersistirArchivos;
        protected global::System.Web.UI.WebControls.Button btnDescargarDeclaraciones104Csv;
        protected global::System.Web.UI.WebControls.Button btnDescargarMayoresContablesExcel;
        protected global::System.Web.UI.WebControls.Button btnRecalcularMd5;
        protected global::System.Web.UI.WebControls.TextBox txtCdMarca;
        protected global::System.Web.UI.WebControls.TextBox txtCdTipo;
        protected global::System.Web.UI.WebControls.TextBox txtCdSerie;
        protected global::System.Web.UI.WebControls.Repeater rptInventarioArchivosCd;
        protected global::System.Web.UI.WebControls.Button btnDescargarCartaCdDocx;
        protected global::System.Web.UI.WebControls.Button btnDescargarPaqueteZip;
    }
}
