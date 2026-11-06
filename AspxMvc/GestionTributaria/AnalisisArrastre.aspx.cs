using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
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

        protected string PestanaActiva
        {
            get { return ViewState["PestanaActiva"] != null ? (string)ViewState["PestanaActiva"] : "TRAMITE"; }
            set { ViewState["PestanaActiva"] = value; }
        }

        protected int AnioDesde
        {
            get { return ViewState["AnioDesde"] != null ? (int)ViewState["AnioDesde"] : 0; }
            set { ViewState["AnioDesde"] = value; }
        }

        protected int MesDesde
        {
            get { return ViewState["MesDesde"] != null ? (int)ViewState["MesDesde"] : 1; }
            set { ViewState["MesDesde"] = value; }
        }

        protected int AnioHasta
        {
            get { return ViewState["AnioHasta"] != null ? (int)ViewState["AnioHasta"] : 0; }
            set { ViewState["AnioHasta"] = value; }
        }

        protected int MesHasta
        {
            get { return ViewState["MesHasta"] != null ? (int)ViewState["MesHasta"] : 12; }
            set { ViewState["MesHasta"] = value; }
        }

        private bool EsPeriodoEnRango(int anio, int mes)
        {
            if (AnioDesde <= 0 && AnioHasta <= 0) return true;
            int val = anio * 100 + mes;
            int desde = (AnioDesde > 0 ? AnioDesde : anio) * 100 + (MesDesde > 0 ? MesDesde : 1);
            int hasta = (AnioHasta > 0 ? AnioHasta : anio) * 100 + (MesHasta > 0 ? MesHasta : 12);
            return val >= desde && val <= hasta;
        }

        private int TargetOrdenId
        {
            get { return OrdenId > 0 ? OrdenId : VentaId; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx", false);
                if (Context != null && Context.ApplicationInstance != null)
                    Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                int idParam;
                if ((!int.TryParse(Request.QueryString["ventaId"], out idParam) || idParam <= 0) &&
                    (!int.TryParse(Request.QueryString["idServicio"], out idParam) || idParam <= 0))
                {
                    MostrarError("Identificador de venta no proporcionado o no válido.", true);
                    return;
                }

                VentaId = idParam;
                CargarDatosTramite(idParam);
                ActivarPestana("INGRESO");
            }
        }

        private int ObtenerUsuarioActualId()
        {
            int usuarioId = 0;
            if (Session["userId"] != null)
                int.TryParse(Convert.ToString(Session["userId"]), out usuarioId);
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

            if (pnlTabIngreso != null) pnlTabIngreso.Visible = (tab == "INGRESO");
            if (pnlTabDiferencias != null) pnlTabDiferencias.Visible = (tab == "DIFERENCIAS");
            if (pnlTabAnalisisAut != null) pnlTabAnalisisAut.Visible = (tab == "ANALISIS_AUT");
            if (pnlTabLevantamiento != null) pnlTabLevantamiento.Visible = (tab == "LEVANTAMIENTO");
            if (pnlTabResumen != null) pnlTabResumen.Visible = (tab == "RESUMEN");
            if (pnlTabTablas != null) pnlTabTablas.Visible = (tab == "TABLAS");
            if (pnlTabCalculoReal != null) pnlTabCalculoReal.Visible = (tab == "CALCULO_REAL");
            if (pnlTabDecRecalculada != null) pnlTabDecRecalculada.Visible = (tab == "DEC_RECALCULADA");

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
            }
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
                    if (servicioId != 66 && servicioId != 67)
                    {
                        MostrarError("Acceso no permitido: Esta vista está restringida exclusivamente para trámites de Devolución de Retención en la Fuente de IVA (Naturales y Empresas).", true);
                        return;
                    }

                    var cliente = db.CLIENTES.FirstOrDefault(c => c.codCliente == venta.idCliente);
                    var servicio = db.GTSERVICIOS.FirstOrDefault(s => s.idServicio == servicioId);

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
                    }

                    lblClienteNombre.Text = cliente != null ? cliente.nombreRazonSocial : "No especificado";
                    lblClienteIdentificacion.Text = cliente != null ? cliente.numeroIdentificacion : "No especificado";
                    lblClienteTipo.Text = (cliente != null && cliente.personaNatural == "NO") || servicioId == 66
                        ? "Persona Jurídica (Empresa)"
                        : "Persona Natural";

                    // Determinación de Obligación Contable desde el registro real del cliente
                    bool obligadoReal = false;
                    if (servicioId == 66)
                    {
                        obligadoReal = true; // Toda sociedad / persona jurídica está obligada a llevar contabilidad por ley
                    }
                    else if (cliente != null)
                    {
                        if (!string.IsNullOrEmpty(cliente.oblgConta) && (cliente.oblgConta.StartsWith("S", StringComparison.OrdinalIgnoreCase) || cliente.oblgConta.Equals("OBLIGADO", StringComparison.OrdinalIgnoreCase)))
                        {
                            obligadoReal = true;
                        }
                        else if (cliente.Contabilidad == 1)
                        {
                            obligadoReal = true;
                        }
                    }

                    if (lblObligacionContable != null)
                    {
                        lblObligacionContable.Text = obligadoReal ? "Obligado a llevar contabilidad" : "No obligado a llevar contabilidad";
                        lblObligacionContable.CssClass = obligadoReal ? "aa-badge aa-badge-info" : "aa-badge aa-badge-warn";
                    }

                    if (chkObligadoContabilidad != null)
                    {
                        chkObligadoContabilidad.Checked = obligadoReal;
                    }

                    lblVentaId.Text = venta.sec.ToString(CultureInfo.InvariantCulture);
                    lblProceso.Text = !string.IsNullOrEmpty(venta.proceso) ? venta.proceso : "S/N";
                    lblCotizacion.Text = !string.IsNullOrEmpty(venta.NumCotizacion) ? venta.NumCotizacion : "S/C";
                    lblServicio.Text = servicio != null ? servicio.descripcion : ("Servicio #" + servicioId);
                    lblPeriodoDesde.Text = FormatearPeriodo(venta.mes, venta.anio);
                    lblPeriodoHasta.Text = FormatearPeriodo(venta.mesHasta, venta.anioHasta);

                    // Almacenar rango oficial de la venta
                    int aDesde = 0, mDesde = 1, aHasta = 0, mHasta = 12;
                    if (!string.IsNullOrEmpty(venta.anio) && int.TryParse(venta.anio, out aDesde)) { }
                    if (!string.IsNullOrEmpty(venta.mes) && int.TryParse(venta.mes, out mDesde)) { }
                    if (!string.IsNullOrEmpty(venta.anioHasta) && int.TryParse(venta.anioHasta, out aHasta)) { }
                    if (!string.IsNullOrEmpty(venta.mesHasta) && int.TryParse(venta.mesHasta, out mHasta)) { }

                    if (aDesde > 0) AnioDesde = aDesde;
                    if (mDesde > 0) MesDesde = mDesde;
                    if (aHasta > 0) AnioHasta = aHasta;
                    if (mHasta > 0) MesHasta = mHasta;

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
                var periodosEnRango = periodos.Where(p => EsPeriodoEnRango(p.Anio, p.Mes)).ToList();
                int cant104 = periodosEnRango.Count;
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

        private void CargarComprobantes()
        {
            try
            {
                var repo = new ArrastreIvaRepository();
                int targetId = TargetOrdenId;

                // 1. Cargar períodos oficiales Formulario 104
                var periodos = repo.ObtenerPeriodos(targetId);
                if (rptPeriodos104Resumen != null)
                {
                    rptPeriodos104Resumen.DataSource = periodos;
                    rptPeriodos104Resumen.DataBind();
                }

                // 2. Cargar comprobantes de retención
                var comps = repo.ObtenerComprobantes(targetId);
                if (comps != null && comps.Count > 0)
                {
                    if (pnlSinComprobantes != null) pnlSinComprobantes.Visible = false;
                    if (rptComprobantes != null)
                    {
                        rptComprobantes.Visible = true;
                        rptComprobantes.DataSource = comps;
                        rptComprobantes.DataBind();
                    }
                }
                else
                {
                    if (pnlSinComprobantes != null) pnlSinComprobantes.Visible = true;
                    if (rptComprobantes != null)
                    {
                        rptComprobantes.Visible = false;
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarError("Error al cargar información del SRI y comprobantes: " + ex.Message);
            }
        }

        protected void btnCargarXml_Click(object sender, EventArgs e)
        {
            if (fuXmlRetenciones == null || !fuXmlRetenciones.HasFiles)
            {
                lblMensajeCargaXml.Text = "Por favor seleccione al menos un archivo XML de retención del SRI.";
                lblMensajeCargaXml.ForeColor = Color.FromArgb(185, 28, 28);
                return;
            }

            try
            {
                var extractor = new ArrastreIvaExtractorService();
                var repo = new ArrastreIvaRepository();
                int usuarioId = ObtenerUsuarioActualId();
                int targetId = TargetOrdenId;

                int cargados = 0;
                int errores = 0;

                foreach (var file in fuXmlRetenciones.PostedFiles)
                {
                    try
                    {
                        if (!file.FileName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                        {
                            errores++;
                            continue;
                        }

                        using (var reader = new StreamReader(file.InputStream, Encoding.UTF8))
                        {
                            string xmlText = reader.ReadToEnd();
                            var lista = extractor.ExtraerDesdeXml(xmlText, targetId, null, usuarioId);
                            if (lista != null && lista.Count > 0)
                            {
                                foreach (var comp in lista)
                                {
                                    // Comprobar si ya existía para evitar duplicados y enriquecer trazabilidad
                                    var existente = repo.BuscarComprobanteExistente(targetId, comp.ClaveAccesoSRI, comp.RucEmisor, comp.EstablecimientoRetencion, comp.PuntoEmisionRetencion, comp.SecuencialRetencion);
                                    if (existente != null)
                                    {
                                        existente.ExisteEnXml = true;
                                        if (existente.ExisteEnLevantamientoSri)
                                        {
                                            existente.DiferenciaValorSriVsXml = Math.Abs(existente.ValorRetenidoTotal - comp.ValorRetenidoTotal);
                                            existente.EstadoAuditoria = (existente.DiferenciaValorSriVsXml <= 0.01m) ? "CONCILIADO" : "DIFERENCIA_VALOR";
                                        }
                                        repo.ActualizarComprobante(targetId, existente);
                                    }
                                    else
                                    {
                                        repo.AgregarComprobante(targetId, comp, usuarioId);
                                    }
                                    cargados++;
                                }
                            }
                            else
                            {
                                errores++;
                            }
                        }
                    }
                    catch
                    {
                        errores++;
                    }
                }

                lblMensajeCargaXml.Text = string.Format("Se procesaron {0} comprobante(s) XML correctamente. (Errores/Omitidos: {1})", cargados, errores);
                lblMensajeCargaXml.ForeColor = (cargados > 0) 
                    ? Color.FromArgb(22, 101, 52) 
                    : Color.FromArgb(185, 28, 28);

                CargarComprobantes();
            }
            catch (Exception ex)
            {
                MostrarError("Error durante el procesamiento masivo de XMLs: " + ex.Message);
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

                int cargados = 0;
                int escaneados = 0;
                int errores = 0;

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
                                if (comp.OrigenDato == "PDF_ESCANEO")
                                {
                                    escaneados++;
                                }

                                var existente = repo.BuscarComprobanteExistente(targetId, comp.ClaveAccesoSRI, comp.RucEmisor, comp.EstablecimientoRetencion, comp.PuntoEmisionRetencion, comp.SecuencialRetencion);
                                if (existente != null)
                                {
                                    existente.ExisteEnLevantamientoSri = true;
                                    if (comp.ValorRetenidoTotal > 0 && existente.ExisteEnXml)
                                    {
                                        existente.DiferenciaValorSriVsXml = Math.Abs(existente.ValorRetenidoTotal - comp.ValorRetenidoTotal);
                                        existente.EstadoAuditoria = (existente.DiferenciaValorSriVsXml <= 0.01m) ? EstadoAuditoriaComprobante.Validado : "DIFERENCIA_VALOR";
                                    }
                                    if (!string.IsNullOrEmpty(comp.ObservacionesAuditoria))
                                    {
                                        existente.ObservacionesAuditoria = string.IsNullOrEmpty(existente.ObservacionesAuditoria)
                                            ? comp.ObservacionesAuditoria
                                            : existente.ObservacionesAuditoria + " | " + comp.ObservacionesAuditoria;
                                    }
                                    repo.ActualizarComprobante(targetId, existente);
                                }
                                else
                                {
                                    repo.AgregarComprobante(targetId, comp, usuarioId);
                                }
                                cargados++;
                            }
                        }
                        else
                        {
                            errores++;
                        }
                    }
                    catch
                    {
                        errores++;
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

                lblMensajeCargaPdf.Text = msg;
                lblMensajeCargaPdf.ForeColor = (cargados > 0)
                    ? Color.FromArgb(22, 101, 52)
                    : Color.FromArgb(185, 28, 28);

                CargarComprobantes();
            }
            catch (Exception ex)
            {
                MostrarError("Error durante el procesamiento de PDFs: " + ex.Message);
            }
        }

        protected void btnCargarExcelSri_Click(object sender, EventArgs e)
        {
            if (fuExcelSri == null || !fuExcelSri.HasFile)
            {
                lblMensajeExcelSri.Text = "Seleccione el archivo Excel o CSV con el listado descargado del SRI.";
                lblMensajeExcelSri.ForeColor = Color.FromArgb(185, 28, 28);
                return;
            }

            try
            {
                var extractor = new ArrastreIvaExtractorService();
                var repo = new ArrastreIvaRepository();
                int usuarioId = ObtenerUsuarioActualId();
                int targetId = TargetOrdenId;

                var comprobantesSri = extractor.ExtraerDesdeExcelSri(fuExcelSri.FileContent, targetId, usuarioId, fuExcelSri.FileName);

                if (comprobantesSri == null || comprobantesSri.Count == 0)
                {
                    lblMensajeExcelSri.Text = "No se encontraron registros de retención válidos en el archivo proporcionado.";
                    lblMensajeExcelSri.ForeColor = Color.FromArgb(185, 28, 28);
                    return;
                }

                int conciliadosConXml = 0;
                int nuevosAgregados = 0;

                foreach (var cSri in comprobantesSri)
                {
                    var existente = repo.BuscarComprobanteExistente(targetId, cSri.ClaveAccesoSRI, cSri.RucEmisor, cSri.EstablecimientoRetencion, cSri.PuntoEmisionRetencion, cSri.SecuencialRetencion);
                    if (existente != null)
                    {
                        existente.ExisteEnLevantamientoSri = true;
                        existente.DiferenciaValorSriVsXml = Math.Abs(existente.ValorRetenidoTotal - cSri.ValorRetenidoTotal);
                        if (existente.DiferenciaValorSriVsXml <= 0.01m)
                        {
                            existente.EstadoAuditoria = "CONCILIADO";
                            existente.ObservacionConciliacion = "Validado: Coincide exactamente en XML y Levantamiento SRI.";
                        }
                        else
                        {
                            existente.EstadoAuditoria = "DIFERENCIA_VALOR";
                            existente.ObservacionConciliacion = string.Format("Diferencia de valor entre XML (${0:F2}) y SRI (${1:F2})", existente.ValorRetenidoTotal, cSri.ValorRetenidoTotal);
                        }
                        repo.ActualizarComprobante(targetId, existente);
                        conciliadosConXml++;
                    }
                    else
                    {
                        cSri.ExisteEnLevantamientoSri = true;
                        cSri.ExisteEnXml = false;
                        cSri.OrigenDato = "SRI_EXCEL";
                        cSri.ObservacionConciliacion = "Incorporado desde listado digital del SRI.";
                        repo.AgregarComprobante(targetId, cSri, usuarioId);
                        nuevosAgregados++;
                    }
                }

                lblMensajeExcelSri.Text = string.Format("Importación SRI completada: {0} registros procesados ({1} conciliados con XMLs/físicos existentes, {2} nuevos incorporados sin duplicados).", 
                    comprobantesSri.Count, conciliadosConXml, nuevosAgregados);
                lblMensajeExcelSri.ForeColor = Color.FromArgb(22, 101, 52);

                CargarComprobantes();
            }
            catch (Exception ex)
            {
                MostrarError("Error al importar el levantamiento digital del SRI: " + ex.Message);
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
                    MostrarError("El RUC del emisor debe tener exactamente 13 dígitos.");
                    return;
                }

                if (string.IsNullOrEmpty(razon))
                {
                    MostrarError("Ingrese la razón social o nombre del emisor.");
                    return;
                }

                DateTime fechaEmision;
                if (!DateTime.TryParseExact((txtManFecha.Text ?? "").Trim(), new[] { "dd/MM/yyyy", "yyyy-MM-dd", "d/M/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaEmision))
                {
                    MostrarError("Formato de fecha de emisión inválido. Utilice dd/MM/yyyy.");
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
                    EstadoAuditoria = "VALIDO",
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

                MostrarExito("Comprobante físico agregado exitosamente a la auditoría.");
                txtManRuc.Text = "";
                txtManRazon.Text = "";
                txtManRetencion.Text = "";
                txtManAutorizacion.Text = "";
                txtManFecha.Text = "";
                txtManBase.Text = "";
                txtManValor.Text = "";

                CargarComprobantes();
            }
            catch (Exception ex)
            {
                MostrarError("Error al registrar comprobante manual: " + ex.Message);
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

                // Determinación de obligatoriedad según registro real del cliente
                bool obligadoConta = (chkObligadoContabilidad != null && chkObligadoContabilidad.Checked) || ServicioId == 66;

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
                    string cta = estaCargado ? (itemsTipo[0].CodigoCuenta + " - " + itemsTipo[0].NombreCuenta) : "No asignada";
                    string pers = estaCargado ? (itemsTipo.Count + " período(s)") : "Sin datos";
                    decimal totDeb = itemsTipo.Sum(m => m.Debitos);
                    decimal totCred = itemsTipo.Sum(m => m.Creditos);
                    decimal saldoFin = itemsTipo.Count > 0 ? itemsTipo.Last().SaldoFinal : 0m;
                    string arch = itemsTipo.Count > 0 ? itemsTipo[0].ArchivoOrigen : "Pendiente de carga";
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
                lblMensajeForm104.Text = "Seleccione un archivo de declaración Formulario 104 (PDF oficial del SRI, XML oficial o libro Excel).";
                lblMensajeForm104.ForeColor = Color.FromArgb(185, 28, 28);
                return;
            }

            try
            {
                var extractor = new ArrastreIvaExtractorService();
                int usuarioId = ObtenerUsuarioActualId();
                int targetId = TargetOrdenId;
                string fileName = fuFormulario104.FileName;

                var listaExtraida = extractor.ExtraerFormularios104(fuFormulario104.FileContent, fileName, targetId, usuarioId);

                if (listaExtraida == null || listaExtraida.Count == 0)
                {
                    lblMensajeForm104.Text = "No se pudieron extraer declaraciones válidas del archivo seleccionado. Asegúrese de subir el PDF oficial del SRI, XML oficial o la plantilla Excel de Formulario 104 con casillas reconocibles (411, 499, 564, 609, etc.).";
                    lblMensajeForm104.ForeColor = Color.FromArgb(185, 28, 28);
                    pnlVistaPreviaDeclaracion.Visible = false;
                    CargarHojaIngreso();
                    return;
                }

                // Guardar temporalmente en sesión para revisión en la vista previa
                Session["Arrastre104_Pendiente_" + targetId] = listaExtraida;

                // Mostrar vista previa con validación exhaustiva
                MostrarVistaPreviaDeclaracion(listaExtraida, fileName);
            }
            catch (Exception ex)
            {
                MostrarError("Error al procesar el Formulario 104: " + ex.Message);
            }
        }

        private void MostrarVistaPreviaDeclaracion(List<ArrastrePeriodoDto> listaExtraida, string fileName)
        {
            var p = listaExtraida.First();
            pnlVistaPreviaDeclaracion.Visible = true;

            lblPrevTitulo.Text = string.Format("Vista Previa y Validación: {0} ({1} período(s) detectado(s))", fileName, listaExtraida.Count);
            lblPrevRuc.Text = !string.IsNullOrEmpty(p.RucContribuyente) ? p.RucContribuyente : "No detectado en archivo";
            lblPrevRazon.Text = !string.IsNullOrEmpty(p.RazonSocialContribuyente) ? p.RazonSocialContribuyente : "No detectada en archivo";
            lblPrevPeriodo.Text = string.Format("{0} ({1}/{2})", p.NombrePeriodo, p.Mes, p.Anio);
            lblPrevTipoEstado.Text = string.Format("{0} / {1}", p.TipoDeclaracion ?? "ORIGINAL", p.EstadoDeclaracion ?? "CUMPLIDA");
            lblPrevSerial.Text = !string.IsNullOrEmpty(p.NumeroFormularioSRI) ? p.NumeroFormularioSRI : "S/N";
            lblPrevFechaPaginas.Text = string.Format("{0:dd/MM/yyyy} &middot; {1} página(s) procesada(s)", p.FechaPresentacionSRI ?? DateTime.Today, p.PaginasProcesadas > 0 ? p.PaginasProcesadas : 1);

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

            lblComprobacionFormula.Text = string.Format(
                "<i class=\"fa fa-calculator\"></i> <strong>Comprobación Tributaria:</strong> Casilla 499 ({0:N2}) - Casilla 564 ({1:N2}) = {2:N2} &rarr; {3} con Casilla 601 ({4:N2}). &nbsp;|&nbsp; Fondo Adquisiciones (615): {5:N2} &nbsp;|&nbsp; Fondo Retenciones (617): <strong style=\"color:#15803d;\">{6:N2}</strong>.",
                p.Dec499, p.Dec564, diff499_564,
                coincideFormula ? "<span style=\"color:#15803d; font-weight:700;\">COINCIDE EXACTAMENTE</span>" : "<span style=\"color:#b45309; font-weight:700;\">DIVERGENCIA</span>",
                p.Dec601, p.Dec615, p.Dec617);

            // Validaciones de Integridad y Coincidencia con la Venta / Orden
            string rucCliente = (lblClienteIdentificacion.Text ?? "").Trim();
            bool rucValido = true;
            string motivoBloqueo = "";

            if (!string.IsNullOrEmpty(p.RucContribuyente) && !string.IsNullOrEmpty(rucCliente) && rucCliente != "No especificado")
            {
                // RUC del documento debe corresponder al cliente
                if (!p.RucContribuyente.StartsWith(rucCliente, StringComparison.OrdinalIgnoreCase) &&
                    !rucCliente.StartsWith(p.RucContribuyente, StringComparison.OrdinalIgnoreCase))
                {
                    rucValido = false;
                    motivoBloqueo = string.Format("El RUC detectado en la declaración ({0} - {1}) NO coincide con el cliente de este trámite ({2} - {3}). No se permite incorporar declaraciones de contribuyentes ajenos.",
                        p.RucContribuyente, p.RazonSocialContribuyente, rucCliente, lblClienteNombre.Text);
                }
            }

            bool periodoEnRango = EsPeriodoEnRango(p.Anio, p.Mes);
            if (!periodoEnRango && string.IsNullOrEmpty(motivoBloqueo))
            {
                motivoBloqueo = string.Format("El período de la declaración ({0}) se encuentra fuera del rango oficial solicitado para esta orden ({1}/{2} a {3}/{4}).",
                    p.NombrePeriodo, MesDesde, AnioDesde, MesHasta, AnioHasta);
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
            else if (!periodoEnRango)
            {
                pnlAlertaValidacion.BackColor = Color.FromArgb(255, 251, 235);
                pnlAlertaValidacion.BorderColor = Color.FromArgb(251, 191, 36);
                pnlAlertaValidacion.BorderStyle = BorderStyle.Solid;
                pnlAlertaValidacion.BorderWidth = Unit.Pixel(1);
                lblMensajeValidacionPrev.Text = "<i class=\"fa fa-exclamation-triangle\" style=\"color:#d97706; margin-right:6px;\"></i><strong>ADVERTENCIA DE PERÍODO:</strong> " + motivoBloqueo;
                lblMensajeValidacionPrev.ForeColor = Color.FromArgb(146, 64, 14);
                lblPrevBadgeEstado.Text = "PERÍODO FUERA DE RANGO";
                lblPrevBadgeEstado.CssClass = "aa-badge aa-badge-warning";
                btnConfirmarIncorporar.Enabled = false;
                btnConfirmarIncorporar.CssClass = "aa-btn aa-btn-secondary";
            }
            else
            {
                pnlAlertaValidacion.BackColor = Color.FromArgb(240, 253, 244);
                pnlAlertaValidacion.BorderColor = Color.FromArgb(134, 239, 172);
                pnlAlertaValidacion.BorderStyle = BorderStyle.Solid;
                pnlAlertaValidacion.BorderWidth = Unit.Pixel(1);
                lblMensajeValidacionPrev.Text = "<i class=\"fa fa-check-circle\" style=\"color:#16a34a; margin-right:6px;\"></i><strong>DECLARACIÓN VALIDADA:</strong> El RUC coincide con el cliente de la orden, el período está en rango y las casillas tributarias fueron extraídas correctamente. Presione 'Confirmar e Incorporar a la Matriz' para persistir en el análisis.";
                lblMensajeValidacionPrev.ForeColor = Color.FromArgb(22, 101, 52);
                lblPrevBadgeEstado.Text = "VALIDADO - LISTO";
                lblPrevBadgeEstado.CssClass = "aa-badge aa-badge-success";
                btnConfirmarIncorporar.Enabled = true;
                btnConfirmarIncorporar.CssClass = "aa-btn aa-btn-primary";
            }
        }

        protected void btnConfirmarIncorporar_Click(object sender, EventArgs e)
        {
            int targetId = TargetOrdenId;
            var listaExtraida = Session["Arrastre104_Pendiente_" + targetId] as List<ArrastrePeriodoDto>;
            if (listaExtraida == null || listaExtraida.Count == 0)
            {
                lblMensajeForm104.Text = "No hay declaraciones pendientes de confirmación. Por favor seleccione un archivo.";
                lblMensajeForm104.ForeColor = Color.FromArgb(185, 28, 28);
                pnlVistaPreviaDeclaracion.Visible = false;
                return;
            }

            try
            {
                var repo = new ArrastreIvaRepository();
                int usuarioId = ObtenerUsuarioActualId();
                var periodosExistentes = repo.ObtenerPeriodos(targetId) ?? new List<ArrastrePeriodoDto>();

                int nuevos = 0;
                int actualizados = 0;

                foreach (var extraido in listaExtraida)
                {
                    var existente = periodosExistentes.FirstOrDefault(p => p.Anio == extraido.Anio && p.Mes == extraido.Mes);
                    if (existente != null)
                    {
                        actualizados++;
                        if (!string.IsNullOrEmpty(extraido.NumeroFormularioSRI) && extraido.NumeroFormularioSRI != "Declarado")
                            existente.NumeroFormularioSRI = extraido.NumeroFormularioSRI;
                        if (!string.IsNullOrEmpty(extraido.TipoDeclaracion))
                            existente.TipoDeclaracion = extraido.TipoDeclaracion;
                        if (!string.IsNullOrEmpty(extraido.RucContribuyente))
                            existente.RucContribuyente = extraido.RucContribuyente;
                        if (!string.IsNullOrEmpty(extraido.RazonSocialContribuyente))
                            existente.RazonSocialContribuyente = extraido.RazonSocialContribuyente;
                        if (!string.IsNullOrEmpty(extraido.CodigoVerificadorSRI))
                            existente.CodigoVerificadorSRI = extraido.CodigoVerificadorSRI;
                        if (!string.IsNullOrEmpty(extraido.EstadoDeclaracion))
                            existente.EstadoDeclaracion = extraido.EstadoDeclaracion;
                        if (!string.IsNullOrEmpty(extraido.ArchivoOrigen))
                            existente.ArchivoOrigen = extraido.ArchivoOrigen;
                        if (extraido.PaginasProcesadas > 0)
                            existente.PaginasProcesadas = extraido.PaginasProcesadas;
                        if (!string.IsNullOrEmpty(extraido.DetalleCasillasJson))
                            existente.DetalleCasillasJson = extraido.DetalleCasillasJson;

                        existente.Dec411 = extraido.Dec411;
                        existente.Dec419 = extraido.Dec419;
                        existente.Dec482 = extraido.Dec482;
                        existente.Dec499 = extraido.Dec499;
                        existente.Dec510 = extraido.Dec510;
                        existente.Dec519 = extraido.Dec519;
                        existente.Dec563 = extraido.Dec563;
                        existente.Dec564 = extraido.Dec564;
                        existente.Dec601 = extraido.Dec601;
                        existente.Dec602 = extraido.Dec602;
                        existente.Dec605 = extraido.Dec605;
                        existente.Dec606 = extraido.Dec606;
                        existente.Dec609 = extraido.Dec609;
                        existente.Dec613 = extraido.Dec613;
                        existente.Dec615 = extraido.Dec615;
                        existente.Dec617 = extraido.Dec617;
                        existente.Dec620 = extraido.Dec620;
                        existente.UsuarioModifica = usuarioId;
                        existente.FechaModificacion = DateTime.Now;
                    }
                    else
                    {
                        nuevos++;
                        periodosExistentes.Add(extraido);
                    }
                }

                repo.GuardarPeriodos(targetId, periodosExistentes, usuarioId);

                Session.Remove("Arrastre104_Pendiente_" + targetId);
                pnlVistaPreviaDeclaracion.Visible = false;

                // Re-bind y refresco inmediato
                CargarHojaIngreso();
                ActualizarEstadoEtapas(TargetOrdenId, chkObligadoContabilidad != null && chkObligadoContabilidad.Checked);

                lblMensajeForm104.Text = string.Format("Éxito: Se incorporaron {0} período(s) de Formulario 104 ({1} nuevos, {2} actualizados) a la matriz mensual correctamente.",
                    listaExtraida.Count, nuevos, actualizados);
                lblMensajeForm104.ForeColor = Color.FromArgb(22, 101, 52);
            }
            catch (Exception ex)
            {
                MostrarError("Error al guardar la declaración confirmada: " + ex.Message);
            }
        }

        protected void btnCancelarVistaPrevia_Click(object sender, EventArgs e)
        {
            Session.Remove("Arrastre104_Pendiente_" + TargetOrdenId);
            pnlVistaPreviaDeclaracion.Visible = false;
            lblMensajeForm104.Text = "Incorporación descartada por el asesor.";
            lblMensajeForm104.ForeColor = Color.FromArgb(100, 116, 139);
        }

        protected void btnCargarMayor_Click(object sender, EventArgs e)
        {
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
                var repo = new ArrastreIvaRepository();
                int usuarioId = ObtenerUsuarioActualId();
                int targetId = TargetOrdenId;

                string codManual = (txtCodigoCuentaMapeo.Text ?? "").Trim();
                string nomManual = (txtNombreCuentaMapeo.Text ?? "").Trim();

                var mayoresExtraidos = extractor.ExtraerMayorContableDesdeExcel(
                    fuMayorContable.FileContent, tipoManual, codManual, nomManual, targetId, usuarioId, fuMayorContable.FileName);

                if (mayoresExtraidos == null || mayoresExtraidos.Count == 0)
                {
                    lblMensajeMayor.Text = "No se pudieron extraer movimientos contables del archivo proporcionado.";
                    lblMensajeMayor.ForeColor = Color.FromArgb(185, 28, 28);
                    return;
                }

                repo.GuardarMayores(targetId, mayoresExtraidos, usuarioId);

                // Actualizar los períodos correspondientes en la cadena
                var periodos = repo.ObtenerPeriodos(targetId);
                foreach (var m in mayoresExtraidos)
                {
                    var p = periodos.FirstOrDefault(item => item.Anio == m.Anio && item.Mes == m.Mes);
                    if (p != null)
                    {
                        if (m.TipoMayor == TipoMayorContable.RetencionesIva)
                            p.MayorRetenciones = m.Debitos > 0 ? m.Debitos : m.SaldoFinal;
                        else if (m.TipoMayor == TipoMayorContable.IvaVentas)
                            p.MayorDebitoVentas = m.Creditos > 0 ? m.Creditos : m.SaldoFinal;
                        else if (m.TipoMayor == TipoMayorContable.IvaCompras)
                            p.MayorCreditoCompras = m.Debitos > 0 ? m.Debitos : m.SaldoFinal;
                    }
                }
                repo.GuardarPeriodos(targetId, periodos, usuarioId);

                var primerMayor = mayoresExtraidos.First();
                lblMensajeMayor.Text = string.Format("Mayor procesado exitosamente: {0} período(s) incorporados para el rubro '{1}' (Cuenta: {2} - {3}).", 
                    mayoresExtraidos.Count, 
                    ArrastreIvaExtractorService.ObtenerNombreRubro(primerMayor.TipoMayor),
                    primerMayor.CodigoCuenta,
                    primerMayor.NombreCuenta);
                lblMensajeMayor.ForeColor = Color.FromArgb(22, 101, 52);

                CargarMayores();
            }
            catch (Exception ex)
            {
                lblMensajeMayor.Text = ex.Message;
                lblMensajeMayor.ForeColor = Color.FromArgb(185, 28, 28);
                MostrarError("Error al procesar el mayor contable: " + ex.Message);
            }
        }

        #endregion

        #region Pestaña 3: Conciliar y Calcular (Cadena)

        private void CargarCadenaYConciliacion()
        {
            try
            {
                var repo = new ArrastreIvaRepository();
                int targetId = TargetOrdenId;
                var todosPeriodos = repo.ObtenerPeriodos(targetId) ?? new List<ArrastrePeriodoDto>();

                // Separar períodos válidos en el rango de la venta vs registros ajenos
                var periodosValidos = todosPeriodos
                    .Where(p => EsPeriodoEnRango(p.Anio, p.Mes))
                    .OrderBy(p => p.Anio)
                    .ThenBy(p => p.Mes)
                    .ToList();

                var periodosFueraRango = todosPeriodos
                    .Where(p => !EsPeriodoEnRango(p.Anio, p.Mes))
                    .ToList();

                // Alerta de períodos ajenos fuera de rango
                if (pnlPeriodosFueraRango != null)
                {
                    if (periodosFueraRango.Count > 0)
                    {
                        pnlPeriodosFueraRango.Visible = true;
                        if (lblPeriodosFueraRango != null)
                        {
                            lblPeriodosFueraRango.Text = string.Format(
                                "Se detectaron {0} período(s) en base de datos fuera del rango de la venta ({1}/{2} a {3}/{4}). Puede excluirlos con el botón adjunto para mantener la cadena 100% limpia.",
                                periodosFueraRango.Count, MesDesde, AnioDesde, MesHasta, AnioHasta);
                        }
                    }
                    else
                    {
                        pnlPeriodosFueraRango.Visible = false;
                    }
                }

                // Si no hay períodos en el rango, mostrar estado de espera informativo sin inventar datos
                if (periodosValidos.Count == 0)
                {
                    if (pnlSinCadena != null) pnlSinCadena.Visible = true;
                    if (pnlCadenaConDatos != null) pnlCadenaConDatos.Visible = false;
                    if (lblSinCadenaMensaje != null)
                    {
                        lblSinCadenaMensaje.Text = string.Format(
                            "No existen declaraciones de Formulario 104 cargadas para el rango solicitado de la venta ({0}/{1} a {2}/{3}). Cargue las declaraciones en el Paso 2 para generar la matriz de arrastre sin inventar datos.",
                            MesDesde, AnioDesde, MesHasta, AnioHasta);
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

                // Re-numerar secuencia de períodos en rango
                for (int i = 0; i < periodosValidos.Count; i++)
                {
                    periodosValidos[i].NumeroPeriodoSecuencia = i + 1;
                }

                var comprobantes = repo.ObtenerComprobantes(targetId);
                var mayores = repo.ObtenerMayores(targetId);
                var concilExistentes = repo.ObtenerConciliaciones(targetId);
                bool obligado = chkObligadoContabilidad != null && chkObligadoContabilidad.Checked;

                decimal saldoInicialAdq = (periodosValidos.Count > 0) ? periodosValidos[0].Dec605 : 0.00m;
                decimal saldoInicialRet = (periodosValidos.Count > 0) ? periodosValidos[0].Dec606 : 0.00m;

                var calc = new ArrastreIvaCalculatorService();
                var resultado = calc.ProcesarCadena(periodosValidos, comprobantes, mayores, concilExistentes, saldoInicialAdq, saldoInicialRet, obligado, DateTime.Today);

                if (rptCadenaPeriodos != null)
                {
                    rptCadenaPeriodos.DataSource = resultado.Periodos;
                    rptCadenaPeriodos.DataBind();
                }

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

                    // Guardar conciliaciones actualizadas en repositorio
                    repo.GuardarConciliaciones(targetId, resultado.Conciliaciones, ObtenerUsuarioActualId());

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
            catch (Exception ex)
            {
                MostrarError("Error al calcular la cadena y conciliación: " + ex.Message);
            }
        }

        private CalculoCadenaResultado ObtenerResultadoCalculo()
        {
            var repo = new ArrastreIvaRepository();
            int targetId = TargetOrdenId;
            var todos = repo.ObtenerPeriodos(targetId) ?? new List<ArrastrePeriodoDto>();
            var enRango = todos.Where(p => EsPeriodoEnRango(p.Anio, p.Mes)).OrderBy(p => p.Anio).ThenBy(p => p.Mes).ToList();

            for (int i = 0; i < enRango.Count; i++)
                enRango[i].NumeroPeriodoSecuencia = i + 1;

            var comps = repo.ObtenerComprobantes(targetId);
            var mayores = repo.ObtenerMayores(targetId);
            var concils = repo.ObtenerConciliaciones(targetId);
            bool obligado = chkObligadoContabilidad != null && chkObligadoContabilidad.Checked;

            decimal saldoInicialAdq = enRango.Count > 0 ? enRango[0].Dec605 : 0.00m;
            decimal saldoInicialRet = enRango.Count > 0 ? enRango[0].Dec606 : 0.00m;

            var calc = new ArrastreIvaCalculatorService();
            return calc.ProcesarCadena(enRango, comps, mayores, concils, saldoInicialAdq, saldoInicialRet, obligado, DateTime.Today);
        }

        private void CargarHojaIngreso()
        {
            try
            {
                var res = ObtenerResultadoCalculo();
                bool tienePeriodos = res.Periodos != null && res.Periodos.Count > 0;

                if (pnlSinDeclaraciones104 != null)
                    pnlSinDeclaraciones104.Visible = !tienePeriodos;

                if (tblIngresoDeclaraciones != null)
                    tblIngresoDeclaraciones.Visible = tienePeriodos;

                if (rptIngresoDeclaraciones != null)
                {
                    rptIngresoDeclaraciones.DataSource = res.Periodos;
                    rptIngresoDeclaraciones.DataBind();
                }

                if (lblPeriodoRangoGuia != null)
                {
                    lblPeriodoRangoGuia.Text = string.Format("{0} {1} — {2} {3}",
                        new CultureInfo("es-EC").DateTimeFormat.GetMonthName(MesDesde > 0 ? MesDesde : 1), AnioDesde,
                        new CultureInfo("es-EC").DateTimeFormat.GetMonthName(MesHasta > 0 ? MesHasta : 12), AnioHasta);
                }
            }
            catch (Exception ex)
            {
                MostrarError("Error al cargar la Hoja 1 (Ingreso): " + ex.Message);
            }
        }

        private void CargarHojaDiferencias()
        {
            try
            {
                var res = ObtenerResultadoCalculo();
                bool tienePeriodos = res.Periodos != null && res.Periodos.Count > 0;

                if (pnlSinDiferencias != null) pnlSinDiferencias.Visible = !tienePeriodos;
                if (tblDiferencias != null) tblDiferencias.Visible = tienePeriodos;

                if (!tienePeriodos) return;

                bool obligado = chkObligadoContabilidad != null && chkObligadoContabilidad.Checked;

                var difs = res.Periodos.Select(p =>
                {
                    decimal retAud = obligado && p.MayorRetenciones.HasValue
                        ? Math.Min(p.Dec609, Math.Min(p.MayorRetenciones.Value, p.FisicoRetenciones > 0 ? p.FisicoRetenciones : p.Dec609))
                        : Math.Min(p.Dec609, p.FisicoRetenciones > 0 ? p.FisicoRetenciones : p.Dec609);

                    return new ArrastreDiferenciasDto
                    {
                        NombrePeriodo = p.NombrePeriodo,
                        Dec499 = p.Dec499,
                        Rec499 = p.BaseDebitoAjustado,
                        Dec564 = p.Dec564,
                        Rec564 = p.BaseCreditoAjustado,
                        Dec601 = p.Dec601,
                        Rec601 = p.ImpuestoCausadoAjustado,
                        Dec609 = p.Dec609,
                        Rec609 = retAud,
                        Dec615 = p.Dec615,
                        Rec615 = p.SaldoProxAdquisicionesAjustado,
                        Dec617 = p.Dec617,
                        Rec617 = p.SaldoProxRetencionesAjustado,
                        Dec620 = p.Dec620,
                        Rec620 = p.SubtotalPagarAjustado
                    };
                }).ToList();

                if (rptDiferencias != null)
                {
                    rptDiferencias.DataSource = difs;
                    rptDiferencias.DataBind();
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
                var res = ObtenerResultadoCalculo();
                bool tienePeriodos = res.Periodos != null && res.Periodos.Count > 0;

                if (pnlSinAnalisisAut != null) pnlSinAnalisisAut.Visible = !tienePeriodos;
                if (tblAnalisisAut != null) tblAnalisisAut.Visible = tienePeriodos;

                if (!tienePeriodos) return;

                bool obligado = chkObligadoContabilidad != null && chkObligadoContabilidad.Checked;

                var lista = res.Periodos.Select(p =>
                {
                    decimal retAud = obligado && p.MayorRetenciones.HasValue
                        ? Math.Min(p.Dec609, Math.Min(p.MayorRetenciones.Value, p.FisicoRetenciones > 0 ? p.FisicoRetenciones : p.Dec609))
                        : Math.Min(p.Dec609, p.FisicoRetenciones > 0 ? p.FisicoRetenciones : p.Dec609);

                    string estado = "CONCILIADO";
                    if (Math.Abs(p.BaseDebitoAjustado - p.Dec499) > 0.01m || Math.Abs(p.BaseCreditoAjustado - p.Dec564) > 0.01m || Math.Abs(retAud - p.Dec609) > 0.01m)
                        estado = "CON_DIFERENCIAS";

                    return new ArrastreAnalisisAutDto
                    {
                        NombrePeriodo = p.NombrePeriodo,
                        VentaDeclarada = p.Dec499,
                        VentaMayor = p.MayorDebitoVentas,
                        VentaAuditada = p.BaseDebitoAjustado,
                        VentaCriterio = obligado && p.MayorDebitoVentas.HasValue ? "MAX(Dec, Mayor)" : "Declarado Oficial",

                        CompraDeclarada = p.Dec564,
                        CompraMayor = p.MayorCreditoCompras,
                        CompraAuditada = p.BaseCreditoAjustado,
                        CompraCriterio = obligado && p.MayorCreditoCompras.HasValue ? "MIN(Dec, Mayor)" : "Declarado Oficial",

                        RetDeclarada = p.Dec609,
                        RetMayor = p.MayorRetenciones,
                        RetFisico = p.FisicoRetenciones,
                        RetAuditada = retAud,
                        RetCriterio = obligado && p.MayorRetenciones.HasValue ? "MIN(Dec, Mayor, Físico)" : "MIN(Dec, Físico)",

                        EstadoPeriodo = estado
                    };
                }).ToList();

                if (rptAnalisisAut != null)
                {
                    rptAnalisisAut.DataSource = lista;
                    rptAnalisisAut.DataBind();
                }

                if (ddlPeriodoValidar != null && ddlPeriodoValidar.Items.Count == 0)
                {
                    foreach (var item in lista)
                    {
                        ddlPeriodoValidar.Items.Add(new ListItem(string.Format("{0} ({1})", item.NombrePeriodo, item.EstadoPeriodo), item.NombrePeriodo));
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarError("Error al cargar la Hoja 3 (Análisis Aut.): " + ex.Message);
            }
        }

        private void CargarHojaLevantamiento()
        {
            CargarComprobantes();
            CargarMayores();
        }

        private void CargarHojaResumen()
        {
            CargarResumen();
        }

        private void CargarHojaTablas()
        {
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

                decimal saldoAcumuladoReal = res.Periodos.Count > 0 ? res.Periodos[0].Dec606 : 0m;

                var lista = new List<ArrastreCalculoRealDto>();
                foreach (var p in res.Periodos)
                {
                    decimal retValida = p.FisicoRetenciones > 0 ? p.FisicoRetenciones : p.Dec609;
                    decimal deficitAdq = Math.Max(0, p.Dec601 - p.Dec602 - p.Dec605);
                    saldoAcumuladoReal = Math.Max(0, saldoAcumuladoReal - deficitAdq + retValida - p.Dec613);

                    lista.Add(new ArrastreCalculoRealDto
                    {
                        NombrePeriodo = p.NombrePeriodo,
                        RetDeclaradas = p.Dec609,
                        RetValidadas = retValida,
                        SaldoDeclarado617 = p.Dec617,
                        SaldoAuditado617 = p.SaldoProxRetencionesAjustado,
                        SaldoReal617 = saldoAcumuladoReal,
                        Aplicabilidad = "100% Elegible (PN No Obligada)"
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
                new ArrastreDecRecalculadaFilaDto { Casilla = "605", Descripcion = "Saldo crédito anterior por adquisiciones", ValorOriginal = p.Dec605, ValorRecalculado = p.Dec605, FormulaAplicada = "Arrastre cronológico mes anterior", FuenteOrigen = "Cadena Continua" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "606", Descripcion = "Saldo crédito anterior por retenciones", ValorOriginal = p.Dec606, ValorRecalculado = p.Dec606, FormulaAplicada = "Arrastre cronológico mes anterior", FuenteOrigen = "Cadena Continua" },
                new ArrastreDecRecalculadaFilaDto { Casilla = "609", Descripcion = "Retenciones en la fuente recibidas en el mes", ValorOriginal = p.Dec609, ValorRecalculado = p.FisicoRetenciones > 0 ? p.FisicoRetenciones : p.Dec609, FormulaAplicada = "MIN(Declarado, Mayor, Físico)", FuenteOrigen = p.FisicoRetenciones > 0 ? "Comprobantes SRI" : "Formulario 104" },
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

        protected void chkObligadoContabilidad_CheckedChanged(object sender, EventArgs e)
        {
            ActivarPestana(PestanaActiva);
        }

        protected void btnDepurarPeriodosAjenos_Click(object sender, EventArgs e)
        {
            try
            {
                var repo = new ArrastreIvaRepository();
                int targetId = TargetOrdenId;
                int eliminados = repo.EliminarPeriodosFueraDeRango(targetId, AnioDesde, MesDesde, AnioHasta, MesHasta);
                MostrarExito(string.Format("Se eliminaron {0} período(s) ajenos fuera del rango de la venta ({1}/{2} a {3}/{4}).", 
                    eliminados, MesDesde, AnioDesde, MesHasta, AnioHasta));
                ActualizarEstadoEtapas(targetId, chkObligadoContabilidad != null && chkObligadoContabilidad.Checked);
                CargarCadenaYConciliacion();
            }
            catch (Exception ex)
            {
                MostrarError("Error al depurar períodos ajenos: " + ex.Message);
            }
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
                int usuarioId = ObtenerUsuarioActualId();
                repo.RegistrarValidacionAsesor(TargetOrdenId, anio, mes, justificacion, true, usuarioId);

                lblMensajeValidacion.Text = string.Format("Validación técnica del asesor registrada para el período {0}/{1}. Período marcado como conciliado.", mes, anio);
                lblMensajeValidacion.ForeColor = Color.FromArgb(22, 101, 52);

                txtJustificacionAsesor.Text = "";
                ddlPeriodoValidar.Items.Clear();
                CargarCadenaYConciliacion();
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
                var repo = new ArrastreIvaRepository();
                int targetId = TargetOrdenId;

                var todosPeriodos = repo.ObtenerPeriodos(targetId) ?? new List<ArrastrePeriodoDto>();
                var periodosValidos = todosPeriodos
                    .Where(p => EsPeriodoEnRango(p.Anio, p.Mes))
                    .OrderBy(p => p.Anio)
                    .ThenBy(p => p.Mes)
                    .ToList();

                if (periodosValidos.Count == 0)
                {
                    lblKpiRecuperable.Text = "$0.00";
                    lblKpiElegible.Text = "$0.00";
                    lblKpiMaduracion.Text = "$0.00";
                    lblKpiPresuncion.Text = "SIN PERÍODOS EN RANGO";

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
                        lblAdvertenciaFinal.Text = "No se puede calcular la liquidación final: no se han cargado declaraciones del Formulario 104 para el rango solicitado de la venta.";
                        lblAdvertenciaFinal.CssClass = "aa-badge aa-badge-warn";
                    }
                    return;
                }

                // Re-numerar secuencia de períodos en rango
                for (int i = 0; i < periodosValidos.Count; i++)
                {
                    periodosValidos[i].NumeroPeriodoSecuencia = i + 1;
                }

                var comprobantes = repo.ObtenerComprobantes(targetId);
                var mayores = repo.ObtenerMayores(targetId);
                var concilExistentes = repo.ObtenerConciliaciones(targetId);
                bool obligado = chkObligadoContabilidad != null && chkObligadoContabilidad.Checked;

                decimal saldoInicialAdq = periodosValidos[0].Dec605;
                decimal saldoInicialRet = periodosValidos[0].Dec606;

                var calc = new ArrastreIvaCalculatorService();
                var resultado = calc.ProcesarCadena(periodosValidos, comprobantes, mayores, concilExistentes, saldoInicialAdq, saldoInicialRet, obligado, DateTime.Today);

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
                var repo = new ArrastreIvaRepository();
                var concils = repo.ObtenerConciliaciones(TargetOrdenId);
                if (concils != null && concils.Any(c => c.TieneDiferenciasSinResolver))
                {
                    MostrarError("No se puede avanzar en el flujo: existen períodos con diferencias entre lo declarado y el mayor contable que requieren justificación técnica por el asesor en la Pestaña 4.");
                    return;
                }

                int usuarioId = ObtenerUsuarioActualId();
                int perfilActual = OrdenesDevolucionesGestionService.Perfil(usuarioId);
                if (perfilActual == 0 && Session["tipouser"] != null)
                    int.TryParse(Convert.ToString(Session["tipouser"]), out perfilActual);

                bool esAnalisisOAdmin = OrdenesDevolucionesGestionService.PerfilDelArea(perfilActual, "ANALISIS");

                string estadoOrden = "PREANALISIS";
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var estadoObj = db.Database.SqlQuery<string>(@"
                        SELECT TOP (1) Estado FROM dbo.GTORDENESDEVOLUCIONES WITH (NOLOCK) WHERE VentaId = @ventaId",
                        new SqlParameter("@ventaId", ventaId)).FirstOrDefault();
                    if (!string.IsNullOrEmpty(estadoObj))
                        estadoOrden = estadoObj.Trim().ToUpperInvariant();
                }

                if (esAnalisisOAdmin)
                {
                    if (!OrdenesDevolucionesGestionService.EsGestionada(ventaId))
                    {
                        if (estadoOrden == "PROCESAR")
                            OrdenesDevolucionesGestionService.EnviarProcesarATramite(ventaId, usuarioId);
                        else
                            OrdenesDevolucionesGestionService.Gestionar(ventaId, usuarioId);
                    }
                }

                MostrarExito("Venta enviada correctamente al apartado de Análisis. Para continuar con el proceso, ingrese manualmente a la bandeja de Análisis y realice la validación correspondiente.");

                btnContinuarFlujo.Enabled = false;
                btnContinuarFlujo.Text = "Trámite en Análisis";
                btnContinuarFlujo.CssClass = "aa-btn aa-btn-secondary";
                CargarDatosTramite(ventaId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error en AnalisisArrastre.btnContinuarFlujo_Click: {0}", ex);
                MostrarError("No se pudo avanzar al siguiente paso del flujo: " + ex.Message, false);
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
