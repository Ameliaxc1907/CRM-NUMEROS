using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class AnalisisArrastre : Page
    {
        private static readonly CultureInfo EcCulture = new CultureInfo("es-EC");

        protected int VentaId
        {
            get { return ViewState["VentaId"] != null ? (int)ViewState["VentaId"] : 0; }
            set { ViewState["VentaId"] = value; }
        }

        protected int OrdenId
        {
            get { return ViewState["OrdenId"] != null ? (int)ViewState["OrdenId"] : 0; }
            set { ViewState["OrdenId"] = value; }
        }

        protected int ServicioId
        {
            get { return ViewState["ServicioId"] != null ? (int)ViewState["ServicioId"] : 0; }
            set { ViewState["ServicioId"] = value; }
        }

        private bool EsIvaNaturales
        {
            get { return Equals(ViewState["EsIvaNaturales"], true); }
            set { ViewState["EsIvaNaturales"] = value; }
        }

        protected bool? ObligacionContableVenta
        {
            get
            {
                if (!EsIvaNaturales) return true;
                return ViewState["ObligacionContableVenta"] as bool?;
            }
        }

        private bool AplicaCriterioContable
        {
            get
            {
                if (EsIvaNaturales)
                    return Equals(ViewState["ObligacionContableVenta"], true);
                if (ViewState["CriterioContableSociedades"] is bool estadoGuardado)
                    return estadoGuardado;
                return chkObligadoContabilidad != null && chkObligadoContabilidad.Checked;
            }
        }

        protected string PestanaActiva
        {
            get { return ViewState["PestanaActiva"] != null ? (string)ViewState["PestanaActiva"] : "TRAMITE"; }
            set { ViewState["PestanaActiva"] = value; }
        }

        private HashSet<int> _periodosDeclarados;

        private string ClasificarRangoPeriodo(int anio, int mes)
        {
            // Los 104 incorporados definen los meses activos, independientemente de la venta.
            // Se consultan una vez por petición para clasificar también cargas masivas de mayores.
            if (_periodosDeclarados == null)
            {
                var periodos = new ArrastreIvaRepository().ObtenerPeriodos(TargetOrdenId);
                _periodosDeclarados = new HashSet<int>(periodos.Select(p => p.Anio * 100 + p.Mes));
            }
            int val = anio * 100 + mes;
            if (_periodosDeclarados.Contains(val)) return "EN_RANGO";
            if (_periodosDeclarados.Count > 0 && val < _periodosDeclarados.Min()) return "ANTECEDENTE";
            return "FUERA_DE_RANGO";
        }

        private bool EsPeriodoEnRango(int anio, int mes)
        {
            return ClasificarRangoPeriodo(anio, mes) == "EN_RANGO";
        }

        private int TargetOrdenId
        {
            get
            {
                if (OrdenId > 0) return OrdenId;
                if (VentaId > 0)
                {
                    int resolved = ArrastreIvaRepository.ResolverOrdenId(OrdenId, VentaId);
                    if (resolved > 0)
                    {
                        OrdenId = resolved;
                        return resolved;
                    }
                }
                return 0;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                AspxMvc.Clases.SesionPersistenteHelper.IntentarRestaurarSesion(Context);

            if (Request.QueryString["accion"] == "keepalive")
            {
                Response.ContentType = "application/json";
                Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
                bool activa = Session["userName"] != null;
                if (activa)
                {
                    Session["LastKeepAlive"] = DateTime.UtcNow.Ticks;
                }
                Response.Write("{\"ok\":" + (activa ? "true" : "false") + "}");
                if (Context != null && Context.ApplicationInstance != null)
                    Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (Session["userName"] == null)
            {
                bool tieneDatosPendientes = IsPostBack && (
                    ViewState["Arrastre104_Pendiente"] != null ||
                    (hfDeclaracionPendienteJson != null && !string.IsNullOrEmpty(Request.Form[hfDeclaracionPendienteJson.UniqueID]))
                );

                if (!tieneDatosPendientes)
                {
                    Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx", false);
                    if (Context != null && Context.ApplicationInstance != null)
                        Context.ApplicationInstance.CompleteRequest();
                    return;
                }
            }

            if (!IsPostBack)
            {
                int idParam;
                if (int.TryParse(Request.QueryString["ordenId"], out idParam) && idParam > 0)
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        var ordenRow = db.Database.SqlQuery<OrdenDevolucionDatos>(
                            "SELECT TOP (1) Id, VentaId, Estado, FechaCreacion, ValorSaldoFavorEstimado, ValorRecuperable, ValorServicioPropuesto FROM dbo.GTORDENESDEVOLUCIONES WITH (NOLOCK) WHERE Id = @id",
                            new SqlParameter("@id", idParam)).FirstOrDefault();

                        if (ordenRow != null)
                        {
                            OrdenId = ordenRow.Id;
                            VentaId = ordenRow.VentaId;
                        }
                    }
                }

                if (VentaId <= 0)
                {
                    if ((!int.TryParse(Request.QueryString["ventaId"], out idParam) || idParam <= 0) &&
                        (!int.TryParse(Request.QueryString["idServicio"], out idParam) || idParam <= 0))
                    {
                        MostrarError("Identificador de venta u orden no proporcionado o no válido.", true);
                        return;
                    }

                    VentaId = idParam;
                }

                CargarDatosTramite(VentaId);
                ActivarPestana("INGRESO");
                IntentarRecuperarConsultaAgenteSiAplica();
                SincronizarEstadoConsultaSriIva();
            }
            else if (EsIvaNaturales && ViewState["ObligacionContableVenta"] == null)
            {
                CargarDatosTramite(VentaId);
            }
        }

        private int ObtenerUsuarioActualId()
        {
            int usuarioId = 0;
            if (Session["userId"] != null)
                int.TryParse(Convert.ToString(Session["userId"]), out usuarioId);
            if (usuarioId <= 0)
                usuarioId = 54; // Fallback admin usuario válido para FK
            return usuarioId;
        }

        private void MostrarError(string mensaje, bool ocultarContenido = false)
        {
            if (pnlError != null) pnlError.Visible = true;
            if (lblError != null) lblError.Text = Server.HtmlEncode(mensaje);
            if (pnlExito != null) pnlExito.Visible = false;
            if (ocultarContenido && pnlContenido != null) pnlContenido.Visible = false;
        }

        private void MostrarExito(string mensaje)
        {
            if (pnlExito != null) pnlExito.Visible = true;
            if (lblExito != null) lblExito.Text = Server.HtmlEncode(mensaje);
            if (pnlError != null) pnlError.Visible = false;
        }

        #region Pestañas (Tabs) Navigation

        protected void CambiarPestana_Click(object sender, EventArgs e)
        {
            var btn = sender as LinkButton;
            if (btn == null) return;
            string pestana = btn.CommandArgument;
            ActivarPestana(pestana);
        }

        private void ActivarPestana(string tab)
        {
            if (string.Equals(tab, "INGRESO", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "1", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "PASO1", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "TRAMITE", StringComparison.OrdinalIgnoreCase))
                tab = "INGRESO";
            else if (string.Equals(tab, "DIFERENCIAS", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "2", StringComparison.OrdinalIgnoreCase))
                tab = "DIFERENCIAS";
            else if (string.Equals(tab, "ANALISIS_AUT", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "3", StringComparison.OrdinalIgnoreCase))
                tab = "ANALISIS_AUT";
            else if (string.Equals(tab, "LEVANTAMIENTO", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "4", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "PASO2", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "DOCUMENTOS", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "MAYORES", StringComparison.OrdinalIgnoreCase))
                tab = "LEVANTAMIENTO";
            else if (string.Equals(tab, "RESUMEN", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "5", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "PASO4", StringComparison.OrdinalIgnoreCase))
                tab = "RESUMEN";
            else if (string.Equals(tab, "TABLAS", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "6", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "PASO3", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "CADENA", StringComparison.OrdinalIgnoreCase))
                tab = "TABLAS";
            else if (string.Equals(tab, "CALCULO_REAL", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "7", StringComparison.OrdinalIgnoreCase))
                tab = "CALCULO_REAL";
            else if (string.Equals(tab, "DEC_RECALCULADA", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "8", StringComparison.OrdinalIgnoreCase))
                tab = "DEC_RECALCULADA";
            else if (string.Equals(tab, "ENTREGABLES", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "9", StringComparison.OrdinalIgnoreCase) || string.Equals(tab, "CIERRE", StringComparison.OrdinalIgnoreCase))
                tab = "ENTREGABLES";
            else
                tab = "INGRESO";

            PestanaActiva = tab;

            if (lnkTabIngreso != null) lnkTabIngreso.CssClass = "aa-tab-btn" + (tab == "INGRESO" ? " active" : "");
            if (lnkTabDiferencias != null) lnkTabDiferencias.CssClass = "aa-tab-btn" + (tab == "DIFERENCIAS" ? " active" : "");
            if (lnkTabAnalisisAut != null) lnkTabAnalisisAut.CssClass = "aa-tab-btn" + (tab == "ANALISIS_AUT" ? " active" : "");
            if (lnkTabLevantamiento != null) lnkTabLevantamiento.CssClass = "aa-tab-btn" + (tab == "LEVANTAMIENTO" ? " active" : "");
            if (lnkTabResumen != null) lnkTabResumen.CssClass = "aa-tab-btn" + (tab == "RESUMEN" ? " active" : "");
            if (lnkTabTablas != null) lnkTabTablas.CssClass = "aa-tab-btn" + (tab == "TABLAS" ? " active" : "");
            if (lnkTabCalculoReal != null) lnkTabCalculoReal.CssClass = "aa-tab-btn" + (tab == "CALCULO_REAL" ? " active" : "");
            if (lnkTabDecRecalculada != null) lnkTabDecRecalculada.CssClass = "aa-tab-btn" + (tab == "DEC_RECALCULADA" ? " active" : "");
            if (lnkTabEntregables != null) lnkTabEntregables.CssClass = "aa-tab-btn" + (tab == "ENTREGABLES" ? " active" : "");

            if (pnlTabIngreso != null) pnlTabIngreso.Visible = (tab == "INGRESO");
            if (pnlTabDiferencias != null) pnlTabDiferencias.Visible = (tab == "DIFERENCIAS");
            if (pnlTabAnalisisAut != null) pnlTabAnalisisAut.Visible = (tab == "ANALISIS_AUT");
            if (pnlTabLevantamiento != null) pnlTabLevantamiento.Visible = (tab == "LEVANTAMIENTO");
            if (pnlTabResumen != null) pnlTabResumen.Visible = (tab == "RESUMEN");
            if (pnlTabTablas != null) pnlTabTablas.Visible = (tab == "TABLAS");
            if (pnlTabCalculoReal != null) pnlTabCalculoReal.Visible = (tab == "CALCULO_REAL");
            if (pnlTabDecRecalculada != null) pnlTabDecRecalculada.Visible = (tab == "DEC_RECALCULADA");
            if (pnlTabEntregables != null) pnlTabEntregables.Visible = (tab == "ENTREGABLES");

            if (pnlTabTramite != null) pnlTabTramite.Visible = false;
            if (pnlTabDocumentos != null) pnlTabDocumentos.Visible = false;
            if (pnlTabMayores != null) pnlTabMayores.Visible = false;
            if (pnlTabCadena != null) pnlTabCadena.Visible = false;

            switch (tab)
            {
                case "INGRESO":
                    CargarHojaIngreso();
                    break;
                case "DIFERENCIAS":
                    CargarHojaDiferencias();
                    break;
                case "ANALISIS_AUT":
                    CargarHojaAnalisisAut();
                    break;
                case "LEVANTAMIENTO":
                    CargarHojaLevantamiento();
                    break;
                case "RESUMEN":
                    CargarHojaResumen();
                    break;
                case "TABLAS":
                    CargarHojaTablas();
                    break;
                case "CALCULO_REAL":
                    CargarHojaCalculoReal();
                    break;
                case "DEC_RECALCULADA":
                    CargarHojaDecRecalculada();
                    break;
                case "ENTREGABLES":
                    CargarHojaEntregables();
                    break;
            }

            ActualizarEstadoEtapas(TargetOrdenId, AplicaCriterioContable);
        }

        #endregion

        #region Pestaña 1: Trámite

        private void CargarDatosTramite(int ventaId)
        {
            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == ventaId
                        && (v.estadoEliminado == null || v.estadoEliminado != "SI"));

                    if (venta == null)
                    {
                        MostrarError("El registro de venta especificado no existe o fue eliminado.", true);
                        return;
                    }

                    int servicioId = venta.idServicio.GetValueOrDefault();
                    ServicioId = servicioId;
                    var servicio = db.GTSERVICIOS.FirstOrDefault(s => s.idServicio == servicioId);
                    EsIvaNaturales = ArrastreIvaRepository.EsServicioIvaNaturales(servicioId, servicio?.descripcion);
                    if (!EsIvaNaturales && !ArrastreIvaRepository.EsServicioAutorizado(servicioId))
                    {
                        MostrarError("Acceso no permitido: Esta vista está restringida exclusivamente para trámites de Devolución de Retención en la Fuente de IVA (Naturales y Empresas).", true);
                        return;
                    }

                    var cliente = db.CLIENTES.FirstOrDefault(c => c.codCliente == venta.idCliente);

                    OrdenDevolucionDatos orden = null;
                    if (OrdenesDevolucionesGestionService.EstructuraDisponible())
                    {
                        orden = db.Database.SqlQuery<OrdenDevolucionDatos>(@"
                            SELECT TOP (1) 
                                Id, 
                                VentaId, 
                                Estado, 
                                FechaCreacion, 
                                ValorSaldoFavorEstimado, 
                                ValorRecuperable, 
                                ValorServicioPropuesto
                            FROM dbo.GTORDENESDEVOLUCIONES WITH (NOLOCK)
                            WHERE VentaId = @ventaId",
                            new SqlParameter("@ventaId", ventaId)).FirstOrDefault();
                    }

                    if (orden != null)
                    {
                        OrdenId = orden.Id;
                        if (orden.Estado != OrdenesDevolucionesService.EstadoProcesar)
                        {
                            MostrarError("Esta orden requiere preanálisis y aceptación del cliente en Órdenes Devoluciones antes de entrar a Flujo.", true);
                            return;
                        }
                    }

                    lblClienteNombre.Text = cliente != null ? cliente.nombreRazonSocial : "No especificado";
                    lblClienteIdentificacion.Text = cliente != null ? cliente.numeroIdentificacion : "No especificado";
                    bool esIvaEmpresas = servicioId == 66 && !EsIvaNaturales;
                    lblClienteTipo.Text = (cliente != null && cliente.personaNatural == "NO") || esIvaEmpresas
                        ? "Persona Jurídica (Empresa)"
                        : "Persona Natural";

                    bool? obligacionContable = null;
                    if (esIvaEmpresas)
                    {
                        obligacionContable = true;
                    }
                    else if (EsIvaNaturales)
                    {
                        obligacionContable = ArrastreIvaRepository.ObtenerObligacionContable(db, ventaId);
                        ViewState["ObligacionContableVenta"] = obligacionContable;
                    }

                    bool obligadoReal = obligacionContable == true;
                    if (!EsIvaNaturales)
                        ViewState["CriterioContableSociedades"] = obligadoReal;
                    chkObligadoContabilidad.Visible = !EsIvaNaturales;
                    chkObligadoContabilidad.Checked = obligadoReal;
                    ActualizarIndicadorObligacionContable(obligadoReal);
                    AplicarVisibilidadMayoresSegunVenta();

                    lblVentaId.Text = venta.sec.ToString(CultureInfo.InvariantCulture);
                    lblProceso.Text = !string.IsNullOrEmpty(venta.proceso) ? venta.proceso : "S/N";
                    lblCotizacion.Text = !string.IsNullOrEmpty(venta.NumCotizacion) ? venta.NumCotizacion : "S/C";
                    lblServicio.Text = servicio != null ? servicio.descripcion : ("Servicio #" + servicioId);
                    lblPeriodoDesde.Text = FormatearPeriodo(venta.mes, venta.anio);
                    lblPeriodoHasta.Text = FormatearPeriodo(venta.mesHasta, venta.anioHasta);

                    lblFechaVenta.Text = venta.FechaVenta.HasValue 
                        ? venta.FechaVenta.Value.ToString("dd/MM/yyyy") 
                        : (venta.fechaRegistro.HasValue ? venta.fechaRegistro.Value.ToString("dd/MM/yyyy") : "No registrada");

                    decimal valorReclamo = venta.valorReclamo.GetValueOrDefault();
                    if (valorReclamo <= 0 && orden != null && orden.ValorRecuperable.HasValue)
                        valorReclamo = orden.ValorRecuperable.Value;
                    if (valorReclamo <= 0 && orden != null && orden.ValorSaldoFavorEstimado.HasValue)
                        valorReclamo = orden.ValorSaldoFavorEstimado.Value;

                    decimal tarifa = venta.Tarifa.GetValueOrDefault();
                    decimal tasa = venta.TasaDevolucion.GetValueOrDefault();
                    decimal iva = venta.iva.GetValueOrDefault();
                    decimal total = venta.total.GetValueOrDefault();
                    decimal anticipo = venta.anticipo.GetValueOrDefault();

                    lblValorReclamo.Text = valorReclamo > 0 ? valorReclamo.ToString("C2", EcCulture) : "USD 0.00";
                    lblPrecio.Text = tarifa.ToString("C2", EcCulture);
                    lblTasa.Text = tasa > 0 ? (tasa.ToString("N2", EcCulture) + " %") : "0.00 %";
                    lblIva.Text = iva.ToString("C2", EcCulture);
                    lblTotal.Text = total.ToString("C2", EcCulture);
                    lblAnticipo.Text = anticipo.ToString("C2", EcCulture);
                    lblCondicionPago.Text = !string.IsNullOrEmpty(venta.condicionesPago) ? venta.condicionesPago : "No especificada";

                    if (orden != null)
                    {
                        lblOrdenId.Text = "#" + orden.Id.ToString(CultureInfo.InvariantCulture);
                        lblOrdenEstado.Text = !string.IsNullOrEmpty(orden.Estado) ? orden.Estado : "REGISTRADA";
                        lblOrdenFecha.Text = orden.FechaCreacion != DateTime.MinValue ? orden.FechaCreacion.ToString("dd/MM/yyyy HH:mm") : "-";
                    }
                    else
                    {
                        lblOrdenId.Text = "Pendiente de creación";
                        lblOrdenEstado.Text = "SIN ORDEN";
                        lblOrdenFecha.Text = "-";
                    }

                    ActualizarEstadoEtapas(TargetOrdenId, obligadoReal);

                    if (pnlContenido != null) pnlContenido.Visible = true;
                    if (pnlError != null) pnlError.Visible = false;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error en AnalisisArrastre.CargarDatosTramite: {0}", ex);
                MostrarError("Ocurrió un error al cargar la información del trámite: " + ex.Message, true);
            }
        }

        private void ActualizarEstadoEtapas(int targetId, bool obligado)
        {
            try
            {
                var repo = new ArrastreIvaRepository();
                var periodos = repo.ObtenerPeriodos(targetId);
                var comps = repo.ObtenerComprobantes(targetId);
                var mayores = repo.ObtenerMayores(targetId);
                var concils = repo.ObtenerConciliaciones(targetId);

                // Etapa 1: SRI
                if (lblEtapaSriEstado != null)
                {
                    if (periodos.Count > 0 || comps.Count > 0)
                    {
                        lblEtapaSriEstado.Text = string.Format("{0} período(s) 104 / {1} comprobante(s)", periodos.Count, comps.Count);
                        lblEtapaSriEstado.CssClass = "aa-badge aa-badge-success";
                    }
                    else
                    {
                        lblEtapaSriEstado.Text = "Pendiente de Carga";
                        lblEtapaSriEstado.CssClass = "aa-badge aa-badge-warn";
                    }
                }

                // Etapa 2: Mayores
                if (lblEtapaMayoresEstado != null)
                {
                    int tiposMayores = mayores.Select(m => m.TipoMayor).Distinct().Count();
                    if (tiposMayores >= 5)
                    {
                        lblEtapaMayoresEstado.Text = "5 de 5 Mayores Cargados";
                        lblEtapaMayoresEstado.CssClass = "aa-badge aa-badge-success";
                    }
                    else if (tiposMayores > 0)
                    {
                        lblEtapaMayoresEstado.Text = string.Format("{0} de 5 Mayores Cargados", tiposMayores);
                        lblEtapaMayoresEstado.CssClass = "aa-badge aa-badge-info";
                    }
                    else if (!obligado)
                    {
                        lblEtapaMayoresEstado.Text = "Opcional (PN No Obligada)";
                        lblEtapaMayoresEstado.CssClass = "aa-badge aa-badge-info";
                    }
                    else
                    {
                        lblEtapaMayoresEstado.Text = "Pendiente de Carga (0/5)";
                        lblEtapaMayoresEstado.CssClass = "aa-badge aa-badge-warn";
                    }
                }

                // Etapa 3: Conciliación
                if (lblEtapaConcilEstado != null)
                {
                    if (concils != null && concils.Count > 0)
                    {
                        bool tieneDif = concils.Any(c => c.TieneDiferenciasSinResolver);
                        if (tieneDif)
                        {
                            lblEtapaConcilEstado.Text = "Con Diferencias por Justificar";
                            lblEtapaConcilEstado.CssClass = "aa-badge aa-badge-danger";
                        }
                        else
                        {
                            lblEtapaConcilEstado.Text = "Conciliado y Validado";
                            lblEtapaConcilEstado.CssClass = "aa-badge aa-badge-success";
                        }
                    }
                    else
                    {
                        lblEtapaConcilEstado.Text = "Pendiente de Ejecución";
                        lblEtapaConcilEstado.CssClass = "aa-badge aa-badge-state";
                    }
                }

                // Etapa 4: Resumen
                if (lblEtapaResumenEstado != null)
                {
                    if (periodos.Count > 0)
                    {
                        lblEtapaResumenEstado.Text = "Listo para Liquidación";
                        lblEtapaResumenEstado.CssClass = "aa-badge aa-badge-success";
                    }
                    else
                    {
                        lblEtapaResumenEstado.Text = "Pendiente de Datos";
                        lblEtapaResumenEstado.CssClass = "aa-badge aa-badge-state";
                    }
                }

                // Actualizar Pasos de la Guía Metodológica del Expediente
                int cant104 = periodos.Count;
                int cantComps = comps != null ? comps.Count : 0;
                int cantMayores = mayores != null ? mayores.Select(m => m.TipoMayor).Distinct().Count() : 0;

                if (lblStatusPasoIngreso != null)
                {
                    if (cant104 > 0)
                    {
                        lblStatusPasoIngreso.Text = string.Format("{0} período(s) 104 cargado(s)", cant104);
                        lblStatusPasoIngreso.CssClass = "step-status-badge ok";
                    }
                    else
                    {
                        lblStatusPasoIngreso.Text = "Sin declaraciones (Inicie aquí)";
                        lblStatusPasoIngreso.CssClass = "step-status-badge warn";
                    }
                }

                if (lblStatusPasoLevantamiento != null)
                {
                    if (cantComps > 0 || cantMayores > 0)
                    {
                        lblStatusPasoLevantamiento.Text = string.Format("{0} comp. / {1} mayor(es)", cantComps, cantMayores);
                        lblStatusPasoLevantamiento.CssClass = "step-status-badge ok";
                    }
                    else
                    {
                        lblStatusPasoLevantamiento.Text = "Pendiente de insumos";
                        lblStatusPasoLevantamiento.CssClass = "step-status-badge pending";
                    }
                }

                if (lblStatusPasoCotejo != null)
                {
                    if (cant104 > 0)
                    {
                        lblStatusPasoCotejo.Text = "Reglas aplicadas";
                        lblStatusPasoCotejo.CssClass = "step-status-badge ok";
                    }
                    else
                    {
                        lblStatusPasoCotejo.Text = "Requiere Hoja 1";
                        lblStatusPasoCotejo.CssClass = "step-status-badge pending";
                    }
                }

                if (lblStatusPasoCadena != null)
                {
                    if (cant104 > 0)
                    {
                        lblStatusPasoCadena.Text = "Trazabilidad activa";
                        lblStatusPasoCadena.CssClass = "step-status-badge ok";
                    }
                    else
                    {
                        lblStatusPasoCadena.Text = "Requiere Hoja 1";
                        lblStatusPasoCadena.CssClass = "step-status-badge pending";
                    }
                }

                if (lblStatusPasoResumen != null)
                {
                    if (cant104 > 0)
                    {
                        lblStatusPasoResumen.Text = "Listo para liquidar";
                        lblStatusPasoResumen.CssClass = "step-status-badge ok";
                    }
                    else
                    {
                        lblStatusPasoResumen.Text = "Pendiente";
                        lblStatusPasoResumen.CssClass = "step-status-badge pending";
                    }
                }
            }
            catch
            {
                // Manejo silencioso en carga inicial de etapas
            }
        }

        private string FormatearPeriodo(string mes, string anio)
        {
            if (string.IsNullOrEmpty(mes) && string.IsNullOrEmpty(anio))
                return "No definido";

            string nombreMes = "";
            int numMes;
            if (int.TryParse(mes, out numMes) && numMes >= 1 && numMes <= 12)
            {
                nombreMes = EcCulture.DateTimeFormat.GetMonthName(numMes);
            }
            else if (!string.IsNullOrEmpty(mes))
            {
                nombreMes = mes;
            }

            if (!string.IsNullOrEmpty(nombreMes) && !string.IsNullOrEmpty(anio))
                return nombreMes + " " + anio;
            if (!string.IsNullOrEmpty(anio))
                return anio;
            return nombreMes;
        }

        #endregion

        #region Pestaña 2: Comprobantes SRI y XML

        private HashSet<string> _periodosRecienAfectados41;
        private bool _evaluarContraccionPorCierre41;

        private void CargarComprobantes()
        {
            try
            {
                var repo = new ArrastreIvaRepository();
                int targetId = TargetOrdenId;

                if (targetId <= 0)
                {
                    if (pnlSinComprobantes != null) pnlSinComprobantes.Visible = true;
                    if (rptComprobantesPorMes != null) rptComprobantesPorMes.Visible = false;
                    if (pnlHistorialRechazados != null) pnlHistorialRechazados.Visible = false;
                    return;
                }

                // 1. Cargar períodos oficiales Formulario 104
                var periodos = repo.ObtenerPeriodos(targetId);
                if (rptPeriodos104Resumen != null)
                {
                    rptPeriodos104Resumen.DataSource = periodos;
                    rptPeriodos104Resumen.DataBind();
                }

                // 2. Cargar comprobantes de retención
                var comps = repo.ObtenerComprobantes(targetId);
                ArrastreIvaConciliacionService.ConciliarComprobantesIndividuales(comps);
                if (comps != null && comps.Count > 0)
                {
                    foreach (var c in comps)
                    {
                        ArrastreIvaCalculatorService.EvaluarElegibilidadYCaducidad(c, DateTime.Today);
                    }
                }

                var compsOperativos = (comps ?? new List<ArrastreComprobanteDto>())
                    .Where(c => !string.Equals(c.EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                var compsRechazados = (comps ?? new List<ArrastreComprobanteDto>())
                    .Where(c => string.Equals(c.EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                var periodosVenta = ObtenerPeriodosFiscalesVentaActual();
                HashSet<int> idsSelGuardados;
                HashSet<string> mesesAbiertosGuardados;
                bool estadoMesesInicializado;
                ObtenerEstadoSeleccion41(targetId, out idsSelGuardados, out mesesAbiertosGuardados, out estadoMesesInicializado);
                _idsSeleccionadosRender41 = idsSelGuardados;

                if (compsOperativos.Count > 0 || periodosVenta.Count > 0)
                {
                    if (pnlSinComprobantes != null) pnlSinComprobantes.Visible = (compsOperativos.Count == 0 && compsRechazados.Count == 0);
                    var gruposMes = AgruparRetencionesOperativasPorMes(
                        periodosVenta, compsOperativos, _resultadosPorMesCarga, mesesAbiertosGuardados, compsRechazados, _periodosRecienAfectados41, estadoMesesInicializado, _evaluarContraccionPorCierre41);

                    if (litTotalElegiblesGlobal41 != null)
                        litTotalElegiblesGlobal41.Text = gruposMes.Sum(g => g.CantidadAprobables).ToString(CultureInfo.InvariantCulture);

                    if (rptComprobantesPorMes != null)
                    {
                        rptComprobantesPorMes.Visible = true;
                        rptComprobantesPorMes.DataSource = gruposMes;
                        rptComprobantesPorMes.DataBind();
                    }

                    // Sincronizar meses abiertos con la decisión del servidor (contrae automáticamente meses 100% aprobados o rechazados)
                    var abiertosActuales = gruposMes
                        .Where(g => g.AbrirDetalle && !string.IsNullOrEmpty(g.ClavePeriodo))
                        .Select(g => g.ClavePeriodo)
                        .ToList();
                    if (hdnMesesAbiertos41 != null)
                        hdnMesesAbiertos41.Value = string.Join(",", abiertosActuales);
                    Session["Arrastre41_MesesAbiertos_" + targetId] = new HashSet<string>(abiertosActuales, StringComparer.OrdinalIgnoreCase);
                }
                else
                {
                    if (pnlSinComprobantes != null) pnlSinComprobantes.Visible = true;
                    if (litTotalElegiblesGlobal41 != null) litTotalElegiblesGlobal41.Text = "0";
                    if (rptComprobantesPorMes != null)
                    {
                        rptComprobantesPorMes.Visible = false;
                    }
                }

                // Sincronizar hidden field únicamente con IDs aún pendientes
                var idsPendientesActivos = new HashSet<int>(compsOperativos.Where(c => !c.EsAprobado).Select(c => c.Id));
                if (hdnIdsSeleccionados41 != null)
                {
                    var filtrados = (_idsSeleccionadosRender41 ?? new HashSet<int>()).Where(id => idsPendientesActivos.Contains(id)).ToList();
                    hdnIdsSeleccionados41.Value = string.Join(",", filtrados);
                    Session["Arrastre41_Seleccion_" + targetId] = new HashSet<int>(filtrados);
                }

                CargarHistorialRechazados(repo, targetId, compsRechazados);

                // 3. Resumen y conciliación tripartita (XML vs SRI vs Formulario 104)
                var conciliacionService = new ArrastreIvaConciliacionService();
                var resumen = conciliacionService.ConciliarMultiFuente(targetId, periodos, comps, 0);

                if (litResumenTripartitoKpi != null)
                {
                    litResumenTripartitoKpi.Text = string.Format(@"
                        <div style=""display:grid; grid-template-columns:repeat(auto-fit, minmax(130px, 1fr)); gap:10px; margin-bottom:12px;"">
                            <div style=""background:#f8fafc; border:1px solid #cbd5e1; border-radius:6px; padding:8px; text-align:center;"">
                                <div style=""font-size:0.68rem; font-weight:700; color:#64748b; text-transform:uppercase;"">Total XML</div>
                                <div style=""font-size:1.0rem; font-weight:800; color:#0f172a;"">${0:N2}</div>
                                <div style=""font-size:0.68rem; color:#475569;"">{1} comprobantes</div>
                            </div>
                            <div style=""background:#f8fafc; border:1px solid #cbd5e1; border-radius:6px; padding:8px; text-align:center;"">
                                <div style=""font-size:0.68rem; font-weight:700; color:#64748b; text-transform:uppercase;"">Listado SRI</div>
                                <div style=""font-size:1.0rem; font-weight:800; color:#0f172a;"">${2:N2}</div>
                                <div style=""font-size:0.68rem; color:#475569;"">{3} registros</div>
                            </div>
                            <div style=""background:#f8fafc; border:1px solid #cbd5e1; border-radius:6px; padding:8px; text-align:center;"">
                                <div style=""font-size:0.68rem; font-weight:700; color:#64748b; text-transform:uppercase;"">Form 104 (C609)</div>
                                <div style=""font-size:1.0rem; font-weight:800; color:#0369a1;"">${4:N2}</div>
                                <div style=""font-size:0.68rem; color:#475569;"">Declarado en SRI</div>
                            </div>
                            <div style=""background:#f0fdf4; border:1px solid #86efac; border-radius:6px; padding:8px; text-align:center;"">
                                <div style=""font-size:0.68rem; font-weight:700; color:#15803d; text-transform:uppercase;"">Conciliados</div>
                                <div style=""font-size:1.0rem; font-weight:800; color:#15803d;"">{5}</div>
                                <div style=""font-size:0.68rem; color:#166534;"">XML = SRI</div>
                            </div>
                            <div style=""background:{6}; border:1px solid {7}; border-radius:6px; padding:8px; text-align:center;"">
                                <div style=""font-size:0.68rem; font-weight:700; color:{8}; text-transform:uppercase;"">Diferencias</div>
                                <div style=""font-size:1.0rem; font-weight:800; color:{8};"">{9}</div>
                                <div style=""font-size:0.68rem; color:{8};"">Diferencia valor</div>
                            </div>
                            <div style=""background:#fffbeb; border:1px solid #fde68a; border-radius:6px; padding:8px; text-align:center;"">
                                <div style=""font-size:0.68rem; font-weight:700; color:#b45309; text-transform:uppercase;"">Sin Respaldo</div>
                                <div style=""font-size:1.0rem; font-weight:800; color:#b45309;"">{10}</div>
                                <div style=""font-size:0.68rem; color:#92400e;"">Solo en SRI</div>
                            </div>
                            <div style=""background:#eff6ff; border:1px solid #bfdbfe; border-radius:6px; padding:8px; text-align:center;"">
                                <div style=""font-size:0.68rem; font-weight:700; color:#1d4ed8; text-transform:uppercase;"">Aprobados Fila 15</div>
                                <div style=""font-size:1.0rem; font-weight:800; color:#1d4ed8;"">${11:N2}</div>
                                <div style=""font-size:0.68rem; color:#1e40af;"">{12} aprobados</div>
                            </div>
                        </div>",
                        resumen.MontoTotalXml,
                        comps != null ? comps.Count(c => c.ExisteEnXml) : 0,
                        resumen.MontoTotalSri,
                        comps != null ? comps.Count(c => c.ExisteEnLevantamientoSri) : 0,
                        resumen.MontoTotalDeclarado104,
                        resumen.TotalConciliados,
                        resumen.TotalConDiferencias > 0 ? "#fef2f2" : "#f8fafc",
                        resumen.TotalConDiferencias > 0 ? "#fca5a5" : "#cbd5e1",
                        resumen.TotalConDiferencias > 0 ? "#b91c1c" : "#64748b",
                        resumen.TotalConDiferencias,
                        resumen.TotalSinRespaldo,
                        comps != null ? comps.Where(c => c.EsAprobado).Sum(c => c.ValorRetenidoTotal) : 0m,
                        comps != null ? comps.Count(c => c.EsAprobado) : 0);
                }

                if (rptResumenTripartitoPeriodos != null)
                {
                    rptResumenTripartitoPeriodos.DataSource = resumen.Periodos;
                    rptResumenTripartitoPeriodos.DataBind();
                }
            }
            catch (Exception ex)
            {
                MostrarError("Error al cargar información del SRI y comprobantes: " + ex.Message);
            }
        }

        public class PeriodoCargaMensualItem
        {
            public int Anio { get; set; }
            public int Mes { get; set; }
            public string ClavePeriodo { get; set; }
            public string NombreMes { get; set; }
            public int CantidadCargados { get; set; }
            public decimal TotalRetenido { get; set; }
            public string ResultadoHtml { get; set; }
            public bool AbrirDetalle { get; set; }
        }

        private Dictionary<string, List<string>> _resultadosPorMesCarga;

        public static List<PeriodoCargaMensualItem> GenerarListaPeriodosVenta(int anioInicio, int mesInicio, int anioFin, int mesFin)
        {
            var lista = new List<PeriodoCargaMensualItem>();
            if (anioInicio < 1990 || mesInicio < 1 || mesInicio > 12) return lista;

            DateTime inicio = new DateTime(anioInicio, mesInicio, 1);
            DateTime fin = (anioFin >= 1990 && mesFin >= 1 && mesFin <= 12 && (anioFin * 100 + mesFin) >= (anioInicio * 100 + mesInicio))
                ? new DateTime(anioFin, mesFin, 1)
                : inicio;

            string[] nombresMes = {
                "", "ENERO", "FEBRERO", "MARZO", "ABRIL", "MAYO", "JUNIO",
                "JULIO", "AGOSTO", "SEPTIEMBRE", "OCTUBRE", "NOVIEMBRE", "DICIEMBRE"
            };

            DateTime cursor = inicio;
            int guard = 0;
            while (cursor <= fin && guard < 120)
            {
                lista.Add(new PeriodoCargaMensualItem
                {
                    Anio = cursor.Year,
                    Mes = cursor.Month,
                    ClavePeriodo = string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", cursor.Year, cursor.Month),
                    NombreMes = string.Format(CultureInfo.InvariantCulture, "{0} {1}", nombresMes[cursor.Month], cursor.Year)
                });
                cursor = cursor.AddMonths(1);
                guard++;
            }
            return lista;
        }

        public static int ParsearMesVenta(object valor)
        {
            string raw = Convert.ToString(valor, CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(raw)) return 0;
            raw = raw.Trim();

            int num;
            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out num))
                return (num >= 1 && num <= 12) ? num : 0;

            string norm = raw.ToUpperInvariant()
                .Replace("Á", "A").Replace("É", "E").Replace("Í", "I")
                .Replace("Ó", "O").Replace("Ú", "U");

            switch (norm)
            {
                case "ENERO": case "ENE": return 1;
                case "FEBRERO": case "FEB": return 2;
                case "MARZO": case "MAR": return 3;
                case "ABRIL": case "ABR": return 4;
                case "MAYO": case "MAY": return 5;
                case "JUNIO": case "JUN": return 6;
                case "JULIO": case "JUL": return 7;
                case "AGOSTO": case "AGO": return 8;
                case "SEPTIEMBRE": case "SETIEMBRE": case "SEP": case "SET": return 9;
                case "OCTUBRE": case "OCT": return 10;
                case "NOVIEMBRE": case "NOV": return 11;
                case "DICIEMBRE": case "DIC": return 12;
                default: return 0;
            }
        }

        private List<PeriodoCargaMensualItem> ObtenerPeriodosFiscalesVentaActual()
        {
            int ventaId = VentaId;
            if (ventaId <= 0 && TargetOrdenId > 0)
            {
                ventaId = ArrastreIvaRepository.ObtenerVentaIdDeOrden(TargetOrdenId);
            }

            if (ventaId > 0)
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == ventaId
                        && (v.estadoEliminado == null || v.estadoEliminado != "SI"));
                    if (venta != null)
                    {
                        int aI = 0, aF = 0;
                        int.TryParse((Convert.ToString(venta.anio, CultureInfo.InvariantCulture) ?? string.Empty).Trim(), out aI);
                        int mI = ParsearMesVenta(venta.mes);
                        int.TryParse((Convert.ToString(venta.anioHasta, CultureInfo.InvariantCulture) ?? string.Empty).Trim(), out aF);
                        int mF = ParsearMesVenta(venta.mesHasta);

                        var deVenta = GenerarListaPeriodosVenta(aI, mI, aF, mF);
                        if (deVenta.Count > 0) return deVenta;
                    }
                }
            }

            var periodos = new ArrastreIvaRepository().ObtenerPeriodos(TargetOrdenId) ?? new List<ArrastrePeriodoDto>();
            if (periodos.Count > 0)
            {
                var minP = periodos.OrderBy(p => p.Anio).ThenBy(p => p.Mes).First();
                var maxP = periodos.OrderByDescending(p => p.Anio).ThenByDescending(p => p.Mes).First();
                return GenerarListaPeriodosVenta(minP.Anio, minP.Mes, maxP.Anio, maxP.Mes);
            }
            return new List<PeriodoCargaMensualItem>();
        }

        public static List<PeriodoCargaMensualItem> ConstruirBloquesMesesMayores(
            List<PeriodoCargaMensualItem> periodosVenta,
            IEnumerable<Tuple<int, int>> periodosDatos)
        {
            string[] nombresMes = { "", "ENERO", "FEBRERO", "MARZO", "ABRIL", "MAYO", "JUNIO", "JULIO", "AGOSTO", "SEPTIEMBRE", "OCTUBRE", "NOVIEMBRE", "DICIEMBRE" };
            var resultado = new List<PeriodoCargaMensualItem>();
            var registrados = new HashSet<string>();

            if (periodosVenta != null)
            {
                foreach (var p in periodosVenta)
                {
                    if (p == null || p.Anio <= 0 || p.Mes < 1 || p.Mes > 12) continue;
                    string clave = string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", p.Anio, p.Mes);
                    if (registrados.Add(clave))
                    {
                        resultado.Add(new PeriodoCargaMensualItem
                        {
                            Anio = p.Anio,
                            Mes = p.Mes,
                            ClavePeriodo = clave,
                            NombreMes = string.IsNullOrWhiteSpace(p.NombreMes)
                                ? string.Format(CultureInfo.InvariantCulture, "{0} {1}", nombresMes[p.Mes], p.Anio)
                                : p.NombreMes
                        });
                    }
                }
            }

            if (periodosDatos != null)
            {
                foreach (var d in periodosDatos.Where(x => x != null && x.Item1 > 0 && x.Item2 >= 1 && x.Item2 <= 12)
                    .OrderBy(x => x.Item1).ThenBy(x => x.Item2))
                {
                    string clave = string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", d.Item1, d.Item2);
                    if (registrados.Add(clave))
                    {
                        resultado.Add(new PeriodoCargaMensualItem
                        {
                            Anio = d.Item1,
                            Mes = d.Item2,
                            ClavePeriodo = clave,
                            NombreMes = string.Format(CultureInfo.InvariantCulture, "{0} {1}", nombresMes[d.Item2], d.Item1)
                        });
                    }
                }
            }

            return resultado;
        }

        private string ObtenerEtiquetaRangoBadge(string rango)
        {
            switch ((rango ?? "").ToUpperInvariant())
            {
                case "EN_RANGO":
                    return "<span style='background:#dcfce7; color:#16a34a; font-weight:700; padding:2px 6px; border-radius:4px; font-size:0.70rem;'>EN RANGO</span>";
                case "ANTECEDENTE":
                    return "<span style='background:#fef3c7; color:#d97706; font-weight:700; padding:2px 6px; border-radius:4px; font-size:0.70rem;'>ANTECEDENTE</span>";
                default:
                    return "<span style='background:#f1f5f9; color:#64748b; font-weight:700; padding:2px 6px; border-radius:4px; font-size:0.70rem;'>FUERA DE RANGO</span>";
            }
        }

        private HashSet<int> _idsSeleccionadosRender41;

        public class RetencionMensualGrupoItem
        {
            public int Anio { get; set; }
            public int Mes { get; set; }
            public string ClavePeriodo { get; set; }
            public string NombreMes { get; set; }
            public int CantidadComprobantes { get; set; }
            public int CantidadPendientes { get; set; }
            public int CantidadAprobados { get; set; }
            public int CantidadAprobables { get; set; }
            public int CantidadObservadosRechazados { get; set; }
            public decimal TotalRetenido { get; set; }
            public string ResultadoCargaHtml { get; set; }
            public bool AbrirDetalle { get; set; }
            public List<ArrastreComprobanteDto> Comprobantes { get; set; }
        }

        public static bool EsComprobanteAprobableMasivo(object compObj)
        {
            var c = compObj as ArrastreComprobanteDto;
            if (c == null) return false;
            return ArrastreIvaConciliacionService.ValidarAprobacionMasiva(c, c.PeriodoFiscalAnio, c.PeriodoFiscalMes, out _);
        }

        public static string ObtenerMotivoNoAprobableMasivo(object compObj)
        {
            var c = compObj as ArrastreComprobanteDto;
            if (c == null) return "Comprobante no disponible.";
            string motivo;
            ArrastreIvaConciliacionService.ValidarAprobacionMasiva(c, c.PeriodoFiscalAnio, c.PeriodoFiscalMes, out motivo);
            return motivo ?? "";
        }

        public static List<RetencionMensualGrupoItem> AgruparRetencionesOperativasPorMes(
            List<PeriodoCargaMensualItem> periodosVenta,
            List<ArrastreComprobanteDto> comprobantes,
            Dictionary<string, List<string>> resultadosPorMesCarga = null,
            HashSet<string> mesesAbiertosGuardados = null,
            List<ArrastreComprobanteDto> comprobantesRechazados = null,
            HashSet<string> periodosRecienAfectados = null,
            bool estadoMesesInicializado = false,
            bool contraerSiFinalizado = false)
        {
            var activos = (comprobantes ?? new List<ArrastreComprobanteDto>())
                .Where(c => c != null && !string.Equals(c.EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase))
                .ToList();
            var rechazados = (comprobantesRechazados ?? new List<ArrastreComprobanteDto>())
                .Where(c => c != null)
                .ToList();

            var periodosDatos = activos
                .Where(c => c.PeriodoFiscalAnio > 0 && c.PeriodoFiscalMes >= 1 && c.PeriodoFiscalMes <= 12)
                .Select(c => Tuple.Create(c.PeriodoFiscalAnio, c.PeriodoFiscalMes));

            var bloques = ConstruirBloquesMesesMayores(periodosVenta, periodosDatos);
            var resultado = new List<RetencionMensualGrupoItem>();

            foreach (var b in bloques)
            {
                var delMes = activos
                    .Where(c => c.PeriodoFiscalAnio == b.Anio && c.PeriodoFiscalMes == b.Mes)
                    .OrderBy(c => c.FechaEmisionRetencion)
                    .ThenBy(c => c.Id)
                    .ToList();
                int rechMes = rechazados.Count(c => c.PeriodoFiscalAnio == b.Anio && c.PeriodoFiscalMes == b.Mes);
                int aprobadosMes = delMes.Count(x => x.EsAprobado);
                int pendientesMes = delMes.Count(x => !x.EsAprobado);
                int obsRechMes = rechMes + delMes.Count(x => !x.EsAprobado
                    && !ArrastreIvaConciliacionService.ValidarAprobacionMasiva(x, b.Anio, b.Mes, out _));

                string htmlCarga = "";
                List<string> msgs = null;
                bool tieneResultadoCarga = resultadosPorMesCarga != null
                    && resultadosPorMesCarga.TryGetValue(b.ClavePeriodo, out msgs)
                    && msgs != null && msgs.Count > 0;
                if (tieneResultadoCarga)
                {
                    htmlCarga = "<ul style='margin:4px 0 0 16px; padding:0;'>" +
                        string.Join("", msgs.Select(x => "<li>" + x + "</li>")) +
                        "</ul>";
                }

                bool abrirPorUsuario = mesesAbiertosGuardados != null && mesesAbiertosGuardados.Contains(b.ClavePeriodo);
                bool recienAfectado = (periodosRecienAfectados != null && periodosRecienAfectados.Contains(b.ClavePeriodo))
                    || (periodosRecienAfectados == null && tieneResultadoCarga);
                bool tienePendientes = pendientesMes > 0;
                bool todosAprobados = delMes.Count > 0 && pendientesMes == 0 && aprobadosMes == delMes.Count;
                bool todosRechazados = delMes.Count == 0 && rechMes > 0;

                bool abrirDetalle;
                if (recienAfectado)
                    abrirDetalle = true; // Se expande selectivamente el período que recibió nuevos comprobantes
                else if (contraerSiFinalizado && (todosAprobados || todosRechazados))
                    abrirDetalle = false; // Tras aprobar/rechazar, si quedó 100% aprobado o rechazado se contrae automáticamente
                else if (!estadoMesesInicializado)
                    abrirDetalle = tienePendientes && !(todosAprobados || todosRechazados); // Carga inicial: abre solo los que tienen pendientes
                else
                    abrirDetalle = abrirPorUsuario; // Postbacks/actualizaciones: cada período conserva exactamente su estado individual anterior

                resultado.Add(new RetencionMensualGrupoItem
                {
                    Anio = b.Anio,
                    Mes = b.Mes,
                    ClavePeriodo = b.ClavePeriodo,
                    NombreMes = b.NombreMes,
                    CantidadComprobantes = delMes.Count,
                    CantidadPendientes = pendientesMes,
                    CantidadAprobados = aprobadosMes,
                    CantidadAprobables = delMes.Count(x => ArrastreIvaConciliacionService.ValidarAprobacionMasiva(x, b.Anio, b.Mes, out _)),
                    CantidadObservadosRechazados = obsRechMes,
                    TotalRetenido = delMes.Sum(x => x.ValorRetenidoTotal),
                    ResultadoCargaHtml = htmlCarga,
                    AbrirDetalle = abrirDetalle,
                    Comprobantes = delMes
                });
            }

            var sinPeriodo = activos
                .Where(c => c.PeriodoFiscalAnio <= 0 || c.PeriodoFiscalMes < 1 || c.PeriodoFiscalMes > 12)
                .ToList();
            if (sinPeriodo.Count > 0)
            {
                resultado.Add(new RetencionMensualGrupoItem
                {
                    Anio = 0,
                    Mes = 0,
                    ClavePeriodo = "SIN-PERIODO",
                    NombreMes = "SIN PERÍODO FISCAL ASIGNADO",
                    CantidadComprobantes = sinPeriodo.Count,
                    CantidadPendientes = sinPeriodo.Count(x => !x.EsAprobado),
                    CantidadAprobados = sinPeriodo.Count(x => x.EsAprobado),
                    CantidadAprobables = 0,
                    CantidadObservadosRechazados = sinPeriodo.Count,
                    TotalRetenido = sinPeriodo.Sum(x => x.ValorRetenidoTotal),
                    ResultadoCargaHtml = "",
                    AbrirDetalle = true,
                    Comprobantes = sinPeriodo
                });
            }

            return resultado;
        }

        private void ObtenerEstadoSeleccion41(int ordenId, out HashSet<int> idsSel, out HashSet<string> mesesAbiertos, out bool estadoMesesInicializado)
        {
            idsSel = new HashSet<int>();
            mesesAbiertos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            estadoMesesInicializado = IsPostBack;

            if (hdnIdsSeleccionados41 != null && !string.IsNullOrWhiteSpace(hdnIdsSeleccionados41.Value))
            {
                foreach (var p in hdnIdsSeleccionados41.Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int v;
                    if (int.TryParse(p.Trim(), out v) && v > 0) idsSel.Add(v);
                }
            }
            else if (!IsPostBack && Session != null && Session["Arrastre41_Seleccion_" + ordenId] is HashSet<int> sessSel)
            {
                idsSel = new HashSet<int>(sessSel);
            }

            if (IsPostBack && hdnMesesAbiertos41 != null)
            {
                foreach (var m in (hdnMesesAbiertos41.Value ?? string.Empty).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (!string.IsNullOrWhiteSpace(m)) mesesAbiertos.Add(m.Trim());
                }
            }
            else if (!IsPostBack && Session != null && Session["Arrastre41_MesesAbiertos_" + ordenId] is HashSet<string> sessMeses)
            {
                mesesAbiertos = new HashSet<string>(sessMeses, StringComparer.OrdinalIgnoreCase);
            }

            if (idsSel.Count == 0 && !IsPostBack)
            {
                new ArrastreIvaRepository().ObtenerAvanceIncompletoRetenciones(ordenId, out HashSet<int> bdIds, out HashSet<string> bdMeses);
                if (bdIds.Count > 0) idsSel = bdIds;
                if (!estadoMesesInicializado && bdMeses.Count > 0)
                {
                    mesesAbiertos = bdMeses;
                    estadoMesesInicializado = true;
                }
            }
        }

        private void CargarHistorialRechazados(ArrastreIvaRepository repo, int ordenId, List<ArrastreComprobanteDto> compsRechazados)
        {
            if (pnlHistorialRechazados == null || litHistorialRechazados == null) return;
            if (compsRechazados == null || compsRechazados.Count == 0)
            {
                litHistorialRechazados.Text = string.Empty;
                pnlHistorialRechazados.Visible = false;
                return;
            }

            var movs = repo.ObtenerMovimientos(ordenId) ?? new List<ArrastreMovimientoDto>();
            var ultimoRechazoPorComp = movs
                .Where(m => string.Equals(m.TipoMovimiento, "RECHAZO", StringComparison.OrdinalIgnoreCase))
                .GroupBy(m => m.ComprobanteId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.FechaMovimiento).ThenByDescending(x => x.Id).FirstOrDefault());

            var sb = new StringBuilder();
            sb.Append("<details class='aa-mayor-mes-bloque' style='border-color:#fecaca; background:#fffafa;'>");
            sb.AppendFormat(
                "<summary style='padding:8px 12px; background:#fef2f2; cursor:pointer; font-weight:700; font-size:0.82rem; color:#991b1b; display:flex; align-items:center; justify-content:space-between; border-bottom:1px solid #fecaca;'>" +
                "<span><i class='fa fa-history'></i> Historial de Auditor&iacute;a &mdash; Comprobantes Rechazados (excluidos de la vista operativa y c&aacute;lculos de aprobaci&oacute;n)</span>" +
                "<span style='font-size:0.75rem; font-weight:700;'>{0} rechazado(s) &bull; ${1:N2}</span></summary>",
                compsRechazados.Count,
                compsRechazados.Sum(x => x.ValorRetenidoTotal));

            sb.Append("<div class='aa-mayor-table-scroll'><table class='aa-excel-table'><thead><tr>");
            sb.Append("<th>Per&iacute;odo Fiscal</th><th>RUC Emisor</th><th>Raz&oacute;n Social Emisor</th><th>N&deg; Comprobante</th>");
            sb.Append("<th>Autorizaci&oacute;n / Clave</th><th>Emisi&oacute;n</th><th class='num'>Valor Retenido</th>");
            sb.Append("<th class='center'>Fuentes Conservadas</th><th class='center'>Cotejo</th><th class='center'>Estado</th>");
            sb.Append("<th>Motivo de Rechazo / Trazabilidad</th></tr></thead><tbody>");

            foreach (var c in compsRechazados.OrderBy(x => x.PeriodoFiscalAnio).ThenBy(x => x.PeriodoFiscalMes).ThenBy(x => x.FechaEmisionRetencion))
            {
                ultimoRechazoPorComp.TryGetValue(c.Id, out ArrastreMovimientoDto movRechazo);
                string motivo = movRechazo != null && !string.IsNullOrWhiteSpace(movRechazo.Observaciones)
                    ? movRechazo.Observaciones
                    : (c.ObservacionesAuditoria ?? "Rechazado por el asesor.");
                string trazaFecha = movRechazo != null
                    ? string.Format("{0:dd/MM/yyyy HH:mm} (Usr #{1})", movRechazo.FechaMovimiento, movRechazo.UsuarioId)
                    : "-";

                sb.Append("<tr style='background:#fff5f5; color:#7f1d1d;'>");
                sb.AppendFormat("<td>{0:D2}/{1}</td>", c.PeriodoFiscalMes, c.PeriodoFiscalAnio);
                sb.AppendFormat("<td>{0}</td>", HttpUtility.HtmlEncode(c.RucEmisor));
                sb.AppendFormat("<td>{0}</td>", HttpUtility.HtmlEncode(c.RazonSocialEmisor));
                sb.AppendFormat("<td>{0}</td>", HttpUtility.HtmlEncode(c.NumeroComprobanteRetencionFormateado));
                sb.AppendFormat("<td style='font-size:0.72rem;'>{0}</td>", HttpUtility.HtmlEncode(c.NumeroAutorizacionSRI));
                sb.AppendFormat("<td>{0:dd/MM/yyyy}</td>", c.FechaEmisionRetencion);
                sb.AppendFormat("<td class='num' style='font-weight:700;'>${0:N2}</td>", c.ValorRetenidoTotal);
                sb.AppendFormat("<td class='center'><span class='aa-badge aa-badge-info'>{0}</span></td>", HttpUtility.HtmlEncode(c.FuentesRegistradas));
                sb.AppendFormat("<td class='center'><span class='{0}'>{1}</span></td>", ObtenerClaseBadgeConciliacion(c.EstadoConciliacion), HttpUtility.HtmlEncode(c.EstadoConciliacion));
                sb.Append("<td class='center'><span class='aa-badge aa-badge-error'>RECHAZADO</span></td>");
                sb.AppendFormat("<td style='white-space:normal; min-width:220px; font-size:0.76rem;'><strong>{0}</strong><br/><span style='color:#64748b;'>{1}</span></td>",
                    HttpUtility.HtmlEncode(motivo), HttpUtility.HtmlEncode(trazaFecha));
                sb.Append("</tr>");
            }

            sb.Append("</tbody></table></div></details>");
            litHistorialRechazados.Text = sb.ToString();
            pnlHistorialRechazados.Visible = true;
        }

        protected void btnProcesarCargaMensual_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId;
                if (targetId <= 0)
                {
                    MostrarError("El trámite actual (Venta #" + VentaId + ") no cuenta con una Orden de Devolución asociada en GTORDENESDEVOLUCIONES.");
                    return;
                }

                var archivosSubidos = fuCargaMensualBridge != null && fuCargaMensualBridge.HasFiles
                    ? fuCargaMensualBridge.PostedFiles
                    : null;

                if (archivosSubidos == null || archivosSubidos.Count == 0)
                {
                    if (lblMensajeCargaMensual != null)
                    {
                        lblMensajeCargaMensual.Text = "No se recibieron archivos para procesar.";
                        lblMensajeCargaMensual.ForeColor = Color.FromArgb(185, 28, 28);
                    }
                    return;
                }

                var mapaOrigen = new Dictionary<string, Queue<string>>(StringComparer.OrdinalIgnoreCase);
                string rawMapa = hdnMapaCargaMensual != null ? (hdnMapaCargaMensual.Value ?? "") : "";
                foreach (var linea in rawMapa.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var partes = linea.Split('|');
                    if (partes.Length >= 2)
                    {
                        string nom = partes[0].Trim();
                        string per = partes[1].Trim();
                        if (!mapaOrigen.ContainsKey(nom)) mapaOrigen[nom] = new Queue<string>();
                        mapaOrigen[nom].Enqueue(per);
                    }
                }

                var periodosVenta = ObtenerPeriodosFiscalesVentaActual();
                var clavesEnRango = new HashSet<string>(periodosVenta.Select(p => p.ClavePeriodo));
                _resultadosPorMesCarga = new Dictionary<string, List<string>>();

                Action<string, string> agregarMsgMes = (claveMes, htmlMsg) =>
                {
                    if (string.IsNullOrEmpty(claveMes)) return;
                    if (!_resultadosPorMesCarga.ContainsKey(claveMes))
                        _resultadosPorMesCarga[claveMes] = new List<string>();
                    _resultadosPorMesCarga[claveMes].Add(htmlMsg);
                };

                var extractorXml = new ArrastreIvaExtractorService();
                var extractorPdf = new ArrastreIvaPdfExtractorService();
                var repo = new ArrastreIvaRepository();
                int usuarioId = ObtenerUsuarioActualId();

                int totalPersistidos = 0;
                int totalDuplicados = 0;
                int totalAdvertencias = 0;
                int totalErrores = 0;

                // Preparar lista ordenada: primero XML/ZIP (fuente autoritativa) y luego PDF (respaldo/extracción)
                var colaArchivos = new List<Tuple<HttpPostedFile, string, string>>();
                foreach (HttpPostedFile file in archivosSubidos)
                {
                    string nombreArchivo = Path.GetFileName(file.FileName ?? "");
                    string periodoOrigen = "";
                    if (mapaOrigen.TryGetValue(nombreArchivo, out Queue<string> q) && q.Count > 0)
                        periodoOrigen = q.Dequeue();
                    string ext = Path.GetExtension(nombreArchivo).ToLowerInvariant();
                    colaArchivos.Add(Tuple.Create(file, nombreArchivo, periodoOrigen));
                }

                var archivosOrdenados = colaArchivos
                    .OrderBy(t => {
                        string e2 = Path.GetExtension(t.Item2).ToLowerInvariant();
                        return (e2 == ".xml" || e2 == ".zip") ? 0 : (e2 == ".pdf" ? 1 : 2);
                    })
                    .ToList();

                var nombresBaseSinIva = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var itemArchivo in archivosOrdenados)
                {
                    HttpPostedFile file = itemArchivo.Item1;
                    string nombreArchivo = itemArchivo.Item2;
                    string periodoOrigen = itemArchivo.Item3;
                    string nombreBase = Path.GetFileNameWithoutExtension(nombreArchivo);
                    string ext = Path.GetExtension(nombreArchivo).ToLowerInvariant();

                    if (ext == ".xml" || ext == ".zip")
                    {
                        var resXml = extractorXml.ProcesarLoteArchivos(
                            new[] { Tuple.Create(nombreArchivo, file.InputStream) },
                            targetId,
                            usuarioId);

                        totalPersistidos += resXml.ComprobantesPersistidos;
                        totalDuplicados += resXml.DuplicadosDetectados;

                        foreach (var det in resXml.Detalles)
                        {
                            string claveReal = (det.Anio > 0 && det.Mes >= 1 && det.Mes <= 12)
                                ? string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", det.Anio, det.Mes)
                                : "";

                            if (!det.Exitoso)
                            {
                                bool esSoloRenta = !string.IsNullOrEmpty(det.Mensaje) &&
                                    (det.Mensaje.IndexOf("Impuesto a la Renta", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     det.Mensaje.IndexOf("no registra retenciones de IVA", StringComparison.OrdinalIgnoreCase) >= 0);

                                if (esSoloRenta)
                                {
                                    nombresBaseSinIva.Add(Path.GetFileNameWithoutExtension(det.NombreArchivo ?? nombreBase));
                                    totalAdvertencias++;
                                    string msgRenta = string.Format("<span style='color:#64748b;'><strong>{0}:</strong> [SIN_RETENCIONES_IVA] {1}</span>",
                                        HttpUtility.HtmlEncode(det.NombreArchivo), HttpUtility.HtmlEncode(det.Mensaje));
                                    agregarMsgMes(periodoOrigen, msgRenta);
                                }
                                else
                                {
                                    totalErrores++;
                                    string estadoErr = (!string.IsNullOrEmpty(det.Mensaje) && det.Mensaje.IndexOf("persistir", StringComparison.OrdinalIgnoreCase) >= 0)
                                        ? "ERROR_PERSISTENCIA"
                                        : "ERROR_EXTRACCION";
                                    string msgErr = string.Format("<span style='color:#b91c1c;'><strong>{0}:</strong> [{1}] {2}</span>",
                                        HttpUtility.HtmlEncode(det.NombreArchivo), estadoErr, HttpUtility.HtmlEncode(det.Mensaje));
                                    agregarMsgMes(periodoOrigen, msgErr);
                                }
                                continue;
                            }

                            var notas = new List<string>();
                            if (string.IsNullOrEmpty(claveReal))
                            {
                                totalAdvertencias++;
                                notas.Add("Sin período fiscal identificable");
                            }
                            else
                            {
                                if (!string.IsNullOrEmpty(periodoOrigen) && claveReal != periodoOrigen)
                                {
                                    totalAdvertencias++;
                                    notas.Add(string.Format("Advertencia: pertenece al período real {0:00}/{1} (cargado en {2}); se conservó su período real",
                                        det.Mes, det.Anio, periodoOrigen));
                                }
                                if (clavesEnRango.Count > 0 && !clavesEnRango.Contains(claveReal))
                                {
                                    totalAdvertencias++;
                                    notas.Add(string.Format("Fuera del rango de la venta ({0:00}/{1})", det.Mes, det.Anio));
                                }
                            }
                            string estadoXml = det.Duplicados > 0 ? "DUPLICADO_IDENTICO" : "PROCESADO";
                            if (det.Duplicados > 0) notas.Add("Ya existía en el expediente");

                            string color = notas.Count > 0 ? "#b45309" : "#15803d";
                            string msgOk = string.Format("<span style='color:{0};'><strong>{1}:</strong> [{2}] {3}{4}</span>",
                                color,
                                HttpUtility.HtmlEncode(det.NombreArchivo),
                                estadoXml,
                                HttpUtility.HtmlEncode(det.Mensaje),
                                notas.Count > 0 ? " [" + HttpUtility.HtmlEncode(string.Join("; ", notas)) + "]" : "");

                            agregarMsgMes(periodoOrigen, msgOk);
                            if (!string.IsNullOrEmpty(claveReal) && claveReal != periodoOrigen)
                                agregarMsgMes(claveReal, msgOk);
                        }
                    }
                    else if (ext == ".pdf")
                    {
                        if (nombresBaseSinIva.Contains(nombreBase))
                        {
                            agregarMsgMes(periodoOrigen, string.Format("<span style='color:#64748b;'><strong>{0}:</strong> [SIN_RETENCIONES_IVA] Omitido porque su XML asociado contiene únicamente retenciones de Impuesto a la Renta.</span>",
                                HttpUtility.HtmlEncode(nombreArchivo)));
                            continue;
                        }

                        try
                        {
                            var lista = extractorPdf.ExtraerDesdePdf(file.InputStream, targetId, usuarioId, nombreArchivo);
                            if (lista == null || lista.Count == 0)
                            {
                                totalErrores++;
                                agregarMsgMes(periodoOrigen, string.Format("<span style='color:#b91c1c;'><strong>{0}:</strong> [ERROR_EXTRACCION] No se pudieron extraer datos de retención del PDF.</span>",
                                    HttpUtility.HtmlEncode(nombreArchivo)));
                                continue;
                            }

                            foreach (var comp in lista)
                            {
                                if (comp.OrigenDato == "PDF_SOLO_RENTA")
                                {
                                    totalAdvertencias++;
                                    agregarMsgMes(periodoOrigen, string.Format("<span style='color:#64748b;'><strong>{0}:</strong> [SIN_RETENCIONES_IVA] El PDF contiene únicamente retenciones de Impuesto a la Renta.</span>",
                                        HttpUtility.HtmlEncode(nombreArchivo)));
                                    continue;
                                }

                                bool esInsuficiente = comp.OrigenDato == "PDF_ESCANEO" || comp.OrigenDato == "PDF_INSUFICIENTE" ||
                                    (comp.ValorRetenidoTotal <= 0m && comp.BaseImponible <= 0m);

                                if (esInsuficiente)
                                {
                                    var yaExisteXml = repo.BuscarComprobanteExistente(targetId, comp.ClaveAccesoSRI, comp.RucEmisor,
                                        comp.EstablecimientoRetencion, comp.PuntoEmisionRetencion, comp.SecuencialRetencion);

                                    if (yaExisteXml != null && yaExisteXml.ExisteEnXml)
                                    {
                                        bool actPdf;
                                        repo.IncorporarComprobante(targetId, comp, usuarioId, out actPdf);
                                        totalDuplicados++;
                                        agregarMsgMes(periodoOrigen, string.Format("<span style='color:#15803d;'><strong>{0}:</strong> [COMPLETADO_CON_XML_Y_PDF] PDF asociado como respaldo documental al XML existente (ID #{1}, Valor IVA: ${2:N2}).</span>",
                                            HttpUtility.HtmlEncode(nombreArchivo), yaExisteXml.Id, yaExisteXml.ValorRetenidoTotal));
                                    }
                                    else
                                    {
                                        string estPdf = comp.OrigenDato == "PDF_ESCANEO" ? "PENDIENTE_REVISION" : "ERROR_EXTRACCION";
                                        totalErrores++;
                                        agregarMsgMes(periodoOrigen, string.Format("<span style='color:#b45309;'><strong>{0}:</strong> [{1}] No se extrajeron valores de retención IVA (> $0.00). No se insertó registro en $0.00; cargue el XML o verifique el documento.</span>",
                                            HttpUtility.HtmlEncode(nombreArchivo), estPdf));
                                    }
                                    continue;
                                }

                                bool actualizado;
                                repo.IncorporarComprobante(targetId, comp, usuarioId, out actualizado);
                                if (actualizado) totalDuplicados++;
                                else totalPersistidos++;

                                string estadoPdf = actualizado ? "COMPLETADO_CON_XML_Y_PDF" : "PROCESADO";

                                string claveReal = (comp.FechaEmisionRetencion > DateTime.MinValue)
                                    ? string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", comp.FechaEmisionRetencion.Year, comp.FechaEmisionRetencion.Month)
                                    : "";

                                var notas = new List<string>();
                                if (string.IsNullOrEmpty(claveReal))
                                {
                                    totalAdvertencias++;
                                    notas.Add("Sin período fiscal identificable");
                                }
                                else
                                {
                                    if (!string.IsNullOrEmpty(periodoOrigen) && claveReal != periodoOrigen)
                                    {
                                        totalAdvertencias++;
                                        notas.Add(string.Format("Advertencia: pertenece al período real {0:00}/{1} (cargado en {2}); se conservó su período real",
                                            comp.FechaEmisionRetencion.Month, comp.FechaEmisionRetencion.Year, periodoOrigen));
                                    }
                                    if (clavesEnRango.Count > 0 && !clavesEnRango.Contains(claveReal))
                                    {
                                        totalAdvertencias++;
                                        notas.Add(string.Format("Fuera del rango de la venta ({0:00}/{1})", comp.FechaEmisionRetencion.Month, comp.FechaEmisionRetencion.Year));
                                    }
                                }

                                string color = notas.Count > 0 ? "#b45309" : "#15803d";
                                string msgPdf = string.Format("<span style='color:{0};'><strong>{1}:</strong> [{2}] PDF procesado (Valor IVA: ${3:N2}){4}</span>",
                                    color,
                                    HttpUtility.HtmlEncode(nombreArchivo),
                                    estadoPdf,
                                    comp.ValorRetenidoTotal,
                                    notas.Count > 0 ? " [" + HttpUtility.HtmlEncode(string.Join("; ", notas)) + "]" : "");

                                agregarMsgMes(periodoOrigen, msgPdf);
                                if (!string.IsNullOrEmpty(claveReal) && claveReal != periodoOrigen)
                                    agregarMsgMes(claveReal, msgPdf);
                            }
                        }
                        catch (Exception exPdf)
                        {
                            totalErrores++;
                            agregarMsgMes(periodoOrigen, string.Format("<span style='color:#b91c1c;'><strong>{0}:</strong> [ERROR_PERSISTENCIA] {1}</span>",
                                HttpUtility.HtmlEncode(nombreArchivo), HttpUtility.HtmlEncode(exPdf.Message)));
                        }
                    }
                    else
                    {
                        totalErrores++;
                        agregarMsgMes(periodoOrigen, string.Format("<span style='color:#b91c1c;'><strong>{0}:</strong> [ERROR_EXTRACCION] Extensión no soportada (use XML, ZIP o PDF).</span>",
                            HttpUtility.HtmlEncode(nombreArchivo)));
                    }
                }

                if (lblMensajeCargaMensual != null)
                {
                    lblMensajeCargaMensual.Text = string.Format(
                        "Carga mensual procesada: {0} persistido(s), {1} duplicado(s)/actualizado(s), {2} advertencia(s) de período/rango, {3} error(es).",
                        totalPersistidos, totalDuplicados, totalAdvertencias, totalErrores);
                    lblMensajeCargaMensual.ForeColor = (totalErrores > 0 || totalAdvertencias > 0)
                        ? Color.FromArgb(180, 83, 9)
                        : Color.FromArgb(22, 101, 52);
                }

                CargarComprobantes();
            }
            catch (Exception ex)
            {
                MostrarError(FormatearAlertaErrorComprobante41("la carga mensual de comprobantes", ex));
            }
        }

        protected void btnVaciarColaMensual_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId;
                if (targetId <= 0)
                {
                    MostrarError("El trámite actual (Venta #" + VentaId + ") no cuenta con una Orden de Devolución asociada en GTORDENESDEVOLUCIONES.");
                    return;
                }

                string periodo = hdnPeriodoVaciarCola != null ? (hdnPeriodoVaciarCola.Value ?? string.Empty).Trim() : string.Empty;
                var partes = periodo.Split('-');
                int anio, mes;
                if (partes.Length != 2 || !int.TryParse(partes[0], out anio) || !int.TryParse(partes[1], out mes) || mes < 1 || mes > 12)
                    return;

                var repo = new ArrastreIvaRepository();
                int eliminados = repo.EliminarComprobantesPorPeriodo(targetId, anio, mes);

                if (_resultadosPorMesCarga != null)
                    _resultadosPorMesCarga.Remove(periodo);

                if (lblMensajeCargaMensual != null)
                {
                    lblMensajeCargaMensual.Text = eliminados > 0
                        ? string.Format("Se eliminaron {0} retención(es) del período {1:00}/{2:0000}.", eliminados, mes, anio)
                        : string.Format("Cola vaciada para el período {0:00}/{1:0000}.", mes, anio);
                    lblMensajeCargaMensual.ForeColor = Color.FromArgb(22, 101, 52);
                }

                CargarComprobantes();
            }
            catch (Exception ex)
            {
                MostrarError("Error al vaciar retenciones del período: " + ex.Message);
            }
        }

        protected void btnConsultarRetencionesSriIva_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId;
                if (targetId <= 0)
                {
                    MostrarEstadoConsultaSri("No se puede iniciar la consulta.", "El trámite actual no cuenta con una Orden de Devolución asociada.", TipoResultadoConsultaSriIva.ErrorInesperado);
                    return;
                }

                if (ArrastreIvaSriService.ConsultaOrdenEnCurso(targetId))
                {
                    SincronizarEstadoConsultaSriIva();
                    return;
                }

                int ventaId = VentaId > 0 ? VentaId : ArrastreIvaRepository.ObtenerVentaIdDeOrden(targetId);
                int clienteId = 0;
                string ruc = string.Empty;
                bool esPersonaNatural = EsIvaNaturales;

                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == ventaId
                        && (v.estadoEliminado == null || v.estadoEliminado != "SI"));
                    if (venta != null && venta.idCliente.HasValue)
                    {
                        clienteId = venta.idCliente.Value;
                        var cliente = db.CLIENTES.FirstOrDefault(c => c.codCliente == clienteId);
                        if (cliente != null)
                        {
                            string identificacionOriginal = (cliente.numeroIdentificacion ?? string.Empty).Trim();
                            if (!string.IsNullOrWhiteSpace(cliente.personaNatural))
                                esPersonaNatural = !string.Equals(cliente.personaNatural.Trim(), "NO", StringComparison.OrdinalIgnoreCase);
                            ruc = ArrastreIvaSriService.NormalizarIdentificacionParaConsultaSri(identificacionOriginal, esPersonaNatural);
                        }
                    }
                }

                if (clienteId <= 0 || string.IsNullOrWhiteSpace(ruc))
                {
                    MostrarEstadoConsultaSri("Identificación no válida.", "El contribuyente debe tener una cédula válida (Persona Natural) o RUC de 13 dígitos para consultar retenciones en el SRI.", TipoResultadoConsultaSriIva.ErrorInesperado);
                    return;
                }

                var periodos = ObtenerPeriodosVigentesParaSri(targetId);
                if (periodos.Count == 0)
                {
                    MostrarEstadoConsultaSri("Sin períodos configurados.", "No existen períodos fiscales vigentes configurados para consultar en el SRI.", TipoResultadoConsultaSriIva.Incompleto);
                    return;
                }

                ArrastreIvaSriService.IniciarConsultaSri(
                    targetId,
                    ventaId,
                    clienteId,
                    ruc,
                    ObtenerUsuarioActualId(),
                    periodos,
                    servicioId: esPersonaNatural ? 67 : 66);

                SincronizarEstadoConsultaSriIva();
            }
            catch (Exception ex)
            {
                MostrarEstadoConsultaSri("No se pudo iniciar la consulta al SRI.", FormatearAlertaErrorComprobante41("la consulta al SRI", ex), TipoResultadoConsultaSriIva.ErrorInesperado);
            }
        }

        protected void tmrConsultaSriIva_Tick(object sender, EventArgs e)
        {
            bool sigueEnCurso = SincronizarEstadoConsultaSriIva();
            if (!sigueEnCurso)
            {
                int targetId = TargetOrdenId;
                var estado = ArrastreIvaSriService.ObtenerEstadoConsulta(targetId);
                if (estado != null && estado.RequiereRecarga)
                {
                    ArrastreIvaSriService.LimpiarBanderaRecarga(targetId);
                    _periodosRecienAfectados41 = new HashSet<string>(
                        estado.PeriodosAfectados ?? new List<string>(),
                        StringComparer.OrdinalIgnoreCase);
                    CargarComprobantes();
                }
            }
        }

        private void IntentarRecuperarConsultaAgenteSiAplica()
        {
            try
            {
                if (!ArrastreIvaSriService.EsModoAgenteHabilitado())
                    return;

                int targetId = TargetOrdenId;
                if (targetId <= 0)
                    return;

                int ventaId = VentaId > 0 ? VentaId : ArrastreIvaRepository.ObtenerVentaIdDeOrden(targetId);
                if (ventaId <= 0)
                    return;

                int clienteId = 0;
                string ruc = string.Empty;
                bool esPersonaNatural = EsIvaNaturales;

                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == ventaId
                        && (v.estadoEliminado == null || v.estadoEliminado != "SI"));
                    if (venta != null && venta.idCliente.HasValue)
                    {
                        clienteId = venta.idCliente.Value;
                        var cliente = db.CLIENTES.FirstOrDefault(c => c.codCliente == clienteId);
                        if (cliente != null)
                        {
                            string identificacionOriginal = (cliente.numeroIdentificacion ?? string.Empty).Trim();
                            if (!string.IsNullOrWhiteSpace(cliente.personaNatural))
                                esPersonaNatural = !string.Equals(cliente.personaNatural.Trim(), "NO", StringComparison.OrdinalIgnoreCase);
                            ruc = ArrastreIvaSriService.NormalizarIdentificacionParaConsultaSri(identificacionOriginal, esPersonaNatural);
                        }
                    }
                }

                if (clienteId <= 0 || string.IsNullOrWhiteSpace(ruc))
                    return;

                int servicioId = esPersonaNatural ? 67 : 66;
                var periodos = ObtenerPeriodosVigentesParaSri(targetId);
                ArrastreIvaSriService.IntentarRecuperarTrabajoAgenteEnSegundoPlano(
                    targetId, servicioId, clienteId, ruc, periodos);
            }
            catch
            {
                // No interrumpir la carga de la pantalla ante fallos de red/recuperación.
            }
        }

        private bool SincronizarEstadoConsultaSriIva()
        {
            int targetId = TargetOrdenId;
            if (targetId <= 0)
            {
                if (tmrConsultaSriIva != null) tmrConsultaSriIva.Enabled = false;
                RestaurarBotonConsultaSriIva(false);
                return false;
            }

            var estado = ArrastreIvaSriService.ObtenerEstadoConsulta(targetId);
            if (estado == null)
            {
                bool activaSinCache = ArrastreIvaSriService.ConsultaOrdenEnCurso(targetId);
                if (tmrConsultaSriIva != null) tmrConsultaSriIva.Enabled = activaSinCache;
                RestaurarBotonConsultaSriIva(activaSinCache);
                if (pnlEstadoConsultaSriIva != null) pnlEstadoConsultaSriIva.Visible = activaSinCache;
                if (activaSinCache)
                    MostrarEstadoConsultaSri("Consultando retenciones en el SRI…", "La consulta está en progreso.", TipoResultadoConsultaSriIva.EnCurso);
                return activaSinCache;
            }

            bool enCurso = estado.EnCurso || ArrastreIvaSriService.ConsultaOrdenEnCurso(targetId);
            if (tmrConsultaSriIva != null) tmrConsultaSriIva.Enabled = enCurso;
            RestaurarBotonConsultaSriIva(enCurso);

            if (enCurso)
            {
                MostrarEstadoConsultaSri(
                    !string.IsNullOrWhiteSpace(estado.TituloMensaje) ? estado.TituloMensaje : "Consultando retenciones en el SRI…",
                    estado.Mensaje,
                    TipoResultadoConsultaSriIva.EnCurso);
                return true;
            }

            if (estado.RequiereRecarga)
            {
                ArrastreIvaSriService.LimpiarBanderaRecarga(targetId);
                _periodosRecienAfectados41 = new HashSet<string>(
                    estado.PeriodosAfectados ?? new List<string>(),
                    StringComparer.OrdinalIgnoreCase);
                CargarComprobantes();
            }

            MostrarEstadoConsultaSri(estado.TituloMensaje, estado.Mensaje, estado.TipoResultado);
            return false;
        }

        private void RestaurarBotonConsultaSriIva(bool enCurso)
        {
            if (btnConsultarRetencionesSriIva == null) return;
            btnConsultarRetencionesSriIva.Enabled = !enCurso;
            btnConsultarRetencionesSriIva.Text = enCurso ? "Consultando SRI..." : "Consultar retenciones del SRI";
            if (enCurso)
            {
                btnConsultarRetencionesSriIva.Attributes["data-consultando"] = "1";
                btnConsultarRetencionesSriIva.Style["opacity"] = "0.72";
                btnConsultarRetencionesSriIva.Style["cursor"] = "wait";
            }
            else
            {
                btnConsultarRetencionesSriIva.Attributes.Remove("data-consultando");
                btnConsultarRetencionesSriIva.Style.Remove("opacity");
                btnConsultarRetencionesSriIva.Style.Remove("cursor");
            }
        }

        private void MostrarEstadoConsultaSri(string titulo, string mensaje, TipoResultadoConsultaSriIva tipo)
        {
            string bg = "#f0f9ff";
            string border = "#7dd3fc";
            string color = "#0c4a6e";

            if (tipo == TipoResultadoConsultaSriIva.Exito)
            {
                bg = "#f0fdf4";
                border = "#86efac";
                color = "#166534";
            }
            else if (tipo == TipoResultadoConsultaSriIva.Incompleto
                || tipo == TipoResultadoConsultaSriIva.CaptchaRequerido
                || tipo == TipoResultadoConsultaSriIva.BloqueoTemporal
                || tipo == TipoResultadoConsultaSriIva.ConflictoOtraOrden)
            {
                bg = "#fffbeb";
                border = "#fcd34d";
                color = "#92400e";
            }
            else if (tipo != TipoResultadoConsultaSriIva.EnCurso)
            {
                bg = "#fef2f2";
                border = "#fca5a5";
                color = "#991b1b";
            }

            if (pnlEstadoConsultaSriIva != null)
            {
                pnlEstadoConsultaSriIva.Visible = !string.IsNullOrWhiteSpace(titulo) || !string.IsNullOrWhiteSpace(mensaje);
                pnlEstadoConsultaSriIva.Style["border-color"] = border;
                pnlEstadoConsultaSriIva.Style["background"] = bg;
                pnlEstadoConsultaSriIva.Style["color"] = color;
            }
            if (litEstadoConsultaSriIva != null)
            {
                string tituloHtml = !string.IsNullOrWhiteSpace(titulo)
                    ? "<strong>" + (tipo == TipoResultadoConsultaSriIva.EnCurso ? "<i class='fa fa-spinner fa-spin'></i> " : "") + Server.HtmlEncode(titulo) + "</strong>"
                    : string.Empty;
                string cuerpoHtml = !string.IsNullOrWhiteSpace(mensaje)
                    ? Server.HtmlEncode(mensaje)
                    : string.Empty;
                litEstadoConsultaSriIva.Text = (!string.IsNullOrEmpty(tituloHtml) && !string.IsNullOrEmpty(cuerpoHtml))
                    ? tituloHtml + "<div style='margin-top:2px;'>" + cuerpoHtml + "</div>"
                    : (tituloHtml + cuerpoHtml);
            }
        }

        private List<Tuple<int, int>> ObtenerPeriodosVigentesParaSri(int ordenId)
        {
            var combinados = new HashSet<Tuple<int, int>>();

            var periodosVigentes = new ArrastreIvaRepository().ObtenerPeriodos(ordenId) ?? new List<ArrastrePeriodoDto>();
            foreach (var p in periodosVigentes)
            {
                if (p != null && p.Anio > 0 && p.Mes >= 1 && p.Mes <= 12)
                    combinados.Add(Tuple.Create(p.Anio, p.Mes));
            }

            var periodosVenta = ObtenerPeriodosFiscalesVentaActual() ?? new List<PeriodoCargaMensualItem>();
            foreach (var p in periodosVenta)
            {
                if (p != null && p.Anio > 0 && p.Mes >= 1 && p.Mes <= 12)
                    combinados.Add(Tuple.Create(p.Anio, p.Mes));
            }

            return combinados
                .OrderBy(t => t.Item1)
                .ThenBy(t => t.Item2)
                .ToList();
        }

        public static string FormatearAlertaErrorComprobante41(string operacion, Exception ex)
        {
            string detalle = ex != null ? (ex.Message ?? string.Empty).Trim() : string.Empty;
            if (ex != null)
                System.Diagnostics.Trace.TraceError("Error en apartado 4.1 ({0}): [{1}] {2}", operacion, ex.GetType().Name, detalle);

            string lower = detalle.ToLowerInvariant();
            if (lower.Contains("otro trámite") || lower.Contains("otro tramite") || lower.Contains("otra orden"))
            {
                var match = System.Text.RegularExpressions.Regex.Match(detalle, @"Orden\s*#\s*(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    return string.Format(CultureInfo.InvariantCulture,
                        "Este comprobante ya se encuentra registrado en otra orden (Orden #{0}). No es posible registrarlo nuevamente.",
                        match.Groups[1].Value);
                }
                return "Este comprobante ya se encuentra registrado en otra orden. No es posible registrarlo nuevamente.";
            }

            if (lower.Contains("ya se encuentra registrado en este trámite")
                || lower.Contains("ya se encuentra registrado en este tramite")
                || lower.Contains("ya está registrado en esta orden")
                || lower.Contains("ya existe en esta orden"))
            {
                return "Este comprobante ya se encuentra registrado en esta orden.";
            }

            if (lower.Contains("clave de acceso") || lower.Contains("49 dígitos") || lower.Contains("49 digitos"))
            {
                return "La clave de acceso ingresada no es válida. Verifique que tenga los 49 dígitos y que corresponda a un comprobante de retención del SRI.";
            }

            if (ex is System.Net.Http.HttpRequestException || lower.Contains("no se pudo conectar") || lower.Contains("comunicación") || lower.Contains("comunicacion"))
            {
                return "No fue posible comunicarse con el SRI. Verifique su conexión e intente nuevamente.";
            }

            if (lower.Contains("http 500") || lower.Contains("error interno del servidor") || lower.Contains("internal server error"))
            {
                return string.Format(CultureInfo.InvariantCulture,
                    "Ocurrió un inconveniente inesperado al procesar {0}. Intente nuevamente o revise el registro técnico del servidor.",
                    operacion);
            }

            return string.IsNullOrWhiteSpace(detalle)
                ? string.Format(CultureInfo.InvariantCulture, "No se pudo completar {0}. Intente nuevamente.", operacion)
                : string.Format(CultureInfo.InvariantCulture, "No se pudo completar {0}: {1}", operacion, detalle);
        }

        protected void btnCargarXml_Click(object sender, EventArgs e)
        {
            if (fuXmlRetenciones == null || !fuXmlRetenciones.HasFiles)
            {
                lblMensajeCargaXml.Text = "Por favor seleccione al menos un archivo XML o ZIP de retención del SRI.";
                lblMensajeCargaXml.ForeColor = Color.FromArgb(185, 28, 28);
                return;
            }

            try
            {
                var extractor = new ArrastreIvaExtractorService();
                int usuarioId = ObtenerUsuarioActualId();
                int targetId = TargetOrdenId;

                if (targetId <= 0)
                {
                    MostrarError("El trámite actual (Venta #" + VentaId + ") no cuenta con una Orden de Devolución asociada en GTORDENESDEVOLUCIONES. Se requiere una Orden para registrar comprobantes.");
                    return;
                }

                var archivos = new List<Tuple<string, Stream>>();
                foreach (var file in fuXmlRetenciones.PostedFiles)
                {
                    archivos.Add(new Tuple<string, Stream>(file.FileName, file.InputStream));
                }

                var resultado = extractor.ProcesarLoteArchivos(archivos, targetId, usuarioId);

                var avisos = resultado.Detalles
                    .Where(d => !d.Exitoso && !string.IsNullOrWhiteSpace(d.Mensaje))
                    .Select(d => string.Format("{0}: {1}", d.NombreArchivo, d.Mensaje))
                    .Distinct()
                    .Take(3)
                    .ToList();

                string textoBase = string.Format(
                    "Lote procesado: {0} archivo(s) recibido(s), {1} comprobante(s) IVA extraído(s), {2} persistido(s) en SQL Server (Pendientes de Aprobación). " +
                    "Duplicados/Actualizados: {3}, Incompletos: {4}, Omitidos/Sin IVA: {5}, Errores: {6}.",
                    resultado.TotalArchivosRecibidos,
                    resultado.ComprobantesExtraidos,
                    resultado.ComprobantesPersistidos,
                    resultado.DuplicadosDetectados,
                    resultado.ComprobantesIncompletos,
                    resultado.ArchivosInvalidos,
                    resultado.ErroresProcesamiento);

                lblMensajeCargaXml.Text = avisos.Count > 0
                    ? textoBase + " Detalle: " + string.Join(" | ", avisos)
                    : textoBase;

                lblMensajeCargaXml.ForeColor = (resultado.ComprobantesPersistidos > 0)
                    ? Color.FromArgb(22, 101, 52)
                    : (resultado.DuplicadosDetectados > 0 ? Color.FromArgb(180, 83, 9) : Color.FromArgb(185, 28, 28));

                _periodosRecienAfectados41 = new HashSet<string>(
                    resultado.Detalles
                        .Where(d => d.ComprobantesPersistidos > 0 && d.Anio > 0 && d.Mes >= 1 && d.Mes <= 12)
                        .Select(d => string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", d.Anio, d.Mes)),
                    StringComparer.OrdinalIgnoreCase);

                CargarComprobantes();
            }
            catch (Exception ex)
            {
                MostrarError(FormatearAlertaErrorComprobante41("el procesamiento masivo de comprobantes XML/ZIP", ex));
            }
        }

        protected void btnCargarPdf_Click(object sender, EventArgs e)
        {
            if (fuPdfRetenciones == null || !fuPdfRetenciones.HasFiles)
            {
                lblMensajeCargaPdf.Text = "Por favor seleccione al menos un archivo PDF de comprobante de retención.";
                lblMensajeCargaPdf.ForeColor = Color.FromArgb(185, 28, 28);
                return;
            }

            try
            {
                var extractor = new ArrastreIvaPdfExtractorService();
                var repo = new ArrastreIvaRepository();
                int usuarioId = ObtenerUsuarioActualId();
                int targetId = TargetOrdenId;
                if (targetId <= 0)
                {
                    MostrarMensajeRevisionComprobantes("El trámite actual (Venta #" + VentaId + ") no cuenta con una Orden de Devolución asociada en GTORDENESDEVOLUCIONES. Se requiere una Orden para registrar comprobantes.", Color.FromArgb(185, 28, 28), true);
                    return;
                }

                int cargados = 0;
                int escaneados = 0;
                int errores = 0;
                var erroresDetalle = new List<string>();
                var periodosPdf = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var file in fuPdfRetenciones.PostedFiles)
                {
                    try
                    {
                        if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                        {
                            errores++;
                            continue;
                        }

                        var lista = extractor.ExtraerDesdePdf(file.InputStream, targetId, usuarioId, file.FileName);
                        if (lista != null && lista.Count > 0)
                        {
                            foreach (var comp in lista)
                            {
                                if (comp.OrigenDato == "PDF_SOLO_RENTA")
                                {
                                    errores++;
                                    erroresDetalle.Add(Path.GetFileName(file.FileName) + ": SIN_RETENCIONES_IVA (solo Renta)");
                                    continue;
                                }
                                bool esInsuf = comp.OrigenDato == "PDF_ESCANEO" || comp.OrigenDato == "PDF_INSUFICIENTE" ||
                                    (comp.ValorRetenidoTotal <= 0m && comp.BaseImponible <= 0m);
                                if (esInsuf)
                                {
                                    var yaXml = repo.BuscarComprobanteExistente(targetId, comp.ClaveAccesoSRI, comp.RucEmisor,
                                        comp.EstablecimientoRetencion, comp.PuntoEmisionRetencion, comp.SecuencialRetencion);
                                    if (yaXml != null && yaXml.ExisteEnXml)
                                    {
                                        repo.IncorporarComprobante(targetId, comp, usuarioId);
                                        cargados++;
                                    }
                                    else
                                    {
                                        if (comp.OrigenDato == "PDF_ESCANEO") escaneados++;
                                        else errores++;
                                        erroresDetalle.Add(Path.GetFileName(file.FileName) + ": sin valores IVA extraíbles (no insertado en $0.00)");
                                    }
                                    continue;
                                }

                                repo.IncorporarComprobante(targetId, comp, usuarioId);
                                cargados++;
                                if (comp.PeriodoFiscalAnio > 0 && comp.PeriodoFiscalMes >= 1 && comp.PeriodoFiscalMes <= 12)
                                    periodosPdf.Add(string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", comp.PeriodoFiscalAnio, comp.PeriodoFiscalMes));
                            }
                        }
                        else
                        {
                            errores++;
                        }
                    }
                    catch (Exception exPdf)
                    {
                        errores++;
                        erroresDetalle.Add(Path.GetFileName(file.FileName) + ": " + exPdf.Message);
                    }
                }

                string msg = string.Format("Se procesaron {0} comprobante(s) PDF correctamente.", cargados);
                if (escaneados > 0)
                {
                    msg += string.Format(" ({0} marcado(s) como escaneados para revisión manual)", escaneados);
                }
                if (errores > 0)
                {
                    msg += string.Format(" (Errores/Omitidos: {0})", errores);
                }

                lblMensajeCargaPdf.Text = Server.HtmlEncode(msg + " " + string.Join(" | ", erroresDetalle.Take(3)));
                lblMensajeCargaPdf.ForeColor = (cargados > 0)
                    ? Color.FromArgb(22, 101, 52)
                    : Color.FromArgb(185, 28, 28);

                _periodosRecienAfectados41 = periodosPdf;
                CargarComprobantes();
            }
            catch (Exception ex)
            {
                MostrarError(FormatearAlertaErrorComprobante41("el procesamiento de comprobantes PDF", ex));
            }
        }

        protected static string FormatearDatoEconomicoComprobante(object item, string campo)
        {
            var c = item as ArrastreComprobanteDto;
            if (c == null) return "";
            if (!c.TieneImporteEconomicoDisponible) return "N/D";
            if (campo == "BASE") return string.Format("{0:N2}", c.BaseImponible);
            if (campo == "PORC") return string.Format("{0:N0}%", c.PorcentajeRetencion);
            return string.Format("{0:N2}", c.ValorRetenidoTotal);
        }

        protected void btnCargarExcelSri_Click(object sender, EventArgs e)
        {
            if (fuExcelSri == null || !fuExcelSri.HasFile)
            {
                lblMensajeExcelSri.Text = "Seleccione el archivo Excel, CSV o TXT con el listado descargado del SRI.";
                lblMensajeExcelSri.ForeColor = Color.FromArgb(185, 28, 28);
                return;
            }

            try
            {
                string ext = Path.GetExtension(fuExcelSri.FileName ?? "").ToLowerInvariant();
                if (ext != ".xlsx" && ext != ".xlsm" && ext != ".xls" && ext != ".csv" && ext != ".txt" && ext != ".tsv")
                {
                    lblMensajeExcelSri.Text = "Formato no admitido (" + HttpUtility.HtmlEncode(ext) + "). Seleccione .xlsx, .xls, .csv o .txt.";
                    lblMensajeExcelSri.ForeColor = Color.FromArgb(185, 28, 28);
                    return;
                }

                var extractor = new ArrastreIvaExtractorService();
                var repo = new ArrastreIvaRepository();
                int usuarioId = ObtenerUsuarioActualId();
                int targetId = TargetOrdenId;
                if (targetId <= 0)
                {
                    MostrarMensajeRevisionComprobantes("El trámite actual (Venta #" + VentaId + ") no cuenta con una Orden de Devolución asociada en GTORDENESDEVOLUCIONES. Se requiere una Orden para registrar comprobantes.", Color.FromArgb(185, 28, 28), true);
                    return;
                }

                var extraccion = extractor.ExtraerListadoSriDetallado(fuExcelSri.FileContent, targetId, usuarioId, fuExcelSri.FileName);
                var comprobantesSri = extraccion != null ? extraccion.Comprobantes : new List<ArrastreComprobanteDto>();
                var resultadoImport = repo.ImportarListadoSri(targetId, comprobantesSri, usuarioId, extraccion);

                int conciliados = 0, conDif = 0, sinResp = 0;
                if (resultadoImport.EsExitoso || (comprobantesSri != null && comprobantesSri.Count > 0))
                {
                    var conciliacionService = new ArrastreIvaConciliacionService();
                    var periodos = repo.ObtenerPeriodos(targetId);
                    var comps = repo.ObtenerComprobantes(targetId);
                    var resultadoConcil = conciliacionService.ConciliarMultiFuente(targetId, periodos, comps, usuarioId);
                    conciliados = resultadoConcil.TotalConciliados;
                    conDif = resultadoConcil.TotalConDiferencias;
                    sinResp = resultadoConcil.TotalSinRespaldo;
                }

                int incorporados = resultadoImport.ComprobantesNuevosPersistidos + resultadoImport.ComprobantesCoincidentesActualizados;
                string periodosTxt = (resultadoImport.PeriodosFiscalesIdentificados != null && resultadoImport.PeriodosFiscalesIdentificados.Count > 0)
                    ? string.Join(", ", resultadoImport.PeriodosFiscalesIdentificados)
                    : "Ninguno";

                lblMensajeExcelSri.Text = string.Format(
                    "Importación SRI ({0}): Total filas detectadas: {1} | Comprobantes válidos: {2} | Incorporados: {3} ({4} nuevos, {5} conciliados con XML/PDF) | Duplicados: {6} | Registros con errores: {7} | Períodos fiscales identificados: {8}. " +
                    "Cotejo tripartito: {9} conciliados, {10} diferencias, {11} sin respaldo.",
                    HttpUtility.HtmlEncode(ext.TrimStart('.').ToUpperInvariant()),
                    resultadoImport.TotalLeidos,
                    resultadoImport.ComprobantesValidos,
                    incorporados,
                    resultadoImport.ComprobantesNuevosPersistidos,
                    resultadoImport.ComprobantesCoincidentesActualizados,
                    resultadoImport.DuplicadosDetectados,
                    resultadoImport.RegistrosInvalidos,
                    HttpUtility.HtmlEncode(periodosTxt),
                    conciliados,
                    conDif,
                    sinResp);

                if (resultadoImport.Errores != null && resultadoImport.Errores.Count > 0)
                {
                    lblMensajeExcelSri.Text += " Detalle errores: " +
                        HttpUtility.HtmlEncode(string.Join(" | ", resultadoImport.Errores.Take(3)));
                }

                lblMensajeExcelSri.ForeColor = (resultadoImport.EsExitoso || resultadoImport.DuplicadosDetectados > 0)
                    ? Color.FromArgb(22, 101, 52)
                    : Color.FromArgb(185, 28, 28);

                _periodosRecienAfectados41 = incorporados > 0
                    ? new HashSet<string>(
                        (comprobantesSri ?? new List<ArrastreComprobanteDto>())
                            .Where(c => c != null && c.PeriodoFiscalAnio > 0 && c.PeriodoFiscalMes >= 1 && c.PeriodoFiscalMes <= 12)
                            .Select(c => string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", c.PeriodoFiscalAnio, c.PeriodoFiscalMes)),
                        StringComparer.OrdinalIgnoreCase)
                    : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                CargarComprobantes();
                ActualizarEstadoEtapas(targetId, AplicaCriterioContable);
            }
            catch (Exception ex)
            {
                MostrarError(FormatearAlertaErrorComprobante41("la importación del listado del SRI", ex));
            }
        }

        protected void btnConciliarMultiFuente_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId;
                if (targetId <= 0)
                {
                    MostrarMensajeRevisionComprobantes("Se requiere una orden válida para ejecutar el cotejo multi-fuente.", Color.FromArgb(185, 28, 28), true);
                    return;
                }

                int usuarioId = ObtenerUsuarioActualId();
                var repo = new ArrastreIvaRepository();
                var conciliacionService = new ArrastreIvaConciliacionService();
                var periodos = repo.ObtenerPeriodos(targetId);
                var comps = repo.ObtenerComprobantes(targetId);

                var res = conciliacionService.ConciliarMultiFuente(targetId, periodos, comps, usuarioId);
                MostrarMensajeRevisionComprobantes(
                    string.Format("Cotejo tripartito completado: {0} conciliados plenamente, {1} con diferencias de valor, {2} sin respaldo XML, {3} no incluidos en listado SRI.",
                        res.TotalConciliados, res.TotalConDiferencias, res.TotalSinRespaldo, res.TotalNoIncluidosListado),
                    Color.FromArgb(22, 101, 52),
                    false);

                CargarComprobantes();
            }
            catch (Exception ex)
            {
                MostrarMensajeRevisionComprobantes("Error al ejecutar cotejo tripartito: " + ex.Message, Color.FromArgb(185, 28, 28), true);
            }
        }

        protected void btnAgregarManual_Click(object sender, EventArgs e)
        {
            try
            {
                string ruc = (txtManRuc.Text ?? "").Trim();
                string razon = (txtManRazon.Text ?? "").Trim();
                string ret = (txtManRetencion.Text ?? "").Trim();
                string aut = (txtManAutorizacion.Text ?? "").Trim();

                if (string.IsNullOrEmpty(ruc) || ruc.Length != 13)
                {
                    MostrarMensajeRevisionComprobantes("El RUC del emisor debe tener exactamente 13 dígitos.", Color.FromArgb(185, 28, 28), true);
                    return;
                }

                if (string.IsNullOrEmpty(razon))
                {
                    MostrarMensajeRevisionComprobantes("Ingrese la razón social o nombre del emisor.", Color.FromArgb(185, 28, 28), true);
                    return;
                }

                DateTime fechaEmision;
                if (!DateTime.TryParseExact((txtManFecha.Text ?? "").Trim(), new[] { "dd/MM/yyyy", "yyyy-MM-dd", "d/M/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaEmision))
                {
                    MostrarMensajeRevisionComprobantes("Formato de fecha de emisión inválido. Utilice dd/MM/yyyy.", Color.FromArgb(185, 28, 28), true);
                    return;
                }

                decimal baseImp, valRet;
                decimal.TryParse((txtManBase.Text ?? "0").Replace("$", "").Trim(), NumberStyles.Any, EcCulture, out baseImp);
                decimal.TryParse((txtManValor.Text ?? "0").Replace("$", "").Trim(), NumberStyles.Any, EcCulture, out valRet);

                decimal porc;
                decimal.TryParse(ddlManPorc.SelectedValue, NumberStyles.Any, CultureInfo.InvariantCulture, out porc);

                if (valRet <= 0 && baseImp > 0 && porc > 0)
                {
                    valRet = Math.Round(baseImp * (porc / 100m), 2);
                }

                int targetId = TargetOrdenId;
                if (targetId <= 0)
                {
                    MostrarMensajeRevisionComprobantes("El trámite actual (Venta #" + VentaId + ") no cuenta con una Orden de Devolución asociada en GTORDENESDEVOLUCIONES. Se requiere una Orden para registrar comprobantes.", Color.FromArgb(185, 28, 28), true);
                    return;
                }
                int usuarioId = ObtenerUsuarioActualId();

                var comp = new ArrastreComprobanteDto
                {
                    OrdenId = targetId,
                    RucEmisor = ruc,
                    RazonSocialEmisor = razon,
                    TipoComprobanteRetenido = "01",
                    NumeroAutorizacionFisica = aut,
                    NumeroAutorizacionSRI = aut,
                    FechaEmisionRetencion = fechaEmision,
                    FechaPagoEfectiva = fechaEmision,
                    PeriodoFiscalAnio = fechaEmision.Year,
                    PeriodoFiscalMes = fechaEmision.Month,
                    BaseImponible = baseImp,
                    PorcentajeRetencion = porc,
                    ValorRetenidoTotal = valRet,
                    EsElectronico = false,
                    TipoEmision = "F",
                    EstadoAuditoria = EstadoAprobacionComprobante.Pendiente,
                    EstadoConciliacion = EstadoConciliacionComprobante.PendienteRevision,
                    SecuencialRetencion = ret,
                    OrigenDato = "FISICO_MANUAL",
                    ExisteEnXml = false,
                    ExisteEnLevantamientoSri = false
                };

                if (!string.IsNullOrEmpty(ret) && ret.Contains("-"))
                {
                    var partes = ret.Split('-');
                    if (partes.Length == 3)
                    {
                        comp.EstablecimientoRetencion = partes[0].Trim();
                        comp.PuntoEmisionRetencion = partes[1].Trim();
                        comp.SecuencialRetencion = partes[2].Trim();
                    }
                }

                var repo = new ArrastreIvaRepository();
                repo.AgregarComprobante(targetId, comp, usuarioId);

                MostrarMensajeRevisionComprobantes("Comprobante físico agregado exitosamente a la auditoría.", Color.FromArgb(22, 101, 52), false);
                txtManRuc.Text = "";
                txtManRazon.Text = "";
                txtManRetencion.Text = "";
                txtManAutorizacion.Text = "";
                txtManFecha.Text = "";
                txtManBase.Text = "";
                txtManValor.Text = "";

                _periodosRecienAfectados41 = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    string.Format(CultureInfo.InvariantCulture, "{0:0000}-{1:00}", comp.PeriodoFiscalAnio, comp.PeriodoFiscalMes)
                };
                CargarComprobantes();
            }
            catch (Exception ex)
            {
                MostrarMensajeRevisionComprobantes(FormatearAlertaErrorComprobante41("el registro manual del comprobante", ex), Color.FromArgb(185, 28, 28), true);
            }
        }

        private int ObtenerUsuarioAsesorId()
        {
            int id;
            if (Session == null || !int.TryParse(Convert.ToString(Session["userId"]), out id) || id <= 0)
                throw new InvalidOperationException("La sesión expiró. Ingrese nuevamente para registrar la revisión.");
            return id;
        }

        protected void btnLimpiarRetenciones_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId;
                if (targetId <= 0)
                {
                    MostrarError("El trámite actual no cuenta con una Orden de Devolución válida.");
                    return;
                }

                int usuarioId = ObtenerUsuarioAsesorId();
                var repo = new ArrastreIvaRepository();
                int retirados = repo.LimpiarRetencionesPendientes(targetId, usuarioId);

                try
                {
                    string tempDir = Server.MapPath(string.Format("~/Documentos/OrdenesDevoluciones/{0}/TEMP_RETENCIONES", targetId));
                    if (!string.IsNullOrEmpty(tempDir) && System.IO.Directory.Exists(tempDir))
                    {
                        foreach (var f in System.IO.Directory.GetFiles(tempDir))
                        {
                            System.IO.File.Delete(f);
                        }
                    }
                }
                catch { }

                if (lblMensajeExcelSri != null) lblMensajeExcelSri.Text = string.Empty;
                if (lblMensajeCargaXml != null) lblMensajeCargaXml.Text = string.Empty;
                if (lblMensajeCargaPdf != null) lblMensajeCargaPdf.Text = string.Empty;

                if (hdnIdsSeleccionados41 != null) hdnIdsSeleccionados41.Value = string.Empty;
                if (Session != null) Session["Arrastre41_Seleccion_" + targetId] = new HashSet<int>();

                string msg = retirados > 0
                    ? string.Format("Limpieza completada: se retiraron {0} comprobante(s) pendiente(s) sin auditar de la carga activa. Los registros históricos aprobados o rechazados se conservan intactos.", retirados)
                    : "Sección de retenciones limpiada. No existían comprobantes pendientes sin auditar por retirar; los registros históricos se conservan intactos.";

                MostrarMensajeRevisionComprobantes(msg, Color.FromArgb(22, 101, 52), false);
                CargarComprobantes();
                ActualizarEstadoEtapas(targetId, AplicaCriterioContable);
            }
            catch (Exception ex)
            {
                MostrarMensajeRevisionComprobantes("Error al limpiar la sección de retenciones: " + ex.Message, Color.FromArgb(185, 28, 28), true);
            }
        }

        private void MostrarMensajeRevisionComprobantes(string mensaje, Color color, bool esErrorTop = false)
        {
            if (lblMensajeRevisionComprobantes != null)
            {
                lblMensajeRevisionComprobantes.Text = Server.HtmlEncode(mensaje);
                lblMensajeRevisionComprobantes.ForeColor = color;
            }
            if (lblMensajeRevisionTabla != null)
            {
                lblMensajeRevisionTabla.Text = Server.HtmlEncode(mensaje);
                lblMensajeRevisionTabla.ForeColor = color;
            }
            if (esErrorTop) MostrarError(mensaje);
            else MostrarExito(mensaje);
        }

        protected void rptComprobantesPorMes_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            // Reservado para extensibilidad de bloques mensuales unificados.
        }

        protected void rptComprobantesMes_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem) return;
            var comp = e.Item.DataItem as ArrastreComprobanteDto;
            if (comp == null) return;

            var chk = e.Item.FindControl("chkSeleccionarComprobante") as CheckBox;
            if (chk != null && _idsSeleccionadosRender41 != null && !comp.EsAprobado
                && !string.Equals(comp.EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase))
            {
                chk.Checked = _idsSeleccionadosRender41.Contains(comp.Id);
            }

            var txtJust = e.Item.FindControl("txtJustificacionComprobante") as TextBox;
            if (txtJust != null && string.IsNullOrWhiteSpace(txtJust.Text)
                && !comp.EsAprobado
                && !string.Equals(comp.EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(comp.ObservacionesAuditoria)
                && !comp.ObservacionesAuditoria.StartsWith("Doc.Modif.SRI:", StringComparison.OrdinalIgnoreCase))
            {
                txtJust.Text = comp.ObservacionesAuditoria;
            }
        }

        private List<int> RecolectarIdsSeleccionadosDesdeControles(out Dictionary<int, string> notasPorId)
        {
            notasPorId = new Dictionary<int, string>();
            var ids = new HashSet<int>();
            var idsRenderizados = new HashSet<int>();

            if (rptComprobantesPorMes != null)
            {
                foreach (RepeaterItem itemMes in rptComprobantesPorMes.Items)
                {
                    var rptMes = itemMes.FindControl("rptComprobantesMes") as Repeater;
                    if (rptMes == null) continue;
                    foreach (RepeaterItem fila in rptMes.Items)
                    {
                        var hdn = fila.FindControl("hdnComprobanteId") as HiddenField;
                        int compId;
                        if (hdn == null || !int.TryParse(hdn.Value, out compId) || compId <= 0) continue;

                        idsRenderizados.Add(compId);
                        var chk = fila.FindControl("chkSeleccionarComprobante") as CheckBox;
                        if (chk != null && chk.Checked) ids.Add(compId);

                        var txt = fila.FindControl("txtJustificacionComprobante") as TextBox;
                        if (txt != null && !string.IsNullOrWhiteSpace(txt.Text))
                            notasPorId[compId] = txt.Text.Trim();
                    }
                }
            }

            if (hdnIdsSeleccionados41 != null && !string.IsNullOrWhiteSpace(hdnIdsSeleccionados41.Value))
            {
                foreach (var p in hdnIdsSeleccionados41.Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int v;
                    if (int.TryParse(p.Trim(), out v) && v > 0 && !idsRenderizados.Contains(v)) ids.Add(v);
                }
            }

            return ids.ToList();
        }

        protected void btnAprobarTodo_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId;
                if (targetId <= 0)
                {
                    MostrarMensajeRevisionComprobantes("El trámite actual no cuenta con una Orden de Devolución válida.", Color.FromArgb(185, 28, 28));
                    return;
                }

                int usuarioId = ObtenerUsuarioAsesorId();
                var repo = new ArrastreIvaRepository();
                int yaAprobados, omitidos;
                List<string> motivos;
                var res = repo.AprobarTodoElegibles(targetId, usuarioId, out yaAprobados, out omitidos, out motivos);

                int errores = Math.Max(0, res.TotalSeleccionados - res.Aprobados - res.OmitidosPorDuplicado - res.OmitidosPorDiferencia - res.OmitidosOtros);
                int totalOmitidos = yaAprobados + omitidos + res.OmitidosPorDuplicado + res.OmitidosPorDiferencia + res.OmitidosOtros;
                string detalleMotivos = motivos != null && motivos.Count > 0
                    ? " Motivos de exclusión/error: " + string.Join(" | ", motivos.Take(4)) + (motivos.Count > 4 ? " (+" + (motivos.Count - 4) + " más)" : "")
                    : "";

                string msg = string.Format(
                    "APROBAR TODO completado: {0} aprobado(s) | {1} omitido(s) ({2} ya aprobados conservados, {3} no elegibles/sin respaldo/observados) | {4} error(es).{5}",
                    res.Aprobados,
                    totalOmitidos,
                    yaAprobados,
                    omitidos + res.OmitidosPorDuplicado + res.OmitidosPorDiferencia + res.OmitidosOtros,
                    errores,
                    detalleMotivos);

                Color color = res.Aprobados > 0
                    ? Color.FromArgb(22, 101, 52)
                    : (totalOmitidos > 0 ? Color.FromArgb(180, 83, 9) : Color.FromArgb(185, 28, 28));

                if (hdnIdsSeleccionados41 != null) hdnIdsSeleccionados41.Value = string.Empty;
                Session["Arrastre41_Seleccion_" + targetId] = new HashSet<int>();

                MostrarMensajeRevisionComprobantes(msg, color, false);
                _evaluarContraccionPorCierre41 = true;
                CargarComprobantes();
                ActualizarEstadoEtapas(targetId, AplicaCriterioContable);
            }
            catch (Exception ex)
            {
                MostrarMensajeRevisionComprobantes("Error en Aprobar Todo: " + ex.Message, Color.FromArgb(185, 28, 28));
            }
        }

        protected void btnGuardarIncompleto_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId;
                if (targetId <= 0)
                {
                    MostrarMensajeRevisionComprobantes("El trámite actual no cuenta con una Orden de Devolución válida.", Color.FromArgb(185, 28, 28));
                    return;
                }

                int usuarioId = ObtenerUsuarioActualId();
                Dictionary<int, string> notas;
                var idsSeleccionados = RecolectarIdsSeleccionadosDesdeControles(out notas);
                string mesesAbiertos = hdnMesesAbiertos41 != null ? (hdnMesesAbiertos41.Value ?? "") : "";

                var repo = new ArrastreIvaRepository();
                repo.GuardarAvanceIncompletoRetenciones(targetId, usuarioId, idsSeleccionados, notas, mesesAbiertos);
                Session["Arrastre41_Seleccion_" + targetId] = new HashSet<int>(idsSeleccionados);

                var compsActuales = repo.ObtenerComprobantes(targetId) ?? new List<ArrastreComprobanteDto>();
                int pendientesCount = compsActuales.Count(c => !c.EsAprobado && !string.Equals(c.EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase));

                string msg = string.Format(
                    "Avance guardado (incompleto): se conservaron {0} comprobante(s) cargado(s), {1} selección(es) y observaciones vigentes. Permanecen {2} comprobante(s) pendiente(s) sin aprobar para continuar luego.",
                    compsActuales.Count,
                    idsSeleccionados.Count,
                    pendientesCount);

                MostrarMensajeRevisionComprobantes(msg, Color.FromArgb(3, 105, 161), false);
                CargarComprobantes();
            }
            catch (Exception ex)
            {
                MostrarMensajeRevisionComprobantes("Error al guardar avance incompleto: " + ex.Message, Color.FromArgb(185, 28, 28));
            }
        }

        protected void rptComprobantesPorMes_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "AprobarSeleccionados", StringComparison.OrdinalIgnoreCase)) return;
            try
            {
                int usuarioId = ObtenerUsuarioAsesorId();
                string clavePeriodo = Convert.ToString(e.CommandArgument) ?? "";
                int anioMes = 0, mesMes = 0;
                var partesPeriodo = clavePeriodo.Split('-');
                if (partesPeriodo.Length == 2)
                {
                    int.TryParse(partesPeriodo[0], out anioMes);
                    int.TryParse(partesPeriodo[1], out mesMes);
                }

                var rptMes = e.Item.FindControl("rptComprobantesMes") as Repeater;
                var idsSeleccionados = new List<int>();
                if (rptMes != null)
                {
                    foreach (RepeaterItem fila in rptMes.Items)
                    {
                        var chk = fila.FindControl("chkSeleccionarComprobante") as CheckBox;
                        var hdn = fila.FindControl("hdnComprobanteId") as HiddenField;
                        int compId;
                        if (chk != null && chk.Checked && hdn != null && int.TryParse(hdn.Value, out compId) && compId > 0)
                        {
                            idsSeleccionados.Add(compId);
                        }
                    }
                }

                if (idsSeleccionados.Count == 0)
                {
                    MostrarMensajeRevisionComprobantes("Seleccione al menos un comprobante dentro del mes antes de ejecutar la aprobación masiva.", Color.FromArgb(185, 28, 28), true);
                    return;
                }

                var repo = new ArrastreIvaRepository();
                var res = repo.AprobarComprobantesMasivo(TargetOrdenId, idsSeleccionados, usuarioId, null, anioMes, mesMes);
                int excluidos = res.TotalSeleccionados - res.Aprobados;

                string detalle = res.Mensajes != null && res.Mensajes.Count > 0
                    ? " Detalle: " + string.Join(" | ", res.Mensajes.Take(5)) + (res.Mensajes.Count > 5 ? string.Format(" (+{0} más)", res.Mensajes.Count - 5) : "")
                    : "";

                if (res.Aprobados > 0 && excluidos == 0)
                {
                    string msgOk = string.Format("Aprobación masiva ({0}): {1} comprobante(s) aprobado(s) correctamente.", clavePeriodo, res.Aprobados);
                    MostrarMensajeRevisionComprobantes(msgOk, Color.FromArgb(22, 101, 52), false);
                }
                else if (res.Aprobados > 0)
                {
                    string msgParcial = string.Format("Aprobación masiva parcial ({0}): {1} aprobado(s) y {2} excluido(s)/con error de {3} seleccionado(s).{4}",
                        clavePeriodo, res.Aprobados, excluidos, res.TotalSeleccionados, detalle);
                    MostrarMensajeRevisionComprobantes(msgParcial, Color.FromArgb(180, 83, 9), true);
                }
                else
                {
                    string msgFail = string.Format("No se aprobó ningún comprobante en {0} ({1} excluido(s)).{2}",
                        clavePeriodo, excluidos, detalle);
                    MostrarMensajeRevisionComprobantes(msgFail, Color.FromArgb(185, 28, 28), true);
                }

                _evaluarContraccionPorCierre41 = true;
                CargarComprobantes();
                ActualizarEstadoEtapas(TargetOrdenId, AplicaCriterioContable);
            }
            catch (Exception ex)
            {
                MostrarMensajeRevisionComprobantes(ex.Message, Color.FromArgb(185, 28, 28), true);
            }
        }

        protected void rptComprobantes_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id) || id <= 0) return;
            try
            {
                int usuarioId = ObtenerUsuarioAsesorId();
                var motivoControl = e.Item.FindControl("txtJustificacionComprobante") as TextBox;
                string motivo = motivoControl != null ? motivoControl.Text.Trim() : "";
                var repo = new ArrastreIvaRepository();
                bool guardado;
                string msgAccion = "Revisión del comprobante registrada correctamente.";
                switch (e.CommandName)
                {
                    case "Aprobar":
                        guardado = repo.AprobarComprobante(TargetOrdenId, id, usuarioId, motivo);
                        msgAccion = string.Format("Comprobante #{0} APROBADO correctamente.", id);
                        break;
                    case "Rechazar":
                        guardado = repo.RechazarComprobante(TargetOrdenId, id, usuarioId, motivo);
                        msgAccion = string.Format("Comprobante #{0} RECHAZADO correctamente. Queda excluido de los cálculos que requieren aprobación formal.", id);
                        break;
                    case "Justificar":
                        guardado = repo.JustificarDiferenciaConciliacion(TargetOrdenId, id, usuarioId, motivo);
                        msgAccion = string.Format("Cotejo del comprobante #{0} justificado correctamente.", id);
                        break;
                    default: return;
                }
                if (!guardado) throw new InvalidOperationException("No se pudo guardar la revisión.");

                if (lblMensajeRevisionComprobantes != null)
                {
                    lblMensajeRevisionComprobantes.Text = Server.HtmlEncode(msgAccion);
                    lblMensajeRevisionComprobantes.ForeColor = Color.FromArgb(22, 101, 52);
                }
                if (lblMensajeRevisionTabla != null)
                {
                    lblMensajeRevisionTabla.Text = Server.HtmlEncode(msgAccion);
                    lblMensajeRevisionTabla.ForeColor = Color.FromArgb(22, 101, 52);
                }
                MostrarExito(msgAccion);
                _evaluarContraccionPorCierre41 = (e.CommandName == "Aprobar" || e.CommandName == "Rechazar");
                CargarComprobantes();
                ActualizarEstadoEtapas(TargetOrdenId, AplicaCriterioContable);
            }
            catch (Exception ex)
            {
                if (lblMensajeRevisionComprobantes != null)
                {
                    lblMensajeRevisionComprobantes.Text = Server.HtmlEncode(ex.Message);
                    lblMensajeRevisionComprobantes.ForeColor = Color.FromArgb(185, 28, 28);
                }
                if (lblMensajeRevisionTabla != null)
                {
                    lblMensajeRevisionTabla.Text = Server.HtmlEncode(ex.Message);
                    lblMensajeRevisionTabla.ForeColor = Color.FromArgb(185, 28, 28);
                }
                MostrarError(ex.Message);
            }
        }

        public static string ObtenerClaseBadgeConciliacion(object estadoObj)
        {
            string estado = Convert.ToString(estadoObj) ?? "";
            switch (estado.ToUpperInvariant())
            {
                case "CONCILIADO": return "aa-badge aa-badge-success";
                case "DIFERENCIA_VALOR": return "aa-badge aa-badge-error";
                case "POSIBLE_DUPLICADO": return "aa-badge aa-badge-error";
                case "NO_INCLUIDO_LISTADO": return "aa-badge aa-badge-warn";
                case "SIN_RESPALDO": return "aa-badge aa-badge-warn";
                case "PERIODO_POR_VERIFICAR": return "aa-badge aa-badge-info";
                default: return "aa-badge aa-badge-muted";
            }
        }

        public static string ObtenerClaseBadgeCaducidad(object estadoObj)
        {
            string estado = Convert.ToString(estadoObj) ?? "";
            switch (estado.ToUpperInvariant())
            {
                case "VIGENTE": return "aa-badge aa-badge-success";
                case "CADUCADO": return "aa-badge aa-badge-error";
                case "POR_VERIFICAR": return "aa-badge aa-badge-warn";
                default: return "aa-badge aa-badge-muted";
            }
        }

        public static string ObtenerClaseBadgeElegibilidad(object estadoObj)
        {
            string estado = Convert.ToString(estadoObj) ?? "";
            switch (estado.ToUpperInvariant())
            {
                case "ELEGIBLE": return "aa-badge aa-badge-success";
                case "EN_MADURACION": return "aa-badge aa-badge-warn";
                case "CADUCADO": return "aa-badge aa-badge-error";
                case "NO_ELEGIBLE": return "aa-badge aa-badge-error";
                case "PENDIENTE_VERIFICACION": return "aa-badge aa-badge-info";
                case "PENDIENTE_APROBACION": return "aa-badge aa-badge-muted";
                default: return "aa-badge aa-badge-muted";
            }
        }

        public static string ObtenerClaseBadgeAprobacion(object estadoObj)
        {
            string estado = Convert.ToString(estadoObj) ?? "";
            switch (estado.ToUpperInvariant())
            {
                case "APROBADO": return "aa-badge aa-badge-success";
                case "RECHAZADO": return "aa-badge aa-badge-error";
                default: return "aa-badge aa-badge-warn";
            }
        }

        #endregion

        #region Pestaña 3: Mayores y Formulario 104

        private void CargarMayores()
        {
            try
            {
                var repo = new ArrastreIvaRepository();
                var mayores = repo.ObtenerMayores(TargetOrdenId) ?? new List<ArrastreCuentaMayorDto>();

                // Determinación de obligatoriedad según estado activo del trámite
                bool obligadoConta = AplicaCriterioContable;

                // 1. Cuadro Resumen de los 5 Mayores Contables
                string[] rubros = {
                    TipoMayorContable.RetencionesIva,
                    TipoMayorContable.IvaVentas,
                    TipoMayorContable.IvaCompras,
                    TipoMayorContable.CreditoAdquisiciones,
                    TipoMayorContable.CreditoRetenciones
                };
                string[] nombres = {
                    "1. Retenciones en la Fuente de IVA (Activo)",
                    "2. IVA Ventas (Débito Fiscal)",
                    "3. IVA Compras (Crédito Adquisiciones)",
                    "4. Crédito Tributario Adquisiciones",
                    "5. Crédito Tributario Retenciones"
                };
                string[] reqs = {
                    obligadoConta ? "Requisito Formal SRI (NAC-0070/0016)" : "Conciliación Interna (No obligado a llevar contabilidad)",
                    "Conciliación Contable Interna",
                    "Conciliación Contable Interna",
                    "Conciliación Contable Interna",
                    obligadoConta ? "Requisito Formal SRI (Si refleja saldo)" : "Conciliación Interna (No obligado a llevar contabilidad)"
                };

                var resumen5 = new List<object>();
                for (int i = 0; i < 5; i++)
                {
                    string tipo = rubros[i];
                    var itemsTipo = mayores.Where(m => m.TipoMayor == tipo).ToList();
                    bool estaCargado = itemsTipo.Count > 0;
                    var cuentasDistintas = itemsTipo
                        .Select(m => ((m.CodigoCuenta ?? "") + " - " + (m.NombreCuenta ?? "")).Trim(' ', '-'))
                        .Where(s => !string.IsNullOrEmpty(s))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    var periodosDistintos = itemsTipo
                        .Select(m => m.Anio * 100 + m.Mes)
                        .Distinct()
                        .Count();
                    var archivosDistintos = itemsTipo
                        .SelectMany(m => (m.ArchivoOrigen ?? "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
                        .Select(a => a.Trim())
                        .Where(a => !string.IsNullOrEmpty(a))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();

                    string cta = estaCargado ? string.Join("; ", cuentasDistintas) : "No asignada";
                    string pers = estaCargado ? (periodosDistintos + " período(s)") : "Sin datos";
                    decimal totDeb = itemsTipo.Sum(m => m.Debitos);
                    decimal totCred = itemsTipo.Sum(m => m.Creditos);
                    decimal saldoFin = estaCargado
                        ? itemsTipo
                            .GroupBy(m => (m.CodigoCuenta ?? "S/C").Trim().ToUpperInvariant())
                            .Sum(g => g.OrderBy(x => x.Anio * 100 + x.Mes).Last().SaldoFinal)
                        : 0m;
                    string arch = archivosDistintos.Count > 0 ? string.Join(" | ", archivosDistintos) : "Pendiente de carga";
                    bool esRequisitoObligatorio = obligadoConta && (i == 0 || i == 4);

                    resumen5.Add(new
                    {
                        RubroNombre = nombres[i],
                        TipoRequisito = reqs[i],
                        CuentaIdentificada = cta,
                        PeriodosDetectados = pers,
                        TotalDebitos = totDeb,
                        TotalCreditos = totCred,
                        SaldoFinal = saldoFin,
                        ArchivoOrigen = arch,
                        EstaCargado = estaCargado,
                        EsRequisitoObligatorio = esRequisitoObligatorio
                    });
                }

                if (rptResumen5Mayores != null)
                {
                    rptResumen5Mayores.DataSource = resumen5;
                    rptResumen5Mayores.DataBind();
                }

                // 2. Detalle de Movimientos y Cuentas Cargadas
                if (mayores.Count > 0)
                {
                    if (pnlSinMayores != null) pnlSinMayores.Visible = false;
                    if (rptMayoresCargados != null)
                    {
                        rptMayoresCargados.Visible = true;
                        rptMayoresCargados.DataSource = mayores;
                        rptMayoresCargados.DataBind();
                    }
                }
                else
                {
                    if (pnlSinMayores != null) pnlSinMayores.Visible = true;
                    if (rptMayoresCargados != null)
                    {
                        rptMayoresCargados.Visible = false;
                    }
                }

                // 2b. Desglose mensual de Mayores Contables incorporados
                if (pnlDetalleMayoresMensuales != null && litDetalleMayoresMensuales != null)
                {
                    if (mayores.Count > 0)
                    {
                        var bloques = ConstruirBloquesMesesMayores(
                            ObtenerPeriodosFiscalesVentaActual(),
                            mayores.Select(m => Tuple.Create(m.Anio, m.Mes)));
                        var sbMensual = new StringBuilder();
                        foreach (var b in bloques)
                        {
                            var filasMes = mayores
                                .Where(m => m.Anio == b.Anio && m.Mes == b.Mes)
                                .OrderBy(m => m.TipoMayor)
                                .ThenBy(m => m.CodigoCuenta)
                                .ToList();
                            string rangoMes = ClasificarRangoPeriodo(b.Anio, b.Mes);

                            sbMensual.Append("<details class='aa-mayor-mes-bloque' open='open'>");
                            sbMensual.AppendFormat(
                                "<summary style='padding:8px 12px; background:#f8fafc; cursor:pointer; font-weight:700; font-size:0.82rem; color:#0f172a; display:flex; align-items:center; justify-content:space-between; border-bottom:1px solid #e2e8f0;'>" +
                                "<span><i class='fa fa-calendar-o'></i> {0} &nbsp;{1}</span>" +
                                "<span style='font-size:0.75rem; font-weight:600; color:#475569;'>{2} cuenta(s)</span></summary>",
                                HttpUtility.HtmlEncode(b.NombreMes),
                                ObtenerEtiquetaRangoBadge(rangoMes),
                                filasMes.Count);
                            AppendEncabezadoTablaMayorMensual(sbMensual);
                            if (filasMes.Count == 0)
                            {
                                sbMensual.Append("<tr><td colspan='9' style='padding:8px 10px; text-align:center; color:#64748b; font-size:0.76rem;'>Sin cuentas contables incorporadas para este período.</td></tr>");
                            }
                            else
                            {
                                for (int idx = 0; idx < filasMes.Count; idx++)
                                {
                                    var m = filasMes[idx];
                                    sbMensual.Append("<tr>");
                                    sbMensual.AppendFormat("<td style='padding:6px 8px;'>{0}</td>", idx + 1);
                                    sbMensual.AppendFormat("<td style='padding:6px 8px;'><strong>{0}</strong><br/><span style='color:#64748b; font-size:0.75rem;'>{1}</span></td>",
                                        HttpUtility.HtmlEncode(m.CodigoCuenta),
                                        HttpUtility.HtmlEncode(m.NombreCuenta));
                                    sbMensual.AppendFormat("<td style='padding:6px 8px;'>{0}</td>",
                                        HttpUtility.HtmlEncode(ArrastreIvaExtractorService.ObtenerNombreRubro(m.TipoMayor)));
                                    string obsMayor = !string.IsNullOrWhiteSpace(m.Observaciones)
                                        ? string.Format("<br/><small style='color:#475569;'>{0}</small>", HttpUtility.HtmlEncode(m.Observaciones))
                                        : "";
                                    sbMensual.AppendFormat("<td style='padding:6px 8px;'><span style='background:#dcfce7; color:#15803d; padding:2px 8px; border-radius:12px; font-size:0.72rem; font-weight:600;'>Incorporado</span><br/><small style='color:#64748b;'>{0}</small>{1}</td>",
                                        HttpUtility.HtmlEncode(m.ArchivoOrigen), obsMayor);
                                    sbMensual.AppendFormat("<td style='padding:6px 8px; text-align:center;'>1<br/><span style='color:#64748b; font-size:0.72rem;'>{0:D2}/{1}</span></td>",
                                        m.Mes, m.Anio);
                                    sbMensual.AppendFormat("<td style='padding:6px 8px; text-align:right;'>${0:N2}</td>", m.Debitos);
                                    sbMensual.AppendFormat("<td style='padding:6px 8px; text-align:right;'>${0:N2}</td>", m.Creditos);
                                    sbMensual.AppendFormat("<td style='padding:6px 8px; text-align:right; font-weight:600;'>${0:N2}</td>", m.SaldoFinal);
                                    sbMensual.AppendFormat("<td style='padding:6px 8px; text-align:center;'>{0}</td>", ObtenerEtiquetaRangoBadge(rangoMes));
                                    sbMensual.Append("</tr>");
                                }
                            }
                            sbMensual.Append("</tbody></table></div></details>");
                        }
                        litDetalleMayoresMensuales.Text = sbMensual.ToString();
                        pnlDetalleMayoresMensuales.Visible = true;
                    }
                    else
                    {
                        litDetalleMayoresMensuales.Text = "";
                        pnlDetalleMayoresMensuales.Visible = false;
                    }
                }

                // 3. Movimientos Contables Históricos Fuera de Rango (Antecedentes)
                if (pnlHistorialMayoresFueraRango != null && litMayoresFueraRango != null)
                {
                    var fueraRango = mayores.Where(m => !EsPeriodoEnRango(m.Anio, m.Mes)).OrderBy(m => m.Anio).ThenBy(m => m.Mes).ToList();
                    if (fueraRango.Count > 0)
                    {
                        pnlHistorialMayoresFueraRango.Visible = true;
                        var sbH = new StringBuilder();
                        sbH.Append("<table class='aa-excel-table' style='width:100%; font-size:0.78rem;'>");
                        sbH.Append("<thead><tr style='background:#fef3c7; color:#92400e; text-align:left;'>");
                        sbH.Append("<th style='padding:4px 8px;'>Período</th>");
                        sbH.Append("<th style='padding:4px 8px;'>Rubro Asignado</th>");
                        sbH.Append("<th style='padding:4px 8px;'>Cuenta Contable</th>");
                        sbH.Append("<th style='padding:4px 8px; text-align:right;'>Débitos</th>");
                        sbH.Append("<th style='padding:4px 8px; text-align:right;'>Créditos</th>");
                        sbH.Append("<th style='padding:4px 8px; text-align:right;'>Saldo Final</th>");
                        sbH.Append("<th style='padding:4px 8px;'>Archivo Origen</th>");
                        sbH.Append("</tr></thead><tbody>");
                        foreach (var f in fueraRango)
                        {
                            sbH.Append("<tr>");
                            sbH.AppendFormat("<td style='padding:4px 8px; font-weight:600;'>{0:D2}/{1}</td>", f.Mes, f.Anio);
                            sbH.AppendFormat("<td style='padding:4px 8px;'>{0}</td>", HttpUtility.HtmlEncode(ArrastreIvaExtractorService.ObtenerNombreRubro(f.TipoMayor)));
                            sbH.AppendFormat("<td style='padding:4px 8px;'>{0} - {1}</td>", HttpUtility.HtmlEncode(f.CodigoCuenta), HttpUtility.HtmlEncode(f.NombreCuenta));
                            sbH.AppendFormat("<td style='padding:4px 8px; text-align:right;'>${0:N2}</td>", f.Debitos);
                            sbH.AppendFormat("<td style='padding:4px 8px; text-align:right;'>${0:N2}</td>", f.Creditos);
                            sbH.AppendFormat("<td style='padding:4px 8px; text-align:right; font-weight:600;'>${0:N2}</td>", f.SaldoFinal);
                            sbH.AppendFormat("<td style='padding:4px 8px; color:#64748b; font-size:0.72rem;'>{0}</td>", HttpUtility.HtmlEncode(f.ArchivoOrigen));
                            sbH.Append("</tr>");
                        }
                        sbH.Append("</tbody></table>");
                        litMayoresFueraRango.Text = sbH.ToString();
                    }
                    else
                    {
                        pnlHistorialMayoresFueraRango.Visible = false;
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarError("Error al cargar mayores contables: " + ex.Message);
            }
        }

        protected void btnCargarForm104_Click(object sender, EventArgs e)
        {
            if (fuFormulario104 == null || !fuFormulario104.HasFile)
            {
                lblMensajeForm104.Text = "Seleccione uno o varios archivos de declaración Formulario 104 (PDF oficial del SRI, XML oficial o libro Excel).";
                lblMensajeForm104.ForeColor = Color.FromArgb(185, 28, 28);
                return;
            }

            try
            {
                var extractor = new ArrastreIvaExtractorService();
                int usuarioId = ObtenerUsuarioActualId();
                int targetId = TargetOrdenId;

                var auditoriaArchivos = new List<DetalleArchivoCarga104>();
                var periodosCandidatos = new List<ArrastrePeriodoDto>();
                var listaExtraida = new List<ArrastrePeriodoDto>();
                var archivosProcesados = new List<string>();
                var originales104 = new List<KeyValuePair<string, byte[]>>();
                var erroresArchivos = new List<string>();
                var advertenciasArchivos = new List<string>();

                string rucCliente = (lblClienteIdentificacion.Text ?? "").Trim();

                var postedFiles = fuFormulario104.PostedFiles;
                long totalBytes = 0;

                // Validación de límites de carga: total de bytes por petición
                if (postedFiles != null && postedFiles.Count > 0)
                {
                    foreach (HttpPostedFile postFile in postedFiles)
                    {
                        if (postFile != null) totalBytes += postFile.ContentLength;
                    }
                }
                else if (fuFormulario104.PostedFile != null)
                {
                    totalBytes = fuFormulario104.PostedFile.ContentLength;
                }

                if (totalBytes > 10 * 1024 * 1024)
                {
                    lblMensajeForm104.Text = string.Format("El lote seleccionado excede el límite máximo de 10 MB ({0:F2} MB). Por favor cargue los archivos en bloques menores (ej. 12 meses por carga).", totalBytes / (1024.0 * 1024.0));
                    lblMensajeForm104.ForeColor = Color.FromArgb(185, 28, 28);
                    return;
                }

                // Extracción individual archivo por archivo sin ignorar ninguno silenciosamente
                if (postedFiles != null && postedFiles.Count > 0)
                {
                    foreach (HttpPostedFile postFile in postedFiles)
                    {
                        if (postFile == null) continue;
                        string curFileName = Path.GetFileName(postFile.FileName);
                        long fileSize = postFile.ContentLength;

                        if (fileSize == 0)
                        {
                            auditoriaArchivos.Add(new DetalleArchivoCarga104
                            {
                                NombreArchivo = curFileName,
                                TamanoBytes = 0,
                                Estado = "ARCHIVO_DANADO",
                                Mensaje = "El archivo se encuentra vacío (0 bytes)."
                            });
                            erroresArchivos.Add(string.Format("'{0}': Archivo vacío (0 bytes).", curFileName));
                            continue;
                        }

                        string ext = Path.GetExtension(curFileName).ToLowerInvariant();
                        if (ext != ".pdf" && ext != ".xml" && ext != ".xlsx" && ext != ".xlsm" && ext != ".xls")
                        {
                            auditoriaArchivos.Add(new DetalleArchivoCarga104
                            {
                                NombreArchivo = curFileName,
                                TamanoBytes = fileSize,
                                Estado = "FORMATO_INVALIDO",
                                Mensaje = "Formato no compatible. Solo se admiten archivos PDF oficial SRI, XML oficial o Excel (.xlsx)."
                            });
                            erroresArchivos.Add(string.Format("'{0}': Formato no compatible.", curFileName));
                            continue;
                        }

                        try
                        {
                            byte[] contenidoOriginal;
                            if (postFile.InputStream.CanSeek) postFile.InputStream.Position = 0;
                            using (var memoria = new MemoryStream())
                            {
                                postFile.InputStream.CopyTo(memoria);
                                contenidoOriginal = memoria.ToArray();
                            }
                            List<ArrastrePeriodoDto> extr;
                            using (var memoria = new MemoryStream(contenidoOriginal))
                                extr = extractor.ExtraerFormularios104(memoria, curFileName, targetId, usuarioId);
                            if (extr != null && extr.Count > 0)
                            {
                                int candidatosAntes = periodosCandidatos.Count;
                                foreach (var p in extr)
                                {
                                    p.ArchivoOrigen = curFileName;

                                    // Validación individual de RUC
                                    if (!string.IsNullOrEmpty(p.RucContribuyente) && !string.IsNullOrEmpty(rucCliente) && rucCliente != "No especificado")
                                    {
                                        if (!p.RucContribuyente.StartsWith(rucCliente, StringComparison.OrdinalIgnoreCase) &&
                                            !rucCliente.StartsWith(p.RucContribuyente, StringComparison.OrdinalIgnoreCase))
                                        {
                                            auditoriaArchivos.Add(new DetalleArchivoCarga104
                                            {
                                                NombreArchivo = curFileName,
                                                TamanoBytes = fileSize,
                                                Estado = "RUC_NO_COINCIDE",
                                                PeriodoFiscal = p.NombrePeriodo,
                                                TipoDeclaracion = p.TipoDeclaracion,
                                                NumeroFormulario = p.NumeroFormularioSRI,
                                                Mensaje = string.Format("RUC del documento ({0}) no coincide con el cliente ({1}).", p.RucContribuyente, rucCliente)
                                            });
                                            erroresArchivos.Add(string.Format("'{0}': RUC {1} no coincide con el cliente {2}.", curFileName, p.RucContribuyente, rucCliente));
                                            continue;
                                        }
                                    }

                                    // Validación de período fiscal identificable (mensual o semestral)
                                    if (!p.TienePeriodoIdentificable)
                                    {
                                        string detalleCausa = p.EsPeriodicidadSemestral
                                            ? "Declaración semestral sin ejercicio fiscal o semestre identificable en los metadatos del documento."
                                            : "No se pudo identificar el ejercicio fiscal y mes declarado en los metadatos del documento.";
                                        auditoriaArchivos.Add(new DetalleArchivoCarga104
                                        {
                                            NombreArchivo = curFileName,
                                            TamanoBytes = fileSize,
                                            Estado = "PERIODO_NO_IDENTIFICABLE",
                                            PeriodoFiscal = p.NombrePeriodo,
                                            Periodicidad = p.Periodicidad,
                                            TipoDeclaracion = p.TipoDeclaracion,
                                            NumeroFormulario = p.NumeroFormularioSRI,
                                            Mensaje = detalleCausa
                                        });
                                        erroresArchivos.Add(string.Format("'{0}': {1}", curFileName, detalleCausa));
                                        continue;
                                    }

                                    periodosCandidatos.Add(p);
                                }
                                if (periodosCandidatos.Count - candidatosAntes == extr.Count)
                                    originales104.Add(new KeyValuePair<string, byte[]>(curFileName, contenidoOriginal));
                                archivosProcesados.Add(curFileName);
                            }
                            else
                            {
                                auditoriaArchivos.Add(new DetalleArchivoCarga104
                                {
                                    NombreArchivo = curFileName,
                                    TamanoBytes = fileSize,
                                    Estado = "PERIODO_NO_IDENTIFICABLE",
                                    Mensaje = "No se pudieron extraer casillas ni período válido de Formulario 104."
                                });
                                erroresArchivos.Add(string.Format("'{0}': no se pudieron extraer casillas válidas de Formulario 104.", curFileName));
                            }
                        }
                        catch (Exception exArc)
                        {
                            auditoriaArchivos.Add(new DetalleArchivoCarga104
                            {
                                NombreArchivo = curFileName,
                                TamanoBytes = fileSize,
                                Estado = "ARCHIVO_DANADO",
                                Mensaje = "Archivo dañado o error de lectura: " + exArc.Message
                            });
                            erroresArchivos.Add(string.Format("'{0}': {1}", curFileName, exArc.Message));
                        }
                    }
                }

                // Detección y diferenciación de Duplicados Idénticos vs Declaraciones Sustitutivas vs Conflictos
                // Agrupar por periodicidad + cobertura para no mezclar Ene/Jul mensual con S1/S2 semestral
                var gruposPorPeriodo = periodosCandidatos.GroupBy(p => new
                {
                    p.Anio,
                    p.EsPeriodicidadSemestral,
                    Sem = p.EsPeriodicidadSemestral ? p.Semestre : 0,
                    Mes = p.EsPeriodicidadSemestral ? 0 : p.Mes
                }).ToList();
                foreach (var g in gruposPorPeriodo)
                {
                    var grupo = g.ToList();
                    if (grupo.Count == 1)
                    {
                        var pUnico = grupo[0];
                        listaExtraida.Add(pUnico);
                        auditoriaArchivos.Add(new DetalleArchivoCarga104
                        {
                            NombreArchivo = pUnico.ArchivoOrigen,
                            Estado = "PROCESADO",
                            PeriodoFiscal = pUnico.NombrePeriodo,
                            Periodicidad = pUnico.Periodicidad,
                            TipoDeclaracion = pUnico.TipoDeclaracion,
                            NumeroFormulario = pUnico.NumeroFormularioSRI,
                            Mensaje = pUnico.EsPeriodicidadSemestral
                                ? string.Format("Declaración semestral procesada correctamente (cobertura: {0}).", pUnico.Semestre == 2 ? "julio–diciembre " + pUnico.Anio : "enero–junio " + pUnico.Anio)
                                : "Declaración mensual procesada correctamente.",
                            EsValidoParaIncorporar = true
                        });
                    }
                    else
                    {
                        var p0 = grupo[0];
                        bool sonIdenticas = grupo.Skip(1).All(px =>
                            px.Dec411 == p0.Dec411 && px.Dec499 == p0.Dec499 && px.Dec564 == p0.Dec564 &&
                            px.Dec609 == p0.Dec609 && px.Dec617 == p0.Dec617 &&
                            string.Equals(px.TipoDeclaracion, p0.TipoDeclaracion, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(px.NumeroFormularioSRI, p0.NumeroFormularioSRI, StringComparison.OrdinalIgnoreCase));

                        if (sonIdenticas)
                        {
                            listaExtraida.Add(p0);
                            auditoriaArchivos.Add(new DetalleArchivoCarga104
                            {
                                NombreArchivo = p0.ArchivoOrigen,
                                Estado = "PROCESADO",
                                PeriodoFiscal = p0.NombrePeriodo,
                                Periodicidad = p0.Periodicidad,
                                TipoDeclaracion = p0.TipoDeclaracion,
                                NumeroFormulario = p0.NumeroFormularioSRI,
                                Mensaje = p0.EsPeriodicidadSemestral
                                    ? string.Format("Declaración semestral procesada correctamente (cobertura: {0}).", p0.Semestre == 2 ? "julio–diciembre " + p0.Anio : "enero–junio " + p0.Anio)
                                    : "Declaración mensual procesada correctamente.",
                                EsValidoParaIncorporar = true
                            });

                            foreach (var pDup in grupo.Skip(1))
                            {
                                auditoriaArchivos.Add(new DetalleArchivoCarga104
                                {
                                    NombreArchivo = pDup.ArchivoOrigen,
                                    Estado = "DUPLICADO_IDENTICO",
                                    PeriodoFiscal = pDup.NombrePeriodo,
                                    Periodicidad = pDup.Periodicidad,
                                    TipoDeclaracion = pDup.TipoDeclaracion,
                                    NumeroFormulario = pDup.NumeroFormularioSRI,
                                    Mensaje = string.Format("Archivo idéntico al ya analizado '{0}' para {1}. Copia redundante descartada sin conflicto.", p0.ArchivoOrigen, p0.NombrePeriodo),
                                    EsValidoParaIncorporar = false
                                });
                                advertenciasArchivos.Add(string.Format("'{0}': Archivo idéntico a '{1}' ({2}). Copia redundante descartada.", pDup.ArchivoOrigen, p0.ArchivoOrigen, p0.NombrePeriodo));
                            }
                        }
                        else
                        {
                            var sustitutiva = grupo.FirstOrDefault(x => string.Equals(x.TipoDeclaracion, "SUSTITUTIVA", StringComparison.OrdinalIgnoreCase));
                            var original = grupo.FirstOrDefault(x => string.Equals(x.TipoDeclaracion, "ORIGINAL", StringComparison.OrdinalIgnoreCase));

                            if (sustitutiva != null && original != null && grupo.Count == 2)
                            {
                                sustitutiva.ObservacionesAuditoria = string.Format("[SUSTITUTIVA VIGENTE] Sustituye a Formulario {0} ({1}). Archivo: {2}",
                                    original.NumeroFormularioSRI ?? "S/N", original.ArchivoOrigen, sustitutiva.ArchivoOrigen);

                                listaExtraida.Add(sustitutiva);
                                auditoriaArchivos.Add(new DetalleArchivoCarga104
                                {
                                    NombreArchivo = sustitutiva.ArchivoOrigen,
                                    Estado = "SUSTITUTIVA_VIGENTE",
                                    PeriodoFiscal = sustitutiva.NombrePeriodo,
                                    Periodicidad = sustitutiva.Periodicidad,
                                    TipoDeclaracion = "SUSTITUTIVA",
                                    NumeroFormulario = sustitutiva.NumeroFormularioSRI,
                                    Mensaje = string.Format("Declaración Sustitutiva oficial vigente (reemplaza legalmente a Original de '{0}' con trazabilidad).", original.ArchivoOrigen),
                                    EsValidoParaIncorporar = true
                                });
                                auditoriaArchivos.Add(new DetalleArchivoCarga104
                                {
                                    NombreArchivo = original.ArchivoOrigen,
                                    Estado = "HISTORICO_SUSTITUIDO",
                                    PeriodoFiscal = original.NombrePeriodo,
                                    Periodicidad = original.Periodicidad,
                                    TipoDeclaracion = "ORIGINAL",
                                    NumeroFormulario = original.NumeroFormularioSRI,
                                    Mensaje = string.Format("Declaración Original histórica reemplazada legalmente por versión sustitutiva '{0}'.", sustitutiva.ArchivoOrigen),
                                    EsValidoParaIncorporar = false
                                });
                                advertenciasArchivos.Add(string.Format("Sustitutiva para {0}: Se detectó versión Original ('{1}') y Sustitutiva ('{2}'). Se aplicará la versión sustitutiva oficial como vigente con trazabilidad histórica.", p0.NombrePeriodo, original.ArchivoOrigen, sustitutiva.ArchivoOrigen));
                            }
                            else
                            {
                                foreach (var pConf in grupo)
                                {
                                    pConf.EsDuplicadoConflicto = true;
                                    auditoriaArchivos.Add(new DetalleArchivoCarga104
                                    {
                                        NombreArchivo = pConf.ArchivoOrigen,
                                        Estado = "CONFLICTO_NO_RESUELTO",
                                        PeriodoFiscal = pConf.NombrePeriodo,
                                        Periodicidad = pConf.Periodicidad,
                                        TipoDeclaracion = pConf.TipoDeclaracion,
                                        NumeroFormulario = pConf.NumeroFormularioSRI,
                                        Mensaje = string.Format("Conflicto: Existen declaraciones distintas para {0} sin que una sustituya formalmente a la otra. Requiere selección del archivo vigente.", pConf.NombrePeriodo),
                                        EsValidoParaIncorporar = false
                                    });
                                }
                                listaExtraida.Add(p0);
                                erroresArchivos.Add(string.Format("Conflicto en {0}: Dos o más declaraciones distintas sin enlace formal de sustitución. Incorpore únicamente el archivo oficial vigente.", p0.NombrePeriodo));
                            }
                        }
                    }
                }

                if (listaExtraida.Count == 0 && auditoriaArchivos.Count > 0)
                {
                    lblMensajeForm104.Text = "No se pudieron extraer declaraciones válidas de los archivos seleccionados. " +
                        (erroresArchivos.Count > 0 ? string.Join(" ", erroresArchivos) : "Asegúrese de subir el PDF oficial del SRI, XML oficial o la plantilla Excel de Formulario 104.");
                    lblMensajeForm104.ForeColor = Color.FromArgb(185, 28, 28);
                    pnlVistaPreviaDeclaracion.Visible = false;
                    CargarHojaIngreso();
                    return;
                }

                // Cotejar lote contra declaraciones ya vigentes en BD para trazabilidad de duplicados, sustitutivas y conflictos
                var periodosBd = new ArrastreIvaRepository().ObtenerPeriodos(targetId) ?? new List<ArrastrePeriodoDto>();
                foreach (var itemEx in listaExtraida)
                {
                    if (itemEx.EsDuplicadoConflicto) continue;
                    var enBd = periodosBd.FirstOrDefault(b => b.EsMismoPeriodoDeclaracion(itemEx));
                    if (enBd == null) continue;

                    var audItem = auditoriaArchivos.FirstOrDefault(a =>
                        string.Equals(a.NombreArchivo, itemEx.ArchivoOrigen, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(a.PeriodoFiscal, itemEx.NombrePeriodo, StringComparison.OrdinalIgnoreCase));

                    if (ArrastreIvaRepository.Declaraciones104SonIdenticas(enBd, itemEx))
                    {
                        if (audItem != null)
                        {
                            audItem.Estado = "DUPLICADO_IDENTICO";
                            audItem.Mensaje = string.Format("Declaración idéntica a la ya vigente en matriz ('{0}'). No se duplicará ni alterará el registro.", enBd.ArchivoOrigen ?? "BD");
                            audItem.EsValidoParaIncorporar = false;
                        }
                        advertenciasArchivos.Add(string.Format("{0}: Declaración idéntica a la ya incorporada en matriz ({1}); se omitirá sin duplicar.", itemEx.NombrePeriodo, enBd.ArchivoOrigen ?? "BD"));
                    }
                    else
                    {
                        string tipoBd = (enBd.TipoDeclaracion ?? "ORIGINAL").Trim().ToUpperInvariant();
                        string tipoEx = (itemEx.TipoDeclaracion ?? "ORIGINAL").Trim().ToUpperInvariant();
                        if (tipoEx == "SUSTITUTIVA" && tipoBd == "ORIGINAL")
                        {
                            itemEx.NumeroFormularioSustituye = !string.IsNullOrWhiteSpace(itemEx.NumeroFormularioSustituye)
                                ? itemEx.NumeroFormularioSustituye
                                : enBd.NumeroFormularioSRI;
                            if (audItem != null)
                            {
                                audItem.Estado = "SUSTITUTIVA_VIGENTE";
                                audItem.Mensaje = string.Format("Sustitutiva oficial reemplazará como vigente a Original Form. {0} ('{1}') conservando historial.", enBd.NumeroFormularioSRI ?? "S/N", enBd.ArchivoOrigen ?? "BD");
                                audItem.EsValidoParaIncorporar = true;
                            }
                            advertenciasArchivos.Add(string.Format("Sustitutiva para {0}: Reemplazará a la Original ya cargada ('{1}') preservando su trazabilidad histórica.", itemEx.NombrePeriodo, enBd.ArchivoOrigen ?? "BD"));
                        }
                        else
                        {
                            itemEx.EsDuplicadoConflicto = true;
                            if (audItem != null)
                            {
                                audItem.Estado = "CONFLICTO_NO_RESUELTO";
                                audItem.Mensaje = string.Format("Conflicto: Ya existe {0} (Form. {1}, '{2}', 609=${3:N2}) con valores diferentes al archivo '{4}'. No se sobrescribirá silenciosamente.",
                                    tipoBd, enBd.NumeroFormularioSRI ?? "S/N", enBd.ArchivoOrigen ?? "BD", enBd.Dec609, itemEx.ArchivoOrigen ?? "");
                                audItem.EsValidoParaIncorporar = false;
                            }
                            erroresArchivos.Add(string.Format("Conflicto en {0}: Difiere de la declaración ya incorporada ('{1}') sin ser sustitutiva oficial de original.", itemEx.NombrePeriodo, enBd.ArchivoOrigen ?? "BD"));
                        }
                    }
                }

                // Ordenar cronológicamente y asignar secuencia (respetando cobertura real)
                listaExtraida = listaExtraida
                    .OrderBy(p => p.Anio)
                    .ThenBy(p => p.MesInicioCobertura)
                    .ThenBy(p => p.EsPeriodicidadSemestral ? 1 : 0)
                    .ToList();
                for (int i = 0; i < listaExtraida.Count; i++)
                {
                    listaExtraida[i].NumeroPeriodoSecuencia = i + 1;
                }

                // Guardar temporalmente en sesión, ViewState y HiddenField para resiliencia total
                Session["Arrastre104_Pendiente_" + targetId] = listaExtraida;
                Session["Arrastre104_Originales_" + targetId] = originales104
                    .Where(a => listaExtraida.Any(p => p.ArchivoOrigen == a.Key)).ToList();
                Session["Arrastre104_Pendiente"] = listaExtraida;
                ViewState["Arrastre104_Pendiente"] = listaExtraida;
                if (hfDeclaracionPendienteJson != null)
                {
                    try
                    {
                        var jsSerializer = new System.Web.Script.Serialization.JavaScriptSerializer();
                        hfDeclaracionPendienteJson.Value = jsSerializer.Serialize(listaExtraida);
                    }
                    catch { }
                }

                // Mostrar vista previa con validación exhaustiva y auditoría individual
                string resumenArchivos = archivosProcesados.Count == 1 
                    ? archivosProcesados[0] 
                    : string.Format("{0} archivos ({1})", archivosProcesados.Count, string.Join(", ", archivosProcesados));

                MostrarVistaPreviaDeclaracion(listaExtraida, resumenArchivos, archivosProcesados, advertenciasArchivos, erroresArchivos, auditoriaArchivos);
            }
            catch (Exception ex)
            {
                MostrarError("Error al procesar el Formulario 104: " + ex.Message);
            }
        }

        private void MostrarVistaPreviaDeclaracion(List<ArrastrePeriodoDto> listaExtraida, string fileName, List<string> archivosProcesados = null, List<string> advertencias = null, List<string> errores = null, List<DetalleArchivoCarga104> auditoriaArchivos = null)
        {
            var p = listaExtraida.First();
            pnlVistaPreviaDeclaracion.Visible = true;
            if (pnlSinDeclaraciones104 != null) pnlSinDeclaraciones104.Visible = false;
            if (tblIngresoDeclaraciones != null) tblIngresoDeclaraciones.Visible = true;

            int cantArchivos = archivosProcesados != null && archivosProcesados.Count > 0 ? archivosProcesados.Count : 1;
            lblPrevTitulo.Text = cantArchivos > 1
                ? string.Format("Vista Previa y Validación: {0} archivos procesados ({1} período(s) detectado(s))", cantArchivos, listaExtraida.Count)
                : string.Format("Vista Previa y Validación: {0} ({1} período(s) detectado(s))", fileName, listaExtraida.Count);

            lblPrevRuc.Text = !string.IsNullOrEmpty(p.RucContribuyente) ? p.RucContribuyente : "No detectado en archivo";
            lblPrevRazon.Text = !string.IsNullOrEmpty(p.RazonSocialContribuyente) ? p.RazonSocialContribuyente : "No detectada en archivo";

            if (listaExtraida.Count > 1)
            {
                var primerP = listaExtraida.First();
                var ultimoP = listaExtraida.Last();
                int cantMensuales = listaExtraida.Count(x => !x.EsPeriodicidadSemestral);
                int cantSemestrales = listaExtraida.Count(x => x.EsPeriodicidadSemestral);
                string detalleCant = cantSemestrales > 0
                    ? string.Format("{0} mensual(es), {1} semestral(es)", cantMensuales, cantSemestrales)
                    : string.Format("{0} meses", cantMensuales);
                lblPrevPeriodo.Text = string.Format("{0} a {1} ({2})", primerP.NombrePeriodo, ultimoP.NombrePeriodo, detalleCant);
            }
            else
            {
                lblPrevPeriodo.Text = p.EsPeriodicidadSemestral
                    ? string.Format("{0} (Semestral)", p.NombrePeriodo)
                    : string.Format("{0} ({1}/{2})", p.NombrePeriodo, p.Mes, p.Anio);
            }

            lblPrevTipoEstado.Text = string.Format("{0} / {1}", p.TipoDeclaracion ?? "ORIGINAL", p.EstadoDeclaracion ?? "CUMPLIDA");
            lblPrevSerial.Text = listaExtraida.Count > 1
                ? string.Format("{0} declaraciones procesadas ({1})", listaExtraida.Count, !string.IsNullOrEmpty(p.NumeroFormularioSRI) ? p.NumeroFormularioSRI : "S/N")
                : (!string.IsNullOrEmpty(p.NumeroFormularioSRI) ? p.NumeroFormularioSRI : "S/N");

            lblPrevFechaPaginas.Text = listaExtraida.Count > 1
                ? string.Format("{0} declaraciones &middot; Total Casilla 609: {1:C2}", listaExtraida.Count, listaExtraida.Sum(x => x.Dec609))
                : string.Format("{0:dd/MM/yyyy} &middot; {1} página(s) procesada(s)", p.FechaPresentacionSRI ?? DateTime.Today, p.PaginasProcesadas > 0 ? p.PaginasProcesadas : 1);

            // Casillas tributarias extraídas
            lblCas411.Text = p.Dec411.ToString("N2");
            lblCas419.Text = p.Dec419.ToString("N2");
            lblCas482.Text = p.Dec482.ToString("N2");
            lblCas499.Text = p.Dec499.ToString("N2");
            lblCas510.Text = p.Dec510.ToString("N2");
            lblCas519.Text = p.Dec519.ToString("N2");
            lblCas563.Text = p.Dec563.ToString("N4");
            lblCas564.Text = p.Dec564.ToString("N2");
            lblCas601.Text = p.Dec601.ToString("N2");
            lblCas602.Text = p.Dec602.ToString("N2");
            lblCas605.Text = p.Dec605.ToString("N2");
            lblCas606.Text = p.Dec606.ToString("N2");
            lblCas609.Text = p.Dec609.ToString("N2");
            lblCas613.Text = p.Dec613.ToString("N2");
            lblCas615.Text = p.Dec615.ToString("N2");
            lblCas617.Text = p.Dec617.ToString("N2");
            lblCas620.Text = p.Dec620.ToString("N2");

            // Comprobación de fórmula matemática
            decimal diff499_564 = p.Dec499 - p.Dec564;
            bool coincideFormula = (diff499_564 > 0 && Math.Abs(diff499_564 - p.Dec601) <= 0.01m) ||
                                  (diff499_564 <= 0 && Math.Abs(Math.Abs(diff499_564) - p.Dec602) <= 0.01m);

            if (listaExtraida.Count > 1)
            {
                int cantMensuales = listaExtraida.Count(x => !x.EsPeriodicidadSemestral);
                int cantSemestrales = listaExtraida.Count(x => x.EsPeriodicidadSemestral);
                string resumenTipos = cantSemestrales > 0
                    ? string.Format("{0} período(s) mensual(es) y {1} semestral(es)", cantMensuales, cantSemestrales)
                    : string.Format("{0} períodos mensuales", cantMensuales);
                lblComprobacionFormula.Text = string.Format(
                    "<i class=\"fa fa-calculator\"></i> <strong>Resumen de Declaraciones Extraídas:</strong> {0} cargados en la vista previa de abajo. Total Retenciones 609 acumuladas: <strong style=\"color:#15803d;\">{1:C2}</strong>.",
                    resumenTipos, listaExtraida.Sum(x => x.Dec609));
            }
            else
            {
                lblComprobacionFormula.Text = string.Format(
                    "<i class=\"fa fa-calculator\"></i> <strong>Comprobación Tributaria:</strong> Casilla 499 ({0:N2}) - Casilla 564 ({1:N2}) = {2:N2} &rarr; {3} con Casilla 601 ({4:N2}). &nbsp;|&nbsp; Fondo Adquisiciones (615): {5:N2} &nbsp;|&nbsp; Fondo Retenciones (617): <strong style=\"color:#15803d;\">{6:N2}</strong>.",
                    p.Dec499, p.Dec564, diff499_564,
                    coincideFormula ? "<span style=\"color:#15803d; font-weight:700;\">COINCIDE EXACTAMENTE</span>" : "<span style=\"color:#b45309; font-weight:700;\">DIVERGENCIA</span>",
                    p.Dec601, p.Dec615, p.Dec617);
            }

            // Validaciones de Integridad y Coincidencia con la Venta / Orden
            string rucCliente = (lblClienteIdentificacion.Text ?? "").Trim();
            bool rucValido = true;
            string motivoBloqueo = "";

            // 1. Validar RUC
            foreach (var dec in listaExtraida)
            {
                if (!string.IsNullOrEmpty(dec.RucContribuyente) && !string.IsNullOrEmpty(rucCliente) && rucCliente != "No especificado")
                {
                    if (!dec.RucContribuyente.StartsWith(rucCliente, StringComparison.OrdinalIgnoreCase) &&
                        !rucCliente.StartsWith(dec.RucContribuyente, StringComparison.OrdinalIgnoreCase))
                    {
                        rucValido = false;
                        motivoBloqueo = string.Format("El RUC detectado en la declaración de {0} ({1} - {2}) NO coincide con el cliente de este trámite ({3} - {4}). No se permite incorporar declaraciones de contribuyentes ajenos.",
                            dec.NombrePeriodo, dec.RucContribuyente, dec.RazonSocialContribuyente, rucCliente, lblClienteNombre.Text);
                        break;
                    }
                }
            }

            // 2. Verificar solapamientos temporales entre declaraciones mensuales y semestrales (sin bloquear por periodicidad)
            var solapamientos = new List<string>();
            var validasCobertura = listaExtraida.Where(x => x.TienePeriodoIdentificable && !x.EsDuplicadoConflicto).ToList();
            for (int i = 0; i < validasCobertura.Count; i++)
            {
                for (int j = i + 1; j < validasCobertura.Count; j++)
                {
                    if (validasCobertura[i].SeSuperponeCon(validasCobertura[j]))
                    {
                        solapamientos.Add(string.Format("{0} ({1}) y {2} ({3})",
                            validasCobertura[i].NombrePeriodo, validasCobertura[i].Periodicidad,
                            validasCobertura[j].NombrePeriodo, validasCobertura[j].Periodicidad));
                    }
                }
            }

            // 2.1 Validar conflictos no resueltos de declaraciones para el mismo período
            bool tieneConflicto = listaExtraida.Any(x => x.EsDuplicadoConflicto) ||
                (auditoriaArchivos != null && auditoriaArchivos.Any(a => a.Estado == "CONFLICTO_NO_RESUELTO"));
            string detalleConflicto = "";
            if (tieneConflicto)
            {
                var primerConf = auditoriaArchivos != null ? auditoriaArchivos.FirstOrDefault(a => a.Estado == "CONFLICTO_NO_RESUELTO") : null;
                detalleConflicto = primerConf != null ? primerConf.Mensaje : "Existen declaraciones distintas para el mismo período sin resolución de vigencia oficial.";
            }

            // 3. Detectar meses faltantes considerando cobertura real (mensual y semestral)
            var mesesFaltantes = new List<string>();
            if (validasCobertura.Count > 1)
            {
                DateTime dtIni = validasCobertura.Select(x => new DateTime(x.Anio, x.MesInicioCobertura, 1)).Min();
                DateTime dtFin = validasCobertura.Select(x => new DateTime(x.Anio, x.MesFinCobertura, 1)).Max();
                DateTime dtCur = dtIni;
                while (dtCur <= dtFin)
                {
                    if (!validasCobertura.Any(x => x.CubreMes(dtCur.Year, dtCur.Month)))
                    {
                        mesesFaltantes.Add(dtCur.ToString("MMMM yyyy", new CultureInfo("es-EC")));
                    }
                    dtCur = dtCur.AddMonths(1);
                }
            }

            // 4. Comparar con periodos existentes en base de datos
            var repo = new ArrastreIvaRepository();
            var periodosExistentes = repo.ObtenerPeriodos(TargetOrdenId) ?? new List<ArrastrePeriodoDto>();
            int existentesEnBd = listaExtraida.Count(x => periodosExistentes.Any(e => e.EsMismoPeriodoDeclaracion(x)));
            int nuevosEnBd = listaExtraida.Count - existentesEnBd;

            foreach (var dec in validasCobertura)
            {
                foreach (var exBd in periodosExistentes.Where(e => !e.EsMismoPeriodoDeclaracion(dec) && e.SeSuperponeCon(dec)))
                {
                    solapamientos.Add(string.Format("{0} ({1}, archivo) y {2} ({3}, ya en matriz)",
                        dec.NombrePeriodo, dec.Periodicidad, exBd.NombrePeriodo, exBd.Periodicidad));
                }
            }

            pnlAlertaValidacion.Visible = true;
            if (!rucValido)
            {
                pnlAlertaValidacion.BackColor = Color.FromArgb(254, 242, 242);
                pnlAlertaValidacion.BorderColor = Color.FromArgb(248, 113, 113);
                pnlAlertaValidacion.BorderStyle = BorderStyle.Solid;
                pnlAlertaValidacion.BorderWidth = Unit.Pixel(1);
                lblMensajeValidacionPrev.Text = "<i class=\"fa fa-ban\" style=\"color:#dc2626; margin-right:6px;\"></i><strong>INCORPORACIÓN BLOQUEADA:</strong> " + motivoBloqueo;
                lblMensajeValidacionPrev.ForeColor = Color.FromArgb(153, 27, 27);
                lblPrevBadgeEstado.Text = "BLOQUEADO POR RUC AJENO";
                lblPrevBadgeEstado.CssClass = "aa-badge aa-badge-danger";
                btnConfirmarIncorporar.Enabled = false;
                btnConfirmarIncorporar.CssClass = "aa-btn aa-btn-secondary";
            }
            else if (tieneConflicto)
            {
                pnlAlertaValidacion.BackColor = Color.FromArgb(254, 242, 242);
                pnlAlertaValidacion.BorderColor = Color.FromArgb(248, 113, 113);
                pnlAlertaValidacion.BorderStyle = BorderStyle.Solid;
                pnlAlertaValidacion.BorderWidth = Unit.Pixel(1);
                lblMensajeValidacionPrev.Text = "<i class=\"fa fa-exclamation-triangle\" style=\"color:#dc2626; margin-right:6px;\"></i><strong>CONFLICTO DE DECLARACIONES:</strong> " + detalleConflicto;
                lblMensajeValidacionPrev.ForeColor = Color.FromArgb(153, 27, 27);
                lblPrevBadgeEstado.Text = "BLOQUEADO POR CONFLICTO DE VERSIONES";
                lblPrevBadgeEstado.CssClass = "aa-badge aa-badge-danger";
                btnConfirmarIncorporar.Enabled = false;
                btnConfirmarIncorporar.CssClass = "aa-btn aa-btn-secondary";
            }
            else
            {
                pnlAlertaValidacion.BackColor = Color.FromArgb(240, 253, 244);
                pnlAlertaValidacion.BorderColor = Color.FromArgb(134, 239, 172);
                pnlAlertaValidacion.BorderStyle = BorderStyle.Solid;
                pnlAlertaValidacion.BorderWidth = Unit.Pixel(1);

                var sbMsg = new StringBuilder();
                sbMsg.Append("<i class=\"fa fa-check-circle\" style=\"color:#16a34a; margin-right:6px;\"></i><strong>DECLARACIONES VALIDADAS:</strong> El RUC coincide con el cliente de la orden. ");
                if (listaExtraida.Count > 1)
                {
                    int cantMensuales = listaExtraida.Count(x => !x.EsPeriodicidadSemestral);
                    int cantSemestrales = listaExtraida.Count(x => x.EsPeriodicidadSemestral);
                    sbMsg.AppendFormat("Se detectaron {0} período(s) ({1} mensual(es), {2} semestral(es); {3} nuevo(s), {4} ya existente(s)). ",
                        listaExtraida.Count, cantMensuales, cantSemestrales, nuevosEnBd, existentesEnBd);
                }
                else
                {
                    sbMsg.Append(existentesEnBd > 0 ? "El período ya existe en la matriz y será actualizado con los nuevos valores. " : "Período nuevo listo para incorporar. ");
                }

                if (mesesFaltantes.Count > 0)
                {
                    sbMsg.AppendFormat("<br/><span style=\"color:#b45309;\"><i class=\"fa fa-exclamation-triangle\"></i> <strong>Alerta de Continuidad:</strong> Faltan declaraciones intermedias en la secuencia para: <strong>{0}</strong>.</span>", string.Join(", ", mesesFaltantes));
                }

                if (solapamientos.Count > 0)
                {
                    sbMsg.AppendFormat("<br/><span style=\"color:#b45309;\"><i class=\"fa fa-layer-group\"></i> <strong>Solapamiento detectado:</strong> Existen declaraciones con cobertura temporal superpuesta ({0}). No se duplicarán valores; revise la vigencia aplicable.</span>", string.Join("; ", solapamientos.Distinct()));
                }

                if (advertencias != null && advertencias.Count > 0)
                {
                    sbMsg.AppendFormat("<br/><span style=\"color:#b45309;\"><i class=\"fa fa-info-circle\"></i> {0}</span>", string.Join("<br/>", advertencias));
                }

                if (errores != null && errores.Count > 0)
                {
                    sbMsg.AppendFormat("<br/><span style=\"color:#dc2626;\"><i class=\"fa fa-times-circle\"></i> {0}</span>", string.Join("<br/>", errores));
                }

                sbMsg.Append("<br/>Presione 'Confirmar e Incorporar a la Matriz' para persistir en el análisis.");

                lblMensajeValidacionPrev.Text = sbMsg.ToString();
                lblMensajeValidacionPrev.ForeColor = Color.FromArgb(22, 101, 52);
                lblPrevBadgeEstado.Text = (mesesFaltantes.Count > 0 || solapamientos.Count > 0) ? "VALIDADO CON OBSERVACIONES" : "VALIDADO - LISTO";
                lblPrevBadgeEstado.CssClass = (mesesFaltantes.Count > 0 || solapamientos.Count > 0) ? "aa-badge aa-badge-warn" : "aa-badge aa-badge-success";
                btnConfirmarIncorporar.Enabled = true;
                btnConfirmarIncorporar.CssClass = "aa-btn aa-btn-primary";
            }

            // Renderizar la tabla de detalle y auditoría individual de cada archivo procesado
            if (litAuditoriaArchivos != null && auditoriaArchivos != null && auditoriaArchivos.Count > 0)
            {
                int totSel = auditoriaArchivos.Count;
                int procVal = auditoriaArchivos.Count(a => a.Estado == "PROCESADO" || a.Estado == "SUSTITUTIVA_VIGENTE");
                int sustVig = auditoriaArchivos.Count(a => a.Estado == "SUSTITUTIVA_VIGENTE");
                int rechNoVal = auditoriaArchivos.Count(a => a.Estado == "FORMATO_INVALIDO" || a.Estado == "ARCHIVO_DANADO" || a.Estado == "RUC_NO_COINCIDE" || a.Estado == "NO_VALIDO_SEMESTRAL" || a.Estado == "PERIODO_NO_IDENTIFICABLE");
                int confPend = auditoriaArchivos.Count(a => a.Estado == "CONFLICTO_NO_RESUELTO");

                var sbAud = new StringBuilder();
                sbAud.Append("<div style='background:#f8fafc; border:1px solid #cbd5e1; border-radius:8px; padding:12px; margin-top:10px;'>");
                sbAud.Append("<div style='display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:8px; margin-bottom:10px; border-bottom:1px solid #e2e8f0; padding-bottom:6px;'>");
                sbAud.Append("<h4 style='font-size:0.83rem; font-weight:700; color:#334155; margin:0;'><i class='fa fa-list-alt' style='color:#0284c7; margin-right:4px;'></i> Auditoría Individual de Archivos del Lote</h4>");
                sbAud.AppendFormat("<span style='font-size:0.75rem; color:#64748b;'>Seleccionados: <strong>{0}</strong> | Válidos: <strong style='color:#16a34a;'>{1}</strong> | Sustitutivas: <strong style='color:#0284c7;'>{2}</strong> | Rechazados: <strong style='color:#dc2626;'>{3}</strong> | Conflictos: <strong style='color:#d97706;'>{4}</strong></span>",
                    totSel, procVal, sustVig, rechNoVal, confPend);
                sbAud.Append("</div>");

                sbAud.Append("<table style='width:100%; border-collapse:collapse; font-size:0.75rem;'>");
                sbAud.Append("<thead><tr style='background:#f1f5f9; color:#475569;'>");
                sbAud.Append("<th style='padding:6px 8px; text-align:left; border-bottom:1px solid #cbd5e1;'>Archivo Origen</th>");
                sbAud.Append("<th style='padding:6px 8px; text-align:left; border-bottom:1px solid #cbd5e1;'>Período Fiscal</th>");
                sbAud.Append("<th style='padding:6px 8px; text-align:center; border-bottom:1px solid #cbd5e1;'>Periodicidad</th>");
                sbAud.Append("<th style='padding:6px 8px; text-align:center; border-bottom:1px solid #cbd5e1;'>Tipo / Formulario</th>");
                sbAud.Append("<th style='padding:6px 8px; text-align:center; border-bottom:1px solid #cbd5e1;'>Estado</th>");
                sbAud.Append("<th style='padding:6px 8px; text-align:left; border-bottom:1px solid #cbd5e1;'>Detalle y Trazabilidad</th>");
                sbAud.Append("</tr></thead><tbody>");

                foreach (var item in auditoriaArchivos)
                {
                    string badge;
                    switch (item.Estado)
                    {
                        case "PROCESADO":
                            badge = "<span class='aa-badge aa-badge-success'>PROCESADO</span>";
                            break;
                        case "SUSTITUTIVA_VIGENTE":
                            badge = "<span class='aa-badge aa-badge-info'>SUSTITUTIVA VIGENTE</span>";
                            break;
                        case "HISTORICO_SUSTITUIDO":
                            badge = "<span class='aa-badge aa-badge-neutral'>ORIGINAL SUSTITUIDA</span>";
                            break;
                        case "DUPLICADO_IDENTICO":
                            badge = "<span class='aa-badge aa-badge-warn'>DUPLICADO IDÉNTICO</span>";
                            break;
                        case "PERIODO_NO_IDENTIFICABLE":
                            badge = "<span class='aa-badge aa-badge-danger'>PERÍODO INVÁLIDO</span>";
                            break;
                        case "RUC_NO_COINCIDE":
                            badge = "<span class='aa-badge aa-badge-danger'>RUC AJENO</span>";
                            break;
                        case "CONFLICTO_NO_RESUELTO":
                            badge = "<span class='aa-badge aa-badge-danger'>CONFLICTO PENDIENTE</span>";
                            break;
                        case "FORMATO_INVALIDO":
                            badge = "<span class='aa-badge aa-badge-danger'>FORMATO INVÁLIDO</span>";
                            break;
                        default:
                            badge = "<span class='aa-badge aa-badge-danger'>ARCHIVO DAÑADO</span>";
                            break;
                    }

                    sbAud.Append("<tr style='border-bottom:1px solid #f1f5f9;'>");
                    sbAud.AppendFormat("<td style='padding:5px 8px; font-weight:600; color:#1e293b;'>{0}</td>", HttpUtility.HtmlEncode(item.NombreArchivo));
                    sbAud.AppendFormat("<td style='padding:5px 8px;'>{0}</td>", HttpUtility.HtmlEncode(item.PeriodoFiscal ?? "-"));
                    sbAud.AppendFormat("<td style='padding:5px 8px; text-align:center;'>{0}</td>", HttpUtility.HtmlEncode(item.Periodicidad ?? "-"));
                    sbAud.AppendFormat("<td style='padding:5px 8px; text-align:center;'>{0} {1}</td>", HttpUtility.HtmlEncode(item.TipoDeclaracion ?? "-"), HttpUtility.HtmlEncode(item.NumeroFormulario ?? ""));
                    sbAud.AppendFormat("<td style='padding:5px 8px; text-align:center;'>{0}</td>", badge);
                    sbAud.AppendFormat("<td style='padding:5px 8px; color:#475569;'>{0}</td>", HttpUtility.HtmlEncode(item.Mensaje ?? ""));
                    sbAud.Append("</tr>");
                }

                sbAud.Append("</tbody></table></div>");
                litAuditoriaArchivos.Text = sbAud.ToString();
            }
            else if (litAuditoriaArchivos != null)
            {
                litAuditoriaArchivos.Text = string.Empty;
            }

            // Mantener y poblar de inmediato la matriz de Ingreso sin ocultarla
            CargarHojaIngreso();
        }

        protected void btnConfirmarIncorporar_Click(object sender, EventArgs e)
        {
            int targetId = TargetOrdenId;
            var listaExtraida = (Session["Arrastre104_Pendiente_" + targetId] ?? Session["Arrastre104_Pendiente"]) as List<ArrastrePeriodoDto>;
            if (listaExtraida == null || listaExtraida.Count == 0)
            {
                listaExtraida = ViewState["Arrastre104_Pendiente"] as List<ArrastrePeriodoDto>;
            }
            if ((listaExtraida == null || listaExtraida.Count == 0) && hfDeclaracionPendienteJson != null && !string.IsNullOrEmpty(hfDeclaracionPendienteJson.Value))
            {
                try
                {
                    var jsSerializer = new System.Web.Script.Serialization.JavaScriptSerializer();
                    listaExtraida = jsSerializer.Deserialize<List<ArrastrePeriodoDto>>(hfDeclaracionPendienteJson.Value);
                }
                catch { }
            }

            if (listaExtraida == null || listaExtraida.Count == 0)
            {
                lblMensajeForm104.Text = "No hay declaraciones pendientes de confirmación. Por favor seleccione un archivo.";
                lblMensajeForm104.ForeColor = Color.FromArgb(185, 28, 28);
                pnlVistaPreviaDeclaracion.Visible = false;
                CargarHojaIngreso();
                return;
            }

            try
            {
                var repo = new ArrastreIvaRepository();
                int usuarioId = ObtenerUsuarioActualId();

                var originales104 = Session["Arrastre104_Originales_" + targetId] as List<KeyValuePair<string, byte[]>>;
                if (originales104 == null || originales104.Count == 0)
                    throw new InvalidOperationException("Vuelva a cargar los formularios 104 para conservar sus archivos originales en Documentos de Cliente 360.");

                var resInc = repo.IncorporarDeclaraciones104(targetId, listaExtraida, usuarioId);
                if (resInc.Nuevos + resInc.SustitucionesVigentes > 0)
                {
                    ArrastreIvaFuentesDocumentales.Guardar(targetId, VentaId, usuarioId, originales104);
                }
                _periodosDeclarados = null;

                Session.Remove("Arrastre104_Pendiente_" + targetId);
                Session.Remove("Arrastre104_Originales_" + targetId);
                Session.Remove("Arrastre104_Pendiente");
                ViewState.Remove("Arrastre104_Pendiente");
                if (hfDeclaracionPendienteJson != null) hfDeclaracionPendienteJson.Value = string.Empty;
                pnlVistaPreviaDeclaracion.Visible = false;

                // Re-bind, recálculo de cadena/hojas dependientes y refresco inmediato
                CargarHojaIngreso();
                CargarCadenaYConciliacion();
                ActualizarEstadoEtapas(TargetOrdenId, AplicaCriterioContable);

                var partesMsg = new List<string>();
                partesMsg.Add(string.Format("{0} nuevos", resInc.Nuevos));
                if (resInc.SustitucionesVigentes > 0) partesMsg.Add(string.Format("{0} sustitutiva(s) vigente(s)", resInc.SustitucionesVigentes));
                if (resInc.OmitidosDuplicados > 0) partesMsg.Add(string.Format("{0} duplicado(s) omitido(s)", resInc.OmitidosDuplicados));
                if (resInc.ConflictosNoResueltos > 0) partesMsg.Add(string.Format("{0} conflicto(s) conservado(s) sin sobrescribir", resInc.ConflictosNoResueltos));

                lblMensajeForm104.Text = string.Format(
                    "Consolidación Formulario 104: {0}. Total períodos vigentes en la matriz: {1}.",
                    string.Join(", ", partesMsg),
                    resInc.PeriodosVigentes != null ? resInc.PeriodosVigentes.Count : 0);
                if (resInc.MensajesConflicto != null && resInc.MensajesConflicto.Count > 0)
                    lblMensajeForm104.Text += " | Conflictos: " + string.Join("; ", resInc.MensajesConflicto);
                lblMensajeForm104.ForeColor = resInc.ConflictosNoResueltos > 0 ? Color.FromArgb(180, 83, 9) : Color.FromArgb(22, 101, 52);
            }
            catch (Exception ex)
            {
                MostrarError("Error al guardar la declaración confirmada: " + ex.Message);
            }
        }

        protected void btnCancelarVistaPrevia_Click(object sender, EventArgs e)
        {
            Session.Remove("Arrastre104_Pendiente_" + TargetOrdenId);
            Session.Remove("Arrastre104_Originales_" + TargetOrdenId);
            Session.Remove("Arrastre104_Pendiente");
            ViewState.Remove("Arrastre104_Pendiente");
            if (hfDeclaracionPendienteJson != null) hfDeclaracionPendienteJson.Value = string.Empty;
            pnlVistaPreviaDeclaracion.Visible = false;
            lblMensajeForm104.Text = "Incorporación descartada por el asesor.";
            lblMensajeForm104.ForeColor = Color.FromArgb(100, 116, 139);
            CargarHojaIngreso();
        }

        protected void btnCargarMayor_Click(object sender, EventArgs e)
        {
            if (EsIvaNaturales && ObligacionContableVenta == false)
                return;

            if (fuMayorContable == null || !fuMayorContable.HasFile)
            {
                lblMensajeMayor.Text = "Seleccione el archivo Excel o CSV del mayor contable.";
                lblMensajeMayor.ForeColor = Color.FromArgb(185, 28, 28);
                return;
            }

            try
            {
                string tipoManual = ddlTipoMayor.SelectedValue;
                if (string.IsNullOrEmpty(tipoManual))
                {
                    lblMensajeMayor.Text = "Por favor seleccione el rubro contable correspondiente o la opción de Detección Automática antes de cargar el archivo.";
                    lblMensajeMayor.ForeColor = Color.FromArgb(185, 28, 28);
                    return;
                }

                var extractor = new ArrastreIvaExtractorService();
                int usuarioId = ObtenerUsuarioActualId();
                int targetId = TargetOrdenId;

                string codManual = (txtCodigoCuentaMapeo.Text ?? "").Trim();
                string nomManual = (txtNombreCuentaMapeo.Text ?? "").Trim();

                var postedFiles = new List<HttpPostedFile>();
                if (fuMayorContable.HasFiles && fuMayorContable.PostedFiles != null)
                {
                    foreach (HttpPostedFile pf in fuMayorContable.PostedFiles)
                    {
                        if (pf != null && pf.ContentLength > 0)
                            postedFiles.Add(pf);
                    }
                }
                else if (fuMayorContable.PostedFile != null && fuMayorContable.PostedFile.ContentLength > 0)
                {
                    postedFiles.Add(fuMayorContable.PostedFile);
                }

                if (postedFiles.Count == 0)
                {
                    lblMensajeMayor.Text = "Seleccione el archivo Excel, CSV o PDF del mayor contable.";
                    lblMensajeMayor.ForeColor = Color.FromArgb(185, 28, 28);
                    return;
                }

                InicializarDropdownsColumnasMapeo();

                if (postedFiles.Count == 1)
                {
                    var pf = postedFiles[0];
                    byte[] rawBytes;
                    using (var msTemp = new MemoryStream())
                    {
                        pf.InputStream.Position = 0;
                        pf.InputStream.CopyTo(msTemp);
                        rawBytes = msTemp.ToArray();
                    }

                    // Guardar bytes y metadatos en Session para re-homologación manual
                    Session["Mayor_RawBytes_" + targetId] = rawBytes;
                    Session["Mayor_FileName_" + targetId] = pf.FileName;
                    Session["Mayor_TipoManual_" + targetId] = tipoManual;
                    Session["Mayor_CodManual_" + targetId] = codManual;
                    Session["Mayor_NomManual_" + targetId] = nomManual;

                    using (var ms = new MemoryStream(rawBytes))
                    {
                        var preview = extractor.GenerarVistaPreviaMayor(
                            ms,
                            pf.FileName,
                            targetId,
                            usuarioId,
                            tipoManual,
                            codManual,
                            nomManual,
                            EsPeriodoEnRango);

                        MostrarVistaPreviaMayor(preview, targetId);
                    }
                }
                else
                {
                    Session.Remove("Mayor_RawBytes_" + targetId);
                    Session.Remove("Mayor_FileName_" + targetId);

                    var previewCombinado = new ArrastreMayorPreviewResultadoDto
                    {
                        NombreArchivo = string.Format("{0} archivos ({1})",
                            postedFiles.Count,
                            string.Join(", ", postedFiles.Select(p => Path.GetFileName(p.FileName)))),
                        EsExitoso = false
                    };
                    var erroresArchivos = new List<string>();
                    int idxCuenta = 0;

                    foreach (var pf in postedFiles)
                    {
                        byte[] rawBytes;
                        using (var msTemp = new MemoryStream())
                        {
                            pf.InputStream.Position = 0;
                            pf.InputStream.CopyTo(msTemp);
                            rawBytes = msTemp.ToArray();
                        }

                        using (var ms = new MemoryStream(rawBytes))
                        {
                            var pv = extractor.GenerarVistaPreviaMayor(
                                ms,
                                Path.GetFileName(pf.FileName),
                                targetId,
                                usuarioId,
                                tipoManual,
                                codManual,
                                nomManual,
                                EsPeriodoEnRango);

                            if (!pv.EsExitoso)
                            {
                                erroresArchivos.Add(Path.GetFileName(pf.FileName) + ": " + pv.MensajeValidacion);
                                continue;
                            }

                            previewCombinado.EsExitoso = true;
                            previewCombinado.TotalFilasLeidas += pv.TotalFilasLeidas;
                            previewCombinado.TotalFilasRechazadas += pv.TotalFilasRechazadas;
                            if (string.IsNullOrWhiteSpace(previewCombinado.FormatoDetectado))
                                previewCombinado.FormatoDetectado = pv.FormatoDetectado;
                            if (string.IsNullOrWhiteSpace(previewCombinado.TipoDocumentoDetalle))
                                previewCombinado.TipoDocumentoDetalle = pv.TipoDocumentoDetalle;
                            if (pv.HojasDetectadas != null)
                                previewCombinado.HojasDetectadas.AddRange(pv.HojasDetectadas);
                            if (pv.ColumnasMapeadas != null && pv.ColumnasMapeadas.Count > 0 && previewCombinado.ColumnasMapeadas.Count == 0)
                                previewCombinado.ColumnasMapeadas.AddRange(pv.ColumnasMapeadas);

                            foreach (var cta in pv.CuentasDetectadas)
                            {
                                cta.Indice = ++idxCuenta;
                                if (string.IsNullOrWhiteSpace(cta.ArchivoOrigen))
                                    cta.ArchivoOrigen = Path.GetFileName(pf.FileName);
                                previewCombinado.CuentasDetectadas.Add(cta);
                            }
                        }
                    }

                    if (!previewCombinado.EsExitoso || previewCombinado.CuentasDetectadas.Count == 0)
                    {
                        previewCombinado.MensajeValidacion = erroresArchivos.Count > 0
                            ? string.Join(" | ", erroresArchivos)
                            : "No se detectaron cuentas contables válidas en los archivos seleccionados.";
                    }
                    else if (erroresArchivos.Count > 0)
                    {
                        previewCombinado.MensajeValidacion = "Archivos con observaciones: " + string.Join(" | ", erroresArchivos);
                    }

                    MostrarVistaPreviaMayor(previewCombinado, targetId);
                }
            }
            catch (Exception ex)
            {
                lblMensajeMayor.Text = ex.Message;
                lblMensajeMayor.ForeColor = Color.FromArgb(185, 28, 28);
                MostrarError("Error al procesar el mayor contable: " + ex.Message);
            }
        }

        private void InicializarDropdownsColumnasMapeo()
        {
            if (ddlColFecha == null || ddlColFecha.Items.Count > 0) return;

            var dds = new[] { ddlColFecha, ddlColDetalle, ddlColDebe, ddlColHaber, ddlColSaldo, ddlColCodigo, ddlColNombre };
            foreach (var dd in dds)
            {
                if (dd == null) continue;
                dd.Items.Clear();
                dd.Items.Add(new ListItem("[Auto]", "-1"));
                for (int i = 1; i <= 25; i++)
                {
                    dd.Items.Add(new ListItem("Col " + i, (i - 1).ToString()));
                }
            }
        }

        protected void btnRehomologarColumnas_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId;
                byte[] rawBytes = Session["Mayor_RawBytes_" + targetId] as byte[];
                string fileName = Session["Mayor_FileName_" + targetId] as string;
                string tipoManual = (Session["Mayor_TipoManual_" + targetId] as string) ?? ddlTipoMayor.SelectedValue;
                string codManual = (Session["Mayor_CodManual_" + targetId] as string) ?? (txtCodigoCuentaMapeo.Text ?? "").Trim();
                string nomManual = (Session["Mayor_NomManual_" + targetId] as string) ?? (txtNombreCuentaMapeo.Text ?? "").Trim();

                if (rawBytes == null || rawBytes.Length == 0 || string.IsNullOrEmpty(fileName))
                {
                    lblMensajeMayor.Text = "No hay un archivo contable en memoria para re-homologar. Por favor vuelva a seleccionarlo.";
                    lblMensajeMayor.ForeColor = Color.FromArgb(185, 28, 28);
                    return;
                }

                int? colFec = (ddlColFecha != null && ddlColFecha.SelectedValue != "-1") ? (int?)int.Parse(ddlColFecha.SelectedValue) : null;
                int? colDet = (ddlColDetalle != null && ddlColDetalle.SelectedValue != "-1") ? (int?)int.Parse(ddlColDetalle.SelectedValue) : null;
                int? colDeb = (ddlColDebe != null && ddlColDebe.SelectedValue != "-1") ? (int?)int.Parse(ddlColDebe.SelectedValue) : null;
                int? colHab = (ddlColHaber != null && ddlColHaber.SelectedValue != "-1") ? (int?)int.Parse(ddlColHaber.SelectedValue) : null;
                int? colSal = (ddlColSaldo != null && ddlColSaldo.SelectedValue != "-1") ? (int?)int.Parse(ddlColSaldo.SelectedValue) : null;
                int? colCod = (ddlColCodigo != null && ddlColCodigo.SelectedValue != "-1") ? (int?)int.Parse(ddlColCodigo.SelectedValue) : null;
                int? colNom = (ddlColNombre != null && ddlColNombre.SelectedValue != "-1") ? (int?)int.Parse(ddlColNombre.SelectedValue) : null;

                var extractor = new ArrastreIvaExtractorService();
                using (var ms = new MemoryStream(rawBytes))
                {
                    var preview = extractor.GenerarVistaPreviaMayor(
                        ms, fileName, targetId, ObtenerUsuarioActualId(), tipoManual, codManual, nomManual, EsPeriodoEnRango,
                        colFec, colDet, colDeb, colHab, colSal, colCod, colNom);

                    MostrarVistaPreviaMayor(preview, targetId);
                }
            }
            catch (Exception ex)
            {
                lblMensajeMayor.Text = "Error al re-procesar con columnas: " + ex.Message;
                lblMensajeMayor.ForeColor = Color.FromArgb(185, 28, 28);
            }
        }

        private void MostrarVistaPreviaMayor(ArrastreMayorPreviewResultadoDto preview, int targetId)
        {
            if (preview == null || !preview.EsExitoso || preview.CuentasDetectadas == null || preview.CuentasDetectadas.Count == 0)
            {
                lblMensajeMayor.Text = (preview != null && !string.IsNullOrEmpty(preview.MensajeValidacion))
                    ? preview.MensajeValidacion
                    : "No se pudieron extraer movimientos contables del archivo proporcionado.";
                lblMensajeMayor.ForeColor = Color.FromArgb(185, 28, 28);
                if (pnlPreviewMayor != null) pnlPreviewMayor.Visible = false;
                return;
            }

            // Guardar en Session para confirmar
            Session["Mayor_Preview_" + targetId] = preview;

            int totalCuentas = preview.CuentasDetectadas.Count;
            var todosMovs = preview.CuentasDetectadas.SelectMany(c => c.MovimientosMensuales).ToList();
            int totalPeriodosEnOrden = todosMovs.Where(m => ClasificarRangoPeriodo(m.Anio, m.Mes) == "EN_RANGO")
                .Select(m => m.Anio * 100 + m.Mes).Distinct().Count();
            int totalPeriodosAntecedentes = todosMovs.Where(m => ClasificarRangoPeriodo(m.Anio, m.Mes) == "ANTECEDENTE")
                .Select(m => m.Anio * 100 + m.Mes).Distinct().Count();
            int totalPeriodosFueraRango = todosMovs.Where(m => ClasificarRangoPeriodo(m.Anio, m.Mes) == "FUERA_DE_RANGO")
                .Select(m => m.Anio * 100 + m.Mes).Distinct().Count();
            int cuentasRevision = preview.CuentasDetectadas.Count(c => c.NivelCerteza != "INEQUIVOCA");

            if (lblPreviewArchivoInfo != null)
            {
                string confBadgeClass = preview.NivelConfianzaExtraccion >= 90m ? "aa-badge aa-badge-success" : (preview.NivelConfianzaExtraccion > 0 ? "aa-badge aa-badge-warn" : "aa-badge aa-badge-danger");
                lblPreviewArchivoInfo.Text = string.Format(
                    "<strong>Archivo:</strong> {0} | <strong>Formato:</strong> <span class='aa-badge aa-badge-secondary'>{1}</span> ({2}) | <strong>Confianza:</strong> <span class='{3}'>{4:N0}%</span> | <strong>Filas leídas:</strong> {5} | <strong>Rechazadas:</strong> {6}",
                    HttpUtility.HtmlEncode(preview.NombreArchivo),
                    HttpUtility.HtmlEncode(preview.FormatoDetectado),
                    HttpUtility.HtmlEncode(preview.TipoDocumentoDetalle ?? "Estándar"),
                    confBadgeClass,
                    preview.NivelConfianzaExtraccion,
                    preview.TotalFilasLeidas,
                    preview.TotalFilasRechazadas);
            }

            // 1. Resumen KPI de Vista Previa
            if (litPreviewKpiResumen != null)
            {
                litPreviewKpiResumen.Text = string.Format(
                    "<div style='display:grid; grid-template-columns:repeat(auto-fit, minmax(170px, 1fr)); gap:10px; margin:12px 0;'>" +
                    "<div style='background:#ffffff; border:1px solid #e2e8f0; border-radius:6px; padding:8px 12px; border-left:4px solid #0284c7;'>" +
                    "<span style='font-size:0.70rem; color:#64748b; font-weight:700; text-transform:uppercase; display:block;'>Cuentas Detectadas</span>" +
                    "<strong style='font-size:1.20rem; color:#0f172a;'>{0}</strong>" +
                    "<span style='font-size:0.70rem; color:#64748b; display:block;'>en el archivo cargado</span></div>" +
                    "<div style='background:#ffffff; border:1px solid #bbf7d0; border-radius:6px; padding:8px 12px; border-left:4px solid #16a34a;'>" +
                    "<span style='font-size:0.70rem; color:#166534; font-weight:700; text-transform:uppercase; display:block;'>Períodos en Orden</span>" +
                    "<strong style='font-size:1.20rem; color:#15803d;'>{1}</strong>" +
                    "<span style='font-size:0.70rem; color:#166534; display:block;'>alimentan cadena activa</span></div>" +
                    "<div style='background:#ffffff; border:1px solid #fef08a; border-radius:6px; padding:8px 12px; border-left:4px solid #d97706;'>" +
                    "<span style='font-size:0.70rem; color:#854d0e; font-weight:700; text-transform:uppercase; display:block;'>Antecedentes Históricos</span>" +
                    "<strong style='font-size:1.20rem; color:#b45309;'>{2}</strong>" +
                    "<span style='font-size:0.70rem; color:#854d0e; display:block;'>soporte y cotejo inicial</span></div>" +
                    "<div style='background:#ffffff; border:1px solid #fecaca; border-radius:6px; padding:8px 12px; border-left:4px solid {3};'>" +
                    "<span style='font-size:0.70rem; color:#991b1b; font-weight:700; text-transform:uppercase; display:block;'>Requieren Revisión</span>" +
                    "<strong style='font-size:1.20rem; color:#b91c1c;'>{4}</strong>" +
                    "<span style='font-size:0.70rem; color:#991b1b; display:block;'>certeza probable o ambígua</span></div>" +
                    "</div>",
                    totalCuentas,
                    totalPeriodosEnOrden,
                    totalPeriodosAntecedentes,
                    cuentasRevision > 0 ? "#dc2626" : "#cbd5e1",
                    cuentasRevision);
            }

            // 2. Guía Visual de Certeza y Rango
            if (litGuiaCertezaYRango != null)
            {
                litGuiaCertezaYRango.Text =
                    "<div style='background:#f8fafc; border:1px solid #cbd5e1; border-radius:6px; padding:10px 14px; margin-bottom:12px; font-size:0.77rem;'>" +
                    "<div style='display:flex; flex-wrap:wrap; gap:16px;'>" +
                    "<div style='flex:1; min-width:300px;'>" +
                    "<strong style='color:#0369a1; display:flex; align-items:center; gap:6px; margin-bottom:4px;'>" +
                    "<i class='fa fa-info-circle'></i> Criterio de Certeza en Homologación:</strong>" +
                    "<p style='color:#475569; margin:0 0 6px 0; line-height:1.35;'>" +
                    "<em>Aclaración obligatoria:</em> La certeza evalúa <strong>únicamente la correspondencia de código y nombre contable</strong> con el rubro del SRI. " +
                    "<strong>No certifica la validez del saldo contable ni la conciliación</strong>, la cual se audita en la Hoja 3.</p>" +
                    "<div style='display:flex; flex-direction:column; gap:3px;'>" +
                    "<div><span style='background:#dcfce7; color:#15803d; font-weight:700; padding:1px 6px; border-radius:3px;'>Inequívoca</span> Coincidencia clara de código/nombre con el rubro.</div>" +
                    "<div><span style='background:#e0f2fe; color:#0369a1; font-weight:700; padding:1px 6px; border-radius:3px;'>Probable</span> Coincidencia parcial; el asesor debe revisar la asignación.</div>" +
                    "<div><span style='background:#fee2e2; color:#b91c1c; font-weight:700; padding:1px 6px; border-radius:3px;'>Ambígua</span> Sin identificación segura; asignación manual obligatoria.</div>" +
                    "</div></div>" +
                    "<div style='flex:1; min-width:300px; border-left:1px solid #e2e8f0; padding-left:14px;'>" +
                    "<strong style='color:#0f766e; display:flex; align-items:center; gap:6px; margin-bottom:4px;'>" +
                    "<i class='fa fa-calendar'></i> Clasificación Temporal del Rango:</strong>" +
                    "<div style='display:flex; flex-direction:column; gap:4px; margin-top:4px;'>" +
                    "<div><span style='background:#dcfce7; color:#16a34a; font-weight:700; padding:1px 6px; border-radius:3px;'>EN RANGO</span> Movimientos de meses con Formulario 104 incorporado. Alimentan la liquidación activa.</div>" +
                    "<div><span style='background:#fef3c7; color:#d97706; font-weight:700; padding:1px 6px; border-radius:3px;'>ANTECEDENTE</span> Movimientos anteriores al primer 104 incorporado. Soporte histórico que no altera la cadena activa (verificable en saldo inicial).</div>" +
                    "<div><span style='background:#f1f5f9; color:#64748b; font-weight:700; padding:1px 6px; border-radius:3px;'>FUERA DE RANGO</span> Meses sin Formulario 104 incorporado; no intervienen en el cálculo.</div>" +
                    "</div></div></div></div>";
            }

            // 3. Impacto de Confirmación
            if (litConfirmacionImpacto != null)
            {
                string alertaTemporal = (totalPeriodosEnOrden == 0 && _periodosDeclarados != null && _periodosDeclarados.Count > 0)
                    ? "<div style='margin-top:8px; padding:8px 10px; background:#fffbeb; border:1px solid #f59e0b; border-radius:4px; color:#92400e;'><strong><i class='fa fa-exclamation-triangle'></i> Alerta de Pertinencia Temporal:</strong> Ninguno de los períodos extraídos del mayor coincide con los períodos vigentes de Formulario 104 de esta orden. Valide el ejercicio fiscal antes de confirmar; estos movimientos no alterarán la liquidación activa.</div>"
                    : "";

                litConfirmacionImpacto.Text = string.Format(
                    "<div style='background:#ecfdf5; border:1px solid #a7f3d0; border-radius:6px; padding:10px 14px; margin-bottom:12px; font-size:0.77rem; color:#065f46;'>" +
                    "<strong><i class='fa fa-check-circle'></i> Impacto de la Confirmación:</strong>" +
                    "<ul style='margin:4px 0 0 16px; padding:0; line-height:1.4;'>" +
                    "<li><strong>Cadena Activa (Hojas 1, 2 y 3):</strong> Los movimientos de los <strong>{0} período(s) en orden</strong> alimentarán directamente las columnas MAYOR de IVA Ventas (Fila 10), IVA Compras (Fila 11), Retenciones del mes (Fila 15) y Saldo Acumulado (Fila 16).</li>" +
                    "<li><strong>Soporte Histórico (Antecedentes):</strong> Los <strong>{1} período(s) antecedentes</strong> quedarán registrados como respaldo documental sin contaminar la liquidación ni modificar declaraciones del período.</li>" +
                    "</ul>{2}</div>",
                    totalPeriodosEnOrden,
                    totalPeriodosAntecedentes,
                    alertaTemporal);
            }

            // Renderizar tabla de cuentas detectadas organizadas por período mensual
            var sb = new StringBuilder();

            string[] rValores = {
                "",
                TipoMayorContable.RetencionesIva,
                TipoMayorContable.IvaVentas,
                TipoMayorContable.IvaCompras,
                TipoMayorContable.CreditoAdquisiciones,
                TipoMayorContable.CreditoRetenciones,
                "IGNORAR"
            };
            string[] rNombres = {
                "-- Seleccione Rubro --",
                "1. Retenciones IVA (Fila 15)",
                "2. IVA Ventas - Débito (Fila 10)",
                "3. IVA Compras - Crédito (Fila 11)",
                "4. Crédito Adquisiciones (Fila 16)",
                "5. Crédito Retenciones (Fila 16)",
                "× Ignorar esta cuenta"
            };

            var movimientosPreview = preview.CuentasDetectadas
                .Where(x => x.MovimientosMensuales != null)
                .SelectMany(x => x.MovimientosMensuales)
                .Select(m => Tuple.Create(m.Anio, m.Mes));
            var bloquesMes = ConstruirBloquesMesesMayores(ObtenerPeriodosFiscalesVentaActual(), movimientosPreview);
            var indicesConName = new HashSet<int>();

            foreach (var b in bloquesMes)
            {
                var cuentasMes = preview.CuentasDetectadas
                    .Where(c => c.MovimientosMensuales != null && c.MovimientosMensuales.Any(m => m.Anio == b.Anio && m.Mes == b.Mes))
                    .ToList();
                string rangoMes = ClasificarRangoPeriodo(b.Anio, b.Mes);

                sb.Append("<details class='aa-mayor-mes-bloque' open='open'>");
                sb.AppendFormat(
                    "<summary style='padding:8px 12px; background:#f8fafc; cursor:pointer; font-weight:700; font-size:0.82rem; color:#0f172a; display:flex; align-items:center; justify-content:space-between; border-bottom:1px solid #e2e8f0;'>" +
                    "<span><i class='fa fa-calendar-o'></i> {0} &nbsp;{1}</span>" +
                    "<span style='font-size:0.75rem; font-weight:600; color:#475569;'>{2} cuenta(s)</span></summary>",
                    HttpUtility.HtmlEncode(b.NombreMes),
                    ObtenerEtiquetaRangoBadge(rangoMes),
                    cuentasMes.Count);

                AppendEncabezadoTablaMayorMensual(sb);
                if (cuentasMes.Count == 0)
                {
                    sb.Append("<tr><td colspan='9' style='padding:8px 10px; text-align:center; color:#64748b; font-size:0.76rem;'>Sin cuentas contables detectadas para este período.</td></tr>");
                }
                else
                {
                    for (int i = 0; i < cuentasMes.Count; i++)
                    {
                        var c = cuentasMes[i];
                        var movsMes = c.MovimientosMensuales.Where(m => m.Anio == b.Anio && m.Mes == b.Mes).ToList();
                        decimal debMes = movsMes.Sum(m => m.Debitos);
                        decimal credMes = movsMes.Sum(m => m.Creditos);
                        decimal salMes = movsMes.Last().SaldoFinal;
                        bool emitirName = indicesConName.Add(c.Indice);

                        AppendFilaCuentaPreview(sb, i + 1, c, rValores, rNombres,
                            movsMes.Count, string.Format("{0:D2}/{1}", b.Mes, b.Anio),
                            debMes, credMes, salMes, ObtenerEtiquetaRangoBadge(rangoMes), emitirName);
                    }
                }
                sb.Append("</tbody></table></div></details>");
            }

            var sinPeriodoMensual = preview.CuentasDetectadas
                .Where(c => c.MovimientosMensuales == null || c.MovimientosMensuales.Count == 0)
                .ToList();
            if (sinPeriodoMensual.Count > 0)
            {
                sb.Append("<details class='aa-mayor-mes-bloque' open='open'>");
                sb.AppendFormat(
                    "<summary style='padding:8px 12px; background:#f8fafc; cursor:pointer; font-weight:700; font-size:0.82rem; color:#0f172a; display:flex; align-items:center; justify-content:space-between; border-bottom:1px solid #e2e8f0;'>" +
                    "<span><i class='fa fa-calendar-o'></i> SIN PERÍODO MENSUAL DETECTADO</span>" +
                    "<span style='font-size:0.75rem; font-weight:600; color:#475569;'>{0} cuenta(s)</span></summary>",
                    sinPeriodoMensual.Count);
                AppendEncabezadoTablaMayorMensual(sb);
                for (int i = 0; i < sinPeriodoMensual.Count; i++)
                {
                    var c = sinPeriodoMensual[i];
                    bool emitirName = indicesConName.Add(c.Indice);
                    AppendFilaCuentaPreview(sb, i + 1, c, rValores, rNombres,
                        c.CantidadPeriodos, c.PeriodosResumen ?? "-",
                        c.TotalDebitos, c.TotalCreditos, c.SaldoFinal,
                        "<span style='background:#f1f5f9; color:#64748b; font-weight:700; padding:2px 6px; border-radius:4px; font-size:0.70rem;'>POR VERIFICAR</span>",
                        emitirName);
                }
                sb.Append("</tbody></table></div></details>");
            }

            if (litTablaCuentasPreview != null) litTablaCuentasPreview.Text = sb.ToString();
            if (pnlPreviewMayor != null) pnlPreviewMayor.Visible = true;

            lblMensajeMayor.Text = string.Format("Se detectaron {0} cuenta(s) en el archivo '{1}' ({2}). Revise la homologación propuesta y presione 'Confirmar e Incorporar'.",
                preview.CuentasDetectadas.Count, HttpUtility.HtmlEncode(preview.NombreArchivo), HttpUtility.HtmlEncode(preview.TipoDocumentoDetalle ?? preview.FormatoDetectado));
            lblMensajeMayor.ForeColor = Color.FromArgb(3, 105, 161);
        }

        private static void AppendEncabezadoTablaMayorMensual(StringBuilder sb)
        {
            sb.Append("<div class='aa-mayor-table-scroll'>");
            sb.Append("<table class='aa-excel-table' style='font-size:0.80rem;'>");
            sb.Append("<thead><tr style='background:#f1f5f9; text-align:left;'>");
            sb.Append("<th style='padding:6px 8px; width:35px;'>#</th>");
            sb.Append("<th style='padding:6px 8px;'>Código y Nombre de Cuenta</th>");
            sb.Append("<th style='padding:6px 8px; width:250px;'>Rubro Contable (Homologación)</th>");
            sb.Append("<th style='padding:6px 8px; width:130px;'>Certeza</th>");
            sb.Append("<th style='padding:6px 8px; text-align:center;'>Períodos</th>");
            sb.Append("<th style='padding:6px 8px; text-align:right;'>Total Débitos</th>");
            sb.Append("<th style='padding:6px 8px; text-align:right;'>Total Créditos</th>");
            sb.Append("<th style='padding:6px 8px; text-align:right;'>Saldo Final</th>");
            sb.Append("<th style='padding:6px 8px; text-align:center;'>Rango</th>");
            sb.Append("</tr></thead><tbody>");
        }

        private static void AppendFilaCuentaPreview(
            StringBuilder sb,
            int ordinal,
            ArrastreMayorCuentaDetectadaDto c,
            string[] rValores,
            string[] rNombres,
            int cantPeriodos,
            string periodosTexto,
            decimal totalDebitos,
            decimal totalCreditos,
            decimal saldoFinal,
            string badgeRangoHtml,
            bool emitirName)
        {
            string badgeColor = "#15803d";
            string badgeBg = "#dcfce7";
            string badgeText = "Inequívoca";
            if (c.NivelCerteza == "PROBABLE")
            {
                badgeColor = "#0369a1";
                badgeBg = "#e0f2fe";
                badgeText = "Probable";
            }
            else if (c.NivelCerteza == "AMBIGUA")
            {
                badgeColor = "#b91c1c";
                badgeBg = "#fee2e2";
                badgeText = "Ambigua";
            }
            else if (c.NivelCerteza == "NO_IDENTIFICADA")
            {
                badgeColor = "#475569";
                badgeBg = "#e2e8f0";
                badgeText = "No identificada";
            }

            sb.Append("<tr>");
            sb.AppendFormat("<td style='padding:6px 8px;'>{0}</td>", ordinal);
            sb.AppendFormat("<td style='padding:6px 8px;'><strong>{0}</strong><br/><span style='color:#64748b; font-size:0.75rem;'>{1}</span></td>",
                HttpUtility.HtmlEncode(c.CodigoCuenta),
                HttpUtility.HtmlEncode(c.NombreCuenta));

            string rubroActual = c.RubroConfirmado ?? c.RubroSugerido ?? "";
            string attrSelect = emitirName
                ? string.Format("name='rubro_cuenta_{0}' data-cta-idx='{0}'", c.Indice)
                : string.Format("data-sync-cta='{0}'", c.Indice);
            sb.Append("<td style='padding:6px 8px;'>");
            sb.AppendFormat("<select {0} onchange='sincronizarRubroCuenta(this)' class='form-control form-control-sm' style='font-size:0.78rem; height:28px;'>", attrSelect);
            for (int r = 0; r < rValores.Length; r++)
            {
                string sel = (rValores[r] == rubroActual) ? " selected='selected'" : "";
                sb.AppendFormat("<option value='{0}'{1}>{2}</option>", rValores[r], sel, rNombres[r]);
            }
            sb.Append("</select></td>");

            string obsAud = !string.IsNullOrWhiteSpace(c.ObservacionesAuditoria)
                ? string.Format("<br/><small style='color:#0369a1;'>{0}</small>", HttpUtility.HtmlEncode(c.ObservacionesAuditoria))
                : "";
            sb.AppendFormat("<td style='padding:6px 8px;'><span style='background:{0}; color:{1}; padding:2px 8px; border-radius:12px; font-size:0.72rem; font-weight:600;'>{2}</span><br/><small style='color:#64748b;'>{3}</small>{4}</td>",
                badgeBg, badgeColor, badgeText, HttpUtility.HtmlEncode(c.JustificacionCerteza), obsAud);
            sb.AppendFormat("<td style='padding:6px 8px; text-align:center;'>{0}<br/><span style='color:#64748b; font-size:0.72rem;'>{1}</span></td>",
                cantPeriodos, HttpUtility.HtmlEncode(periodosTexto));
            sb.AppendFormat("<td style='padding:6px 8px; text-align:right;'>${0:N2}</td>", totalDebitos);
            sb.AppendFormat("<td style='padding:6px 8px; text-align:right;'>${0:N2}</td>", totalCreditos);
            sb.AppendFormat("<td style='padding:6px 8px; text-align:right; font-weight:600;'>${0:N2}</td>", saldoFinal);
            sb.AppendFormat("<td style='padding:6px 8px; text-align:center;'>{0}</td>", badgeRangoHtml);
            sb.Append("</tr>");
        }

        protected void btnConfirmarIncorporarMayor_Click(object sender, EventArgs e)
        {
            if (EsIvaNaturales && ObligacionContableVenta == false)
                return;

            try
            {
                int targetId = TargetOrdenId;
                if (targetId <= 0)
                {
                    MostrarMensajeRevisionComprobantes("El trámite actual (Venta #" + VentaId + ") no cuenta con una Orden de Devolución asociada en GTORDENESDEVOLUCIONES. Se requiere una Orden para registrar comprobantes.", Color.FromArgb(185, 28, 28), true);
                    return;
                }
                int usuarioId = ObtenerUsuarioActualId();
                string key = "Mayor_Preview_" + targetId;
                var preview = Session[key] as ArrastreMayorPreviewResultadoDto;

                if (preview == null || preview.CuentasDetectadas == null || preview.CuentasDetectadas.Count == 0)
                {
                    lblMensajeMayor.Text = "La sesión de vista previa expiró o no es válida. Por favor vuelva a seleccionar y cargar el archivo.";
                    lblMensajeMayor.ForeColor = Color.FromArgb(185, 28, 28);
                    if (pnlPreviewMayor != null) pnlPreviewMayor.Visible = false;
                    return;
                }

                var repo = new ArrastreIvaRepository();
                int cuentasIncorporadas = 0;
                int totalIncorporados = 0;
                int totalDupArchivo = 0;
                int totalDupAsiento = 0;
                int totalRevision = 0;
                var conflictosDetalle = new List<string>();
                var periodosAfectados = new HashSet<int>();
                var resumenesFallback = new List<ArrastreCuentaMayorDto>();

                foreach (var cta in preview.CuentasDetectadas)
                {
                    string formKey = "rubro_cuenta_" + cta.Indice;
                    string rubroElegido = Request.Form[formKey];
                    if (rubroElegido == null)
                        rubroElegido = cta.RubroConfirmado ?? cta.RubroSugerido;

                    if (rubroElegido == "IGNORAR" || string.IsNullOrEmpty(rubroElegido))
                        continue;

                    cuentasIncorporadas++;
                    foreach (var m in cta.MovimientosMensuales)
                    {
                        m.TipoMayor = rubroElegido;
                        periodosAfectados.Add(m.Anio * 100 + m.Mes);
                    }

                    if (cta.MovimientosClasificados != null && cta.MovimientosClasificados.Count > 0)
                    {
                        foreach (var mc in cta.MovimientosClasificados)
                        {
                            mc.TipoMayor = rubroElegido;
                            if (string.IsNullOrWhiteSpace(mc.ArchivoOrigen))
                                mc.ArchivoOrigen = !string.IsNullOrWhiteSpace(cta.ArchivoOrigen) ? cta.ArchivoOrigen : preview.NombreArchivo;
                            if (mc.Fecha != DateTime.MinValue)
                                periodosAfectados.Add(mc.Fecha.Year * 100 + mc.Fecha.Month);
                            else if (mc.Anio > 0 && mc.Mes > 0)
                                periodosAfectados.Add(mc.Anio * 100 + mc.Mes);
                        }

                        var incRes = repo.IncorporarMovimientosMayor(
                            targetId,
                            cta.MovimientosClasificados,
                            cta.EsAuxiliarRetenciones,
                            true,
                            usuarioId);

                        totalIncorporados += incRes.Incorporados;
                        totalDupArchivo += incRes.OmitidosDuplicadoArchivo;
                        totalDupAsiento += incRes.OmitidosDuplicadoAsiento;
                        totalRevision += incRes.EnviadosRevision;
                        if (incRes.DetallesRevision != null && incRes.DetallesRevision.Count > 0)
                            conflictosDetalle.AddRange(incRes.DetallesRevision);
                    }
                    else
                    {
                        resumenesFallback.AddRange(cta.MovimientosMensuales);
                    }
                }

                if (cuentasIncorporadas == 0)
                {
                    lblMensajeMayor.Text = "No se seleccionó ninguna cuenta para incorporar.";
                    lblMensajeMayor.ForeColor = Color.FromArgb(185, 28, 28);
                    return;
                }

                if (resumenesFallback.Count > 0)
                {
                    repo.GuardarMayores(targetId, resumenesFallback, usuarioId);
                    totalIncorporados += resumenesFallback.Count;
                }

                // Recalcular Hojas 1, 2 y 3 desde el consolidado completo de la orden (sin perder cargas previas)
                var consolidadosOrden = repo.ObtenerMayores(targetId) ?? new List<ArrastreCuentaMayorDto>();
                var periodos = repo.ObtenerPeriodos(targetId) ?? new List<ArrastrePeriodoDto>();
                foreach (var p in periodos)
                {
                    var filasPeriodo = consolidadosOrden.Where(c => c.Anio == p.Anio && c.Mes == p.Mes).ToList();
                    if (filasPeriodo.Count == 0) continue;

                    if (filasPeriodo.Any(x => x.TipoMayor == TipoMayorContable.RetencionesIva))
                    {
                        p.MayorRetenciones = filasPeriodo
                            .Where(x => x.TipoMayor == TipoMayorContable.RetencionesIva)
                            .Sum(x => x.Debitos);
                    }
                    if (filasPeriodo.Any(x => x.TipoMayor == TipoMayorContable.IvaVentas))
                    {
                        p.MayorDebitoVentas = filasPeriodo
                            .Where(x => x.TipoMayor == TipoMayorContable.IvaVentas)
                            .Sum(x => x.Creditos > 0 ? x.Creditos : (x.Debitos > 0 ? x.Debitos : x.SaldoFinal));
                    }
                    if (filasPeriodo.Any(x => x.TipoMayor == TipoMayorContable.IvaCompras))
                    {
                        p.MayorCreditoCompras = filasPeriodo
                            .Where(x => x.TipoMayor == TipoMayorContable.IvaCompras)
                            .Sum(x => x.Debitos);
                    }
                    if (filasPeriodo.Any(x => x.TipoMayor == TipoMayorContable.CreditoRetenciones || x.TipoMayor == TipoMayorContable.CreditoAdquisiciones))
                    {
                        p.MayorSaldoFinal = filasPeriodo
                            .Where(x => x.TipoMayor == TipoMayorContable.CreditoRetenciones || x.TipoMayor == TipoMayorContable.CreditoAdquisiciones)
                            .Sum(x => x.SaldoFinal);
                    }
                }
                repo.GuardarPeriodos(targetId, periodos, usuarioId);

                // Limpiar sesión de vista previa y ocultar panel
                Session.Remove(key);
                if (pnlPreviewMayor != null) pnlPreviewMayor.Visible = false;

                int periodosEnRango = consolidadosOrden.Where(m => EsPeriodoEnRango(m.Anio, m.Mes)).Select(m => m.Anio * 100 + m.Mes).Distinct().Count();
                int periodosHistoricos = consolidadosOrden.Where(m => !EsPeriodoEnRango(m.Anio, m.Mes)).Select(m => m.Anio * 100 + m.Mes).Distinct().Count();
                int totalOmitidosDup = totalDupArchivo + totalDupAsiento;

                string msgDup = totalOmitidosDup > 0
                    ? string.Format(" | Omitidos por duplicidad: {0} (archivo: {1}, asiento/movimiento: {2})", totalOmitidosDup, totalDupArchivo, totalDupAsiento)
                    : "";
                string msgConflicto = totalRevision > 0
                    ? string.Format(" | Enviados a revisión por conflicto (existentes conservados sin sobrescribir): {0} — {1}", totalRevision, string.Join("; ", conflictosDetalle.Take(5)))
                    : "";

                lblMensajeMayor.Text = string.Format(
                    "Mayor contable acumulado: {0} cuenta(s) procesadas, {1} movimiento(s) nuevo(s) incorporados. Consolidado actual en orden: {2} período(s) en rango{3}{4}{5}",
                    cuentasIncorporadas,
                    totalIncorporados,
                    periodosEnRango,
                    periodosHistoricos > 0 ? string.Format(" + {0} histórico(s)", periodosHistoricos) : "",
                    msgDup,
                    msgConflicto);
                lblMensajeMayor.ForeColor = totalRevision > 0 ? Color.FromArgb(180, 83, 9) : Color.FromArgb(22, 101, 52);

                CargarMayores();
                CargarCadenaYConciliacion();
                ActualizarEstadoEtapas(targetId, AplicaCriterioContable);
            }
            catch (Exception ex)
            {
                lblMensajeMayor.Text = "Error al incorporar mayor contable: " + ex.Message;
                lblMensajeMayor.ForeColor = Color.FromArgb(185, 28, 28);
                MostrarError("Error al incorporar mayor contable: " + ex.Message);
            }
        }

        protected void btnDescartarPreviewMayor_Click(object sender, EventArgs e)
        {
            Session.Remove("Mayor_Preview_" + TargetOrdenId);
            if (pnlPreviewMayor != null) pnlPreviewMayor.Visible = false;
            lblMensajeMayor.Text = "Vista previa del mayor descartada.";
            lblMensajeMayor.ForeColor = Color.FromArgb(100, 116, 139);
        }

        #endregion

        #region Pestaña 3: Conciliar y Calcular (Cadena)

        private void CargarCadenaYConciliacion()
        {
            try
            {
                var resultado = ObtenerResultadoCalculo();
                var periodosValidos = resultado.Periodos;

                if (periodosValidos.Count == 0)
                {
                    if (pnlSinCadena != null) pnlSinCadena.Visible = true;
                    if (pnlCadenaConDatos != null) pnlCadenaConDatos.Visible = false;
                    if (lblSinCadenaMensaje != null)
                    {
                        lblSinCadenaMensaje.Text = "No existen declaraciones de Formulario 104 cargadas. Incorpore un documento en 1. INGRESO para generar los meses del análisis.";
                    }
                    if (rptCadenaPeriodos != null)
                    {
                        rptCadenaPeriodos.DataSource = null;
                        rptCadenaPeriodos.DataBind();
                    }
                    if (rptConciliacionDetalle != null)
                    {
                        rptConciliacionDetalle.DataSource = null;
                        rptConciliacionDetalle.DataBind();
                    }
                    return;
                }

                if (pnlSinCadena != null) pnlSinCadena.Visible = false;
                if (pnlCadenaConDatos != null) pnlCadenaConDatos.Visible = true;

                if (rptCadenaPeriodos != null)
                {
                    rptCadenaPeriodos.DataSource = resultado.Periodos;
                    rptCadenaPeriodos.DataBind();
                }

                ActualizarBannerCriterioContableHoja6(resultado);
                CargarValidacionesPeriodo(resultado);
            }
            catch (Exception ex)
            {
                MostrarError("Error al calcular la cadena y conciliación: " + ex.Message);
            }
        }

        private void CargarValidacionesPeriodo(CalculoCadenaResultado resultado)
        {
            // Aplanar lista de rubros de conciliación para la grilla
            if (rptConciliacionDetalle != null && resultado.Conciliaciones != null)
            {
                var filasConciliacion = new List<object>();
                foreach (var cp in resultado.Conciliaciones)
                {
                    foreach (var rubro in cp.Rubros)
                    {
                        filasConciliacion.Add(new
                        {
                            NombrePeriodo = cp.NombrePeriodo,
                            Rubro = rubro.Rubro,
                            CodigoCuentaContable = rubro.CodigoCuentaContable,
                            NombreCuentaContable = rubro.NombreCuentaContable,
                            ValorDeclarado = rubro.ValorDeclarado,
                            ValorLevantadoSri = rubro.ValorLevantadoSri,
                            ValorMayor = rubro.ValorMayor,
                            DiferenciaDeclaradoVsMayor = rubro.DiferenciaDeclaradoVsMayor,
                            DiferenciaDeclaradoVsLevantado = rubro.DiferenciaDeclaradoVsLevantado,
                            DiferenciaLevantadoVsMayor = rubro.DiferenciaLevantadoVsMayor,
                            EstadoConciliacion = rubro.EstadoConciliacion,
                            OrigenFuente = rubro.OrigenFuente,
                            MayorCargado = rubro.MayorCargado
                        });
                    }
                }
                rptConciliacionDetalle.DataSource = filasConciliacion;
                rptConciliacionDetalle.DataBind();

                // Cargar selector de períodos para validación del asesor
                if (ddlPeriodoValidar != null)
                {
                    ddlPeriodoValidar.Items.Clear();
                    foreach (var cp in resultado.Conciliaciones)
                    {
                        string itemText = string.Format("{0} ({1})", cp.NombrePeriodo, cp.EstadoGlobalPeriodo);
                        string itemVal = string.Format("{0}_{1}", cp.PeriodoAnio, cp.PeriodoMes);
                        ddlPeriodoValidar.Items.Add(new ListItem(itemText, itemVal));
                    }
                }
            }
        }

        private CalculoCadenaResultado ObtenerResultadoCalculo()
        {
            return ObtenerResultadoCalculo(AplicaCriterioContable);
        }

        private CalculoCadenaResultado ObtenerResultadoCalculo(bool obligado)
        {
            var repo = new ArrastreIvaRepository();
            int targetId = TargetOrdenId;
            var todos = repo.ObtenerPeriodos(targetId) ?? new List<ArrastrePeriodoDto>();
            var enRango = todos.OrderBy(p => p.Anio).ThenBy(p => p.Mes).ToList();

            for (int i = 0; i < enRango.Count; i++)
                enRango[i].NumeroPeriodoSecuencia = i + 1;

            var comps = repo.ObtenerComprobantes(targetId);
            var mayores = repo.ObtenerMayores(targetId);
            var concils = repo.ObtenerConciliaciones(targetId);

            decimal saldoInicialAdq = enRango.Count > 0 ? enRango[0].Dec605 : 0.00m;
            decimal saldoInicialRet = enRango.Count > 0 ? enRango[0].Dec606 : 0.00m;

            var calc = new ArrastreIvaCalculatorService();
            return calc.ProcesarCadena(enRango, comps, mayores, concils, saldoInicialAdq, saldoInicialRet, obligado, DateTime.Today);
        }

        private void ActualizarBannerCriterioContableHoja6(CalculoCadenaResultado resultadoActual)
        {
            if (pnlEstadoCriterioContable == null || litEstadoCriterioContable == null) return;
            if (EsIvaNaturales)
            {
                pnlEstadoCriterioContable.Visible = false;
                return;
            }

            bool activo = AplicaCriterioContable;
            int periodosConImpacto = 0;
            if (resultadoActual != null && resultadoActual.Periodos != null && resultadoActual.Periodos.Count > 0)
            {
                var alterno = ObtenerResultadoCalculo(!activo);
                if (alterno != null && alterno.Periodos != null && alterno.Periodos.Count == resultadoActual.Periodos.Count)
                {
                    for (int i = 0; i < resultadoActual.Periodos.Count; i++)
                    {
                        var a = resultadoActual.Periodos[i];
                        var b = alterno.Periodos[i];
                        if (a.BaseDebitoAjustado != b.BaseDebitoAjustado ||
                            a.BaseCreditoAjustado != b.BaseCreditoAjustado ||
                            a.RetencionAuditada != b.RetencionAuditada ||
                            a.SaldoProxAdquisicionesAjustado != b.SaldoProxAdquisicionesAjustado ||
                            a.SaldoProxRetencionesAjustado != b.SaldoProxRetencionesAjustado ||
                            a.SubtotalPagarAjustado != b.SubtotalPagarAjustado)
                        {
                            periodosConImpacto++;
                        }
                    }
                }
            }

            pnlEstadoCriterioContable.Visible = true;
            string estadoTexto = activo
                ? "<strong>Criterio Contable de Sociedades ACTIVO:</strong> Se cotejan los Mayores Contables (Ventas, Compras y Retenciones) contra el Formulario 104 aplicando criterio prudencial sobre los fondos separados 615 y 617."
                : "<strong>Criterio Contable de Sociedades INACTIVO:</strong> Se omite el ajuste por Mayores Contables; el cálculo usa únicamente Formulario 104 declarado y comprobantes físicos aprobados, manteniendo separados los fondos 615 y 617.";

            string impactoTexto = periodosConImpacto > 0
                ? string.Format(" <strong>Impacto en esta orden:</strong> {0} período(s) presentan variación numérica entre ambos criterios.", periodosConImpacto)
                : " <strong>Sin variación numérica actual:</strong> No existen mayores contables cargados con diferencia desfavorable frente al Formulario 104, por lo que los valores de la tabla coinciden en ambos modos.";

            litEstadoCriterioContable.Text = "<i class='fa fa-info-circle' style='margin-right:6px;'></i>" + estadoTexto + impactoTexto;
        }

        private void CargarHojaIngreso()
        {
            try
            {
                var res = ObtenerResultadoCalculo();
                var periodosAMostrar = res.Periodos != null ? new List<ArrastrePeriodoDto>(res.Periodos) : new List<ArrastrePeriodoDto>();

                // Si hay una declaración pendiente de confirmación (vista previa activa), fusionarla en memoria
                var listaPendiente = (Session["Arrastre104_Pendiente_" + TargetOrdenId] ?? Session["Arrastre104_Pendiente"] ?? ViewState["Arrastre104_Pendiente"]) as List<ArrastrePeriodoDto>;
                if (listaPendiente != null && listaPendiente.Count > 0)
                {
                    foreach (var extraido in listaPendiente)
                    {
                        var exist = periodosAMostrar.FirstOrDefault(p => p.EsMismoPeriodoDeclaracion(extraido));
                        if (exist != null)
                        {
                            CopiarValoresDeclaracion(extraido, exist);
                            exist.EsPendienteConfirmacion = true;
                        }
                        else
                        {
                            extraido.EsPendienteConfirmacion = true;
                            if (extraido.BaseDebitoAjustado <= 0 && extraido.Dec482 > 0) extraido.BaseDebitoAjustado = extraido.Dec482;
                            if (extraido.BaseCreditoAjustado <= 0 && extraido.Dec564 > 0) extraido.BaseCreditoAjustado = extraido.Dec564;
                            if (extraido.ImpuestoCausadoAjustado <= 0 && extraido.Dec601 > 0) extraido.ImpuestoCausadoAjustado = extraido.Dec601;
                            if (extraido.CreditoMesAjustado <= 0 && extraido.Dec602 > 0) extraido.CreditoMesAjustado = extraido.Dec602;
                            if (extraido.SaldoProxAdquisicionesAjustado <= 0 && extraido.Dec615 > 0) extraido.SaldoProxAdquisicionesAjustado = extraido.Dec615;
                            if (extraido.SaldoProxRetencionesAjustado <= 0 && extraido.Dec617 > 0) extraido.SaldoProxRetencionesAjustado = extraido.Dec617;
                            if (extraido.SubtotalPagarAjustado <= 0 && extraido.Dec620 > 0) extraido.SubtotalPagarAjustado = extraido.Dec620;
                            periodosAMostrar.Add(extraido);
                        }
                    }
                    periodosAMostrar = periodosAMostrar
                        .OrderBy(p => p.Anio)
                        .ThenBy(p => p.MesInicioCobertura)
                        .ThenBy(p => p.EsPeriodicidadSemestral ? 1 : 0)
                        .ToList();
                }

                bool tienePeriodos = periodosAMostrar.Count > 0;
                if (pnlSinDeclaraciones104 != null)
                    pnlSinDeclaraciones104.Visible = !tienePeriodos;

                if (tblIngresoDeclaraciones != null)
                    tblIngresoDeclaraciones.Visible = tienePeriodos;

                if (litMatrizIngresoHorizontal != null)
                {
                    litMatrizIngresoHorizontal.Text = tienePeriodos
                        ? RenderizarMatrizIngresoHorizontal(periodosAMostrar)
                        : string.Empty;
                }

                if (lblPeriodoRangoGuia != null)
                {
                    lblPeriodoRangoGuia.Text = "Los meses se generan a partir de los períodos presentes en los documentos 104 incorporados.";
                }
            }
            catch (Exception ex)
            {
                MostrarError("Error al cargar la Hoja 1 (Ingreso): " + ex.Message);
            }
        }

        private void CopiarValoresDeclaracion(ArrastrePeriodoDto origen, ArrastrePeriodoDto destino)
        {
            if (origen == null || destino == null) return;
            if (!string.IsNullOrEmpty(origen.NumeroFormularioSRI)) destino.NumeroFormularioSRI = origen.NumeroFormularioSRI;
            if (!string.IsNullOrEmpty(origen.TipoDeclaracion)) destino.TipoDeclaracion = origen.TipoDeclaracion;
            if (!string.IsNullOrEmpty(origen.RucContribuyente)) destino.RucContribuyente = origen.RucContribuyente;
            if (!string.IsNullOrEmpty(origen.RazonSocialContribuyente)) destino.RazonSocialContribuyente = origen.RazonSocialContribuyente;
            if (!string.IsNullOrEmpty(origen.EstadoDeclaracion)) destino.EstadoDeclaracion = origen.EstadoDeclaracion;
            if (!string.IsNullOrEmpty(origen.ArchivoOrigen)) destino.ArchivoOrigen = origen.ArchivoOrigen;
            if (!string.IsNullOrEmpty(origen.DetalleCasillasJson)) destino.DetalleCasillasJson = origen.DetalleCasillasJson;
            if (origen.FechaPresentacionSRI.HasValue) destino.FechaPresentacionSRI = origen.FechaPresentacionSRI;
            if (origen.PaginasProcesadas > 0) destino.PaginasProcesadas = origen.PaginasProcesadas;

            destino.Dec411 = origen.Dec411;
            destino.Dec419 = origen.Dec419;
            destino.Dec482 = origen.Dec482;
            destino.Dec499 = origen.Dec499;
            destino.Dec510 = origen.Dec510;
            destino.Dec519 = origen.Dec519;
            destino.Dec563 = origen.Dec563;
            destino.Dec564 = origen.Dec564;
            destino.Dec601 = origen.Dec601;
            destino.Dec602 = origen.Dec602;
            destino.Dec605 = origen.Dec605;
            destino.Dec606 = origen.Dec606;
            destino.Dec609 = origen.Dec609;
            destino.Dec613 = origen.Dec613;
            destino.Dec615 = origen.Dec615;
            destino.Dec617 = origen.Dec617;
            destino.Dec620 = origen.Dec620;

            if (destino.BaseDebitoAjustado <= 0 && origen.Dec482 > 0) destino.BaseDebitoAjustado = origen.Dec482;
            if (destino.BaseCreditoAjustado <= 0 && origen.Dec564 > 0) destino.BaseCreditoAjustado = origen.Dec564;
            if (destino.ImpuestoCausadoAjustado <= 0 && origen.Dec601 > 0) destino.ImpuestoCausadoAjustado = origen.Dec601;
            if (destino.CreditoMesAjustado <= 0 && origen.Dec602 > 0) destino.CreditoMesAjustado = origen.Dec602;
            if (destino.SaldoProxAdquisicionesAjustado <= 0 && origen.Dec615 > 0) destino.SaldoProxAdquisicionesAjustado = origen.Dec615;
            if (destino.SaldoProxRetencionesAjustado <= 0 && origen.Dec617 > 0) destino.SaldoProxRetencionesAjustado = origen.Dec617;
            if (destino.SubtotalPagarAjustado <= 0 && origen.Dec620 > 0) destino.SubtotalPagarAjustado = origen.Dec620;
        }

        private class FilaMatrizIngresoDef
        {
            public string Concepto { get; set; }
            public string CasillaNeto { get; set; }
            public bool EsNetoEditable { get; set; }
            public string CasillaImpuesto { get; set; }
            public bool EsImpuestoEditable { get; set; }
            public bool TieneDif { get; set; }
            public bool EsFilaTotal { get; set; }
            public bool EsFilaRet617 { get; set; }
            public bool EsSubtitulo { get; set; }
            public bool EsSeparador { get; set; }
            public Func<ArrastrePeriodoDto, decimal> RecalculadoSelector { get; set; }
        }

        private static List<Tuple<int, int>> ConstruirColumnasMes(List<ArrastrePeriodoDto> periodos)
        {
            return (periodos ?? new List<ArrastrePeriodoDto>())
                .Select(p => Tuple.Create(p.Anio, p.Mes))
                .Distinct().OrderBy(c => c.Item1).ThenBy(c => c.Item2).ToList();
        }

        private string RenderizarMatrizIngresoHorizontal(List<ArrastrePeriodoDto> periodos)
        {
            var columnasMes = (periodos ?? new List<ArrastrePeriodoDto>())
                .OrderBy(p => p.Anio)
                .ThenBy(p => p.MesInicioCobertura)
                .ThenBy(p => p.EsPeriodicidadSemestral ? 1 : 0)
                .ToList();
            if (columnasMes.Count == 0)
                return string.Empty;

            var sb = new StringBuilder();
            int totalCols = 1 + (columnasMes.Count * 5);

            sb.AppendLine("<table class=\"aa-matriz-table\">");

            // =========================================================================
            // THEAD - ENCABEZADOS DE 3 NIVELES
            // =========================================================================
            sb.AppendLine("<thead>");
            // Nivel 1: Meses / Semestres y Años
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <th class=\"aa-col-sticky\" style=\"border:1px solid #0a4b64; padding:10px 14px; font-weight:700;\">PERÍODO DE ANÁLISIS</th>");
            foreach (var p in columnasMes)
            {
                string etiqNom = p.EsPeriodicidadSemestral
                    ? (p.Semestre == 2 ? "SEGUNDO SEMESTRE (JUL–DIC)" : "PRIMER SEMESTRE (ENE–JUN)")
                    : new CultureInfo("es-EC").DateTimeFormat.GetMonthName(p.Mes).ToUpperInvariant();
                sb.AppendFormat("    <th colspan=\"5\" style=\"background:#0e6687; color:#fff; text-align:center; padding:9px 10px; font-weight:700; font-size:0.85rem; border:1px solid #0a4b64;\">{0}<br><span style=\"font-size:0.75rem; font-weight:600; opacity:0.9;\">{1}</span></th>\n",
                    p.Anio, etiqNom);
            }
            sb.AppendLine("  </tr>");

            // Nivel 2: Estado / Número Formulario SRI
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <th class=\"aa-col-sticky\" style=\"background:#f1f5f9; color:#475569; font-size:0.74rem; font-weight:700; border:1px solid #cbd5e1; padding:5px 14px;\">ESTADO / FORMULARIO SRI</th>");
            foreach (var p in columnasMes)
            {
                string numForm = string.IsNullOrEmpty(p.NumeroFormularioSRI) ? "Declarado" : p.NumeroFormularioSRI;
                string tipo = p.TipoDeclaracion ?? "ORIGINAL";
                string badge = p.EsPendienteConfirmacion
                    ? "<span class=\"aa-badge\" style=\"background:#fef3c7; color:#92400e; border:1px solid #f59e0b; font-size:0.65rem; margin-left:4px;\">POR CONFIRMAR</span>"
                    : "<span class=\"aa-badge aa-badge-info\" style=\"font-size:0.65rem; margin-left:4px;\">" + tipo + "</span>";
                sb.AppendFormat("    <th colspan=\"5\" style=\"background:#f8fafc; text-align:center; font-size:0.73rem; color:#475569; padding:5px 6px; border:1px solid #cbd5e1;\">Form. <strong>{0}</strong> {1}</th>\n",
                    numForm, badge);
            }
            sb.AppendLine("  </tr>");

            // Nivel 3: Subcolumnas exactas del Excel (CASILLA | VALOR NETO | CASILLA | IMPUESTO GENERADO | DIF)
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <th class=\"aa-col-sticky\" style=\"background:#e2e8f0; color:#334155; font-size:0.72rem; font-weight:700; border:1px solid #cbd5e1; padding:6px 14px;\">CONCEPTO TRIBUTARIO FORMULARIO 104</th>");
            foreach (var p in columnasMes)
            {
                sb.AppendLine("    <th style=\"background:#e0f2fe; color:#0369a1; font-size:0.68rem; font-weight:700; text-align:center; width:48px; border:1px solid #cbd5e1; padding:4px 2px;\">CASILLA</th>");
                sb.AppendLine("    <th style=\"background:#f0f9ff; color:#0c4a6e; font-size:0.68rem; font-weight:700; text-align:right; min-width:92px; border:1px solid #cbd5e1; padding:4px 6px;\">VALOR NETO</th>");
                sb.AppendLine("    <th style=\"background:#e0f2fe; color:#0369a1; font-size:0.68rem; font-weight:700; text-align:center; width:48px; border:1px solid #cbd5e1; padding:4px 2px;\">CASILLA</th>");
                sb.AppendLine("    <th style=\"background:#f0f9ff; color:#0c4a6e; font-size:0.68rem; font-weight:700; text-align:right; min-width:92px; border:1px solid #cbd5e1; padding:4px 6px;\">IMPUESTO / LIQ</th>");
                sb.AppendLine("    <th style=\"background:#dcfce7; color:#166534; font-size:0.68rem; font-weight:700; text-align:right; min-width:82px; border:1px solid #bbf7d0; padding:4px 6px;\">DIF</th>");
            }
            sb.AppendLine("  </tr>");
            sb.AppendLine("</thead>");

            // =========================================================================
            // DEFINICIÓN DE FILAS SEGÚN EL EXCEL "CADENA DE IVA CONTABILIDAD.XLSM"
            // =========================================================================
            var filas = new List<Tuple<string, FilaMatrizIngresoDef>>
            {
                // SECCIÓN 1: RESUMEN DE VENTAS Y OTRAS OPERACIONES
                Tuple.Create("SEC1", new FilaMatrizIngresoDef { Concepto = "RESUMEN DE VENTAS Y OTRAS OPERACIONES DEL PERÍODO QUE DECLARA" }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Ventas locales (excluye activos fijos) gravadas tarifa diferente de cero", CasillaNeto = "411", EsNetoEditable = true, CasillaImpuesto = "421", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.BaseDebitoAjustado }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Ventas de activos fijos gravadas tarifa diferente de cero", CasillaNeto = "412", EsNetoEditable = true, CasillaImpuesto = "422", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("422") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Ventas tarifa 0% sin derecho a crédito tributario", CasillaNeto = "413", EsNetoEditable = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Ventas tarifa 0% con derecho a crédito tributario", CasillaNeto = "415", EsNetoEditable = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Exportaciones de bienes", CasillaNeto = "417", EsNetoEditable = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Exportaciones de servicios y/o derechos", CasillaNeto = "418", EsNetoEditable = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "TOTAL VENTAS Y OTRAS OPERACIONES", CasillaNeto = "419", EsNetoEditable = false, CasillaImpuesto = "429", EsImpuestoEditable = false, EsFilaTotal = true }),

                // Separador
                Tuple.Create("SEP", new FilaMatrizIngresoDef { EsSeparador = true }),

                // SECCIÓN 2: LIQUIDACIÓN DEL IVA EN EL MES
                Tuple.Create("SEC2", new FilaMatrizIngresoDef { Concepto = "LIQUIDACIÓN DEL IVA EN EL MES" }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Total transferencias gravadas tarifa diferente de cero a contado este mes", CasillaImpuesto = "480", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("480") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Total transferencias gravadas tarifa diferente de cero a crédito este mes", CasillaImpuesto = "481", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("481") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Total impuesto generado", CasillaImpuesto = "482", EsImpuestoEditable = false, TieneDif = true, RecalculadoSelector = p => p.BaseDebitoAjustado > 0 ? p.BaseDebitoAjustado : p.Dec482 }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Impuesto a liquidar del mes anterior", CasillaImpuesto = "483", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("483") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Impuesto a liquidar en este mes", CasillaImpuesto = "484", EsImpuestoEditable = false, TieneDif = true, RecalculadoSelector = p => p.BaseDebitoAjustado > 0 ? p.BaseDebitoAjustado : p.Dec482 }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Impuesto a liquidar en el próximo mes (482-484)", CasillaImpuesto = "485", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("485") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Mes a pagar el monto de IVA diferente de cero por ventas a crédito de este mes", CasillaImpuesto = "486", EsImpuestoEditable = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "TOTAL IMPUESTO A LIQUIDAR EN ESTE MES (483+484)", CasillaImpuesto = "499", EsImpuestoEditable = false, EsFilaTotal = true }),

                // Separador
                Tuple.Create("SEP", new FilaMatrizIngresoDef { EsSeparador = true }),

                // SECCIÓN 3: RESUMEN DE ADQUISICIONES Y PAGOS DEL PERÍODO QUE DECLARA
                Tuple.Create("SEC3", new FilaMatrizIngresoDef { Concepto = "RESUMEN DE ADQUISICIONES Y PAGOS DEL PERÍODO QUE DECLARA" }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Adquisiciones y pagos (excluye activos fijos) gravados tarifa diferente de cero (con derecho a crédito tributario)", CasillaNeto = "510", EsNetoEditable = true, CasillaImpuesto = "520", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.BaseCreditoAjustado > 0 ? p.BaseCreditoAjustado : p.ObtenerCasilla("520") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Adquisiciones locales de activos fijos gravados tarifa diferente de cero (con derecho a crédito tributario)", CasillaNeto = "511", EsNetoEditable = true, CasillaImpuesto = "521", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("521") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Adquisiciones y pagos (excluye activos fijos) gravados tarifa diferente de cero (con derecho a crédito tributario tarifa variable)", CasillaNeto = "533", EsNetoEditable = true, CasillaImpuesto = "534", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("534") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Otras adquisiciones y pagos gravados tarifa diferente de cero (sin derecho a crédito tributario)", CasillaNeto = "512", EsNetoEditable = true, CasillaImpuesto = "522", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("522") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Importaciones de servicios y/o derechos gravados tarifa diferente de cero", CasillaNeto = "513", EsNetoEditable = true, CasillaImpuesto = "523", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("523") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Importaciones de bienes (excluye activos fijos) gravados tarifa diferente de cero", CasillaNeto = "514", EsNetoEditable = true, CasillaImpuesto = "524", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("524") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Importaciones de activos fijos gravados tarifa diferente de cero", CasillaNeto = "515", EsNetoEditable = true, CasillaImpuesto = "525", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("525") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "IVA generado en la diferencia entre adquisiciones y notas de crédito con distinta tarifa (ajuste en positivo al crédito tributario)", CasillaImpuesto = "526", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("526") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "IVA generado en la diferencia entre adquisiciones y notas de crédito con distinta tarifa (ajuste en negativo al crédito tributario)", CasillaImpuesto = "527", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("527") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Importaciones de bienes (incluye activos fijos) gravados tarifa 0%", CasillaNeto = "516", EsNetoEditable = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Adquisiciones y pagos (incluye activos fijos) gravados tarifa 0%", CasillaNeto = "517", EsNetoEditable = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Adquisiciones realizadas a contribuyentes RISE (hasta diciembre 2021), NEGOCIOS POPULARES (desde enero 2022)", CasillaNeto = "518", EsNetoEditable = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "TOTAL ADQUISICIONES Y PAGOS", CasillaNeto = "519", EsNetoEditable = false, CasillaImpuesto = "529", EsImpuestoEditable = false, EsFilaTotal = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Adquisiciones no objeto de IVA", CasillaNeto = "541", EsNetoEditable = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Adquisiciones exentas del pago de IVA", CasillaNeto = "542", EsNetoEditable = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Notas de crédito tarifa 0% por compensar próximo mes", CasillaNeto = "543", EsNetoEditable = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Notas de crédito tarifa diferente de cero por compensar próximo mes", CasillaNeto = "544", EsNetoEditable = true, CasillaImpuesto = "554", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("554") }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Factor de proporcionalidad para crédito tributario (411+412+415+416+417+418) / 419", CasillaImpuesto = "563", EsImpuestoEditable = false, TieneDif = true, RecalculadoSelector = p => p.Dec563 }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Crédito tributario aplicable en este período (de acuerdo al factor de proporcionalidad o a su contabilidad) (520+521+523+524+525+526-527) x 563", CasillaImpuesto = "564", EsImpuestoEditable = false, TieneDif = true, EsFilaTotal = true, RecalculadoSelector = p => p.BaseCreditoAjustado }),

                // Separador
                Tuple.Create("SEP", new FilaMatrizIngresoDef { EsSeparador = true }),

                // SECCIÓN 4: RESUMEN IMPOSITIVO
                Tuple.Create("SEC4", new FilaMatrizIngresoDef { Concepto = "RESUMEN IMPOSITIVO: AGENTE DE PERCEPCIÓN DEL IMPUESTO AL VALOR AGREGADO" }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Impuesto causado (si la diferencia de los campos 499-564 es mayor que cero)", CasillaImpuesto = "601", EsImpuestoEditable = false, TieneDif = true, RecalculadoSelector = p => p.ImpuestoCausadoAjustado }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Crédito tributario aplicable en este período (si la diferencia de los campos 499-564 es menor que cero)", CasillaImpuesto = "602", EsImpuestoEditable = false, TieneDif = true, RecalculadoSelector = p => p.CreditoMesAjustado }),
                Tuple.Create("SUB", new FilaMatrizIngresoDef { Concepto = "(-) Saldo crédito tributario del mes anterior", EsSubtitulo = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Por adquisiciones e importaciones", CasillaImpuesto = "605", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.SaldoAnteriorAdquisicionesAjustado }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Por retenciones en la fuente de IVA que le han sido efectuadas", CasillaImpuesto = "606", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.SaldoAnteriorRetencionesAjustado }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "(-) Retenciones en la fuente de IVA que le han sido efectuadas en este período", CasillaImpuesto = "609", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.RetencionAuditada }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "(+) Ajuste por IVA devuelto e IVA rechazado, ajuste de IVA por procesos de control y otros", CasillaImpuesto = "613", EsImpuestoEditable = true, TieneDif = true, RecalculadoSelector = p => p.Dec613 }),
                Tuple.Create("SUB", new FilaMatrizIngresoDef { Concepto = "Saldo crédito tributario para el próximo mes", EsSubtitulo = true }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Por adquisiciones e importaciones", CasillaImpuesto = "615", EsImpuestoEditable = false, TieneDif = true, RecalculadoSelector = p => p.SaldoProxAdquisicionesAjustado }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "Por retenciones en la fuente de IVA que le han sido efectuadas", CasillaImpuesto = "617", EsImpuestoEditable = false, TieneDif = true, EsFilaRet617 = true, RecalculadoSelector = p => p.SaldoProxRetencionesAjustado }),
                Tuple.Create("ROW", new FilaMatrizIngresoDef { Concepto = "SUBTOTAL A PAGAR", CasillaImpuesto = "620", EsImpuestoEditable = false, TieneDif = true, EsFilaTotal = true, RecalculadoSelector = p => p.SubtotalPagarAjustado })
            };

            // =========================================================================
            // TBODY - GENERACIÓN EXACTA DE FILAS Y CELDAS
            // =========================================================================
            sb.AppendLine("<tbody>");

            foreach (var item in filas)
            {
                string tipo = item.Item1;
                var def = item.Item2;

                if (tipo == "SEP")
                {
                    sb.AppendFormat("  <tr style=\"height:6px; background:#f8fafc;\"><td colspan=\"{0}\" style=\"border:none; padding:0; height:6px;\"></td></tr>\n", totalCols);
                    continue;
                }

                if (tipo.StartsWith("SEC"))
                {
                    string bg = tipo == "SEC4" ? "#0f766e" : (tipo == "SEC2" ? "#0369a1" : "#0284c7");
                    string icon = tipo == "SEC1" ? "fa-shopping-cart" : (tipo == "SEC2" ? "fa-money" : (tipo == "SEC3" ? "fa-shopping-bag" : "fa-university"));
                    sb.AppendFormat("  <tr class=\"aa-grp-row\"><td colspan=\"{0}\" style=\"background:{1}; color:#ffffff; font-weight:700; padding:8px 14px; font-size:0.80rem; border:1px solid #cbd5e1; letter-spacing:0.3px;\"><i class=\"fa {2}\" style=\"margin-right:6px;\"></i>{3}</td></tr>\n",
                        totalCols, bg, icon, def.Concepto);
                    continue;
                }

                if (tipo == "SUB")
                {
                    sb.AppendFormat("  <tr><td colspan=\"{0}\" style=\"background:#f1f5f9; color:#475569; font-weight:700; font-size:0.75rem; padding:5px 14px; text-transform:uppercase; letter-spacing:0.4px; border:1px solid #cbd5e1;\">{1}</td></tr>\n",
                        totalCols, def.Concepto);
                    continue;
                }

                // FILA DE DATOS NORMAL, TOTAL O RETENCIÓN 617
                string trClass = def.EsFilaTotal ? "aa-row-total" : (def.EsFilaRet617 ? "aa-row-ret617" : "");
                sb.AppendFormat("  <tr class=\"{0}\">\n", trClass);

                // Columna 1 fija (Concepto)
                sb.AppendFormat("    <td class=\"aa-col-sticky\" style=\"border-right:2px solid #94a3b8; border-bottom:1px solid #e2e8f0; padding:6px 12px; font-size:0.79rem;\">{0}</td>\n",
                    def.Concepto);

                // Bloques por período (5 subcolumnas por declaración mensual o semestral)
                foreach (var p in columnasMes)
                {

                    // 1. Casilla Neto
                    if (!string.IsNullOrEmpty(def.CasillaNeto))
                    {
                        sb.AppendFormat("    <td style=\"background:#f1f5f9; color:#0e6687; font-weight:700; text-align:center; font-family:Consolas, monospace; border:1px solid #cbd5e1; width:48px; font-size:0.75rem;\">{0}</td>\n", def.CasillaNeto);
                    }
                    else
                    {
                        sb.AppendLine("    <td style=\"border:1px solid #e2e8f0; background:#f8fafc; width:48px;\"></td>");
                    }

                    // 2. Valor Neto
                    if (!string.IsNullOrEmpty(def.CasillaNeto))
                    {
                        decimal vNeto = p.ObtenerCasilla(def.CasillaNeto);
                        string strNeto = vNeto.ToString("N2", EcCulture);
                        if (def.EsNetoEditable)
                        {
                            string clsMod = p.EsCasillaModificada(def.CasillaNeto) ? "aa-cell-modificada" : "";
                            decimal vOrigNeto = p.ObtenerCasillaOriginalSri(def.CasillaNeto);
                            string strOrigNeto = vOrigNeto.ToString("N2", EcCulture);
                            sb.AppendFormat("    <td class=\"num\" style=\"border:1px solid #e2e8f0; padding:2px 4px; text-align:right;\"><input type=\"text\" class=\"aa-cell-input {0}\" data-periodo=\"{1}_{2}\" data-casilla=\"{3}\" data-orig-val=\"{5}\" value=\"{4}\" onfocus=\"this.style.borderColor='#0284c7'; this.style.background='#fff';\" onblur=\"this.style.borderColor='transparent'; this.style.background='transparent';\" onchange=\"registrarCambioMatriz(this);\" /></td>\n",
                                clsMod, p.Anio, p.Mes, def.CasillaNeto, strNeto, strOrigNeto);
                        }
                        else
                        {
                            sb.AppendFormat("    <td class=\"num aa-cell-calc\" style=\"border:1px solid #e2e8f0; padding:5px 7px; text-align:right; font-weight:700;\"><span id=\"lbl_{0}_{1}_{2}\">{3}</span></td>\n",
                                def.CasillaNeto, p.Anio, p.Mes, strNeto);
                        }
                    }
                    else
                    {
                        sb.AppendLine("    <td style=\"border:1px solid #e2e8f0; background:#f8fafc;\"></td>");
                    }

                    // 3. Casilla Impuesto / Liquidación
                    if (!string.IsNullOrEmpty(def.CasillaImpuesto))
                    {
                        sb.AppendFormat("    <td style=\"background:#f1f5f9; color:#0e6687; font-weight:700; text-align:center; font-family:Consolas, monospace; border:1px solid #cbd5e1; width:48px; font-size:0.75rem;\">{0}</td>\n", def.CasillaImpuesto);
                    }
                    else
                    {
                        sb.AppendLine("    <td style=\"border:1px solid #e2e8f0; background:#f8fafc; width:48px;\"></td>");
                    }

                    // 4. Impuesto / Liquidación Valor
                    if (!string.IsNullOrEmpty(def.CasillaImpuesto))
                    {
                        decimal vImp = p.ObtenerCasilla(def.CasillaImpuesto);
                        string fmt = def.CasillaImpuesto == "563" ? "N4" : "N2";
                        string strImp = vImp.ToString(fmt, EcCulture);
                        if (def.EsImpuestoEditable)
                        {
                            string clsMod = p.EsCasillaModificada(def.CasillaImpuesto) ? "aa-cell-modificada" : "";
                            decimal vOrigImp = p.ObtenerCasillaOriginalSri(def.CasillaImpuesto);
                            string strOrigImp = vOrigImp.ToString(fmt, EcCulture);
                            sb.AppendFormat("    <td class=\"num\" style=\"border:1px solid #e2e8f0; padding:2px 4px; text-align:right;\"><input type=\"text\" class=\"aa-cell-input {0}\" data-periodo=\"{1}_{2}\" data-casilla=\"{3}\" data-orig-val=\"{5}\" value=\"{4}\" onfocus=\"this.style.borderColor='#0284c7'; this.style.background='#fff';\" onblur=\"this.style.borderColor='transparent'; this.style.background='transparent';\" onchange=\"registrarCambioMatriz(this);\" /></td>\n",
                                clsMod, p.Anio, p.Mes, def.CasillaImpuesto, strImp, strOrigImp);
                        }
                        else
                        {
                            sb.AppendFormat("    <td class=\"num aa-cell-calc\" style=\"border:1px solid #e2e8f0; padding:5px 7px; text-align:right; font-weight:700;\"><span id=\"lbl_{0}_{1}_{2}\">{3}</span></td>\n",
                                def.CasillaImpuesto, p.Anio, p.Mes, strImp);
                        }
                    }
                    else
                    {
                        sb.AppendLine("    <td style=\"border:1px solid #e2e8f0; background:#f8fafc;\"></td>");
                    }

                    // 5. DIF (Diferencia vs Dec. Recalculada)
                    if (def.TieneDif)
                    {
                        decimal valDec = !string.IsNullOrEmpty(def.CasillaImpuesto) ? p.ObtenerCasilla(def.CasillaImpuesto) : p.ObtenerCasilla(def.CasillaNeto);
                        decimal valRec = def.RecalculadoSelector != null ? def.RecalculadoSelector(p) : valDec;
                        decimal dif = valDec - valRec;

                        string difText = Math.Abs(dif) < 0.005m ? "—" : (dif < 0 ? "(" + Math.Abs(dif).ToString("N2", EcCulture) + ")" : dif.ToString("N2", EcCulture));
                        string clsDif = Math.Abs(dif) >= 0.01m ? "aa-dif-alert" : "aa-dif-ok";
                        sb.AppendFormat("    <td class=\"num aa-dif-cell {0}\" style=\"border:1px solid #cbd5e1; padding:5px 7px;\">{1}</td>\n",
                            clsDif, difText);
                    }
                    else
                    {
                        sb.AppendLine("    <td style=\"border:1px solid #e2e8f0; background:#f8fafc;\"></td>");
                    }
                }
                sb.AppendLine("  </tr>");
            }

            sb.AppendLine("</tbody>");
            sb.AppendLine("</table>");

            return sb.ToString();
        }

        private void MostrarMensajeMatriz(string mensaje, string tipo = "exito")
        {
            if (pnlMensajeMatrizIngreso != null)
            {
                pnlMensajeMatrizIngreso.Visible = true;
                if (lblMensajeMatrizIngreso != null) lblMensajeMatrizIngreso.Text = mensaje;
                if (litIconoMensajeMatriz != null)
                {
                    switch (tipo)
                    {
                        case "exito":
                            litIconoMensajeMatriz.Text = "<i class=\"fa fa-check-circle\" style=\"color:#16a34a; font-size:1.15rem;\"></i>";
                            pnlMensajeMatrizIngreso.BackColor = Color.FromArgb(240, 253, 244);
                            pnlMensajeMatrizIngreso.BorderColor = Color.FromArgb(187, 247, 208);
                            if (lblMensajeMatrizIngreso != null) lblMensajeMatrizIngreso.ForeColor = Color.FromArgb(22, 101, 52);
                            break;
                        case "alerta":
                            litIconoMensajeMatriz.Text = "<i class=\"fa fa-exclamation-triangle\" style=\"color:#d97706; font-size:1.15rem;\"></i>";
                            pnlMensajeMatrizIngreso.BackColor = Color.FromArgb(254, 252, 232);
                            pnlMensajeMatrizIngreso.BorderColor = Color.FromArgb(254, 240, 138);
                            if (lblMensajeMatrizIngreso != null) lblMensajeMatrizIngreso.ForeColor = Color.FromArgb(133, 77, 14);
                            break;
                        case "info":
                            litIconoMensajeMatriz.Text = "<i class=\"fa fa-info-circle\" style=\"color:#0284c7; font-size:1.15rem;\"></i>";
                            pnlMensajeMatrizIngreso.BackColor = Color.FromArgb(240, 249, 255);
                            pnlMensajeMatrizIngreso.BorderColor = Color.FromArgb(186, 230, 253);
                            if (lblMensajeMatrizIngreso != null) lblMensajeMatrizIngreso.ForeColor = Color.FromArgb(3, 105, 161);
                            break;
                        case "error":
                            litIconoMensajeMatriz.Text = "<i class=\"fa fa-times-circle\" style=\"color:#dc2626; font-size:1.15rem;\"></i>";
                            pnlMensajeMatrizIngreso.BackColor = Color.FromArgb(254, 242, 242);
                            pnlMensajeMatrizIngreso.BorderColor = Color.FromArgb(254, 202, 202);
                            if (lblMensajeMatrizIngreso != null) lblMensajeMatrizIngreso.ForeColor = Color.FromArgb(153, 27, 27);
                            break;
                    }
                    pnlMensajeMatrizIngreso.BorderStyle = BorderStyle.Solid;
                    pnlMensajeMatrizIngreso.BorderWidth = Unit.Pixel(1);
                }
            }
        }

        protected void btnGuardarModificacionesMatriz_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId;
                if (targetId <= 0)
                {
                    MostrarMensajeRevisionComprobantes("El trámite actual (Venta #" + VentaId + ") no cuenta con una Orden de Devolución asociada en GTORDENESDEVOLUCIONES. Se requiere una Orden para registrar comprobantes.", Color.FromArgb(185, 28, 28), true);
                    return;
                }
                int usuarioId = ObtenerUsuarioActualId();
                var repo = new ArrastreIvaRepository();
                var periodosExistentes = repo.ObtenerPeriodos(targetId) ?? new List<ArrastrePeriodoDto>();

                string jsonCambios = hfCambiosManualesIngreso != null ? hfCambiosManualesIngreso.Value : null;
                if (string.IsNullOrEmpty(jsonCambios) || jsonCambios == "{}" || jsonCambios == "null")
                {
                    MostrarMensajeMatriz("No se detectaron modificaciones pendientes para guardar en la matriz.", "alerta");
                    return;
                }

                var cambiosPorPeriodo = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, decimal>>>(jsonCambios);
                if (cambiosPorPeriodo != null && cambiosPorPeriodo.Count > 0)
                {
                    int periodosModificados = 0;
                    int casillasModificadas = 0;

                    foreach (var kvpPeriodo in cambiosPorPeriodo)
                    {
                        var parts = kvpPeriodo.Key.Split('_');
                        if (parts.Length != 2) continue;
                        int anio, mes;
                        if (!int.TryParse(parts[0], out anio) || !int.TryParse(parts[1], out mes)) continue;

                        var p = periodosExistentes.FirstOrDefault(x => x.Anio == anio && x.Mes == mes);
                        if (p != null)
                        {
                            foreach (var casillaKvp in kvpPeriodo.Value)
                            {
                                p.EstablecerCasilla(casillaKvp.Key, casillaKvp.Value, esManual: true);
                                casillasModificadas++;
                            }
                            p.RecalcularTotalesPeriodo();
                            p.UsuarioModifica = usuarioId;
                            p.FechaModificacion = DateTime.Now;
                            periodosModificados++;
                        }
                    }

                    if (periodosModificados > 0)
                    {
                        repo.GuardarPeriodos(targetId, periodosExistentes, usuarioId);

                        if (hfCambiosManualesIngreso != null) hfCambiosManualesIngreso.Value = string.Empty;

                        CargarHojaIngreso();
                        ActualizarEstadoEtapas(targetId, AplicaCriterioContable);
                        MostrarMensajeMatriz(string.Format("✓ Modificaciones guardadas correctamente: se ajustaron {0} casilla(s) en {1} período(s). Totales y dependencias recalculados con éxito.", casillasModificadas, periodosModificados), "exito");
                    }
                    else
                    {
                        MostrarMensajeMatriz("No se encontraron períodos activos asociados a las casillas editadas.", "alerta");
                    }
                }
                else
                {
                    MostrarMensajeMatriz("No se detectaron modificaciones pendientes para guardar.", "alerta");
                }
            }
            catch (Exception ex)
            {
                MostrarMensajeMatriz("Error al guardar modificaciones de la matriz: " + ex.Message, "error");
            }
        }

        protected void btnRestaurarDeclaracionSri_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId;
                if (targetId <= 0)
                {
                    MostrarMensajeRevisionComprobantes("El trámite actual (Venta #" + VentaId + ") no cuenta con una Orden de Devolución asociada en GTORDENESDEVOLUCIONES. Se requiere una Orden para registrar comprobantes.", Color.FromArgb(185, 28, 28), true);
                    return;
                }
                int usuarioId = ObtenerUsuarioActualId();
                var repo = new ArrastreIvaRepository();
                var periodosExistentes = repo.ObtenerPeriodos(targetId);

                if (periodosExistentes == null || periodosExistentes.Count == 0)
                {
                    MostrarMensajeMatriz("No hay declaraciones incorporadas en la matriz para restaurar.", "alerta");
                    return;
                }

                int totalCasillasRestauradas = 0;
                foreach (var p in periodosExistentes)
                {
                    totalCasillasRestauradas += p.CantidadCasillasModificadas();
                    p.LimpiarModificacionesManuales();
                    p.UsuarioModifica = usuarioId;
                    p.FechaModificacion = DateTime.Now;
                }

                repo.GuardarPeriodos(targetId, periodosExistentes, usuarioId);

                if (hfCambiosManualesIngreso != null) hfCambiosManualesIngreso.Value = string.Empty;

                CargarHojaIngreso();
                ActualizarEstadoEtapas(targetId, AplicaCriterioContable);

                if (totalCasillasRestauradas > 0)
                {
                    MostrarMensajeMatriz(string.Format("✓ Se restauraron exitosamente {0} casilla(s) modificada(s) a los valores oficiales originales del Formulario 104 del SRI.", totalCasillasRestauradas), "exito");
                }
                else
                {
                    MostrarMensajeMatriz("Las casillas de la matriz ya coinciden con los registros oficiales originales del Formulario 104 del SRI (no existían modificaciones manuales pendientes).", "info");
                }
            }
            catch (Exception ex)
            {
                MostrarMensajeMatriz("Error al restaurar declaraciones del SRI: " + ex.Message, "error");
            }
        }

        protected void btnRetirarDeclaracion_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId;
                var repo = new ArrastreIvaRepository();
                var periodosExistentes = repo.ObtenerPeriodos(targetId);

                if (periodosExistentes == null || periodosExistentes.Count == 0)
                {
                    MostrarMensajeMatriz("No hay declaraciones incorporadas en la matriz para retirar.", "alerta");
                    return;
                }

                if (ddlPeriodoRetirar != null)
                {
                    ddlPeriodoRetirar.Items.Clear();
                    foreach (var p in periodosExistentes.OrderBy(x => x.Anio).ThenBy(x => x.Mes))
                    {
                        string mesNom = new CultureInfo("es-EC").DateTimeFormat.GetMonthName(p.Mes);
                        string texto = string.Format("{0} {1} — Formulario SRI {2}",
                            char.ToUpper(mesNom[0]) + mesNom.Substring(1),
                            p.Anio,
                            !string.IsNullOrEmpty(p.NumeroFormularioSRI) ? p.NumeroFormularioSRI : "104");
                        string valor = string.Format("{0}_{1}", p.Anio, p.Mes);
                        ddlPeriodoRetirar.Items.Add(new ListItem(texto, valor));
                    }
                }

                if (pnlModalRetirarDeclaracion != null)
                {
                    pnlModalRetirarDeclaracion.Visible = true;
                }
            }
            catch (Exception ex)
            {
                MostrarMensajeMatriz("Error al preparar el retiro de declaración: " + ex.Message, "error");
            }
        }

        protected void btnCancelarRetiro_Click(object sender, EventArgs e)
        {
            if (pnlModalRetirarDeclaracion != null)
            {
                pnlModalRetirarDeclaracion.Visible = false;
            }
        }

        protected void btnConfirmarRetiro_Click(object sender, EventArgs e)
        {
            try
            {
                if (pnlModalRetirarDeclaracion != null) pnlModalRetirarDeclaracion.Visible = false;

                if (ddlPeriodoRetirar == null || string.IsNullOrEmpty(ddlPeriodoRetirar.SelectedValue))
                {
                    MostrarMensajeMatriz("Debe seleccionar un período para retirar.", "alerta");
                    return;
                }

                var parts = ddlPeriodoRetirar.SelectedValue.Split('_');
                if (parts.Length != 2) return;
                int anio, mes;
                if (!int.TryParse(parts[0], out anio) || !int.TryParse(parts[1], out mes)) return;

                int targetId = TargetOrdenId;
                var repo = new ArrastreIvaRepository();
                bool exito = repo.RetirarPeriodo(targetId, anio, mes);
                _periodosDeclarados = null;

                if (exito)
                {
                    if (hfCambiosManualesIngreso != null) hfCambiosManualesIngreso.Value = string.Empty;

                    CargarHojaIngreso();
                    ActualizarEstadoEtapas(targetId, AplicaCriterioContable);

                    string mesNom = new CultureInfo("es-EC").DateTimeFormat.GetMonthName(mes);
                    MostrarMensajeMatriz(string.Format("✓ Se retiró correctamente la declaración del período {0} {1}. Su columna ya no forma parte del análisis.", char.ToUpper(mesNom[0]) + mesNom.Substring(1), anio), "exito");
                }
                else
                {
                    MostrarMensajeMatriz("No se pudo desincorporar el período seleccionado de la matriz.", "error");
                }
            }
            catch (Exception ex)
            {
                MostrarMensajeMatriz("Error al retirar la declaración: " + ex.Message, "error");
            }
        }

        private class FilaMatrizDiferenciasDef
        {
            public string Concepto { get; set; }
            public string Casilla { get; set; }
            public bool EsSubtitulo { get; set; }
            public bool EsTotal { get; set; }
            public bool EsRet617 { get; set; }
            public Func<ArrastrePeriodoDto, decimal> DeclaradoSelector { get; set; }
            public Func<ArrastrePeriodoDto, decimal> RecalculadoSelector { get; set; }
        }

        private string RenderizarMatrizDiferenciasHorizontal(List<ArrastrePeriodoDto> periodos)
        {
            var columnasMes = ConstruirColumnasMes(periodos);
            if (columnasMes.Count == 0)
                return string.Empty;

            var sb = new StringBuilder();

            sb.AppendLine("<table id=\"tblMatrizDiferenciasHorizontal\" class=\"aa-matriz-table\">");
            sb.AppendLine("<thead>");

            // Nivel 1: Meses y Años
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <th class=\"aa-col-sticky\" style=\"border:1px solid #0a4b64; padding:10px 14px; font-weight:700; width:340px;\">CONCEPTO TRIBUTARIO / DESCRIPCIÓN</th>");
            sb.AppendLine("    <th class=\"aa-col-sticky\" style=\"border:1px solid #0a4b64; padding:10px 8px; font-weight:700; width:55px; text-align:center;\">CASILLA</th>");

            int seqIdx = 1;
            foreach (var col in columnasMes)
            {
                string mesNom = new CultureInfo("es-EC").DateTimeFormat.GetMonthName(col.Item2).ToUpperInvariant();
                var p = periodos.First(x => x.Anio == col.Item1 && x.Mes == col.Item2);
                string badge = p.EsPendienteConfirmacion
                        ? "<span class=\"aa-badge\" style=\"background:#fef3c7; color:#92400e; border:1px solid #f59e0b; font-size:0.65rem; margin-left:4px;\">POR CONFIRMAR</span>"
                        : "<span class=\"aa-badge aa-badge-info\" style=\"font-size:0.65rem; margin-left:4px;\">" + (!string.IsNullOrEmpty(p.TipoDeclaracion) ? p.TipoDeclaracion : "DECLARADO") + "</span>";

                sb.AppendFormat("    <th colspan=\"3\" class=\"aa-dif-th-mes\" data-meses=\"1\" style=\"background:#0e6687; color:#fff; text-align:center; padding:9px 10px; font-weight:700; font-size:0.83rem; border:1px solid #0a4b64;\">#{0} &middot; {1} {2}<br>{3}</th>\n",
                    seqIdx++, mesNom, col.Item1, badge);
            }
            sb.AppendLine("  </tr>");

            // Nivel 2: Subcolumnas DEC | REC | DIF
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <th class=\"aa-col-sticky\" style=\"background:#f1f5f9; color:#475569; font-size:0.73rem; font-weight:700; border:1px solid #cbd5e1; padding:5px 14px;\">HOJA DIFERENCIAS (REF. CADENA DE IVA)</th>");
            sb.AppendLine("    <th class=\"aa-col-sticky\" style=\"background:#f1f5f9; color:#475569; font-size:0.73rem; font-weight:700; border:1px solid #cbd5e1; padding:5px 4px; text-align:center;\">CÓD.</th>");

            foreach (var col in columnasMes)
            {
                sb.AppendLine("    <th class=\"aa-dif-col-dec\" style=\"background:#0369a1; color:#fff; font-size:0.68rem; font-weight:700; text-align:right; min-width:80px; border:1px solid #cbd5e1; padding:4px 6px;\">DEC</th>");
                sb.AppendLine("    <th class=\"aa-dif-col-rec\" style=\"background:#0284c7; color:#fff; font-size:0.68rem; font-weight:700; text-align:right; min-width:80px; border:1px solid #cbd5e1; padding:4px 6px;\">REC</th>");
                sb.AppendLine("    <th class=\"aa-dif-col-dif\" style=\"background:#0f766e; color:#fff; font-size:0.68rem; font-weight:700; text-align:right; min-width:80px; border:1px solid #0d9488; padding:4px 6px;\">DIF</th>");
            }
            sb.AppendLine("  </tr>");
            sb.AppendLine("</thead>");

            // =========================================================================
            // DEFINICIÓN DE FILAS EN ORDEN ESTRICTO DEL EXCEL "Diferencias" (Filas 5 a 27)
            // =========================================================================
            var filas = new List<Tuple<string, FilaMatrizDiferenciasDef>>
            {
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Ventas locales (excluye activos fijos) gravadas tarifa diferente de cero", Casilla = "421", DeclaradoSelector = p => p.ObtenerCasilla("421"), RecalculadoSelector = p => p.Dec482 > 0 ? p.Dec482 : (p.Dec411 > 0 ? Math.Round(p.Dec411 * 0.15m, 2) : 0m) }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Ventas de activos fijos gravadas tarifa diferente de cero", Casilla = "422", DeclaradoSelector = p => p.ObtenerCasilla("422"), RecalculadoSelector = p => p.ObtenerCasilla("412") > 0 ? Math.Round(p.ObtenerCasilla("412") * 0.15m, 2) : 0m }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Total transferencias gravadas tarifa diferente de cero a contado este mes", Casilla = "480", DeclaradoSelector = p => p.ObtenerCasilla("480"), RecalculadoSelector = p => p.ObtenerCasilla("411") + p.ObtenerCasilla("412") - p.ObtenerCasilla("481") }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Total transferencias gravadas tarifa diferente de cero a crédito este mes", Casilla = "481", DeclaradoSelector = p => p.ObtenerCasilla("481"), RecalculadoSelector = p => p.ObtenerCasilla("481") }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Total impuesto generado", Casilla = "482", EsTotal = true, DeclaradoSelector = p => p.ObtenerCasilla("482"), RecalculadoSelector = p => p.BaseDebitoAjustado > 0 ? p.BaseDebitoAjustado : p.Dec482 }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Impuesto a liquidar del mes anterior", Casilla = "483", DeclaradoSelector = p => p.ObtenerCasilla("483"), RecalculadoSelector = p => p.ObtenerCasilla("483") }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Impuesto a liquidar en este mes", Casilla = "484", DeclaradoSelector = p => p.ObtenerCasilla("484"), RecalculadoSelector = p => p.BaseDebitoAjustado > 0 ? p.BaseDebitoAjustado : p.Dec482 }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Impuesto a liquidar en el próximo mes (482-484)", Casilla = "485", DeclaradoSelector = p => p.ObtenerCasilla("485"), RecalculadoSelector = p => Math.Max(0, p.ObtenerCasilla("482") - p.ObtenerCasilla("484")) }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Adquisiciones y pagos (excluye activos fijos) gravados tarifa diferente de cero (con derecho a crédito tributario)", Casilla = "520", DeclaradoSelector = p => p.ObtenerCasilla("520"), RecalculadoSelector = p => p.BaseCreditoAjustado > 0 ? p.BaseCreditoAjustado : (p.Dec510 > 0 ? Math.Round(p.Dec510 * 0.15m, 2) : 0m) }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Adquisiciones locales de activos fijos gravados tarifa diferente de cero (con derecho a crédito tributario)", Casilla = "521", DeclaradoSelector = p => p.ObtenerCasilla("521"), RecalculadoSelector = p => p.ObtenerCasilla("521") }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Factor de proporcionalidad para crédito tributario", Casilla = "563", DeclaradoSelector = p => p.ObtenerCasilla("563"), RecalculadoSelector = p => p.Dec563 > 0 ? p.Dec563 : 1.0000m }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Crédito tributario aplicable en este período", Casilla = "564", EsTotal = true, DeclaradoSelector = p => p.ObtenerCasilla("564"), RecalculadoSelector = p => p.BaseCreditoAjustado }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Impuesto causado", Casilla = "601", DeclaradoSelector = p => p.ObtenerCasilla("601"), RecalculadoSelector = p => p.ImpuestoCausadoAjustado }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Crédito tributario aplicable en este período", Casilla = "602", DeclaradoSelector = p => p.ObtenerCasilla("602"), RecalculadoSelector = p => p.CreditoMesAjustado }),
                Tuple.Create("SUB", new FilaMatrizDiferenciasDef { Concepto = "(-) Saldo crédito tributario del mes anterior", EsSubtitulo = true }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Por adquisiciones e importaciones", Casilla = "605", DeclaradoSelector = p => p.ObtenerCasilla("605"), RecalculadoSelector = p => p.SaldoAnteriorAdquisicionesAjustado }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Por retenciones en la fuente de IVA que le han sido efectuada", Casilla = "606", DeclaradoSelector = p => p.ObtenerCasilla("606"), RecalculadoSelector = p => p.SaldoAnteriorRetencionesAjustado }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "(-) Retenciones en la fuente de IVA que le han sido efectuadas en este período", Casilla = "609", DeclaradoSelector = p => p.ObtenerCasilla("609"), RecalculadoSelector = p => p.RetencionAuditada }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "(+) Ajuste por IVA devuelto e IVA rechazado, ajuste de IVA por procesos de control y otros (por concepto retenciones en la fuente de IVA), imputables al crédito tributario", Casilla = "613", DeclaradoSelector = p => p.ObtenerCasilla("613"), RecalculadoSelector = p => p.Dec613 }),
                Tuple.Create("SUB", new FilaMatrizDiferenciasDef { Concepto = "Saldo crédito tributario para el próximo mes", EsSubtitulo = true }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Por adquisiciones e importaciones", Casilla = "615", DeclaradoSelector = p => p.ObtenerCasilla("615"), RecalculadoSelector = p => p.SaldoProxAdquisicionesAjustado }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "Por retenciones en la fuente de IVA que le han sido efectuadas", Casilla = "617", EsRet617 = true, DeclaradoSelector = p => p.ObtenerCasilla("617"), RecalculadoSelector = p => p.SaldoProxRetencionesAjustado }),
                Tuple.Create("ROW", new FilaMatrizDiferenciasDef { Concepto = "SUBTOTAL A PAGAR", Casilla = "620", EsTotal = true, DeclaradoSelector = p => p.ObtenerCasilla("620"), RecalculadoSelector = p => p.SubtotalPagarAjustado })
            };

            sb.AppendLine("<tbody>");

            foreach (var item in filas)
            {
                var def = item.Item2;

                if (def.EsSubtitulo)
                {
                    sb.AppendFormat("  <tr>\n    <td colspan=\"2\" class=\"aa-col-sticky\" style=\"background:#f1f5f9; color:#475569; font-weight:700; font-size:0.75rem; padding:6px 14px; text-transform:uppercase; letter-spacing:0.4px; border:1px solid #cbd5e1;\">{0}</td>\n", def.Concepto);
                    sb.AppendFormat("    <td colspan=\"{0}\" class=\"aa-dif-td-sub\" data-meses=\"{1}\" style=\"background:#f8fafc; border:1px solid #cbd5e1;\"></td>\n  </tr>\n",
                        columnasMes.Count * 3, columnasMes.Count);
                    continue;
                }

                string trClass = def.EsTotal ? "aa-row-total" : (def.EsRet617 ? "aa-row-ret617" : "");
                sb.AppendFormat("  <tr class=\"{0}\">\n", trClass);

                // Columna 1 fija (Concepto)
                sb.AppendFormat("    <td class=\"aa-col-sticky\" style=\"border-right:1px solid #cbd5e1; border-bottom:1px solid #e2e8f0; padding:6px 12px; font-size:0.79rem;\">{0}</td>\n", def.Concepto);

                // Columna 2 fija (Casilla)
                sb.AppendFormat("    <td class=\"aa-col-sticky\" style=\"background:#f1f5f9; color:#0e6687; font-weight:700; text-align:center; font-family:Consolas, monospace; border-right:2px solid #94a3b8; border-bottom:1px solid #cbd5e1; font-size:0.75rem; width:55px;\">{0}</td>\n", def.Casilla);

                // Bloques mensuales (3 subcolumnas por mes: DEC | REC | DIF)
                foreach (var col in columnasMes)
                {
                    var p = periodos.First(x => x.Anio == col.Item1 && x.Mes == col.Item2);
                    decimal vDec = def.DeclaradoSelector != null ? def.DeclaradoSelector(p) : 0m;
                    decimal vRec = def.RecalculadoSelector != null ? def.RecalculadoSelector(p) : 0m;
                    decimal vDif = vDec - vRec;

                    string fmt = def.Casilla == "563" ? "N4" : "N2";
                    string strDec = vDec.ToString(fmt, EcCulture);
                    string strRec = vRec.ToString(fmt, EcCulture);
                    string strDif = Math.Abs(vDif) < 0.005m ? "—" : (vDif < 0 ? "(" + Math.Abs(vDif).ToString(fmt, EcCulture) + ")" : vDif.ToString(fmt, EcCulture));
                    string clsDif = Math.Abs(vDif) >= 0.01m ? "aa-dif-alert" : "aa-dif-ok";

                    sb.AppendFormat("    <td class=\"num aa-dif-col-dec\" style=\"border:1px solid #e2e8f0; padding:5px 7px; text-align:right;\">{0}</td>\n", strDec);
                    sb.AppendFormat("    <td class=\"num aa-dif-col-rec\" style=\"border:1px solid #e2e8f0; padding:5px 7px; text-align:right; color:#0369a1; font-weight:600;\">{0}</td>\n", strRec);
                    sb.AppendFormat("    <td class=\"num aa-dif-col-dif aa-dif-cell {0}\" style=\"border:1px solid #cbd5e1; padding:5px 7px; text-align:right; font-weight:700;\">{1}</td>\n", clsDif, strDif);
                }

                sb.AppendLine("  </tr>");
            }

            sb.AppendLine("</tbody>");
            sb.AppendLine("</table>");

            return sb.ToString();
        }

        private void CargarHojaDiferencias()
        {
            try
            {
                var res = ObtenerResultadoCalculo();
                var periodosAMostrar = res.Periodos != null ? new List<ArrastrePeriodoDto>(res.Periodos) : new List<ArrastrePeriodoDto>();

                // Si hay una declaración pendiente de confirmación en memoria, fusionarla
                var listaPendiente = (Session["Arrastre104_Pendiente_" + TargetOrdenId] ?? Session["Arrastre104_Pendiente"] ?? ViewState["Arrastre104_Pendiente"]) as List<ArrastrePeriodoDto>;
                if (listaPendiente != null && listaPendiente.Count > 0)
                {
                    foreach (var extraido in listaPendiente)
                    {
                        var exist = periodosAMostrar.FirstOrDefault(p => p.Anio == extraido.Anio && p.Mes == extraido.Mes);
                        if (exist != null)
                        {
                            CopiarValoresDeclaracion(extraido, exist);
                            exist.EsPendienteConfirmacion = true;
                        }
                        else
                        {
                            extraido.EsPendienteConfirmacion = true;
                            periodosAMostrar.Add(extraido);
                        }
                    }
                }

                bool tienePeriodos = periodosAMostrar.Count > 0;

                if (pnlSinDiferencias != null) pnlSinDiferencias.Visible = !tienePeriodos;
                if (tblDiferencias != null) tblDiferencias.Visible = tienePeriodos;

                if (litMatrizDiferenciasHorizontal != null)
                {
                    litMatrizDiferenciasHorizontal.Text = tienePeriodos
                        ? RenderizarMatrizDiferenciasHorizontal(periodosAMostrar)
                        : string.Empty;
                }
            }
            catch (Exception ex)
            {
                MostrarError("Error al cargar la Hoja 2 (Diferencias): " + ex.Message);
            }
        }

        private void CargarHojaAnalisisAut()
        {
            try
            {
                if (litAyudaContextualAnalisisAut != null)
                {
                    litAyudaContextualAnalisisAut.Text =
                        "<div style='background:#eff6ff; border:1px solid #bfdbfe; border-radius:8px; padding:12px 16px; margin-bottom:16px; font-size:0.80rem;'>" +
                        "<h4 style='font-size:0.88rem; font-weight:700; color:#1e40af; margin:0 0 6px 0;'>" +
                        "<i class='fa fa-balance-scale'></i> Estructura y Funcionamiento de la Hoja 3 (ANÁLISIS AUT.)</h4>" +
                        "<p style='color:#1e3a8a; margin:0 0 8px 0; line-height:1.4;'>" +
                        "Esta hoja ejecuta la conciliación mensual de cada período mediante 4 columnas de auditoría tributaria y contable:</p>" +
                        "<div style='display:grid; grid-template-columns:repeat(auto-fit, minmax(200px, 1fr)); gap:10px;'>" +
                        "<div style='background:#ffffff; border:1px solid #dbeafe; border-radius:4px; padding:8px 10px;'>" +
                        "<strong style='color:#0369a1; display:block;'>1. DECLARADO:</strong>" +
                        "<span style='color:#475569; font-size:0.75rem;'>Valores oficiales reportados en el Formulario 104 del SRI (Hoja 1 INGRESO).</span></div>" +
                        "<div style='background:#ffffff; border:1px solid #dbeafe; border-radius:4px; padding:8px 10px;'>" +
                        "<strong style='color:#0369a1; display:block;'>2. MAYOR:</strong>" +
                        "<span style='color:#475569; font-size:0.75rem;'>Movimientos contables de ventas, compras y retenciones levantados e incorporados en la Hoja 4.</span></div>" +
                        "<div style='background:#ffffff; border:1px solid #dbeafe; border-radius:4px; padding:8px 10px;'>" +
                        "<strong style='color:#0369a1; display:block;'>3. FÍSICO:</strong>" +
                        "<span style='color:#475569; font-size:0.75rem;'>Comprobantes de retención físicos o electrónicos autorizados cargados en Hoja 4.</span></div>" +
                        "<div style='background:#ffffff; border:1px solid #dbeafe; border-radius:4px; padding:8px 10px;'>" +
                        "<strong style='color:#0369a1; display:block;'>4. VALOR DE CÁLCULO:</strong>" +
                        "<span style='color:#475569; font-size:0.75rem;'>Criterio prudencial del asesor: MAX en ventas, MIN en compras y retenciones. Fila 18 determina el valor a devolver.</span></div>" +
                        "</div></div>";
                }

                var res = ObtenerResultadoCalculo();
                var inicial = res.Periodos.FirstOrDefault();
                if (ddlIngresoCreditoInicialManual != null)
                    ddlIngresoCreditoInicialManual.SelectedValue = inicial != null && inicial.SaldoInicialManual.HasValue ? "SI" : "NO";
                if (txtValorCreditoInicialConsiderar != null)
                    txtValorCreditoInicialConsiderar.Text = inicial != null && inicial.SaldoInicialManual.HasValue
                        ? inicial.SaldoInicialManual.Value.ToString("N2", EcCulture) : "";

                CargarValidacionesPeriodo(res);
                bool tienePeriodos = res.Periodos != null && res.Periodos.Count > 0;

                if (pnlSinAnalisisAut != null) pnlSinAnalisisAut.Visible = !tienePeriodos;
                if (tblAnalisisAut != null) tblAnalisisAut.Visible = tienePeriodos;

                if (!tienePeriodos) return;

                var repo = new ArrastreIvaRepository();
                var mayores = repo.ObtenerMayores(TargetOrdenId) ?? new List<ArrastreCuentaMayorDto>();

                // Cotejo y procedencia del saldo inicial con antecedentes contables
                if (litAntecedenteSaldoInicialSoporte != null && res.Periodos.Count > 0)
                {
                    var p0 = res.Periodos[0];
                    int mesAnt = (p0.Mes == 1) ? 12 : p0.Mes - 1;
                    int anioAnt = (p0.Mes == 1) ? p0.Anio - 1 : p0.Anio;

                    var mAntRet = mayores.FirstOrDefault(m => m.Anio == anioAnt && m.Mes == mesAnt && m.TipoMayor == TipoMayorContable.CreditoRetenciones);
                    var mAntAdq = mayores.FirstOrDefault(m => m.Anio == anioAnt && m.Mes == mesAnt && m.TipoMayor == TipoMayorContable.CreditoAdquisiciones);
                    decimal saldoSriInicio = p0.Dec605 + p0.Dec606;

                    if (mAntRet != null || mAntAdq != null)
                    {
                        decimal saldoContableAntecedente = (mAntRet != null ? mAntRet.SaldoFinal : 0m) + (mAntAdq != null ? mAntAdq.SaldoFinal : 0m);
                        string archOrigen = mAntRet != null ? mAntRet.ArchivoOrigen : (mAntAdq != null ? mAntAdq.ArchivoOrigen : "Mayor contable");
                        string ctaOrigen = mAntRet != null ? (mAntRet.CodigoCuenta + " - " + mAntRet.NombreCuenta) : (mAntAdq != null ? (mAntAdq.CodigoCuenta + " - " + mAntAdq.NombreCuenta) : "");
                        decimal dif = saldoContableAntecedente - saldoSriInicio;
                        string colorDif = Math.Abs(dif) < 0.01m ? "#15803d" : "#b91c1c";

                        litAntecedenteSaldoInicialSoporte.Text = string.Format(
                            "<div style='background:#fffbeb; border:1px solid #fef08a; border-radius:6px; padding:10px 14px; margin-bottom:14px; font-size:0.78rem;'>" +
                            "<div style='display:flex; justify-content:space-between; align-items:flex-start; flex-wrap:wrap; gap:10px;'>" +
                            "<div><strong style='color:#92400e; font-size:0.82rem; display:flex; align-items:center; gap:6px;'>" +
                            "<i class='fa fa-history'></i> Soporte de Antecedente Contable para Saldo Inicial ({0:D2}/{1})</strong>" +
                            "<p style='color:#78350f; margin:3px 0 6px 0; line-height:1.35;'>" +
                            "Se detectó un mayor contable previo del mes <strong>{0:D2}/{1}</strong> (Cuenta: <code>{2}</code> | Archivo: <em>{3}</em>)." +
                            "<br/>Saldo contable de cierre: <strong style='font-family:Consolas; color:#0f172a;'>${4:N2}</strong> vs. Declaración SRI inicio ({5}): <strong style='font-family:Consolas; color:#0f172a;'>${6:N2}</strong> (Diferencia: <strong style='color:{7}; font-family:Consolas;'>${8:N2}</strong>).</p></div>" +
                            "<div><button type='button' class='aa-btn aa-btn-sm aa-btn-secondary' onclick=\"document.getElementById('{9}').value='SI'; document.getElementById('{10}').value='{11}'; return false;\" style='font-size:0.74rem; white-space:nowrap;'>" +
                            "<i class='fa fa-arrow-down'></i> Usar Saldo Contable Antecedente</button></div></div>" +
                            "<div style='padding-top:4px; border-top:1px dashed #fef08a; font-size:0.73rem; color:#92400e;'>" +
                            "<i class='fa fa-shield'></i> <em>Regla de Control:</em> El sistema <strong>no traslada automáticamente</strong> este saldo para preservar la declaración oficial del SRI. Si valida que la contabilidad reconstruye la cadena correctamente, presione el botón o seleccione 'SÍ' en el ingreso manual.</div></div>",
                            mesAnt, anioAnt,
                            HttpUtility.HtmlEncode(ctaOrigen),
                            HttpUtility.HtmlEncode(archOrigen),
                            saldoContableAntecedente,
                            HttpUtility.HtmlEncode(p0.NombrePeriodo),
                            saldoSriInicio,
                            colorDif,
                            dif,
                            ddlIngresoCreditoInicialManual.ClientID,
                            txtValorCreditoInicialConsiderar.ClientID,
                            saldoContableAntecedente.ToString("F2", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        litAntecedenteSaldoInicialSoporte.Text = string.Format(
                            "<div style='background:#f8fafc; border:1px solid #e2e8f0; border-radius:6px; padding:8px 12px; margin-bottom:12px; font-size:0.76rem; color:#475569;'>" +
                            "<i class='fa fa-info-circle' style='color:#0284c7;'></i> <strong>Control de Saldo Inicial:</strong> Se utiliza el valor oficial declarado en el Formulario 104 del SRI (${0:N2}). No se registran mayores contables antecedentes para cotejo previo.</div>",
                            saldoSriInicio);
                    }
                }

                bool obligado = AplicaCriterioContable;
                var columnas = ConstruirColumnasAnalisisAut(res.Periodos, mayores, obligado);

                if (litMatrizAnalisisAutHorizontal != null)
                {
                    litMatrizAnalisisAutHorizontal.Text = RenderizarMatrizAnalisisAutHorizontal(columnas);
                }

                if (litResumenRetencionesHorizontal != null)
                {
                    litResumenRetencionesHorizontal.Text = RenderizarResumenRetencionesCompensadas(columnas);
                }
            }
            catch (Exception ex)
            {
                MostrarError("Error al cargar la Hoja 3 (Análisis Aut.): " + ex.Message);
            }
        }

        protected void btnGuardarConsideraciones_Click(object sender, EventArgs e)
        {
            try
            {
                decimal? monto = null;
                if (ddlIngresoCreditoInicialManual.SelectedValue == "SI")
                {
                    decimal valor;
                    if (!decimal.TryParse(txtValorCreditoInicialConsiderar.Text, NumberStyles.Number, EcCulture, out valor) || valor < 0)
                        throw new InvalidOperationException("Ingrese un saldo inicial válido y no negativo.");
                    monto = valor;
                }
                new ArrastreIvaRepository().GuardarSaldoInicialManual(TargetOrdenId, monto, ObtenerUsuarioAsesorId());
                CargarHojaAnalisisAut();
                MostrarExito("Consideraciones de Hoja 3 actualizadas y recálculo automático aplicado.");
            }
            catch (Exception ex)
            {
                MostrarError("Error al guardar consideraciones: " + ex.Message);
            }
        }

        private class AnalisisAutColumnaMes
        {
            public string PeriodoNombre { get; set; }
            public int Anio { get; set; }
            public int Mes { get; set; }
            public bool EsPrimerMes { get; set; }

            public decimal R7_Dec { get; set; }
            public decimal? R7_Mayor { get; set; }
            public decimal? R7_Fisico { get; set; }
            public decimal R7_Cad { get; set; }

            public decimal R8_Dec { get; set; }
            public decimal? R8_Mayor { get; set; }
            public decimal? R8_Fisico { get; set; }
            public decimal R8_Cad { get; set; }

            public decimal R9_Dec { get; set; }
            public decimal? R9_Mayor { get; set; }
            public decimal? R9_Fisico { get; set; }
            public decimal R9_Cad { get; set; }

            public decimal R10_Dec { get; set; }
            public decimal? R10_Mayor { get; set; }
            public string R10_MayorMotivoVacio { get; set; }
            public decimal? R10_Fisico { get; set; }
            public decimal R10_Cad { get; set; }

            public decimal R11_Dec { get; set; }
            public decimal? R11_Mayor { get; set; }
            public string R11_MayorMotivoVacio { get; set; }
            public decimal? R11_Fisico { get; set; }
            public decimal R11_Cad { get; set; }

            public decimal R12_Dec { get; set; }
            public decimal? R12_Mayor { get; set; }
            public decimal? R12_Fisico { get; set; }
            public decimal R12_Cad { get; set; }

            public decimal R13_Dec { get; set; }
            public decimal? R13_Mayor { get; set; }
            public decimal? R13_Fisico { get; set; }
            public decimal R13_Cad { get; set; }

            public decimal R14_Dec { get; set; }
            public decimal? R14_Mayor { get; set; }
            public decimal? R14_Fisico { get; set; }
            public decimal R14_Cad { get; set; }

            public decimal R15_Dec { get; set; }
            public decimal? R15_Mayor { get; set; }
            public string R15_MayorMotivoVacio { get; set; }
            public decimal? R15_Fisico { get; set; }
            public decimal R15_Cad { get; set; }

            public decimal R16_Dec { get; set; }
            public decimal? R16_Mayor { get; set; }
            public string R16_MayorMotivoVacio { get; set; }
            public decimal? R16_Fisico { get; set; }
            public decimal R16_Cad { get; set; }

            public decimal R17_Dec { get; set; }
            public decimal? R17_Mayor { get; set; }
            public decimal? R17_Fisico { get; set; }
            public decimal R17_Cad { get; set; }

            public decimal R18_Cad { get; set; }

            public string EstadoConciliacion { get; set; }
            public string EstadoBadgeClass { get; set; }
        }

        private string ObtenerMotivoMayorVacio(
            string tipoMayor,
            int anio,
            int mes,
            List<ArrastreCuentaMayorDto> todosMayores,
            bool hayVistaPreviaPendiente)
        {
            if (hayVistaPreviaPendiente)
            {
                return "Archivo cargado en vista previa pero pendiente de confirmación";
            }

            var mayoresDelRubro = todosMayores != null
                ? todosMayores.Where(m => m.TipoMayor == tipoMayor).ToList()
                : new List<ArrastreCuentaMayorDto>();

            if (mayoresDelRubro.Count == 0)
            {
                return "Falta cargar el mayor contable de este rubro";
            }

            bool soloAntecedentes = mayoresDelRubro.All(m => ClasificarRangoPeriodo(m.Anio, m.Mes) == "ANTECEDENTE");
            if (soloAntecedentes)
            {
                return "Solo existen antecedentes históricos de este rubro (anteriores a la orden)";
            }

            var movPeriodo = mayoresDelRubro.FirstOrDefault(m => m.Anio == anio && m.Mes == mes);
            if (movPeriodo == null)
            {
                return "Período no encontrado en el archivo del mayor contable cargado";
            }

            return "Cuenta registrada con movimientos en cero o sin saldo en este período";
        }

        private List<AnalisisAutColumnaMes> ConstruirColumnasAnalisisAut(
            List<ArrastrePeriodoDto> periodos,
            List<ArrastreCuentaMayorDto> todosMayores,
            bool obligado)
        {
            var resultado = new List<AnalisisAutColumnaMes>();
            if (periodos == null || periodos.Count == 0) return resultado;

            bool hayPreviewMayor = Session != null && Session["Mayor_Preview_" + TargetOrdenId] != null;

            for (int i = 0; i < periodos.Count; i++)
            {
                var p = periodos[i];
                var col = new AnalisisAutColumnaMes
                {
                    PeriodoNombre = p.NombrePeriodo,
                    Anio = p.Anio,
                    Mes = p.Mes,
                    EsPrimerMes = (i == 0)
                };

                // R7: Saldo crédito tributario del mes anterior
                col.R7_Dec = p.Dec605 + p.Dec606;
                col.R7_Cad = p.SaldoAnteriorAdquisicionesAjustado + p.SaldoAnteriorRetencionesAjustado;

                // R8: (-) Devolución crédito tributario retenciones
                col.R8_Dec = p.Dec613;
                col.R8_Cad = p.Dec613;

                // R9: Saldo crédito tributario del mes anterior aplicable
                col.R9_Dec = col.R7_Dec - col.R8_Dec;
                col.R9_Cad = col.R7_Cad - col.R8_Cad;

                // R10: Total impuesto a liquidar en este mes - IVA ventas
                col.R10_Dec = p.Dec499;
                col.R10_Mayor = p.MayorDebitoVentas;
                if (!p.MayorDebitoVentas.HasValue)
                {
                    col.R10_MayorMotivoVacio = ObtenerMotivoMayorVacio(TipoMayorContable.IvaVentas, p.Anio, p.Mes, todosMayores, hayPreviewMayor);
                }
                col.R10_Cad = p.BaseDebitoAjustado;

                // R11: Crédito tributario aplicable - IVA compras
                col.R11_Dec = p.Dec564;
                col.R11_Mayor = p.MayorCreditoCompras;
                if (!p.MayorCreditoCompras.HasValue)
                {
                    col.R11_MayorMotivoVacio = ObtenerMotivoMayorVacio(TipoMayorContable.IvaCompras, p.Anio, p.Mes, todosMayores, hayPreviewMayor);
                }
                col.R11_Cad = p.BaseCreditoAjustado;

                // R12: Impuesto causado (Total IVA)
                col.R12_Dec = p.Dec601;
                col.R12_Cad = p.ImpuestoCausadoAjustado;

                // R13: Crédito tributario del mes
                col.R13_Dec = p.Dec602;
                col.R13_Cad = p.CreditoMesAjustado;

                // R14: Saldo crédito tributario del mes anterior
                col.R14_Dec = p.Dec605 + p.Dec606;
                col.R14_Cad = col.R9_Cad;

                // R15: Retenciones en la fuente de IVA que le han efectuado
                col.R15_Dec = p.Dec609;
                col.R15_Mayor = p.MayorRetenciones;
                if (!p.MayorRetenciones.HasValue)
                {
                    col.R15_MayorMotivoVacio = ObtenerMotivoMayorVacio(TipoMayorContable.RetencionesIva, p.Anio, p.Mes, todosMayores, hayPreviewMayor);
                }
                col.R15_Fisico = p.TieneLevantamientoFisico ? (decimal?)p.FisicoRetenciones : (p.FisicoRetenciones > 0 ? p.FisicoRetenciones : (decimal?)null);

                col.R15_Cad = p.RetencionAuditada;
                col.R18_Cad = p.RetencionesNoCompensadasMes;

                // R16: Saldo crédito tributario para el próximo mes
                col.R16_Dec = p.Dec615 + p.Dec617;
                col.R16_Mayor = p.MayorSaldoFinal;
                if (!p.MayorSaldoFinal.HasValue)
                {
                    col.R16_MayorMotivoVacio = ObtenerMotivoMayorVacio(TipoMayorContable.CreditoRetenciones, p.Anio, p.Mes, todosMayores, hayPreviewMayor);
                }
                col.R16_Cad = p.SaldoProxAdquisicionesAjustado + p.SaldoProxRetencionesAjustado;

                // R17: Resumen impositivo (Subtotal a pagar)
                col.R17_Dec = p.Dec620;
                col.R17_Cad = p.SubtotalPagarAjustado;

                // Estado de Auditoría y Conciliación
                if (obligado && (!p.MayorDebitoVentas.HasValue || !p.MayorCreditoCompras.HasValue || !p.MayorRetenciones.HasValue))
                {
                    col.EstadoConciliacion = "PENDIENTE DE MAYORES";
                    col.EstadoBadgeClass = "aa-badge aa-badge-warn";
                }
                else if (Math.Abs(col.R10_Dec - col.R10_Cad) > 0.01m || Math.Abs(col.R11_Dec - col.R11_Cad) > 0.01m || Math.Abs(col.R15_Dec - col.R15_Cad) > 0.01m)
                {
                    col.EstadoConciliacion = "CON DIFERENCIAS";
                    col.EstadoBadgeClass = "aa-badge aa-badge-danger";
                }
                else
                {
                    col.EstadoConciliacion = "CONCILIADO EXACTO";
                    col.EstadoBadgeClass = "aa-badge aa-badge-success";
                }

                resultado.Add(col);
            }

            return resultado;
        }

        private string RenderizarMatrizAnalisisAutHorizontal(List<AnalisisAutColumnaMes> meses)
        {
            if (meses == null || meses.Count == 0) return "";

            var sb = new StringBuilder();
            sb.Append("<table class=\"aa-matriz-table\">");

            // Encabezados
            sb.Append("<thead>");
            sb.Append("<tr style=\"background:#0e6687; color:#ffffff;\">");
            sb.Append("<th class=\"aa-col-sticky\" rowspan=\"2\" style=\"background:#0e6687; color:#ffffff; vertical-align:middle; text-align:left; font-size:0.84rem; padding:8px 10px;\">CONCEPTO</th>");
            foreach (var m in meses)
            {
                sb.AppendFormat("<th colspan=\"4\" class=\"aa-aut-header-mes\">{0}</th>", HttpUtility.HtmlEncode(m.PeriodoNombre));
            }
            sb.Append("</tr>");

            sb.Append("<tr>");
            for (int i = 0; i < meses.Count; i++)
            {
                string colCadenaTitulo = (i == 0) ? "VALOR CADENA" : "VALOR DE CÁLCULO";
                sb.Append("<th class=\"aa-aut-subcol\">DECLARADO</th>");
                sb.Append("<th class=\"aa-aut-subcol\">MAYOR</th>");
                sb.Append("<th class=\"aa-aut-subcol\">FÍSICO</th>");
                sb.AppendFormat("<th class=\"aa-aut-subcol aa-aut-cadena-col\">{0}</th>", colCadenaTitulo);
            }
            sb.Append("</tr>");
            sb.Append("</thead>");

            // Filas
            sb.Append("<tbody>");

            // R7
            RenderizarFilaAnalisisAut(sb, "SALDO CRÉDITO TRIBUTARIO DEL MES ANTERIOR", meses, m => m.R7_Dec, m => m.R7_Mayor, m => m.R7_Fisico, m => m.R7_Cad);

            // R8
            RenderizarFilaAnalisisAut(sb, "(-) DEVOLUCION CREDITO TRIBUTARIO RETENCIONES", meses, m => m.R8_Dec, m => m.R8_Mayor, m => m.R8_Fisico, m => m.R8_Cad);

            // R9
            RenderizarFilaAnalisisAut(sb, "SALDO CRÉDITO TRIBUTARIO DEL MES ANTERIOR APLICABLE", meses, m => m.R9_Dec, m => m.R9_Mayor, m => m.R9_Fisico, m => m.R9_Cad);

            // R10
            RenderizarFilaAnalisisAut(sb, "TOTAL IMPUESTO A LIQUIDAR EN ESTE MES- IVA VENTAS", meses, m => m.R10_Dec, m => m.R10_Mayor, m => m.R10_Fisico, m => m.R10_Cad, m => m.R10_MayorMotivoVacio);

            // R11
            RenderizarFilaAnalisisAut(sb, "CREDITO TRIBUTARIO APLICABLE-IVA COMPRAS", meses, m => m.R11_Dec, m => m.R11_Mayor, m => m.R11_Fisico, m => m.R11_Cad, m => m.R11_MayorMotivoVacio);

            // R12
            RenderizarFilaAnalisisAut(sb, "IMPUESTO CAUSADO (TOTAL IVA)", meses, m => m.R12_Dec, m => m.R12_Mayor, m => m.R12_Fisico, m => m.R12_Cad);

            // R13
            RenderizarFilaAnalisisAut(sb, "CREDITO TRIBUTARIO DEL MES", meses, m => m.R13_Dec, m => m.R13_Mayor, m => m.R13_Fisico, m => m.R13_Cad);

            // R14
            RenderizarFilaAnalisisAut(sb, "SALDO CRÉDITO TRIBUTARIO DEL MES ANTERIOR", meses, m => m.R14_Dec, m => m.R14_Mayor, m => m.R14_Fisico, m => m.R14_Cad);

            // R15
            RenderizarFilaAnalisisAut(sb, "RETENCIONES EN LA FUENTE DE IVA QUE LE HAN EFECTUADO", meses, m => m.R15_Dec, m => m.R15_Mayor, m => m.R15_Fisico, m => m.R15_Cad, m => m.R15_MayorMotivoVacio);

            // R16
            RenderizarFilaAnalisisAut(sb, "SALDO CRÉDITO TRIBUTARIO PARA EL PRÓXIMO MES", meses, m => m.R16_Dec, m => m.R16_Mayor, m => m.R16_Fisico, m => m.R16_Cad, m => m.R16_MayorMotivoVacio);

            // R17
            RenderizarFilaAnalisisAut(sb, "RESUMEN IMPOSITIVO (SUBTOTAL A PAGAR)", meses, m => m.R17_Dec, m => m.R17_Mayor, m => m.R17_Fisico, m => m.R17_Cad);

            // R18 (Fila destacada azul)
            sb.Append("<tr class=\"aa-row-ret-devolver\">");
            sb.Append("<td class=\"aa-col-sticky\" style=\"font-weight:800; font-size:0.80rem; padding:6px 10px;\">RETENCIONES ANALIZADAS A DEVOLVER</td>");
            foreach (var m in meses)
            {
                sb.Append("<td style=\"text-align:right;\">-</td>");
                sb.Append("<td style=\"text-align:right;\">-</td>");
                sb.Append("<td style=\"text-align:right;\">-</td>");
                sb.AppendFormat("<td style=\"text-align:right; font-family:Consolas, monospace; font-weight:800; font-size:0.84rem; background:#005a9c;\">{0}</td>",
                    m.R18_Cad == 0 ? "-" : m.R18_Cad.ToString("N2", CultureInfo.InvariantCulture));
            }
            sb.Append("</tr>");

            // Fila de Estado de Auditoría / Conciliación
            sb.Append("<tr style=\"background:#f8fafc;\">");
            sb.Append("<td class=\"aa-col-sticky\" style=\"font-weight:700; color:#334155; font-size:0.78rem;\">ESTADO DE CONCILIACIÓN</td>");
            foreach (var m in meses)
            {
                sb.AppendFormat("<td colspan=\"4\" style=\"text-align:center; padding:6px 4px;\"><span class=\"{0}\">{1}</span></td>",
                    m.EstadoBadgeClass, m.EstadoConciliacion);
            }
            sb.Append("</tr>");

            sb.Append("</tbody>");
            sb.Append("</table>");

            return sb.ToString();
        }

        private static void RenderizarFilaAnalisisAut(
            StringBuilder sb,
            string concepto,
            List<AnalisisAutColumnaMes> meses,
            Func<AnalisisAutColumnaMes, decimal?> getDec,
            Func<AnalisisAutColumnaMes, decimal?> getMayor,
            Func<AnalisisAutColumnaMes, decimal?> getFisico,
            Func<AnalisisAutColumnaMes, decimal?> getCad,
            Func<AnalisisAutColumnaMes, string> getMayorMotivoVacio = null)
        {
            sb.Append("<tr>");
            sb.AppendFormat("<td class=\"aa-col-sticky\" style=\"font-weight:600; color:#1e293b; font-size:0.80rem; padding:5px 8px;\">{0}</td>", HttpUtility.HtmlEncode(concepto));

            foreach (var m in meses)
            {
                decimal? dec = getDec != null ? getDec(m) : null;
                decimal? may = getMayor != null ? getMayor(m) : null;
                decimal? fis = getFisico != null ? getFisico(m) : null;
                decimal? cad = getCad != null ? getCad(m) : null;

                sb.AppendFormat("<td style=\"text-align:right; font-family:Consolas, monospace; font-size:0.78rem;\">{0}</td>", FormatearAut(dec));

                if (may.HasValue)
                {
                    sb.AppendFormat("<td style=\"text-align:right; font-family:Consolas, monospace; font-size:0.78rem;\">{0}</td>", FormatearAut(may));
                }
                else if (getMayorMotivoVacio != null)
                {
                    string motivo = getMayorMotivoVacio(m);
                    if (!string.IsNullOrEmpty(motivo))
                    {
                        string badgeCorta = "Sin mayor";
                        if (motivo.Contains("Período no encontrado")) badgeCorta = "Mes no hallado";
                        else if (motivo.Contains("antecedentes históricos")) badgeCorta = "Solo antecedente";
                        else if (motivo.Contains("pendiente de confirmación")) badgeCorta = "Pendiente conf.";
                        else if (motivo.Contains("movimientos en cero")) badgeCorta = "Saldo 0.00";

                        sb.AppendFormat(
                            "<td style=\"text-align:center; padding:2px;\">" +
                            "<span title=\"{0}\" style=\"display:inline-block; font-size:0.67rem; color:#b45309; background:#fffbeb; border:1px dashed #fcd34d; padding:1px 4px; border-radius:3px; cursor:help; font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;\">" +
                            "<i class=\"fa fa-info-circle\"></i> {1}</span></td>",
                            HttpUtility.HtmlAttributeEncode(motivo),
                            HttpUtility.HtmlEncode(badgeCorta));
                    }
                    else
                    {
                        sb.Append("<td style=\"text-align:right; font-family:Consolas, monospace; font-size:0.78rem;\">-</td>");
                    }
                }
                else
                {
                    sb.Append("<td style=\"text-align:right; font-family:Consolas, monospace; font-size:0.78rem;\">-</td>");
                }

                sb.AppendFormat("<td style=\"text-align:right; font-family:Consolas, monospace; font-size:0.78rem;\">{0}</td>", FormatearAut(fis));
                sb.AppendFormat("<td style=\"text-align:right; font-family:Consolas, monospace; font-size:0.80rem; font-weight:700; background:#f0f9ff; color:#0369a1;\">{0}</td>", FormatearAut(cad));
            }
            sb.Append("</tr>");
        }

        private static string FormatearAut(decimal? val)
        {
            if (!val.HasValue) return "-";
            if (Math.Abs(val.Value) < 0.005m) return "-";
            return val.Value.ToString("N2", CultureInfo.InvariantCulture);
        }

        private string RenderizarResumenRetencionesCompensadas(List<AnalisisAutColumnaMes> meses)
        {
            if (meses == null || meses.Count == 0) return "";

            var sb = new StringBuilder();
            sb.Append("<table class=\"aa-matriz-table\">");
            sb.Append("<thead>");
            sb.Append("<tr style=\"background:#0e6687; color:#ffffff;\">");
            sb.Append("<th style=\"padding:7px 10px; text-align:left; font-size:0.80rem;\">PERÍODO</th>");
            sb.Append("<th style=\"padding:7px 10px; text-align:right; font-size:0.80rem;\">IMPUESTO GENERADO</th>");
            sb.Append("<th style=\"padding:7px 10px; text-align:right; font-size:0.80rem;\">RETENCIONES</th>");
            sb.Append("<th style=\"padding:7px 10px; text-align:right; font-size:0.80rem;\">SALDO</th>");
            sb.Append("<th style=\"padding:7px 10px; text-align:center; font-size:0.80rem;\">ESTADO</th>");
            sb.Append("</tr>");
            sb.Append("</thead>");

            sb.Append("<tbody>");
            decimal totalImpuesto = 0m;
            decimal totalRetenciones = 0m;
            decimal totalSaldo = 0m;

            foreach (var m in meses)
            {
                decimal impGen = m.R17_Cad;
                decimal ret = m.R18_Cad;
                decimal saldo = impGen - ret;

                totalImpuesto += impGen;
                totalRetenciones += ret;
                totalSaldo += saldo;

                string badge;
                if (ret > 0)
                    badge = "<span class=\"aa-badge aa-badge-success\">DISPONIBLE PARA DEVOLUCIÓN</span>";
                else if (impGen > 0)
                    badge = "<span class=\"aa-badge aa-badge-danger\">IMPUESTO POR PAGAR</span>";
                else
                    badge = "<span class=\"aa-badge aa-badge-neutral\">COMPENSADO</span>";

                string saldoTexto = (saldo < 0)
                    ? string.Format("({0:N2})", Math.Abs(saldo))
                    : (saldo == 0 ? "-" : saldo.ToString("N2", CultureInfo.InvariantCulture));

                string saldoColor = saldo < 0 ? "#15803d" : (saldo > 0 ? "#dc2626" : "#64748b");

                sb.Append("<tr>");
                sb.AppendFormat("<td style=\"font-weight:700; color:#0f172a; padding:6px 10px;\">{0}</td>", HttpUtility.HtmlEncode(m.PeriodoNombre));
                sb.AppendFormat("<td style=\"text-align:right; font-family:Consolas, monospace; padding:6px 10px;\">{0}</td>", impGen == 0 ? "-" : impGen.ToString("N2", CultureInfo.InvariantCulture));
                sb.AppendFormat("<td style=\"text-align:right; font-family:Consolas, monospace; font-weight:700; color:#0284c7; padding:6px 10px;\">{0}</td>", ret == 0 ? "-" : ret.ToString("N2", CultureInfo.InvariantCulture));
                sb.AppendFormat("<td style=\"text-align:right; font-family:Consolas, monospace; font-weight:700; color:{0}; padding:6px 10px;\">{1}</td>", saldoColor, saldoTexto);
                sb.AppendFormat("<td style=\"text-align:center; padding:6px 10px;\">{0}</td>", badge);
                sb.Append("</tr>");
            }

            // Fila Total General
            string totSaldoTexto = (totalSaldo < 0)
                ? string.Format("({0:N2})", Math.Abs(totalSaldo))
                : (totalSaldo == 0 ? "-" : totalSaldo.ToString("N2", CultureInfo.InvariantCulture));

            string totSaldoColor = totalSaldo < 0 ? "#15803d" : (totalSaldo > 0 ? "#dc2626" : "#0f172a");

            sb.Append("<tr class=\"aa-row-total\">");
            sb.Append("<td style=\"font-weight:800; padding:8px 10px;\">TOTAL GENERAL</td>");
            sb.AppendFormat("<td style=\"text-align:right; font-family:Consolas, monospace; font-weight:800; padding:8px 10px;\">{0}</td>", totalImpuesto == 0 ? "-" : totalImpuesto.ToString("N2", CultureInfo.InvariantCulture));
            sb.AppendFormat("<td style=\"text-align:right; font-family:Consolas, monospace; font-weight:800; color:#0369a1; padding:8px 10px;\">{0}</td>", totalRetenciones == 0 ? "-" : totalRetenciones.ToString("N2", CultureInfo.InvariantCulture));
            sb.AppendFormat("<td style=\"text-align:right; font-family:Consolas, monospace; font-weight:800; color:{0}; padding:8px 10px;\">{1}</td>", totSaldoColor, totSaldoTexto);
            sb.Append("<td style=\"text-align:center; padding:8px 10px;\"><span class=\"aa-badge aa-badge-info\">CONSOLIDADO</span></td>");
            sb.Append("</tr>");

            sb.Append("</tbody>");
            sb.Append("</table>");

            return sb.ToString();
        }

        private void AplicarVisibilidadMayoresSegunVenta()
        {
            bool esPn = EsIvaNaturales;
            bool? cond = ObligacionContableVenta;
            bool mostrarMayores = !esPn || cond != false;
            bool mostrarAlertaIndeterminada = esPn && cond == null;

            if (pnlSeccionMayoresContables != null)
                pnlSeccionMayoresContables.Visible = mostrarMayores;
            if (pnlAlertaMayoresPnIndeterminada != null)
                pnlAlertaMayoresPnIndeterminada.Visible = mostrarAlertaIndeterminada;
        }

        private void CargarHojaLevantamiento()
        {
            AplicarVisibilidadMayoresSegunVenta();
            bool esPnNoObligada = EsIvaNaturales && ObligacionContableVenta == false;

            if (litAyudaContextualLevantamiento != null)
            {
                if (esPnNoObligada)
                {
                    litAyudaContextualLevantamiento.Text =
                        "<div style='background:#f0fdf4; border:1px solid #bbf7d0; border-radius:8px; padding:12px 16px; margin-bottom:18px; font-size:0.80rem;'>" +
                        "<h4 style='font-size:0.88rem; font-weight:700; color:#166534; margin:0 0 6px 0;'>" +
                        "<i class='fa fa-lightbulb-o'></i> Integración entre LEVANTAMIENTO (Hoja 4) y ANÁLISIS AUT. (Hoja 3) — Persona Natural No Obligada</h4>" +
                        "<p style='color:#14532d; margin:0; line-height:1.4;'>" +
                        "La venta original registra <strong>No obligado a llevar contabilidad</strong>. Conforme a la normativa vigente, el soporte en esta hoja corresponde exclusivamente a los comprobantes de retención (Apartado 4.1), sin exigir mayores contables.</p></div>";
                }
                else
                {
                    litAyudaContextualLevantamiento.Text =
                        "<div style='background:#f0fdf4; border:1px solid #bbf7d0; border-radius:8px; padding:12px 16px; margin-bottom:18px; font-size:0.80rem;'>" +
                        "<h4 style='font-size:0.88rem; font-weight:700; color:#166534; margin:0 0 6px 0;'>" +
                        "<i class='fa fa-lightbulb-o'></i> Integración entre LEVANTAMIENTO (Hoja 4) y ANÁLISIS AUT. (Hoja 3)</h4>" +
                        "<p style='color:#14532d; margin:0 0 6px 0; line-height:1.4;'>" +
                        "En esta hoja se levanta y homologa la documentación tributaria y los 5 mayores contables de la empresa. Su integración opera con estas reglas:</p>" +
                        "<ul style='margin:0 0 0 16px; padding:0; color:#166534; line-height:1.45;'>" +
                        "<li><strong>Períodos en Rango:</strong> Alimentan automáticamente las columnas <em>MAYOR</em> en Hoja 3 (Ventas Fila 10, Compras Fila 11, Retenciones Fila 15 y Saldo Fila 16).</li>" +
                        "<li><strong>Antecedentes Históricos:</strong> Períodos anteriores a la orden. Quedan como soporte documental sin alterar las declaraciones del trámite, y se utilizan para cotejar el saldo inicial de crédito tributario en Hoja 3.</li>" +
                        "<li><strong>Certeza:</strong> Mide exclusivamente la correspondencia del código/nombre con el rubro SRI. No certifica saldos contables ni conciliación.</li>" +
                        "</ul></div>";
                }
            }
            CargarComprobantes();
            if (pnlSeccionMayoresContables == null || pnlSeccionMayoresContables.Visible)
                CargarMayores();
        }

        private void CargarHojaResumen()
        {
            CargarResumen();
        }

        private void CargarHojaTablas()
        {
            if (!EsIvaNaturales && chkObligadoContabilidad != null)
            {
                chkObligadoContabilidad.Visible = true;
                chkObligadoContabilidad.Checked = AplicaCriterioContable;
            }
            CargarCadenaYConciliacion();
        }

        private void CargarHojaCalculoReal()
        {
            try
            {
                var res = ObtenerResultadoCalculo();
                bool tienePeriodos = res.Periodos != null && res.Periodos.Count > 0;

                if (pnlSinCalculoReal != null) pnlSinCalculoReal.Visible = !tienePeriodos;
                if (tblCalculoReal != null) tblCalculoReal.Visible = tienePeriodos;

                if (!tienePeriodos) return;

                var repo = new ArrastreIvaRepository();
                var comps = repo.ObtenerComprobantes(TargetOrdenId) ?? new List<ArrastreComprobanteDto>();
                int totalComps = comps.Count;
                int compPendientes = comps.Count(c => !c.EsAprobado || string.Equals(c.EstadoAprobacion, EstadoAprobacionComprobante.Pendiente, StringComparison.OrdinalIgnoreCase));

                if (pnlAlertaComprobantesCalculoReal != null && litAlertaComprobantesCalculoReal != null)
                {
                    if (compPendientes > 0)
                    {
                        pnlAlertaComprobantesCalculoReal.Visible = true;
                        litAlertaComprobantesCalculoReal.Text = string.Format(
                            "<strong>Comprobantes Pendientes de Aprobaci&oacute;n:</strong> Existen {0} comprobante(s) de retenci&oacute;n en estado <strong>PENDIENTE</strong> en la Hoja 4 (Levantamiento). Conforme a la normativa tributaria del SRI, &uacute;nicamente los comprobantes formalmente <strong>APROBADOS</strong> y no caducados sustentan retenciones validadas. Los per&iacute;odos con comprobantes pendientes se computan temporalmente en $0.00.",
                            compPendientes);
                    }
                    else if (totalComps == 0)
                    {
                        pnlAlertaComprobantesCalculoReal.Visible = true;
                        litAlertaComprobantesCalculoReal.Text = "<strong>Sin Levantamiento F&iacute;sico de Comprobantes:</strong> No se han registrado comprobantes de retenci&oacute;n en la Hoja 4 (Levantamiento). Las <strong>Retenciones Validadas SRI</strong> se computan en <strong>$0.00</strong> por requerir sustento documental f&iacute;sico aprobado.";
                    }
                    else
                    {
                        pnlAlertaComprobantesCalculoReal.Visible = false;
                    }
                }

                decimal saldoAcumuladoReal = res.Periodos.Count > 0 ? res.Periodos[0].Dec606 : 0m;

                var lista = new List<ArrastreCalculoRealDto>();
                foreach (var p in res.Periodos)
                {
                    decimal retValida = Math.Min(p.Dec609, p.FisicoRetenciones);
                    decimal deficitAdq = Math.Max(0, p.Dec601 - p.Dec602 - p.Dec605);
                    saldoAcumuladoReal = Math.Max(0, saldoAcumuladoReal - deficitAdq + retValida - p.Dec613);

                    lista.Add(new ArrastreCalculoRealDto
                    {
                        NombrePeriodo = !string.IsNullOrWhiteSpace(p.NombrePeriodo)
                            ? p.NombrePeriodo
                            : string.Format("{0:00}/{1}", p.Mes, p.Anio),
                        RetDeclaradas = p.Dec609,
                        RetValidadas = retValida,
                        SaldoDeclarado617 = p.Dec617,
                        SaldoAuditado617 = p.SaldoProxRetencionesAjustado,
                        SaldoReal617 = p.SaldoProxRetencionesReal > 0 ? p.SaldoProxRetencionesReal : saldoAcumuladoReal,
                        Aplicabilidad = AplicaCriterioContable
                            ? "Escenario tributario de referencia"
                            : "100% Elegible (PN No Obligada)"
                    });
                }

                if (rptCalculoReal != null)
                {
                    rptCalculoReal.DataSource = lista;
                    rptCalculoReal.DataBind();
                }
            }
            catch (Exception ex)
            {
                MostrarError("Error al cargar la Hoja 7 (Cálculo Real): " + ex.Message);
            }
        }

        private void CargarHojaDecRecalculada()
        {
            try
            {
                var res = ObtenerResultadoCalculo();
                bool tienePeriodos = res.Periodos != null && res.Periodos.Count > 0;

                if (pnlSinDecRecalculada != null) pnlSinDecRecalculada.Visible = !tienePeriodos;
                if (tblDecRecalculada != null) tblDecRecalculada.Visible = tienePeriodos;

                if (!tienePeriodos) return;

                if (ddlPeriodoDecRecalculada != null && ddlPeriodoDecRecalculada.Items.Count == 0)
                {
                    foreach (var p in res.Periodos)
                    {
                        ddlPeriodoDecRecalculada.Items.Add(new ListItem(p.NombrePeriodo, string.Format("{0}_{1}", p.Anio, p.Mes)));
                    }
                }

                ActualizarDetalleDecRecalculada(res);
            }
            catch (Exception ex)
            {
                MostrarError("Error al cargar la Hoja 8 (Dec. Recalculada): " + ex.Message);
            }
        }

        protected void ddlPeriodoDecRecalculada_SelectedIndexChanged(object sender, EventArgs e)
        {
            var res = ObtenerResultadoCalculo();
            ActualizarDetalleDecRecalculada(res);
        }

        private void ActualizarDetalleDecRecalculada(CalculoCadenaResultado res)
        {
            if (res.Periodos.Count == 0) return;

            int anio = res.Periodos[0].Anio;
            int mes = res.Periodos[0].Mes;

            if (ddlPeriodoDecRecalculada != null && !string.IsNullOrEmpty(ddlPeriodoDecRecalculada.SelectedValue))
            {
                var parts = ddlPeriodoDecRecalculada.SelectedValue.Split('_');
                if (parts.Length == 2)
                {
                    int.TryParse(parts[0], out anio);
                    int.TryParse(parts[1], out mes);
                }
            }

            var p = res.Periodos.FirstOrDefault(item => item.Anio == anio && item.Mes == mes) ?? res.Periodos[0];

            var filas = new List<ArrastreDecRecalculadaFilaDto>
            {
                new ArrastreDecRecalculadaFilaDto { Casilla = "411", Descripcion = "Ventas gravadas tarifa diferente de cero", ValorOriginal = p.Dec411, ValorRecalculado = p.Dec411, FormulaAplicada = "Dato directo", FuenteOrigen = "Formulario 104" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "419", Descripcion = "Total ventas y otras operaciones", ValorOriginal = p.Dec419, ValorRecalculado = p.Dec419, FormulaAplicada = "Dato directo", FuenteOrigen = "Formulario 104" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "499", Descripcion = "Total impuesto a liquidar en este mes (Débito)", ValorOriginal = p.Dec499, ValorRecalculado = p.BaseDebitoAjustado, FormulaAplicada = "MAX(Declarado, Mayor)", FuenteOrigen = p.BaseDebitoAjustado == p.Dec499 ? "Formulario 104" : "Mayor Ventas" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "510", Descripcion = "Adquisiciones gravadas con derecho a crédito", ValorOriginal = p.Dec510, ValorRecalculado = p.Dec510, FormulaAplicada = "Dato directo", FuenteOrigen = "Formulario 104" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "564", Descripcion = "Crédito tributario aplicable mes (Compras)", ValorOriginal = p.Dec564, ValorRecalculado = p.BaseCreditoAjustado, FormulaAplicada = "MIN(Declarado, Mayor)", FuenteOrigen = p.BaseCreditoAjustado == p.Dec564 ? "Formulario 104" : "Mayor Compras" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "601", Descripcion = "Impuesto causado", ValorOriginal = p.Dec601, ValorRecalculado = p.ImpuestoCausadoAjustado, FormulaAplicada = "MAX(0, Casilla 499 - Casilla 564)", FuenteOrigen = "Cálculo Auditado" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "602", Descripcion = "Crédito tributario aplicable mes (compras > ventas)", ValorOriginal = p.Dec602, ValorRecalculado = p.CreditoMesAjustado, FormulaAplicada = "MAX(0, Casilla 564 - Casilla 499)", FuenteOrigen = "Cálculo Auditado" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "605", Descripcion = "Saldo crédito anterior por adquisiciones", ValorOriginal = p.Dec605, ValorRecalculado = p.SaldoAnteriorAdquisicionesAjustado, FormulaAplicada = "Arrastre cronológico mes anterior", FuenteOrigen = "Cadena Continua" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "606", Descripcion = "Saldo crédito anterior por retenciones", ValorOriginal = p.Dec606, ValorRecalculado = p.SaldoAnteriorRetencionesAjustado, FormulaAplicada = "Arrastre cronológico mes anterior", FuenteOrigen = "Cadena Continua" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "609", Descripcion = "Retenciones en la fuente recibidas en el mes", ValorOriginal = p.Dec609, ValorRecalculado = p.TieneLevantamientoFisico ? Math.Min(p.Dec609, p.FisicoRetenciones) : p.Dec609, FormulaAplicada = "MIN(Declarado, Mayor, Físico)", FuenteOrigen = (p.TieneLevantamientoFisico || p.FisicoRetenciones > 0) ? "Comprobantes SRI" : "Formulario 104" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "613", Descripcion = "(+) Ajuste por IVA devuelto e IVA rechazado", ValorOriginal = p.Dec613, ValorRecalculado = p.Dec613, FormulaAplicada = "Dato directo", FuenteOrigen = "Formulario 104" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "615", Descripcion = "Saldo crédito próximo mes adquisiciones", ValorOriginal = p.Dec615, ValorRecalculado = p.SaldoProxAdquisicionesAjustado, FormulaAplicada = "MAX(0, Casilla 605 - 601 + 602)", FuenteOrigen = "Cálculo Auditado" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "617", Descripcion = "Saldo crédito próximo mes retenciones", ValorOriginal = p.Dec617, ValorRecalculado = p.SaldoProxRetencionesAjustado, FormulaAplicada = "MAX(0, Casilla 606 - Déficit + 609 - 613)", FuenteOrigen = "Cálculo Auditado" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "620", Descripcion = "Subtotal a pagar", ValorOriginal = p.Dec620, ValorRecalculado = p.SubtotalPagarAjustado, FormulaAplicada = "MAX(0, Déficit - 606 - 609 + 613)", FuenteOrigen = "Cálculo Auditado" }
            };

            if (rptDecRecalculada != null)
            {
                rptDecRecalculada.DataSource = filas;
                rptDecRecalculada.DataBind();
            }
        }

        private void ActualizarIndicadorObligacionContable(bool obligado)
        {
            lblObligacionContable.Text = obligado ? "Obligado a llevar contabilidad" : "No obligado a llevar contabilidad";
            lblObligacionContable.CssClass = obligado ? "aa-badge aa-badge-info" : "aa-badge aa-badge-warn";
        }

        protected void chkObligadoContabilidad_CheckedChanged(object sender, EventArgs e)
        {
            if (EsIvaNaturales) return;

            bool activo = chkObligadoContabilidad != null && chkObligadoContabilidad.Checked;
            ViewState["CriterioContableSociedades"] = activo;
            ActualizarIndicadorObligacionContable(activo);
            ActivarPestana(PestanaActiva);
            MostrarExito(activo
                ? "Criterio Contable de Sociedades activado: se aplica cotejo prudencial contra Mayores Contables manteniendo separados los fondos 615 y 617."
                : "Criterio Contable de Sociedades desactivado: la cadena utiliza únicamente Formulario 104 y comprobantes físicos manteniendo separados los fondos 615 y 617.");
        }

        protected void btnRecalcularCadena_Click(object sender, EventArgs e)
        {
            CargarCadenaYConciliacion();
            MostrarExito("Cadena de arrastre y conciliación contable recalculadas y actualizadas exitosamente.");
        }

        protected void btnValidarPeriodo_Click(object sender, EventArgs e)
        {
            if (ddlPeriodoValidar == null || string.IsNullOrEmpty(ddlPeriodoValidar.SelectedValue))
            {
                lblMensajeValidacion.Text = "Seleccione un período para validar.";
                lblMensajeValidacion.ForeColor = Color.Red;
                return;
            }

            string[] parts = ddlPeriodoValidar.SelectedValue.Split('_');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int anio) || !int.TryParse(parts[1], out int mes))
            {
                lblMensajeValidacion.Text = "Período seleccionado inválido.";
                lblMensajeValidacion.ForeColor = Color.Red;
                return;
            }

            string justificacion = (txtJustificacionAsesor.Text ?? "").Trim();
            if (string.IsNullOrEmpty(justificacion))
            {
                lblMensajeValidacion.Text = "Para validar un período con diferencias, es obligatorio ingresar la justificación técnica del asesor.";
                lblMensajeValidacion.ForeColor = Color.Red;
                return;
            }

            try
            {
                var repo = new ArrastreIvaRepository();
                int usuarioId = ObtenerUsuarioAsesorId();
                var actual = ObtenerResultadoCalculo().Conciliaciones.FirstOrDefault(c => c.PeriodoAnio == anio && c.PeriodoMes == mes);
                repo.RegistrarValidacionAsesor(TargetOrdenId, anio, mes, justificacion, true, usuarioId, actual);

                lblMensajeValidacion.Text = string.Format("Validación técnica del asesor registrada para el período {0}/{1}. Período marcado como conciliado.", mes, anio);
                lblMensajeValidacion.ForeColor = Color.FromArgb(22, 101, 52);

                txtJustificacionAsesor.Text = "";
                ddlPeriodoValidar.Items.Clear();
                CargarHojaAnalisisAut();
            }
            catch (Exception ex)
            {
                lblMensajeValidacion.Text = "Error al registrar la validación: " + ex.Message;
                lblMensajeValidacion.ForeColor = Color.Red;
            }
        }

        #endregion

        #region Pestaña 4: Resumen y Liquidación

        private void CargarResumen()
        {
            try
            {
                var resultado = ObtenerResultadoCalculo();
                var periodosValidos = resultado.Periodos;

                if (periodosValidos.Count == 0)
                {
                    lblKpiRecuperable.Text = "$0.00";
                    lblKpiElegible.Text = "$0.00";
                    lblKpiMaduracion.Text = "$0.00";
                    lblKpiPresuncion.Text = "SIN DECLARACIONES";

                    lblResumenImpuestoResultante.Text = "$0.00";
                    lblResumenSaldoInicial.Text = "$0.00";
                    lblResumenRetencionesValidas.Text = "$0.00";
                    lblResumenTotalSolicitar.Text = "$0.00";
                    lblResumenRemanenteProximo.Text = "$0.00";

                    if (lblSaldoDeclaradoFin != null) lblSaldoDeclaradoFin.Text = "$0.00";
                    if (lblSaldoAuditadoFin != null) lblSaldoAuditadoFin.Text = "$0.00";
                    if (lblAjustePrudencialFin != null) lblAjustePrudencialFin.Text = "$0.00";

                    if (lblAdvertenciaFinal != null)
                    {
                        lblAdvertenciaFinal.Visible = true;
                        lblAdvertenciaFinal.Text = "No se puede calcular la liquidación final: no se han incorporado declaraciones del Formulario 104.";
                        lblAdvertenciaFinal.CssClass = "aa-badge aa-badge-warn";
                    }
                    return;
                }

                var r = resultado.Resumen;

                lblKpiRecuperable.Text = r.SaldoTributarioAuditadoFinCadena.ToString("C2", EcCulture);
                lblKpiElegible.Text = r.CreditoElegibleArt69.ToString("C2", EcCulture);
                lblKpiMaduracion.Text = r.CreditoEnProcesoMaduracion.ToString("C2", EcCulture);
                lblKpiPresuncion.Text = r.CumplePresuncionSeisMeses 
                    ? string.Format("CUMPLE PRESUNCIÓN ({0} períodos con saldo a favor)", r.CantidadPeriodosConSaldoAFavor)
                    : string.Format("EN MADURACIÓN ({0} períodos con saldo a favor)", r.CantidadPeriodosConSaldoAFavor);

                lblResumenImpuestoResultante.Text = r.TotalDebitoFiscalAuditado.ToString("C2", EcCulture);
                lblResumenSaldoInicial.Text = r.SaldoInicialRetenciones.ToString("C2", EcCulture);
                lblResumenRetencionesValidas.Text = r.TotalRetencionesRecibidasAuditadas.ToString("C2", EcCulture);

                decimal totalSolicitar = (r.CreditoElegibleArt69 > 0) ? r.CreditoElegibleArt69 : r.SaldoTributarioAuditadoFinCadena;
                lblResumenTotalSolicitar.Text = totalSolicitar.ToString("C2", EcCulture);
                lblResumenRemanenteProximo.Text = r.SaldoTributarioAuditadoFinCadena.ToString("C2", EcCulture);

                if (lblSaldoDeclaradoFin != null)
                    lblSaldoDeclaradoFin.Text = r.SaldoTributarioDeclaradoFinCadena.ToString("C2", EcCulture);

                if (lblSaldoAuditadoFin != null)
                    lblSaldoAuditadoFin.Text = r.SaldoTributarioAuditadoFinCadena.ToString("C2", EcCulture);

                decimal diffPrudencial = Math.Abs(r.SaldoTributarioDeclaradoFinCadena - r.SaldoTributarioAuditadoFinCadena);
                if (lblAjustePrudencialFin != null)
                    lblAjustePrudencialFin.Text = diffPrudencial > 0.01m ? ("- " + diffPrudencial.ToString("C2", EcCulture)) : "$0.00";

                bool difPendientes = resultado.Conciliaciones != null && resultado.Conciliaciones.Any(c => c.TieneDiferenciasSinResolver);
                if (lblAdvertenciaFinal != null)
                {
                    if (difPendientes)
                    {
                        lblAdvertenciaFinal.Visible = true;
                        lblAdvertenciaFinal.Text = "Atención: Existen diferencias pendientes de justificación técnica por el asesor en la pestaña de Conciliación.";
                        lblAdvertenciaFinal.CssClass = "aa-badge aa-badge-danger";
                    }
                    else
                    {
                        lblAdvertenciaFinal.Visible = true;
                        lblAdvertenciaFinal.Text = "Verificación Completa: Todas las fuentes se encuentran conciliadas o con criterio técnico documentado.";
                        lblAdvertenciaFinal.CssClass = "aa-badge aa-badge-success";
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarError("Error al calcular el resumen de liquidación: " + ex.Message);
            }
        }

        protected void btnDescargarEstructura_Click(object sender, EventArgs e)
        {
            try
            {
                var repo = new ArrastreIvaRepository();
                int targetId = TargetOrdenId;
                var comprobantes = repo.ObtenerComprobantes(targetId);

                var sb = new StringBuilder();
                sb.AppendLine("RUC_AGENTE;RAZON_SOCIAL;TIPO_COMPROBANTE;NO_RETENCION;AUTORIZACION;FECHA_EMISION;EJERCICIO_FISCAL;BASE_IMPONIBLE;PORCENTAJE;VALOR_RETENIDO;FUENTE;ESTADO_CONCILIACION");

                foreach (var c in comprobantes)
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture, "{0};{1};{2};{3};{4};{5:dd/MM/yyyy};{6};{7:F2};{8:F2};{9:F2};{10};{11}\r\n",
                        c.RucEmisor,
                        (c.RazonSocialEmisor ?? "").Replace(";", " "),
                        c.TipoComprobanteRetenido ?? "01",
                        c.NumeroComprobanteRetencionFormateado,
                        c.NumeroAutorizacionSRI ?? c.NumeroAutorizacionFisica,
                        c.FechaEmisionRetencion,
                        c.EjercicioFiscal,
                        c.BaseImponible,
                        c.PorcentajeRetencion,
                        c.ValorRetenidoTotal,
                        c.OrigenDato ?? "XML",
                        c.EstadoAuditoria ?? "VALIDADO");
                }

                Response.Clear();
                Response.Buffer = true;
                Response.AddHeader("content-disposition", string.Format("attachment;filename=Estructura_Retenciones_Orden_{0}.csv", targetId));
                Response.Charset = "utf-8";
                Response.ContentType = "text/csv; charset=utf-8";
                Response.Output.Write(sb.ToString());
                Response.Flush();
                if (Context != null && Context.ApplicationInstance != null)
                    Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                MostrarError("Error al generar archivo CSV de retenciones: " + ex.Message);
            }
        }

        #endregion

        #region Acciones Globales del Trámite

        protected void btnContinuarFlujo_Click(object sender, EventArgs e)
        {
            int ventaId = VentaId;
            if (ventaId <= 0)
            {
                MostrarError("No se ha seleccionado una venta válida para continuar.", false);
                return;
            }

            try
            {
                var concils = ObtenerResultadoCalculo().Conciliaciones;
                if (concils != null && concils.Any(c => c.TieneDiferenciasSinResolver))
                {
                    MostrarError("No se puede avanzar en el flujo: existen períodos con diferencias de conciliación pendientes de justificación técnica.");
                    return;
                }

                if (!new ArrastreIvaRepository().ObtenerCierreExpediente(TargetOrdenId, ventaId).EsCerrado)
                    throw new InvalidOperationException("Complete los pasos 1 al 9 y cierre el expediente antes de ingresar el número de trámite SRI.");
                Response.Redirect("~/GestionTributaria/ordenesdevoluciones.aspx?tab=aceptadas&venta=" + ventaId, false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error en AnalisisArrastre.btnContinuarFlujo_Click: {0}", ex);
                MostrarError("No se pudo avanzar al siguiente paso del flujo: " + ex.Message, false);
            }
        }

        #endregion

        #region Hoja 9: Entregables y Cierre

        private void CargarHojaEntregables()
        {
            try
            {
                int targetId = TargetOrdenId > 0 ? TargetOrdenId : VentaId;
                bool aplicarSociedad = AplicaCriterioContable;

                var con = ArrastreIvaConsolidacionService.ConsolidarAnalisis(TargetOrdenId, VentaId, aplicarSociedad);
                if (con == null)
                {
                    MostrarError("No se pudo obtener la consolidación del expediente.");
                    return;
                }

                // KPIs
                if (lblPeriodosAnalizados != null) lblPeriodosAnalizados.Text = con.CantidadPeriodos.ToString();
                if (lblRangoPeriodos != null) lblRangoPeriodos.Text = !string.IsNullOrEmpty(con.PeriodoDesde) ? string.Format("{0} a {1}", con.PeriodoDesde, con.PeriodoHasta) : "-";
                if (lblRetencionesAprobadasTotal != null) lblRetencionesAprobadasTotal.Text = string.Format(System.Globalization.CultureInfo.InvariantCulture, "${0:N2}", con.TotalRetencionesAprobadas);
                if (lblComprobantesAprobadosConteo != null) lblComprobantesAprobadosConteo.Text = string.Format("{0} comprobantes aprobados", con.CantidadComprobantesAprobados);
                if (lblSaldoFinalFondo615 != null) lblSaldoFinalFondo615.Text = string.Format(System.Globalization.CultureInfo.InvariantCulture, "${0:N2}", con.SaldoFinalAdquisiciones615);
                if (lblSaldoFinalFondo617 != null) lblSaldoFinalFondo617.Text = string.Format(System.Globalization.CultureInfo.InvariantCulture, "${0:N2}", con.SaldoFinalRetenciones617);
                if (lblCreditoElegibleDevolucion != null) lblCreditoElegibleDevolucion.Text = string.Format(System.Globalization.CultureInfo.InvariantCulture, "${0:N2}", con.CreditoElegibleArt69);

                // Badges
                if (lblBadgeEstadoValidacion != null)
                {
                    lblBadgeEstadoValidacion.Text = con.EstadoValidacionCierre;
                    if (con.EstadoValidacionCierre == "LISTO_PARA_GENERAR")
                        lblBadgeEstadoValidacion.CssClass = "aa-badge aa-badge-success";
                    else if (con.EstadoValidacionCierre == "REQUIERE_REVISION")
                        lblBadgeEstadoValidacion.CssClass = "aa-badge aa-badge-warn";
                    else
                        lblBadgeEstadoValidacion.CssClass = "aa-badge aa-badge-danger";
                }

                if (lblBadgeEstadoExpediente != null)
                {
                    lblBadgeEstadoExpediente.Text = con.EsCerrado ? "CERRADO" : "EN PROCESO";
                    lblBadgeEstadoExpediente.CssClass = con.EsCerrado ? "aa-badge aa-badge-state" : "aa-badge aa-badge-info";
                }

                // Bloqueos y Advertencias
                if (pnlBloqueosCierre != null)
                {
                    bool hayBloqueos = con.BloqueosValidacion != null && con.BloqueosValidacion.Count > 0;
                    pnlBloqueosCierre.Visible = hayBloqueos;
                    if (rptBloqueos != null && hayBloqueos)
                    {
                        rptBloqueos.DataSource = con.BloqueosValidacion;
                        rptBloqueos.DataBind();
                    }
                }

                if (pnlAdvertenciasCierre != null)
                {
                    bool hayWarn = con.AdvertenciasValidacion != null && con.AdvertenciasValidacion.Count > 0;
                    pnlAdvertenciasCierre.Visible = hayWarn;
                    if (rptAdvertencias != null && hayWarn)
                    {
                        rptAdvertencias.DataSource = con.AdvertenciasValidacion;
                        rptAdvertencias.DataBind();
                    }
                }

                // Documentos del Expediente
                if (rptDocumentosExpediente != null)
                {
                    rptDocumentosExpediente.DataSource = con.DocumentosExpediente;
                    rptDocumentosExpediente.DataBind();
                }

                // Cierre y Estado
                if (con.EsCerrado)
                {
                    if (pnlExpedienteAbierto != null) pnlExpedienteAbierto.Visible = false;
                    if (pnlExpedienteCerrado != null)
                    {
                        pnlExpedienteCerrado.Visible = true;
                        if (lblFechaCierreExp != null) lblFechaCierreExp.Text = con.FechaCierre.HasValue ? con.FechaCierre.Value.ToString("dd/MM/yyyy HH:mm:ss") : "-";
                        if (lblUsuarioCierreExp != null) lblUsuarioCierreExp.Text = con.UsuarioCierre ?? "Asesor";
                        if (lblObservacionesCierreExp != null) lblObservacionesCierreExp.Text = !string.IsNullOrEmpty(con.ObservacionesCierre) ? con.ObservacionesCierre : "Sin observaciones registradas.";
                        if (lblHashControlCierreExp != null) lblHashControlCierreExp.Text = con.HashControlExpediente ?? "N/A";
                    }
                }
                else
                {
                    if (pnlExpedienteAbierto != null)
                    {
                        pnlExpedienteAbierto.Visible = true;
                        if (btnCerrarExpediente != null)
                        {
                            btnCerrarExpediente.Enabled = con.EstadoValidacionCierre != "BLOQUEADO";
                            if (con.EstadoValidacionCierre == "BLOQUEADO")
                            {
                                btnCerrarExpediente.ToolTip = "No se puede cerrar el expediente mientras existan bloqueos de validación.";
                                btnCerrarExpediente.CssClass = "aa-btn aa-btn-secondary";
                            }
                            else
                            {
                                btnCerrarExpediente.ToolTip = "Cierra formalmente el expediente y registra el hash de control.";
                                btnCerrarExpediente.CssClass = "aa-btn aa-btn-primary";
                            }
                        }
                    }
                    if (pnlExpedienteCerrado != null) pnlExpedienteCerrado.Visible = false;
                }

                // Carga inicial de campos de la Solicitud Oficial
                var clienteData = ArrastreIvaRepository.ObtenerClienteDeVenta(VentaId);
                if (clienteData == null && TargetOrdenId > 0)
                {
                    clienteData = ArrastreIvaRepository.ObtenerClienteDeOrden(TargetOrdenId);
                }

                if (txtSolRucSujeto != null && string.IsNullOrEmpty(txtSolRucSujeto.Text))
                {
                    txtSolRucSujeto.Text = clienteData != null ? clienteData.numeroIdentificacion : (lblClienteIdentificacion != null ? lblClienteIdentificacion.Text.Trim() : "");
                }
                if (txtSolRazonSocial != null && string.IsNullOrEmpty(txtSolRazonSocial.Text))
                {
                    txtSolRazonSocial.Text = clienteData != null ? clienteData.nombreRazonSocial : (lblClienteNombre != null ? lblClienteNombre.Text.Trim() : "");
                }

                bool esPN = (ServicioId == 67) || (clienteData != null && clienteData.personaNatural == "SI");

                if (txtSolNombreRepresentante != null && string.IsNullOrEmpty(txtSolNombreRepresentante.Text))
                {
                    if (clienteData != null)
                    {
                        txtSolNombreRepresentante.Text = esPN
                            ? (!string.IsNullOrWhiteSpace(clienteData.representante) ? clienteData.representante : clienteData.nombreRazonSocial)
                            : (!string.IsNullOrWhiteSpace(clienteData.representante) ? clienteData.representante : "");
                    }
                }
                if (txtSolCedulaRepresentante != null && string.IsNullOrEmpty(txtSolCedulaRepresentante.Text))
                {
                    if (clienteData != null)
                    {
                        string rucVal = clienteData.numeroIdentificacion ?? "";
                        string cedVal = (!string.IsNullOrWhiteSpace(clienteData.identificacionRep))
                            ? clienteData.identificacionRep
                            : (esPN && rucVal.Length == 13 && rucVal.EndsWith("001") ? rucVal.Substring(0, 10) : rucVal);
                        txtSolCedulaRepresentante.Text = cedVal;
                    }
                }
                var defaultsSol = new ArrastreSolicitudParametrosDto();
                if (txtSolEmail != null && string.IsNullOrEmpty(txtSolEmail.Text))
                {
                    txtSolEmail.Text = defaultsSol.Email;
                }
                if (txtSolTelefono != null && string.IsNullOrEmpty(txtSolTelefono.Text))
                {
                    txtSolTelefono.Text = defaultsSol.Telefono;
                }
                if (txtSolDireccion != null && string.IsNullOrEmpty(txtSolDireccion.Text))
                {
                    txtSolDireccion.Text = defaultsSol.CallePrincipal;
                }
                if (txtSolCiudad != null && string.IsNullOrEmpty(txtSolCiudad.Text))
                {
                    txtSolCiudad.Text = defaultsSol.Ciudad;
                }
                decimal montoDefault = con.CreditoElegibleArt69 > 0 ? con.CreditoElegibleArt69 : con.SaldoFinalRetenciones617;
                if (txtSolMontoSolicitado != null && (string.IsNullOrEmpty(txtSolMontoSolicitado.Text) || txtSolMontoSolicitado.Text == "0.00" || txtSolMontoSolicitado.Text == "0"))
                {
                    txtSolMontoSolicitado.Text = montoDefault.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
                }
                if (lblSolMontoLetras != null)
                {
                    decimal mSol = con.CreditoElegibleArt69 > 0 ? con.CreditoElegibleArt69 : con.SaldoFinalRetenciones617;
                    decimal parsedM;
                    if (txtSolMontoSolicitado != null && decimal.TryParse(txtSolMontoSolicitado.Text, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out parsedM))
                    {
                        mSol = parsedM;
                    }
                    lblSolMontoLetras.Text = ArrastreIvaExportService.ConvertirNumeroALetras(mSol);
                }
                if (txtSolFechaPresentacion != null && string.IsNullOrEmpty(txtSolFechaPresentacion.Text))
                {
                    txtSolFechaPresentacion.Text = DateTime.Today.ToString("dd/MM/yyyy");
                }
                if (txtCdMarca != null && string.IsNullOrEmpty(txtCdMarca.Text))
                {
                    txtCdMarca.Text = "Maxell";
                }
                if (txtCdTipo != null && string.IsNullOrEmpty(txtCdTipo.Text))
                {
                    txtCdTipo.Text = "CD-R";
                }
                if (txtCdSerie != null && string.IsNullOrEmpty(txtCdSerie.Text))
                {
                    txtCdSerie.Text = "S/N";
                }

                // Control tributario y selección automática de plantilla según condición de la venta
                bool? condContable = ObligacionContableVenta;
                if (ServicioId == 66)
                {
                    if (lblSolCondicionContable != null)
                    {
                        lblSolCondicionContable.Text = "Obligado a llevar contabilidad (Empresa / Sociedad)";
                        lblSolCondicionContable.CssClass = "aa-badge aa-badge-info";
                    }
                    if (lblSolFormatoSeleccionado != null)
                    {
                        lblSolFormatoSeleccionado.Text = "Sociedades y Obligados (Oficial SRI)";
                        lblSolFormatoSeleccionado.CssClass = "aa-badge aa-badge-success";
                    }
                    if (pnlAlertaPnCondicionNoDeterminada != null) pnlAlertaPnCondicionNoDeterminada.Visible = false;
                    if (pnlInfoPnNoObligada != null) pnlInfoPnNoObligada.Visible = false;
                    if (btnDescargarSolicitudOficialDocx != null)
                    {
                        btnDescargarSolicitudOficialDocx.Enabled = true;
                        btnDescargarSolicitudOficialDocx.ToolTip = "Generar y descargar solicitud oficial en formato Word (.docx)";
                        btnDescargarSolicitudOficialDocx.CssClass = "aa-btn aa-btn-primary";
                    }
                }
                else if (ServicioId == 67)
                {
                    if (litVentaIdAlerta != null) litVentaIdAlerta.Text = VentaId.ToString();

                    if (condContable == true)
                    {
                        if (lblSolCondicionContable != null)
                        {
                            lblSolCondicionContable.Text = "Obligado a llevar contabilidad (Registrado en Venta)";
                            lblSolCondicionContable.CssClass = "aa-badge aa-badge-info";
                        }
                        if (lblSolFormatoSeleccionado != null)
                        {
                            lblSolFormatoSeleccionado.Text = "Personas Naturales Obligadas (Oficial SRI)";
                            lblSolFormatoSeleccionado.CssClass = "aa-badge aa-badge-success";
                        }
                        if (pnlAlertaPnCondicionNoDeterminada != null) pnlAlertaPnCondicionNoDeterminada.Visible = false;
                        if (pnlInfoPnNoObligada != null) pnlInfoPnNoObligada.Visible = false;
                        if (btnDescargarSolicitudOficialDocx != null)
                        {
                            btnDescargarSolicitudOficialDocx.Enabled = true;
                            btnDescargarSolicitudOficialDocx.ToolTip = "Generar y descargar solicitud oficial en formato Word (.docx)";
                            btnDescargarSolicitudOficialDocx.CssClass = "aa-btn aa-btn-primary";
                        }
                    }
                    else if (condContable == false)
                    {
                        if (lblSolCondicionContable != null)
                        {
                            lblSolCondicionContable.Text = "No obligado a llevar contabilidad (Registrado en Venta)";
                            lblSolCondicionContable.CssClass = "aa-badge aa-badge-warn";
                        }
                        if (lblSolFormatoSeleccionado != null)
                        {
                            lblSolFormatoSeleccionado.Text = "Personas Naturales No Obligadas (Oficial SRI)";
                            lblSolFormatoSeleccionado.CssClass = "aa-badge aa-badge-success";
                        }
                        if (pnlAlertaPnCondicionNoDeterminada != null) pnlAlertaPnCondicionNoDeterminada.Visible = false;
                        if (pnlInfoPnNoObligada != null) pnlInfoPnNoObligada.Visible = true;
                        if (btnDescargarSolicitudOficialDocx != null)
                        {
                            btnDescargarSolicitudOficialDocx.Enabled = true;
                            btnDescargarSolicitudOficialDocx.ToolTip = "Generar y descargar solicitud oficial para Personas Naturales No Obligadas (.docx)";
                            btnDescargarSolicitudOficialDocx.CssClass = "aa-btn aa-btn-primary";
                        }
                    }
                    else
                    {
                        // null => condición no registrada o no determinable: BLOQUEAR generación
                        if (lblSolCondicionContable != null)
                        {
                            lblSolCondicionContable.Text = "No determinada en la venta";
                            lblSolCondicionContable.CssClass = "aa-badge aa-badge-danger";
                        }
                        if (lblSolFormatoSeleccionado != null)
                        {
                            lblSolFormatoSeleccionado.Text = "Bloqueado (Verificar venta original)";
                            lblSolFormatoSeleccionado.CssClass = "aa-badge aa-badge-danger";
                        }
                        if (pnlAlertaPnCondicionNoDeterminada != null) pnlAlertaPnCondicionNoDeterminada.Visible = true;
                        if (pnlInfoPnNoObligada != null) pnlInfoPnNoObligada.Visible = false;
                        if (btnDescargarSolicitudOficialDocx != null)
                        {
                            btnDescargarSolicitudOficialDocx.Enabled = false;
                            btnDescargarSolicitudOficialDocx.ToolTip = "No se puede generar la solicitud: la condición contable no está registrada en la venta original.";
                            btnDescargarSolicitudOficialDocx.CssClass = "aa-btn aa-btn-secondary";
                        }
                    }
                }

                // Validación de estado del expediente y disponibilidad de la solicitud oficial
                decimal montoActual = montoDefault;
                decimal pM;
                if (txtSolMontoSolicitado != null && decimal.TryParse(txtSolMontoSolicitado.Text.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out pM))
                {
                    montoActual = pM;
                }

                string filenameSol = string.Format("Solicitud_Devolucion_SRI_Orden_{0}.docx", targetId);
                byte[] docxExistente = ArrastreIvaRepository.ObtenerEntregableFisico(targetId, filenameSol);
                bool docxExiste = docxExistente != null && docxExistente.Length > 0;

                if (con.EsCerrado)
                {
                    if (docxExiste)
                    {
                        string motivoObs;
                        bool esPn = (ServicioId == 67) || (con.TipoPersona != null && con.TipoPersona.IndexOf("Natural", StringComparison.OrdinalIgnoreCase) >= 0);
                        bool docxIntegro = ArrastreIvaExportService.ValidarIntegridadSolicitudDocx(docxExistente, esPn, out motivoObs);

                        if (docxIntegro)
                        {
                            if (btnDescargarSolicitudOficialDocx != null)
                            {
                                btnDescargarSolicitudOficialDocx.Enabled = true;
                                btnDescargarSolicitudOficialDocx.Text = "Descargar Solicitud Oficial Guardada (.docx)";
                                btnDescargarSolicitudOficialDocx.CssClass = "aa-btn aa-btn-primary";
                                btnDescargarSolicitudOficialDocx.ToolTip = "Descarga la solicitud oficial archivada en este expediente cerrado.";
                            }
                            if (pnlSolAlertaValidacion != null)
                            {
                                pnlSolAlertaValidacion.Visible = true;
                                pnlSolAlertaValidacion.CssClass = "aa-alert aa-alert-info";
                            }
                            if (lblSolAlertaValidacion != null)
                            {
                                lblSolAlertaValidacion.Text = "Expediente CERRADO: La solicitud oficial previamente generada se encuentra archivada y lista para su descarga sin necesidad de reabrir el expediente.";
                            }
                        }
                        else
                        {
                            if (btnDescargarSolicitudOficialDocx != null)
                            {
                                btnDescargarSolicitudOficialDocx.Enabled = true;
                                btnDescargarSolicitudOficialDocx.Text = "Descargar Documento Archivado (Observado)";
                                btnDescargarSolicitudOficialDocx.CssClass = "aa-btn aa-btn-secondary";
                                btnDescargarSolicitudOficialDocx.ToolTip = "Documento archivado observado: " + motivoObs + ". No presentar ante SRI sin subsanar.";
                            }
                            if (pnlSolAlertaValidacion != null)
                            {
                                pnlSolAlertaValidacion.Visible = true;
                                pnlSolAlertaValidacion.CssClass = "aa-alert aa-alert-danger";
                            }
                            if (lblSolAlertaValidacion != null)
                            {
                                lblSolAlertaValidacion.Text = "Expediente CERRADO con Documento Archivado Observado: La solicitud física archivada presenta inconsistencias («" + motivoObs + "»). Corresponde a una versión anterior a la corrección del autocompletado. Para emitir una solicitud oficial válida con los datos completos del contribuyente y el valor cuantificado, realice la reapertura formal del expediente registrando el motivo correspondiente.";
                            }
                        }
                    }
                    else
                    {
                        if (btnDescargarSolicitudOficialDocx != null)
                        {
                            btnDescargarSolicitudOficialDocx.Enabled = false;
                            btnDescargarSolicitudOficialDocx.CssClass = "aa-btn aa-btn-secondary";
                            btnDescargarSolicitudOficialDocx.ToolTip = "El expediente se encuentra CERRADO y no registra una solicitud generada previamente. Requiere reapertura formal.";
                        }
                        if (pnlSolAlertaValidacion != null)
                        {
                            pnlSolAlertaValidacion.Visible = true;
                            pnlSolAlertaValidacion.CssClass = "aa-alert aa-alert-warn";
                        }
                        if (lblSolAlertaValidacion != null)
                        {
                            lblSolAlertaValidacion.Text = "Expediente CERRADO: Este expediente se encuentra formalmente cerrado y no cuenta con una solicitud oficial previamente generada. Para generar nuevos documentos se requiere una reapertura formal del expediente con motivo justificado.";
                        }
                    }
                }
                else
                {
                    // Expediente Abierto
                    if (con.CantidadPeriodos == 0)
                    {
                        if (pnlSolAlertaValidacion != null)
                        {
                            pnlSolAlertaValidacion.Visible = true;
                            pnlSolAlertaValidacion.CssClass = "aa-alert aa-alert-warn";
                        }
                        if (lblSolAlertaValidacion != null)
                        {
                            lblSolAlertaValidacion.Text = "No se registran declaraciones Formulario 104 cargadas. Cargue las declaraciones en la Hoja 1 para cuantificar y habilitar la solicitud oficial.";
                        }
                        if (btnDescargarSolicitudOficialDocx != null)
                        {
                            btnDescargarSolicitudOficialDocx.Enabled = false;
                            btnDescargarSolicitudOficialDocx.CssClass = "aa-btn aa-btn-secondary";
                            btnDescargarSolicitudOficialDocx.ToolTip = "Cargue declaraciones en Hoja 1 para habilitar la solicitud.";
                        }
                    }
                    else if (montoDefault <= 0)
                    {
                        if (pnlSolAlertaValidacion != null)
                        {
                            pnlSolAlertaValidacion.Visible = true;
                            pnlSolAlertaValidacion.CssClass = "aa-alert aa-alert-warn";
                        }
                        if (lblSolAlertaValidacion != null)
                        {
                            lblSolAlertaValidacion.Text = "Monto cuantificado actual: $0.00 (Sin retenciones aprobadas o saldo a favor agotado). Para generar la solicitud oficial ante el SRI se requiere un valor a favor mayor a cero tras auditar las retenciones en Hoja 6 y liquidar el arrastre.";
                        }
                        if (btnDescargarSolicitudOficialDocx != null)
                        {
                            btnDescargarSolicitudOficialDocx.Enabled = true;
                            btnDescargarSolicitudOficialDocx.ToolTip = "El monto cuantificado actual es $0.00. La solicitud oficial requiere un monto mayor a cero.";
                        }
                    }
                    else
                    {
                        if (pnlSolAlertaValidacion != null) pnlSolAlertaValidacion.Visible = false;
                    }
                }

                // Inventario Digital de Archivos para CD con Hashes MD5
                var inventarioCd = ArrastreIvaRepository.ObtenerInventarioArchivosCd(targetId, VentaId, aplicarSociedad);
                if (rptInventarioArchivosCd != null)
                {
                    rptInventarioArchivosCd.DataSource = inventarioCd;
                    rptInventarioArchivosCd.DataBind();
                }
            }
            catch (Exception ex)
            {
                MostrarError("Error al cargar la pestaña de Entregables: " + ex.Message);
            }
        }

        private void MostrarErrorSol(string mensaje)
        {
            if (pnlSolAlertaValidacion != null)
            {
                pnlSolAlertaValidacion.Visible = true;
                pnlSolAlertaValidacion.CssClass = "aa-alert aa-alert-warn";
            }
            if (lblSolAlertaValidacion != null)
            {
                lblSolAlertaValidacion.Text = Server.HtmlEncode(mensaje);
            }
            MostrarError(mensaje);
        }

        private void EnviarArchivoDescarga(byte[] bytes, string nombreArchivo, string contentType)
        {
            if (bytes == null || bytes.Length == 0)
            {
                MostrarErrorSol("El archivo generado está vacío o no contiene información válida.");
                return;
            }

            Response.Clear();
            Response.ClearHeaders();
            Response.Buffer = true;
            Response.AddHeader("Content-Disposition", "attachment; filename=\"" + nombreArchivo + "\"");
            Response.AddHeader("Content-Length", bytes.Length.ToString());
            Response.ContentType = contentType;
            Response.BinaryWrite(bytes);
            Response.Flush();
            Response.SuppressContent = true;
            if (Context != null && Context.ApplicationInstance != null)
            {
                Context.ApplicationInstance.CompleteRequest();
            }
        }

        protected void btnDescargarMatrizIngresoExcel_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId > 0 ? TargetOrdenId : VentaId;
                var calculo = ObtenerResultadoCalculo();
                var periodos = calculo != null ? calculo.Periodos : null;
                byte[] bytes = ArrastreIvaExportService.GenerarMatrizDeclaraciones104Excel(targetId, VentaId, periodos);
                string filename = string.Format("Matriz_Declaraciones_104_Orden_{0}.xlsx", targetId);
                EnviarArchivoDescarga(bytes, filename, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            }
            catch (Exception ex)
            {
                MostrarMensajeMatriz("Error al exportar la matriz de declaraciones 104: " + ex.Message, "error");
            }
        }

        protected void btnDescargarListadoRetencionesExcel_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId > 0 ? TargetOrdenId : VentaId;
                byte[] bytes = ArrastreIvaExportService.GenerarListadoOficialRetencionesExcel(targetId, VentaId);
                string filename = "Listado Oficial de Retenciones SRI.xlsx";
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, filename, bytes);
                EnviarArchivoDescarga(bytes, filename, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            }
            catch (Exception ex)
            {
                MostrarError("Error al generar el listado oficial en Excel: " + ex.Message);
            }
        }

        protected void btnDescargarBorradorSolicitudExcel_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId > 0 ? TargetOrdenId : VentaId;
                bool aplicarSociedad = AplicaCriterioContable;
                byte[] bytes = ArrastreIvaExportService.GenerarBorradorSolicitudExcel(targetId, VentaId, aplicarSociedad);
                string filename = string.Format("Borrador_Solicitud_Devolucion_SRI_Orden_{0}.xlsx", targetId);
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, filename, bytes);
                EnviarArchivoDescarga(bytes, filename, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            }
            catch (Exception ex)
            {
                MostrarError("Error al generar el borrador de solicitud: " + ex.Message);
            }
        }

        protected void btnDescargarSolicitudOficialDocx_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId > 0 ? TargetOrdenId : VentaId;
                bool? obligacion = ObligacionContableVenta;
                if (ServicioId == 67 && !obligacion.HasValue)
                {
                    MostrarErrorSol("No se puede generar la solicitud: la condición contable (Obligado / No obligado a llevar contabilidad) no está registrada en la venta original (#" + VentaId + "). Verifique la condición contable en Ventas Devoluciones.");
                    return;
                }

                string tplPath = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(ServicioId, obligacion);
                if (string.IsNullOrEmpty(tplPath) || !System.IO.File.Exists(tplPath))
                {
                    MostrarErrorSol("No se encontró la plantilla oficial de solicitud requerida para el trámite.");
                    return;
                }

                bool aplicarSociedad = (ServicioId == 66) || (obligacion == true);
                var con = ArrastreIvaConsolidacionService.ConsolidarAnalisis(targetId, VentaId, aplicarSociedad);

                string filename = string.Format("Solicitud_Devolucion_SRI_Orden_{0}.docx", targetId);
                byte[] existente = ArrastreIvaRepository.ObtenerEntregableFisico(targetId, filename);

                // Si el expediente se encuentra CERRADO
                if (con != null && con.EsCerrado)
                {
                    if (existente != null && existente.Length > 0)
                    {
                        EnviarArchivoDescarga(existente, filename, "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
                        return;
                    }
                    else
                    {
                        MostrarErrorSol("El expediente se encuentra formalmente CERRADO y no registra una solicitud generada previamente. No es posible generar documentos nuevos sin una reapertura formal del expediente registrando el motivo justificado.");
                        return;
                    }
                }

                // Si el expediente se encuentra ABIERTO
                if (con == null || con.CantidadPeriodos == 0)
                {
                    MostrarErrorSol("No se puede generar la solicitud oficial: el expediente no cuenta con períodos de declaración Formulario 104 cargados para el análisis.");
                    return;
                }

                decimal montoSolicitado = con.CreditoElegibleArt69 > 0 ? con.CreditoElegibleArt69 : con.SaldoFinalRetenciones617;
                decimal parsedM;
                if (txtSolMontoSolicitado != null && decimal.TryParse(txtSolMontoSolicitado.Text.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out parsedM))
                {
                    montoSolicitado = parsedM;
                }

                if (montoSolicitado <= 0)
                {
                    MostrarErrorSol("No se puede generar la solicitud oficial: el monto autorizado a solicitar debe ser mayor a cero ($0.00). Verifique las declaraciones, la aprobación formal de retenciones en Hoja 6 y la liquidación del arrastre.");
                    return;
                }

                DateTime? fechaPres = null;
                DateTime parsedF;
                if (txtSolFechaPresentacion != null && DateTime.TryParseExact(txtSolFechaPresentacion.Text.Trim(), "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out parsedF))
                {
                    fechaPres = parsedF;
                }
                else if (txtSolFechaPresentacion != null && DateTime.TryParse(txtSolFechaPresentacion.Text.Trim(), out parsedF))
                {
                    fechaPres = parsedF;
                }

                string banco = txtSolBanco != null ? txtSolBanco.Text.Trim() : "";
                string numCta = txtSolNumeroCuenta != null ? txtSolNumeroCuenta.Text.Trim() : "";
                string formaReintegro = (!string.IsNullOrWhiteSpace(banco) && !string.IsNullOrWhiteSpace(numCta)) ? "ACREDITACION_CUENTA" : "NOTA_CREDITO";

                var param = new ArrastreSolicitudParametrosDto
                {
                    RucSujetoPasivo = txtSolRucSujeto != null ? txtSolRucSujeto.Text.Trim() : "",
                    RazonSocial = txtSolRazonSocial != null ? txtSolRazonSocial.Text.Trim() : "",
                    RucContador = txtSolRucContador != null ? txtSolRucContador.Text.Trim() : "",
                    NombreContador = txtSolNombreContador != null ? txtSolNombreContador.Text.Trim() : "",
                    CedulaRepresentante = txtSolCedulaRepresentante != null ? txtSolCedulaRepresentante.Text.Trim() : "",
                    NombreRepresentante = txtSolNombreRepresentante != null ? txtSolNombreRepresentante.Text.Trim() : "",
                    Email = txtSolEmail != null ? txtSolEmail.Text.Trim() : "",
                    Telefono = txtSolTelefono != null ? txtSolTelefono.Text.Trim() : "",
                    Direccion = txtSolDireccion != null ? txtSolDireccion.Text.Trim() : "",
                    CallePrincipal = txtSolDireccion != null ? txtSolDireccion.Text.Trim() : "",
                    Ciudad = txtSolCiudad != null && !string.IsNullOrWhiteSpace(txtSolCiudad.Text) ? txtSolCiudad.Text.Trim() : "Quito",
                    FechaPresentacion = fechaPres ?? DateTime.Today,
                    BancoNombre = banco,
                    BancoTipoCuenta = ddlSolTipoCuenta != null ? ddlSolTipoCuenta.SelectedValue : "CORRIENTE",
                    BancoNumeroCuenta = numCta,
                    FormaReintegro = formaReintegro,
                    MontoSolicitado = montoSolicitado,
                    MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(montoSolicitado),
                    ExplicacionNoCompensacion = txtSolExplicacion != null ? txtSolExplicacion.Text.Trim() : ""
                };

                byte[] bytes = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(targetId, VentaId, param, tplPath, aplicarSociedad);

                ArrastreIvaRepository.GuardarEntregableFisico(targetId, filename, bytes);

                EnviarArchivoDescarga(bytes, filename, "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
            }
            catch (Exception ex)
            {
                MostrarErrorSol("Error al generar la Solicitud Oficial SRI: " + ex.Message);
            }
        }

        protected void btnGenerarPersistirArchivos_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId > 0 ? TargetOrdenId : VentaId;
                bool aplicarSociedad = AplicaCriterioContable;

                // 1. Listado Oficial Retenciones SRI Excel
                byte[] bRetXls = ArrastreIvaExportService.GenerarListadoOficialRetencionesExcel(targetId, VentaId);
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, "Listado Oficial de Retenciones SRI.xlsx", bRetXls);

                // 2. Declaraciones Formulario 104 CSV
                byte[] b104 = ArrastreIvaExportService.GenerarDeclaraciones104Csv(targetId, VentaId);
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, string.Format("Declaraciones_104_Orden_{0}.csv", targetId), b104);

                // 5. Mayores Contables Excel
                byte[] bMayores = ArrastreIvaExportService.GenerarMayoresContablesExcel(targetId, VentaId);
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, string.Format("Mayores_Contables_IVA_Orden_{0}.xlsx", targetId), bMayores);

                // 6. Solicitud Oficial SRI (solo si condición contable es válida y determinable)
                bool? obligacionPersist = ObligacionContableVenta;
                if (ServicioId == 66 || (ServicioId == 67 && obligacionPersist.HasValue))
                {
                    try
                    {
                        string tplPath = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(ServicioId, obligacionPersist);
                        if (!string.IsNullOrEmpty(tplPath) && System.IO.File.Exists(tplPath))
                        {
                            bool aplicarSociedadSol = (ServicioId == 66) || (obligacionPersist == true);
                            var con = ArrastreIvaConsolidacionService.ConsolidarAnalisis(targetId, VentaId, aplicarSociedadSol);
                            decimal montoSolicitado = con != null ? con.CreditoElegibleArt69 : 0m;
                            decimal parsedM;
                            if (txtSolMontoSolicitado != null && decimal.TryParse(txtSolMontoSolicitado.Text.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out parsedM))
                            {
                                montoSolicitado = parsedM;
                            }

                            DateTime? fechaPres = null;
                            DateTime parsedF;
                            if (txtSolFechaPresentacion != null && DateTime.TryParseExact(txtSolFechaPresentacion.Text.Trim(), "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out parsedF))
                            {
                                fechaPres = parsedF;
                            }
                            else if (txtSolFechaPresentacion != null && DateTime.TryParse(txtSolFechaPresentacion.Text.Trim(), out parsedF))
                            {
                                fechaPres = parsedF;
                            }

                            string bancoLote = txtSolBanco != null ? txtSolBanco.Text.Trim() : "";
                            string numCtaLote = txtSolNumeroCuenta != null ? txtSolNumeroCuenta.Text.Trim() : "";
                            string formaReintegroLote = (!string.IsNullOrWhiteSpace(bancoLote) && !string.IsNullOrWhiteSpace(numCtaLote))
                                ? "ACREDITACION_CUENTA"
                                : "NOTA_CREDITO";

                            var param = new ArrastreSolicitudParametrosDto
                            {
                                RucSujetoPasivo = txtSolRucSujeto != null ? txtSolRucSujeto.Text.Trim() : "",
                                RazonSocial = txtSolRazonSocial != null ? txtSolRazonSocial.Text.Trim() : "",
                                RucContador = txtSolRucContador != null ? txtSolRucContador.Text.Trim() : "",
                                NombreContador = txtSolNombreContador != null ? txtSolNombreContador.Text.Trim() : "",
                                CedulaRepresentante = txtSolCedulaRepresentante != null ? txtSolCedulaRepresentante.Text.Trim() : "",
                                NombreRepresentante = txtSolNombreRepresentante != null ? txtSolNombreRepresentante.Text.Trim() : "",
                                Email = txtSolEmail != null ? txtSolEmail.Text.Trim() : "",
                                Telefono = txtSolTelefono != null ? txtSolTelefono.Text.Trim() : "",
                                Direccion = txtSolDireccion != null ? txtSolDireccion.Text.Trim() : "",
                                CallePrincipal = txtSolDireccion != null ? txtSolDireccion.Text.Trim() : "",
                                Ciudad = txtSolCiudad != null && !string.IsNullOrWhiteSpace(txtSolCiudad.Text) ? txtSolCiudad.Text.Trim() : "Quito",
                                FechaPresentacion = fechaPres ?? DateTime.Today,
                                BancoNombre = bancoLote,
                                BancoTipoCuenta = ddlSolTipoCuenta != null ? ddlSolTipoCuenta.SelectedValue : "CORRIENTE",
                                BancoNumeroCuenta = numCtaLote,
                                FormaReintegro = formaReintegroLote,
                                MontoSolicitado = montoSolicitado,
                                MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(montoSolicitado),
                                ExplicacionNoCompensacion = txtSolExplicacion != null ? txtSolExplicacion.Text.Trim() : ""
                            };

                            byte[] bSol = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(targetId, VentaId, param, tplPath, aplicarSociedadSol);
                            ArrastreIvaRepository.GuardarEntregableFisico(targetId, string.Format("Solicitud_Devolucion_SRI_Orden_{0}.docx", targetId), bSol);
                        }
                    }
                    catch (Exception exSol)
                    {
                        System.Diagnostics.Trace.TraceWarning("No se pudo generar automáticamente la solicitud docx en lote: {0}", exSol.Message);
                    }
                }

                MostrarExito("Todos los archivos probatorios han sido generados y persistidos en el servidor con sus códigos MD5 calculados.");
                CargarHojaEntregables();
            }
            catch (Exception ex)
            {
                MostrarError("Error al generar y persistir los archivos probatorios: " + ex.Message);
            }
        }

        protected void btnDescargarDeclaraciones104Csv_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId > 0 ? TargetOrdenId : VentaId;
                byte[] bytes = ArrastreIvaExportService.GenerarDeclaraciones104Csv(targetId, VentaId);
                string filename = string.Format("Declaraciones_104_Orden_{0}.csv", targetId);
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, filename, bytes);
                EnviarArchivoDescarga(bytes, filename, "text/csv; charset=utf-8");
            }
            catch (Exception ex)
            {
                MostrarError("Error al descargar Declaraciones Formulario 104 en CSV: " + ex.Message);
            }
        }

        protected void btnDescargarMayoresContablesExcel_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId > 0 ? TargetOrdenId : VentaId;
                byte[] bytes = ArrastreIvaExportService.GenerarMayoresContablesExcel(targetId, VentaId);
                string filename = string.Format("Mayores_Contables_IVA_Orden_{0}.xlsx", targetId);
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, filename, bytes);
                EnviarArchivoDescarga(bytes, filename, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            }
            catch (Exception ex)
            {
                MostrarError("Error al descargar Mayores Contables en Excel: " + ex.Message);
            }
        }

        protected void btnRecalcularMd5_Click(object sender, EventArgs e)
        {
            try
            {
                CargarHojaEntregables();
                MostrarExito("Hashes MD5 recalculados correctamente a partir de los bytes reales de los archivos en disco.");
            }
            catch (Exception ex)
            {
                MostrarError("Error al recalcular hashes MD5: " + ex.Message);
            }
        }

        protected void btnDescargarCartaCdDocx_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId > 0 ? TargetOrdenId : VentaId;
                bool aplicarSociedad = AplicaCriterioContable;

                DateTime? fechaPres = null;
                DateTime parsedF;
                if (txtSolFechaPresentacion != null && DateTime.TryParseExact(txtSolFechaPresentacion.Text.Trim(), "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out parsedF))
                {
                    fechaPres = parsedF;
                }
                else if (txtSolFechaPresentacion != null && DateTime.TryParse(txtSolFechaPresentacion.Text.Trim(), out parsedF))
                {
                    fechaPres = parsedF;
                }

                var param = new ArrastreCartaCdParametrosDto
                {
                    RucSujetoPasivo = txtSolRucSujeto != null ? txtSolRucSujeto.Text.Trim() : "",
                    RazonSocial = txtSolRazonSocial != null ? txtSolRazonSocial.Text.Trim() : "",
                    CedulaRepresentante = txtSolCedulaRepresentante != null ? txtSolCedulaRepresentante.Text.Trim() : "",
                    NombreRepresentante = txtSolNombreRepresentante != null ? txtSolNombreRepresentante.Text.Trim() : "",
                    RucContador = txtSolRucContador != null ? txtSolRucContador.Text.Trim() : "",
                    NombreContador = txtSolNombreContador != null ? txtSolNombreContador.Text.Trim() : "",
                    Ciudad = txtSolCiudad != null ? txtSolCiudad.Text.Trim() : "Guayaquil",
                    Fecha = fechaPres ?? DateTime.Today,
                    MarcaCd = txtCdMarca != null ? txtCdMarca.Text.Trim() : "Maxell",
                    TipoCd = txtCdTipo != null ? txtCdTipo.Text.Trim() : "CD-R",
                    SerieCd = txtCdSerie != null ? txtCdSerie.Text.Trim() : ""
                };

                string tplPath = Server.MapPath("~/baseFormato/Plantilla_Carta_CD_SRI.docx");
                if (!System.IO.File.Exists(tplPath))
                {
                    tplPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "baseFormato", "Plantilla_Carta_CD_SRI.docx");
                }

                byte[] bytes = ArrastreIvaExportService.GenerarCartaCdDocx(targetId, VentaId, param, tplPath, aplicarSociedad);

                string filename = string.Format("Carta_Responsabilidad_CD_Orden_{0}.docx", targetId);
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, filename, bytes);

                EnviarArchivoDescarga(bytes, filename, "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
            }
            catch (Exception ex)
            {
                MostrarError("Error al generar la Carta CD: " + ex.Message);
            }
        }

        protected void btnDescargarPaqueteZip_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId > 0 ? TargetOrdenId : VentaId;
                bool aplicarSociedad = AplicaCriterioContable;

                byte[] bytes = ArrastreIvaExportService.GenerarPaqueteCdZip(targetId, VentaId, aplicarSociedad);

                string filename = string.Format("Archivos_CD_Devolucion_IVA_Orden_{0}.zip", targetId);
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, filename, bytes);

                EnviarArchivoDescarga(bytes, filename, "application/zip");
            }
            catch (Exception ex)
            {
                MostrarError("Error al generar el paquete ZIP para CD: " + ex.Message);
            }
        }

        protected void btnCerrarExpediente_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId > 0 ? TargetOrdenId : VentaId;
                bool aplicarSociedad = AplicaCriterioContable;

                var con = ArrastreIvaConsolidacionService.ConsolidarAnalisis(targetId, VentaId, aplicarSociedad);
                if (con.EstadoValidacionCierre == "BLOQUEADO")
                {
                    MostrarError("No se puede cerrar el expediente. Existen bloqueos no resueltos.");
                    CargarHojaEntregables();
                    return;
                }

                int usuarioId = ObtenerUsuarioAsesorId();
                string obs = txtObservacionesCierre != null ? txtObservacionesCierre.Text.Trim() : "";

                var repo = new ArrastreIvaRepository();
                bool exito = repo.CerrarExpediente(targetId, VentaId, usuarioId, obs, con.HashControlExpediente, con.EstadoValidacionCierre, con.AdvertenciasValidacion, con.BloqueosValidacion);
                if (exito)
                {
                    MostrarExito("Análisis finalizado. La venta está en la parte 3 de Órdenes Devoluciones para ingresar el número de trámite y enviarla a Seguimiento Trámites.");
                }
                else
                {
                    MostrarError("No se pudo completar el cierre del expediente en base de datos.");
                }

                CargarHojaEntregables();
            }
            catch (Exception ex)
            {
                MostrarError("Error al cerrar el expediente: " + ex.Message);
            }
        }

        protected void btnReabrirExpediente_Click(object sender, EventArgs e)
        {
            try
            {
                int targetId = TargetOrdenId > 0 ? TargetOrdenId : VentaId;
                int usuarioId = ObtenerUsuarioAsesorId();
                string motivo = txtObservacionesReapertura != null ? txtObservacionesReapertura.Text.Trim() : "";

                if (string.IsNullOrEmpty(motivo))
                {
                    MostrarError("Debe especificar un motivo formal para reabrir el expediente.");
                    return;
                }

                var repo = new ArrastreIvaRepository();
                bool exito = repo.ReabrirExpediente(targetId, VentaId, usuarioId, motivo);
                if (exito)
                {
                    MostrarExito("Expediente reabierto exitosamente para corrección y nueva validación.");
                }
                else
                {
                    MostrarError("No se pudo reabrir el expediente.");
                }

                CargarHojaEntregables();
            }
            catch (Exception ex)
            {
                MostrarError("Error al reabrir el expediente: " + ex.Message);
            }
        }

        #endregion

        private class OrdenDevolucionDatos
        {
            public int Id { get; set; }
            public int VentaId { get; set; }
            public string Estado { get; set; }
            public DateTime FechaCreacion { get; set; }
            public decimal? ValorSaldoFavorEstimado { get; set; }
            public decimal? ValorRecuperable { get; set; }
            public decimal? ValorServicioPropuesto { get; set; }
        }
    }
}
