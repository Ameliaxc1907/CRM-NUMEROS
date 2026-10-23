using AspxMvc.Clases;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Caching;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Web.UI.HtmlControls;
using System.Web.Script.Serialization;
using Telerik.Web.UI;

namespace AspxMvc
{
    public partial class Principal : System.Web.UI.Page
    {
        private const string UsuariosActivosCacheKey = "Principal.UsuariosActivos";
        private const string ResumenCobranzaCacheKey = "Principal.ResumenCobranza";
        valida v = new valida();
        private readonly CobranzaDataAccess cobranzaDataAccess = new CobranzaDataAccess();
        private string connStr = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        // Datos serializados para los gráficos del dashboard principal.
        // Se consumen desde Principal.aspx con Chart.js para evitar tarjetas numéricas sueltas.
        public string ChartVentasMensualesJson { get; set; } = "{\"labels\":[],\"values\":[]}";
        public string ChartRiesgoPendientesJson { get; set; } = "{\"labels\":[],\"values\":[]}";
        public string ChartCargaOperativaJson { get; set; } = "{\"labels\":[],\"values\":[]}";
        public string ChartServiciosTopJson { get; set; } = "{\"labels\":[],\"values\":[]}";
        public string ChartEmbudoComercialJson { get; set; } = "{\"labels\":[],\"values\":[]}";
        public string ChartResumenOperativoJson { get; set; } = "{\"labels\":[],\"values\":[]}";
        public string ChartTareasMensajesJson { get; set; } = "{\"labels\":[],\"values\":[]}";
        private int ObtenerUserIdSesion()
        {
            return Session["userId"] != null && int.TryParse(Session["userId"].ToString(), out int id) ? id : 0;
        }

        private int ObtenerTipoUsuarioSesion()
        {
            return Session["tipouser"] != null && int.TryParse(Session["tipouser"].ToString(), out int tu) ? tu : 0;
        }

