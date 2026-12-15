using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class BandejaCasosAnalisis : UserControl
    {
        private readonly Clases.valida v = new Clases.valida();

        private bool PuedeAsignarVentasAnalisis()
        {
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            return tipoUsuario == 1 || tipoUsuario == 4 || tipoUsuario == 7 || tipoUsuario == 13;
        }

        private bool EsPerfilAnalisis(int tipoUsuario)
        {
            return tipoUsuario == 4 || tipoUsuario == 10;
        }

        private bool EsPerfilGlobal(int tipoUsuario)
        {
            return tipoUsuario == 1 || tipoUsuario == 7 || tipoUsuario == 13;
        }

        private bool UsuarioPuedeVerTodoEnFlujo(int tipoUsuario)
        {
            return EsPerfilGlobal(tipoUsuario);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null) return;

            var colAsig = RadGrid1.MasterTableView.GetColumnSafe("ASIGNACION");
            if (colAsig != null) colAsig.Display = PuedeAsignarVentasAnalisis();

            var colSolicitud = RadGrid1.MasterTableView.GetColumnSafe("SOLICITUDGESTION");
            if (colSolicitud != null) colSolicitud.Display = false;

            var colDestino = RadGrid1.MasterTableView.GetColumnSafe("DESTINODEVOLUCION");
            if (colDestino != null) colDestino.Display = false;

            var colFechaSri = RadGrid1.MasterTableView.GetColumnSafe("FECHADECLARACIONSRI");
            if (colFechaSri != null)
            {
                colFechaSri.Display = true;
                colFechaSri.HeaderText = "FECHA DECLARACIÓN";
                colFechaSri.HeaderStyle.Wrap = true;
                colFechaSri.ItemStyle.Wrap = false;
            }

            if (RadGrid1.CssClass.IndexOf("analysis-grid", StringComparison.Ordinal) < 0)
                RadGrid1.CssClass += " analysis-grid";

            if (!IsPostBack)
            {
                CargarServiciosFiltro();
            }
        }

        private void CargarServiciosFiltro()
        {
            if (ddlServicioFiltro == null) return;
            ddlServicioFiltro.DataSource = OrdenesDevolucionesService.ObtenerServiciosPermitidos();
            ddlServicioFiltro.DataTextField = "descripcion";
            ddlServicioFiltro.DataValueField = "idServicio";
            ddlServicioFiltro.DataBind();
            ddlServicioFiltro.Items.Insert(0, new ListItem("Todos", "0"));
        }

        public void FiltrarPorVenta(int ventaId)
        {
            if (ventaId <= 0) return;
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string proceso = db.GTCLIENTESSERVICIOS.Where(s => s.sec == ventaId).Select(s => s.proceso).FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(proceso) && txtProcesoFiltro != null)
                    txtProcesoFiltro.Text = proceso;
            }
            RadGrid1.CurrentPageIndex = 0;
            RadGrid1.Rebind();
        }

        protected void btnConsultarFiltro_Click(object sender, EventArgs e)
        {
            RadGrid1.CurrentPageIndex = 0;
            RadGrid1.Rebind();
        }

        protected void btnLimpiarFiltro_Click(object sender, EventArgs e)
        {
            if (txtClienteFiltro != null) txtClienteFiltro.Text = string.Empty;
            if (txtProcesoFiltro != null) txtProcesoFiltro.Text = string.Empty;
            if (ddlServicioFiltro != null) ddlServicioFiltro.SelectedIndex = 0;
            if (txtDesdeFiltro != null) txtDesdeFiltro.Text = string.Empty;
            if (txtHastaFiltro != null) txtHastaFiltro.Text = string.Empty;
            RadGrid1.CurrentPageIndex = 0;
            RadGrid1.Rebind();
        }

        private string ConstruirCondicion()
        {
            int idUser = Session["userId"] != null ? v.validaNumInt(Session["userId"].ToString()) : 0;
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            string cond = "";

            string clienteTexto = txtClienteFiltro != null ? txtClienteFiltro.Text.Trim().Replace("'", "''") : string.Empty;
            if (!string.IsNullOrEmpty(clienteTexto))
                cond += " AND (CLIENTES.nombreRazonSocial LIKE '%" + clienteTexto + "%' OR CLIENTES.numeroIdentificacion LIKE '%" + clienteTexto + "%')";

            string procesoTexto = txtProcesoFiltro != null ? txtProcesoFiltro.Text.Trim().Replace("'", "''") : string.Empty;
            if (!string.IsNullOrEmpty(procesoTexto))
                cond += " AND GTCLIENTESSERVICIOS.proceso LIKE '%" + procesoTexto + "%'";

            int servicioId = ddlServicioFiltro != null ? v.validaNumInt(ddlServicioFiltro.SelectedValue) : 0;
            if (servicioId > 0)
                cond += " AND GTCLIENTESSERVICIOS.idServicio = " + servicioId;

            DateTime fecha;
            if (txtDesdeFiltro != null && DateTime.TryParseExact(txtDesdeFiltro.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                cond += " AND GTCLIENTESSERVICIOS.fechaVenta >= '" + fecha.ToString("yyyyMMdd") + "'";

            if (txtHastaFiltro != null && DateTime.TryParseExact(txtHastaFiltro.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                cond += " AND GTCLIENTESSERVICIOS.fechaVenta <= '" + fecha.ToString("yyyyMMdd") + " 23:59:59'";

            if (!UsuarioPuedeVerTodoEnFlujo(tipoUsuario) && tipoUsuario == 10 && idUser > 0)
                cond += " AND GTCLIENTESSERVICIOS.asignacionUsuario = " + idUser;

            return cond;
        }

        private string ObtenerConsultaOrdenesEnAnalisis(string cond)
        {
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
                + " COALESCE(NULLIF(LTRIM(RTRIM(VENDEDOR.nombre)), ''), NULLIF(LTRIM(RTRIM(UsuarioVendedor.usu_nombre)), ''), '') AS VENDEDOR,"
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
                + " GTSERVICIOS.descripcion AS SERVICIO,"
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
                + " GTCLIENTESSERVICIOS.mesHasta,"
                + " ISNULL((SELECT TOP(1) MENSAJEEMISOR FROM GTFLUJOESTADO WHERE IDSERVICIOFLUJO = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC),'') AS MENSAJE,"
                + " ISNULL((SELECT TOP(1) MENSAJERECEPTOR FROM GTFLUJOESTADO WHERE IDSERVICIOFLUJO = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC),'') AS MENSAJERECEPTOR,"
                + " (select usu_nombre from usuario where usu_secuencial = CLIENTES.idEjecutivoCuenta) AS ejecutivoCuenta,"
                + " (select TOP(1) CONVERT(varchar(10), CAST(fechaEmisor AS DATETIME), 103) + ' ' + CONVERT(varchar(8), CAST(fechaEmisor AS DATETIME), 108)"
                + " from gtFlujoEstado where idServicioFlujo = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC) as fechaMensajeEnvio,"
                + " (select TOP(1) CONVERT(varchar(10), CAST(fechaReceptor AS DATETIME), 103) + ' ' + CONVERT(varchar(8), CAST(fechaReceptor AS DATETIME), 108)"
                + " from gtFlujoEstado where idServicioFlujo = GTCLIENTESSERVICIOS.SEC AND origen = 'FLUJO' ORDER BY GTFLUJOESTADO.SEC DESC) as fechaMensajeReceptor,"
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
                + " AND EXISTS (SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES O WITH (NOLOCK)"
                + " LEFT JOIN dbo.GTOrdenDevolucionGestion G WITH (NOLOCK) ON G.OrdenId = O.Id"
                + " WHERE O.VentaId = GTCLIENTESSERVICIOS.sec"
                + " AND GTCLIENTESSERVICIOS.idServicio IN (60,61,66,67,68,69)"
                + " AND O.Estado = 'PROCESAR'"
                + " AND ISNULL(GTCLIENTESSERVICIOS.estadoProceso,0) IN (2,6)"
                + " AND ((GTCLIENTESSERVICIOS.idServicio IN (66,67) AND G.OrdenId IS NULL)"
                + " OR (G.Departamento = 'ANALISIS' AND G.Etapa = 'ACEPTADA'"
                + " AND (GTCLIENTESSERVICIOS.idServicio NOT IN (68,69) OR G.Aceptacion = 'ACEPTADA'))))"
                + " " + cond
                + " ORDER BY GTCLIENTESSERVICIOS.sec DESC";
        }

        protected void RadGrid1_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            try
            {
                var sql = new Clases.sqlMetodos();
                DataSet ds = sql.EjecutarConsulta(ObtenerConsultaOrdenesEnAnalisis(ConstruirCondicion()), null);
                DataTable dt = ds != null && ds.Tables.Count > 0 ? ds.Tables[0] : new DataTable();
                RadGrid1.DataSource = dt;
            }
            catch
            {
                RadGrid1.DataSource = new DataTable();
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

        protected void RadGrid1_ItemDataBound(object sender, GridItemEventArgs e)
        {
            if (!(e.Item is GridDataItem)) return;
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

            if (ddlAsignacion != null)
            {
                ddlAsignacion.Items.Insert(0, "Seleccione");
                try { ddlAsignacion.SelectedValue = idAsignacion; } catch { }
            }

            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            int idUsuario = Session["userId"] == null ? 0 : v.validaNumInt(Session["userId"].ToString());
            int idAnalistaAsignado = v.validaNumInt(idAsignacion);
            bool esAnalista = EsPerfilAnalisis(tipoUsuario);
            bool bloqueadaPorOtro = esAnalista && idAnalistaAsignado > 0 && idAnalistaAsignado != idUsuario;
            int estadoActual = v.validaNumInt(estadoProceso);
            bool gestionAccesible = estadoActual == 2 || estadoActual == 6 || tipoUsuario == 1;
            string nombreAnalista = Convert.ToString(DataBinder.Eval(item.DataItem, "ANALISTAASIGNADO"));

            if (lblBloqueoAnalista != null)
            {
                lblBloqueoAnalista.Visible = idAnalistaAsignado > 0 && gestionAccesible;
                lblBloqueoAnalista.Text = idAnalistaAsignado == idUsuario
                    ? "En gestión por ti"
                    : "En gestión por " + (string.IsNullOrWhiteSpace(nombreAnalista) ? "otro analista" : nombreAnalista);
            }
            if (btnLiberarGestion != null)
                btnLiberarGestion.Visible = (tipoUsuario == 1 || (esAnalista && idAnalistaAsignado == idUsuario)) && gestionAccesible;
            if (lnkServicio != null) lnkServicio.Enabled = !bloqueadaPorOtro && gestionAccesible;
            if (lnkClaves != null) lnkClaves.Enabled = !bloqueadaPorOtro;

            string[] controlesGestion = { "txtGestionRetorno", "ddlDestinoComercial", "btnDevolverComercial", "btnDevolverAnalisis", "btnDevolverServicio", "btnDevolverCobranza" };
            foreach (string idControl in controlesGestion)
            {
                WebControl control = item.FindControl(idControl) as WebControl;
                if (control != null) control.Enabled = !bloqueadaPorOtro;
            }
            if (bloqueadaPorOtro)
            {
                if (lnkServicio != null && lblBloqueoAnalista != null) lnkServicio.ToolTip = lblBloqueoAnalista.Text;
                if (lnkClaves != null && lblBloqueoAnalista != null) lnkClaves.ToolTip = lblBloqueoAnalista.Text;
            }
            if (ddlAsignacion != null) ddlAsignacion.Visible = PuedeAsignarVentasAnalisis() && gestionAccesible;

            string origen = HistorialDevueltasService.NombreDepartamento(Convert.ToString(DataBinder.Eval(item.DataItem, "DEPARTAMENTOORIGEN")));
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

            if (ddlNovedades != null)
            {
                ddlNovedades.Items.Insert(0, "Seleccione");
                try { ddlNovedades.SelectedValue = idNovedades; } catch { }
            }

            if (ddlEstadoProc != null)
            {
                try
                {
                    ddlEstadoProc.SelectedValue = "2";
                    ddlEstadoProc.SelectedValue = estadoProceso;
                    ddlEstadoProc.Enabled = PuedeDevolverDesdeAnalisis(estadoProceso) && !bloqueadaPorOtro;
                }
                catch { }
            }

            try
            {
                object valVendedor = DataBinder.Eval(item.DataItem, "VENDEDOR");
                string vendedorTexto = valVendedor != null && valVendedor != DBNull.Value ? valVendedor.ToString() : item["VENDEDOR"].Text;
                if (!string.IsNullOrWhiteSpace(vendedorTexto) && vendedorTexto != "&nbsp;")
                    item["VENDEDOR"].Text = PrincipalFlujo.FormatearInicialYApellido(vendedorTexto);

                object valEjecutivo = DataBinder.Eval(item.DataItem, "ejecutivoCuenta");
                string ejecutivoTexto = valEjecutivo != null && valEjecutivo != DBNull.Value ? valEjecutivo.ToString() : item["ejecutivoCuenta"].Text;
                if (!string.IsNullOrWhiteSpace(ejecutivoTexto) && ejecutivoTexto != "&nbsp;")
                    item["ejecutivoCuenta"].Text = PrincipalFlujo.FormatearInicialYApellido(ejecutivoTexto);
            }
            catch { }
        }

        private bool IntentarTomarGestion(int idVenta, int idUsuario, out string analistaAsignado)
        {
            analistaAsignado = string.Empty;
            if (idVenta <= 0 || idUsuario <= 0) return false;
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            if (!EsPerfilAnalisis(tipoUsuario)) return true;

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (venta == null) return false;
                if (venta.asignacionUsuario == null || venta.asignacionUsuario == 0)
                {
                    venta.asignacionUsuario = idUsuario;
                    db.SaveChanges();
                    return true;
                }
                if (venta.asignacionUsuario == idUsuario) return true;
                analistaAsignado = db.Usuario.Where(u => u.usu_secuencial == venta.asignacionUsuario).Select(u => u.usu_nombre).FirstOrDefault() ?? "otro analista";
                return false;
            }
        }

        private bool LiberarGestion(int idVenta, int idUsuario)
        {
            if (idVenta <= 0 || idUsuario <= 0) return false;
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (venta == null) return false;
                if (tipoUsuario != 1 && venta.asignacionUsuario != idUsuario) return false;
                venta.asignacionUsuario = null;
                db.SaveChanges();
                return true;
            }
        }

        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {
            var db = new Datos.DB_9AE444_facturacionAvEntities();
            GridDataItem item = e.Item as GridDataItem;
            if (item == null) return;

            if (e.CommandName == "SolicitarBaja")
            {
                int idVenta = v.validaNumInt(Convert.ToString(e.CommandArgument));
                if (idVenta <= 0) idVenta = v.validaNumInt(item["COD"].Text);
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
                hfBajaVentaIdFlujo.Value = idVenta.ToString(CultureInfo.InvariantCulture);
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
                || e.CommandName == "DevolverServicioCliente" || e.CommandName == "DevolverCobranza")
            {
                int idVenta = v.validaNumInt(item["COD"].Text);
                TextBox textoGestion = item.FindControl("txtGestionRetorno") as TextBox;
                string observacion = textoGestion == null ? string.Empty : textoGestion.Text.Trim();
                int idUsuario = v.validaNumInt(Convert.ToString(Session["userId"]));
                string analistaAsignado;
                if (!IntentarTomarGestion(idVenta, idUsuario, out analistaAsignado))
                {
                    RadGrid1.Rebind();
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "gestionOcupada",
                        "alert('ESTA GESTIÓN YA ESTÁ SIENDO ATENDIDA POR OTRO ANALISTA');", true);
                    return;
                }
                string destino = e.CommandName == "DevolverComercial" ? "COMERCIAL"
                    : e.CommandName == "DevolverAnalisis" ? "ANALISIS"
                    : e.CommandName == "DevolverServicioCliente" ? "SERVICIO_CLIENTE" : "COBRANZA";
                int estadoDestino = destino == "COMERCIAL" ? 7
                    : destino == "ANALISIS" ? 6
                    : destino == "SERVICIO_CLIENTE" ? 3 : 11;
                int receptorComercial = 0;
                DropDownList ddlDestinoComercial = item.FindControl("ddlDestinoComercial") as DropDownList;
                if (destino == "COMERCIAL" && ddlDestinoComercial != null)
                    receptorComercial = v.validaNumInt(ddlDestinoComercial.SelectedValue);

                bool actualizado = PuedeEnviarGestionA(item["estadoProceso"].Text, estadoDestino)
                    && VentasFlujoService.DevolverVenta(idVenta, destino, observacion, idUsuario, receptorComercial);

                RadGrid1.Rebind();
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "gestionRetorno",
                    "alert('" + (actualizado ? "GESTIÓN ENVIADA CORRECTAMENTE" : "INGRESE UNA OBSERVACIÓN Y VERIFIQUE SUS PERMISOS") + "');", true);
                return;
            }

            if (e.CommandName == "Ingresar")
            {
                int cod = v.validaNumInt(item["COD"].Text);
                int idEstadoProc = v.validaNumInt(item["estadoProceso"].Text);
                if (idEstadoProc != 2 && idEstadoProc != 6)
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
                Session["idCliente"] = item["Id"].Text;
                Session["IdServicio"] = cod;
                int idCli = v.validaNumInt(item["Id"].Text);
                var servicioInfo = db.GTCLIENTESSERVICIOS.Where(a => a.sec == cod).Select(a => a.idServicio).FirstOrDefault();
                int idServParam = servicioInfo ?? 0;

                if (OrdenesDevolucionesService.EsServicioRetencionIvaId(idServParam))
                {
                    Response.Redirect("~/GestionTributaria/AnalisisArrastre.aspx?ventaId=" + cod + "&idCli=" + idCli);
                }
                else if (idServParam == OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId)
                {
                    Response.Redirect("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta=" + cod);
                }
                else if (idServParam == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId)
                {
                    Response.Redirect("~/GestionTributaria/AnalisisRentaNaturalesFlujo.aspx?venta=" + cod);
                }
                else if (OrdenesDevolucionesService.EsReclamoRentaId(idServParam))
                {
                    Response.Redirect("~/GestionTributaria/AnalisisReclamoRenta.aspx?venta=" + cod);
                }
                else
                {
                    Response.Redirect("~/GestionTributaria/Inicio.aspx?idCli=" + idCli + "&idServicio=" + cod);
                }
                return;
            }

            if (e.CommandName == "Claves")
            {
                int cod = v.validaNumInt(item.GetDataKeyValue("COD") != null ? item.GetDataKeyValue("COD").ToString() : item["COD"].Text);
                int idClienteNum = 0;
                if (item.GetDataKeyValue("Id") != null) idClienteNum = v.validaNumInt(item.GetDataKeyValue("Id").ToString());
                if (idClienteNum == 0 && item.GetDataKeyValue("IDCLIENTE") != null) idClienteNum = v.validaNumInt(item.GetDataKeyValue("IDCLIENTE").ToString());
                if (idClienteNum == 0 && cod > 0)
                {
                    var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == cod);
                    if (venta != null && venta.idCliente.HasValue) idClienteNum = venta.idCliente.Value;
                }
                Session["idCliente"] = idClienteNum.ToString();

                Datos.CLIENTES clienteDetalle = db.CLIENTES.FirstOrDefault(a => a.codCliente == idClienteNum);
                lblDetallesCliente.Text = clienteDetalle == null ? "Cliente" : clienteDetalle.nombreRazonSocial;
                string telefonoDetalle = db.GTTELEFONOSPARAM
                    .Where(a => a.idCliente == idClienteNum && a.estado == true && a.descripcion != null && a.descripcion.Trim() != "")
                    .ToList()
                    .OrderByDescending(a => string.Equals(a.tipo, "movil", StringComparison.OrdinalIgnoreCase))
                    .ThenByDescending(a => a.sec)
                    .Select(a => a.descripcion)
                    .FirstOrDefault();
                if (string.IsNullOrWhiteSpace(telefonoDetalle) && clienteDetalle != null)
                    telefonoDetalle = !string.IsNullOrWhiteSpace(clienteDetalle.celular) ? clienteDetalle.celular
                        : !string.IsNullOrWhiteSpace(clienteDetalle.telefonoConvencional) ? clienteDetalle.telefonoConvencional : clienteDetalle.telefonoOfi;

                string correoDetalle = db.GTEMAILPARAM
                    .Where(a => a.idCliente == idClienteNum && a.estado == true && a.descripcion != null && a.descripcion.Trim() != "")
                    .OrderByDescending(a => a.sec)
                    .Select(a => a.descripcion)
                    .FirstOrDefault();
                if (string.IsNullOrWhiteSpace(correoDetalle) && clienteDetalle != null)
                    correoDetalle = !string.IsNullOrWhiteSpace(clienteDetalle.correo) ? clienteDetalle.correo : clienteDetalle.emailOfi;

                lblDetallesTelefono.Text = string.IsNullOrWhiteSpace(telefonoDetalle) ? "Sin registrar" : telefonoDetalle.Trim();
                lblDetallesCorreo.Text = string.IsNullOrWhiteSpace(correoDetalle) ? "Sin registrar" : correoDetalle.Trim();

                int tipoUsuarioDetalle = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
                lnkEditarDetallesCliente.Visible = EsPerfilAnalisis(tipoUsuarioDetalle) || UsuarioPuedeVerTodoEnFlujo(tipoUsuarioDetalle);
                lnkEditarDetallesCliente.NavigateUrl = "~/GestionTributaria/GTCLIENTESEDICION.aspx?nhcl=" + idClienteNum + "#seccion-credenciales";

                var sql = new Clases.sqlMetodos();
                try
                {
                    DataSet dsClaves = sql.EjecutarConsulta("select sec, Institucion, NombreUsuario, Password from clientePassword where idCliente = " + idClienteNum, null);
                    rdgClaves.DataSource = dsClaves != null && dsClaves.Tables.Count > 0 ? dsClaves.Tables[0] : new DataTable();
                    rdgClaves.DataBind();
                }
                catch { }

                string script = "function f(){ if (typeof abrirClavesModal === 'function') { abrirClavesModal(); } Sys.Application.remove_load(f);} Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "keyClavesModal_" + Guid.NewGuid().ToString("N"), script, true);
            }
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
                VentaHistorialService.Registrar(ventaId, coordinadorId, null, "ASIGNADA", "Asignación de analista: " + analistaId, "ANALISIS");
            else
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "asignacionInvalida",
                    "alert('No se pudo asignar: revise el estado de la venta y que el analista esté activo.');", true);
            RadGrid1.Rebind();
        }

        protected void ddlEstadoProc_SelectedIndexChanged(object sender, EventArgs e)
        {
            GridDataItem row = ((DropDownList)sender).Parent.Parent as GridDataItem;
            int cod = v.validaNumInt(row["COD"].Text);
            int idEstadoProc = v.validaNumInt(((DropDownList)sender).SelectedValue);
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
                if (!VentasFlujoService.FinalizarVenta(cod, usuarioId))
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "errorFinalizar", "alert('No fue posible finalizar la venta.');", true);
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
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.estadoProceso = idEstadoProc;
                db.SaveChanges();
            }
        }

        protected void ddlNovedades_SelectedIndexChanged(object sender, EventArgs e) { }
        protected void txtFechaAnalisis_SelectedDateChanged(object sender, Telerik.Web.UI.Calendar.SelectedDateChangedEventArgs e) { }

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

        protected string RenderTelefonoCliente(object telefonoObj, object idClienteObj, object idObj)
        {
            string telefono = Convert.ToString(telefonoObj ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(telefono))
                return "<span class=\"flujo-telefono-empty\">Sin teléfono</span>";
            string telefonoCodificado = Server.HtmlEncode(telefono);
            return "<span class=\"flujo-telefono-text\">" + telefonoCodificado + "</span>";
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

        protected string FormatearPeriodo(object mesInicio, object anioInicio, object mesFin, object anioFin)
        {
            string aIni = Convert.ToString(anioInicio ?? "").Trim();
            string mIni = Convert.ToString(mesInicio ?? "").Trim();
            string aFin = Convert.ToString(anioFin ?? "").Trim();
            string mFin = Convert.ToString(mesFin ?? "").Trim();
            if (!string.IsNullOrEmpty(aIni) && !string.IsNullOrEmpty(aFin) && aIni != aFin)
                return Server.HtmlEncode(aIni + " - " + aFin);
            if (!string.IsNullOrEmpty(aIni))
                return Server.HtmlEncode(aIni);
            if (!string.IsNullOrEmpty(mIni) || !string.IsNullOrEmpty(mFin))
                return Server.HtmlEncode((mIni + " " + mFin).Trim());
            return "—";
        }

        protected string CssPrioridadValor(object prioridad)
        {
            string valor = Convert.ToString(prioridad ?? "").Trim().ToUpperInvariant();
            if (valor == "CRITICO") return "value-priority-badge value-priority-critico";
            if (valor == "ALTO") return "value-priority-badge value-priority-alto";
            if (valor == "MEDIO") return "value-priority-badge value-priority-medio";
            return "value-priority-badge value-priority-bajo";
        }

        protected string TextoPrioridadValor(object prioridad)
        {
            string valor = Convert.ToString(prioridad ?? "").Trim().ToUpperInvariant();
            if (valor == "CRITICO") return "CRÍTICA";
            if (valor == "ALTO") return "ALTA";
            if (valor == "MEDIO") return "MEDIA";
            return "BAJA";
        }

        protected string FormatearValorCliente(object valor)
        {
            decimal monto;
            if (!decimal.TryParse(Convert.ToString(valor, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out monto))
                monto = 0m;
            return monto.ToString("C2", CultureInfo.GetCultureInfo("es-EC"));
        }

        protected string MostrarSolicitud(object mensaje, object remitente, object perfil)
        {
            return Convert.ToString(mensaje ?? string.Empty).Trim();
        }

        protected bool EsRegistroCotizacion(object estadoRegistro)
        {
            return string.Equals(Convert.ToString(estadoRegistro ?? "").Trim(), "COTIZACION", StringComparison.OrdinalIgnoreCase);
        }

        protected string TextoEstadoAprobacionVenta(object estadoAprobacion)
        {
            return Convert.ToString(estadoAprobacion ?? string.Empty).Trim();
        }

        protected string CssDecisionCotizacion(object estadoAprobacion)
        {
            return "quote-decision-badge";
        }

        protected bool PuedeDevolverDesdeAnalisis(object estadoProceso)
        {
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            if (!(tipoUsuario == 4 || tipoUsuario == 10 || EsPerfilGlobal(tipoUsuario))) return false;
            int estado = v.validaNumInt(Convert.ToString(estadoProceso ?? string.Empty));
            return estado == 2 || estado == 6;
        }

        protected bool PuedeEnviarGestionA(object estadoProceso, int estadoDestino)
        {
            int actual = v.validaNumInt(Convert.ToString(estadoProceso ?? string.Empty));
            int tipoUsuario = Session["tipouser"] == null ? 0 : v.validaNumInt(Session["tipouser"].ToString());
            if (actual == estadoDestino) return false;
            return tipoUsuario == 1 || ((tipoUsuario == 4 || tipoUsuario == 10 || EsPerfilGlobal(tipoUsuario)) && (actual == 2 || actual == 6) && (estadoDestino == 7 || estadoDestino == 3 || estadoDestino == 11));
        }

        protected bool MostrarEnvioServicioCliente(object estadoProceso, object servicio)
        {
            return PuedeEnviarGestionA(estadoProceso, 3);
        }

        protected bool PuedeSolicitarBajaFilaFlujo(object codObj)
        {
            int idVenta = v.validaNumInt(Convert.ToString(codObj ?? string.Empty));
            int idUsuario = v.validaNumInt(Convert.ToString(Session["userId"] ?? string.Empty));
            if (idVenta <= 0 || idUsuario <= 0) return false;
            string msg;
            return BajaServicioAutorizacionService.UsuarioPuedeAccederVenta(idVenta, idUsuario, "PrincipalFlujo.aspx", out msg);
        }

        protected string GetInstitucionBadgeClass(object institucionObj)
        {
            string inst = Convert.ToString(institucionObj ?? string.Empty).Trim().ToUpperInvariant();
            if (inst.Contains("SRI")) return "inst-badge inst-badge-sri";
            if (inst.Contains("IESS")) return "inst-badge inst-badge-iess";
            if (inst.Contains("MUNICIP")) return "inst-badge inst-badge-municipio";
            if (inst.Contains("SUPER")) return "inst-badge inst-badge-super";
            return "inst-badge inst-badge-default";
        }
    }
}
