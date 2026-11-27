<%@ Page Title="Seguimiento de trámites" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Import Namespace="System" %>
<%@ Import Namespace="System.Collections.Generic" %>
<%@ Import Namespace="System.Configuration" %>
<%@ Import Namespace="System.Data" %>
<%@ Import Namespace="System.Data.SqlClient" %>
<%@ Import Namespace="System.Diagnostics" %>
<%@ Import Namespace="System.Globalization" %>
<%@ Import Namespace="System.IO" %>
<%@ Import Namespace="System.Linq" %>
<%@ Import Namespace="System.Text" %>
<%@ Import Namespace="AspxMvc.GestionTributaria" %>

<script runat="server">
    private string CadenaConexion
    {
        get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (Session["userName"] == null)
        {
            Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            return;
        }

        Server.ScriptTimeout = 1200;
        if (!IsPostBack)
        {
            CargarEstados();
            CargarPantalla();
        }
    }

    protected void Page_PreRender(object sender, EventArgs e)
    {
        lblMensajeDetalle.Text = pnlDetalle.Visible ? lblMensaje.Text : string.Empty;
        lblMensaje.Visible = !pnlDetalle.Visible;
    }

    private bool ExisteEstructura()
    {
        const string sql = @"
SELECT CASE
    WHEN OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITES','U') IS NOT NULL
     AND OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITESLOG','U') IS NOT NULL
     AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','tramiteEnLinea') IS NOT NULL
     AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','fechaRespuestaProvidencia') IS NOT NULL
     AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','fechaEmision') IS NOT NULL
     AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','observacion') IS NOT NULL
     AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','formaPagoManual') IS NOT NULL
     AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','numeroNotaCredito') IS NOT NULL
     AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','fechaResolucionFirme') IS NOT NULL
     AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','resolucionValidada') IS NOT NULL
     AND OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITESPROVIDENCIA','U') IS NOT NULL
    THEN 1 ELSE 0 END";

        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(sql, cn))
        {
            cn.Open();
            return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }
    }

    private void CargarPantalla()
    {
        bool disponible = ExisteEstructura();
        pnlSinEstructura.Visible = !disponible;
        pnlContenido.Visible = disponible;
        if (!disponible)
        {
            lblMensaje.Text = "Falta la estructura actualizada de Seguimiento. Verifique las migraciones db/20261001_002_seguimiento_multiples_providencias.sql y db/20261024_001_seguimiento_resolucion_definitiva.sql.";
            return;
        }

        CargarResumen();
        CargarGrid();
    }

    protected void btnActualizarWorker_Click(object sender, EventArgs e)
    {
        lblMensaje.Text = string.Empty;
        CargarPantalla();
        int sec;
        if (pnlDetalle.Visible && int.TryParse(hfSec.Value, out sec)) CargarDetalle(sec);
    }

    private void CargarEstados()
    {
        ddlEstado.Items.Clear();
        ddlEstado.Items.Add(new ListItem("Todos los estados", ""));
        ddlEstado.Items.Add(new ListItem("En seguimiento", "EN_SEGUIMIENTO"));
        ddlEstado.Items.Add(new ListItem("Notificado", "NOTIFICADO"));
        ddlEstado.Items.Add(new ListItem("Providencia", "PROVIDENCIA"));
        ddlEstado.Items.Add(new ListItem("Contestación", "CONTESTACION"));
        ddlEstado.Items.Add(new ListItem("En negociación", "EN_NEGOCIACION"));
        ddlEstado.Items.Add(new ListItem("Acreditación", "ACREDITACION"));
        ddlEstado.Items.Add(new ListItem("Finalizado", "FINALIZADO"));
    }

    private void CargarResumen()
    {
        const string sql = @"
SELECT COUNT(1) total,
       SUM(CASE WHEN activo=1 AND estadoCrm<>'FINALIZADO' THEN 1 ELSE 0 END) activos,
       SUM(CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(estadoSri,''))))='NOTIFICADO' THEN 1 ELSE 0 END) notificados,
       SUM(CASE WHEN nroProvidencia IS NOT NULL OR pdfProvidencia IS NOT NULL THEN 1 ELSE 0 END) providencias,
       SUM(CASE WHEN estadoCrm='FINALIZADO' THEN 1 ELSE 0 END) finalizados,
       SUM(CASE WHEN ultimoError IS NOT NULL AND LTRIM(RTRIM(ultimoError))<>'' THEN 1 ELSE 0 END) conError
FROM dbo.GTSEGUIMIENTOTRAMITES;";

        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(sql, cn))
        {
            cn.Open();
            using (SqlDataReader dr = cmd.ExecuteReader())
            {
                if (!dr.Read()) return;
                lblTotal.Text = Entero(dr["total"]);
                lblActivos.Text = Entero(dr["activos"]);
                lblNotificados.Text = Entero(dr["notificados"]);
                lblProvidencias.Text = Entero(dr["providencias"]);
                lblFinalizados.Text = Entero(dr["finalizados"]);
                lblErrores.Text = Entero(dr["conError"]);
            }
        }
    }

    private static string Entero(object valor)
    {
        return valor == DBNull.Value ? "0" : Convert.ToInt32(valor).ToString(CultureInfo.InvariantCulture);
    }

    private bool ExisteEstructuraLiquidacion()
    {
        const string sql = @"
SELECT CASE WHEN OBJECT_ID('dbo.GTLiquidacionDevolucion', 'U') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion', 'Id') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion', 'TramiteId') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion', 'Estado') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion', 'TotalHonorarios') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion', 'NumeroFacturaHonorarios') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion', 'FechaRegistro') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion', 'FechaAceptacionCliente') IS NOT NULL
 THEN 1 ELSE 0 END";

        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(sql, cn))
        {
            cn.Open();
            return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }
    }

    private void CargarGrid()
    {
        bool tieneLiquidacion = ExisteEstructuraLiquidacion();
        lblAvisoLiquidacion.Visible = !tieneLiquidacion;
        StringBuilder sql = new StringBuilder(@"
SELECT g.sec," + (AspxMvc.GestionTributaria.OrdenesDevolucionesGestionService.EstructuraDisponible()
            ? @"CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES OD JOIN dbo.GTOrdenDevolucionGestion GD ON GD.OrdenId=OD.Id
                WHERE OD.VentaId=o.VentaId AND GD.Etapa='EN_SEGUIMIENTO') THEN 1 ELSE 0 END AS bit)"
            : "CAST(0 AS bit)") + @" AS EsOrdenDevolucion,
       'TRM-' + RIGHT('000000'+CONVERT(VARCHAR(12),g.sec),6) AS nroProceso,
       g.nombreRazonSocial,g.tipoTramite,g.detalle,g.valorSolicitado,g.fechaIngreso,
       COALESCE(NULLIF(LTRIM(RTRIM(ta.Institucion)),''),NULLIF(LTRIM(RTRIM(v.institucion)),''),'—') AS institucion,
       g.tramiteNum,g.tramiteEnLinea,g.estadoSri,g.estadoCrm,
       CASE
         WHEN UPPER(LTRIM(RTRIM(ISNULL(g.estadoSri,''))))='CONTESTACION' OR g.estadoCrm='CONTESTACION' OR g.nroContestacion IS NOT NULL OR g.pdfContestacion IS NOT NULL THEN 'CONTESTACION'
         WHEN g.estadoCrm='EN_NEGOCIACION' OR UPPER(LTRIM(RTRIM(ISNULL(g.estadoSri,''))))='PROVIDENCIA' OR g.estadoCrm='PROVIDENCIA' OR g.nroProvidencia IS NOT NULL OR g.pdfProvidencia IS NOT NULL OR EXISTS (SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITESPROVIDENCIA p WHERE p.idSeguimiento=g.sec) THEN 'EN NEGOCIACION'
         WHEN UPPER(LTRIM(RTRIM(ISNULL(g.estadoSri,''))))='NOTIFICADO' OR g.estadoCrm='NOTIFICADO' THEN 'NOTIFICADO'
         ELSE NULL END AS estadoSriVista,
       g.nroProvidencia,g.pdfProvidencia,
       g.fechaLimite,g.fechaIngresoSri,g.nroContestacion,g.pdfContestacion,g.fechaContestacion,
       g.fechaRespuestaProvidencia,g.valorAprobado,g.valorAprobadoIntereses,g.valorDeudaCompensada,g.valorDevolucionCompensada,g.formaPago,g.fechaEmision,g.observacion,g.fechaAcreditacionFinal,
       g.fechaEstimadaVencimiento,g.mesAprobacion,g.comisionista,g.mesAnioIngreso,
       g.tasa,g.tasaExito,g.tasaVenta,g.ventaPronosticada,g.ventaAproximada,
       g.ultimaRevision,g.ultimaRevisionExitosa,g.ultimoError,g.intentosFallidos,g.activo,v.NegociacionConNumeros,v.idServicio AS ServicioVentaId,
       ISNULL(g.resolucionValidada, 0) AS resolucionValidada,
       " + (tieneLiquidacion ? "ISNULL(liq.Estado, '') AS EstadoLiquidacion, liq.TotalHonorarios, ISNULL(liq.NumeroFacturaHonorarios, '') AS NumeroFacturaHonorarios, liq.FechaRegistro AS FechaRegistroLiq, liq.FechaAceptacionCliente AS FechaAceptacionLiq," : "CAST('' AS NVARCHAR(30)) AS EstadoLiquidacion, CAST(NULL AS DECIMAL(18,2)) AS TotalHonorarios, CAST('' AS NVARCHAR(100)) AS NumeroFacturaHonorarios, CAST(NULL AS DATETIME) AS FechaRegistroLiq, CAST(NULL AS DATETIME) AS FechaAceptacionLiq,") + @"
       (SELECT COUNT(1) FROM dbo.GTSEGUIMIENTOTRAMITESPROVIDENCIA p WHERE p.idSeguimiento=g.sec) AS cantidadProvidencias
FROM dbo.GTSEGUIMIENTOTRAMITES g
LEFT JOIN dbo.AnalisisOportunidadTramite o ON o.Id=g.idOportunidad
LEFT JOIN dbo.GTCLIENTESSERVICIOS v ON v.sec=o.VentaId
OUTER APPLY (SELECT TOP 1 t.Institucion FROM dbo.GTANALISISTRAMITES t WHERE t.idVenta=o.VentaId ORDER BY t.sec DESC) ta
 " + (tieneLiquidacion ? "OUTER APPLY (SELECT TOP 1 l.Estado, l.TotalHonorarios, l.NumeroFacturaHonorarios, l.FechaRegistro, l.FechaAceptacionCliente FROM dbo.GTLiquidacionDevolucion l WHERE l.TramiteId=g.sec ORDER BY l.Id DESC) liq" : "") + @"