        void cargaOrdenes()        {

        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Page.IsPostBack == false)
            {
                if (Session["userName"] == null)
                    Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                try
                {
                    CargarPanelOperativo();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Error al cargar panel operativo de Principal: {0}", ex);
                    lblTitulo.Text = "PANEL DE INFORMACIÓN";
                }
            }

        }
        void CargarPanelOperativo()
        {
            int tipoUsuario = Session["tipouser"] != null && int.TryParse(Session["tipouser"].ToString(), out int tu) ? tu : 0;
            string modulo = Session["modulo"] == null ? "GENERAL" : Session["modulo"].ToString();
            bool esCobranza = EsPerfilCobranzaActual();
            Panel1.Visible = true;
            lblTitulo.Text = "PANEL DE INFORMACIÓN - " + modulo;
            ConfigurarDashboardPorPerfil(tipoUsuario);

            if (esCobranza)
            {
                CargarResumenInicialCobranza();
            }
            else
            {
                CargaGrid();
                CargarVentasPendientesPorPerfil(tipoUsuario);
            }
            if (!esCobranza)
                CargarDashboard();
            CargarIndicadoresComerciales();
            CargarIndicadoresOperativos();
            CargarPendientesPrioritarios();
            CargarGraficosDashboard();
        }
        void CargarResumenInicialCobranza()
        {
            ResumenCobranzaDashboard resumen = ObtenerResumenCobranzaDashboard();
            lblValor1.Text = resumen.ProcesosActivos.ToString();
            lblValor2.Text = resumen.ServiciosPorCobrar.ToString();
        }
        void ConfigurarDashboardPorPerfil(int tipoUsuario)
        {
            lblTipo1.Text = "FLUJO";
            LinkButton1.Text = "BANDEJA DE TRABAJO";
            lblTipo2.Text = "VENTAS";
            LinkButton2.Text = "PENDIENTES VENTAS";
            lblTipo3.Text = "TAREAS";
            LinkButton3.Text = "TAREAS / CALENDARIO";

            SetControlText("lblResumen1Titulo", "Vendido este mes");
            SetControlText("lblResumen1Ayuda", "Total de ventas registradas");
            SetControlText("lblResumen2Titulo", "Clientes nuevos");
            SetControlText("lblResumen2Ayuda", "Ingresados en el mes actual");
            SetControlText("lblResumen3Titulo", "Por cerrarse");
            SetControlText("lblResumen3Ayuda", "Ventas pendientes de aprobación");
            SetControlText("lblPendientesTitulo", "Pendientes prioritarios");
            SetControlText("lblPendientesSubtitulo", "Trabajo que requiere atención inmediata, ordenado por vencimiento y criticidad.");
            SetControlText("lblRiesgoTitulo", "Riesgo de atención");
            SetControlText("lblRiesgoSubtitulo", "Qué parte del trabajo está vencida, vence hoy o sigue dentro del plazo.");
            SetControlText("lblVentasAnioTitulo", "Ventas del año");
            SetControlText("lblVentasAnioSubtitulo", "Comparativo mensual para identificar avance, caídas y meses fuertes.");
            SetControlText("lblCargaOperativaTitulo", "Carga operativa");
            SetControlText("lblCargaOperativaSubtitulo", "Distribución actual entre flujo, ventas, tareas y riesgos.");
            SetControlText("lblServiciosTopTitulo", "Servicios con más movimiento");
            SetControlText("lblServiciosTopSubtitulo", "Top de servicios vendidos en los últimos 6 meses.");
            SetControlText("lblEmbudoTitulo", "Embudo comercial");
            SetControlText("lblEmbudoSubtitulo", "Estado de oportunidades desde cotización hasta cierre.");
            SetControlVisible("quickActionBar", EsPerfilComercial(tipoUsuario) || EsPerfilGlobal(tipoUsuario));

            if (tipoUsuario == 14)
            {
                lblTipo1.Text = "COBRANZA";
                LinkButton1.Text = "SERVICIOS POR COBRAR";
                lblTipo2.Text = "COBROS";
                LinkButton2.Text = "PENDIENTES DE COBRO";
                lblTipo3.Text = "PROMESAS";
                LinkButton3.Text = "PROMESAS / TAREAS";

                SetControlText("lblResumen1Titulo", "Total a cobrar hoy");
                SetControlText("lblResumen1Ayuda", "Monto con fecha límite de cobro para hoy");
                SetControlText("lblResumen2Titulo", "Facturas vencidas");
                SetControlText("lblResumen2Ayuda", "Servicios procesados fuera de plazo");
                SetControlText("lblResumen3Titulo", "Promesas hoy / semana");
                SetControlText("lblResumen3Ayuda", "Compromisos de pago que requieren llamada");

                SetControlText("lblPendientesTitulo", "A quién llamar primero");
                SetControlText("lblPendientesSubtitulo", "Prioridad por facturas vencidas, cobro de hoy, promesas incumplidas y monto pendiente.");
                SetControlText("lblRiesgoTitulo", "Riesgo de cobranza");
                SetControlText("lblRiesgoSubtitulo", "Total a cobrar hoy, facturas vencidas y promesas críticas.");
                SetControlText("lblCargaOperativaTitulo", "Mapa de cobro");
                SetControlText("lblCargaOperativaSubtitulo", "Distribución de cartera entre cobro de hoy, vencidos, promesas e incumplimientos.");
                SetControlText("lblTareasMensajesTitulo", "Promesas de pago");
                SetControlText("lblTareasMensajesSubtitulo", "Compromisos de pago para hoy, semana e incumplidos.");
                SetControlText("lblEmbudoTitulo", "Estado de cobranza");
                SetControlText("lblEmbudoSubtitulo", "Servicios por cobrar, facturas vencidas, promesas y pagos registrados.");
                SetControlText("lblResumenOperativoTitulo", "Prioridad de llamadas");
                SetControlText("lblResumenOperativoSubtitulo", "Radar de presión operativa para decidir a quién llamar primero.");
                SetControlText("lblVentasAnioTitulo", "Cobros del año");
                SetControlText("lblVentasAnioSubtitulo", "Valores recaudados por mes.");
                SetControlText("lblServiciosTopTitulo", "Clientes a llamar primero");
                SetControlText("lblServiciosTopSubtitulo", "Top por monto pendiente y vencimiento cercano.");
                SetControlText("lblMapaPendientesTitulo", "Facturas vencidas vs promesas");
                SetControlText("lblMapaPendientesSubtitulo", "Comparativo de alertas para enfocar la gestión diaria.");
                SetControlVisible("quickActionBar", false);
                return;
            }

            if (tipoUsuario == 4 || tipoUsuario == 10)
            {
                lblTipo1.Text = "ANÁLISIS";
                LinkButton1.Text = "TRABAJO ASIGNADO";
                lblTipo2.Text = "VENTAS";
                LinkButton2.Text = "NOVEDADES";
                SetControlText("lblResumen1Titulo", "Procesos activos");
                SetControlText("lblResumen1Ayuda", "Servicios aprobados asignados");
                SetControlText("lblResumen2Titulo", "Vencidos");
                SetControlText("lblResumen2Ayuda", "Procesos fuera de fecha");
                SetControlText("lblResumen3Titulo", "Alertas");
                SetControlText("lblResumen3Ayuda", "Flujo y mensajes pendientes");
                SetControlText("lblVentasAnioTitulo", "Valor analizado");
                SetControlText("lblVentasAnioSubtitulo", "Valor de servicios asignados por mes.");
                SetControlText("lblEmbudoTitulo", "Flujo de análisis");
                SetControlText("lblEmbudoSubtitulo", "Asignados, en proceso, con novedad y finalizados.");
                SetControlVisible("quickActionBar", false);
                return;
            }

            if (tipoUsuario == 7)
            {
                lblTipo1.Text = "OPERACIÓN";
                LinkButton1.Text = "PROCESOS ACTIVOS";
                lblTipo2.Text = "VENTAS";
                LinkButton2.Text = "PENDIENTES";
                SetControlText("lblResumen1Titulo", "Servicios del mes");
                SetControlText("lblResumen1Ayuda", "Servicios registrados");
                SetControlText("lblResumen2Titulo", "Clientes nuevos");
                SetControlText("lblResumen2Ayuda", "Ingresados en el mes actual");
                SetControlText("lblResumen3Titulo", "Pendientes");
                SetControlText("lblResumen3Ayuda", "Ventas y procesos por gestionar");
                SetControlText("lblVentasAnioTitulo", "Actividad del año");
                SetControlText("lblVentasAnioSubtitulo", "Valor mensual de servicios registrados.");
                SetControlText("lblEmbudoTitulo", "Estado operativo");
                SetControlText("lblEmbudoSubtitulo", "Pendientes, aprobados, en proceso y finalizados.");
                return;
            }

            if (tipoUsuario == 6 || tipoUsuario == 16)
            {
                lblTipo1.Text = "CONTABILIDAD";
                LinkButton1.Text = "PROCESOS CONTABLES";
                lblTipo2.Text = "COBROS";
                LinkButton2.Text = "PAGOS CREADOS";
                SetControlText("lblResumen1Titulo", "Cobrado este mes");
                SetControlText("lblResumen1Ayuda", "Pagos registrados");
                SetControlText("lblResumen2Titulo", "Pagos creados");
                SetControlText("lblResumen2Ayuda", "Movimientos en gestión");
                SetControlText("lblResumen3Titulo", "Procesos abiertos");
                SetControlText("lblResumen3Ayuda", "Servicios no finalizados");
                SetControlText("lblVentasAnioTitulo", "Cobros del año");
                SetControlText("lblVentasAnioSubtitulo", "Valores recaudados por mes.");
                SetControlVisible("quickActionBar", false);
                return;
            }

            if (tipoUsuario == 13)
            {
                lblTipo1.Text = "GERENCIA";
                LinkButton1.Text = "PROCESOS ACTIVOS";
                lblTipo2.Text = "VENTAS";
                LinkButton2.Text = "VENTAS PENDIENTES";
                SetControlText("lblPendientesSubtitulo", "Pendientes globales de ventas, flujo, tareas y alertas.");
                return;
            }

            if (tipoUsuario == 15)
            {
                lblTipo1.Text = "LEGAL";
                LinkButton1.Text = "CASOS ASIGNADOS";
                lblTipo2.Text = "FLUJO";
                LinkButton2.Text = "PENDIENTES";
                SetControlText("lblResumen1Titulo", "Casos activos");
                SetControlText("lblResumen1Ayuda", "Servicios asignados o en flujo legal");
                SetControlText("lblResumen2Titulo", "Alertas");
                SetControlText("lblResumen2Ayuda", "Mensajes y flujo pendientes");
                SetControlText("lblResumen3Titulo", "Vencidos");
                SetControlText("lblResumen3Ayuda", "Procesos fuera de fecha");
                SetControlText("lblVentasAnioTitulo", "Valor de casos");
                SetControlText("lblEmbudoTitulo", "Estado legal");
                SetControlVisible("quickActionBar", false);
            }
        }
        Control BuscarControl(Control root, string id)
        {
            if (root == null)
                return null;
            if (root.ID == id)
                return root;
            foreach (Control child in root.Controls)
            {
                Control found = BuscarControl(child, id);
                if (found != null)
                    return found;
            }
            return null;
        }
        void SetControlText(string id, string texto)
        {
            Control control = BuscarControl(Panel1, id);
            ITextControl textControl = control as ITextControl;
            if (textControl != null)
            {
                textControl.Text = texto;
                return;
            }
            HtmlContainerControl htmlControl = control as HtmlContainerControl;
            if (htmlControl != null)
                htmlControl.InnerText = texto;
        }
        void SetControlVisible(string id, bool visible)
        {
            Control control = BuscarControl(Panel1, id);
            if (control != null)
                control.Visible = visible;
        }
        bool EsPerfilComercial(int tipoUsuario)
        {
            return tipoUsuario == 2 || tipoUsuario == 3;
        }
        bool EsPerfilGlobal(int tipoUsuario)
        {
            return tipoUsuario == 1 || tipoUsuario == 7 || tipoUsuario == 13;
        }
        string condicionVendedorUsuario(string aliasClientes, string aliasServicio, int idUser)
        {
            return " AND (" + aliasClientes + ".idVendedor = " + idUser +
                " OR " + aliasClientes + ".idVendedor IN (SELECT sec FROM VENDEDOR WHERE idUsuario = " + idUser + ")" +
                " OR " + aliasServicio + ".idUser = " + idUser +
                " OR " + aliasServicio + ".idVendedor1 = " + idUser +
                " OR " + aliasServicio + ".idVendedor1 IN (SELECT sec FROM VENDEDOR WHERE idUsuario = " + idUser + "))";
        }
        string selectVendedorNormalizado()
        {
            return "COALESCE(VENDEDOR.nombre, UsuarioVendedor.usu_nombre, '') AS VENDEDOR";
        }
        string joinVendedorNormalizado()
        {
            return " LEFT OUTER JOIN VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec OR GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.idUsuario" +
                " LEFT OUTER JOIN Usuario UsuarioVendedor ON GTCLIENTESSERVICIOS.idVendedor1 = UsuarioVendedor.usu_secuencial ";
        }
        void CargarVentasPendientesPorPerfil(int tipoUsuario)
        {
            if (EsPerfilComercial(tipoUsuario) || EsPerfilGlobal(tipoUsuario))
            {
                cargarVentas();
                RadGrid1.MasterTableView.GetColumn("ColAprobar").Visible = false;
                RadGrid1.MasterTableView.GetColumn("ColRechazar").Visible = false;
                return;
            }
            if (tipoUsuario == 14 || tipoUsuario == 6 || tipoUsuario == 16)
            {
                cargarVentasCobranza();
                RadGrid1.MasterTableView.GetColumn("ColAprobar").Visible = false;
                RadGrid1.MasterTableView.GetColumn("ColRechazar").Visible = false;
                return;
            }
            if (tipoUsuario == 4 || tipoUsuario == 10 || tipoUsuario == 15)
            {
                cargarVentas();
                RadGrid1.MasterTableView.GetColumn("ColAprobar").Visible = false;
                RadGrid1.MasterTableView.GetColumn("ColRechazar").Visible = false;
                return;
            }
            lblValor2.Text = "0";
        }
        void CargaGrid()
        {
            int idUser = ObtenerUserIdSesion();
            int tipoUsuario = ObtenerTipoUsuarioSesion();
            string cond = "";
            if (EsPerfilComercial(tipoUsuario))
            {
                cond = condicionVendedorUsuario("CLIENTES", "GTCLIENTESSERVICIOS", idUser);
            }
            if (tipoUsuario == 5 || tipoUsuario == 8)
            {
                cond = " and CLIENTES.idEjecutivoCuenta = " + idUser;
            }
            if (tipoUsuario == 4 || tipoUsuario == 10)
            {
                cond = " and (CLIENTES.idEjecutivoCuenta = " + idUser + " or GTCLIENTESSERVICIOS.asignacionUsuario = " + idUser + " or GTCLIENTESSERVICIOS.asignacionNovedades = " + idUser + ")";
            }
            if (tipoUsuario == 14 || tipoUsuario == 6 || tipoUsuario == 16)
            {
                cond = " and GTCLIENTESSERVICIOS.ESTADO = 'PROCESADO'";
            }
            if (tipoUsuario == 15)
            {
                cond = " and (GTCLIENTESSERVICIOS.asignacionUsuario = " + idUser + " or EXISTS (SELECT 1 FROM GTFLUJOESTADO WHERE GTFLUJOESTADO.idServicioFlujo = GTCLIENTESSERVICIOS.sec AND GTFLUJOESTADO.idReceptor = " + idUser + "))";
            }
            if (cond == "" && !EsPerfilGlobal(tipoUsuario))
            {
                lblValor1.Text = "0";
                return;
            }
            DataTable dt = new DataTable();
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            dt = sql.EjecutarConsulta("SET ARITHABORT ON; SELECT  proceso as PROCESO," + selectVendedorNormalizado() + ",CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.codCliente as IDCLIENTE, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,GTCLIENTESSERVICIOS.IdCliente as Id,estadoProceso,observacionAnalisis,fechaObsAnalisis,asignacionUsuario,asignacionNovedades,GTCLIENTESSERVICIOS.anio,GTCLIENTESSERVICIOS.mes,GTCLIENTESSERVICIOS.anioHasta,GTCLIENTESSERVICIOS.mesHasta,"
                   + " ISNULL((SELECT TOP(1) MENSAJEEMISOR FROM GTFLUJOESTADO WHERE IDSERVICIOFLUJO = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC),'') AS MENSAJE,ISNULL((SELECT TOP(1) MENSAJERECEPTOR FROM GTFLUJOESTADO WHERE IDSERVICIOFLUJO = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC),'') AS MENSAJERECEPTOR,(select usu_nombre from usuario where usu_secuencial = CLIENTES.idEjecutivoCuenta) AS ejecutivoCuenta,(select TOP(1) CONVERT(varchar(10),fechaEmisor,103) + ' ' + CONVERT(varchar(8),fechaEmisor,108) as "
                   + " fechaEmisor from gtFlujoEstado where idServicioFlujo = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC) as fechaMensajeEnvio,(select TOP(1) CONVERT(varchar(10),fechaReceptor,103) + ' ' + CONVERT(varchar(8),fechaReceptor,108) as fechaReceptor from gtFlujoEstado where idServicioFlujo = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC) as fechaMensajeReceptor, fechaAnalisis,CLIENTES.idEjecutivoCuenta FROM     GTCLIENTESSERVICIOS INNER JOIN"
                   + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                   + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente "
                   + joinVendedorNormalizado()
                   + " where estadoAprobado = 'APROBADO' AND estadoProceso <> 1 " + cond + " order by fechaVenta desc", null).Tables[0];// WHERE idCliente = " + lblIdCliente.Text + "", null).Tables[0];
            RadGrid2.DataSource = dt;
            lblValor1.Text = dt.Rows.Count.ToString();
            try
            {
                RadGrid2.DataBind();
            }
            catch
            {

            }

            for (int i = 0; i < RadGrid2.Items.Count; i++)
            {
                string COD = RadGrid2.Items[i]["COD"].Text;
                string idAsignacion = RadGrid2.Items[i]["asignacionUsuario"].Text;
                string idNovedades = RadGrid2.Items[i]["asignacionNovedades"].Text;
                string estadoProceso = RadGrid2.Items[i]["estadoProceso"].Text;
                string fechaObsAnalisisTexto = RadGrid2.Items[i]["fechaObsAnalisis"].Text;

                DropDownList ddlAsignacion = (DropDownList)RadGrid2.Items[i].FindControl("ddlAsignacion");
                DropDownList ddlNovedades = (DropDownList)RadGrid2.Items[i].FindControl("ddlNovedades");
                DropDownList ddlEstadoProc = (DropDownList)RadGrid2.Items[i].FindControl("ddlEstadoProc");
                RadDatePicker txtFechaObs = (RadDatePicker)RadGrid2.Items[i].FindControl("txtFechaObs");
                RadDatePicker fechaAnalisis = (RadDatePicker)RadGrid2.Items[i].FindControl("txtFechaAnalisis");
                try
                {
                    fechaAnalisis.SelectedDate = dt.Rows[i]["fechaAnalisis"] == DBNull.Value
                        ? (DateTime?)null
                        : Convert.ToDateTime(dt.Rows[i]["fechaAnalisis"]);
                }
                catch
                {
                    fechaAnalisis.SelectedDate = null;
                }
                Label lblAnioDesde = (Label)RadGrid2.Items[i].FindControl("lblAnioDesde");
                Label lblAnio = (Label)RadGrid2.Items[i].FindControl("lblAnio");
                Label lblMes = (Label)RadGrid2.Items[i].FindControl("lblMes");
                Label lblAnioHasta = (Label)RadGrid2.Items[i].FindControl("lblAnioHasta");
                Label lblAnio2 = (Label)RadGrid2.Items[i].FindControl("lblAnio2");
                Label lblMes2 = (Label)RadGrid2.Items[i].FindControl("lblMes2");
                if (lblAnio.Text != "" && lblAnio.Text != "0")
                {
                    lblAnio.Visible = true;
                    if (lblMes.Text != "" && lblMes.Text != "0")
                    {
                        lblMes.Text = "/" + sql.DevuelveMes(v.validaNumInt(lblMes.Text));
                        lblMes.Visible = true;
                    }
                }
                if (lblAnio2.Text != "" && lblAnio2.Text != "0")
                {
                    lblAnioDesde.Visible = true;
                    lblAnioHasta.Visible = true;
                    lblAnio2.Visible = true;
                    if (lblMes2.Text != "" && lblMes2.Text != "0")
                    {
                        lblMes2.Text = "/" + sql.DevuelveMes(v.validaNumInt(lblMes2.Text));
                        lblMes2.Visible = true;
                    }
                }

                ddlAsignacion.Items.Insert(0, "Seleccione");
                try
                {
                    ddlAsignacion.SelectedValue = idAsignacion;
                }
                catch
                {

                }
                if (Session["tipouser"].ToString() == "4")
                {
                    ddlAsignacion.Visible = true;
                }
                else
                {
                    ddlAsignacion.Visible = false;
                }
                ddlNovedades.Items.Insert(0, "Seleccione");
                try
                {
                    ddlNovedades.SelectedValue = idNovedades;
                }
                catch
                {

                }
                try
                {
                    ddlEstadoProc.SelectedValue = "2";
                    ddlEstadoProc.SelectedValue = estadoProceso;
                }
                catch
                {

                }

                try
                {
                    txtFechaObs.SelectedDate = Convert.ToDateTime(fechaObsAnalisisTexto);
                }
                catch
                {

                }
            }
        }
        protected void txtFechaAnalisis_SelectedDateChanged(object sender, Telerik.Web.UI.Calendar.SelectedDateChangedEventArgs e)
        {
            RadDatePicker obj = (RadDatePicker)sender;
            int id = v.validaNumInt(obj.ToolTip);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var d = new Datos.GTCLIENTESSERVICIOS();
                d = db.GTCLIENTESSERVICIOS.Single(a => a.sec == id);
                d.fechaAnalisis = obj.SelectedDate;
                db.SaveChanges();
            }
        }

        //protected void RadGrid2_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        //{
        //    Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        //    GridDataItem item = e.Item as GridDataItem;
        //    int cod = v.validaNumInt(item["COD"].Text);
        //    int sec = v.validaNumInt(item["sec"].Text);
        //    if (e.CommandName == "Editar")
        //    {
        //        string txtMotivoNegado = (item.FindControl("txtMotivoNegado") as TextBox).Text;
        //        DropDownList ddlEstadoServicio = (DropDownList)item.FindControl("ddlEstadoServicio");
        //        Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
        //        p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == sec);
        //        p.estadoAprobado = ddlEstadoServicio.SelectedValue;
        //        p.observacionCoordinador = txtMotivoNegado;
        //        db.SaveChanges();
        //        Clases.sqlMetodos sql = new Clases.sqlMetodos();
        //        CheckBox chk = (CheckBox)item.FindControl("chkAtendido");
        //        sql.EjecutarComando("update gtFlujoEstado set atendido = '" + chk.Checked + "' where sec = " + cod, null);
        //    }
        //    //if (e.CommandName == "MensajeReceptor")
        //    //{
        //    //    lblIdMensaje.Text = item["COD"].Text;
        //    //    int idEmisor = v.validaNumInt(item["idEmisor"].Text);
        //    //    string obs = item["MensajeReceptor"].Text;
        //    //    string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
        //    //    ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);

        //    //}
        //    //CargaGrid(v.validaNumInt(DropDownList1.SelectedValue));
        //}

        protected void LinkButton1_Click(object sender, EventArgs e)
        {
            if (EsPerfilCobranzaActual())
            {
                Response.Redirect("~/GestionTributaria/Cobranza/GestionCartera.aspx");
                return;
            }

            CargaGrid();
            string script = "function f(){$find(\"" + RadWindow4.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            sqlMetodos sql = new sqlMetodos();
            if (e.CommandName == "Eliminar" || e.CommandName == "Aprobar")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "aprobacionSoloAnalisis",
                    "alert('Las ventas se aprueban o rechazan desde An\\u00e1lisis > Flujo, en la columna APROBACI\\u00d3N.');", true);
                return;
            }
            if (e.CommandName == "MensajeEmisor")
            {
                lblIndexGrid.Text = e.Item.ItemIndex.ToString();
                string script = "function f(){$find(\"" + RadWindow2.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            }
            if (e.CommandName == "Historico")
            {
                // 1. Obtener el ID del servicio (desde el CommandArgument o DataKey)
                string idServicio = e.CommandArgument.ToString();

                // 2. Cargar los mensajes (Aquí tu lógica de BD)
                CargarHistorialMensajes(cod, "VENTAS");
                lblTipo.Text = "VENTAS";

                string script = "function f(){$find(\"" + windowHistorico.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                // 3. Mostrar el popup desde el servidor
            }
        }
        private void CargarHistorialMensajes(int idServicio, string tipo)
        {
            // Ejemplo rápido con SQL (adapta a tu conexión)
            int idUser = ObtenerUserIdSesion();
            string cond = " and DestinatarioID = "+ idUser.ToString() +"";
            string consulta = "SELECT MensajeID, (select usu_nombre from usuario where usu_secuencial = RemitenteID) as remitente, (select usu_nombre from usuario where usu_secuencial = DestinatarioID) as Destinatario, Mensaje, FechaEnvio, Leido, MensajePadreID, origen, estado, idServicio FROM Mensajes WHERE idServicio = " + idServicio + " and origen = '" + tipo + "' "+ cond +" order by mensajeId desc";
            DataTable dt;
            sqlMetodos sql = new sqlMetodos();
            dt = sql.EjecutarConsulta(consulta, null).Tables[0];
            gridHistorico.DataSource = dt;
            gridHistorico.DataBind();
        }
        protected void LinkButton2_Click(object sender, EventArgs e)
        {
            if (EsPerfilCobranzaActual())
            {
                Response.Redirect("~/GestionTributaria/Cobranza/EstadoCuenta.aspx");
                return;
            }

            int tipoUsuario = ObtenerTipoUsuarioSesion();
            CargarVentasPendientesPorPerfil(tipoUsuario);

            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        void cargarVentas()
        {
            DataTable dt = new DataTable();
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string cond = condicionProcesoUsuario();
            dt = sql.EjecutarConsulta("SELECT  proceso as PROCESO," + selectVendedorNormalizado() + ",IDVENDEDOR1,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
                + " ,GTCLIENTESSERVICIOS.anio + '  ' + isnull(GTCLIENTESSERVICIOS.mes,'') + '  ' + isnull(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + isnull(GTCLIENTESSERVICIOS.mesHasta,'') as tiempo,(select DESCRIPCION from GTCONDICIONES WHERE idCondicion = condicionesPago) as condicion, anticipo," +
                " COALESCE(CAST(CASE WHEN condicionesPago = 2 THEN total * 0.5 END AS DECIMAL(18,2)), 0) as minimo, total  FROM     GTCLIENTESSERVICIOS left outer JOIN"
                + " GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad left outer JOIN "
                + " GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio left outer JOIN "
                + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio left outer JOIN "
                + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente "
                + joinVendedorNormalizado()
                + " WHERE GTCLIENTESSERVICIOS.ESTADO = 'COORDINADORC' AND estadoAprobado IN ('PENDIENTE','Pendiente Aprobación') " + cond + " order by GTCLIENTESSERVICIOS.sec DESC", null).Tables[0];
            RadGrid1.DataSource = dt;
            RadGrid1.DataBind();
            lblValor2.Text = dt.Rows.Count.ToString();
        }
        void cargarVentasCobranza()
        {
            DataTable dt = new DataTable();
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            dt = sql.EjecutarConsulta("SELECT  proceso as PROCESO," + selectVendedorNormalizado() + ",IDVENDEDOR1,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
                + " ,GTCLIENTESSERVICIOS.anio + '  ' + isnull(GTCLIENTESSERVICIOS.mes,'') + '  ' + isnull(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + isnull(GTCLIENTESSERVICIOS.mesHasta,'') as tiempo,(select DESCRIPCION from GTCONDICIONES WHERE idCondicion = condicionesPago) as condicion, anticipo," +
                " COALESCE(CAST(CASE WHEN condicionesPago = 2 THEN total * 0.5 END AS DECIMAL(18,2)), 0) as minimo, total  FROM     GTCLIENTESSERVICIOS left outer JOIN"
                + " GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad left outer JOIN "
                + " GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio left outer JOIN "
                + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio left outer JOIN "
                + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente "
                + joinVendedorNormalizado()
                + " WHERE GTCLIENTESSERVICIOS.ESTADO = 'PROCESADO' AND estadoAprobado IN ('PENDIENTE','Pendiente Aprobación') order by GTCLIENTESSERVICIOS.sec DESC", null).Tables[0];
            RadGrid1.DataSource = dt;
            RadGrid1.DataBind();
            lblValor2.Text = dt.Rows.Count.ToString();
        }
        protected void Button1_Click(object sender, EventArgs e)
        {

            Boolean graba = false;
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            //int sec = v.validaNumInt(lblIdMensaje.Text);
            int index = v.validaNumInt(lblIndexGrid.Text);
            int cod = v.validaNumInt(RadGrid2.Items[index]["COD"].Text);
            //int idReceptor = v.validaNumInt(RadGrid2.Items[index]["idReceptor"].Text);
            if (txtEnvio.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Ingrese una observación o mensaje');", true);
                return;
            }

            DateTime fecha = DateTime.Today;
            int idUser = ObtenerUserIdSesion();


            for (int i = 0; i < chkAreasDestino.Items.Count - 1; i++)
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                if (chkAreasDestino.Items[i].Selected == true)
                    sql.mensaje(cod, txtEnvio.Text.Trim(), idUser, v.validaNumInt(chkAreasDestino.Items[i].Value), "PENDIENTE", "VENTAS");
            }

        }
        protected void ddlEstadoProc_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlcasillaGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int cod = v.validaNumInt(RadGrid1.Items[idIndex]["COD"].Text);
            int idEstadoProc = v.validaNumInt((RadGrid1.Items[idIndex].FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
            Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.estadoProceso = idEstadoProc;
                db.SaveChanges();
            }
        }
        protected void ddlNovedades_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlcasillaGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int cod = v.validaNumInt(RadGrid1.Items[idIndex]["COD"].Text);
            DropDownList ddlNovedades = (DropDownList)RadGrid1.Items[idIndex].FindControl("ddlNovedades");
            Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.asignacionNovedades = v.validaNumInt(ddlNovedades.SelectedValue);
                db.SaveChanges();
            }
        }
        protected void ddlAsignacion_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlcasillaGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int cod = v.validaNumInt(RadGrid2.Items[idIndex]["COD"].Text);
            DropDownList ddlAsignacion = (DropDownList)RadGrid2.Items[idIndex].FindControl("ddlAsignacion");
            Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.asignacionUsuario = v.validaNumInt(ddlAsignacion.SelectedValue);
                db.SaveChanges();
            }
        }
        protected void RadGrid1_PageIndexChanged(object sender, GridPageChangedEventArgs e)
        {
            CargaGrid();
        }
        protected void RadGrid1_PageSizeChanged(object sender, GridPageSizeChangedEventArgs e)
        {
            CargaGrid();
        }
        protected void RadGrid1_SortCommand(object sender, GridSortCommandEventArgs e)
        {
            CargaGrid();
        }
        protected void RadGrid2_ItemCommand(object sender, GridCommandEventArgs e)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            if (e.CommandName == "Ingresar")
            {
                
                int idEjecutivoCuenta = v.validaNumInt(item["idEjecutivoCuenta"].Text);
                Session["idCliente"] = item["Id"].Text;
                lblIndexGrid.Text = e.Item.ItemIndex.ToString();
                int idEstadoProc = v.validaNumInt((item.FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
                if (idEstadoProc == 2 || idEstadoProc == 6)
                {
                    Session["IdServicio"] = cod;
                    Session["Cliente"] = item["CLIENTE"].Text;
                    string idCli = Session["idCliente"].ToString();

                    int idServParam = v.validaNumInt(db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod).idServicio.ToString());
                    if (idServParam == 58)
                    {
                        Response.Redirect("../GestionTributaria/Renta1.aspx?idCli=" + idCli + "&idServicio=" + cod + "");
                    }
                    else
                    {
                        Response.Redirect("../GestionTributaria/Inicio.aspx?idCli=" + idCli + "&idServicio=" + cod + "");
                    }

                }
                else
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('El estado del proceso no tiene autorización para continuar con el proceso');", true);

                }
            }
            if (e.CommandName == "Editar")
            {
               
                int idEjecutivoCuenta = v.validaNumInt(item["idEjecutivoCuenta"].Text);
                Session["idCliente"] = item["Id"].Text;
                lblIndexGrid.Text = e.Item.ItemIndex.ToString();
                int idEstadoProc = v.validaNumInt((item.FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
                DropDownList ddlAsignacion = (DropDownList)item.FindControl("ddlAsignacion");
                DropDownList ddlNovedades = (DropDownList)item.FindControl("ddlNovedades");
                Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.estadoProceso = idEstadoProc;
                p.asignacionUsuario = v.validaNumInt(ddlAsignacion.SelectedValue);
                p.asignacionNovedades = v.validaNumInt(ddlNovedades.SelectedValue);
                db.SaveChanges();
            }
            if (e.CommandName == "MensajeEmisor")
            {
              
                int idEjecutivoCuenta = v.validaNumInt(item["idEjecutivoCuenta"].Text);
                Session["idCliente"] = item["Id"].Text;
                lblIndexGrid.Text = e.Item.ItemIndex.ToString();
                int idEstadoProc = v.validaNumInt((item.FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
                DropDownList ddlAsignacion = (DropDownList)item.FindControl("ddlAsignacion");
                DropDownList ddlNovedades = (DropDownList)item.FindControl("ddlNovedades");
                string obs = (item.FindControl("txtObsAnalisis") as LinkButton).Text;
                //if (obs.Trim() == "")
                //{
                //    ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Ingrese una observación o mensaje');", true);
                //    return;
                //}


                string script = "function f(){$find(\"" + RadWindow2.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);

                //grabaFlujoEstado(cod, idEstadoProc, obs, v.validaNumInt(ddlAsignacion.SelectedValue), idServicio);
                //grabaFlujoEstado(cod, idEstadoProc, obs, idEjecutivoCuenta, idServicio);
            }

            if (e.CommandName == "Claves")
            {
               
                int idEjecutivoCuenta = v.validaNumInt(item["idEjecutivoCuenta"].Text);
                Session["idCliente"] = item["Id"].Text;
                lblIndexGrid.Text = e.Item.ItemIndex.ToString();
                string consulta = "select sec, Institucion, NombreUsuario,Password from clientePassword where idCliente = " + Session["idCliente"] + "";
                try
                {
                    rdgClaves.DataSource = sql.EjecutarConsulta(consulta, null).Tables[0];
                    rdgClaves.DataBind();
                }
                catch
                {

                }

                string script = "function f(){$find(\"" + RadWindow3.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            }
            if (e.CommandName == "tramite")
            {

            }
            if (e.CommandName == "Historico")
            {
                // 1. Obtener el ID del servicio (desde el CommandArgument o DataKey)
                string idServicio = e.CommandArgument.ToString();

                // 2. Cargar los mensajes (Aquí tu lógica de BD)
                CargarHistorialMensajes(cod, "FLUJO");

                // 3. Mostrar el popup desde el servidor
                string script = "function f(){$find(\"" + windowHistorico.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                lblTipo.Text = "FLUJO";

            }
        }
        protected void rptTodoList_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType == ListItemType.Item || e.Item.ItemType == ListItemType.AlternatingItem)
            {
                RadComboBox ddl = (RadComboBox)e.Item.FindControl("ddlTodoUser");
                LlenarComboUsuarios(ddl);
                var tarea = (Tarea)e.Item.DataItem;
                if (tarea != null && ddl.Items.FindItemByValue(tarea.usu_asignado_id.ToString()) != null)
                    ddl.SelectedValue = tarea.usu_asignado_id.ToString();
                DropDownList prioridad = (DropDownList)e.Item.FindControl("ddlTodoPrioridad");
                if (tarea != null && prioridad != null && prioridad.Items.FindByValue(tarea.prioridad) != null)
                    prioridad.SelectedValue = tarea.prioridad;
            }
        }
        private void LlenarComboUsuarios(RadComboBox ddl)
        {
            if (ddl == null) return;
            ddl.DataSource = ObtenerUsuariosActivos();
            ddl.DataTextField = "usu_nombre";
            ddl.DataValueField = "usu_secuencial";
            ddl.DataBind();
            ddl.Items.Insert(0, new RadComboBoxItem("Seleccionar...", "0"));
        }
        private void LlenarComboUsuariosTodos(RadComboBox ddl)
        {
            LlenarComboUsuarios(ddl);
            if (ddl != null && ddl.Items.Count > 0)
                ddl.Items[0].Text = "Todos los usuarios";
        }
        protected void chkTask_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox chk = (CheckBox)sender;
            int id = int.Parse(chk.ToolTip);
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                SqlCommand cmd = new SqlCommand("UPDATE Tarea SET tar_estado = @est WHERE tar_secuencial = @id", conn);
                cmd.Parameters.AddWithValue("@est", chk.Checked ? "Completada" : "Pendiente");
                cmd.Parameters.AddWithValue("@id", id);
                conn.Open(); cmd.ExecuteNonQuery();
            }
            InvalidarCacheTareas();
            CargarDashboard();
            CargarIndicadoresOperativos();
        }
        private void CargarDashboard()
        {
            var listaTareas = ObtenerTareasDesdeDB();

            rptTodoList.DataSource = listaTareas.Where(x => x.tar_estado != "Eliminado").OrderBy(x => x.tar_fin);
            rptTodoList.DataBind();
            LlenarComboUsuarios(ddlNuevaTareaUsuario);
            LlenarComboUsuariosTodos(ddlAnuncioUsuario);
            dtpNuevaTareaInicio.SelectedDate = DateTime.Now;
            dtpNuevaTareaFin.SelectedDate = DateTime.Now.AddDays(1);
            int pendientes = listaTareas.Count(a => a.tar_estado != "Completada" && a.tar_estado != "Eliminado");
            int vencidas = listaTareas.Count(a => a.tar_estado != "Completada" && a.tar_fin < DateTime.Today);
            int hoy = listaTareas.Count(a => a.tar_estado != "Completada" && a.tar_inicio.Date <= DateTime.Today && a.tar_fin.Date >= DateTime.Today);
            lblValor3.Text = pendientes.ToString();
            lblTareasVencidas.Text = vencidas.ToString();
            lblTareasHoy.Text = hoy.ToString();
        }
        public List<Tarea> ObtenerTareasDesdeDB()
        {
            int idUserSession = (ObtenerUserIdSesion() > 0 ? ObtenerUserIdSesion() : 1);
            string cacheKey = "Principal.Tareas." + idUserSession;
            List<Tarea> cacheTareas = Context.Items[cacheKey] as List<Tarea>;
            if (cacheTareas != null)
                return cacheTareas;

            List<Tarea> lista = new List<Tarea>();
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string sql = @"SELECT t.tar_secuencial, t.tar_asunto, t.tar_descripcion, t.tar_inicio, t.tar_fin, t.tar_estado, t.usu_asignado,
                               ISNULL(u.usu_nombre, '') as usu_asignado_nombre
                               FROM Tarea t
                               LEFT JOIN Usuario u ON u.usu_secuencial = t.usu_asignado
                               WHERE t.tar_estado != 'Eliminado' and t.usu_asignado = @idUser";

                SqlCommand cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@idUser", idUserSession);
                conn.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        lista.Add(new Tarea
                        {
                            tar_secuencial = Convert.ToInt32(dr["tar_secuencial"]),
                            tar_asunto = dr["tar_asunto"].ToString(),
                            tar_inicio = dr["tar_inicio"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(dr["tar_inicio"]),
                            tar_fin = dr["tar_fin"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(dr["tar_fin"]),
                            tar_estado = dr["tar_estado"].ToString(),
                            prioridad = dr["tar_descripcion"] == DBNull.Value || dr["tar_descripcion"].ToString() == "" ? "Media" : dr["tar_descripcion"].ToString(),
                            usu_asignado_id = dr["usu_asignado"] == DBNull.Value ? 0 : Convert.ToInt32(dr["usu_asignado"]),
                            usu_asignado_nombre = dr["usu_asignado_nombre"].ToString()
                        });
                    }
                }
            }
            Context.Items[cacheKey] = lista;
            return lista;
        }

        private void InvalidarCacheTareas()
        {
            int idUserSession = (ObtenerUserIdSesion() > 0 ? ObtenerUserIdSesion() : 1);
            Context.Items.Remove("Principal.Tareas." + idUserSession);
        }

        private DataTable ObtenerUsuariosActivos()
        {
            DataTable usuarios = HttpRuntime.Cache[UsuariosActivosCacheKey] as DataTable;
            if (usuarios != null)
                return usuarios.Copy();

            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlDataAdapter da = new SqlDataAdapter("SELECT usu_secuencial, usu_nombre FROM Usuario WHERE usu_estado = 'A' ORDER BY usu_nombre", conn))
            {
                usuarios = new DataTable();
                da.Fill(usuarios);
            }

            HttpRuntime.Cache.Insert(
                UsuariosActivosCacheKey,
                usuarios.Copy(),
                null,
                DateTime.UtcNow.AddMinutes(5),
                Cache.NoSlidingExpiration);

            return usuarios;
        }
        protected void btnUpdateTodo_Click(object sender, EventArgs e)
        {
            RadButton btn = (RadButton)sender;
            RepeaterItem item = (RepeaterItem)btn.NamingContainer;
            int id = int.Parse(btn.CommandArgument);

            string asunto = ((RadTextBox)item.FindControl("txtTodoAsunto")).Text;
            DateTime inicio = ((RadDateTimePicker)item.FindControl("dtpTodoInicio")).SelectedDate ?? DateTime.Now;
            DateTime fin = ((RadDateTimePicker)item.FindControl("dtpTodoFin")).SelectedDate ?? DateTime.Now;
            int usu = v.validaNumInt(((RadComboBox)item.FindControl("ddlTodoUser")).SelectedValue);
            string estado = ((CheckBox)item.FindControl("chkTask")).Checked ? "Completada" : "Pendiente";
            string prioridad = ((DropDownList)item.FindControl("ddlTodoPrioridad")).SelectedValue;

            EjecutarDmlTarea(asunto, inicio, fin, usu, estado, id, prioridad);
            CargarDashboard();
            CargarIndicadoresOperativos();
        }
        private void EjecutarDmlTarea(string asunto, DateTime inicio, DateTime fin, int idUsu, string estado, int id, string prioridad)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idUserSession = (ObtenerUserIdSesion() > 0 ? ObtenerUserIdSesion() : 1);
                // CORRECCIÓN: FirstOrDefault para evitar errores si el ID es 0
                var t = db.Tarea.FirstOrDefault(a => a.tar_secuencial == id);
                bool esNuevo = false;

                if (t == null) { t = new Datos.Tarea(); esNuevo = true; }

                t.tar_asunto = asunto;
                t.tar_descripcion = prioridad;
                t.tar_inicio = inicio;
                t.tar_fin = fin;
                t.tar_estado = estado;
                t.usu_asignado = idUsu == 0 ? idUserSession : idUsu;

                t.tar_alerta_enviada = false;
                t.tar_proxima_alerta = fin > DateTime.Today ? fin.AddDays(-1) : fin;
                if (id == 0)
                {
                    t.usu_secuencial = idUserSession;
                }
                if (esNuevo) db.Tarea.Add(t);
                db.SaveChanges();
            }
            InvalidarCacheTareas();
        }
        protected void btnCrearTarea_Click(object sender, EventArgs e)
        {
            if (txtNuevaTarea.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Ingrese el asunto de la tarea');", true);
                return;
            }
            DateTime inicio = dtpNuevaTareaInicio.SelectedDate ?? DateTime.Now;
            DateTime fin = dtpNuevaTareaFin.SelectedDate ?? inicio;
            int responsable = v.validaNumInt(ddlNuevaTareaUsuario.SelectedValue);
            EjecutarDmlTarea(txtNuevaTarea.Text.Trim(), inicio, fin, responsable, ddlNuevaTareaEstado.SelectedValue, 0, ddlNuevaTareaPrioridad.SelectedValue);
            txtNuevaTarea.Text = "";
            CargarDashboard();
            CargarIndicadoresOperativos();
            string script = "function f(){$find(\"" + RadWindow5.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        public class Tarea
        {
            public int tar_secuencial { get; set; }
            public string tar_asunto { get; set; }
            public DateTime tar_inicio { get; set; }
            public DateTime tar_fin { get; set; }
            public string tar_estado { get; set; }
            public string prioridad { get; set; }
            public int usu_asignado_id { get; set; }
            public string usu_asignado_nombre { get; set; }
        }

        protected void LinkButton3_Click(object sender, EventArgs e)
        {
            if (EsPerfilCobranzaActual())
            {
                Response.Redirect("~/GestionTributaria/Cobranza/PromesasPago.aspx");
                return;
            }

            CargarDashboard();
            string script = "function f(){$find(\"" + RadWindow5.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        protected void lnkAlertasAnuncios_Click(object sender, EventArgs e)
        {
            CargarAnuncios();
            string script = "function f(){$find(\"" + RadWindow6.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        protected void btnPublicarAnuncio_Click(object sender, EventArgs e)
        {
            if (txtAnuncio.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Ingrese el texto del anuncio');", true);
                return;
            }
            int idUser = ObtenerUserIdSesion();
            int destino = v.validaNumInt(ddlAnuncioUsuario.SelectedValue);
            sqlMetodos sql = new sqlMetodos();
            if (destino > 0)
            {
                sql.mensaje(0, txtAnuncio.Text.Trim(), idUser, destino, "PENDIENTE", "ANUNCIO");
            }
            else
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var usuarios = db.Usuario.Where(a => a.usu_estado == "A").Select(a => a.usu_secuencial).ToList();
                    foreach (int receptor in usuarios)
                        sql.mensaje(0, txtAnuncio.Text.Trim(), idUser, receptor, "PENDIENTE", "ANUNCIO");
                }
            }
            txtAnuncio.Text = "";
            CargarAnuncios();
            CargarIndicadoresOperativos();
            string script = "function f(){$find(\"" + RadWindow6.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        void CargarIndicadoresOperativos()
        {
            int idUser = ObtenerUserIdSesion();
            int tipoUsuario = ObtenerTipoUsuarioSesion();
            string cond = condicionProcesoUsuario();
            int procesosCurso;
            int procesosFinalizados;
            int procesosVencidos;
            int sinGestionar;
            if (tipoUsuario == 14)
            {
                ResumenCobranzaDashboard resumen = ObtenerResumenCobranzaDashboard();
                procesosCurso = resumen.ProcesosActivos;
                procesosFinalizados = resumen.ProcesosFinalizados;
                procesosVencidos = resumen.ProcesosVencidos;
                sinGestionar = resumen.ProcesosSinGestionar;
            }
            else
            {
                procesosCurso = contarSql("SELECT COUNT(*) FROM GTCLIENTESSERVICIOS INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND estadoAprobado = 'APROBADO' AND ISNULL(estadoProceso,0) <> 1 " + cond);
                procesosFinalizados = contarSql("SELECT COUNT(*) FROM GTCLIENTESSERVICIOS INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND ISNULL(estadoProceso,0) = 1 " + cond);
                procesosVencidos = contarSql("SELECT COUNT(*) FROM GTCLIENTESSERVICIOS INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND estadoAprobado = 'APROBADO' AND ISNULL(estadoProceso,0) <> 1 AND FechaEntrega < CONVERT(date, GETDATE()) " + cond);
                sinGestionar = contarSql("SELECT COUNT(*) FROM GTCLIENTESSERVICIOS INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND estadoAprobado = 'APROBADO' AND ISNULL(estadoProceso,0) <> 1 AND (fechaAnalisis IS NULL OR asignacionUsuario IS NULL OR asignacionUsuario = 0) " + cond);
            }
            int alertasFlujo = contarSql("SELECT COUNT(*) FROM GTFLUJOESTADO WHERE idReceptor = " + idUser + " AND estado = 'PENDIENTE' AND ISNULL(atendido,0) = 0");
            int mensajesPendientes = contarSql("SELECT COUNT(*) FROM Mensajes WHERE DestinatarioID = " + idUser + " AND ISNULL(Leido,0) = 0");
            var tareas = ObtenerTareasDesdeDB();
            int tareasVencidas = tareas.Count(a => a.tar_estado != "Completada" && a.tar_fin < DateTime.Today);
            int tareasPendientes = tareas.Count(a => a.tar_estado != "Completada" && a.tar_estado != "Eliminado");

            lblProcesosCurso.Text = procesosCurso.ToString();
            lblProcesosFinalizados.Text = procesosFinalizados.ToString();
            lblProcesosSinGestionar.Text = sinGestionar.ToString();
            lblElementosVencidos.Text = (procesosVencidos + tareasVencidas).ToString();
            lnkAlertasAnuncios.Text = (alertasFlujo + mensajesPendientes).ToString();
            lblPendientesCriticos.Text = (procesosVencidos + tareasVencidas + sinGestionar + alertasFlujo + mensajesPendientes + tareasPendientes).ToString();
        }
        void CargarIndicadoresComerciales()
        {
            int idUser = ObtenerUserIdSesion();
            int tipoUsuario = ObtenerTipoUsuarioSesion();
            string condProcesos = condicionProcesoUsuario();
            string condClientes = condicionClienteUsuario();
            int alertasUsuario = contarSql("SELECT COUNT(*) FROM GTFLUJOESTADO WHERE idReceptor = " + idUser + " AND estado = 'PENDIENTE' AND ISNULL(atendido,0) = 0")
                + contarSql("SELECT COUNT(*) FROM Mensajes WHERE DestinatarioID = " + idUser + " AND ISNULL(Leido,0) = 0");

            if (tipoUsuario == 14)
            {
                ResumenCobranzaDashboard resumen = ObtenerResumenCobranzaDashboard();

                lblVentasMes.Text = "$ " + resumen.MontoCobrarHoy.ToString("N2");
                lblClientesNuevos.Text = resumen.FacturasVencidas.ToString();
                lblVentasPorCerrar.Text = resumen.PromesasSemana.ToString();
                return;
            }

            if (tipoUsuario == 6 || tipoUsuario == 16)
            {
                decimal cobradoMes = sumarSql(@"SELECT ISNULL(SUM(ISNULL(valor,0)),0)
                    FROM GTPAGOS
                    WHERE fecha >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)
                    AND fecha < DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1))");
                int pagosRegistrados = contarSql("SELECT COUNT(*) FROM GTPAGOS WHERE ISNULL(estado,'') <> 'ELIMINADO'");
                int porCobrar = contarSql(@"SELECT COUNT(*)
                    FROM GTCLIENTESSERVICIOS
                    INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                    WHERE GTCLIENTESSERVICIOS.ESTADO = 'PROCESADO'
                    AND ISNULL(estadoAprobado,'') IN ('PENDIENTE','Pendiente Aprobación')");

                lblVentasMes.Text = "$ " + cobradoMes.ToString("N2");
                lblClientesNuevos.Text = pagosRegistrados.ToString();
                lblVentasPorCerrar.Text = porCobrar.ToString();
                return;
            }

            if (tipoUsuario == 4 || tipoUsuario == 10)
            {
                int activos = contarSql(@"SELECT COUNT(*)
                    FROM GTCLIENTESSERVICIOS
                    INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                    WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                    AND estadoAprobado = 'APROBADO'
                    AND ISNULL(estadoProceso,0) <> 1 " + condProcesos);
                int vencidos = contarSql(@"SELECT COUNT(*)
                    FROM GTCLIENTESSERVICIOS
                    INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                    WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                    AND estadoAprobado = 'APROBADO'
                    AND ISNULL(estadoProceso,0) <> 1
                    AND FechaEntrega < CONVERT(date, GETDATE()) " + condProcesos);

                lblVentasMes.Text = activos.ToString();
                lblClientesNuevos.Text = vencidos.ToString();
                lblVentasPorCerrar.Text = alertasUsuario.ToString();
                return;
            }

            if (tipoUsuario == 7)
            {
                int serviciosMes = contarSql(@"SELECT COUNT(*)
                    FROM GTCLIENTESSERVICIOS
                    INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                    WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                    AND FechaVenta >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)
                    AND FechaVenta < DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1))");
                int clientesNuevosAdm = contarSql(@"SELECT COUNT(*)
                    FROM CLIENTES
                    WHERE ISNULL(estado,'A') <> 'I'
                    AND fechaIngreso >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)
                    AND fechaIngreso < DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1))");
                int pendientesAdm = contarSql(@"SELECT COUNT(*)
                    FROM GTCLIENTESSERVICIOS
                    WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                    AND (ISNULL(estadoAprobado,'') IN ('PENDIENTE','Pendiente Aprobación') OR (estadoAprobado = 'APROBADO' AND ISNULL(estadoProceso,0) <> 1))");

                lblVentasMes.Text = serviciosMes.ToString();
                lblClientesNuevos.Text = clientesNuevosAdm.ToString();
                lblVentasPorCerrar.Text = pendientesAdm.ToString();
                return;
            }

            if (tipoUsuario == 15)
            {
                int casos = contarSql(@"SELECT COUNT(*)
                    FROM GTCLIENTESSERVICIOS
                    INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                    WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                    AND estadoAprobado = 'APROBADO'
                    AND ISNULL(estadoProceso,0) <> 1 " + condProcesos);
                int vencidosLegal = contarSql(@"SELECT COUNT(*)
                    FROM GTCLIENTESSERVICIOS
                    INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                    WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                    AND estadoAprobado = 'APROBADO'
                    AND ISNULL(estadoProceso,0) <> 1
                    AND FechaEntrega < CONVERT(date, GETDATE()) " + condProcesos);

                lblVentasMes.Text = casos.ToString();
                lblClientesNuevos.Text = alertasUsuario.ToString();
                lblVentasPorCerrar.Text = vencidosLegal.ToString();
                return;
            }

            decimal ventasMes = sumarSql(@"SELECT ISNULL(SUM(ISNULL(total,0)),0)
                FROM GTCLIENTESSERVICIOS
                INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                AND estadoAprobado = 'APROBADO'
                AND FechaVenta >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)
                AND FechaVenta < DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)) " + condProcesos);
            int clientesNuevos = contarSql(@"SELECT COUNT(*)
                FROM CLIENTES
                WHERE ISNULL(estado,'A') <> 'I'
                AND fechaIngreso >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)
                AND fechaIngreso < DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)) " + condClientes);
            int ventasPorCerrar = contarSql(@"SELECT COUNT(*)
                FROM GTCLIENTESSERVICIOS
                INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                AND estadoAprobado IN ('PENDIENTE','Pendiente Aprobación') " + condProcesos);

            lblVentasMes.Text = "$ " + ventasMes.ToString("N2");
            lblClientesNuevos.Text = clientesNuevos.ToString();
            lblVentasPorCerrar.Text = ventasPorCerrar.ToString();
        }
        void CargarGraficosDashboard()
        {
            if (EsPerfilCobranzaActual())
            {
                CargarGraficosCobranza();
                return;
            }

            CargarGraficoVentasMensuales();
            CargarGraficoEstadoOperativo();
            CargarGraficoServiciosTop();
            CargarGraficoEmbudoComercial();
            CargarGraficoRiesgoPendientes();
            CargarGraficoResumenOperativo();
            CargarGraficoTareasMensajes();
        }
        void CargarPendientesPrioritarios()
        {
            if (EsPerfilCobranzaActual())
            {
                CargarPendientesCobranzaPrioritarios();
                return;
            }

            DataTable pendientes = CrearTablaPendientesPrioritarios();
            AgregarTareasPendientes(pendientes);
            AgregarFlujoPendiente(pendientes);
            AgregarVentasPendientes(pendientes);
            AgregarAlertasPendientes(pendientes);

            DataView vista = pendientes.DefaultView;
            vista.Sort = "Orden ASC, Dias ASC, Tipo ASC";
            DataTable ordenados = vista.ToTable();
            DataTable principales = ordenados.Clone();
            foreach (DataRow fila in ordenados.AsEnumerable().Take(12))
                principales.ImportRow(fila);
            gridPendientesPrioritarios.DataSource = principales;
            gridPendientesPrioritarios.DataBind();
        }
        DataTable CrearTablaPendientesPrioritarios()
        {
            DataTable datos = new DataTable();
            datos.Columns.Add("Tipo", typeof(string));
            datos.Columns.Add("Pendiente", typeof(string));
            datos.Columns.Add("Cliente", typeof(string));
            datos.Columns.Add("FechaLimite", typeof(string));
            datos.Columns.Add("Estado", typeof(string));
            datos.Columns.Add("Dias", typeof(int));
            datos.Columns.Add("Orden", typeof(int));
            return datos;
        }
        void AgregarTareasPendientes(DataTable pendientes)
        {
            foreach (Tarea tarea in ObtenerTareasDesdeDB().Where(a => a.tar_estado != "Completada" && a.tar_estado != "Eliminado"))
            {
                DateTime limite = tarea.tar_fin.Date;
                int dias = (limite - DateTime.Today).Days;
                AgregarPendiente(pendientes, "Tarea", tarea.tar_asunto, tarea.usu_asignado_nombre, limite, ObtenerEstadoPorDias(dias), dias);
            }
        }
        void AgregarFlujoPendiente(DataTable pendientes)
        {
            try
            {
                sqlMetodos sql = new sqlMetodos();
                DataTable datos = sql.EjecutarConsulta(@"SELECT TOP 20
                    ISNULL(GTCLIENTESSERVICIOS.proceso,'') AS Proceso,
                    ISNULL(CLIENTES.nombreRazonSocial,'') AS Cliente,
                    ISNULL(GTSERVICIOS.descripcion,'') AS Servicio,
                    GTCLIENTESSERVICIOS.fechaEntrega AS FechaLimite
                    FROM GTCLIENTESSERVICIOS
                    INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                    LEFT JOIN GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio
                    WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                    AND estadoAprobado = 'APROBADO'
                    AND ISNULL(estadoProceso,0) <> 1 " + condicionProcesoUsuario() + @"
                    ORDER BY GTCLIENTESSERVICIOS.fechaEntrega ASC, GTCLIENTESSERVICIOS.fechaVenta ASC", null).Tables[0];
                foreach (DataRow fila in datos.Rows)
                {
                    DateTime limite = ObtenerFecha(fila["FechaLimite"]);
                    int dias = (limite.Date - DateTime.Today).Days;
                    string pendiente = ("Proceso " + fila["Proceso"] + " - " + fila["Servicio"]).Trim();
                    AgregarPendiente(pendientes, "Flujo", pendiente, fila["Cliente"].ToString(), limite, ObtenerEstadoPorDias(dias), dias);
                }
            }
            catch
            {
            }
        }
        void AgregarVentasPendientes(DataTable pendientes)
        {
            try
            {
                sqlMetodos sql = new sqlMetodos();
                DataTable datos = sql.EjecutarConsulta(@"SELECT TOP 20
                    ISNULL(GTCLIENTESSERVICIOS.proceso,'') AS Proceso,
                    ISNULL(CLIENTES.nombreRazonSocial,'') AS Cliente,
                    ISNULL(GTSERVICIOS.descripcion,'') AS Servicio,
                    GTCLIENTESSERVICIOS.fechaVenta AS FechaLimite,
                    ISNULL(estadoAprobado,'Pendiente') AS EstadoAprobado
                    FROM GTCLIENTESSERVICIOS
                    INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                    LEFT JOIN GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio
                    WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                    AND ISNULL(estadoAprobado,'') IN ('PENDIENTE','Pendiente Aprobación') " + condicionProcesoUsuario() + @"
                    ORDER BY GTCLIENTESSERVICIOS.fechaVenta ASC", null).Tables[0];
                foreach (DataRow fila in datos.Rows)
                {
                    DateTime limite = ObtenerFecha(fila["FechaLimite"]);
                    int dias = (limite.Date - DateTime.Today).Days;
                    string pendiente = ("Aprobar venta " + fila["Proceso"] + " - " + fila["Servicio"]).Trim();
                    AgregarPendiente(pendientes, "Venta", pendiente, fila["Cliente"].ToString(), limite, "Por aprobar", dias);
                }
            }
            catch
            {
            }
        }
        void AgregarAlertasPendientes(DataTable pendientes)
        {
            int idUser = ObtenerUserIdSesion();
            try
            {
                sqlMetodos sql = new sqlMetodos();
                DataTable mensajes = sql.EjecutarConsulta(@"SELECT TOP 8 Mensaje, FechaEnvio, origen
                    FROM Mensajes
                    WHERE DestinatarioID = " + idUser + @"
                    AND ISNULL(Leido,0) = 0
                    ORDER BY FechaEnvio ASC, MensajeID ASC", null).Tables[0];
                foreach (DataRow fila in mensajes.Rows)
                {
                    DateTime limite = ObtenerFecha(fila["FechaEnvio"]);
                    int dias = (limite.Date - DateTime.Today).Days;
                    AgregarPendiente(pendientes, "Alerta", fila["Mensaje"].ToString(), fila["origen"].ToString(), limite, "Sin leer", dias);
                }
            }
            catch
            {
            }
        }
        void AgregarPendiente(DataTable pendientes, string tipo, string pendiente, string cliente, DateTime fechaLimite, string estado, int dias)
        {
            if (string.IsNullOrWhiteSpace(pendiente))
                pendiente = "Pendiente sin detalle";
            int orden = dias < 0 ? 1 : dias == 0 ? 2 : dias <= 3 ? 3 : 4;
            pendientes.Rows.Add(tipo, CortarTexto(pendiente, 80), CortarTexto(cliente, 42), fechaLimite.ToString("dd/MM/yyyy"), estado, dias, orden);
        }
        DateTime ObtenerFecha(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return DateTime.Today;
            DateTime fecha;
            return DateTime.TryParse(valor.ToString(), out fecha) ? fecha : DateTime.Today;
        }
        string ObtenerEstadoPorDias(int dias)
        {
            if (dias < 0)
                return "Vencido";
            if (dias == 0)
                return "Vence hoy";
            if (dias <= 3)
                return "Próximo";
            return "Pendiente";
        }
        string CortarTexto(string texto, int largo)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return "";
            texto = texto.Trim();
            return texto.Length <= largo ? texto : texto.Substring(0, largo - 3) + "...";
        }
        void CargarGraficoRiesgoPendientes()
        {
            DataTable datos = new DataTable();
            datos.Columns.Add("Riesgo", typeof(string));
            datos.Columns.Add("Total", typeof(int));
            int vencidos = v.validaNumInt(lblElementosVencidos.Text);
            int hoy = v.validaNumInt(lblTareasHoy.Text);
            int pendientes = Math.Max(0, v.validaNumInt(lblPendientesCriticos.Text) - vencidos - hoy);
            datos.Rows.Add("Vencidos", vencidos);
            datos.Rows.Add("Vencen hoy", hoy);
            datos.Rows.Add("Pendientes", pendientes);
            ChartRiesgoPendientesJson = SerializarGrafico(datos, "Riesgo", "Total");
        }
        void CargarGraficoVentasMensuales()
        {
            int tipoUsuario = ObtenerTipoUsuarioSesion();
            DataTable datos = CrearTablaVentasMensuales();
            try
            {
                sqlMetodos sql = new sqlMetodos();
                DataTable consulta;
                if (tipoUsuario == 14 || tipoUsuario == 6 || tipoUsuario == 16)
                {
                    consulta = sql.EjecutarConsulta(@"SELECT MONTH(fecha) AS MesNumero, ISNULL(SUM(ISNULL(valor,0)),0) AS Total
                        FROM GTPAGOS
                        WHERE fecha >= DATEFROMPARTS(YEAR(GETDATE()), 1, 1)
                        AND fecha < DATEADD(YEAR, 1, DATEFROMPARTS(YEAR(GETDATE()), 1, 1))
                        GROUP BY MONTH(fecha)", null).Tables[0];
                }
                else
                {
                    string cond = condicionProcesoUsuario();
                    consulta = sql.EjecutarConsulta(@"SELECT MONTH(FechaVenta) AS MesNumero, ISNULL(SUM(ISNULL(total,0)),0) AS Total
                        FROM GTCLIENTESSERVICIOS
                        INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                        WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                        AND estadoAprobado = 'APROBADO'
                        AND FechaVenta >= DATEFROMPARTS(YEAR(GETDATE()), 1, 1)
                        AND FechaVenta < DATEADD(YEAR, 1, DATEFROMPARTS(YEAR(GETDATE()), 1, 1)) " + cond + @"
                        GROUP BY MONTH(FechaVenta)", null).Tables[0];
                }

                foreach (DataRow fila in consulta.Rows)
                {
                    int mes = v.validaNumInt(fila["MesNumero"].ToString());
                    if (mes >= 1 && mes <= 12)
                        datos.Rows[mes - 1]["Total"] = v.validaNum(fila["Total"].ToString());
                }
            }
            catch
            {
            }

            ChartVentasMensualesJson = SerializarGrafico(datos, "Mes", "Total");
        }
        DataTable CrearTablaVentasMensuales()
        {
            DataTable datos = new DataTable();
            datos.Columns.Add("Mes", typeof(string));
            datos.Columns.Add("Total", typeof(decimal));
            string[] meses = { "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic" };
            foreach (string mes in meses)
                datos.Rows.Add(mes, 0m);
            return datos;
        }
        void CargarGraficoEstadoOperativo()
        {
            DataTable datos = new DataTable();
            datos.Columns.Add("Estado", typeof(string));
            datos.Columns.Add("Total", typeof(int));
            datos.Rows.Add("Flujo", v.validaNumInt(lblValor1.Text));
            datos.Rows.Add("Ventas", v.validaNumInt(lblValor2.Text));
            datos.Rows.Add("Tareas", v.validaNumInt(lblValor3.Text));
            datos.Rows.Add("Vencidos", v.validaNumInt(lblElementosVencidos.Text));
            datos.Rows.Add("Sin gestionar", v.validaNumInt(lblProcesosSinGestionar.Text));
            datos.Rows.Add("Alertas", v.validaNumInt(lnkAlertasAnuncios.Text));
            ChartCargaOperativaJson = SerializarGrafico(datos, "Estado", "Total");
        }
        void CargarGraficoServiciosTop()
        {
            string cond = condicionProcesoUsuario();
            DataTable datos = new DataTable();
            datos.Columns.Add("Servicio", typeof(string));
            datos.Columns.Add("Total", typeof(int));
            try
            {
                sqlMetodos sql = new sqlMetodos();
                datos = sql.EjecutarConsulta(@"SELECT TOP 6 LEFT(ISNULL(GTSERVICIOS.descripcion,'Sin servicio'), 32) AS Servicio, COUNT(*) AS Total
                    FROM GTCLIENTESSERVICIOS
                    INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                    LEFT JOIN GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio
                    WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                    AND estadoAprobado = 'APROBADO'
                    AND FechaVenta >= DATEADD(MONTH, -6, GETDATE()) " + cond + @"
                    GROUP BY GTSERVICIOS.descripcion
                    ORDER BY COUNT(*) DESC", null).Tables[0];
            }
            catch
            {
            }

            if (!datos.Columns.Contains("Servicio") || !datos.Columns.Contains("Total"))
            {
                datos = new DataTable();
                datos.Columns.Add("Servicio", typeof(string));
                datos.Columns.Add("Total", typeof(int));
            }

            if (datos.Rows.Count == 0)
                datos.Rows.Add("Sin datos", 0);

            ChartServiciosTopJson = SerializarGrafico(datos, "Servicio", "Total");
        }
        void CargarGraficoEmbudoComercial()
        {
            int tipoUsuario = ObtenerTipoUsuarioSesion();
            string cond = condicionProcesoUsuario();
            DataTable datos = new DataTable();
            datos.Columns.Add("Etapa", typeof(string));
            datos.Columns.Add("Total", typeof(int));

            if (tipoUsuario == 14 || tipoUsuario == 6 || tipoUsuario == 16)
            {
                datos.Rows.Add("Por cobrar", contarSql(@"SELECT COUNT(*)
                    FROM GTCLIENTESSERVICIOS
                    WHERE GTCLIENTESSERVICIOS.ESTADO = 'PROCESADO'
                    AND ISNULL(estadoAprobado,'') IN ('PENDIENTE','Pendiente Aprobación')"));
                datos.Rows.Add("Pagos", contarSql("SELECT COUNT(*) FROM GTPAGOS WHERE ISNULL(estado,'') <> 'ELIMINADO'"));
                datos.Rows.Add("Periódicos", contarSql(@"SELECT COUNT(*)
                    FROM GTCLIENTESSERVICIOS
                    WHERE estadoAprobado = 'APROBADO' AND idServicioTipo = 2"));
                datos.Rows.Add("Finalizados", v.validaNumInt(lblProcesosFinalizados.Text));
                ChartEmbudoComercialJson = SerializarGrafico(datos, "Etapa", "Total");
                return;
            }

            if (tipoUsuario == 4 || tipoUsuario == 10 || tipoUsuario == 15)
            {
                datos.Rows.Add("Asignados", contarSql(@"SELECT COUNT(*)
                    FROM GTCLIENTESSERVICIOS
                    INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                    WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                    AND estadoAprobado = 'APROBADO' " + cond));
                datos.Rows.Add("En proceso", v.validaNumInt(lblProcesosCurso.Text));
                datos.Rows.Add("Con novedad", contarSql(@"SELECT COUNT(*)
                    FROM GTCLIENTESSERVICIOS
                    INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                    WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                    AND ISNULL(observacionAnalisis,'') <> '' " + cond));
                datos.Rows.Add("Finalizados", v.validaNumInt(lblProcesosFinalizados.Text));
                ChartEmbudoComercialJson = SerializarGrafico(datos, "Etapa", "Total");
                return;
            }

            datos.Rows.Add("Cotizadas", contarSql(@"SELECT COUNT(*)
                FROM GTCLIENTESSERVICIOS
                INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                AND ISNULL(estadoAprobado,'') IN ('PENDIENTE','Pendiente Aprobación') " + cond));
            datos.Rows.Add("Aprobadas", contarSql(@"SELECT COUNT(*)
                FROM GTCLIENTESSERVICIOS
                INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO'
                AND estadoAprobado = 'APROBADO' " + cond));
            datos.Rows.Add("En proceso", v.validaNumInt(lblProcesosCurso.Text));
            datos.Rows.Add("Finalizadas", v.validaNumInt(lblProcesosFinalizados.Text));
            ChartEmbudoComercialJson = SerializarGrafico(datos, "Etapa", "Total");
        }
        void CargarGraficoResumenOperativo()
        {
            DataTable datos = new DataTable();
            datos.Columns.Add("Indicador", typeof(string));
            datos.Columns.Add("Total", typeof(int));
            datos.Rows.Add("Flujo", v.validaNumInt(lblValor1.Text));
            datos.Rows.Add("Ventas", v.validaNumInt(lblValor2.Text));
            datos.Rows.Add("Tareas", v.validaNumInt(lblValor3.Text));
            datos.Rows.Add("En curso", v.validaNumInt(lblProcesosCurso.Text));
            datos.Rows.Add("Finalizados", v.validaNumInt(lblProcesosFinalizados.Text));
            datos.Rows.Add("Sin gestionar", v.validaNumInt(lblProcesosSinGestionar.Text));
            datos.Rows.Add("Alertas", v.validaNumInt(lnkAlertasAnuncios.Text));
            ChartResumenOperativoJson = SerializarGrafico(datos, "Indicador", "Total");
        }

        void CargarGraficoTareasMensajes()
        {
            DataTable datos = new DataTable();
            datos.Columns.Add("Categoria", typeof(string));
            datos.Columns.Add("Total", typeof(int));
            datos.Rows.Add("Tareas hoy", v.validaNumInt(lblTareasHoy.Text));
            datos.Rows.Add("Tareas vencidas", v.validaNumInt(lblTareasVencidas.Text));
            datos.Rows.Add("Alertas / mensajes", v.validaNumInt(lnkAlertasAnuncios.Text));
            datos.Rows.Add("Sin gestionar", v.validaNumInt(lblProcesosSinGestionar.Text));
            ChartTareasMensajesJson = SerializarGrafico(datos, "Categoria", "Total");
        }

        string SerializarGrafico(DataTable datos, string columnaEtiqueta, string columnaValor)
        {
            List<string> labels = new List<string>();
            List<decimal> values = new List<decimal>();

            if (datos != null && datos.Columns.Contains(columnaEtiqueta) && datos.Columns.Contains(columnaValor))
            {
                foreach (DataRow fila in datos.Rows)
                {
                    labels.Add(Convert.ToString(fila[columnaEtiqueta]));

                    decimal valor = 0m;
                    if (fila[columnaValor] != DBNull.Value)
                        decimal.TryParse(Convert.ToString(fila[columnaValor]), out valor);
                    values.Add(valor);
                }
            }

            return new JavaScriptSerializer().Serialize(new { labels = labels, values = values });
        }


        bool EsPerfilCobranzaActual()
        {
            int tipoUsuario = 0;
            if (Session["tipouser"] != null)
                int.TryParse(Convert.ToString(Session["tipouser"]), out tipoUsuario);

            string modulo = Convert.ToString(Session["modulo"] ?? string.Empty).ToUpperInvariant();
            return tipoUsuario == 14 || modulo.Contains("COBRANZA");
        }

        sealed class ResumenCobranzaDashboard
        {
            public int ProcesosActivos { get; set; }
            public int ProcesosFinalizados { get; set; }
            public int ProcesosVencidos { get; set; }
            public int ProcesosSinGestionar { get; set; }
            public int ServiciosPorCobrar { get; set; }
            public int FacturasCobrarHoy { get; set; }
            public decimal MontoCobrarHoy { get; set; }
            public int FacturasVencidas { get; set; }
            public int PagosHoy { get; set; }
            public int PromesasHoy { get; set; }
            public int PromesasSemana { get; set; }
            public int PromesasIncumplidas { get; set; }
        }

        ResumenCobranzaDashboard ObtenerResumenCobranzaDashboard()
        {
            ResumenCobranzaDashboard resumen = Context.Items[ResumenCobranzaCacheKey] as ResumenCobranzaDashboard;
            if (resumen != null)
                return resumen;

            resumen = new ResumenCobranzaDashboard();
            if (cobranzaDataAccess.EsquemaCobranzaDisponible() && cobranzaDataAccess.VistaCobranzaDisponible())
            {
                resumen = ConstruirResumenCobranzaDesdeModulo();
                Context.Items[ResumenCobranzaCacheKey] = resumen;
                return resumen;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT
                        SUM(CASE WHEN estadoAprobado = 'APROBADO' AND ISNULL(estadoProceso,0) <> 1 THEN 1 ELSE 0 END) AS ProcesosActivos,
                        SUM(CASE WHEN ISNULL(estadoProceso,0) = 1 THEN 1 ELSE 0 END) AS ProcesosFinalizados,
                        SUM(CASE WHEN estadoAprobado = 'APROBADO' AND ISNULL(estadoProceso,0) <> 1 AND FechaEntrega < CONVERT(date, GETDATE()) THEN 1 ELSE 0 END) AS ProcesosVencidos,
                        SUM(CASE WHEN estadoAprobado = 'APROBADO' AND ISNULL(estadoProceso,0) <> 1 AND (fechaAnalisis IS NULL OR asignacionUsuario IS NULL OR asignacionUsuario = 0) THEN 1 ELSE 0 END) AS ProcesosSinGestionar,
                        SUM(CASE WHEN ISNULL(estadoAprobado,'') IN ('PENDIENTE','Pendiente AprobaciÃ³n') THEN 1 ELSE 0 END) AS ServiciosPorCobrar,
                        SUM(CASE WHEN ISNULL(estadoAprobado,'') IN ('PENDIENTE','Pendiente AprobaciÃ³n') AND CAST(ISNULL(fechaEntrega, fechaVenta) AS date) = CONVERT(date, GETDATE()) THEN 1 ELSE 0 END) AS FacturasCobrarHoy,
                        ISNULL(SUM(CASE
                            WHEN ISNULL(estadoAprobado,'') IN ('PENDIENTE','Pendiente AprobaciÃ³n') AND CAST(ISNULL(fechaEntrega, fechaVenta) AS date) = CONVERT(date, GETDATE())
                                THEN CASE
                                    WHEN ISNULL(total,0) - ISNULL(anticipo,0) > 0 THEN ISNULL(total,0) - ISNULL(anticipo,0)
                                    ELSE ISNULL(total,0)
                                END
                            ELSE 0
                        END), 0) AS MontoCobrarHoy,
                        SUM(CASE WHEN ISNULL(estadoAprobado,'') IN ('PENDIENTE','Pendiente AprobaciÃ³n') AND CAST(ISNULL(fechaEntrega, fechaVenta) AS date) < CONVERT(date, GETDATE()) THEN 1 ELSE 0 END) AS FacturasVencidas
                    FROM GTCLIENTESSERVICIOS
                    WHERE ESTADO = 'PROCESADO';

                    SELECT
                        SUM(CASE WHEN CAST(tar_fin AS date) = CONVERT(date, GETDATE()) THEN 1 ELSE 0 END) AS PromesasHoy,
                        SUM(CASE WHEN CAST(tar_fin AS date) >= CONVERT(date, GETDATE()) AND CAST(tar_fin AS date) < DATEADD(DAY, 8, CONVERT(date, GETDATE())) THEN 1 ELSE 0 END) AS PromesasSemana,
                        SUM(CASE WHEN CAST(tar_fin AS date) < CONVERT(date, GETDATE()) THEN 1 ELSE 0 END) AS PromesasIncumplidas
                    FROM Tarea
                    WHERE tar_estado NOT IN ('Completada','Eliminado')
                    AND (UPPER(ISNULL(tar_asunto,'')) LIKE '%PROMESA%' OR UPPER(ISNULL(tar_asunto,'')) LIKE '%PAGO%' OR UPPER(ISNULL(tar_descripcion,'')) LIKE '%PROMESA%');

                    SELECT COUNT(*)
                    FROM GTPAGOS
                    WHERE ISNULL(estado,'') <> 'ELIMINADO'
                    AND CAST(fecha AS date) = CONVERT(date, GETDATE());", conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            resumen.ProcesosActivos = LeerEntero(reader, "ProcesosActivos");
                            resumen.ProcesosFinalizados = LeerEntero(reader, "ProcesosFinalizados");
                            resumen.ProcesosVencidos = LeerEntero(reader, "ProcesosVencidos");
                            resumen.ProcesosSinGestionar = LeerEntero(reader, "ProcesosSinGestionar");
                            resumen.ServiciosPorCobrar = LeerEntero(reader, "ServiciosPorCobrar");
                            resumen.FacturasCobrarHoy = LeerEntero(reader, "FacturasCobrarHoy");
                            resumen.MontoCobrarHoy = LeerDecimal(reader, "MontoCobrarHoy");
                            resumen.FacturasVencidas = LeerEntero(reader, "FacturasVencidas");
                        }

                        if (reader.NextResult() && reader.Read())
                        {
                            resumen.PromesasHoy = LeerEntero(reader, "PromesasHoy");
                            resumen.PromesasSemana = LeerEntero(reader, "PromesasSemana");
                            resumen.PromesasIncumplidas = LeerEntero(reader, "PromesasIncumplidas");
                        }

                        if (reader.NextResult() && reader.Read())
                            resumen.PagosHoy = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader[0]);
                    }
                }
            }
            catch
            {
            }

            Context.Items[ResumenCobranzaCacheKey] = resumen;
            return resumen;
        }

        ResumenCobranzaDashboard ConstruirResumenCobranzaDesdeModulo()
        {
            ResumenCobranzaDashboard resumen = new ResumenCobranzaDashboard();
            try
            {
                DataTable tabla = cobranzaDataAccess.ObtenerResumenDashboardCobranza();
                if (tabla.Rows.Count == 0)
                    return resumen;

                DataRow row = tabla.Rows[0];
                resumen.ProcesosActivos = LeerEntero(row, "ProcesosActivos");
                resumen.ProcesosVencidos = LeerEntero(row, "FacturasVencidas");
                resumen.ProcesosSinGestionar = LeerEntero(row, "ProcesosSinGestionar");
                resumen.ServiciosPorCobrar = LeerEntero(row, "ServiciosPorCobrar");
                resumen.FacturasCobrarHoy = LeerEntero(row, "FacturasCobrarHoy");
                resumen.MontoCobrarHoy = LeerDecimal(row, "MontoCobrarHoy");
                resumen.FacturasVencidas = LeerEntero(row, "FacturasVencidas");
                resumen.PagosHoy = LeerEntero(row, "PagosHoy");
                resumen.PromesasHoy = LeerEntero(row, "PromesasHoy");
                resumen.PromesasSemana = LeerEntero(row, "PromesasSemana");
                resumen.PromesasIncumplidas = LeerEntero(row, "PromesasIncumplidas");
            }
            catch
            {
            }

            return resumen;
        }

        int LeerEntero(SqlDataReader reader, string columna)
        {
            int indice = reader.GetOrdinal(columna);
            return reader.IsDBNull(indice) ? 0 : Convert.ToInt32(reader[indice]);
        }

        int LeerEntero(DataRow row, string columna)
        {
            return row.Table.Columns.Contains(columna) && row[columna] != DBNull.Value
                ? Convert.ToInt32(row[columna])
                : 0;
        }

        decimal LeerDecimal(DataRow row, string columna)
        {
            return row.Table.Columns.Contains(columna) && row[columna] != DBNull.Value
                ? Convert.ToDecimal(row[columna])
                : 0m;
        }

        decimal LeerDecimal(SqlDataReader reader, string columna)
        {
            int indice = reader.GetOrdinal(columna);
            return reader.IsDBNull(indice) ? 0m : Convert.ToDecimal(reader[indice]);
        }

        string FiltroBaseCobranzaPendiente()
        {
            return @" FROM GTCLIENTESSERVICIOS
                    INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                    WHERE GTCLIENTESSERVICIOS.ESTADO = 'PROCESADO'
                    AND ISNULL(estadoAprobado,'') IN ('PENDIENTE','Pendiente Aprobación')";
        }

        int ObtenerFacturasCobrarHoy()
        {
            return contarSql(@"SELECT COUNT(*)" + FiltroBaseCobranzaPendiente() + @"
                    AND CAST(ISNULL(GTCLIENTESSERVICIOS.fechaEntrega, GTCLIENTESSERVICIOS.fechaVenta) AS date) = CONVERT(date, GETDATE())");
        }

        decimal ObtenerMontoCobranzaHoy()
        {
            return sumarSql(@"SELECT ISNULL(SUM(CASE
                        WHEN ISNULL(GTCLIENTESSERVICIOS.total,0) - ISNULL(GTCLIENTESSERVICIOS.anticipo,0) > 0
                            THEN ISNULL(GTCLIENTESSERVICIOS.total,0) - ISNULL(GTCLIENTESSERVICIOS.anticipo,0)
                        ELSE ISNULL(GTCLIENTESSERVICIOS.total,0)
                    END),0)" + FiltroBaseCobranzaPendiente() + @"
                    AND CAST(ISNULL(GTCLIENTESSERVICIOS.fechaEntrega, GTCLIENTESSERVICIOS.fechaVenta) AS date) = CONVERT(date, GETDATE())");
        }

        int ObtenerFacturasVencidasCobranza()
        {
            return contarSql(@"SELECT COUNT(*)" + FiltroBaseCobranzaPendiente() + @"
                    AND CAST(ISNULL(GTCLIENTESSERVICIOS.fechaEntrega, GTCLIENTESSERVICIOS.fechaVenta) AS date) < CONVERT(date, GETDATE())");
        }

        int ObtenerServiciosPorCobrarCobranza()
        {
            return contarSql("SELECT COUNT(*)" + FiltroBaseCobranzaPendiente());
        }

        int ObtenerPagosRegistradosHoy()
        {
            return contarSql(@"SELECT COUNT(*) FROM GTPAGOS
                    WHERE ISNULL(estado,'') <> 'ELIMINADO'
                    AND CAST(fecha AS date) = CONVERT(date, GETDATE())");
        }

        int ObtenerPromesasPagoHoy()
        {
            return contarSql(@"SELECT COUNT(*) FROM Tarea
                    WHERE tar_estado NOT IN ('Completada','Eliminado')
                    AND (UPPER(ISNULL(tar_asunto,'')) LIKE '%PROMESA%' OR UPPER(ISNULL(tar_asunto,'')) LIKE '%PAGO%' OR UPPER(ISNULL(tar_descripcion,'')) LIKE '%PROMESA%')
                    AND CAST(tar_fin AS date) = CONVERT(date, GETDATE())");
        }

        int ObtenerPromesasPagoSemana()
        {
            return contarSql(@"SELECT COUNT(*) FROM Tarea
                    WHERE tar_estado NOT IN ('Completada','Eliminado')
                    AND (UPPER(ISNULL(tar_asunto,'')) LIKE '%PROMESA%' OR UPPER(ISNULL(tar_asunto,'')) LIKE '%PAGO%' OR UPPER(ISNULL(tar_descripcion,'')) LIKE '%PROMESA%')
                    AND CAST(tar_fin AS date) >= CONVERT(date, GETDATE())
                    AND CAST(tar_fin AS date) < DATEADD(DAY, 8, CONVERT(date, GETDATE()))");
        }

        int ObtenerPromesasIncumplidas()
        {
            return contarSql(@"SELECT COUNT(*) FROM Tarea
                    WHERE tar_estado NOT IN ('Completada','Eliminado')
                    AND (UPPER(ISNULL(tar_asunto,'')) LIKE '%PROMESA%' OR UPPER(ISNULL(tar_asunto,'')) LIKE '%PAGO%' OR UPPER(ISNULL(tar_descripcion,'')) LIKE '%PROMESA%')
                    AND CAST(tar_fin AS date) < CONVERT(date, GETDATE())");
        }

        void CargarGraficosCobranza()
        {
            cobranzaDataAccess.EjecutarAutomatizacionDiaria(v.validaNumInt(Convert.ToString(Session["userId"])));
            ResumenCobranzaDashboard resumenCobranza = ObtenerResumenCobranzaDashboard();
            int cobrarHoy = resumenCobranza.FacturasCobrarHoy;
            int facturasVencidas = resumenCobranza.FacturasVencidas;
            int promesasHoy = resumenCobranza.PromesasHoy;
            int promesasSemana = resumenCobranza.PromesasSemana;
            int promesasIncumplidas = resumenCobranza.PromesasIncumplidas;
            int serviciosPorCobrar = resumenCobranza.ServiciosPorCobrar;
            int pagosHoy = resumenCobranza.PagosHoy;
            int alertas = v.validaNumInt(lnkAlertasAnuncios.Text);
            if (cobranzaDataAccess.EsquemaRecordatoriosAutomaticosDisponible())
                alertas = cobranzaDataAccess.ObtenerAlertasCriticas(0).Rows.Count;

            DataTable riesgo = new DataTable();
            riesgo.Columns.Add("Riesgo", typeof(string));
            riesgo.Columns.Add("Total", typeof(int));
            riesgo.Rows.Add("A cobrar hoy", cobrarHoy);
            riesgo.Rows.Add("Facturas vencidas", facturasVencidas);
            riesgo.Rows.Add("Promesas semana", promesasSemana);
            riesgo.Rows.Add("Promesas incumplidas", promesasIncumplidas);
            ChartRiesgoPendientesJson = SerializarGrafico(riesgo, "Riesgo", "Total");

            DataTable carga = new DataTable();
            carga.Columns.Add("Estado", typeof(string));
            carga.Columns.Add("Total", typeof(int));
            carga.Rows.Add("Por cobrar", serviciosPorCobrar);
            carga.Rows.Add("Cobro hoy", cobrarHoy);
            carga.Rows.Add("Vencidas", facturasVencidas);
            carga.Rows.Add("Pagos hoy", pagosHoy);
            carga.Rows.Add("Alertas", alertas);
            ChartCargaOperativaJson = SerializarGrafico(carga, "Estado", "Total");

            DataTable promesas = new DataTable();
            promesas.Columns.Add("Categoria", typeof(string));
            promesas.Columns.Add("Total", typeof(int));
            promesas.Rows.Add("Promesas hoy", promesasHoy);
            promesas.Rows.Add("Promesas semana", Math.Max(0, promesasSemana - promesasHoy));
            promesas.Rows.Add("Incumplidas", promesasIncumplidas);
            ChartTareasMensajesJson = SerializarGrafico(promesas, "Categoria", "Total");

            DataTable embudo = new DataTable();
            embudo.Columns.Add("Etapa", typeof(string));
            embudo.Columns.Add("Total", typeof(int));
            embudo.Rows.Add("Servicios por cobrar", serviciosPorCobrar);
            embudo.Rows.Add("A cobrar hoy", cobrarHoy);
            embudo.Rows.Add("Vencidas", facturasVencidas);
            embudo.Rows.Add("Promesas", promesasSemana);
            embudo.Rows.Add("Pagos hoy", pagosHoy);
            ChartEmbudoComercialJson = SerializarGrafico(embudo, "Etapa", "Total");

            DataTable resumen = new DataTable();
            resumen.Columns.Add("Indicador", typeof(string));
            resumen.Columns.Add("Total", typeof(int));
            resumen.Rows.Add("Cobro hoy", cobrarHoy);
            resumen.Rows.Add("Vencidas", facturasVencidas);
            resumen.Rows.Add("Promesas", promesasSemana);
            resumen.Rows.Add("Incumplidas", promesasIncumplidas);
            resumen.Rows.Add("Alertas", alertas);
            ChartResumenOperativoJson = SerializarGrafico(resumen, "Indicador", "Total");

            CargarGraficoVentasMensuales();
            CargarGraficoClientesCobranzaPrioritarios();
        }

        void CargarGraficoClientesCobranzaPrioritarios()
        {
            DataTable datos = new DataTable();
            datos.Columns.Add("Cliente", typeof(string));
            datos.Columns.Add("Total", typeof(decimal));
            if (cobranzaDataAccess.EsquemaCobranzaDisponible() && cobranzaDataAccess.VistaCobranzaDisponible())
            {
                try
                {
                    DataTable topClientes = cobranzaDataAccess.ObtenerTopClientesCriticos();
                    foreach (DataRow row in topClientes.Rows)
                    {
                        if (datos.Rows.Count >= 6)
                            break;
                        datos.Rows.Add(Convert.ToString(row["Cliente"]), Convert.ToDecimal(row["SaldoPendiente"]));
                    }
                }
                catch
                {
                }
            }

            try
            {
                if (datos.Rows.Count == 0)
                {
                    sqlMetodos sql = new sqlMetodos();
                    datos = sql.EjecutarConsulta(@"SELECT TOP 6
                            LEFT(ISNULL(CLIENTES.nombreRazonSocial,'Sin cliente'), 34) AS Cliente,
                            ISNULL(SUM(CASE
                                WHEN ISNULL(GTCLIENTESSERVICIOS.total,0) - ISNULL(GTCLIENTESSERVICIOS.anticipo,0) > 0
                                    THEN ISNULL(GTCLIENTESSERVICIOS.total,0) - ISNULL(GTCLIENTESSERVICIOS.anticipo,0)
                                ELSE ISNULL(GTCLIENTESSERVICIOS.total,0)
                            END),0) AS Total
                        " + FiltroBaseCobranzaPendiente() + @"
                        GROUP BY CLIENTES.nombreRazonSocial
                        ORDER BY Total DESC", null).Tables[0];
                }
            }
            catch
            {
            }

            if (datos.Rows.Count == 0)
                datos.Rows.Add("Sin cartera pendiente", 0m);

            ChartServiciosTopJson = SerializarGrafico(datos, "Cliente", "Total");
        }

        void CargarPendientesCobranzaPrioritarios()
        {
            DataTable pendientes = CrearTablaPendientesPrioritarios();
            bool usarModuloCobranza = cobranzaDataAccess.EsquemaCobranzaDisponible() && cobranzaDataAccess.VistaCobranzaDisponible();
            if (usarModuloCobranza)
            {
                AgregarPendientesCobranzaDesdeModulo(pendientes);
            }
            else
            {
                AgregarFacturasCobranzaPrioritarias(pendientes);
                AgregarPromesasCobranzaPrioritarias(pendientes);
            }

            DataView vista = pendientes.DefaultView;
            vista.Sort = "Orden ASC, Dias ASC, Tipo ASC";
            DataTable ordenados = vista.ToTable();
            DataTable principales = ordenados.Clone();
            foreach (DataRow fila in ordenados.AsEnumerable().Take(14))
                principales.ImportRow(fila);

            gridPendientesPrioritarios.DataSource = principales;
            gridPendientesPrioritarios.DataBind();
        }

        void AgregarPendientesCobranzaDesdeModulo(DataTable pendientes)
        {
            try
            {
                DataTable cartera = cobranzaDataAccess.ObtenerCarteraPrioritaria(12);
                foreach (DataRow fila in cartera.Rows)
                {
                    if (pendientes.Rows.Count >= 12)
                        break;

                    DateTime limite = ObtenerFecha(fila["FechaVencimiento"]);
                    int dias = 0;
                    int.TryParse(Convert.ToString(fila["DiasMora"]), out dias);
                    string pendiente = Convert.ToString(fila["NumeroDocumento"]) + " · $ " + Convert.ToDecimal(fila["SaldoPendiente"]).ToString("N2") + " · " + Convert.ToString(fila["MotivoPrioridad"]);
                    string estado = Convert.ToString(fila["NivelPrioridad"]);
                    AgregarPendiente(pendientes, "Cobranza", pendiente, Convert.ToString(fila["Cliente"]), limite, estado, dias);
                }

                DataTable promesas = cobranzaDataAccess.ObtenerPromesas(0, 0, string.Empty);
                foreach (DataRow fila in promesas.Rows)
                {
                    if (pendientes.Rows.Count >= 16)
                        break;

                    DateTime limite = ObtenerFecha(fila["FechaPromesa"]);
                    int dias = (limite.Date - DateTime.Today).Days;
                    string estado = Convert.ToString(fila["Estado"]).ToUpperInvariant() == "INCUMPLIDA" ? "Promesa incumplida" : (dias <= 0 ? "Llamar hoy" : "Seguimiento");
                    AgregarPendiente(pendientes, "Promesa", Convert.ToString(fila["NumeroDocumento"]) + " · " + Convert.ToString(fila["Observacion"]), Convert.ToString(fila["Cliente"]), limite, estado, dias);
                }

                DataTable recordatorios = cobranzaDataAccess.ObtenerRecordatorios(0, 0, "PENDIENTE");
                foreach (DataRow fila in recordatorios.Rows)
                {
                    if (pendientes.Rows.Count >= 20)
                        break;

                    DateTime limite = ObtenerFecha(fila["FechaRecordatorio"]);
                    int dias = (limite.Date - DateTime.Today).Days;
                    string prioridad = fila.Table.Columns.Contains("Prioridad") ? Convert.ToString(fila["Prioridad"]) : string.Empty;
                    string estado = dias < 0 ? "Recordatorio vencido" : dias == 0 ? "Seguimiento hoy" : "Agendado";
                    if (!string.IsNullOrWhiteSpace(prioridad))
                        estado = prioridad + " · " + estado;
                    AgregarPendiente(pendientes, "Recordatorio", Convert.ToString(fila["Asunto"]), Convert.ToString(fila["Responsable"]), limite, estado, dias);
                }
            }
            catch
            {
            }
        }

        void AgregarFacturasCobranzaPrioritarias(DataTable pendientes)
        {
            if (cobranzaDataAccess.EsquemaCobranzaDisponible() && cobranzaDataAccess.VistaCobranzaDisponible())
                return;

            try
            {
                sqlMetodos sql = new sqlMetodos();
                DataTable datos = sql.EjecutarConsulta(@"SELECT TOP 20
                        ISNULL(GTCLIENTESSERVICIOS.proceso,'') AS Proceso,
                        ISNULL(CLIENTES.nombreRazonSocial,'') AS Cliente,
                        ISNULL(GTSERVICIOS.descripcion,'') AS Servicio,
                        ISNULL(GTCLIENTESSERVICIOS.fechaEntrega, GTCLIENTESSERVICIOS.fechaVenta) AS FechaLimite,
                        CASE
                            WHEN ISNULL(GTCLIENTESSERVICIOS.total,0) - ISNULL(GTCLIENTESSERVICIOS.anticipo,0) > 0
                                THEN ISNULL(GTCLIENTESSERVICIOS.total,0) - ISNULL(GTCLIENTESSERVICIOS.anticipo,0)
                            ELSE ISNULL(GTCLIENTESSERVICIOS.total,0)
                        END AS MontoPendiente
                    " + FiltroBaseCobranzaPendiente() + @"
                    ORDER BY
                        CASE
                            WHEN CAST(ISNULL(GTCLIENTESSERVICIOS.fechaEntrega, GTCLIENTESSERVICIOS.fechaVenta) AS date) < CONVERT(date, GETDATE()) THEN 1
                            WHEN CAST(ISNULL(GTCLIENTESSERVICIOS.fechaEntrega, GTCLIENTESSERVICIOS.fechaVenta) AS date) = CONVERT(date, GETDATE()) THEN 2
                            ELSE 3
                        END,
                        ISNULL(GTCLIENTESSERVICIOS.fechaEntrega, GTCLIENTESSERVICIOS.fechaVenta) ASC,
                        MontoPendiente DESC", null).Tables[0];

                foreach (DataRow fila in datos.Rows)
                {
                    DateTime limite = ObtenerFecha(fila["FechaLimite"]);
                    int dias = (limite.Date - DateTime.Today).Days;
                    decimal monto = 0m;
                    decimal.TryParse(Convert.ToString(fila["MontoPendiente"]), out monto);
                    string pendiente = "$ " + monto.ToString("N2") + " · " + Convert.ToString(fila["Servicio"]) + " · Proceso " + Convert.ToString(fila["Proceso"]);
                    string estado = dias < 0 ? "Factura vencida" : dias == 0 ? "Cobrar hoy" : dias <= 7 ? "Llamar esta semana" : "Seguimiento";
                    AgregarPendiente(pendientes, "Cobranza", pendiente, Convert.ToString(fila["Cliente"]), limite, estado, dias);
                }
            }
            catch
            {
            }
        }

        void AgregarPromesasCobranzaPrioritarias(DataTable pendientes)
        {
            if (cobranzaDataAccess.EsquemaCobranzaDisponible() && cobranzaDataAccess.VistaCobranzaDisponible())
                return;

            try
            {
                sqlMetodos sql = new sqlMetodos();
                DataTable datos = sql.EjecutarConsulta(@"SELECT TOP 10
                        tar_asunto AS Asunto,
                        tar_fin AS FechaLimite,
                        ISNULL(u.usu_nombre, '') AS Responsable
                    FROM Tarea t
                    LEFT JOIN Usuario u ON u.usu_secuencial = t.usu_asignado
                    WHERE t.tar_estado NOT IN ('Completada','Eliminado')
                    AND (UPPER(ISNULL(t.tar_asunto,'')) LIKE '%PROMESA%' OR UPPER(ISNULL(t.tar_asunto,'')) LIKE '%PAGO%' OR UPPER(ISNULL(t.tar_descripcion,'')) LIKE '%PROMESA%')
                    ORDER BY t.tar_fin ASC", null).Tables[0];

                foreach (DataRow fila in datos.Rows)
                {
                    DateTime limite = ObtenerFecha(fila["FechaLimite"]);
                    int dias = (limite.Date - DateTime.Today).Days;
                    string estado = dias < 0 ? "Promesa incumplida" : dias == 0 ? "Llamar hoy" : dias <= 7 ? "Llamar esta semana" : "Seguimiento";
                    AgregarPendiente(pendientes, "Promesa", Convert.ToString(fila["Asunto"]), Convert.ToString(fila["Responsable"]), limite, estado, dias);
                }
            }
            catch
            {
            }
        }

        string condicionProcesoUsuario()
        {
            int idUser = ObtenerUserIdSesion();
            int tipoUsuario = ObtenerTipoUsuarioSesion();
            if (EsPerfilGlobal(tipoUsuario))
                return "";
            if (EsPerfilComercial(tipoUsuario))
                return condicionVendedorUsuario("CLIENTES", "GTCLIENTESSERVICIOS", idUser);
            if (tipoUsuario == 5 || tipoUsuario == 8)
                return " AND CLIENTES.idEjecutivoCuenta = " + idUser;
            if (tipoUsuario == 4 || tipoUsuario == 10)
                return " AND (CLIENTES.idEjecutivoCuenta = " + idUser
                    + " OR GTCLIENTESSERVICIOS.asignacionUsuario = " + idUser
                    + " OR GTCLIENTESSERVICIOS.asignacionNovedades = " + idUser
                    + " OR EXISTS (SELECT 1 FROM GTFLUJOESTADO WHERE GTFLUJOESTADO.idServicioFlujo = GTCLIENTESSERVICIOS.sec AND GTFLUJOESTADO.idReceptor = " + idUser + "))";
            if (tipoUsuario == 14 || tipoUsuario == 6 || tipoUsuario == 16)
                return " AND GTCLIENTESSERVICIOS.ESTADO = 'PROCESADO'";
            if (tipoUsuario == 15)
                return " AND (GTCLIENTESSERVICIOS.asignacionUsuario = " + idUser + " OR EXISTS (SELECT 1 FROM GTFLUJOESTADO WHERE GTFLUJOESTADO.idServicioFlujo = GTCLIENTESSERVICIOS.sec AND GTFLUJOESTADO.idReceptor = " + idUser + "))";
            return " AND GTCLIENTESSERVICIOS.asignacionUsuario = " + idUser;
        }
        string condicionClienteUsuario()
        {
            int idUser = ObtenerUserIdSesion();
            int tipoUsuario = ObtenerTipoUsuarioSesion();
            if (EsPerfilGlobal(tipoUsuario) || tipoUsuario == 14 || tipoUsuario == 6 || tipoUsuario == 16)
                return "";
            if (EsPerfilComercial(tipoUsuario))
                return " AND (CLIENTES.idVendedor = " + idUser + " OR CLIENTES.idVendedor IN (SELECT sec FROM VENDEDOR WHERE idUsuario = " + idUser + "))";
            if (tipoUsuario == 5 || tipoUsuario == 8 || tipoUsuario == 4 || tipoUsuario == 10)
                return " AND CLIENTES.idEjecutivoCuenta = " + idUser;
            return "";
        }
        int contarSql(string consulta)
        {
            try
            {
                sqlMetodos sql = new sqlMetodos();
                return v.validaNumInt(sql.EjecutarConsulta(consulta, null).Tables[0].Rows[0][0].ToString());
            }
            catch
            {
                return 0;
            }
        }
        decimal sumarSql(string consulta)
        {
            try
            {
                sqlMetodos sql = new sqlMetodos();
                return v.validaNum(sql.EjecutarConsulta(consulta, null).Tables[0].Rows[0][0].ToString());
            }
            catch
            {
                return 0;
            }
        }
        void CargarAnuncios()
        {
            int idUser = ObtenerUserIdSesion();
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                SqlDataAdapter da = new SqlDataAdapter(@"SELECT TOP 30 Mensaje, FechaEnvio, origen,
                    (SELECT usu_nombre FROM Usuario WHERE usu_secuencial = RemitenteID) AS remitente
                    FROM Mensajes
                    WHERE DestinatarioID = @idUser AND origen IN ('ANUNCIO','VENTAS','FLUJO')
                    ORDER BY FechaEnvio DESC, MensajeID DESC", conn);
                da.SelectCommand.Parameters.AddWithValue("@idUser", idUser);
                da.Fill(dt);
            }
            rptAnuncios.DataSource = dt;
            rptAnuncios.DataBind();
            LlenarComboUsuariosTodos(ddlAnuncioUsuario);
        }

        protected void btnCerrarHis_Click(object sender, EventArgs e)
        {
            string script = "";
            if (lblTipo .Text == "VENTAS") { 
            script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            }
            else { 
            script = "function f(){$find(\"" + RadWindow4.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            }
        }
    }
}

