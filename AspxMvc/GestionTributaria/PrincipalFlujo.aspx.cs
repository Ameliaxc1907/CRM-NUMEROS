using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class PrincipalFlujo : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected VentasBaja bandejaBajas;
        private bool? permisoBajas;
        private bool PuedeConsultarBajas()
        {
            if (!permisoBajas.HasValue)
                permisoBajas = BajaServicioAutorizacionService.PuedeGestionarVentasBaja(
                    v.validaNumInt(Convert.ToString(Session["userId"])));
            return permisoBajas.Value;
        }
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            try
            {
                ConfigurarVistaGestiones();
                if (Clases.AccesoAdministrador.Actual)
                {
                    SqlAsignacion.SelectCommand = Clases.AccesoAdministrador.ConsultaUsuariosActivos;
                    SqlComercial.SelectCommand = Clases.AccesoAdministrador.ConsultaUsuariosActivos;
                }
                if (!IsPostBack)
                {
                    CargarFiltrosBusqueda();
                    if (PuedeConsultarBajas())
                        ddlFiltroEstado.Items.Add(new ListItem("Servicios dados de baja", "BAJAS"));
                    RestaurarFiltrosDesdeSesion();
                }
                if (PuedeConsultarBajas() && ddlFiltroEstado.Items.FindByValue("BAJAS") == null)
                    ddlFiltroEstado.Items.Add(new ListItem("Servicios dados de baja", "BAJAS"));
                if (PuedeConsultarBajas() && EsModoGestiones())
                {
                    foreach (ListItem estado in ddlFiltroEstado.Items.Cast<ListItem>().ToList())
                        if (estado.Value != "0" && estado.Value != "BAJAS") ddlFiltroEstado.Items.Remove(estado);
                }
                if (!PuedeConsultarBajas())
                    ddlFiltroEstado.Items.Remove(ddlFiltroEstado.Items.FindByValue("BAJAS"));
            }
            catch
            {
            }
        }

        private void CargarFiltrosBusqueda()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();

            // 1. Estados de Proceso
            try
            {
                DataTable dtEstados = ObtenerPrimeraTabla(sql.EjecutarConsulta(
                    "SELECT [idEstadoProc], CASE [idEstadoProc] WHEN 3 THEN 'SERVICIO AL CLIENTE' WHEN 7 THEN 'COMERCIAL' WHEN 11 THEN 'COBRANZA' ELSE [descripcion] END AS descripcion FROM [gtestadoproceso] WHERE estado = 'true' AND [idEstadoProc] IN (1,2,3,6,7,11) ORDER BY idEstadoProc", null));
                if (ddlFiltroEstado != null)
                {
                    ddlFiltroEstado.Items.Clear();
                    ddlFiltroEstado.Items.Add(new ListItem("-- Todos --", "0"));
                    if (dtEstados != null && dtEstados.Rows.Count > 0)
                    {
                        foreach (DataRow row in dtEstados.Rows)
                        {
                            ddlFiltroEstado.Items.Add(new ListItem(Convert.ToString(row["descripcion"]), Convert.ToString(row["idEstadoProc"])));
                        }
                    }
                }
            }
            catch { }

            // 2. Gestión tomada por (Responsables)
            try
            {
                string cmdResp = Clases.AccesoAdministrador.Actual
                    ? Clases.AccesoAdministrador.ConsultaUsuariosActivos
                    : "SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A' and tipoUsuario IN (4, 10) ORDER BY usu_nombre";
                DataTable dtResp = ObtenerPrimeraTabla(sql.EjecutarConsulta(cmdResp, null));
                if (ddlFiltroResponsable != null)
                {
                    ddlFiltroResponsable.Items.Clear();
                    ddlFiltroResponsable.Items.Add(new ListItem("-- Todos --", "0"));
                    if (dtResp != null && dtResp.Rows.Count > 0)
                    {
                        foreach (DataRow row in dtResp.Rows)
                        {
                            ddlFiltroResponsable.Items.Add(new ListItem(Convert.ToString(row["usu_nombre"]), Convert.ToString(row["usu_secuencial"])));
                        }
                    }
                }
            }
            catch { }

            // 3. Servicios
            try
            {
                DataTable dtServ = ObtenerPrimeraTabla(sql.EjecutarConsulta(
                    "SELECT [idServicio], [descripcion] FROM [GTSERVICIOS] WHERE [idServicio] NOT IN (60,61,66,67,68,69) ORDER BY [descripcion]", null));
                if (ddlFiltroServicio != null)
                {
                    ddlFiltroServicio.Items.Clear();
                    ddlFiltroServicio.Items.Add(new ListItem("-- Todos --", "0"));
                    if (dtServ != null && dtServ.Rows.Count > 0)
                    {
                        foreach (DataRow row in dtServ.Rows)
                        {
                            ddlFiltroServicio.Items.Add(new ListItem(Convert.ToString(row["descripcion"]), Convert.ToString(row["idServicio"])));
                        }
                    }
                }
            }
            catch { }
        }

        protected void txtNombreC_DataSourceSelect1(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            if (cbx_opcion.SelectedValue == "N")
            {
                string filtro = "%" + e.FilterString.Trim();
                filtro = filtro.Replace(" ", "%");
                filtro = filtro + "%";
                SqlDataSource1.SelectCommand = "SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES] where nombreRazonSocial like '" + filtro + "' and estado = 'A'";
            }
            else
            {
                SqlDataSource1.SelectCommand = "SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES] where numeroIdentificacion like '%" + e.FilterString + "%' and estado = 'A'";
            }
        }

        protected void txtNombreC_EntryAdded1(object sender, AutoCompleteEntryEventArgs e)
        {
            RadGrid1.CurrentPageIndex = 0;
            RadGrid1.Rebind();
        }
        bool EsPerfilGlobal(int tipoUsuario)
        {
            return tipoUsuario == 1 || tipoUsuario == 7 || tipoUsuario == 13;
        }
        bool PuedeAsignarVentasAnalisis()
        {
            int perfil = v.validaNumInt(Convert.ToString(Session["tipouser"]));
            // USUARIOTIPO: 4 = Coordinador de Análisis; 10 = Analista.
            return perfil == 1 || perfil == 4;
        }

        protected override void OnPreRender(EventArgs e)
        {
            bool bajas = PuedeConsultarBajas() && ddlFiltroEstado.SelectedValue == "BAJAS";
            bandejaBajas.Visible = bajas;
            RadGrid1.Visible = !bajas;
            if (PuedeConsultarBajas()) filtroEstadoContainer.Visible = true;
            bandejaBajas.Cliente = txtNombreC.Entries.Count > 0 ? txtNombreC.Entries[0].Text : txtNombreC.Text;
            bandejaBajas.Proceso = txtFiltroProceso.Text;
            bandejaBajas.ServicioId = v.validaNumInt(ddlFiltroServicio.SelectedValue);
            bandejaBajas.FechaDesde = dtpFechaDesde.SelectedDate;
            bandejaBajas.FechaHasta = dtpFechaHasta.SelectedDate;
            base.OnPreRender(e);
            var colAsig = RadGrid1.MasterTableView.GetColumnSafe("ASIGNACION");
            if (colAsig != null) colAsig.Display = PuedeAsignarVentasAnalisis() && !EsModoGestiones();
        }

        bool EsPerfilComercial(int tipoUsuario)
        {
            return tipoUsuario == 2 || tipoUsuario == 3;
        }
        bool EsPerfilAnalisis(int tipoUsuario)
        {
            return tipoUsuario == 4 || tipoUsuario == 10;
        }
        string ObtenerBandejaGestionesSolicitada()
        {
            string bandeja = Request.QueryString["gestiones"];
            bandeja = (bandeja ?? string.Empty).Trim().ToUpperInvariant();
            if (bandeja.Length == 0 && Request.QueryString["devueltos"] == "1"
                && Convert.ToString(Session["tipouser"]) != "1")
                return ObtenerBandejaSegunUsuario();
            return bandeja == "ASIGNADA" ? ObtenerBandejaSegunUsuario() : bandeja;
        }
        string ObtenerBandejaSegunUsuario()
        {
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            if (EsPerfilGlobal(tipoUsuario))
            {
                string modulo = Convert.ToString(Session["modulo"]).ToUpperInvariant();
                if (modulo.Contains("EXPERTICIA")) return "SERVICIO_CLIENTE";
                if (modulo.Contains("ANALISIS")) return "ANALISIS";
                if (modulo.Contains("COMERCIAL")) return "COMERCIAL";
                if (modulo.Contains("COBRANZA")) return "COBRANZA";
            }
            if (tipoUsuario == 1)
                return "TODAS";
            if (EsPerfilComercial(tipoUsuario))
                return "COMERCIAL";
            if (tipoUsuario == 5 || tipoUsuario == 8)
                return "SERVICIO_CLIENTE";
            if (tipoUsuario == 14)
                return "COBRANZA";
            if (EsPerfilAnalisis(tipoUsuario))
                return "ANALISIS";

            // Los perfiles globales conservan la bandeja histórica de Servicio al Cliente.
            return EsPerfilGlobal(tipoUsuario) ? "SERVICIO_CLIENTE" : string.Empty;
        }
        bool EsModoGestiones()
        {
            string bandeja = ObtenerBandejaGestionesSolicitada();
            return bandeja == "TODAS" || bandeja == "COMERCIAL" || bandeja == "SERVICIO_CLIENTE" || bandeja == "COBRANZA" || bandeja == "ANALISIS";
        }
        bool EsBandejaTodasDevoluciones()
        {
            return Convert.ToString(Session["tipouser"]) == "1" && ObtenerBandejaGestionesSolicitada() == "TODAS";
        }

        protected bool EsVistaServicioCliente()
        {
            int perfil = v.validaNumInt(Convert.ToString(Session["tipouser"]));
            return ObtenerEstadoBandejaGestiones(perfil) == 3
                || (!EsModoGestiones() && Request.QueryString["devueltos"] != "1"
                    && v.validaNumInt(Request.QueryString["servicio"]) > 0
                    && (EsPerfilGlobal(perfil) || perfil == 5 || perfil == 8)
                    && Convert.ToString(Session["modulo"]).ToUpperInvariant().Contains("EXPERTICIA"));
        }
        string CondicionTodasDevoluciones()
        {
            return HistorialDevueltasService.FiltroBandeja("GTCLIENTESSERVICIOS", 0, 0, true);
        }
        int ObtenerEstadoBandejaGestiones(int tipoUsuario)
        {
            string bandeja = ObtenerBandejaGestionesSolicitada();
            bool global = EsPerfilGlobal(tipoUsuario);
            if (bandeja == "COMERCIAL" && (global || EsPerfilComercial(tipoUsuario)))
                return 7;
            if (bandeja == "SERVICIO_CLIENTE" && (global || tipoUsuario == 5 || tipoUsuario == 8))
                return 3;
            if (bandeja == "COBRANZA" && (global || tipoUsuario == 14))
                return 11;
            if (bandeja == "ANALISIS" && (global || EsPerfilAnalisis(tipoUsuario)))
                return 6;
            return 0;
        }
        void ConfigurarVistaGestiones()
        {
            bool modoGestiones = EsModoGestiones();
            bool todasDevoluciones = EsBandejaTodasDevoluciones();
            bool soloDevueltos = string.Equals(Request.QueryString["devueltos"], "1", StringComparison.OrdinalIgnoreCase);

            var colDevolucion = RadGrid1.MasterTableView.GetColumnSafe("devolucionGestion"); if (colDevolucion != null) colDevolucion.HeaderText = "DEVOLUCIÓN";
            var colSolicitud = RadGrid1.MasterTableView.GetColumnSafe("SOLICITUDGESTION"); if (colSolicitud != null) colSolicitud.Display = modoGestiones || soloDevueltos || (ddlFiltroEstado != null && ddlFiltroEstado.SelectedValue == "6");
            var colDestino = RadGrid1.MasterTableView.GetColumnSafe("DESTINODEVOLUCION"); if (colDestino != null) colDestino.Display = todasDevoluciones;

            if (RadGrid1.MasterTableView.GetColumnSafe("FECHADECLARACIONSRI") != null)
            {
                RadGrid1.MasterTableView.GetColumnSafe("FECHADECLARACIONSRI").Display = true;
                RadGrid1.MasterTableView.GetColumnSafe("FECHADECLARACIONSRI").HeaderText = "FECHA DECLARACIÓN";
                RadGrid1.MasterTableView.GetColumnSafe("FECHADECLARACIONSRI").HeaderStyle.Wrap = true;
                RadGrid1.MasterTableView.GetColumnSafe("FECHADECLARACIONSRI").ItemStyle.Wrap = false;
            }

            if (soloDevueltos)
            {
                lblFlujoEstado.Text = "Mostrando casos devueltos";
                lblFlujoEstado.CssClass = "status-badge status-badge--warning";
            }

            if (!modoGestiones)
            {
                if (EsVistaServicioCliente())
                {
                    lblFlujoTitulo.Text = "GESTIÓN DE SERVICIO AL CLIENTE";
                    var colEstado = RadGrid1.MasterTableView.GetColumnSafe("ESTADOPROC"); if (colEstado != null) colEstado.Display = true;
                }
                var colAsigAnalisis = RadGrid1.MasterTableView.GetColumnSafe("ASIGNACION"); if (colAsigAnalisis != null) colAsigAnalisis.Display = PuedeAsignarVentasAnalisis();
                RadGrid1.CssClass += " analysis-grid";
                return;
            }

            string[] columnasSoloFlujo =
            {
                "ejecutivoCuenta", "DIASTRANSCURRIDOS", "IDCLIENTE",
                "aprobacionCotizacion", "btnMensaje", "ASIGNACION", "tramiteCol"
            };
            foreach (string nombreColumna in columnasSoloFlujo)
            {
                var col = RadGrid1.MasterTableView.GetColumnSafe(nombreColumna);
                if (col != null) col.Display = false;
            }
            var colEstadoProc = RadGrid1.MasterTableView.GetColumnSafe("ESTADOPROC");
            if (colEstadoProc != null) colEstadoProc.Display = EsVistaServicioCliente();

            RadGrid1.CssClass += " management-grid";

            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            int estado = ObtenerEstadoBandejaGestiones(tipoUsuario);
            string nombreBandeja = estado == 7 ? "Comercial"
                : estado == 3 ? "Servicio al Cliente"
                : estado == 11 ? "Cobranza"
                : "Análisis";

            Page.Title = "Gestiones devueltas";
            lblFlujoSubtitulo.Text = todasDevoluciones ? "Todas las áreas" : "Gestión " + nombreBandeja;
            lblFlujoTitulo.Text = "VENTAS DEVUELTAS";
            lblFlujoEstado.Text = todasDevoluciones || estado > 0 ? "Ventas devueltas para gestión" : "Bandeja no disponible";
            pnlAvisoGestiones.Visible = true;
            lblAvisoGestiones.Text = todasDevoluciones
                ? "Consulta de todas las ventas devueltas entre Comercial, Análisis, Servicio al Cliente y Cobranza, sin restricción por destinatario. El historial completo está disponible en Historial Devueltas."
                : estado > 0
                ? "Aquí se muestran únicamente las ventas devueltas a "
                    + nombreBandeja
                    + ". Revise la solicitud, realice la gestión y retórnela al área de origen o reenvíela al área que corresponda."
                : "Su perfil no tiene acceso a esta bandeja de gestiones.";
            filtroEstadoContainer.Visible = false;
        }
        string condicionVendedorUsuario(string aliasClientes, string aliasServicio, int idUser)
        {
            return " and (" + aliasClientes + ".idVendedor = " + idUser
                + " or " + aliasClientes + ".idVendedor in (select sec from VENDEDOR where idUsuario = " + idUser + ")"
                + " or " + aliasServicio + ".idUser = " + idUser
                + " or " + aliasServicio + ".idVendedor1 = " + idUser
                + " or " + aliasServicio + ".idVendedor1 in (select sec from VENDEDOR where idUsuario = " + idUser + "))";
        }
        string selectVendedorNormalizado()
        {
            return "COALESCE(VENDEDOR.nombre, UsuarioVendedor.usu_nombre, '') AS VENDEDOR";
        }
        string joinVendedorNormalizado()
        {
            return " LEFT OUTER JOIN VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec OR GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.idUsuario"
                + " LEFT OUTER JOIN Usuario UsuarioVendedor ON GTCLIENTESSERVICIOS.idVendedor1 = UsuarioVendedor.usu_secuencial ";
        }
        bool UsuarioPuedeVerTodoEnFlujo(int tipoUsuario)
        {
            return EsPerfilGlobal(tipoUsuario);
        }
        string CondicionFlujoPorUsuario(int tipoUsuario, int idUser)
        {
            if (EsModoGestiones()) return string.Empty;
            if (UsuarioPuedeVerTodoEnFlujo(tipoUsuario))
                return "";
            if (EsPerfilComercial(tipoUsuario))
            {
                if (EsModoGestiones() && ObtenerBandejaGestionesSolicitada() == "COMERCIAL")
                    return " and EXISTS (SELECT 1 FROM GTFLUJOESTADO WHERE GTFLUJOESTADO.idServicioFlujo = GTCLIENTESSERVICIOS.sec"
                        + " AND GTFLUJOESTADO.idReceptor = " + idUser
                        + " AND GTFLUJOESTADO.origen = 'FLUJO' AND GTFLUJOESTADO.estado = 'PENDIENTE'"
                        + " AND ISNULL(GTFLUJOESTADO.atendido,0) = 0)";
                return " and (" + condicionVendedorUsuario("CLIENTES", "GTCLIENTESSERVICIOS", idUser).Substring(5)
                    + " or EXISTS (SELECT 1 FROM GTFLUJOESTADO WHERE GTFLUJOESTADO.idServicioFlujo = GTCLIENTESSERVICIOS.sec AND GTFLUJOESTADO.idReceptor = " + idUser + "))";
            }
            if (tipoUsuario == 5 || tipoUsuario == 8)
                return " and (GTCLIENTESSERVICIOS.asignacionUsuario = " + idUser + " or CLIENTES.idEjecutivoCuenta = " + idUser
                    + " or EXISTS (SELECT 1 FROM GTFLUJOESTADO WHERE GTFLUJOESTADO.idServicioFlujo = GTCLIENTESSERVICIOS.sec AND GTFLUJOESTADO.idReceptor = " + idUser + "))";
            if (tipoUsuario == 4)
                return "";
            if (tipoUsuario == 10)
                return " and GTCLIENTESSERVICIOS.asignacionUsuario = " + idUser;
            if (tipoUsuario == 14 || tipoUsuario == 6 || tipoUsuario == 16)
                return " and GTCLIENTESSERVICIOS.ESTADO = 'PROCESADO'";
            if (tipoUsuario == 15)
                return " and (GTCLIENTESSERVICIOS.asignacionUsuario = " + idUser
                    + " or EXISTS (SELECT 1 FROM GTFLUJOESTADO WHERE GTFLUJOESTADO.idServicioFlujo = GTCLIENTESSERVICIOS.sec AND GTFLUJOESTADO.idReceptor = " + idUser + "))";
            return " and (GTCLIENTESSERVICIOS.asignacionUsuario = " + idUser
                + " or EXISTS (SELECT 1 FROM GTFLUJOESTADO WHERE GTFLUJOESTADO.idServicioFlujo = GTCLIENTESSERVICIOS.sec AND GTFLUJOESTADO.idReceptor = " + idUser + "))";
        }
        DataTable ObtenerPrimeraTabla(DataSet ds)
        {
            return ds != null && ds.Tables.Count > 0 ? ds.Tables[0] : new DataTable();
        }
        DataTable ObtenerPrimeraTabla(DataTable dt)
        {
            return dt ?? new DataTable();
        }
        string FiltroEstadoAprobadoFlujo()
        {
            return "estadoAprobado IN ('APROBADO','PENDIENTE','Pendiente Aprobación','Pendiente AprobaciÃ³n','Pendiente AprobaciÃƒÂ³n','Pendiente AprobaciÃƒÆ’Ã‚Â³n')";
        }
        string ObtenerConsultaCargaGrid(string cond)
        {
            //return "SELECT  proceso as PROCESO," + selectVendedorNormalizado() + ",CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.codCliente as IDCLIENTE, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,GTCLIENTESSERVICIOS.IdCliente as Id,estadoProceso,observacionAnalisis,fechaObsAnalisis,asignacionUsuario,asignacionNovedades,GTCLIENTESSERVICIOS.anio,GTCLIENTESSERVICIOS.mes,GTCLIENTESSERVICIOS.anioHasta,GTCLIENTESSERVICIOS.mesHasta,"
            //       + " ISNULL((SELECT TOP(1) MENSAJEEMISOR FROM GTFLUJOESTADO WHERE IDSERVICIOFLUJO = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC),'') AS MENSAJE,ISNULL((SELECT TOP(1) MENSAJERECEPTOR FROM GTFLUJOESTADO WHERE IDSERVICIOFLUJO = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC),'') AS MENSAJERECEPTOR,(select usu_nombre from usuario where usu_secuencial = CLIENTES.idEjecutivoCuenta) AS ejecutivoCuenta,(select TOP(1) CONVERT(varchar(10),fechaEmisor,103) + ' ' + CONVERT(varchar(8),fechaEmisor,108) as "
            //       + " fechaEmisor from gtFlujoEstado where idServicioFlujo = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC) as fechaMensajeEnvio,(select TOP(1) CONVERT(varchar(10),fechaReceptor,103) + ' ' + CONVERT(varchar(8),fechaReceptor,108) as fechaReceptor from gtFlujoEstado where idServicioFlujo = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC) as fechaMensajeReceptor, fechaAnalisis,CLIENTES.idEjecutivoCuenta FROM     GTCLIENTESSERVICIOS INNER JOIN"
            //       + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
            //       + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente "
            //       + joinVendedorNormalizado()
            //       + " where " + FiltroEstadoAprobadoFlujo() + " AND estadoProceso <> 1 " + cond + " order by fechaVenta desc";

            return "SET ARITHABORT ON; WITH ValoresCliente AS ("
    + " SELECT VS.idCliente, SUM(CASE WHEN ISNULL(VS.total,0) > 0 THEN VS.total"
    + " WHEN ISNULL(VS.valor,0) > 0 THEN VS.valor ELSE ISNULL(VS.Tarifa,0) END) AS ValorCliente"
    + " FROM GTCLIENTESSERVICIOS VS"
    + " WHERE UPPER(LTRIM(RTRIM(ISNULL(VS.estado,'')))) = 'PROCESADO'"
    + " AND ISNULL(VS.estadoEliminado,'NO') <> 'SI' AND ISNULL(VS.estadoProceso,0) <> 1"
    + " GROUP BY VS.idCliente),"
    + " PrioridadCliente AS (SELECT idCliente,ValorCliente,"
    + " PERCENT_RANK() OVER (ORDER BY ValorCliente) AS PercentilValor FROM ValoresCliente)"
    + " SELECT "
   + " proceso as PROCESO,"
    + " " + selectVendedorNormalizado() + ","
    + " CONVERT(varchar, fechaVenta, 103) as fechaVenta,"
    + " CONVERT(varchar, fechaEntrega, 103) as fechaEntrega,"
    + " datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,"
    + " GTCLIENTESSERVICIOS.SEC AS COD,"
    + " CLIENTES.codCliente as IDCLIENTE,"
    + " CLIENTES.nombreRazonSocial as CLIENTE,"
    + " COALESCE(NULLIF(LTRIM(RTRIM(CLIENTES.celular)), ''), NULLIF(LTRIM(RTRIM(CLIENTES.telefonoConvencional)), ''), NULLIF(LTRIM(RTRIM(CLIENTES.telefonoOfi)), ''), '') AS TELEFONO,"
    + " COALESCE(NULLIF(LTRIM(RTRIM(CLIENTES.correo)), ''), NULLIF(LTRIM(RTRIM(CLIENTES.emailOfi)), ''), '') AS CORREO,"
    + " ISNULL(CLIENTES.fechaDeclaracionSRI, '') AS FECHADECLARACIONSRI,"
    + " ISNULL(PC.ValorCliente,0) AS VALORCLIENTE,"
    + " CASE WHEN ISNULL(PC.PercentilValor,0) >= 0.90 THEN 'CRITICO'"
    + " WHEN ISNULL(PC.PercentilValor,0) >= 0.75 THEN 'ALTO'"
    + " WHEN ISNULL(PC.PercentilValor,0) >= 0.50 THEN 'MEDIO' ELSE 'BAJO' END AS PRIORIDADVALOR,"
    + " GTSERVICIOS.descripcion AS SERVICIO, "
    + " DETALLE,"
    + " ESPECIFICACIONES,"
    + " OBSERVACION,"
    + " GTCLIENTESSERVICIOS.IdCliente as Id,"
    + " GTCLIENTESSERVICIOS.estado AS ESTADOREGISTRO,"
    + " GTCLIENTESSERVICIOS.estadoAprobado AS ESTADOAPROBACION,"
    + " GTCLIENTESSERVICIOS.aprobacion AS APROBACIONREGISTRO,"
    + " ISNULL(GTCLIENTESSERVICIOS.vendido,0) AS VENDIDO,"
    + " GTCLIENTESSERVICIOS.NumCotizacion AS NUMCOTIZACION,"
    + " estadoProceso,"
    + " CASE WHEN estadoProceso IN (2,6) THEN N'Análisis' WHEN estadoProceso=7 THEN N'Comercial'"
    + " WHEN estadoProceso IN (3,10) THEN N'Servicio al Cliente' WHEN estadoProceso=11 THEN N'Cobranza' ELSE '' END AS DESTINODEVOLUCION,"
    + " observacionAnalisis,"
    + " COALESCE(NULLIF(SolicitudActual.mensajeEmisor,''),NULLIF(UltHist.Motivo,''),NULLIF(observacionAnalisis,''),'Sin solicitud registrada') AS SOLICITUDGESTION,"
    + " ISNULL(SolicitudActual.remitente, ISNULL(UltHist.UsuarioNombre, 'Sistema')) AS SOLICITUDREMITENTE,"
    + " ISNULL(SolicitudActual.perfil, ISNULL(UltHist.PerfilNombre, '')) AS SOLICITUDPERFIL,"
    + " COALESCE(SolicitudActual.fechaEmisor, UltHist.Fecha) AS SOLICITUDFECHA,"
    + " fechaObsAnalisis,"
    + " asignacionUsuario,"
    + " asignacionNovedades,"
    + " GTCLIENTESSERVICIOS.anio,"
    + " GTCLIENTESSERVICIOS.mes,"
    + " GTCLIENTESSERVICIOS.anioHasta,"
    + " GTCLIENTESSERVICIOS.mesHasta, "
    + " ISNULL((SELECT TOP(1) MENSAJEEMISOR FROM GTFLUJOESTADO WHERE IDSERVICIOFLUJO = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC),'') AS MENSAJE,"
   + "  ISNULL((SELECT TOP(1) MENSAJERECEPTOR FROM GTFLUJOESTADO WHERE IDSERVICIOFLUJO = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC),'') AS MENSAJERECEPTOR,"
   + "  (select usu_nombre from usuario where usu_secuencial = CLIENTES.idEjecutivoCuenta) AS ejecutivoCuenta,"
            + " (select TOP(1) CONVERT(varchar(10), CAST(fechaEmisor AS DATETIME), 103) + ' ' + CONVERT(varchar(8), CAST(fechaEmisor AS DATETIME), 108)"
     + " from gtFlujoEstado where idServicioFlujo = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO'"
     + " ORDER BY GTFLUJOESTADO.SEC DESC) as fechaMensajeEnvio,"
            + " (select TOP(1) CONVERT(varchar(10), CAST(fechaReceptor AS DATETIME), 103) + ' ' + CONVERT(varchar(8), CAST(fechaReceptor AS DATETIME), 108)"
     + " from gtFlujoEstado where idServicioFlujo = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO'"
     + " ORDER BY GTFLUJOESTADO.SEC DESC) as fechaMensajeReceptor, "
    + " fechaAnalisis,"
    + " CLIENTES.idEjecutivoCuenta,"
    + " ISNULL((SELECT U.usu_nombre FROM Usuario U WHERE U.usu_secuencial = GTCLIENTESSERVICIOS.asignacionUsuario),'') AS ANALISTAASIGNADO,"
    + " ISNULL((SELECT TOP(1) H.AreaOrigen FROM VentasDevueltasHistorial H WHERE H.VentaId=GTCLIENTESSERVICIOS.sec AND H.Movimiento IN ('DEVOLUCION','RETORNO') AND H.AreaOrigen<>H.AreaDestino AND H.AreaDestino IN (N'Comercial',N'Análisis',N'Servicio al Cliente',N'Cobranza') ORDER BY H.Id DESC),'') AS DEPARTAMENTOORIGEN"
+ " FROM GTCLIENTESSERVICIOS"
+ " INNER JOIN GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio"
+ " INNER JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente"
+ " LEFT OUTER JOIN PrioridadCliente PC ON PC.idCliente = GTCLIENTESSERVICIOS.idCliente"
+ " LEFT OUTER JOIN VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec OR GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.idUsuario"
+ " LEFT OUTER JOIN Usuario UsuarioVendedor ON GTCLIENTESSERVICIOS.idVendedor1 = UsuarioVendedor.usu_secuencial"
+ " OUTER APPLY (SELECT TOP(1) FE.mensajeEmisor, FE.fechaEmisor, U.usu_nombre AS remitente, UT.descripcion AS perfil"
+ " FROM GTFLUJOESTADO FE LEFT JOIN Usuario U ON U.usu_secuencial = FE.idEmisor"
+ " LEFT JOIN USUARIOTIPO UT ON UT.idTipoUsuario = U.tipoUsuario"
+ " WHERE FE.idServicioFlujo = GTCLIENTESSERVICIOS.sec AND FE.origen = 'FLUJO'"
+ " AND FE.estado = 'PENDIENTE' AND ISNULL(FE.atendido,0) = 0 ORDER BY FE.sec DESC) SolicitudActual"
+ " OUTER APPLY (SELECT TOP(1) H.Motivo, H.UsuarioNombre, H.PerfilNombre, H.Fecha"
+ " FROM VentasDevueltasHistorial H WHERE H.VentaId = GTCLIENTESSERVICIOS.sec AND H.Movimiento IN ('DEVOLUCION','RETORNO') ORDER BY H.Id DESC) UltHist"
 + " WHERE UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.estado,'')))) = 'PROCESADO'"
 + " AND ISNULL(GTCLIENTESSERVICIOS.estadoEliminado,'NO') <> 'SI'"
  + " AND NOT EXISTS(SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES O WHERE O.VentaId=GTCLIENTESSERVICIOS.sec)"
  + " " + cond
  + " ORDER BY GTCLIENTESSERVICIOS.sec DESC";

        }
        protected void RadGrid1_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            if (ddlFiltroEstado.SelectedValue == "BAJAS")
            {
                RadGrid1.DataSource = new DataTable();
                GuardarFiltrosEnSesion();
                return;
            }
            try
            {
                int idCli = 0;
            try
            {
                if (txtNombreC.Entries.Count > 0)
                {
                    idCli = v.validaNumInt(txtNombreC.Entries[0].Value);
                }
            }
            catch
            {
            }

            int idUser = Session["userId"] != null ? v.validaNumInt(Session["userId"].ToString()) : 0;
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            string cond = "";
            if (idCli > 0)
            {
                cond = " and GTCLIENTESSERVICIOS.idCliente = " + idCli + "";
            }
            else
            {
                string nombreFiltro = Clases.FiltrosAutomaticos.Texto(this, txtNombreC, txtNombreC.Text).Trim().Replace("'", "''");
                if (nombreFiltro.Length > 0)
                    cond += " and (CLIENTES.nombreRazonSocial LIKE '%" + nombreFiltro + "%' OR CLIENTES.numeroIdentificacion LIKE '%" + nombreFiltro + "%')";
            }

            int idServicioDashboard = v.validaNumInt(Request.QueryString["servicio"]);
            if (idServicioDashboard > 0)
            {
                cond += " and GTCLIENTESSERVICIOS.sec = " + idServicioDashboard;
            }

            if (!string.IsNullOrEmpty(txtFiltroProceso.Text.Trim()))
            {
                cond += " and GTCLIENTESSERVICIOS.proceso like '%" + txtFiltroProceso.Text.Trim().Replace("'", "''") + "%'";
            }

            bool soloDevueltos = string.Equals(Request.QueryString["devueltos"], "1", StringComparison.OrdinalIgnoreCase);
            int estadoGestiones = ObtenerEstadoBandejaGestiones(tipoUsuario);

            if (EsBandejaTodasDevoluciones())
            {
                cond += CondicionTodasDevoluciones();
            }
            else if (soloDevueltos || EsModoGestiones())
            {
                int estadoObjetivo = EsModoGestiones() ? estadoGestiones : 6;
                cond += estadoObjetivo > 0
                    ? HistorialDevueltasService.FiltroBandeja("GTCLIENTESSERVICIOS", estadoObjetivo, idUser, EsPerfilGlobal(tipoUsuario))
                    : " AND 1=0";
            }
            else if (EsVistaServicioCliente())
            {
                cond += " AND GTCLIENTESSERVICIOS.estadoProceso IN (3,10)";
            }
            else
            {
                // Estos servicios conservan su bandeja propia aunque una devolución los sitúe en Análisis.
                cond += " AND LTRIM(RTRIM(ISNULL(GTSERVICIOS.descripcion,''))) COLLATE Latin1_General_CI_AI NOT IN ('FACTURACION ELECTRONICA','PAQUETE DE FACTURACION','FIRMA ELECTRONICA')";
                if (ddlFiltroEstado.SelectedValue == "0" || string.IsNullOrEmpty(ddlFiltroEstado.SelectedValue))
                    cond += " and ISNULL(GTCLIENTESSERVICIOS.estadoProceso,0) NOT IN (1,3,7,10,11)";
                else
                    cond += " and GTCLIENTESSERVICIOS.estadoProceso = " + v.validaNumInt(ddlFiltroEstado.SelectedValue) + "";
            }

            if (ddlFiltroResponsable.SelectedValue != "0" && !string.IsNullOrEmpty(ddlFiltroResponsable.SelectedValue))
            {
                cond += " and GTCLIENTESSERVICIOS.asignacionUsuario = " + v.validaNumInt(ddlFiltroResponsable.SelectedValue) + "";
            }

            if (ddlFiltroServicio.SelectedValue != "0" && !string.IsNullOrEmpty(ddlFiltroServicio.SelectedValue))
            {
                cond += " and GTCLIENTESSERVICIOS.idServicio = " + v.validaNumInt(ddlFiltroServicio.SelectedValue) + "";
            }

            if (dtpFechaDesde.SelectedDate != null)
            {
                cond += " and GTCLIENTESSERVICIOS.fechaVenta >= '" + dtpFechaDesde.SelectedDate.Value.ToString("yyyyMMdd") + "'";
            }

            if (dtpFechaHasta.SelectedDate != null)
            {
                cond += " and GTCLIENTESSERVICIOS.fechaVenta <= '" + dtpFechaHasta.SelectedDate.Value.ToString("yyyyMMdd") + " 23:59:59'";
            }

            cond += CondicionFlujoPorUsuario(tipoUsuario, idUser);

                DataTable dt = new DataTable();
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                dt = ObtenerPrimeraTabla(sql.EjecutarConsulta(ObtenerConsultaCargaGrid(cond), null));
                RadGrid1.DataSource = dt;
                GuardarFiltrosEnSesion();
            }
            catch
            {
                RadGrid1.DataSource = new DataTable();
            }
        }

        protected void Filtro_Changed(object sender, EventArgs e)
        {
            RadGrid1.CurrentPageIndex = 0;
            RadGrid1.Rebind();
        }

        protected void txtFiltroProceso_TextChanged(object sender, EventArgs e)
        {
            RadGrid1.CurrentPageIndex = 0;
            RadGrid1.Rebind();
        }

        protected void dtpFecha_SelectedDateChanged(object sender, Telerik.Web.UI.Calendar.SelectedDateChangedEventArgs e)
        {
            RadGrid1.CurrentPageIndex = 0;
            RadGrid1.Rebind();
        }

        protected void btnConsultar_Click(object sender, EventArgs e)
        {
            RadGrid1.CurrentPageIndex = 0;
            RadGrid1.Rebind();
        }

        protected void btnLimpiarFiltros_Click(object sender, EventArgs e)
        {
            Session[ClaveFiltrosSesion()] = null;

            if (v.validaNumInt(Request.QueryString["servicio"]) > 0 || !string.IsNullOrEmpty(Request.QueryString["devueltos"]))
            {
                Response.Redirect(EsModoGestiones()
                    ? "PrincipalFlujo.aspx?gestiones=" + Server.UrlEncode(ObtenerBandejaGestionesSolicitada())
                    : "PrincipalFlujo.aspx");
                return;
            }

            if (EsModoGestiones())
            {
                Response.Redirect("PrincipalFlujo.aspx?gestiones=" + Server.UrlEncode(ObtenerBandejaGestionesSolicitada()));
                return;
            }

            txtNombreC.Entries.Clear();
            txtFiltroProceso.Text = string.Empty;
            if (ddlFiltroEstado != null && ddlFiltroEstado.Items.FindByValue("0") != null) ddlFiltroEstado.SelectedValue = "0";
            if (ddlFiltroResponsable != null && ddlFiltroResponsable.Items.FindByValue("0") != null) ddlFiltroResponsable.SelectedValue = "0";
            if (ddlFiltroServicio != null && ddlFiltroServicio.Items.FindByValue("0") != null) ddlFiltroServicio.SelectedValue = "0";
            dtpFechaDesde.SelectedDate = null;
            dtpFechaHasta.SelectedDate = null;
            RadGrid1.CurrentPageIndex = 0;
            RadGrid1.Rebind();
        }

        [Serializable]
        public class FiltrosBandejaFlujo
        {
            public string ClienteEntryText { get; set; }
            public string ClienteEntryValue { get; set; }
            public string ClienteRawText { get; set; }
            public string Proceso { get; set; }
            public string Estado { get; set; }
            public string Responsable { get; set; }
            public string Servicio { get; set; }
            public DateTime? FechaDesde { get; set; }
            public DateTime? FechaHasta { get; set; }
            public int PageIndex { get; set; }
        }

        private string ClaveFiltrosSesion()
        {
            string bandeja = ObtenerBandejaGestionesSolicitada();
            return string.IsNullOrEmpty(bandeja) ? "Filtros_PrincipalFlujo" : "Filtros_PrincipalFlujo_" + bandeja;
        }

        private void GuardarFiltrosEnSesion()
        {
            if (v.validaNumInt(Request.QueryString["servicio"]) > 0)
                return;

            try
            {
                var filtros = new FiltrosBandejaFlujo();
                if (txtNombreC != null && txtNombreC.Entries.Count > 0)
                {
                    filtros.ClienteEntryText = txtNombreC.Entries[0].Text;
                    filtros.ClienteEntryValue = txtNombreC.Entries[0].Value;
                }
                filtros.ClienteRawText = txtNombreC != null ? txtNombreC.Text : null;
                filtros.Proceso = txtFiltroProceso != null ? txtFiltroProceso.Text : null;
                filtros.Estado = ddlFiltroEstado != null ? ddlFiltroEstado.SelectedValue : "0";
                filtros.Responsable = ddlFiltroResponsable != null ? ddlFiltroResponsable.SelectedValue : "0";
                filtros.Servicio = ddlFiltroServicio != null ? ddlFiltroServicio.SelectedValue : "0";
                filtros.FechaDesde = dtpFechaDesde != null ? dtpFechaDesde.SelectedDate : null;
                filtros.FechaHasta = dtpFechaHasta != null ? dtpFechaHasta.SelectedDate : null;
                filtros.PageIndex = RadGrid1 != null ? RadGrid1.CurrentPageIndex : 0;

                Session[ClaveFiltrosSesion()] = filtros;
            }
            catch
            {
            }
        }

        private void RestaurarFiltrosDesdeSesion()
        {
            if (v.validaNumInt(Request.QueryString["servicio"]) > 0 || !string.IsNullOrEmpty(Request.QueryString["devueltos"]))
                return;

            var saved = Session[ClaveFiltrosSesion()] as FiltrosBandejaFlujo;
            if (saved == null) return;

            try
            {
                if (txtNombreC != null)
                {
                    txtNombreC.Entries.Clear();
                    if (!string.IsNullOrEmpty(saved.ClienteEntryText))
                    {
                        txtNombreC.Entries.Add(new AutoCompleteBoxEntry(saved.ClienteEntryText, saved.ClienteEntryValue ?? ""));
                    }
                    else if (!string.IsNullOrEmpty(saved.ClienteRawText))
                    {
                        txtNombreC.Entries.Add(new AutoCompleteBoxEntry(saved.ClienteRawText, ""));
                    }
                }

                if (!string.IsNullOrEmpty(saved.Proceso) && txtFiltroProceso != null)
                {
                    txtFiltroProceso.Text = saved.Proceso;
                }

                if (!string.IsNullOrEmpty(saved.Estado) && ddlFiltroEstado != null && ddlFiltroEstado.Items.FindByValue(saved.Estado) != null)
                {
                    ddlFiltroEstado.SelectedValue = saved.Estado;
                }

                if (!string.IsNullOrEmpty(saved.Responsable) && ddlFiltroResponsable != null && ddlFiltroResponsable.Items.FindByValue(saved.Responsable) != null)
                {
                    ddlFiltroResponsable.SelectedValue = saved.Responsable;
                }

                if (!string.IsNullOrEmpty(saved.Servicio) && ddlFiltroServicio != null && ddlFiltroServicio.Items.FindByValue(saved.Servicio) != null)
                {
                    ddlFiltroServicio.SelectedValue = saved.Servicio;
                }

                if (dtpFechaDesde != null)
                {
                    dtpFechaDesde.SelectedDate = saved.FechaDesde;
                }

                if (dtpFechaHasta != null)
                {
                    dtpFechaHasta.SelectedDate = saved.FechaHasta;
                }

                if (saved.PageIndex >= 0 && RadGrid1 != null)
                {
                    RadGrid1.CurrentPageIndex = saved.PageIndex;
                }
            }
            catch
            {
            }
        }

        protected bool PuedeGestionarCotizacion(object estadoRegistro, object estadoAprobacion, object aprobacionRegistro, object vendido)
        {
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            return (tipoUsuario == 1 || tipoUsuario == 4 || tipoUsuario == 10) &&
                EsCotizacionPendiente(
                    Convert.ToString(estadoRegistro),
                    Convert.ToString(estadoAprobacion),
                    Convert.ToString(aprobacionRegistro),
                    vendido);
        }

        private bool EsVentaPendiente(string estadoRegistro, string estadoAprobacion)
        {
            string registro = (estadoRegistro ?? string.Empty).Trim().ToUpperInvariant();
            string aprobacion = (estadoAprobacion ?? string.Empty).Trim().ToUpperInvariant();
            return registro != "COTIZACION" && aprobacion.StartsWith("PENDIENTE");
        }

        private bool EsCotizacionPendiente(string estadoRegistro, string estadoAprobacion, string aprobacionRegistro, object vendido)
        {
            string registro = (estadoRegistro ?? string.Empty).Trim().ToUpperInvariant();
            string aprobacion = (estadoAprobacion ?? string.Empty).Trim().ToUpperInvariant();
            string decision = (aprobacionRegistro ?? string.Empty).Trim().ToUpperInvariant();
            bool convertida = Convert.ToBoolean(vendido == DBNull.Value ? false : vendido) ||
                aprobacion == "CONVERTIDA" || decision.StartsWith("CONVERTIDA");
            return registro == "COTIZACION" && aprobacion == "PENDIENTE" && !convertida;
        }

        protected string RenderTelefonoCliente(object telefonoObj, object idClienteObj, object idObj)
        {
            string telefono = Convert.ToString(telefonoObj ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(telefono))
            {
                return "<span class=\"flujo-telefono-empty\">Sin registrar</span>";
            }

            string idCliente = Convert.ToString(idClienteObj ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(idCliente) || idCliente == "0")
            {
                idCliente = Convert.ToString(idObj ?? string.Empty).Trim();
            }

            string telEncoded = HttpUtility.HtmlEncode(telefono);
            string idClean = idCliente.Replace("\"", "").Replace("'", "").Trim();

            return "<a href=\"javascript:void(0);\" role=\"button\" onclick=\"redirigirFichaCliente('" + idClean + "'); return false;\" class=\"flujo-telefono-link\" title=\"Ver ficha del cliente en el sistema: " + telEncoded + "\">" +
                   "<svg class=\"phone-icon-svg\" viewBox=\"0 0 24 24\" width=\"12\" height=\"12\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M22 16.92v3a2 2 0 0 1-2.18 2 19.79 19.79 0 0 1-8.63-3.07 19.5 19.5 0 0 1-6-6 19.79 19.79 0 0 1-3.07-8.67A2 2 0 0 1 4.11 2h3a2 2 0 0 1 2 1.72 12.84 12.84 0 0 0 .7 2.81 2 2 0 0 1-.45 2.11L8.09 9.91a16 16 0 0 0 6 6l1.27-1.27a2 2 0 0 1 2.11-.45 12.84 12.84 0 0 0 2.81.7A2 2 0 0 1 22 16.92z\"></path></svg>" +
                   "<span>" + telEncoded + "</span></a>";
        }

        protected string RenderFechaDeclaracionSri(object fechaObj)
        {
            string val = Convert.ToString(fechaObj ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(val))
            {
                return "<span class=\"flujo-telefono-empty\">Sin registrar</span>";
            }

            string textoMostrar = val;
            int dia;
            if (int.TryParse(val, out dia) && dia >= 1 && dia <= 31)
            {
                textoMostrar = dia.ToString();
            }
              else
              {
                  DateTime fecha;
                  if (fechaObj is DateTime)
                      textoMostrar = ((DateTime)fechaObj).Day.ToString();
                  else if ((val.Contains("/") || val.Contains("-")) && DateTime.TryParse(val, out fecha))
                      textoMostrar = fecha.Day.ToString();
              }

            string encoded = HttpUtility.HtmlEncode(textoMostrar);
              return "<div class=\"flujo-sri-cell\"><span class=\"flujo-sri-badge\" title=\"Fecha de declaración SRI: " + HttpUtility.HtmlEncode(val) + "\">" +
                     "<svg class=\"sri-icon-svg\" viewBox=\"0 0 24 24\" aria-hidden=\"true\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.4\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><rect x=\"3.5\" y=\"4.5\" width=\"17\" height=\"16.5\" rx=\"3\" fill=\"#f8fbff\"></rect><path d=\"M3.5 9.5h17M8 2.5v4M16 2.5v4\"></path></svg>" +
                     "<span class=\"flujo-sri-day\">" + encoded + "</span></span></div>";
        }

        public static string RepararCodificacionTexto(string texto)
        {
            if (string.IsNullOrEmpty(texto))
                return string.Empty;

            if (texto.IndexOf('Ã') >= 0 || texto.IndexOf('Â') >= 0)
            {
                try
                {
                    byte[] bytes = System.Text.Encoding.GetEncoding("ISO-8859-1").GetBytes(texto);
                    string reparado = System.Text.Encoding.UTF8.GetString(bytes);
                    if (!reparado.Contains("\uFFFD"))
                        return reparado;
                }
                catch
                {
                }
            }

            return texto;
        }

        protected string MostrarSolicitud(object mensajeObj, object remitenteObj, object perfilObj)
        {
            string mensaje = HistorialDevueltasService.MensajeVisible(Convert.ToString(mensajeObj));
            mensaje = RepararCodificacionTexto(mensaje);
            if (ObtenerBandejaGestionesSolicitada() != "COMERCIAL"
                || string.IsNullOrWhiteSpace(mensaje) || mensaje == "Sin solicitud registrada")
                return mensaje;

            int parentesis = mensaje.IndexOf('(');
            if (parentesis > 0 && mensaje.IndexOf("): ", parentesis, StringComparison.Ordinal) > parentesis)
                return mensaje;

            string remitente = RepararCodificacionTexto(Convert.ToString(remitenteObj).Trim());
            string perfil = RepararCodificacionTexto(Convert.ToString(perfilObj).Trim());
            return string.IsNullOrEmpty(remitente) || string.IsNullOrEmpty(perfil)
                ? mensaje : perfil.ToUpperInvariant() + "(" + remitente + "): " + mensaje;
        }

        protected bool EsRegistroCotizacion(object estadoRegistro)
        {
            return string.Equals(
                Convert.ToString(estadoRegistro).Trim(),
                "COTIZACION",
                StringComparison.OrdinalIgnoreCase);
        }

        protected bool MostrarDecisionCotizacion(object estadoRegistro, object estadoAprobacion, object aprobacionRegistro, object vendido)
        {
            return EsRegistroCotizacion(estadoRegistro) &&
                !PuedeGestionarCotizacion(estadoRegistro, estadoAprobacion, aprobacionRegistro, vendido);
        }

        protected string TextoDecisionCotizacion(object estadoAprobacion)
        {
            string estado = Convert.ToString(estadoAprobacion).Trim().ToUpperInvariant();
            if (estado.StartsWith("PENDIENTE"))
                return "Pendiente de aprobación";
            if (estado == "APROBADO" || estado == "ACEPTADO" || estado == "ACEPTADA")
                return "Aprobada · crear venta desde el repositorio";
            if (estado == "RECHAZADO" || estado == "RECHAZADA")
                return "Rechazada";
            if (estado == "CONVERTIDA")
                return "Convertida a venta";
            return string.IsNullOrEmpty(estado) ? "Sin decisión" : estado;
        }

        protected string CssDecisionCotizacion(object estadoAprobacion)
        {
            string estado = Convert.ToString(estadoAprobacion).Trim().ToUpperInvariant();
            if (estado.StartsWith("PENDIENTE"))
                return "quote-decision-badge pending";
            if (estado == "APROBADO" || estado == "ACEPTADO" || estado == "ACEPTADA")
                return "quote-decision-badge approved";
            if (estado == "RECHAZADO" || estado == "RECHAZADA")
                return "quote-decision-badge rejected";
            if (estado == "CONVERTIDA")
                return "quote-decision-badge converted";
            return "quote-decision-badge";
        }

        protected string CssPrioridadValor(object prioridad)
        {
            return "value-priority-badge value-priority-" + Convert.ToString(prioridad).Trim().ToLowerInvariant();
        }

        protected string TextoPrioridadValor(object prioridad)
        {
            string nivel = Convert.ToString(prioridad).Trim().ToUpperInvariant();
            if (nivel == "CRITICO") return "Crítica";
            if (nivel == "ALTO") return "Alta";
            if (nivel == "MEDIO") return "Media";
            return "Baja";
        }

        protected string FormatearValorCliente(object valor)
        {
            decimal total;
            return decimal.TryParse(Convert.ToString(valor), out total) ? "$ " + total.ToString("N2") : "$ 0,00";
        }

        protected bool MostrarEstadoAprobacionVenta(object estadoRegistro, object estadoAprobacion)
        {
            return !EsRegistroCotizacion(estadoRegistro);
        }

        protected bool PuedeDevolverDesdeAnalisis()
        {
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            return tipoUsuario == 4 || tipoUsuario == 10 || UsuarioPuedeVerTodoEnFlujo(tipoUsuario);
        }

        protected bool PuedeDevolverDesdeAnalisis(object estadoProceso)
        {
            int estado = v.validaNumInt(Convert.ToString(estadoProceso));
            return PuedeDevolverDesdeAnalisis() && (estado == 2 || estado == 6);
        }

        protected bool PuedeEnviarGestionA(object estadoProceso, int estadoDestino)
        {
            int estadoActual = v.validaNumInt(Convert.ToString(estadoProceso));
            if (estadoActual == estadoDestino || (estadoDestino == 6 && estadoActual == 2)
                || (estadoDestino == 3 && estadoActual == 10))
                return false;

            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            if (UsuarioPuedeVerTodoEnFlujo(tipoUsuario))
                return estadoActual == 2 || estadoActual == 3 || estadoActual == 6 || estadoActual == 7 || estadoActual == 10 || estadoActual == 11;
            if (EsPerfilAnalisis(tipoUsuario))
                return estadoActual == 2 || estadoActual == 6;
            if (EsPerfilComercial(tipoUsuario))
                return estadoActual == 7;
            if (tipoUsuario == 5 || tipoUsuario == 8)
                return estadoActual == 3 || estadoActual == 10;
            return tipoUsuario == 14 && estadoActual == 11;
        }

        protected bool PuedeRetornarAAnalisis(object estadoProceso)
        {
            if (EsVistaServicioCliente())
                return false;
            int estado = v.validaNumInt(Convert.ToString(estadoProceso));
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            if (UsuarioPuedeVerTodoEnFlujo(tipoUsuario))
                return estado == 3 || estado == 7 || estado == 11;
            if (estado == 7)
                return EsPerfilComercial(tipoUsuario);
            if (estado == 3)
                return tipoUsuario == 5 || tipoUsuario == 8;
            return estado == 11 && tipoUsuario == 14;
        }

        protected bool EsServicioElectronico(object servicio)
        {
            return FacturacionElectronicaFlujoService.EsServicio(Convert.ToString(servicio));
        }

        protected bool MostrarEnvioServicioCliente(object estadoProceso, object servicio)
        {
            return PuedeEnviarGestionA(estadoProceso, 3);
        }

        protected string TextoRetornoGestion(object servicio)
        {
            return EsServicioElectronico(servicio)
                ? "Servicio al Cliente"
                : "Análisis";
        }

        protected string FormatearPeriodo(object mes, object anio, object mesHasta, object anioHasta)
        {
            string desde = FormatearMesAnio(mes, anio);
            string hasta = FormatearMesAnio(mesHasta, anioHasta);
            if (string.IsNullOrEmpty(hasta) || string.Equals(desde, hasta, StringComparison.OrdinalIgnoreCase))
                return string.IsNullOrEmpty(desde) ? "—" : desde;
            return (string.IsNullOrEmpty(desde) ? "—" : desde) + " - " + hasta;
        }

        private string FormatearMesAnio(object mes, object anio)
        {
            int numeroMes = v.validaNumInt(Convert.ToString(mes));
            int numeroAnio = v.validaNumInt(Convert.ToString(anio));
            if (numeroMes < 1 || numeroMes > 12)
                return numeroAnio > 0 ? numeroAnio.ToString() : string.Empty;
            string nombreMes = new System.Globalization.CultureInfo("es-EC").DateTimeFormat.GetMonthName(numeroMes).ToUpperInvariant();
            return numeroAnio > 0 ? nombreMes + " " + numeroAnio : nombreMes;
        }

        bool IntentarTomarGestion(int idVenta, int idUsuario, out string analistaAsignado)
        {
            analistaAsignado = string.Empty;
            if (EsVistaServicioCliente())
            {
                if (FacturacionElectronicaFlujoService.EsVenta(idVenta))
                    return FacturacionElectronicaFlujoService.TomarGestion(idVenta, idUsuario, out analistaAsignado);
                return VentasFlujoService.GestionarServicioCliente(idVenta, idUsuario, "3-GESTION");
            }
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            if (!EsPerfilAnalisis(tipoUsuario))
                return true;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                // Mantener el acceso existente sin asignar automáticamente otros responsables.
                if (!db.Usuario.Any(a => a.usu_secuencial == idUsuario && a.usu_estado == "A" && a.tipoUsuario == 10))
                    return !db.GTCLIENTESSERVICIOS.Any(a => a.sec == idVenta &&
                        a.asignacionUsuario > 0 && a.asignacionUsuario != idUsuario);

                int filas = db.Database.ExecuteSqlCommand(@"
                    UPDATE GTCLIENTESSERVICIOS WITH (UPDLOCK, ROWLOCK)
                       SET asignacionUsuario = @usuario
                     WHERE sec = @venta
                       AND estadoProceso IN (2, 6)
                       AND asignacionUsuario = @usuario",
                    new SqlParameter("@usuario", idUsuario),
                    new SqlParameter("@venta", idVenta));
                if (filas > 0)
                {
                    db.Database.ExecuteSqlCommand(@"
                        UPDATE M
                           SET Leido = 1
                          FROM Mensajes M
                          INNER JOIN Usuario U ON U.usu_secuencial = M.DestinatarioID
                         WHERE M.idServicio = @venta
                           AND M.origen = 'AUTO_FLUJO'
                           AND U.tipoUsuario IN (4, 10)
                           AND M.estado IN ('VENTA_REGISTRADA','COTIZACION_REGISTRADA','REGISTRO_EDITADO',
                                            'CONTRATO_ACEPTADO','COTIZACION_ACEPTADA','RETORNADA_ANALISIS')",
                        new SqlParameter("@venta", idVenta));
                    return true;
                }

                analistaAsignado = db.Database.SqlQuery<string>(@"
                    SELECT ISNULL(U.usu_nombre, 'otro analista')
                      FROM GTCLIENTESSERVICIOS V
                      LEFT JOIN Usuario U ON U.usu_secuencial = V.asignacionUsuario
                     WHERE V.sec = @venta", new SqlParameter("@venta", idVenta)).FirstOrDefault() ?? "otro analista";
                return false;
            }
        }

        bool LiberarGestion(int idVenta, int idUsuario)
        {
            if (EsVistaServicioCliente())
                return FacturacionElectronicaFlujoService.EsVenta(idVenta)
                    ? FacturacionElectronicaFlujoService.LiberarGestion(idVenta, idUsuario)
                    : VentasFlujoService.GestionarServicioCliente(idVenta, idUsuario, "3");
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            if (tipoUsuario != 1 && !EsPerfilAnalisis(tipoUsuario))
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return db.Database.ExecuteSqlCommand(@"
                    UPDATE GTCLIENTESSERVICIOS
                       SET asignacionUsuario = NULL
                     WHERE sec = @venta AND (asignacionUsuario = @usuario OR EXISTS(SELECT 1 FROM Usuario A
                         WHERE A.usu_secuencial=@usuario AND A.usu_estado='A' AND A.tipoUsuario=1))",
                    new SqlParameter("@venta", idVenta),
                    new SqlParameter("@usuario", idUsuario)) > 0;
            }
        }

        protected string TextoEstadoAprobacionVenta(object estadoAprobacion)
        {
            string estado = Convert.ToString(estadoAprobacion).Trim().ToUpperInvariant();
            if (estado.StartsWith("PENDIENTE"))
                return "Pendiente";
            if (EsVentaAprobada(estado))
                return "En gestión";
            if (estado.StartsWith("RECHAZADO"))
                return "Venta rechazada";
            return string.IsNullOrEmpty(estado) ? "Sin aprobaci\u00f3n" : estado;
        }

        private bool EsVentaAprobada(string estadoAprobacion)
        {
            string estado = (estadoAprobacion ?? string.Empty).Trim().ToUpperInvariant();
            return estado == "APROBADO" || estado == "AUTORIZADO" ||
                   estado == "ACEPTADO" || estado == "ACEPTADA";
        }

        protected void RadGrid1_ItemDataBound(object sender, GridItemEventArgs e)
        {
            if (e.Item is GridDataItem)
            {
                GridDataItem item = (GridDataItem)e.Item;
                LinkButton btnSolicitarBajaFlujo = item.FindControl("btnSolicitarBajaFlujo") as LinkButton;
                if (btnSolicitarBajaFlujo != null && btnSolicitarBajaFlujo.Visible)
                {
                    int codVenta = v.validaNumInt(Convert.ToString(DataBinder.Eval(item.DataItem, "COD") ?? string.Empty));
                    int idUsuarioBaja = v.validaNumInt(Convert.ToString(Session["userId"] ?? string.Empty));
                    BajaServicioAutorizacionService.ConfigurarControlSolicitudBaja(btnSolicitarBajaFlujo, codVenta, idUsuarioBaja);
                }
                string prioridadValor = Convert.ToString(DataBinder.Eval(item.DataItem, "PRIORIDADVALOR")).Trim().ToLowerInvariant();
                item.CssClass = (item.CssClass + " value-priority-row value-priority-row-" + prioridadValor).Trim();
                string COD = item["COD"].Text;
                string idAsignacion = item["asignacionUsuario"].Text;
                string idNovedades = item["asignacionNovedades"].Text;
                string estadoProceso = item["estadoProceso"].Text;

                DropDownList ddlAsignacion = (DropDownList)item.FindControl("ddlAsignacion");
                DropDownList ddlNovedades = (DropDownList)item.FindControl("ddlNovedades");
                DropDownList ddlEstadoProc = (DropDownList)item.FindControl("ddlEstadoProc");
                LinkButton lnkServicio = (LinkButton)item.FindControl("lnkServicio");
                LinkButton lnkClaves = (LinkButton)item.FindControl("lnkClaves");
                LinkButton btnLiberarGestion = (LinkButton)item.FindControl("btnLiberarGestion");
                Label lblBloqueoAnalista = (Label)item.FindControl("lblBloqueoAnalista");
                RadDatePicker fechaAnalisis = (RadDatePicker)item.FindControl("txtFechaAnalisis");
                if (fechaAnalisis != null)
                {
                    object fechaAnalisisValor = DataBinder.Eval(item.DataItem, "fechaAnalisis");
                    if (fechaAnalisisValor == null || fechaAnalisisValor == DBNull.Value)
                    {
                        fechaAnalisis.SelectedDate = null;
                    }
                    else if (DateTime.TryParse(Convert.ToString(fechaAnalisisValor), out DateTime dtAnalisis))
                    {
                        fechaAnalisis.SelectedDate = dtAnalisis;
                    }
                    else
                    {
                        fechaAnalisis.SelectedDate = null;
                    }
                }

                if (ddlAsignacion != null)
                {
                    ddlAsignacion.Items.Insert(0, "Seleccione");
                    try
                    {
                        ddlAsignacion.SelectedValue = idAsignacion;
                    }
                    catch
                    {
                    }
                }
                int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
                int idUsuario = Session["userId"] == null ? 0 : v.validaNumInt(Session["userId"].ToString());
                int idAnalistaAsignado = v.validaNumInt(idAsignacion);
                bool esAnalista = EsPerfilAnalisis(tipoUsuario);
                bool servicioCliente = EsVistaServicioCliente();
                bool bloqueadaPorOtro = esAnalista && idAnalistaAsignado > 0 && idAnalistaAsignado != idUsuario;
                int estadoActual = v.validaNumInt(estadoProceso);
                bool gestionAccesible = estadoActual == 2 || estadoActual == 6
                    || (servicioCliente && (estadoActual == 3 || estadoActual == 10)) || tipoUsuario == 1;
                string nombreAnalista = Convert.ToString(DataBinder.Eval(item.DataItem, "ANALISTAASIGNADO"));

                if (lblBloqueoAnalista != null) lblBloqueoAnalista.Visible = idAnalistaAsignado > 0 && gestionAccesible;
                string estadoAsignacion = servicioCliente ? "Pendiente" : "En gestión";
                lblBloqueoAnalista.Text = idAnalistaAsignado == idUsuario
                    ? estadoAsignacion + " por ti"
                    : estadoAsignacion + " por " + (string.IsNullOrWhiteSpace(nombreAnalista) ? "otro analista" : nombreAnalista);
                if (btnLiberarGestion != null) btnLiberarGestion.Visible = (tipoUsuario == 1 || servicioCliente || (esAnalista && idAnalistaAsignado == idUsuario)) && gestionAccesible;
                if (lnkServicio != null) lnkServicio.Enabled = !bloqueadaPorOtro && gestionAccesible;
                if (lnkClaves != null) lnkClaves.Enabled = !bloqueadaPorOtro;
                string[] controlesGestion = { "txtGestionRetorno", "ddlDestinoComercial", "btnDevolverComercial", "btnDevolverAnalisis", "btnDevolverServicio", "btnDevolverCobranza" };
                foreach (string idControl in controlesGestion)
                {
                    WebControl control = item.FindControl(idControl) as WebControl;
                    if (control != null)
                        control.Enabled = !bloqueadaPorOtro;
                }
                if (bloqueadaPorOtro)
                {
                    lnkServicio.ToolTip = lblBloqueoAnalista.Text;
                    lnkClaves.ToolTip = lblBloqueoAnalista.Text;
                }
                if (ddlAsignacion != null) ddlAsignacion.Visible = PuedeAsignarVentasAnalisis() && gestionAccesible;
                string origen = RepararCodificacionTexto(HistorialDevueltasService.NombreDepartamento(Convert.ToString(DataBinder.Eval(item.DataItem, "DEPARTAMENTOORIGEN"))));
                string[] botonesOrigen = { "btnDevolverComercial", "btnDevolverAnalisis", "btnDevolverServicio", "btnDevolverCobranza" };
                string[] areasOrigen = { "Comercial", "Análisis", "Servicio al Cliente", "Cobranza" };
                for (int destino = 0; destino < botonesOrigen.Length; destino++)
                {
                    var boton = (LinkButton)item.FindControl(botonesOrigen[destino]);
                    if (boton != null && boton.Visible && string.Equals(origen, areasOrigen[destino], StringComparison.OrdinalIgnoreCase))
                    {
                        boton.Text = "↩ Retornar a " + areasOrigen[destino] + " (origen)";
                        boton.CssClass += " flow-return-origin";
                        boton.ToolTip = "La devolución llegó desde " + origen;
                    }
                }
                if (ddlNovedades != null) ddlNovedades.Items.Insert(0, "Seleccione");
                try
                {
                    ddlNovedades.SelectedValue = idNovedades;
                }
                catch
                {
                }
                try
                {
                    if (servicioCliente)
                    {
                        ddlEstadoProc.DataSourceID = string.Empty;
                        ddlEstadoProc.Items.Clear();
                        ddlEstadoProc.Items.Add(new ListItem("En gestión", "3"));
                        ddlEstadoProc.Items.Add(new ListItem("Pendiente", "3-GESTION"));
                        ddlEstadoProc.Items.Add(new ListItem("Finalizado", "1"));
                        ddlEstadoProc.Items.Add(new ListItem("Comercial", "7"));
                        ddlEstadoProc.Items.Add(new ListItem("Análisis", "6"));
                        ddlEstadoProc.Items.Add(new ListItem("Cobranza", "11"));
                        ddlEstadoProc.SelectedValue = estadoActual == 3 || estadoActual == 10
                            ? (idAnalistaAsignado > 0 ? "3-GESTION" : "3") : estadoProceso;
                    }
                    else
                    {
                        ddlEstadoProc.SelectedValue = "2";
                        ddlEstadoProc.SelectedValue = estadoProceso;
                    }
                    ddlEstadoProc.Enabled = (servicioCliente || PuedeDevolverDesdeAnalisis(estadoProceso)) && !bloqueadaPorOtro;
                }
                catch
                {
                }

                try
                {
                    object valVendedor = DataBinder.Eval(item.DataItem, "VENDEDOR");
                    string vendedorTexto = valVendedor != null && valVendedor != DBNull.Value
                        ? valVendedor.ToString()
                        : item["VENDEDOR"].Text;

                    if (!string.IsNullOrWhiteSpace(vendedorTexto) && vendedorTexto != "&nbsp;")
                    {
                        item["VENDEDOR"].Text = FormatearInicialYApellido(vendedorTexto);
                    }

                    object valEjecutivo = DataBinder.Eval(item.DataItem, "ejecutivoCuenta");
                    string ejecutivoTexto = valEjecutivo != null && valEjecutivo != DBNull.Value
                        ? valEjecutivo.ToString()
                        : item["ejecutivoCuenta"].Text;

                    if (!string.IsNullOrWhiteSpace(ejecutivoTexto) && ejecutivoTexto != "&nbsp;")
                    {
                        item["ejecutivoCuenta"].Text = FormatearInicialYApellido(ejecutivoTexto);
                    }
                }
                catch
                {
                }
            }
        }

        public static string NormalizarTextoSinEnie(string texto)
        {
            if (string.IsNullOrEmpty(texto))
                return string.Empty;

            string s = texto
                .Replace("ñ", "n")
                .Replace("Ñ", "N")
                .Replace("á", "a")
                .Replace("é", "e")
                .Replace("í", "i")
                .Replace("ó", "o")
                .Replace("ú", "u")
                .Replace("Á", "A")
                .Replace("É", "E")
                .Replace("Í", "I")
                .Replace("Ó", "O")
                .Replace("Ú", "U")
                .Replace("ü", "u")
                .Replace("Ü", "U");

            string normalized = s.Normalize(System.Text.NormalizationForm.FormD);
            System.Text.StringBuilder sb = new System.Text.StringBuilder(normalized.Length);
            foreach (char c in normalized)
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(c);
                }
            }

            return sb.ToString().Normalize(System.Text.NormalizationForm.FormC)
                .Replace("ñ", "n")
                .Replace("Ñ", "N");
        }

        public static string FormatearInicialYApellido(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;

            string limpio = HttpUtility.HtmlDecode(texto).Trim();
            if (string.IsNullOrWhiteSpace(limpio) || limpio == "&nbsp;")
                return string.Empty;

            limpio = NormalizarTextoSinEnie(limpio);

            string[] partes = limpio.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (partes.Length == 0)
                return string.Empty;

            if (partes.Length == 1)
                return partes[0].ToUpperInvariant();

            if (partes.Length == 2)
                return (partes[0].Substring(0, 1) + " " + partes[1]).ToUpperInvariant();

            if (partes.Length == 3)
            {
                if (partes[0].Length == 1)
                    return (partes[0] + " " + partes[2]).ToUpperInvariant();

                return (partes[0].Substring(0, 1) + " " + partes[1]).ToUpperInvariant();
            }

            return (partes[0].Substring(0, 1) + " " + partes[2]).ToUpperInvariant();
        }

        protected string GetInstitucionBadgeClass(object institucionObj)
        {
            string inst = Convert.ToString(institucionObj).ToUpperInvariant();
            if (inst.Contains("SRI")) return "inst-badge inst-sri";
            if (inst.Contains("MUNICIP") || inst.Contains("MDMQ") || inst.Contains("QUITO") || inst.Contains("GUAYAQUIL")) return "inst-badge inst-municipio";
            if (inst.Contains("IESS") || inst.Contains("SEGURO")) return "inst-badge inst-iess";
            if (inst.Contains("SUPER")) return "inst-badge inst-supercias";
            return "inst-badge inst-default";
        }

        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            GridDataItem item = e.Item as GridDataItem;
            if (item == null)
                return;

            if (e.CommandName == "SolicitarBaja")
            {
                int idVenta = v.validaNumInt(Convert.ToString(e.CommandArgument));
                if (idVenta <= 0)
                    idVenta = v.validaNumInt(item["COD"].Text);

                int idUsuario = v.validaNumInt(Convert.ToString(Session["userId"]));
                string msgAcceso;
                if (!BajaServicioAutorizacionService.UsuarioPuedeAccederVenta(idVenta, idUsuario, "PrincipalFlujo.aspx", out msgAcceso))
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "flujoBajaDenegada",
                        "alert('" + HttpUtility.JavaScriptStringEncode(msgAcceso) + "');", true);
                    return;
                }

                var resumen = BajaServicioAutorizacionService.ObtenerResumenVenta(idVenta);
                if (resumen == null)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "flujoBajaNoExiste",
                        "alert('No se encontró la venta seleccionada.');", true);
                    return;
                }

                var solicitudVigente = BajaServicioAutorizacionService.ObtenerSolicitudVigente(idVenta);
                if (solicitudVigente != null)
                {
                    string msgVigente = solicitudVigente.UsuarioSolicitanteId != idUsuario
                        ? string.Format("Este servicio ya fue solicitado de baja por otro asesor ({0}).", solicitudVigente.NombreSolicitante)
                        : string.Format("Ya existe una solicitud de baja vigente (#{0}, estado: {1}) para este servicio.", solicitudVigente.SolicitudId, solicitudVigente.Estado);
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "flujoBajaDuplicada",
                        "alert('" + HttpUtility.JavaScriptStringEncode(msgVigente) + "');", true);
                    return;
                }

                hfBajaVentaIdFlujo.Value = idVenta.ToString(System.Globalization.CultureInfo.InvariantCulture);
                lblBajaProcesoFlujo.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(resumen.Proceso) ? ("Venta #" + idVenta) : resumen.Proceso);
                lblBajaClienteFlujo.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(resumen.ClienteNombre) ? ("Cliente #" + resumen.ClienteId) : resumen.ClienteNombre);
                lblBajaServicioFlujo.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(resumen.ServicioNombre) ? "Servicio" : resumen.ServicioNombre);
                lblBajaAreaFlujo.Text = Server.HtmlEncode(resumen.AreaResuelta);
                txtMotivoBajaFlujo.Text = string.Empty;
                pnlModalSolicitudBajaFlujo.Visible = true;
                return;
            }

            if (e.CommandName == "LiberarGestion")
            {
                int idVenta = v.validaNumInt(item["COD"].Text);
                int idUsuario = v.validaNumInt(Convert.ToString(Session["userId"]));
                bool liberada = LiberarGestion(idVenta, idUsuario);
                RadGrid1.Rebind();
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "liberarGestion",
                    "alert('" + (liberada ? "GESTIÓN LIBERADA" : "NO FUE POSIBLE LIBERAR LA GESTIÓN") + "');", true);
                return;
            }

            if (e.CommandName == "DevolverComercial" || e.CommandName == "DevolverAnalisis"
                || e.CommandName == "DevolverServicioCliente" || e.CommandName == "DevolverCobranza"
                || e.CommandName == "RetornarAnalisis")
            {
                int idVenta = v.validaNumInt(item["COD"].Text);
                TextBox textoGestion = item.FindControl("txtGestionRetorno") as TextBox;
                string observacion = textoGestion == null ? string.Empty : textoGestion.Text.Trim();
                int idUsuario = v.validaNumInt(Convert.ToString(Session["userId"]));
                bool actualizado;
                string analistaAsignado;
                if (e.CommandName != "RetornarAnalisis" && !IntentarTomarGestion(idVenta, idUsuario, out analistaAsignado))
                {
                    RadGrid1.Rebind();
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "gestionOcupada",
                        "alert('ESTA GESTIÓN YA ESTÁ SIENDO ATENDIDA POR OTRO ANALISTA');", true);
                    return;
                }
                if (e.CommandName == "RetornarAnalisis")
                {
                    actualizado = PuedeRetornarAAnalisis(item["estadoProceso"].Text)
                        && VentasFlujoService.RetornarAAnalisis(idVenta, observacion, idUsuario);
                }
                else
                {
                    string destino = e.CommandName == "DevolverComercial"
                        ? "COMERCIAL"
                        : e.CommandName == "DevolverAnalisis" ? "ANALISIS"
                        : e.CommandName == "DevolverServicioCliente" ? "SERVICIO_CLIENTE" : "COBRANZA";
                    int estadoDestino = destino == "COMERCIAL" ? 7
                        : destino == "ANALISIS" ? 6
                        : destino == "SERVICIO_CLIENTE" ? 3 : 11;
                    int receptorComercial = 0;
                    DropDownList ddlDestinoComercial = item.FindControl("ddlDestinoComercial") as DropDownList;
                    if (destino == "COMERCIAL" && ddlDestinoComercial != null)
                        receptorComercial = v.validaNumInt(ddlDestinoComercial.SelectedValue);

                    actualizado = PuedeEnviarGestionA(item["estadoProceso"].Text, estadoDestino)
                        && VentasFlujoService.DevolverVenta(idVenta, destino, observacion, idUsuario, receptorComercial);
                }

                RadGrid1.Rebind();
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "gestionRetorno",
                    "alert('" + (actualizado ? "GESTIÓN ENVIADA CORRECTAMENTE" : "INGRESE UNA OBSERVACIÓN Y VERIFIQUE SUS PERMISOS") + "');", true);
                return;
            }

            if (e.CommandName == "AprobarCotizacion" || e.CommandName == "RechazarCotizacion")
            {
                int idCotizacion = v.validaNumInt(item["COD"].Text);
                string nuevoEstado = e.CommandName == "AprobarCotizacion" ? "APROBADO" : "RECHAZADO";
                bool actualizado = GestionarEstadoCotizacion(idCotizacion, nuevoEstado);
                RadGrid1.Rebind();
                string mensaje = actualizado
                    ? (nuevoEstado == "APROBADO"
                        ? "COTIZACIÓN APROBADA. YA ESTÁ DISPONIBLE EN EL REPOSITORIO PARA CREAR LA VENTA"
                        : "COTIZACIÓN RECHAZADA")
                    : "NO FUE POSIBLE ACTUALIZAR LA COTIZACIÓN";
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "estadoCotizacion", "alert('" + mensaje + "');", true);
                return;
            }

            if (e.CommandName == "AprobarVenta" || e.CommandName == "RechazarVenta")
            {
                int idVenta = v.validaNumInt(item["COD"].Text);
                string nuevoEstado = e.CommandName == "AprobarVenta" ? "APROBADO" : "RECHAZADO";
                bool actualizado = GestionarEstadoVenta(idVenta, nuevoEstado);
                RadGrid1.Rebind();
                string mensaje = actualizado
                    ? (nuevoEstado == "APROBADO" ? "VENTA APROBADA" : "VENTA RECHAZADA")
                    : "NO FUE POSIBLE ACTUALIZAR LA VENTA";
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "estadoVenta", "alert('" + mensaje + "');", true);
                return;
            }
            
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            if (e.CommandName == "Ingresar")
            {
                if (EsRegistroCotizacion(item["ESTADOREGISTRO"].Text))
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "cotizacionSinTramite",
                        "alert('Las cotizaciones se aprueban o rechazan desde la columna APROBACIÓN. La venta se crea después desde el repositorio de cotizaciones.');", true);
                    return;
                }

                int cod = v.validaNumInt(item["COD"].Text);
                int idEstadoProc = v.validaNumInt(item["estadoProceso"].Text);
                bool servicioCliente = EsVistaServicioCliente() && (idEstadoProc == 3 || idEstadoProc == 10);
                if (idEstadoProc != 2 && idEstadoProc != 6 && !servicioCliente)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "estadoSinAcceso",
                        "alert('ESTA VENTA NO SE ENCUENTRA DISPONIBLE PARA GESTIÓN');", true);
                    return;
                }
                int idUsuario = v.validaNumInt(Convert.ToString(Session["userId"]));
                string analistaAsignado;
                if (!IntentarTomarGestion(cod, idUsuario, out analistaAsignado))
                {
                    RadGrid1.Rebind();
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "gestionOcupadaIngresar",
                        "alert('ESTA GESTIÓN YA ESTÁ SIENDO ATENDIDA POR OTRO ANALISTA');", true);
                    return;
                }
                int idEjecutivoCuenta = v.validaNumInt(item["idEjecutivoCuenta"].Text);
                Session["idCliente"] = item["Id"].Text;
                lblIndexGrid.Text = e.Item.ItemIndex.ToString();
                GuardarFiltrosEnSesion();
                if (servicioCliente && FacturacionElectronicaFlujoService.EsServicio(((LinkButton)item.FindControl("lnkServicio")).Text)
                    && ((LinkButton)item.FindControl("lnkServicio")).Text.IndexOf("FIRMA", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    Response.Redirect("FacturacionElectronica.aspx?servicio=" + cod);
                    return;
                }
                if (idEstadoProc == 2 || idEstadoProc == 6 || servicioCliente)
                {
                    Session["IdServicio"] = cod;                    
                    Session["Cliente"] = item["CLIENTE"].Text;
                    string idCli = Session["idCliente"].ToString();
                    Label lblAnio = (Label)item.FindControl("lblAnio");
                    Label lblMes = (Label)item.FindControl("lblMes");
                    Label lblAnio2 = (Label)item.FindControl("lblAnio2");
                    Label lblMes2 = (Label)item.FindControl("lblMes2");
                    string mesTexto = "";
                    string anioTexto = "";
                    if (lblMes != null && !string.IsNullOrEmpty(lblMes.Text) && lblMes.Text != "0")
                        mesTexto = lblMes.Text.Replace("/", " ").Trim();
                    if (lblMes2 != null && !string.IsNullOrEmpty(lblMes2.Text) && lblMes2.Text != "0")
                        mesTexto += (mesTexto != "" ? " - " : "") + lblMes2.Text.Replace("/", " ").Trim();
                    if (lblAnio != null && !string.IsNullOrEmpty(lblAnio.Text) && lblAnio.Text != "0")
                        anioTexto = lblAnio.Text;
                    if (lblAnio2 != null && !string.IsNullOrEmpty(lblAnio2.Text) && lblAnio2.Text != "0" && lblAnio2.Text != lblAnio.Text)
                        anioTexto += (anioTexto != "" ? " - " : "") + lblAnio2.Text;
                    Session["mesTextoGrid"] = mesTexto;
                    Session["anioTextoGrid"] = anioTexto;
                   
                    var csRegistro = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                    int idServParam = v.validaNumInt(csRegistro.idServicio.ToString());
                    var srvInfo = db.GTSERVICIOS.FirstOrDefault(s => s.idServicio == idServParam);
                    string descServicio = srvInfo != null ? (srvInfo.descripcion ?? "") : "";

                    if (idServParam == 58)
                    {
                        Response.Redirect("../GestionTributaria/Renta1.aspx?idCli=" + idCli + "&idServicio=" + cod + "");
                    }
                    else if (AnexoPatrimonialStore.EsAnexoPatrimonial(idServParam, descServicio))
                    {
                        Response.Redirect("../GestionTributaria/AnexoPatrimonialAnalisis.aspx?idCli=" + idCli + "&idServicio=" + cod + "");
                    }
                    else if (RdepStore.EsRdep(idServParam, descServicio))
                    {
                        Response.Redirect("../GestionTributaria/RdepAnalisis.aspx?idCli=" + idCli + "&idServicio=" + cod + "");
                    }
                    else if (idServParam == 97)
                    {
                        Response.Redirect("../GestionTributaria/ProyeccionGastosAnalisis.aspx?idCli=" + idCli + "&idServicio=" + cod + "");
                    }
                    else if (HerenciaStore.EsHerencia(idServParam, descServicio))
                    {
                        Response.Redirect("../GestionTributaria/HerenciaAnalisis.aspx?idCli=" + idCli + "&idServicio=" + cod);
                    }
                    else if (idServParam == 82 && string.Equals(descServicio.Trim(), "LEGALIZACION DECIMOS", StringComparison.OrdinalIgnoreCase))
                    {
                        Response.Redirect("../GestionTributaria/LegalizacionDecimosAnalisis.aspx?idCli=" + idCli + "&idServicio=" + cod);
                    }
                    else if (idServParam == 85 || idServParam == 86 || idServParam == 87)
                    {
                        Response.Redirect("../GestionTributaria/NominaAnalisis.aspx?idCli=" + idCli + "&idServicio=" + cod);
                    }
                    else if (idServParam == 66 || idServParam == 67 || descServicio.IndexOf("RETENCION EN LA FUENTE DE IVA", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Response.Redirect("../GestionTributaria/AnalisisArrastre.aspx?ventaId=" + cod + "&idCli=" + idCli);
                    }
                    else if (OrdenesDevolucionesService.EsReclamoRentaId(idServParam)
                        && OrdenesDevolucionesGestionService.EsGestionada(cod))
                    {
                        if (idServParam == OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId)
                            Response.Redirect("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta=" + cod);
                        else if (idServParam == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId)
                            Response.Redirect("~/GestionTributaria/AnalisisRentaNaturalesFlujo.aspx?venta=" + cod);
                        else
                            Response.Redirect("~/GestionTributaria/AnalisisReclamoRenta.aspx?venta=" + cod);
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
                int cod = v.validaNumInt(item["COD"].Text);
                int idEjecutivoCuenta = v.validaNumInt(item["idEjecutivoCuenta"].Text);
                Session["idCliente"] = item["Id"].Text;
                lblIndexGrid.Text = e.Item.ItemIndex.ToString();
                GuardarFiltrosEnSesion();
                int idEstadoProc = v.validaNumInt((item.FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
                DropDownList ddlAsignacion = (DropDownList)item.FindControl("ddlAsignacion");
                DropDownList ddlNovedades = (DropDownList)item.FindControl("ddlNovedades");
                Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.estadoProceso = idEstadoProc;
                p.asignacionNovedades = v.validaNumInt(ddlNovedades.SelectedValue);
                db.SaveChanges();
            }
            if (e.CommandName == "MensajeEmisor")
            {
                int cod = v.validaNumInt(item["COD"].Text);
                int idEjecutivoCuenta = v.validaNumInt(item["idEjecutivoCuenta"].Text);
                Session["idCliente"] = item["Id"].Text;
                lblIndexGrid.Text = e.Item.ItemIndex.ToString();
                GuardarFiltrosEnSesion();
                int idEstadoProc = v.validaNumInt((item.FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
                DropDownList ddlAsignacion = (DropDownList)item.FindControl("ddlAsignacion");
                DropDownList ddlNovedades = (DropDownList)item.FindControl("ddlNovedades");
                string obs = (item.FindControl("txtObsAnalisis") as LinkButton).Text;
                //if (obs.Trim() == "")
                //{
                //    ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Ingrese una observaciÃ³n o mensaje');", true);
                //    return;
                //}


                string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);

                //grabaFlujoEstado(cod, idEstadoProc, obs, v.validaNumInt(ddlAsignacion.SelectedValue), idServicio);
                //grabaFlujoEstado(cod, idEstadoProc, obs, idEjecutivoCuenta, idServicio);
            }
            if (e.CommandName == "mensajes")
            {
                int cod = v.validaNumInt(item["COD"].Text);
                int idEjecutivoCuenta = v.validaNumInt(item["idEjecutivoCuenta"].Text);
                Session["idCliente"] = item["Id"].Text;
                lblIndexGrid.Text = e.Item.ItemIndex.ToString();
                GuardarFiltrosEnSesion();
                string consulta = "select sec, CONVERT(varchar,fechaEmisor,103) as fechaEmisor, mensajeEmisor,CONVERT(varchar,fechareceptor,103) as fechareceptor, mensajeReceptor from gtFlujoEstado where idServicioFlujo = " + cod +" and origen = 'FLUJO'";
                try
                {
                    rdgMensajes.DataSource = ObtenerPrimeraTabla(sql.EjecutarConsulta(consulta, null));
                    rdgMensajes.DataBind();
                }
                catch 
                {

                }
                
                string script = "function f(){$find(\"" + RadWindow2.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            }
            if (e.CommandName == "Claves")
            {
                int cod = v.validaNumInt(item.GetDataKeyValue("COD") != null ? item.GetDataKeyValue("COD").ToString() : item["COD"].Text);
                int idClienteNum = 0;
                if (item.GetDataKeyValue("Id") != null)
                    idClienteNum = v.validaNumInt(item.GetDataKeyValue("Id").ToString());
                if (idClienteNum == 0 && item.GetDataKeyValue("IDCLIENTE") != null)
                    idClienteNum = v.validaNumInt(item.GetDataKeyValue("IDCLIENTE").ToString());

                if (idClienteNum == 0)
                {
                    try
                    {
                        if (item.OwnerTableView.Columns.FindByUniqueNameSafe("Id") != null && !string.IsNullOrEmpty(item["Id"].Text) && item["Id"].Text != "&nbsp;")
                            idClienteNum = v.validaNumInt(item["Id"].Text.Trim());
                    }
                    catch { }
                }

                if (idClienteNum == 0)
                {
                    try
                    {
                        if (item.OwnerTableView.Columns.FindByUniqueNameSafe("IDCLIENTE") != null && !string.IsNullOrEmpty(item["IDCLIENTE"].Text) && item["IDCLIENTE"].Text != "&nbsp;")
                            idClienteNum = v.validaNumInt(item["IDCLIENTE"].Text.Trim());
                    }
                    catch { }
                }

                if (idClienteNum == 0 && cod > 0)
                {
                    try
                    {
                        using (Datos.DB_9AE444_facturacionAvEntities dbAux = new Datos.DB_9AE444_facturacionAvEntities())
                        {
                            var venta = dbAux.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == cod);
                            if (venta != null && venta.idCliente.HasValue)
                            {
                                idClienteNum = venta.idCliente.Value;
                            }
                        }
                    }
                    catch { }
                }

                Session["idCliente"] = idClienteNum.ToString();
                lblIndexGrid.Text = e.Item.ItemIndex.ToString();

                Datos.CLIENTES clienteDetalle = db.CLIENTES.FirstOrDefault(a => a.codCliente == idClienteNum);
                lblDetallesCliente.Text = clienteDetalle == null ? "Cliente" : clienteDetalle.nombreRazonSocial;
                List<Datos.GTTELEFONOSPARAM> telefonosDetalle = db.GTTELEFONOSPARAM
                    .Where(a => a.idCliente == idClienteNum && a.estado == true
                        && a.descripcion != null && a.descripcion.Trim() != "")
                    .ToList();
                string telefonoDetalle = telefonosDetalle
                    .OrderByDescending(a => string.Equals(a.tipo, "movil", StringComparison.OrdinalIgnoreCase))
                    .ThenByDescending(a => a.sec)
                    .Select(a => a.descripcion)
                    .FirstOrDefault();
                if (string.IsNullOrWhiteSpace(telefonoDetalle) && clienteDetalle != null)
                {
                    telefonoDetalle = !string.IsNullOrWhiteSpace(clienteDetalle.celular)
                        ? clienteDetalle.celular
                        : !string.IsNullOrWhiteSpace(clienteDetalle.telefonoConvencional)
                            ? clienteDetalle.telefonoConvencional
                            : clienteDetalle.telefonoOfi;
                }

                string correoDetalle = db.GTEMAILPARAM
                    .Where(a => a.idCliente == idClienteNum && a.estado == true
                        && a.descripcion != null && a.descripcion.Trim() != "")
                    .OrderByDescending(a => a.sec)
                    .Select(a => a.descripcion)
                    .FirstOrDefault();
                if (string.IsNullOrWhiteSpace(correoDetalle) && clienteDetalle != null)
                    correoDetalle = !string.IsNullOrWhiteSpace(clienteDetalle.correo)
                        ? clienteDetalle.correo
                        : clienteDetalle.emailOfi;

                lblDetallesTelefono.Text = string.IsNullOrWhiteSpace(telefonoDetalle)
                    ? "Sin registrar"
                    : telefonoDetalle.Trim();
                lblDetallesCorreo.Text = string.IsNullOrWhiteSpace(correoDetalle)
                    ? "Sin registrar"
                    : correoDetalle.Trim();
                int tipoUsuarioDetalle = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
                lnkEditarDetallesCliente.Visible = EsPerfilAnalisis(tipoUsuarioDetalle) || UsuarioPuedeVerTodoEnFlujo(tipoUsuarioDetalle);
                lnkEditarDetallesCliente.NavigateUrl = "~/GestionTributaria/GTCLIENTESEDICION.aspx?nhcl="
                    + idClienteNum + "#seccion-credenciales";

                string consulta = "select sec, Institucion, NombreUsuario, Password from clientePassword where idCliente = " + idClienteNum;
                try
                {
                    DataTable dtClaves = ObtenerPrimeraTabla(sql.EjecutarConsulta(consulta, null));
                    rdgClaves.DataSource = dtClaves;
                    rdgClaves.DataBind();
                }
                catch
                {

                }

                string script = "function f(){ if (typeof abrirClavesModal === 'function') { abrirClavesModal(); } Sys.Application.remove_load(f);} Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "keyClavesModal_" + Guid.NewGuid().ToString("N"), script, true);
            }
            if (e.CommandName == "tramite")
            {

            }
        }
        private bool GestionarEstadoCotizacion(int idCotizacion, string nuevoEstado)
        {
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            if (tipoUsuario != 1 && tipoUsuario != 4 && tipoUsuario != 10)
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS cotizacion = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idCotizacion);
                if (cotizacion == null || !EsCotizacionPendiente(cotizacion.estado, cotizacion.estadoAprobado, cotizacion.aprobacion, cotizacion.vendido))
                    return false;

                List<Datos.GTCLIENTESSERVICIOS> serviciosCotizados = db.GTCLIENTESSERVICIOS
                    .Where(a => a.idCliente == cotizacion.idCliente &&
                                a.NumCotizacion == cotizacion.NumCotizacion &&
                                a.estado == "COTIZACION" &&
                                a.estadoEliminado != "SI")
                    .ToList()
                    .Where(a => EsCotizacionPendiente(a.estado, a.estadoAprobado, a.aprobacion, a.vendido))
                    .ToList();
                if (serviciosCotizados.Count == 0)
                    return false;

                foreach (Datos.GTCLIENTESSERVICIOS servicio in serviciosCotizados)
                {
                    servicio.estadoAprobado = nuevoEstado;
                    servicio.aprobacion = nuevoEstado;
                    servicio.estadoProceso = 2;
                }

                List<int> idsServicios = serviciosCotizados.Select(a => a.sec).ToList();
                int idUsuario = Convert.ToInt32(Session["userId"]);
                string nombreUsuario = db.Usuario
                    .Where(a => a.usu_secuencial == idUsuario)
                    .Select(a => a.usu_nombre)
                    .FirstOrDefault() ?? idUsuario.ToString();
                List<Datos.GTFLUJOESTADO> notificaciones = db.GTFLUJOESTADO
                    .Where(a => a.idServicioFlujo.HasValue && idsServicios.Contains(a.idServicioFlujo.Value) && a.origen == "VENTAS")
                    .ToList();

                foreach (Datos.GTFLUJOESTADO notificacion in notificaciones)
                {
                    notificacion.estado = "PROCESADO";
                    notificacion.atendido = true;
                    notificacion.respuestaLeido = true;
                    notificacion.fechaReceptor = DateTime.Now;
                    notificacion.mensajeReceptor = (nuevoEstado == "APROBADO" ? "Cotización aprobada por " : "Cotización rechazada por ") +
                        nombreUsuario;
                }

                db.SaveChanges();
                return true;
            }
        }

        private bool GestionarEstadoVenta(int idVenta, string nuevoEstado)
        {
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            if (tipoUsuario != 1 && tipoUsuario != 4 && tipoUsuario != 10)
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (venta == null || !EsVentaPendiente(venta.estado, venta.estadoAprobado))
                    return false;

                venta.estadoAprobado = nuevoEstado;
                venta.aprobacion = nuevoEstado == "APROBADO" ? "AUTORIZADO" : "RECHAZADO";
                if (nuevoEstado == "APROBADO" && (!venta.estadoProceso.HasValue || venta.estadoProceso.Value == 0 || venta.estadoProceso.Value == 1))
                    venta.estadoProceso = 2;
                else if (nuevoEstado == "RECHAZADO")
                    venta.estadoProceso = 1;

                int idUsuario = Convert.ToInt32(Session["userId"]);
                string nombreUsuario = db.Usuario
                    .Where(a => a.usu_secuencial == idUsuario)
                    .Select(a => a.usu_nombre)
                    .FirstOrDefault() ?? idUsuario.ToString();
                List<Datos.GTFLUJOESTADO> notificaciones = db.GTFLUJOESTADO
                    .Where(a => a.idServicioFlujo == idVenta && a.origen == "VENTAS")
                    .ToList();

                foreach (Datos.GTFLUJOESTADO notificacion in notificaciones)
                {
                    notificacion.estado = "PROCESADO";
                    notificacion.atendido = true;
                    notificacion.respuestaLeido = true;
                    notificacion.fechaReceptor = DateTime.Now;
                    notificacion.mensajeReceptor = (nuevoEstado == "APROBADO" ? "Venta aprobada por " : "Venta rechazada por ") +
                        nombreUsuario;
                }

                db.SaveChanges();
                return true;
            }
        }

        void grabaFlujoEstado(int cod, int idEstadoProc, string obs, int ddlAsignacion, string idServicio)
        {
            int idUser = Session["userId"] != null ? v.validaNumInt(Session["userId"].ToString()) : 0;
            int idReceptor = ddlAsignacion;
            //using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            //{
            //    DateTime fecha = DateTime.Today;//Convert.ToDateTime((item.FindControl("txtFechaObs") as RadDatePicker).SelectedDate);
            //    Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
            //    Boolean graba = false;
                
            //    try
            //    {
            //        p = db.GTFLUJOESTADO.Single(a => a.idServicioFlujo == cod && a.idEstadoProceso == idEstadoProc && a.idReceptor == idReceptor);
            //    }
            //    catch
            //    {
            //        graba = true;
            //    }
            //    p.mensajeEmisor = obs.Trim();
            //    p.fechaEmisor = fecha;
            //    p.idEstadoProceso = idEstadoProc;
            //    p.idEmisor = idUser;
            //    p.idReceptor = ddlAsignacion;
            //    p.estado = "PENDIENTE";
            //    p.idServicioFlujo = v.validaNumInt(idServicio);
            //    p.origen = "FLUJO";
            //    p.respuestaLeido = false;
            //    p.EmisorLeido = false;
            //    p.atendido = false;
            //    if (graba == true)
            //    {
            //        db.GTFLUJOESTADO.Add(p);
            //    }

            //    db.SaveChanges();
            //}
            Clases.sqlMetodos sql  = new Clases.sqlMetodos();
            sql.mensaje(v.validaNumInt (idServicio), obs.Trim(), idUser, idReceptor, "PENDIENTE", "FLUJO");


        }
        protected void Button1_Click(object sender, EventArgs e)
        {
           
            Boolean graba = false;
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            int sec = v.validaNumInt(lblIdMensaje.Text);
            int index = v.validaNumInt(lblIndexGrid.Text);
            int cod = v.validaNumInt(RadGrid1.Items[index]["COD"].Text);
            int idEstadoProc = v.validaNumInt((RadGrid1.Items[index].FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
            DropDownList ddlAsignacion = (DropDownList)RadGrid1.Items[index].FindControl("ddlAsignacion");
            int idEjecutivoCuenta = v.validaNumInt(RadGrid1.Items[index]["idEjecutivoCuenta"].Text);
            int idReceptor = v.validaNumInt(ddlAsignacion.SelectedValue);
            if (txtEnvio.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Ingrese una observación o mensaje');", true);
                return;
            }

            DateTime fecha = DateTime.Today;
            int idUser = Session["userId"] != null ? v.validaNumInt(Session["userId"].ToString()) : 0;


            for (int i = 0; i < chkAreasDestino .Items.Count -1; i++) { 
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
           if (chkAreasDestino .Items [i].Selected == true)
            sql.mensaje(cod, txtEnvio.Text.Trim(), idUser, v.validaNumInt (chkAreasDestino.Items[i].Value), "PENDIENTE", "FLUJO");
            }

            //Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();

            //try
            //{
            //    p = db.GTFLUJOESTADO.Single(a => a.idServicioFlujo == cod && a.idReceptor == idReceptor);
            //    lblIdMensaje.Text = p.sec.ToString();
            //}
            //catch
            //{
            //    p.estado = "PENDIENTE";
            //    p.idServicioFlujo = cod;
            //    p.fechaEmisor = DateTime.Today;
            //    p.idSecOriginal = 0;
            //    p.idEstadoProceso = idEstadoProc;
            //    p.mensajeEmisor = txtEnvio.Text.Trim();
            //    p.respuestaLeido = false;
            //    p.idReceptor = idReceptor;
            //    p.idEmisor = idUser;
            //    p.mensajeReceptor = null;
            //    p.fechaReceptor = null;
            //    p.EmisorLeido = false;
            //    p.origen = "FLUJO";
            //    p.atendido = false;
            //    db.GTFLUJOESTADO.Add(p);
            //    db.SaveChanges();
            //    return;
            //}
            //Clases.sqlMetodos sql = new Clases.sqlMetodos();
            ////if(p.respuestaLeido == true)
            ////{

            ////}
            ////else
            ////{
            //int? idEmisor = p.idEmisor;


            //if (idUser == idEmisor)
            //{
            //    sql.EjecutarComando("update GTFLUJOESTADO set emisorLeido = 'true' where sec = " + sec + "", null);
            //    p.idEstadoProceso = idEstadoProc;
            //    p.estado = "PENDIENTE";
            //    p.idServicioFlujo = cod;
            //    p.fechaEmisor = DateTime.Today;
            //    p.idSecOriginal = p.sec;
            //    p.mensajeEmisor = txtEnvio.Text.Trim();
            //    p.respuestaLeido = false;
            //    p.idReceptor = p.idReceptor;
            //    p.idEmisor = idUser;
            //    p.mensajeReceptor = null;
            //    p.fechaReceptor = null;
            //    p.origen = "FLUJO";
            //    p.atendido = false;
            //    db.GTFLUJOESTADO.Add(p);
            //    db.SaveChanges();

            //    return;
            //}
            //if (p.mensajeEmisor != null && p.mensajeReceptor != null)
            //{
            //    sql.EjecutarComando("update GTFLUJOESTADO set emisorLeido = 'true' where sec = " + sec + "", null);
            //    p.idEstadoProceso = idEstadoProc;
            //    p.estado = "PENDIENTE";
            //    p.idServicioFlujo = cod;
            //    p.fechaEmisor = DateTime.Today;
            //    p.idSecOriginal = p.sec;
            //    p.mensajeEmisor = txtEnvio.Text.Trim();
            //    p.respuestaLeido = false;
            //    p.idReceptor = p.idReceptor;
            //    p.idEmisor = idUser;
            //    p.mensajeReceptor = null;
            //    p.fechaReceptor = null;
            //    p.origen = "FLUJO";
            //    p.atendido = false;
            //    db.GTFLUJOESTADO.Add(p);
            //}
            //else
            //{
            //    p.respuestaLeido = true;
            //    p.estado = "PROCESADO";
            //    p.mensajeReceptor = txtEnvio.Text.Trim();
            //    p.fechaReceptor = DateTime.Today;
            //    p.idSecOriginal = p.sec;
            //    p.EmisorLeido = false;
            //}
            ////}
            //db.SaveChanges();

        }
        protected void imgInicio_Click(object sender, ImageClickEventArgs e)
        {
            cargaTipoUsuario();
        }

        protected void lnkInicio_Click(object sender, EventArgs e)
        {
            cargaTipoUsuario();
        }
        void cargaTipoUsuario()
        {
            int idUser = Session["userId"] != null ? v.validaNumInt(Session["userId"].ToString()) : 0;
            int idTipoUsuario = 0;
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    idTipoUsuario = int.Parse(db.Usuario.Single(a => a.usu_secuencial == idUser).tipoUsuario.ToString());
                }
                catch
                {

                }

            }
            //if (idTipoUsuario == 3)
            //    Response.Redirect("../Principal.aspx");
            //if (idTipoUsuario == 2)
            Response.Redirect("../Principal.aspx");
        }

        protected void txtNombreC_EntryRemoved(object sender, AutoCompleteEntryEventArgs e)
        {
            RadGrid1.CurrentPageIndex = 0;
            RadGrid1.Rebind();
        }

        //protected void RadTabStrip1_TabClick(object sender, RadTabStripEventArgs e)
        //{

        //}

        protected void ddlEstadoProc_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (EsVistaServicioCliente())
            {
                CambiarEstadoServicioCliente((DropDownList)sender);
                return;
            }
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int idIndex = RowNo.ItemIndex;
            int cod = v.validaNumInt(RadGrid1.Items[idIndex]["COD"].Text);
            int idEstadoProc = v.validaNumInt((RadGrid1.Items[idIndex].FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            int tipoUsuario = v.validaNumInt(Convert.ToString(Session["tipouser"]));

            if (!(tipoUsuario == 4 || tipoUsuario == 10 || EsPerfilGlobal(tipoUsuario)))
            {
                RadGrid1.Rebind();
                return;
            }

            string analistaAsignado;
            if (!IntentarTomarGestion(cod, usuarioId, out analistaAsignado))
            {
                RadGrid1.Rebind();
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "estadoGestionOcupada",
                    "alert('ESTA GESTIÓN YA ESTÁ SIENDO ATENDIDA POR OTRO ANALISTA');", true);
                return;
            }

            if (idEstadoProc == 1)
            {
                using (Datos.DB_9AE444_facturacionAvEntities dbVenta = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var vta = dbVenta.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == cod);
                    if (vta != null)
                    {
                        int idServicioVta = vta.idServicio ?? 0;
                        var srvVta = dbVenta.GTSERVICIOS.FirstOrDefault(s => s.idServicio == idServicioVta);
                        string descVta = srvVta != null ? (srvVta.descripcion ?? "") : "";
                        if (HerenciaStore.EsHerencia(idServicioVta, descVta))
                        {
                            string errorHerencia;
                            if (!HerenciaStore.PuedeFinalizar(cod, out errorHerencia))
                            {
                                ScriptManager.RegisterClientScriptBlock(this, GetType(), "bloqueoFinalizarHerencia",
                                    "alert(" + HerenciaStore.Serializador().Serialize(errorHerencia).Replace("<", "\\u003c") + ");", true);
                                RadGrid1.Rebind();
                                return;
                            }
                        }
                        if (AnexoPatrimonialStore.EsAnexoPatrimonial(idServicioVta, descVta))
                        {
                            var estadoAnalisis = AnexoPatrimonialStore.ObtenerEstadoAnalisis(cod);
                            if (!estadoAnalisis.PuedeFinalizar)
                            {
                                ScriptManager.RegisterClientScriptBlock(this, GetType(), "bloqueoFinalizarPatrimonial",
                                    "alert('El Anexo Patrimonial requiere validación de las 3 categorías (Inmuebles, Vehículos, Bienes Muebles), confirmación del análisis y generación del archivo ZIP antes de finalizar. Ingrese a la gestión para completar el flujo.');", true);
                                RadGrid1.Rebind();
                                return;
                            }
                        }
                    }
                }

                if (!VentasFlujoService.FinalizarVenta(cod, usuarioId))
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "errorFinalizar",
                        "alert('No fue posible finalizar la venta.');", true);
                }

                RadGrid1.Rebind();
                return;
            }

            if (idEstadoProc == 3 || idEstadoProc == 7 || idEstadoProc == 11)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "usarDevolucion",
                    "alert('Para devolver la venta use los botones de la columna DEVOLUCIÓN e ingrese una observación.');", true);
                RadGrid1.Rebind();
                return;
            }

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.estadoProceso = idEstadoProc;
                db.SaveChanges();
            }
        }

        private void CambiarEstadoServicioCliente(DropDownList lista)
        {
            var fila = (GridDataItem)lista.NamingContainer;
            int ventaId = v.validaNumInt(fila["COD"].Text);
            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            string estado = lista.SelectedValue;
            if (estado == "7" || estado == "6" || estado == "11")
            {
                string listaId = lista.ClientID;
                RadGrid1.Rebind();
                ScriptManager.RegisterStartupScript(this, GetType(), "devolucionEstadoCliente",
                    "var e=document.getElementById('" + listaId + "');if(e){var t=e.closest('tr').querySelector('.btn-popover-trigger');if(t)toggleGestionPopover(t);}", true);
                return;
            }
            try
            {
                bool electronico = FacturacionElectronicaFlujoService.EsVenta(ventaId);
                bool cambiado;
                if (electronico && estado != "3")
                {
                    string responsable;
                    cambiado = FacturacionElectronicaFlujoService.TomarGestion(ventaId, usuarioId, out responsable);
                    if (cambiado && estado == "1")
                    {
                        string servicio = ((LinkButton)fila.FindControl("lnkServicio")).Text;
                        if (servicio.IndexOf("FIRMA", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            Response.Redirect("FacturacionElectronica.aspx?servicio=" + ventaId);
                            return;
                        }
                    }
                }
                else cambiado = electronico ? FacturacionElectronicaFlujoService.LiberarGestion(ventaId, usuarioId)
                    : VentasFlujoService.GestionarServicioCliente(ventaId, usuarioId, estado);
                if (!cambiado) throw new InvalidOperationException("El servicio ya no está disponible en Servicio al Cliente o no tiene permisos para gestionarlo.");
            }
            catch (InvalidOperationException ex)
            {
                ScriptManager.RegisterStartupScript(this, GetType(), "estadoClienteError",
                    "alert(" + Newtonsoft.Json.JsonConvert.SerializeObject(ex.Message).Replace("<", "\\u003c") + ");", true);
            }
            RadGrid1.Rebind();
        }

        protected void ddlAsignacion_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!PuedeAsignarVentasAnalisis())
                throw new HttpException(403, "Solo el administrador y el coordinador de Análisis pueden asignar ventas.");

            DropDownList seleccion = (DropDownList)sender;
            GridDataItem fila = (GridDataItem)seleccion.NamingContainer;
            int ventaId = v.validaNumInt(fila["COD"].Text);
            int analistaId = v.validaNumInt(seleccion.SelectedValue);
            int coordinadorId = v.validaNumInt(Convert.ToString(Session["userId"]));
            if (VentasFlujoService.AsignarVentaAnalisis(ventaId, analistaId, coordinadorId))
                GestionTributaria.VentaHistorialService.Registrar(ventaId, coordinadorId, null, "ASIGNADA",
                    "Asignación de analista: " + analistaId, "ANALISIS");
            else
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "asignacionInvalida",
                    "alert('No se pudo asignar: revise el estado de la venta y que el analista esté activo.');", true);
            RadGrid1.Rebind();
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

        protected void RadGrid1_PageIndexChanged(object sender, GridPageChangedEventArgs e)
        {
            RadGrid1.Rebind();
        }

        protected void RadGrid1_SortCommand(object sender, GridSortCommandEventArgs e)
        {
            RadGrid1.Rebind();
        }

        protected void RadGrid1_PageSizeChanged(object sender, GridPageSizeChangedEventArgs e)
        {
            RadGrid1.Rebind();
        }

        //protected void rdgPagos_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        //{
        //    int idCli = 0;
        //    try
        //    {
        //        idCli = v.validaNumInt(txtNombreC.Entries[0].Value);
        //    }
        //    catch 
        //    {

        //    }

        //    CargaGrid(idCli);
        //}

        protected bool PuedeSolicitarBajaFilaFlujo(object codObj)
        {
            int idVenta = v.validaNumInt(Convert.ToString(codObj ?? string.Empty));
            int idUsuario = v.validaNumInt(Convert.ToString(Session["userId"] ?? string.Empty));
            if (idVenta <= 0 || idUsuario <= 0)
                return false;

            string msg;
            return BajaServicioAutorizacionService.UsuarioPuedeAccederVenta(idVenta, idUsuario, "PrincipalFlujo.aspx", out msg);
        }

        protected void btnCancelarBajaFlujo_Click(object sender, EventArgs e)
        {
            pnlModalSolicitudBajaFlujo.Visible = false;
            hfBajaVentaIdFlujo.Value = string.Empty;
            txtMotivoBajaFlujo.Text = string.Empty;
        }

        protected void btnConfirmarBajaFlujo_Click(object sender, EventArgs e)
        {
            int idVenta = v.validaNumInt(hfBajaVentaIdFlujo.Value);
            int idUsuario = v.validaNumInt(Convert.ToString(Session["userId"] ?? string.Empty));
            string motivo = (txtMotivoBajaFlujo.Text ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(motivo))
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "flujoMotivoReq",
                    "alert('Debe ingresar el motivo de la solicitud de desactivación.');", true);
                return;
            }

            var res = BajaServicioAutorizacionService.CrearSolicitudBaja(idVenta, idUsuario, motivo, "PrincipalFlujo.aspx");
            pnlModalSolicitudBajaFlujo.Visible = false;
            hfBajaVentaIdFlujo.Value = string.Empty;
            txtMotivoBajaFlujo.Text = string.Empty;

            ScriptManager.RegisterClientScriptBlock(this, GetType(), "flujoBajaRes",
                "alert('" + HttpUtility.JavaScriptStringEncode(res.Mensaje) + "');", true);
        }
    }
}