WHERE 1=1 ");

        List<SqlParameter> parametros = new List<SqlParameter>();
        string buscar = (txtBuscar.Text ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            sql.Append(" AND (g.nombreRazonSocial LIKE @buscar OR g.tramiteNum LIKE @buscar OR g.tipoTramite LIKE @buscar OR g.detalle LIKE @buscar) ");
            parametros.Add(new SqlParameter("@buscar", "%" + buscar + "%"));
        }

        if (!string.IsNullOrWhiteSpace(ddlEstado.SelectedValue))
        {
            sql.Append(" AND g.estadoCrm=@estado ");
            parametros.Add(new SqlParameter("@estado", ddlEstado.SelectedValue));

        }

        if (chkSoloActivos.Checked)
            sql.Append(" AND g.activo=1 AND g.estadoCrm<>'FINALIZADO' ");

        sql.Append(" ORDER BY g.fechaIngreso DESC,g.sec DESC");

        DataTable dt = new DataTable();
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(sql.ToString(), cn))
        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
        {
            if (parametros.Count > 0) cmd.Parameters.AddRange(parametros.ToArray());
            da.Fill(dt);
        }

        gvTramites.PageIndex = Math.Min(gvTramites.PageIndex, Math.Max(0, (dt.Rows.Count - 1) / gvTramites.PageSize));
        gvTramites.DataSource = dt;
        gvTramites.DataBind();
        lblResultados.Text = dt.Rows.Count.ToString(CultureInfo.InvariantCulture) + " trámite(s) mostrado(s)";
    }

    protected void btnBuscar_Click(object sender, EventArgs e) { gvTramites.PageIndex = 0; CargarGrid(); }

    protected void btnLimpiar_Click(object sender, EventArgs e)
    {
        gvTramites.PageIndex = 0;
        txtBuscar.Text = string.Empty;
        ddlEstado.SelectedIndex = 0;
        chkSoloActivos.Checked = true;
        CargarGrid();
    }

    protected void gvTramites_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        gvTramites.PageIndex = e.NewPageIndex;
        CargarGrid();
    }

    private int? ClienteRevision
    {
        get { return ViewState["ClienteRevision"] == null ? (int?)null : Convert.ToInt32(ViewState["ClienteRevision"]); }
        set { ViewState["ClienteRevision"] = value; }
    }

    protected void btnTodos_Click(object sender, EventArgs e)
    {
        ClienteRevision = null;
        lblAlcance.Text = "Todos los clientes";
    }

    protected void gvTramites_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName == "FinalizarOrden")
        {
            try
            {
                int usuario;
                int.TryParse(Convert.ToString(Session["userId"]), out usuario);
                AspxMvc.GestionTributaria.OrdenesDevolucionesGestionService.FinalizarConValidacion(Convert.ToInt32(e.CommandArgument), usuario);
                lblMensaje.Text = "Orden y trámite finalizados exitosamente.";
                CargarPantalla();
            }
            catch (Exception ex) { lblMensaje.Text = Server.HtmlEncode(ex.Message); }
            return;
        }
        if (string.Equals(e.CommandName, "SeleccionarCliente", StringComparison.OrdinalIgnoreCase))
        {
            int seleccionado;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out seleccionado)) return;
            using (SqlConnection cn = new SqlConnection(CadenaConexion))
            using (SqlCommand cmd = new SqlCommand("SELECT idCliente,nombreRazonSocial FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec=@sec", cn))
            {
                cmd.Parameters.Add("@sec", SqlDbType.Int).Value = seleccionado;
                cn.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (!dr.Read() || dr.IsDBNull(0))
                    {
                        lblMensaje.Text = "El trámite no tiene un cliente válido para seleccionar.";
                        return;
                    }
                    ClienteRevision = Convert.ToInt32(dr["idCliente"]);
                    lblAlcance.Text = "Solo cliente: " + Server.HtmlEncode(Convert.ToString(dr["nombreRazonSocial"]));
                }
            }
            try
            {
                int activos = ContarTramitesActivos();
                if (activos == 0)
                {
                    lblMensaje.Text = "Este cliente no tiene trámites activos con número SRI para revisar.";
                    return;
                }

                LimpiarNovedadesActivas();
                IniciarWorkerSegundoPlano();
                lblMensaje.Text = "La revisión del cliente se inició en segundo plano. Puede continuar usando el sistema mientras el worker procesa " +
                    activos.ToString(CultureInfo.InvariantCulture) + " trámite(s).";
            }
            catch (Exception ex)
            {
                lblMensaje.Text = "No fue posible iniciar la revisión del cliente: " + Server.HtmlEncode(ex.Message);
            }
            finally
            {
                ClienteRevision = null;
                lblAlcance.Text = "Todos los clientes";
                CargarPantalla();
            }
            return;
        }
        if (string.Equals(e.CommandName, "Observacion", StringComparison.OrdinalIgnoreCase))
        {
            int observacionSec;
            if (int.TryParse(Convert.ToString(e.CommandArgument), out observacionSec)) CargarObservacion(observacionSec);
            return;
        }
        if (string.Equals(e.CommandName, "AgregarProvidencia", StringComparison.OrdinalIgnoreCase))
        {
            int providenciaSec;
            if (int.TryParse(Convert.ToString(e.CommandArgument), out providenciaSec)) CargarNuevaProvidencia(providenciaSec);
            return;
        }
        if (!string.Equals(e.CommandName, "VerDetalle", StringComparison.OrdinalIgnoreCase)) return;
        int sec;
        if (int.TryParse(Convert.ToString(e.CommandArgument), out sec)) CargarDetalle(sec);
    }

    private void CargarDetalle(int sec)
    {
        const string sql = @"SELECT g.*,'TRM-' + RIGHT('000000'+CONVERT(VARCHAR(12),g.sec),6) AS nroProceso,v.NegociacionConNumeros,v.idServicio AS ServicioVentaId
FROM dbo.GTSEGUIMIENTOTRAMITES g
LEFT JOIN dbo.AnalisisOportunidadTramite o ON o.Id=g.idOportunidad
LEFT JOIN dbo.GTCLIENTESSERVICIOS v ON v.sec=o.VentaId WHERE g.sec=@sec;";
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(sql, cn))
        {
            cmd.Parameters.AddWithValue("@sec", sec);
            cn.Open();
            using (SqlDataReader dr = cmd.ExecuteReader())
            {
                if (!dr.Read()) return;
                hfSec.Value = sec.ToString(CultureInfo.InvariantCulture);
                lblDetalleProceso.Text = Convert.ToString(dr["nroProceso"]);
                lblDetalleCliente.Text = Convert.ToString(dr["nombreRazonSocial"]);
                lblDetalleTipo.Text = Convert.ToString(dr["tipoTramite"]);
                ddlCanalDetalle.SelectedValue = Convert.ToBoolean(dr["tramiteEnLinea"]) ? "1" : "0";
                lblDetalleEstadoCrm.Text = TextoOGuion(dr["estadoCrm"]);
                lblDetalleDescripcion.Text = TextoOGuion(dr["detalle"]);
                lblDetalleFechaIngreso.Text = Fecha(dr["fechaIngreso"]);
                lblDetalleVencimiento.Text = Fecha(dr["fechaEstimadaVencimiento"]);
                lblDetalleTasa.Text = Porcentaje(dr["tasa"]);
                lblDetalleTasaExito.Text = Porcentaje(dr["tasaExito"]);
                lblDetalleTasaVenta.Text = Porcentaje(dr["tasaVenta"]);
                lblDetallePronosticada.Text = Moneda(dr["ventaPronosticada"]);
                lblDetalleAproximada.Text = Moneda(dr["ventaAproximada"]);
                txtResNumero.Text = dr["nroContestacion"] == DBNull.Value ? string.Empty : Convert.ToString(dr["nroContestacion"]);
                txtResFecha.Text = dr["fechaContestacion"] == DBNull.Value ? string.Empty : Convert.ToDateTime(dr["fechaContestacion"]).ToString("yyyy-MM-dd");
                txtResolucionEmision.Text = string.Empty;
                txtResValorAprobado.Text = dr["valorAprobado"] == DBNull.Value ? string.Empty : Convert.ToDecimal(dr["valorAprobado"]).ToString("F2", CultureInfo.InvariantCulture);
                txtResValorAprobadoIntereses.Text = dr["valorAprobadoIntereses"] == DBNull.Value ? string.Empty : Convert.ToDecimal(dr["valorAprobadoIntereses"]).ToString("F2", CultureInfo.InvariantCulture);
                lblResIntereses.Text = dr["valorAprobado"] == DBNull.Value || dr["valorAprobadoIntereses"] == DBNull.Value
                    ? "—" : (Convert.ToDecimal(dr["valorAprobadoIntereses"]) - Convert.ToDecimal(dr["valorAprobado"])).ToString("F2", CultureInfo.InvariantCulture);
                txtResValorDeudaCompensada.Text = dr["valorDeudaCompensada"] == DBNull.Value ? string.Empty : Convert.ToDecimal(dr["valorDeudaCompensada"]).ToString("F2", CultureInfo.InvariantCulture);
                txtResValorDevolucionCompensada.Text = dr["valorDevolucionCompensada"] == DBNull.Value ? string.Empty : Convert.ToDecimal(dr["valorDevolucionCompensada"]).ToString("F2", CultureInfo.InvariantCulture);

                string fpVal = FormaPagoLista(dr["formaPago"]);
                if (ddlResFormaPago.Items.FindByValue(fpVal) != null)
                    ddlResFormaPago.SelectedValue = fpVal;

                txtResNumeroNotaCredito.Text = dr["numeroNotaCredito"] == DBNull.Value ? string.Empty : Convert.ToString(dr["numeroNotaCredito"]);
                divNotaCredito.Style["display"] = ddlResFormaPago.SelectedValue == "NOTA DE CREDITO" ? "block" : "none";
                txtFechaAcreditacion.Text = dr["fechaAcreditacionFinal"] == DBNull.Value ? string.Empty : Convert.ToDateTime(dr["fechaAcreditacionFinal"]).ToString("yyyy-MM-dd");
                litErrorDetalle.Text = dr["ultimoError"] == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(dr["ultimoError"]))
                    ? "<span class='ok-note'>Sin errores pendientes.</span>"
                    : "<span class='error-note'>" + Server.HtmlEncode(Convert.ToString(dr["ultimoError"])) + "</span>";
                string avisoImportes = AvisoImportes(dr["valorAprobadoIntereses"], dr["valorDeudaCompensada"], dr["valorDevolucionCompensada"], dr["ultimaRevision"], dr["ultimoError"]);
                if (avisoImportes.Length > 0)
                    litErrorDetalle.Text = avisoImportes + (TieneValor(dr["ultimoError"]) ? litErrorDetalle.Text : string.Empty);
                PrepararLink(lnkContestacion, dr["pdfContestacion"], "Abrir PDF de contestación");
                bool resVal = dr["resolucionValidada"] != DBNull.Value && Convert.ToBoolean(dr["resolucionValidada"]);
                btnGuardarResolucionDefinitiva.Enabled = !resVal && Convert.ToBoolean(dr["activo"])
                    && !string.Equals(Convert.ToString(dr["estadoCrm"]), "FINALIZADO", StringComparison.OrdinalIgnoreCase);
                btnGuardarResolucionDefinitiva.ToolTip = resVal
                    ? "La resolución ya está validada. Solicite revisión del expediente para cualquier corrección." : string.Empty;
                string crmEst = dr["estadoCrm"] != DBNull.Value ? Convert.ToString(dr["estadoCrm"]) : string.Empty;
                string sriEst = dr["estadoSri"] != DBNull.Value ? Convert.ToString(dr["estadoSri"]) : string.Empty;
                bool puedeLiq = PuedeLiquidarTramite(resVal, crmEst, sriEst, dr["NegociacionConNumeros"], dr["ServicioVentaId"]);
                lnkIrALiquidacion.Visible = puedeLiq;
                lnkIrALiquidacion.NavigateUrl = "LiquidacionDevoluciones.aspx?idTramite=" + sec.ToString(CultureInfo.InvariantCulture);
            }
        }

        CargarProvidencias(sec);
        CargarBitacora(sec);
        pnlDetalle.Visible = true;
    }

    private void CargarProvidencias(int sec)
    {
        DataTable dt = new DataTable();
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
SELECT ROW_NUMBER() OVER(ORDER BY COALESCE(fechaNotificacion,fechaCreacion),sec) AS orden,
       numero,pdf
FROM dbo.GTSEGUIMIENTOTRAMITESPROVIDENCIA
WHERE idSeguimiento=@sec
ORDER BY COALESCE(fechaNotificacion,fechaCreacion),sec;", cn))
        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
        {
            cmd.Parameters.AddWithValue("@sec", sec);
            da.Fill(dt);
        }
        rptProvidencias.DataSource = dt;
        rptProvidencias.DataBind();
    }

    private void CargarBitacora(int sec)
    {
        DataTable dt = new DataTable();
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"SELECT TOP 20 fecha,tipo,estadoAnterior,estadoNuevo,mensaje FROM dbo.GTSEGUIMIENTOTRAMITESLOG WHERE idSeguimiento=@sec AND tipo<>'ENDOSO_SRI' ORDER BY fecha DESC,sec DESC", cn))
        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
        {
            cmd.Parameters.AddWithValue("@sec", sec);
            da.Fill(dt);
        }
        gvBitacora.DataSource = dt;
        gvBitacora.DataBind();
    }

    private static void PrepararLink(HyperLink link, object valor, string texto)
    {
        string url = valor == DBNull.Value ? string.Empty : Convert.ToString(valor);
        link.Visible = !string.IsNullOrWhiteSpace(url);
        link.NavigateUrl = url;
        link.Text = texto;
        link.Target = "_blank";
    }

    protected void btnCerrarDetalle_Click(object sender, EventArgs e) { pnlDetalle.Visible = false; }

    protected void btnGuardarManual_Click(object sender, EventArgs e)
    {
        int sec;
        if (!int.TryParse(hfSec.Value, out sec)) return;

        if (AspxMvc.GestionTributaria.OrdenesDevolucionesGestionService.EsGestionada(ObtenerVentaIdSeguimiento(sec)))
        {
            DateTime acreditacion;
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"UPDATE dbo.GTSEGUIMIENTOTRAMITES SET fechaAcreditacionFinal=@fecha,fechaActualizacion=GETDATE() WHERE sec=@sec;
                INSERT dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje) VALUES(@sec,'MANUAL','Fecha de acreditación guardada; la orden conserva su etapa hasta la finalización manual.');", cn))
            {
                cmd.Parameters.AddWithValue("@fecha", DateTime.TryParse(txtFechaAcreditacion.Text, out acreditacion) ? (object)acreditacion : DBNull.Value);
                cmd.Parameters.AddWithValue("@sec", sec);
                cn.Open();
                cmd.ExecuteNonQuery();
            }
            AspxMvc.Clases.CobranzaDataAccess.InvalidarSincronizacionOrdenes();
            lblMensaje.Text = "Fecha guardada. Si el SRI acreditó al cliente, Cobranza debe contactarlo para cobrar el saldo del servicio. Con Negociación con Números, el saldo se descuenta en Liquidaciones.";
            CargarPantalla();
            CargarDetalle(sec);
            return;
        }

        DateTime fechaAcreditacion;
        bool finalizaTramite = DateTime.TryParse(txtFechaAcreditacion.Text, out fechaAcreditacion);
        object fecha = finalizaTramite ? (object)fechaAcreditacion : DBNull.Value;
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET fechaAcreditacionFinal=@fecha,
    estadoCrm=CASE WHEN @fecha IS NULL THEN estadoCrm ELSE 'FINALIZADO' END,
    activo=CASE WHEN @fecha IS NULL THEN activo ELSE 0 END,fechaActualizacion=GETDATE()
WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'MANUAL',@mensajeManual);", cn))
        {
            cmd.Parameters.AddWithValue("@fecha", fecha);
            cmd.Parameters.AddWithValue("@mensajeManual", "Actualización manual de la fecha de acreditación final.");
            cmd.Parameters.AddWithValue("@sec", sec);
            cn.Open();
            cmd.ExecuteNonQuery();
        }

        if (finalizaTramite)
        {
            int ventaId = ObtenerVentaIdSeguimiento(sec);
            int usuarioId;
            int.TryParse(Convert.ToString(Session["userId"]), out usuarioId);
            if (ventaId <= 0 || !AspxMvc.VentasFlujoService.FinalizarVenta(ventaId, usuarioId))
            {
                lblMensaje.Text = "El trámite se finalizó, pero no fue posible iniciar el plazo comercial de la venta asociada.";
                CargarPantalla();
                CargarDetalle(sec);
                return;
            }
            lblMensaje.Text = "Trámite finalizado. Comercial dispone de 10 días para cobrar antes de generar la solicitud a Cobranza.";
        }
        else
        {
            lblMensaje.Text = "Información manual guardada correctamente.";
        }
        CargarPantalla();
        CargarDetalle(sec);
    }

    protected void btnGuardarResolucionDefinitiva_Click(object sender, EventArgs e)
    {
        int sec;
        if (!int.TryParse(hfSec.Value, out sec) || sec <= 0) return;

        try
        {
            string numeroRes = (txtResNumero.Text ?? string.Empty).Trim();
            DateTime fechaRes;
            if (!DateTime.TryParse(txtResFecha.Text, out fechaRes))
            {
                throw new InvalidOperationException("Ingrese una fecha de resolución válida.");
            }

            decimal capital = ResolucionDefinitivaService.LeerMontoResolucion(txtResValorAprobado.Text);
            decimal totalConIntereses = ResolucionDefinitivaService.LeerMontoResolucion(txtResValorAprobadoIntereses.Text);
            if (string.IsNullOrWhiteSpace(txtResValorDeudaCompensada.Text))
                throw new InvalidOperationException("Verifique e ingrese la compensación SRI. Escriba 0 únicamente si confirmó que no hubo compensación.");
            decimal compensacion = ResolucionDefinitivaService.LeerMontoResolucion(txtResValorDeudaCompensada.Text);
            decimal netoRemanente = string.IsNullOrWhiteSpace(txtResValorDevolucionCompensada.Text)
                ? totalConIntereses - compensacion : ResolucionDefinitivaService.LeerMontoResolucion(txtResValorDevolucionCompensada.Text);

            string formaPago = ddlResFormaPago.SelectedValue;
            string nroNotaCredito = txtResNumeroNotaCredito.Text;
            DateTime? fechaEmision = ComunicacionResolucionSriService.LeerFechaEmision(txtResolucionEmision.Text);
            ComunicacionResolucionSriService.ExigirFechaEmision(sec, false, numeroRes, fechaEmision);

            int usuario = 0;
            int.TryParse(Convert.ToString(Session["userId"]), out usuario);

            ResolucionDefinitivaService.RegistrarResolucionDefinitiva(
                sec,
                numeroRes,
                fechaRes,
                capital,
                totalConIntereses,
                compensacion,
                netoRemanente,
                formaPago,
                nroNotaCredito,
                usuario);

            ComunicacionResolucionSriService.NotificarRegistro(sec, false, usuario, fechaEmision);
            lblMensaje.Text = "Resolución definitiva registrada. Consulte el estado del aviso en Comunicaciones SRI.";
            CargarPantalla();
            CargarDetalle(sec);
        }
        catch (Exception ex)
        {
            lblMensaje.Text = Server.HtmlEncode(ex.Message);
        }
    }

    private static bool EsOrdenDeCobroDirecto(object servicio, object negociacion)
    {
        return AspxMvc.GestionTributaria.OrdenesDevolucionesGestionService.EsCobroDirecto(
            servicio == null || servicio == DBNull.Value ? 0 : Convert.ToInt32(servicio),
            negociacion == null || negociacion == DBNull.Value ? (bool?)null : Convert.ToBoolean(negociacion));
    }

    protected bool PuedeLiquidarTramite(object resValidadaObj, object crmObj, object sriObj, object negociacionObj, object servicioObj)
    {
        if (EsOrdenDeCobroDirecto(servicioObj, negociacionObj)) return false;
        if (resValidadaObj == null || resValidadaObj == DBNull.Value) return false;
        bool validada = Convert.ToBoolean(resValidadaObj);
        if (!validada) return false;
        string crm = Convert.ToString(crmObj);
        string sri = Convert.ToString(sriObj);
        if (crm == "FINALIZADO" || crm == "EN_NEGOCIACION") return false;
        return string.Equals(crm, "CONTESTACION", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(sri, "CONTESTACION", StringComparison.OrdinalIgnoreCase);
    }

    protected bool PuedeFinalizarOrden(object esOrdenObj, object crmObj, object sriObj, object estLiqObj,
        object totalHonObj, object nroFacturaObj, object fRegObj, object fAcepObj, object activoObj, object negociacionObj, object servicioObj)
    {
        if (esOrdenObj == null || esOrdenObj == DBNull.Value || !Convert.ToBoolean(esOrdenObj))
            return false;

        bool activo = activoObj != null && activoObj != DBNull.Value && Convert.ToBoolean(activoObj);
        string crm = Convert.ToString(crmObj);
        string sri = Convert.ToString(sriObj);
        if (!activo || string.Equals(crm, "FINALIZADO", StringComparison.OrdinalIgnoreCase))
            return false;

        bool enContestacion = string.Equals(crm, "CONTESTACION", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(sri, "CONTESTACION", StringComparison.OrdinalIgnoreCase);
        if (!enContestacion)
            return false;

        if (EsOrdenDeCobroDirecto(servicioObj, negociacionObj)) return true;

        string estadoLiq = Convert.ToString(estLiqObj);
        bool liqValida = string.Equals(estadoLiq, "ACEPTADA", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(estadoLiq, "PAGADA", StringComparison.OrdinalIgnoreCase);
        if (!liqValida)
            return false;

        bool reqFactura = AspxMvc.GestionTributaria.OrdenesDevolucionesGestionService.RequiereFacturaHonorarios(
            totalHonObj, fRegObj, fAcepObj, estadoLiq);
        if (reqFactura && string.IsNullOrWhiteSpace(Convert.ToString(nroFacturaObj)))
            return false;

        return true;
    }

    protected string ToolTipFinalizarOrden(object esOrdenObj, object crmObj, object sriObj, object estLiqObj,
        object totalHonObj, object nroFacturaObj, object fRegObj, object fAcepObj, object negociacionObj, object servicioObj)
    {
        if (EsOrdenDeCobroDirecto(servicioObj, negociacionObj))
            return "Para finalizar, confirme la resolución, la acreditación del SRI y el pago completo.";
        string estadoLiq = Convert.ToString(estLiqObj);
        if (!string.Equals(estadoLiq, "ACEPTADA", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(estadoLiq, "PAGADA", StringComparison.OrdinalIgnoreCase))
        {
            return "Requiere liquidación ACEPTADA o PAGADA.";
        }

        bool reqFactura = AspxMvc.GestionTributaria.OrdenesDevolucionesGestionService.RequiereFacturaHonorarios(
            totalHonObj, fRegObj, fAcepObj, estadoLiq);
        if (reqFactura && string.IsNullOrWhiteSpace(Convert.ToString(nroFacturaObj)))
        {
            return "Requiere registrar la factura de honorarios en la liquidación antes de finalizar.";
        }

        return "Finalizar orden después de la contestación del SRI.";
    }

    protected string EstadoFacturaLiquidacion(object estLiqObj, object totalHonObj, object nroFacturaObj, object fRegObj, object fAcepObj)
    {
        string estadoLiq = Convert.ToString(estLiqObj);
        if (!string.Equals(estadoLiq, "ACEPTADA", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(estadoLiq, "PAGADA", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        bool reqFactura = AspxMvc.GestionTributaria.OrdenesDevolucionesGestionService.RequiereFacturaHonorarios(
            totalHonObj, fRegObj, fAcepObj, estadoLiq);
        string nroFactura = Convert.ToString(nroFacturaObj);

        if (!reqFactura)
        {
            if (totalHonObj != null && totalHonObj != DBNull.Value && Convert.ToDecimal(totalHonObj) <= 0m)
                return "Sin honorarios";
            return string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(nroFactura))
            return "Factura: " + Server.HtmlEncode(nroFactura);

        return "Factura pendiente";
    }
    protected void ddlResFormaPago_SelectedIndexChanged(object sender, EventArgs e)
    {
        divNotaCredito.Style["display"] = ddlResFormaPago.SelectedValue == "NOTA DE CREDITO" ? "block" : "none";
    }

    private int ObtenerVentaIdSeguimiento(int seguimientoId)
    {
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
SELECT ISNULL((
    SELECT TOP 1 oportunidad.VentaId
    FROM dbo.GTSEGUIMIENTOTRAMITES seguimiento
    INNER JOIN dbo.AnalisisOportunidadTramite oportunidad
            ON oportunidad.Id = seguimiento.idOportunidad
    WHERE seguimiento.sec = @seguimiento
), 0);", cn))
        {
            cmd.Parameters.AddWithValue("@seguimiento", seguimientoId);
            cn.Open();
            return Convert.ToInt32(cmd.ExecuteScalar());
        }
    }

    private string paginaRevision;
    private int? ClienteLote { get { return paginaRevision == null ? ClienteRevision : null; } }

    protected void btnRevisarPagina_Click(object sender, EventArgs e)
    {
        if (gvTramites.DataKeys.Count == 0)
        {
            lblMensaje.Text = "No hay registros en la página actual.";
            return;
        }
        paginaRevision = string.Join(",", gvTramites.DataKeys.Cast<DataKey>().Select(k => Convert.ToInt32(k.Value).ToString(CultureInfo.InvariantCulture)));
        IniciarRevisionSegundoPlano();
    }

    protected void btnRevisar_Click(object sender, EventArgs e)
    {
        IniciarRevisionSegundoPlano();
    }

    private void IniciarRevisionSegundoPlano()
    {
        if (!ExisteEstructura()) return;

        try
        {
            int activos = ContarTramitesActivos();
            if (activos == 0)
            {
                lblMensaje.Text = "No existen trámites activos con número SRI para revisar.";
                return;
            }

            LimpiarNovedadesActivas();
            IniciarWorkerSegundoPlano();
            lblMensaje.Text = "La revisión se inició en segundo plano. Puede continuar usando el sistema mientras el worker procesa " +
                activos.ToString(CultureInfo.InvariantCulture) + " trámite(s).";
        }
        catch (Exception ex)
        {
            lblMensaje.Text = "No fue posible iniciar la revisión: " + Server.HtmlEncode(ex.Message);
        }
        finally
        {
            CargarPantalla();
        }
    }

    private int ContarTramitesActivos()
    {
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
SELECT COUNT(1)
FROM dbo.GTSEGUIMIENTOTRAMITES
WHERE activo=1 AND estadoCrm<>'FINALIZADO'
  AND tramiteNum IS NOT NULL AND LTRIM(RTRIM(tramiteNum))<>''
  AND (@idCliente IS NULL OR idCliente=@idCliente)
  AND (@pagina IS NULL OR CHARINDEX(','+CONVERT(VARCHAR(12),sec)+',', ','+@pagina+',')>0);", cn))
        {
            cmd.Parameters.Add("@idCliente", SqlDbType.Int).Value = (object)ClienteLote ?? DBNull.Value;
            cmd.Parameters.Add("@pagina", SqlDbType.VarChar, 240).Value = (object)paginaRevision ?? DBNull.Value;
            cn.Open();
            return Convert.ToInt32(cmd.ExecuteScalar());
        }
    }

    private void LimpiarNovedadesActivas()
    {
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET ultimoError=NULL,intentosFallidos=0,fechaActualizacion=GETDATE()
WHERE activo=1 AND estadoCrm<>'FINALIZADO'
  AND tramiteNum IS NOT NULL AND LTRIM(RTRIM(tramiteNum))<>''
  AND (@idCliente IS NULL OR idCliente=@idCliente)
  AND (@pagina IS NULL OR CHARINDEX(','+CONVERT(VARCHAR(12),sec)+',', ','+@pagina+',')>0);", cn))
        {
            cmd.Parameters.Add("@idCliente", SqlDbType.Int).Value = (object)ClienteLote ?? DBNull.Value;
            cmd.Parameters.Add("@pagina", SqlDbType.VarChar, 240).Value = (object)paginaRevision ?? DBNull.Value;
            cn.Open();
            cmd.ExecuteNonQuery();
        }
    }

    private ProcessStartInfo CrearInicioWorker(bool redirigirSalida)
    {
        string webRoot = Server.MapPath("~").TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string documentos = Server.MapPath("~/Documentos/SeguimientoTramites");
        string archivoNotificacion = Server.MapPath("~/App_Data/CrmWorkerFinalizacion.json");
        string workerPublicado = Server.MapPath("~/App_Data/CrmWorker");
        string ejecutablePublicado = Path.Combine(workerPublicado, "ApiTramites.CrmWorker.exe");
        string dllPublicada = Path.Combine(workerPublicado, "ApiTramites.CrmWorker.dll");
        string navegadoresPlaywright = Path.Combine(workerPublicado, "pw-browsers");
        string perfiles = Server.MapPath("~/App_Data/CrmWorkerData/ChromeProfileSriCRM");
        Directory.CreateDirectory(documentos);
        Directory.CreateDirectory(Path.GetDirectoryName(archivoNotificacion));
        Directory.CreateDirectory(perfiles);

        ProcessStartInfo psi = new ProcessStartInfo();
        if (File.Exists(ejecutablePublicado))
        {
            psi.FileName = ejecutablePublicado;
            psi.Arguments = string.Empty;
            psi.WorkingDirectory = workerPublicado;
        }
        else if (File.Exists(dllPublicada))
        {
            psi.FileName = "dotnet";
            psi.Arguments = "\"" + dllPublicada + "\"";
            psi.WorkingDirectory = workerPublicado;
        }
        else
        {
            DirectoryInfo parent = Directory.GetParent(webRoot);
            string repoRoot = parent == null ? string.Empty : parent.FullName;
            string workerRoot = Path.Combine(repoRoot, "ApiTramites", "CrmWorker");
            string proyecto = Path.Combine(workerRoot, "ApiTramites.CrmWorker.csproj");
            if (!File.Exists(proyecto))
                throw new FileNotFoundException(
                    "No se encontró el Worker CRM publicado. Suba su publicación completa a App_Data/CrmWorker.",
                    ejecutablePublicado);

            psi.FileName = "dotnet";
            psi.Arguments = "run --project \"" + proyecto + "\" --configuration Debug";
            psi.WorkingDirectory = workerRoot;
            perfiles = Path.Combine(repoRoot, "ApiTramites", "data", "ChromeProfileSriCRM");
            Directory.CreateDirectory(perfiles);
        }
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.WindowStyle = ProcessWindowStyle.Hidden;
        psi.RedirectStandardOutput = redirigirSalida;
        psi.RedirectStandardError = redirigirSalida;
        psi.EnvironmentVariables["CRM_CONNECTION_STRING"] = CadenaConexion;
        psi.EnvironmentVariables["CRM_SEGUIMIENTO_DOCUMENTOS"] = documentos;
        psi.EnvironmentVariables["CRM_WORKER_NOTIFICATION_FILE"] = archivoNotificacion;
        psi.EnvironmentVariables["CRM_CHROME_PROFILE_ROOT"] = perfiles;
        if (Directory.Exists(navegadoresPlaywright))
            psi.EnvironmentVariables["PLAYWRIGHT_BROWSERS_PATH"] = navegadoresPlaywright;
        psi.EnvironmentVariables["CRM_CLIENTE_FILTRO"] = ClienteLote.HasValue ? ClienteLote.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
        psi.EnvironmentVariables["CRM_TRAMITES_PAGINA"] = paginaRevision ?? string.Empty;
        return psi;
    }

    private void IniciarWorkerSegundoPlano()
    {
        using (Process proceso = new Process())
        {
            proceso.StartInfo = CrearInicioWorker(false);
            if (!proceso.Start()) throw new InvalidOperationException("Windows no pudo iniciar dotnet.");
        }
    }

    protected void ddlCanalDetalle_SelectedIndexChanged(object sender, EventArgs e)
    {
        int sec;
        if (!int.TryParse(hfSec.Value, out sec)) return;
        bool enLinea = ddlCanalDetalle.SelectedValue == "1";
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET tramiteEnLinea=@valor,fechaActualizacion=GETDATE() WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'MANUAL_CANAL',@mensaje);", cn))
        {
            cmd.Parameters.Add("@valor", SqlDbType.Bit).Value = enLinea;
            cmd.Parameters.AddWithValue("@sec", sec);
            cmd.Parameters.AddWithValue("@mensaje", "Canal actualizado manualmente a " + (enLinea ? "En línea" : "Normal") + ".");
            cn.Open();
            cmd.ExecuteNonQuery();
        }
        lblMensaje.Text = "Canal actualizado correctamente.";
        CargarGrid();
        CargarDetalle(sec);
    }

    protected void txtFechaActualizadoFila_TextChanged(object sender, EventArgs e)
    {
        TextBox control = (TextBox)sender;
        int sec = ObtenerSecFila(control);
        if (sec <= 0) return;
        DateTime fecha;
        object valor = string.IsNullOrWhiteSpace(control.Text)
            ? (object)DBNull.Value
            : DateTime.TryParseExact(control.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha)
                ? (object)fecha
                : null;
        if (valor == null)
        {
            lblMensaje.Text = "La fecha de prueba SRI no tiene un formato válido.";
            CargarGrid();
            return;
        }
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
DECLARE @actualizados INT;
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET fechaRespuestaProvidencia=@fecha,fechaActualizacion=GETDATE()
WHERE sec=@sec
  AND (NULLIF(LTRIM(RTRIM(ISNULL(nroProvidencia,''))), '') IS NOT NULL
    OR NULLIF(LTRIM(RTRIM(ISNULL(pdfProvidencia,''))), '') IS NOT NULL);
SET @actualizados=@@ROWCOUNT;
IF @actualizados=1
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'RESPUESTA_PROVIDENCIA',@mensaje);
SELECT @actualizados;", cn))
        {
            cmd.Parameters.Add("@fecha", SqlDbType.DateTime).Value = valor;
            cmd.Parameters.AddWithValue("@sec", sec);
            cmd.Parameters.AddWithValue("@mensaje", valor == DBNull.Value
                ? "Se eliminó la fecha de prueba SRI."
                : "Prueba SRI registrada el " + ((DateTime)valor).ToString("dd/MM/yyyy") + ".");
            cn.Open();
            int actualizados = Convert.ToInt32(cmd.ExecuteScalar());
            lblMensaje.Text = actualizados == 1
                ? "Fecha de prueba SRI guardada correctamente."
                : "No se puede registrar la fecha de prueba SRI porque el trámite todavía no tiene providencia.";
        }
        CargarGrid();
    }

    protected void ddlFormaPagoFila_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            DropDownList control = (DropDownList)sender;
            int sec = ObtenerSecFila(control);
            if (sec <= 0) return;
            int usuario;
            int.TryParse(Convert.ToString(Session["userId"]), out usuario);
            ResolucionDefinitivaService.ActualizarFormaPagoProvisional(sec, control.SelectedValue, usuario);
            lblMensaje.Text = "Forma de pago actualizada correctamente.";
        }
        catch (Exception ex) { lblMensaje.Text = Server.HtmlEncode(ex.Message); }
        CargarGrid();
    }

    private int ObtenerSecFila(Control control)
    {
        GridViewRow fila = control.NamingContainer as GridViewRow;
        if (fila == null || fila.RowIndex < 0 || fila.RowIndex >= gvTramites.DataKeys.Count) return 0;
        return Convert.ToInt32(gvTramites.DataKeys[fila.RowIndex].Value);
    }

    protected string FormaPagoLista(object valor)
    {
        string normalizado = Normalizar(Convert.ToString(valor));
        if (normalizado == "NOTA DE CREDITO") return "NOTA DE CREDITO";
        if (normalizado == "BANCO") return "BANCO";
        return "NO APLICA";
    }

    private void CargarObservacion(int sec)
    {
        lblObservacionError.Text = string.Empty;
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand("SELECT nombreRazonSocial,tramiteNum,observacion FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec=@sec", cn))
        {
            cmd.Parameters.AddWithValue("@sec", sec);
            cn.Open();
            using (SqlDataReader dr = cmd.ExecuteReader())
            {
                if (!dr.Read()) return;
                hfObservacionSec.Value = sec.ToString(CultureInfo.InvariantCulture);
                lblObservacionTramite.Text = Convert.ToString(dr["tramiteNum"]) + " · " + Convert.ToString(dr["nombreRazonSocial"]);
                txtObservacion.Text = dr["observacion"] == DBNull.Value ? string.Empty : Convert.ToString(dr["observacion"]);
            }
        }
        pnlObservacion.Visible = true;
    }

    protected void btnCerrarObservacion_Click(object sender, EventArgs e) { pnlObservacion.Visible = false; }

    private void CargarNuevaProvidencia(int sec)
    {
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand("SELECT tramiteNum,nombreRazonSocial FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec=@sec", cn))
        {
            cmd.Parameters.AddWithValue("@sec", sec);
            cn.Open();
            using (SqlDataReader dr = cmd.ExecuteReader())
            {
                if (!dr.Read()) return;
                hfProvidenciaSec.Value = sec.ToString(CultureInfo.InvariantCulture);
                lblProvidenciaTramite.Text = Convert.ToString(dr["tramiteNum"]) + " · " + Convert.ToString(dr["nombreRazonSocial"]);
            }
        }
        txtNuevaProvidencia.Text = string.Empty;
        txtNuevaProvidenciaPdf.Text = string.Empty;
        lblProvidenciaError.Text = string.Empty;
        pnlProvidencia.Visible = true;
    }

    protected void btnCerrarProvidencia_Click(object sender, EventArgs e) { pnlProvidencia.Visible = false; }

    protected void btnGuardarProvidencia_Click(object sender, EventArgs e)
    {
        int sec;
        if (!int.TryParse(hfProvidenciaSec.Value, out sec)) return;
        string numero = (txtNuevaProvidencia.Text ?? string.Empty).Trim();
        string pdf = (txtNuevaProvidenciaPdf.Text ?? string.Empty).Trim();
        if (numero.Length == 0 || numero.Length > 150 || pdf.Length > 1000)
        {
            lblProvidenciaError.Text = "Ingrese un número de providencia válido.";
            return;
        }

        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
IF EXISTS (SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITESPROVIDENCIA WHERE idSeguimiento=@sec AND numero=@numero)
    UPDATE dbo.GTSEGUIMIENTOTRAMITESPROVIDENCIA
       SET pdf=COALESCE(NULLIF(@pdf,''),pdf),origen='MANUAL',fechaActualizacion=GETDATE()
     WHERE idSeguimiento=@sec AND numero=@numero;
ELSE
    INSERT INTO dbo.GTSEGUIMIENTOTRAMITESPROVIDENCIA(idSeguimiento,numero,pdf,origen)
    VALUES(@sec,@numero,NULLIF(@pdf,''),'MANUAL');

UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET nroProvidencia=@numero,
    pdfProvidencia=COALESCE(NULLIF(@pdf,''),pdfProvidencia),
    fechaRespuestaProvidencia=NULL,
    estadoSri=CASE WHEN estadoSri='CONTESTACION' THEN estadoSri ELSE 'PROVIDENCIA' END,
    estadoCrm=CASE WHEN estadoCrm='CONTESTACION' THEN estadoCrm ELSE 'EN_NEGOCIACION' END,
    fechaActualizacion=GETDATE()
WHERE sec=@sec;

INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'PROVIDENCIA_MANUAL','Providencia agregada manualmente: '+@numero);", cn))
        {
            cmd.Parameters.AddWithValue("@sec", sec);
            cmd.Parameters.Add("@numero", SqlDbType.NVarChar, 150).Value = numero;
            cmd.Parameters.Add("@pdf", SqlDbType.NVarChar, 1000).Value = pdf;
            cn.Open();
            cmd.ExecuteNonQuery();
        }
        pnlProvidencia.Visible = false;
        lblMensaje.Text = "Providencia agregada correctamente.";
        CargarGrid();
    }

    protected void btnGuardarObservacion_Click(object sender, EventArgs e)
    {
        int sec;
        if (!int.TryParse(hfObservacionSec.Value, out sec)) return;
        string observacion = (txtObservacion.Text ?? string.Empty).Trim();
        if (observacion.Length > 2000)
        {
            lblObservacionError.Text = "La observación no puede superar 2000 caracteres.";
            return;
        }
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET observacion=@observacion,fechaActualizacion=GETDATE() WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'OBSERVACION',@mensaje);", cn))
        {
            cmd.Parameters.Add("@observacion", SqlDbType.NVarChar, 2000).Value = string.IsNullOrWhiteSpace(observacion) ? (object)DBNull.Value : observacion;
            cmd.Parameters.AddWithValue("@sec", sec);
            cmd.Parameters.Add("@mensaje", SqlDbType.NVarChar, 1500).Value = string.IsNullOrWhiteSpace(observacion)
                ? "Se eliminó la observación del trámite."
                : "Observación actualizada: " + (observacion.Length > 1450 ? observacion.Substring(0, 1450) : observacion);
            cn.Open();
            cmd.ExecuteNonQuery();
        }
        pnlObservacion.Visible = false;
        lblObservacionError.Text = string.Empty;
        lblMensaje.Text = "Observación guardada correctamente.";
        CargarGrid();
    }

    private static string Normalizar(string texto)
    {
        return (texto ?? string.Empty).Trim().ToUpperInvariant()
            .Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U");
    }

    private static string TextoOGuion(object valor) { return valor == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(valor)) ? "—" : Convert.ToString(valor); }
    protected bool TieneValor(object valor) { return valor != DBNull.Value && !string.IsNullOrWhiteSpace(Convert.ToString(valor)); }
    protected string AvisoImportes(object total, object compensacion, object neto, object revision, object error)
    {
        if (!TieneValor(revision)) return string.Empty;
        var faltantes = new List<string>();
        if (!TieneValor(total)) faltantes.Add("Valor + intereses");
        if (!TieneValor(compensacion)) faltantes.Add("Compensación SRI");
        if (!TieneValor(neto)) faltantes.Add("Neto devuelto");
        if (faltantes.Count == 0) return string.Empty;
        return "<span class='error-note' title='" + System.Web.HttpUtility.HtmlEncode(Convert.ToString(error))
            + "'>No se pudieron obtener: "
            + System.Web.HttpUtility.HtmlEncode(string.Join(", ", faltantes)) + ". Verifique estos datos manualmente en el SRI y regístrelos en Detalle.</span>";
    }
    protected bool TieneProvidencia(object numero, object pdf) { return !string.IsNullOrWhiteSpace(Convert.ToString(numero == DBNull.Value ? null : numero)) || !string.IsNullOrWhiteSpace(Convert.ToString(pdf == DBNull.Value ? null : pdf)); }
    private static string Fecha(object valor) { return valor == DBNull.Value ? "—" : Convert.ToDateTime(valor).ToString("dd/MM/yyyy"); }
    private static string Moneda(object valor) { return valor == DBNull.Value ? "—" : Convert.ToDecimal(valor).ToString("C2", new CultureInfo("es-EC")); }
    private static string Porcentaje(object valor) { return valor == DBNull.Value ? "—" : (Convert.ToDecimal(valor) * 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%"; }
    protected string EstadoCss(object valor) { string e = Normalizar(Convert.ToString(valor)).Replace(" ", "-").Replace("_", "-"); return "estado estado-" + (string.IsNullOrWhiteSpace(e) ? "PENDIENTE" : e); }
    protected string Canal(object valor) { return valor != DBNull.Value && Convert.ToBoolean(valor) ? "En línea" : "Normal"; }

</script>

<asp:Content ID="SeguimientoHead" ContentPlaceHolderID="head" runat="server">
<style>
.st-page{max-width:1500px;margin:0 auto;padding:26px;font-family:'Segoe UI',Arial,sans-serif;color:#18324a}
.st-header{display:grid;grid-template-columns:minmax(0,1fr) auto;gap:24px;align-items:end;margin-bottom:22px}.st-header>div:first-child{min-width:0}.st-kicker{display:block;font-size:10px;font-weight:900;letter-spacing:.12em;text-transform:uppercase;color:#2870c7}.st-header h1{margin:7px 0 8px;color:#0d3e69;font-size:33px;line-height:1.12;letter-spacing:-.03em}.st-header p{margin:0;color:#60778d;font-size:12.5px;line-height:1.6;max-width:820px}
.review-panel{align-self:end}.scope-hidden{position:absolute!important;width:1px!important;height:1px!important;overflow:hidden!important;clip:rect(0,0,0,0)!important;white-space:nowrap!important}.review-actions{display:flex;align-items:center;gap:8px}.review-actions .st-btn{min-width:142px;white-space:nowrap}.review-actions .review-start{min-height:40px}
.st-btn{-webkit-appearance:none;appearance:none;display:inline-flex;align-items:center;justify-content:center;min-height:40px;padding:0 15px;border:1px solid #c8d8e6;border-radius:9px;background:#fff;color:#244d70;font:800 11.5px 'Segoe UI',Arial,sans-serif!important;text-transform:none!important;cursor:pointer;text-decoration:none;box-shadow:0 1px 2px rgba(16,53,87,.03);transition:border-color .16s ease,background .16s ease,color .16s ease,box-shadow .16s ease,transform .16s ease}.st-btn:hover{border-color:#98b8d5;background:#f8fbff;color:#123f68;box-shadow:0 4px 10px rgba(20,72,119,.08);transform:translateY(-1px)}.st-btn:disabled{opacity:.55;cursor:default;transform:none;box-shadow:none}.st-btn-primary{border-color:#1f67bd;background:linear-gradient(180deg,#2d7bd2,#1c62b7);color:#fff;box-shadow:0 6px 14px rgba(31,103,189,.22)}.st-btn-primary:hover{border-color:#19599f;background:linear-gradient(180deg,#286fc2,#1858a5);color:#fff}.st-btn-soft{border-color:#c9dced;background:#f3f8fd;color:#285b88}.st-btn-soft:hover{background:#eaf3fb}.st-btn-row{min-height:32px;padding:0 11px;border-radius:8px;font-size:10.5px!important;white-space:nowrap}.st-btn-select{border-color:#b8d2e8;background:#eef6fd;color:#1b5f9d}.st-btn-detail{border-color:#d4e0eb;background:#fff;color:#345a78}
.st-feedback{display:block;margin:6px 0;color:#75899c;font-size:11.5px;line-height:1.45;overflow-wrap:anywhere}.st-feedback:empty{display:none}
.st-summary{display:grid;grid-template-columns:repeat(6,minmax(0,1fr));gap:11px;margin-bottom:17px}.metric{position:relative;overflow:hidden;min-height:70px;box-sizing:border-box;background:#fff;border:1px solid #dbe6f1;border-radius:13px;padding:13px 15px;box-shadow:0 3px 12px rgba(18,61,103,.04)}.metric:before{content:"";position:absolute;left:0;top:0;bottom:0;width:3px;background:#d8e8f6}.metric:after{content:"";position:absolute;width:42px;height:42px;border-radius:50%;right:-15px;bottom:-17px;background:#edf5fc}.metric>span{display:block;font-size:9.5px!important;text-transform:uppercase;letter-spacing:.06em;color:#72879a!important;font-weight:900}.metric strong{display:block;margin-top:6px;color:#163e67!important;font-size:22px!important;line-height:1!important;font-weight:800!important}.metric strong span{display:inline;margin:0;color:inherit!important;font:inherit!important;letter-spacing:inherit!important;text-transform:none!important}.metric-alert:before{background:#df9a90}.metric-alert strong,.metric-alert strong span{color:#9d493f!important}
.st-card{background:#fff;border:1px solid #dbe6f1;border-radius:15px;box-shadow:0 5px 18px rgba(18,61,103,.055);overflow:hidden}.filters{display:grid;grid-template-columns:minmax(300px,2fr) minmax(210px,1fr) 185px 176px;gap:12px;align-items:end;padding:17px 18px;border-bottom:1px solid #e5edf5;background:linear-gradient(180deg,#fbfdff,#f7faff)}.field label,.field-label{display:block;margin-bottom:6px;color:#46637d;font-size:9.5px;font-weight:900;letter-spacing:.05em;text-transform:uppercase}.input{width:100%;height:42px;box-sizing:border-box;border:1px solid #c2d3e2;border-radius:9px;background:#fff;padding:0 12px;color:#18324a;font-size:12px;outline:0;transition:border-color .15s ease,box-shadow .15s ease}.input:hover{border-color:#9dbbd6}.input:focus{border-color:#377cc1;box-shadow:0 0 0 3px rgba(55,124,193,.09)}
.active-toggle{position:relative;display:flex!important;flex-direction:row!important;align-items:center!important;justify-content:flex-start;gap:10px;height:42px;box-sizing:border-box;margin:0!important;padding:0 12px;border:1px solid #d1dfeb;border-radius:9px;background:#fff;cursor:pointer;user-select:none;overflow:hidden;transition:border-color .16s ease,background .16s ease}.active-toggle:hover{border-color:#a8c3dc;background:#fbfdff}.active-toggle .toggle-native,.active-toggle input[type=checkbox],.active-toggle input.rfdRealInput[type=checkbox]{position:absolute!important;inset:0!important;width:100%!important;height:100%!important;margin:0!important;opacity:0!important;cursor:pointer!important;z-index:2!important}.RadForm_Silk .active-toggle .rfdCheckboxUnchecked,.RadForm_Silk .active-toggle .rfdCheckboxChecked,.active-toggle label.rfdCheckboxUnchecked,.active-toggle label.rfdCheckboxChecked,.active-toggle span.rfdCheckboxUnchecked,.active-toggle span.rfdCheckboxChecked{display:none!important}.toggle-track{position:relative;display:block;flex:0 0 34px;width:34px;height:19px;border-radius:999px;background:#d5e0e9;box-shadow:inset 0 0 0 1px rgba(72,103,129,.08);transition:background .17s ease}.toggle-track:after{content:"";position:absolute;left:3px;top:3px;width:13px;height:13px;border-radius:50%;background:#fff;box-shadow:0 1px 4px rgba(25,57,87,.24);transition:transform .17s ease}.active-toggle:has(input[type=checkbox]:checked) .toggle-track{background:#2674c8}.active-toggle:has(input[type=checkbox]:checked) .toggle-track:after{transform:translateX(15px)}.toggle-copy{display:flex;align-items:center;line-height:1}.toggle-copy strong{display:block;color:#345673;font-size:11px;font-weight:800;white-space:nowrap}.filter-actions{display:grid;grid-template-columns:1fr 1fr;gap:7px;align-items:center}.filter-actions .st-btn{width:100%;min-width:0;height:42px}
.table-meta{display:flex;justify-content:space-between;align-items:center;padding:11px 16px;color:#708497;font-size:10.5px;border-bottom:1px solid #edf2f7}.table-meta strong{color:#365b7a}.grid-wrap{overflow-x:auto}.st-grid{width:100%;border-collapse:collapse;min-width:2350px}.st-grid th{padding:10px 9px;background:#eef5fb;color:#3d5e7a;text-align:left;font-size:9.5px;text-transform:uppercase;letter-spacing:.025em;white-space:nowrap;border:0;border-bottom:1px solid #d9e5f0}.st-grid td{padding:10px 9px;border:0;border-bottom:1px solid #edf2f7;font-size:11.5px;vertical-align:middle;color:#29465f}.st-grid tr:hover td{background:#f9fcff}.cliente{font-weight:800;color:#1e4a70}.muted{display:block;color:#8193a4;font-size:9.5px;margin-top:3px}.estado,.canal{display:inline-flex;align-items:center;border-radius:999px;padding:4px 8px;background:#eef3f8;color:#4e657b;font-size:9.5px;font-weight:800;white-space:nowrap}.canal-linea{background:#e9f3ff;color:#225fa7}.estado-NOTIFICADO{background:#fff4d8;color:#8a5b00}.estado-PROVIDENCIA{background:#fff0e6;color:#9a4d1e}.estado-CONTESTACION{background:#f3edff;color:#6840a6}.estado-EN-NEGOCIACION{background:#dbeafe;color:#1e40af;border:1px solid #bfdbfe}.estado-ACREDITACION,.estado-FINALIZADO{background:#e8f6ee;color:#267047}.grid-input{height:34px;min-width:138px;padding:0 8px;font-size:10.5px}.grid-input:disabled{background:#eef2f6;color:#8795a3;border-color:#d7e0e8;cursor:not-allowed}.grid-select{min-width:142px}.obs-preview{display:block;max-width:150px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;color:#6c8092;font-size:9.5px;margin-bottom:4px}
.providencia-cell{display:flex;align-items:center;gap:8px;min-width:210px}.providencia-cell>span{min-width:0}.providencia-cell .st-btn{flex:0 0 auto}
.detail{margin-top:18px;border:1px solid #cfddeb;border-radius:13px;background:#fff;box-shadow:0 8px 24px rgba(20,58,94,.08);overflow:hidden}.detail-head{display:flex;justify-content:space-between;align-items:center;padding:15px 18px;background:#f4f8fc;border-bottom:1px solid #dce7f2}.detail-head h2{margin:0;color:#173f68;font-size:17px}.detail-body{padding:18px}.detail-grid{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:13px}.ditem{padding:10px;border:1px solid #e0e9f2;border-radius:9px;background:#fbfdff}.ditem span{display:block;color:#75899c;font-size:9px;text-transform:uppercase;font-weight:800}.ditem strong{display:block;margin-top:4px;color:#234663;font-size:12px;word-break:break-word}.wide{grid-column:span 2}.full{grid-column:1/-1}.manual{margin-top:16px;padding-top:16px;border-top:1px solid #e5edf5;display:grid;grid-template-columns:220px auto;gap:12px;align-items:end}.doc-links{display:flex;gap:8px;flex-wrap:wrap;margin-top:14px}.ok-note{color:#2c7049;font-weight:700}.error-note{color:#a13f34;font-weight:700}.bitacora{margin-top:16px}.bitacora h3{font-size:13px;color:#234b70}.log-grid{width:100%;border-collapse:collapse}.log-grid th,.log-grid td{padding:7px;border-bottom:1px solid #edf2f7;font-size:10px;text-align:left}.no-structure{padding:24px;border:1px solid #efc8a4;background:#fff8f1;border-radius:12px;color:#815426}
.modal-mask{position:fixed;z-index:10050;inset:0;display:flex;align-items:center;justify-content:center;box-sizing:border-box;padding:24px;overflow-y:auto;background:rgba(9,30,52,.68);backdrop-filter:blur(4px);-webkit-backdrop-filter:blur(4px)}
.modal-box,.modal-box *{box-sizing:border-box}.modal-box{position:relative;isolation:isolate;width:min(720px,calc(100vw - 48px));margin:auto;overflow:hidden;background:#fff;border:1px solid #c8daea;border-radius:18px;box-shadow:0 28px 70px rgba(3,25,48,.34);animation:modalEntrada .18s ease-out}.modal-box:before{content:"";position:absolute;z-index:3;top:0;left:0;right:0;height:4px;background:#1976c9}
.modal-head{display:flex;align-items:center;justify-content:space-between;gap:20px;padding:25px 28px 21px;background:#fff;border-bottom:1px solid #e2ebf3}.modal-title{display:flex;align-items:center;gap:14px;min-width:0}.modal-icon{display:flex;flex:0 0 44px;width:44px;height:44px;align-items:center;justify-content:center;border-radius:12px;background:#e8f3fd;color:#1765ae;font-size:23px;line-height:1}.modal-kicker{display:block;margin-bottom:3px;color:#2374bb;font-size:9px;font-weight:900;letter-spacing:.13em;text-transform:uppercase}.modal-head h2{margin:0;color:#123b60;font-size:21px;line-height:1.2;letter-spacing:-.015em}.modal-head p{margin:5px 0 0;color:#718496;font-size:11.5px;line-height:1.4}.modal-close{flex:0 0 36px!important;min-width:36px!important;width:36px!important;height:36px!important;min-height:36px!important;padding:0!important;border:1px solid #d5e2ed!important;border-radius:10px!important;background:#f8fbfd!important;color:#536c82!important;font-size:15px!important;box-shadow:none!important}.modal-close:hover{border-color:#a9c4da!important;background:#eef6fc!important;color:#174f7e!important;transform:none!important}
.modal-body{padding:23px 28px 25px}.modal-context{position:relative;padding:14px 16px 14px 18px;overflow:hidden;border:1px solid #d8e6f1;border-radius:11px;background:#f6faff}.modal-context:before{content:"";position:absolute;left:0;top:0;bottom:0;width:4px;background:#2380ce}.modal-context-label{display:block;margin-bottom:5px;color:#6f8395;font-size:9px;font-weight:900;letter-spacing:.09em;text-transform:uppercase}.modal-context strong{display:block;color:#193f61;font-size:12.5px;line-height:1.45;word-break:break-word}.modal-field{margin-top:19px}.modal-field label{margin-bottom:8px;color:#3e5b73;font-size:10px}.modal-body textarea{display:block;width:100%!important;height:150px!important;min-height:150px!important;max-height:150px!important;margin:0!important;padding:14px 15px!important;resize:none!important;overflow-y:auto;border:1px solid #b8ccdd!important;border-radius:11px!important;background:#fff!important;color:#18324a!important;font:12.5px/1.55 'Segoe UI',Arial,sans-serif!important;outline:0;box-shadow:inset 0 1px 2px rgba(16,50,79,.03);transition:border-color .16s ease,box-shadow .16s ease}.modal-body textarea:hover{border-color:#8eb1ce!important}.modal-body textarea:focus{border-color:#2876bb!important;box-shadow:0 0 0 4px rgba(40,118,187,.1)!important}.modal-hint{display:flex;justify-content:flex-end;margin-top:7px;color:#7b8e9f;font-size:9.5px}.modal-error{display:block;margin-top:9px;color:#a13f34;font-size:11px;font-weight:700}.modal-error:empty{display:none}
.modal-footer{display:flex;align-items:center;justify-content:space-between;gap:18px;padding:17px 28px;background:#f7fafc;border-top:1px solid #e2ebf2}.modal-footer-note{display:flex;align-items:center;gap:7px;color:#718597;font-size:10px}.modal-footer-note:before{content:"✓";display:inline-flex;width:20px;height:20px;align-items:center;justify-content:center;border-radius:50%;background:#e4f3eb;color:#28704b;font-size:11px;font-weight:900}.modal-actions{display:flex;justify-content:flex-end;gap:9px;margin:0;padding:0;background:transparent;border:0}.modal-actions .st-btn{min-width:122px}.modal-save{min-width:168px!important}.modal-cancel{background:#fff;color:#526d84}
@keyframes modalEntrada{from{opacity:0;transform:translateY(8px) scale(.99)}to{opacity:1;transform:translateY(0) scale(1)}}
@media(max-width:1180px){.st-header{grid-template-columns:1fr}.review-panel{width:100%}.review-actions .st-btn{flex:1;min-width:0}.st-summary{grid-template-columns:repeat(3,1fr)}.filters{grid-template-columns:1fr 1fr}.filter-actions{align-self:end}.detail-grid{grid-template-columns:repeat(2,1fr)}.manual{grid-template-columns:1fr 1fr}.manual .st-btn{grid-column:1/-1}}
@media(max-width:650px){.st-page{padding:14px}.st-header{gap:16px}.st-header h1{font-size:27px}.review-actions{display:grid;grid-template-columns:1fr}.st-summary{grid-template-columns:repeat(2,1fr)}.filters,.detail-grid,.manual{grid-template-columns:1fr}.filter-actions{width:100%}.wide{grid-column:auto}.table-meta{align-items:flex-start;gap:7px;flex-direction:column}.modal-mask{padding:12px}.modal-box{width:calc(100vw - 24px)}.modal-head{padding:21px 18px 18px}.modal-icon{flex-basis:40px;width:40px;height:40px}.modal-head p{display:none}.modal-body{padding:18px}.modal-footer{align-items:stretch;flex-direction:column;padding:15px 18px}.modal-footer-note{justify-content:center}.modal-actions{width:100%}.modal-actions .st-btn{flex:1;min-width:0}.modal-save{min-width:0!important}}
</style>
</asp:Content>

<asp:Content ID="SeguimientoBody" ContentPlaceHolderID="MainContent" runat="server">
<asp:UpdatePanel ID="upSeguimiento" runat="server" UpdateMode="Conditional" ChildrenAsTriggers="false">
<ContentTemplate>
<div class="st-page" data-worker-seguimiento="1">
    <asp:Button ID="btnActualizarWorker" runat="server" data-worker-actualizar="1" style="display:none" UseSubmitBehavior="false" CausesValidation="false" OnClick="btnActualizarWorker_Click" />
    <div class="st-header">
        <div>
            <span class="st-kicker">Análisis · Gestión de trámites</span>
            <h1>Seguimiento de trámites</h1>
            <p>Consulta y actualiza los trámites activos en el SRI. Puede revisar todos los clientes, limitar la revisión a un cliente específico o procesar únicamente la página actual.</p>
        </div>
        <div class="review-panel">
            <asp:Label ID="lblAlcance" runat="server" Text="Todos los clientes" CssClass="scope-hidden" />
            <div class="review-actions">
                <a class="st-btn st-btn-soft" href="ComunicacionesResolucionesSri.aspx">Comunicaciones SRI</a>
                <asp:Button ID="btnTodos" runat="server" Text="Todos los clientes" ToolTip="Quita el filtro de cliente y restablece el alcance general." CssClass="st-btn st-btn-soft" OnClick="btnTodos_Click" />
                <asp:Button ID="btnRevisarPagina" runat="server" Text="Revisar esta página" ToolTip="Revisa únicamente los trámites activos con número SRI visibles en esta página, hasta 20 registros." CssClass="st-btn" OnClick="btnRevisarPagina_Click" />
                <asp:Button ID="btnRevisar" runat="server" Text="Iniciar revisión" ToolTip="Inicia la revisión del alcance seleccionado." CssClass="st-btn st-btn-primary review-start" OnClick="btnRevisar_Click" />
            </div>
        </div>
    </div>

    <asp:Label ID="lblMensaje" runat="server" CssClass="st-feedback" />
    <asp:Panel ID="pnlSinEstructura" runat="server" Visible="false" CssClass="no-structure">La base necesita la migración actualizada de Seguimiento de Trámites.</asp:Panel>

    <asp:Panel ID="pnlContenido" runat="server">
        <asp:Label ID="lblAvisoLiquidacion" runat="server" Visible="false" CssClass="st-feedback" Text="La estructura de liquidaciones no está actualizada. Los datos de liquidación y la finalización de órdenes no están disponibles. Revise las migraciones db/20261023_006_liquidacion_iva_honorarios.sql y db/20261026_001_liquidacion_factura_externa.sql." />
        <div class="st-summary">
            <div class="metric"><span>Total</span><strong><asp:Label ID="lblTotal" runat="server" Text="0" /></strong></div>
            <div class="metric"><span>Activos</span><strong><asp:Label ID="lblActivos" runat="server" Text="0" /></strong></div>
            <div class="metric"><span>Notificados</span><strong><asp:Label ID="lblNotificados" runat="server" Text="0" /></strong></div>
            <div class="metric"><span>Con providencia</span><strong><asp:Label ID="lblProvidencias" runat="server" Text="0" /></strong></div>
            <div class="metric"><span>Finalizados</span><strong><asp:Label ID="lblFinalizados" runat="server" Text="0" /></strong></div>
            <div class="metric metric-alert"><span>Con novedad</span><strong><asp:Label ID="lblErrores" runat="server" Text="0" /></strong></div>
        </div>

        <div class="st-card">
            <div class="filters" data-filtros-auto="1">
                <div class="field"><label>Buscar trámite</label><asp:TextBox ID="txtBuscar" runat="server" CssClass="input" placeholder="Cliente, número SRI, tipo o detalle" /></div>
                <div class="field"><label>Estado CRM</label><asp:DropDownList ID="ddlEstado" runat="server" CssClass="input" /></div>
                <div class="field"><span class="field-label">Mostrar</span><label class="active-toggle"><asp:CheckBox ID="chkSoloActivos" runat="server" Checked="true" CssClass="toggle-native" /><span class="toggle-track" aria-hidden="true"></span><span class="toggle-copy"><strong>Solo activos</strong></span></label></div>
                <div class="filter-actions"><asp:Button ID="btnBuscar" runat="server" data-consultar-auto="1" CausesValidation="false" Text="Filtrar" CssClass="st-btn st-btn-primary" OnClick="btnBuscar_Click" /><asp:Button ID="btnLimpiar" runat="server" Text="Limpiar" CssClass="st-btn" OnClick="btnLimpiar_Click" /></div>
            </div>
            <div class="table-meta"><span><strong><asp:Label ID="lblResultados" runat="server" /></strong></span><span>Se procesan únicamente trámites activos con número SRI.</span></div>
            <div class="grid-wrap">
                <asp:GridView ID="gvTramites" runat="server" DataKeyNames="sec" AutoGenerateColumns="false" CssClass="st-grid" AllowPaging="true" PageSize="20" OnPageIndexChanging="gvTramites_PageIndexChanging" OnRowCommand="gvTramites_RowCommand" EmptyDataText="No hay trámites que coincidan con los filtros.">
                    <Columns>
                        <asp:TemplateField HeaderText="Revisión"><ItemTemplate><asp:LinkButton ID="btnSeleccionarCliente" runat="server" Text="Revisar cliente" ToolTip="Ejecuta el worker únicamente para este cliente." CssClass="st-btn st-btn-row st-btn-select" CommandName="SeleccionarCliente" CommandArgument='<%# Eval("sec") %>' /></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Proceso"><ItemTemplate><strong><%# Eval("nroProceso") %></strong></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Cliente"><ItemTemplate><span class="cliente"><%# Server.HtmlEncode(Convert.ToString(Eval("nombreRazonSocial"))) %></span></ItemTemplate></asp:TemplateField>
                        <asp:BoundField DataField="valorSolicitado" HeaderText="Valor solicitado" DataFormatString="{0:C2}" />
                        <asp:TemplateField HeaderText="Fecha ingreso"><ItemTemplate><%# Fecha(Eval("fechaIngreso")) %></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Institución"><ItemTemplate><%# TextoOGuion(Eval("institucion")) %></ItemTemplate></asp:TemplateField>
                        <asp:BoundField DataField="tramiteNum" HeaderText="Trámite SRI" />
                        <asp:TemplateField HeaderText="Estado trámite"><ItemTemplate><span class='<%# EstadoCss(Eval("estadoSriVista")) %>'><%# TextoOGuion(Eval("estadoSriVista")) %></span></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Providencia"><ItemTemplate><div class="providencia-cell"><span><%# TextoOGuion(Eval("nroProvidencia")) %><small class="muted"><%# Convert.ToInt32(Eval("cantidadProvidencias")) > 1 ? Eval("cantidadProvidencias") + " providencias" : "" %></small></span><asp:LinkButton ID="btnAgregarProvidencia" runat="server" Text="+ Agregar" CssClass="st-btn st-btn-row st-btn-soft" CommandName="AgregarProvidencia" CommandArgument='<%# Eval("sec") %>' /></div></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Fecha límite"><ItemTemplate><%# Fecha(Eval("fechaLimite")) %></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Fecha prueba SRI"><ItemTemplate><asp:TextBox ID="txtFechaActualizadoFila" runat="server" CssClass="input grid-input" TextMode="Date" AutoPostBack="true" Text='<%# Eval("fechaRespuestaProvidencia", "{0:yyyy-MM-dd}") %>' Enabled='<%# TieneProvidencia(Eval("nroProvidencia"), Eval("pdfProvidencia")) %>' OnTextChanged="txtFechaActualizadoFila_TextChanged" ToolTip='<%# TieneProvidencia(Eval("nroProvidencia"), Eval("pdfProvidencia")) ? "Fecha de ingreso de la prueba al SRI." : "Disponible cuando exista una providencia." %>' /></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Contestación"><ItemTemplate><%# TextoOGuion(Eval("nroContestacion")) %></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Fecha contestación"><ItemTemplate><%# Fecha(Eval("fechaContestacion")) %></ItemTemplate></asp:TemplateField>
                        <asp:BoundField DataField="valorAprobado" HeaderText="Valor aprobado" DataFormatString="{0:C2}" />
                        <asp:BoundField DataField="valorAprobadoIntereses" HeaderText="Valor + intereses" DataFormatString="{0:C2}" />
                        <asp:BoundField DataField="valorDeudaCompensada" HeaderText="Compensación SRI" DataFormatString="{0:C2}" />
                        <asp:TemplateField HeaderText="Neto devuelto"><ItemTemplate><%# Moneda(Eval("valorDevolucionCompensada")) %></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Forma de pago"><ItemTemplate><asp:DropDownList ID="ddlFormaPagoFila" runat="server" CssClass="input grid-input grid-select" AutoPostBack="true" SelectedValue='<%# FormaPagoLista(Eval("formaPago")) %>' Enabled='<%# !Convert.ToBoolean(Eval("resolucionValidada")) && Convert.ToBoolean(Eval("activo")) %>' OnSelectedIndexChanged="ddlFormaPagoFila_SelectedIndexChanged"><asp:ListItem Value="NOTA DE CREDITO" Text="Nota de crédito" /><asp:ListItem Value="BANCO" Text="Banco" /><asp:ListItem Value="NO APLICA" Text="No aplica" /></asp:DropDownList></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Fecha acreditación"><ItemTemplate><%# Fecha(Eval("fechaAcreditacionFinal")) %></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Observación"><ItemTemplate><span class="obs-preview" title='<%# Server.HtmlEncode(Convert.ToString(Eval("observacion"))) %>'><%# TextoOGuion(Eval("observacion")) %></span><asp:LinkButton ID="btnObservacion" runat="server" Text="Observación" CssClass="st-btn st-btn-row st-btn-soft" CommandName="Observacion" CommandArgument='<%# Eval("sec") %>' /></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText=""><ItemTemplate><asp:LinkButton ID="btnDetalle" runat="server" Text="Detalle" CssClass="st-btn st-btn-row st-btn-detail" CommandName="VerDetalle" CommandArgument='<%# Eval("sec") %>' /></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Orden de devolución"><ItemTemplate><asp:LinkButton ID="btnFinalizarOrden" runat="server" Text="Finalizar orden" CssClass="st-btn st-btn-row st-btn-primary" CommandName="FinalizarOrden" CommandArgument='<%# Eval("sec") %>' Visible='<%# PuedeFinalizarOrden(Eval("EsOrdenDevolucion"), Eval("estadoCrm"), Eval("estadoSri"), Eval("EstadoLiquidacion"), Eval("TotalHonorarios"), Eval("NumeroFacturaHonorarios"), Eval("FechaRegistroLiq"), Eval("FechaAceptacionLiq"), Eval("activo"), Eval("NegociacionConNumeros"), Eval("ServicioVentaId")) %>' ToolTip='<%# ToolTipFinalizarOrden(Eval("EsOrdenDevolucion"), Eval("estadoCrm"), Eval("estadoSri"), Eval("EstadoLiquidacion"), Eval("TotalHonorarios"), Eval("NumeroFacturaHonorarios"), Eval("FechaRegistroLiq"), Eval("FechaAceptacionLiq"), Eval("NegociacionConNumeros"), Eval("ServicioVentaId")) %>' OnClientClick="return confirm('¿Finalizar esta orden después de la contestación del SRI?');" /><asp:HyperLink ID="lnkLiquidarFila" runat="server" Text="Liquidar" CssClass="st-btn st-btn-row st-btn-primary" NavigateUrl='<%# "LiquidacionDevoluciones.aspx?idTramite=" + Eval("sec") %>' Visible='<%# PuedeLiquidarTramite(Eval("resolucionValidada"), Eval("estadoCrm"), Eval("estadoSri"), Eval("NegociacionConNumeros"), Eval("ServicioVentaId")) %>' style="margin-left:4px;" /><div style="font-size:11px;color:#555;margin-top:2px;"><%# EstadoFacturaLiquidacion(Eval("EstadoLiquidacion"), Eval("TotalHonorarios"), Eval("NumeroFacturaHonorarios"), Eval("FechaRegistroLiq"), Eval("FechaAceptacionLiq")) %></div></ItemTemplate></asp:TemplateField>
                    </Columns>
                    <PagerStyle HorizontalAlign="Center" />
                </asp:GridView>
            </div>
        </div>

        <asp:Panel ID="pnlDetalle" runat="server" Visible="false" CssClass="detail">
            <asp:HiddenField ID="hfSec" runat="server" />
            <div class="detail-head"><h2><asp:Label ID="lblDetalleProceso" runat="server" /> · <asp:Label ID="lblDetalleCliente" runat="server" /></h2><asp:Button ID="btnCerrarDetalle" runat="server" Text="×" CssClass="st-btn app-dialog-close" OnClick="btnCerrarDetalle_Click" aria-label="Cerrar" ToolTip="Cerrar" /></div>
            <div class="detail-body">
                <div class="detail-grid">
                    <div class="ditem"><span>Tipo de trámite</span><strong><asp:Label ID="lblDetalleTipo" runat="server" /></strong></div>
                    <div class="ditem"><span>Canal</span><asp:DropDownList ID="ddlCanalDetalle" runat="server" CssClass="input" AutoPostBack="true" OnSelectedIndexChanged="ddlCanalDetalle_SelectedIndexChanged"><asp:ListItem Value="0" Text="Normal" /><asp:ListItem Value="1" Text="En línea" /></asp:DropDownList></div>
                    <div class="ditem"><span>Estado CRM</span><strong><asp:Label ID="lblDetalleEstadoCrm" runat="server" /></strong></div>
                    <div class="ditem wide"><span>Detalle</span><strong><asp:Label ID="lblDetalleDescripcion" runat="server" /></strong></div>
                    <div class="ditem"><span>Fecha de ingreso</span><strong><asp:Label ID="lblDetalleFechaIngreso" runat="server" /></strong></div>
                    <div class="ditem"><span>Vencimiento estimado</span><strong><asp:Label ID="lblDetalleVencimiento" runat="server" /></strong></div>
                    <div class="ditem"><span>Tasa</span><strong><asp:Label ID="lblDetalleTasa" runat="server" /></strong></div>
                    <div class="ditem"><span>Tasa de éxito</span><strong><asp:Label ID="lblDetalleTasaExito" runat="server" /></strong></div>
                    <div class="ditem"><span>Tasa de venta</span><strong><asp:Label ID="lblDetalleTasaVenta" runat="server" /></strong></div>
                    <div class="ditem"><span>Venta pronosticada</span><strong><asp:Label ID="lblDetallePronosticada" runat="server" /></strong></div>
                    <div class="ditem"><span>Venta aproximada</span><strong><asp:Label ID="lblDetalleAproximada" runat="server" /></strong></div>
                    <div class="ditem full"><span>Estado de revisión</span><div><asp:Literal ID="litErrorDetalle" runat="server" /><asp:Label ID="lblMensajeDetalle" runat="server" CssClass="st-feedback" /></div></div>
                </div>
                <div class="doc-links"><asp:Repeater ID="rptProvidencias" runat="server"><ItemTemplate><asp:HyperLink runat="server" CssClass="st-btn" Target="_blank" NavigateUrl='<%# Eval("pdf") %>' Text='<%# "Providencia " + Eval("orden") + ": " + Eval("numero") %>' Visible='<%# TieneValor(Eval("pdf")) %>' /><asp:Label runat="server" CssClass="st-btn" Text='<%# "Providencia " + Eval("orden") + ": " + Eval("numero") %>' Visible='<%# !TieneValor(Eval("pdf")) %>' /></ItemTemplate></asp:Repeater><asp:HyperLink ID="lnkContestacion" runat="server" CssClass="st-btn" Visible="false" /></div>
                <div style="display:none !important;">
                <div class="resolucion-definitiva" style="margin-top:16px;padding:16px;background:#f8fafc;border:1px solid #cbd5e1;border-radius:10px;">
                    <h3 style="margin-top:0;margin-bottom:12px;font-size:14px;color:#1e40af;font-weight:800;">Resolución Definitiva SRI</h3>
                    <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(210px,1fr));gap:12px;">
                        <div class="field"><label>Nro. Resolución SRI</label><asp:TextBox ID="txtResNumero" runat="server" CssClass="input" MaxLength="100" /></div>
                        <div class="field"><label>Fecha Notificación</label><asp:TextBox ID="txtResFecha" runat="server" CssClass="input" TextMode="Date" /></div>
                        <div class="field"><asp:Label runat="server" AssociatedControlID="txtResolucionEmision" Text="Fecha de emisión según la resolución" /><asp:TextBox ID="txtResolucionEmision" runat="server" CssClass="input" TextMode="Date" /></div>
                        <div class="field"><label>Capital Aprobado ($)</label><asp:TextBox ID="txtResValorAprobado" runat="server" CssClass="input" /></div>
                        <div class="field"><label>Total con Intereses ($)</label><asp:TextBox ID="txtResValorAprobadoIntereses" runat="server" CssClass="input" /></div>
                        <div class="field"><label>Intereses incluidos en el registro ($)</label><asp:Label ID="lblResIntereses" runat="server" Text="—" /></div>
                        <div class="field"><label>Deuda Compensada ($)</label><asp:TextBox ID="txtResValorDeudaCompensada" runat="server" CssClass="input" placeholder="Verifique el importe en el SRI" /></div>
                        <div class="field"><label>Neto Devuelto SRI ($)</label><asp:TextBox ID="txtResValorDevolucionCompensada" runat="server" CssClass="input" /></div>
                        <div class="field"><label>Forma de Pago</label>
                            <asp:DropDownList ID="ddlResFormaPago" runat="server" CssClass="input" AutoPostBack="true" OnSelectedIndexChanged="ddlResFormaPago_SelectedIndexChanged">
                                <asp:ListItem Value="BANCO" Text="Banco / Transferencia" />
                                <asp:ListItem Value="NOTA DE CREDITO" Text="Nota de crédito" />
                                <asp:ListItem Value="NO APLICA" Text="No aplica" />
                            </asp:DropDownList>
                        </div>
                        <div class="field" id="divNotaCredito" runat="server"><label>Nro. Nota de Crédito</label><asp:TextBox ID="txtResNumeroNotaCredito" runat="server" CssClass="input" MaxLength="100" /></div>
                    </div>
                    <div style="margin-top:10px;font-size:11px;color:#64748b;line-height:1.4;">
                        <em>Registre una resolución definitiva; una providencia o requerimiento no constituye una resolución. El total incluye capital e intereses. Los intereses se muestran por separado al consultar el registro. La compensación corresponde a deudas con el SRI.</em>
                    </div>
                    <div style="margin-top:12px;">
                        <asp:Button ID="btnGuardarResolucionDefinitiva" runat="server" Text="Registrar Resolución Definitiva" CssClass="st-btn st-btn-primary" OnClick="btnGuardarResolucionDefinitiva_Click" />
                        <asp:HyperLink ID="lnkIrALiquidacion" runat="server" Text="Ir a Liquidación Comercial" CssClass="st-btn st-btn-primary" Visible="false" style="margin-left:8px;" />
                    </div>
                </div>
                <div class="manual">
                    <div class="field"><label>Fecha acreditación final</label><asp:TextBox ID="txtFechaAcreditacion" runat="server" CssClass="input" TextMode="Date" /></div>
                    <asp:Button ID="btnGuardarManual" runat="server" Text="Guardar cierre" CssClass="st-btn st-btn-primary" OnClick="btnGuardarManual_Click" />
                </div>
                </div>
                <div class="bitacora"><h3>Últimos movimientos</h3><asp:GridView ID="gvBitacora" runat="server" AutoGenerateColumns="true" CssClass="log-grid" EmptyDataText="Aún no hay movimientos registrados." /></div>
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlObservacion" runat="server" Visible="false" CssClass="modal-mask">
            <div class="modal-box" role="dialog" aria-modal="true" aria-labelledby="tituloObservacion">
                <asp:HiddenField ID="hfObservacionSec" runat="server" />
                <div class="modal-head">
                    <div class="modal-title"><span class="modal-icon" aria-hidden="true">✎</span><div><span class="modal-kicker">Seguimiento del trámite</span><h2 id="tituloObservacion">Registrar observación</h2><p>Agregue información relevante para mantener actualizado el seguimiento.</p></div></div>
                    <asp:Button ID="btnCerrarObservacion" runat="server" Text="✕" ToolTip="Cerrar" aria-label="Cerrar" CssClass="st-btn modal-close" OnClick="btnCerrarObservacion_Click" />
                </div>
                <div class="modal-body">
                    <div class="modal-context"><span class="modal-context-label">Trámite seleccionado</span><strong><asp:Label ID="lblObservacionTramite" runat="server" /></strong></div>
                    <div class="field modal-field"><label>Detalle de la observación</label><asp:TextBox ID="txtObservacion" runat="server" TextMode="MultiLine" MaxLength="2000" placeholder="Describa la novedad, el seguimiento realizado o cualquier información importante…" /><div class="modal-hint"><span>Máximo 2000 caracteres</span></div></div>
                    <asp:Label ID="lblObservacionError" runat="server" CssClass="modal-error" />
                </div>
                <div class="modal-footer"><span class="modal-footer-note">Se guardará en la bitácora del trámite</span><div class="modal-actions"><asp:Button ID="btnCancelarObservacion" runat="server" Text="Cancelar" CssClass="st-btn modal-cancel" OnClick="btnCerrarObservacion_Click" /><asp:Button ID="btnGuardarObservacion" runat="server" Text="Guardar observación" CssClass="st-btn st-btn-primary modal-save" OnClick="btnGuardarObservacion_Click" /></div></div>
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlProvidencia" runat="server" Visible="false" CssClass="modal-mask">
            <div class="modal-box" role="dialog" aria-modal="true" aria-labelledby="tituloProvidencia">
                <asp:HiddenField ID="hfProvidenciaSec" runat="server" />
                <div class="modal-head">
                    <div class="modal-title"><span class="modal-icon" aria-hidden="true">＋</span><div><span class="modal-kicker">Seguimiento del trámite</span><h2 id="tituloProvidencia">Agregar providencia</h2><p>Registre otra providencia perteneciente al mismo trámite.</p></div></div>
                    <asp:Button ID="btnCerrarProvidencia" runat="server" Text="✕" ToolTip="Cerrar" aria-label="Cerrar" CssClass="st-btn modal-close" OnClick="btnCerrarProvidencia_Click" />
                </div>
                <div class="modal-body">
                    <div class="modal-context"><span class="modal-context-label">Trámite seleccionado</span><strong><asp:Label ID="lblProvidenciaTramite" runat="server" /></strong></div>
                    <div class="field modal-field"><label>Número de providencia *</label><asp:TextBox ID="txtNuevaProvidencia" runat="server" CssClass="input" MaxLength="150" /></div>
                    <div class="field modal-field"><label>Enlace del PDF (opcional)</label><asp:TextBox ID="txtNuevaProvidenciaPdf" runat="server" CssClass="input" MaxLength="1000" /></div>
                    <asp:Label ID="lblProvidenciaError" runat="server" CssClass="modal-error" />
                </div>
                <div class="modal-footer"><span class="modal-footer-note">Se conservarán las providencias anteriores</span><div class="modal-actions"><asp:Button ID="btnCancelarProvidencia" runat="server" Text="Cancelar" CssClass="st-btn modal-cancel" OnClick="btnCerrarProvidencia_Click" /><asp:Button ID="btnGuardarProvidencia" runat="server" Text="Guardar providencia" CssClass="st-btn st-btn-primary modal-save" OnClick="btnGuardarProvidencia_Click" /></div></div>
            </div>
        </asp:Panel>
    </asp:Panel>
</div>
</ContentTemplate>
<Triggers><asp:AsyncPostBackTrigger ControlID="btnActualizarWorker" EventName="Click" /></Triggers>
</asp:UpdatePanel>
<script src="<%= ResolveUrl("~/Scripts/seguimiento-worker.js?v=20261030a") %>" defer></script>
</asp:Content>
