<%@ Page Title="Seguimiento de trámites" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" Async="true" %>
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
<%@ Import Namespace="System.Threading.Tasks" %>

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

    private bool ExisteEstructura()
    {
        const string sql = @"
SELECT CASE
    WHEN OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITES','U') IS NOT NULL
     AND OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITESLOG','U') IS NOT NULL
     AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','tramiteEnLinea') IS NOT NULL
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
            lblMensaje.Text = "Falta la estructura actualizada de Seguimiento. Ejecute db/20260902_005_tramite_en_linea.sql.";
            return;
        }

        CargarResumen();
        CargarGrid();
    }

    private void CargarEstados()
    {
        ddlEstado.Items.Clear();
        ddlEstado.Items.Add(new ListItem("Todos los estados", ""));
        ddlEstado.Items.Add(new ListItem("En seguimiento", "EN_SEGUIMIENTO"));
        ddlEstado.Items.Add(new ListItem("Notificado", "NOTIFICADO"));
        ddlEstado.Items.Add(new ListItem("Providencia", "PROVIDENCIA"));
        ddlEstado.Items.Add(new ListItem("Contestación", "CONTESTACION"));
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
       SUM(CASE WHEN estadoCrm='FINALIZADO' OR fechaAcreditacionFinal IS NOT NULL THEN 1 ELSE 0 END) finalizados,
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

    private void CargarGrid()
    {
        StringBuilder sql = new StringBuilder(@"
SELECT sec,
       'TRM-' + RIGHT('000000'+CONVERT(VARCHAR(12),sec),6) AS nroProceso,
       nombreRazonSocial,tipoTramite,detalle,valorSolicitado,fechaIngreso,
       tramiteNum,tramiteEnLinea,estadoSri,estadoCrm,nroProvidencia,pdfProvidencia,
       fechaLimite,fechaIngresoSri,nroContestacion,pdfContestacion,fechaContestacion,
       valorAprobado,valorAprobadoIntereses,formaPago,fechaAcreditacionFinal,
       fechaEstimadaVencimiento,mesAprobacion,comisionista,mesAnioIngreso,
       tasa,tasaExito,tasaVenta,ventaPronosticada,ventaAproximada,
       ultimaRevision,ultimaRevisionExitosa,ultimoError,intentosFallidos,activo
FROM dbo.GTSEGUIMIENTOTRAMITES
WHERE 1=1 ");

        List<SqlParameter> parametros = new List<SqlParameter>();
        string buscar = (txtBuscar.Text ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            sql.Append(" AND (nombreRazonSocial LIKE @buscar OR tramiteNum LIKE @buscar OR tipoTramite LIKE @buscar OR detalle LIKE @buscar) ");
            parametros.Add(new SqlParameter("@buscar", "%" + buscar + "%"));
        }

        if (!string.IsNullOrWhiteSpace(ddlEstado.SelectedValue))
        {
            sql.Append(" AND estadoCrm=@estado ");
            parametros.Add(new SqlParameter("@estado", ddlEstado.SelectedValue));
        }

        if (chkSoloActivos.Checked)
            sql.Append(" AND activo=1 AND estadoCrm<>'FINALIZADO' ");

        sql.Append(" ORDER BY fechaIngreso DESC,sec DESC");

        DataTable dt = new DataTable();
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(sql.ToString(), cn))
        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
        {
            if (parametros.Count > 0) cmd.Parameters.AddRange(parametros.ToArray());
            da.Fill(dt);
        }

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
            return;
        }
        if (!string.Equals(e.CommandName, "VerDetalle", StringComparison.OrdinalIgnoreCase)) return;
        int sec;
        if (int.TryParse(Convert.ToString(e.CommandArgument), out sec)) CargarDetalle(sec);
    }

    private void CargarDetalle(int sec)
    {
        const string sql = @"SELECT *,'TRM-' + RIGHT('000000'+CONVERT(VARCHAR(12),sec),6) AS nroProceso FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec=@sec;";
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
                ddlCanalManual.SelectedValue = dr["tramiteEnLinea"] != DBNull.Value && Convert.ToBoolean(dr["tramiteEnLinea"]) ? "1" : "0";
                lblDetalleCanal.Text = dr["tramiteEnLinea"] != DBNull.Value && Convert.ToBoolean(dr["tramiteEnLinea"]) ? "Trámite en línea" : "Trámite normal";
                lblDetalleTramite.Text = Convert.ToString(dr["tramiteNum"]);
                lblDetalleEstadoSri.Text = TextoOGuion(dr["estadoSri"]);
                lblDetalleEstadoCrm.Text = TextoOGuion(dr["estadoCrm"]);
                lblDetalleDescripcion.Text = TextoOGuion(dr["detalle"]);
                lblDetalleValorSolicitado.Text = Moneda(dr["valorSolicitado"]);
                lblDetalleProvidencia.Text = TextoOGuion(dr["nroProvidencia"]);
                lblDetalleFechaLimite.Text = Fecha(dr["fechaLimite"]);
                lblDetalleContestacion.Text = TextoOGuion(dr["nroContestacion"]);
                lblDetalleValorAprobado.Text = Moneda(dr["valorAprobado"]);
                lblDetalleValorIntereses.Text = Moneda(dr["valorAprobadoIntereses"]);
                lblDetalleVencimiento.Text = Fecha(dr["fechaEstimadaVencimiento"]);
                lblDetalleTasa.Text = Porcentaje(dr["tasa"]);
                lblDetalleTasaExito.Text = Porcentaje(dr["tasaExito"]);
                lblDetalleTasaVenta.Text = Porcentaje(dr["tasaVenta"]);
                lblDetallePronosticada.Text = Moneda(dr["ventaPronosticada"]);
                lblDetalleAproximada.Text = Moneda(dr["ventaAproximada"]);
                txtFormaPago.Text = dr["formaPago"] == DBNull.Value ? string.Empty : Convert.ToString(dr["formaPago"]);
                txtFechaAcreditacion.Text = dr["fechaAcreditacionFinal"] == DBNull.Value ? string.Empty : Convert.ToDateTime(dr["fechaAcreditacionFinal"]).ToString("yyyy-MM-dd");
                litErrorDetalle.Text = dr["ultimoError"] == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(dr["ultimoError"]))
                    ? "<span class='ok-note'>Sin errores pendientes.</span>"
                    : "<span class='error-note'>" + Server.HtmlEncode(Convert.ToString(dr["ultimoError"])) + "</span>";
                PrepararLink(lnkProvidencia, dr["pdfProvidencia"], "Abrir PDF de providencia");
                PrepararLink(lnkContestacion, dr["pdfContestacion"], "Abrir PDF de contestación");
            }
        }

        CargarBitacora(sec);
        pnlDetalle.Visible = true;
    }

    private void CargarBitacora(int sec)
    {
        DataTable dt = new DataTable();
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"SELECT TOP 20 fecha,tipo,estadoAnterior,estadoNuevo,mensaje FROM dbo.GTSEGUIMIENTOTRAMITESLOG WHERE idSeguimiento=@sec ORDER BY fecha DESC,sec DESC", cn))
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

        DateTime fechaAcreditacion;
        object fecha = DateTime.TryParse(txtFechaAcreditacion.Text, out fechaAcreditacion) ? (object)fechaAcreditacion : DBNull.Value;
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET formaPago=@formaPago,fechaAcreditacionFinal=@fecha,tramiteEnLinea=@tramiteEnLinea,
    estadoCrm=CASE WHEN @fecha IS NULL THEN estadoCrm ELSE 'FINALIZADO' END,
    activo=CASE WHEN @fecha IS NULL THEN activo ELSE 0 END,fechaActualizacion=GETDATE()
WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'MANUAL',@mensajeManual);", cn))
        {
            cmd.Parameters.AddWithValue("@formaPago", string.IsNullOrWhiteSpace(txtFormaPago.Text) ? (object)DBNull.Value : txtFormaPago.Text.Trim());
            cmd.Parameters.AddWithValue("@fecha", fecha);
            cmd.Parameters.Add("@tramiteEnLinea", SqlDbType.Bit).Value = ddlCanalManual.SelectedValue == "1";
            cmd.Parameters.AddWithValue("@mensajeManual", "Actualización manual de forma de pago/acreditación. Canal: " + (ddlCanalManual.SelectedValue == "1" ? "En línea" : "Normal") + ".");
            cmd.Parameters.AddWithValue("@sec", sec);
            cn.Open();
            cmd.ExecuteNonQuery();
        }

        lblMensaje.Text = "Información manual guardada correctamente.";
        CargarPantalla();
        CargarDetalle(sec);
    }

    private string paginaRevision;
    private int? ClienteLote { get { return paginaRevision == null ? ClienteRevision : null; } }

    protected async void btnRevisarPagina_Click(object sender, EventArgs e)
    {
        if (gvTramites.DataKeys.Count == 0)
        {
            lblMensaje.Text = "No hay registros en la página actual.";
            return;
        }
        paginaRevision = string.Join(",", gvTramites.DataKeys.Cast<DataKey>().Select(k => Convert.ToInt32(k.Value).ToString(CultureInfo.InvariantCulture)));
        await RevisarAsync();
    }

    protected async void btnRevisar_Click(object sender, EventArgs e)
    {
        await RevisarAsync();
    }

    private async Task RevisarAsync()
    {
        if (!ExisteEstructura()) return;
        btnRevisar.Enabled = false;
        btnRevisarPagina.Enabled = false;
        lblMensaje.Text = "Revisando trámites activos en el SRI...";

        try
        {
            int activos = ContarTramitesActivos();
            if (activos == 0)
            {
                lblMensaje.Text = "No existen trámites activos con número SRI para revisar.";
                return;
            }

            LimpiarNovedadesActivas();
            ResultadoWorker resultado = await EjecutarWorkerAsync();

            if (resultado.CodigoSalida != 0)
            {
                lblMensaje.Text = "El Worker no pudo iniciar correctamente (código " +
                    resultado.CodigoSalida.ToString(CultureInfo.InvariantCulture) + "): " +
                    Server.HtmlEncode(ResumenSalida(resultado));
                return;
            }

            ResumenLote resumen = ObtenerResumenLote();
            lblMensaje.Text = "Revisión terminada. Procesados: " + resumen.Activos +
                " · Notificados: " + resumen.Notificados +
                " · Con documento: " + resumen.ConDocumento +
                " · Con novedad: " + resumen.ConError + ".";
        }
        catch (Exception ex)
        {
            lblMensaje.Text = "No fue posible ejecutar la revisión: " + Server.HtmlEncode(ex.Message);
        }
        finally
        {
            btnRevisar.Enabled = true;
            btnRevisarPagina.Enabled = true;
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

    private ResumenLote ObtenerResumenLote()
    {
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
SELECT COUNT(1) activos,
       SUM(CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(estadoSri,''))))='NOTIFICADO' THEN 1 ELSE 0 END) notificados,
       SUM(CASE WHEN pdfProvidencia IS NOT NULL OR pdfContestacion IS NOT NULL THEN 1 ELSE 0 END) conDocumento,
       SUM(CASE WHEN ultimoError IS NOT NULL AND LTRIM(RTRIM(ultimoError))<>'' THEN 1 ELSE 0 END) conError
FROM dbo.GTSEGUIMIENTOTRAMITES
WHERE activo=1 AND estadoCrm<>'FINALIZADO'
  AND tramiteNum IS NOT NULL AND LTRIM(RTRIM(tramiteNum))<>''
  AND (@idCliente IS NULL OR idCliente=@idCliente)
  AND (@pagina IS NULL OR CHARINDEX(','+CONVERT(VARCHAR(12),sec)+',', ','+@pagina+',')>0);", cn))
        {
            cmd.Parameters.Add("@idCliente", SqlDbType.Int).Value = (object)ClienteLote ?? DBNull.Value;
            cmd.Parameters.Add("@pagina", SqlDbType.VarChar, 240).Value = (object)paginaRevision ?? DBNull.Value;
            cn.Open();
            using (SqlDataReader dr = cmd.ExecuteReader())
            {
                if (!dr.Read()) return new ResumenLote();
                return new ResumenLote
                {
                    Activos = dr["activos"] == DBNull.Value ? 0 : Convert.ToInt32(dr["activos"]),
                    Notificados = dr["notificados"] == DBNull.Value ? 0 : Convert.ToInt32(dr["notificados"]),
                    ConDocumento = dr["conDocumento"] == DBNull.Value ? 0 : Convert.ToInt32(dr["conDocumento"]),
                    ConError = dr["conError"] == DBNull.Value ? 0 : Convert.ToInt32(dr["conError"])
                };
            }
        }
    }

    private async Task<ResultadoWorker> EjecutarWorkerAsync()
    {
        string webRoot = Server.MapPath("~").TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        DirectoryInfo parent = Directory.GetParent(webRoot);
        if (parent == null) throw new InvalidOperationException("No se pudo localizar la raíz del repositorio.");

        string repoRoot = parent.FullName;
        string workerRoot = Path.Combine(repoRoot, "ApiTramites", "CrmWorker");
        string proyecto = Path.Combine(workerRoot, "ApiTramites.CrmWorker.csproj");
        if (!File.Exists(proyecto))
            throw new FileNotFoundException("No se encontró ApiTramites/CrmWorker/ApiTramites.CrmWorker.csproj.", proyecto);

        string documentos = Server.MapPath("~/Documentos/SeguimientoTramites");
        string perfiles = Path.Combine(repoRoot, "ApiTramites", "data", "ChromeProfileSriCRM");
        Directory.CreateDirectory(documentos);
        Directory.CreateDirectory(perfiles);

        ProcessStartInfo psi = new ProcessStartInfo();
        psi.FileName = "dotnet";
        psi.Arguments = "run --project \"" + proyecto + "\" --configuration Debug";
        psi.WorkingDirectory = workerRoot;
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;
        psi.EnvironmentVariables["CRM_CONNECTION_STRING"] = CadenaConexion;
        psi.EnvironmentVariables["CRM_SEGUIMIENTO_DOCUMENTOS"] = documentos;
        psi.EnvironmentVariables["CRM_CHROME_PROFILE_ROOT"] = perfiles;
        psi.EnvironmentVariables["CRM_CLIENTE_FILTRO"] = ClienteLote.HasValue ? ClienteLote.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
        psi.EnvironmentVariables["CRM_TRAMITES_PAGINA"] = paginaRevision ?? string.Empty;

        using (Process proceso = new Process())
        {
            proceso.StartInfo = psi;
            if (!proceso.Start()) throw new InvalidOperationException("Windows no pudo iniciar dotnet.");

            Task<string> salidaTask = proceso.StandardOutput.ReadToEndAsync();
            Task<string> errorTask = proceso.StandardError.ReadToEndAsync();
            bool termino = await Task.Run(() => proceso.WaitForExit(900000));
            if (!termino)
            {
                try { proceso.Kill(); } catch { }
                throw new TimeoutException("El Worker superó 15 minutos de ejecución y fue detenido.");
            }

            return new ResultadoWorker
            {
                CodigoSalida = proceso.ExitCode,
                Salida = await salidaTask,
                Error = await errorTask
            };
        }
    }

    private static string ResumenSalida(ResultadoWorker r)
    {
        string texto = string.IsNullOrWhiteSpace(r.Error) ? r.Salida : r.Error;
        if (string.IsNullOrWhiteSpace(texto)) return "Sin detalle adicional.";
        string[] lineas = texto.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        string resumen = string.Join(" | ", lineas.Skip(Math.Max(0, lineas.Length - 8)));
        return resumen.Length > 1000 ? resumen.Substring(0, 1000) : resumen;
    }

    private static string Normalizar(string texto)
    {
        return (texto ?? string.Empty).Trim().ToUpperInvariant()
            .Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U");
    }

    private static string TextoOGuion(object valor) { return valor == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(valor)) ? "—" : Convert.ToString(valor); }
    private static string Fecha(object valor) { return valor == DBNull.Value ? "—" : Convert.ToDateTime(valor).ToString("dd/MM/yyyy"); }
    private static string Moneda(object valor) { return valor == DBNull.Value ? "—" : Convert.ToDecimal(valor).ToString("C2", new CultureInfo("es-EC")); }
    private static string Porcentaje(object valor) { return valor == DBNull.Value ? "—" : (Convert.ToDecimal(valor) * 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%"; }
    protected string EstadoCss(object valor) { string e = Normalizar(Convert.ToString(valor)).Replace("_", "-"); return "estado estado-" + (string.IsNullOrWhiteSpace(e) ? "PENDIENTE" : e); }
    protected string Canal(object valor) { return valor != DBNull.Value && Convert.ToBoolean(valor) ? "En línea" : "Normal"; }

    private sealed class ResultadoWorker
    {
        public int CodigoSalida;
        public string Salida;
        public string Error;
    }

    private sealed class ResumenLote
    {
        public int Activos;
        public int Notificados;
        public int ConDocumento;
        public int ConError;
    }
</script>

<asp:Content ID="SeguimientoHead" ContentPlaceHolderID="head" runat="server">
<style>
.st-page{max-width:1500px;margin:0 auto;padding:24px;font-family:'Segoe UI',Arial,sans-serif;color:#18324a}.st-header{display:flex;justify-content:space-between;gap:20px;align-items:flex-start;margin-bottom:20px}.st-kicker{font-size:11px;font-weight:800;letter-spacing:.08em;text-transform:uppercase;color:#2870c7}.st-header h1{margin:4px 0 5px;color:#123d67;font-size:28px}.st-header p{margin:0;color:#60758a;font-size:13px;max-width:850px}.st-btn{display:inline-flex;align-items:center;justify-content:center;min-height:40px;padding:0 15px;border:1px solid #bfd0e1;border-radius:9px;background:#fff;color:#204c79;font-weight:800;font-size:12px;cursor:pointer;text-decoration:none}.st-btn:hover{background:#f2f7fd;color:#123d67}.st-btn-primary{background:#1f67bd;border-color:#1f67bd;color:#fff;box-shadow:0 5px 14px rgba(31,103,189,.18)}.st-btn-primary:hover{background:#19579f;color:#fff}.st-message{display:block;margin:0 0 16px;padding:11px 14px;border:1px solid #d7e4f1;background:#f7fbff;border-radius:9px;color:#355a7e;font-size:12px}.st-summary{display:grid;grid-template-columns:repeat(6,minmax(0,1fr));gap:12px;margin-bottom:16px}.metric{background:#fff;border:1px solid #dbe6f1;border-radius:12px;padding:14px;box-shadow:0 3px 12px rgba(18,61,103,.045)}.metric span{display:block;font-size:10px;text-transform:uppercase;letter-spacing:.05em;color:#73879a;font-weight:800}.metric strong{display:block;margin-top:5px;font-size:24px;color:#163e67}.metric-alert strong{color:#a4473b}.st-card{background:#fff;border:1px solid #dbe6f1;border-radius:13px;box-shadow:0 4px 16px rgba(18,61,103,.05);overflow:hidden}.filters{display:grid;grid-template-columns:minmax(240px,2fr) minmax(190px,1fr) auto auto;gap:12px;align-items:end;padding:16px;border-bottom:1px solid #e5edf5;background:#f9fbfe}.field label{display:block;margin-bottom:5px;color:#48647f;font-size:10px;font-weight:800;text-transform:uppercase}.input{width:100%;height:40px;box-sizing:border-box;border:1px solid #bfd1e3;border-radius:8px;background:#fff;padding:0 10px;color:#18324a;font-size:12px}.check-line{height:40px;display:flex;align-items:center;gap:7px;color:#48647f;font-size:12px;font-weight:700}.table-meta{display:flex;justify-content:space-between;align-items:center;padding:12px 16px;color:#6b7f91;font-size:11px}.grid-wrap{overflow-x:auto}.st-grid{width:100%;border-collapse:collapse;min-width:1150px}.st-grid th{padding:10px 9px;background:#edf4fb;color:#355574;text-align:left;font-size:10px;text-transform:uppercase;white-space:nowrap;border-bottom:1px solid #d9e5f0}.st-grid td{padding:10px 9px;border-bottom:1px solid #edf2f7;font-size:12px;vertical-align:middle}.st-grid tr:hover td{background:#f8fbff}.cliente{font-weight:800;color:#244969}.muted{display:block;color:#7b8fa2;font-size:10px;margin-top:2px}.estado,.canal{display:inline-block;border-radius:999px;padding:4px 8px;background:#eef3f8;color:#4e657b;font-size:10px;font-weight:800;white-space:nowrap}.canal-linea{background:#e9f3ff;color:#225fa7}.estado-NOTIFICADO{background:#fff4d8;color:#8a5b00}.estado-PROVIDENCIA{background:#fff0e6;color:#9a4d1e}.estado-CONTESTACION{background:#f3edff;color:#6840a6}.estado-ACREDITACION,.estado-FINALIZADO{background:#e8f6ee;color:#267047}.detail{margin-top:18px;border:1px solid #cfddeb;border-radius:13px;background:#fff;box-shadow:0 8px 24px rgba(20,58,94,.08);overflow:hidden}.detail-head{display:flex;justify-content:space-between;align-items:center;padding:15px 18px;background:#f4f8fc;border-bottom:1px solid #dce7f2}.detail-head h2{margin:0;color:#173f68;font-size:17px}.detail-body{padding:18px}.detail-grid{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:13px}.ditem{padding:10px;border:1px solid #e0e9f2;border-radius:9px;background:#fbfdff}.ditem span{display:block;color:#75899c;font-size:9px;text-transform:uppercase;font-weight:800}.ditem strong{display:block;margin-top:4px;color:#234663;font-size:12px;word-break:break-word}.wide{grid-column:span 2}.full{grid-column:1/-1}.manual{margin-top:16px;padding-top:16px;border-top:1px solid #e5edf5;display:grid;grid-template-columns:180px 1fr 220px auto;gap:12px;align-items:end}.doc-links{display:flex;gap:8px;flex-wrap:wrap;margin-top:14px}.ok-note{color:#2c7049;font-weight:700}.error-note{color:#a13f34;font-weight:700}.bitacora{margin-top:16px}.bitacora h3{font-size:13px;color:#234b70}.log-grid{width:100%;border-collapse:collapse}.log-grid th,.log-grid td{padding:7px;border-bottom:1px solid #edf2f7;font-size:10px;text-align:left}.no-structure{padding:24px;border:1px solid #efc8a4;background:#fff8f1;border-radius:12px;color:#815426}@media(max-width:1100px){.st-summary{grid-template-columns:repeat(3,1fr)}.detail-grid{grid-template-columns:repeat(2,1fr)}.filters{grid-template-columns:1fr 1fr}.manual{grid-template-columns:1fr 1fr}.manual .st-btn{grid-column:1/-1}}@media(max-width:650px){.st-page{padding:14px}.st-header{display:block}.st-header .st-btn{margin-top:12px}.st-summary{grid-template-columns:repeat(2,1fr)}.filters,.detail-grid,.manual{grid-template-columns:1fr}.wide{grid-column:auto}}
</style>
</asp:Content>

<asp:Content ID="SeguimientoBody" ContentPlaceHolderID="MainContent" runat="server">
<div class="st-page">
    <div class="st-header">
        <div>
            <span class="st-kicker">Análisis · Gestión de trámites</span>
            <h1>Seguimiento de trámites</h1>
            <p>La revisión recorre los trámites activos de todos los clientes o del cliente seleccionado en la tabla. Primero consulta públicamente el estado de cada trámite en el SRI y solo cuando está NOTIFICADO usa las credenciales del cliente. Los trámites en línea usan Historial de mis trámites; los demás usan Documentos notificados electrónicamente.</p>
        </div>
        <div>
        <asp:Label ID="lblAlcance" runat="server" Text="Todos los clientes" CssClass="muted" />
        <asp:Button ID="btnTodos" runat="server" Text="Seleccionar todos los clientes" CssClass="st-btn" OnClick="btnTodos_Click" />
        <asp:Button ID="btnRevisarPagina" runat="server" Text="Comprobar página actual (hasta 20)" ToolTip="Revisa únicamente los trámites activos con número SRI de esta página, independientemente del cliente seleccionado." CssClass="st-btn" OnClick="btnRevisarPagina_Click" />
        <asp:Button ID="btnRevisar" runat="server" Text="Revisar trámites ahora" CssClass="st-btn st-btn-primary" OnClick="btnRevisar_Click" />
        </div>
    </div>

    <asp:Label ID="lblMensaje" runat="server" CssClass="st-message" />
    <asp:Panel ID="pnlSinEstructura" runat="server" Visible="false" CssClass="no-structure">La base necesita la migración actualizada de Seguimiento de Trámites.</asp:Panel>

    <asp:Panel ID="pnlContenido" runat="server">
        <div class="st-summary">
            <div class="metric"><span>Total</span><strong><asp:Label ID="lblTotal" runat="server" Text="0" /></strong></div>
            <div class="metric"><span>Activos</span><strong><asp:Label ID="lblActivos" runat="server" Text="0" /></strong></div>
            <div class="metric"><span>Notificados</span><strong><asp:Label ID="lblNotificados" runat="server" Text="0" /></strong></div>
            <div class="metric"><span>Con providencia</span><strong><asp:Label ID="lblProvidencias" runat="server" Text="0" /></strong></div>
            <div class="metric"><span>Finalizados</span><strong><asp:Label ID="lblFinalizados" runat="server" Text="0" /></strong></div>
            <div class="metric metric-alert"><span>Con novedad</span><strong><asp:Label ID="lblErrores" runat="server" Text="0" /></strong></div>
        </div>

        <div class="st-card">
            <div class="filters">
                <div class="field"><label>Buscar</label><asp:TextBox ID="txtBuscar" runat="server" CssClass="input" placeholder="Cliente, trámite, tipo o detalle" /></div>
                <div class="field"><label>Estado CRM</label><asp:DropDownList ID="ddlEstado" runat="server" CssClass="input" /></div>
                <div class="check-line"><asp:CheckBox ID="chkSoloActivos" runat="server" Checked="true" Text=" Solo activos" /></div>
                <div><asp:Button ID="btnBuscar" runat="server" Text="Aplicar" CssClass="st-btn st-btn-primary" OnClick="btnBuscar_Click" /> <asp:Button ID="btnLimpiar" runat="server" Text="Limpiar" CssClass="st-btn" OnClick="btnLimpiar_Click" /></div>
            </div>
            <div class="table-meta"><span><asp:Label ID="lblResultados" runat="server" /></span><span>La revisión procesa los trámites activos uno por uno.</span></div>
            <div class="grid-wrap">
                <asp:GridView ID="gvTramites" runat="server" DataKeyNames="sec" AutoGenerateColumns="false" CssClass="st-grid" AllowPaging="true" PageSize="20" OnPageIndexChanging="gvTramites_PageIndexChanging" OnRowCommand="gvTramites_RowCommand" EmptyDataText="No hay trámites que coincidan con los filtros.">
                    <Columns>
                        <asp:TemplateField HeaderText="Revisar cliente"><ItemTemplate><asp:LinkButton ID="btnSeleccionarCliente" runat="server" Text="Seleccionar" CssClass="st-btn" CommandName="SeleccionarCliente" CommandArgument='<%# Eval("sec") %>' /></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Proceso"><ItemTemplate><strong><%# Eval("nroProceso") %></strong><span class="muted"><%# Eval("fechaIngreso", "{0:dd/MM/yyyy}") %></span></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Cliente"><ItemTemplate><span class="cliente"><%# Server.HtmlEncode(Convert.ToString(Eval("nombreRazonSocial"))) %></span><span class="muted"><%# Server.HtmlEncode(Convert.ToString(Eval("tipoTramite"))) %></span></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Canal"><ItemTemplate><span class='<%# Convert.ToBoolean(Eval("tramiteEnLinea")) ? "canal canal-linea" : "canal" %>'><%# Canal(Eval("tramiteEnLinea")) %></span></ItemTemplate></asp:TemplateField>
                        <asp:BoundField DataField="valorSolicitado" HeaderText="Valor solicitado" DataFormatString="{0:C2}" />
                        <asp:BoundField DataField="tramiteNum" HeaderText="Trámite SRI" />
                        <asp:TemplateField HeaderText="Estado SRI"><ItemTemplate><span class='<%# EstadoCss(Eval("estadoSri")) %>'><%# TextoOGuion(Eval("estadoSri")) %></span></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Estado CRM"><ItemTemplate><span class='<%# EstadoCss(Eval("estadoCrm")) %>'><%# TextoOGuion(Eval("estadoCrm")) %></span></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Providencia"><ItemTemplate><%# TextoOGuion(Eval("nroProvidencia")) %><span class="muted"><%# Fecha(Eval("fechaLimite")) %></span></ItemTemplate></asp:TemplateField>
                        <asp:BoundField DataField="valorAprobado" HeaderText="Valor aprobado" DataFormatString="{0:C2}" />
                        <asp:TemplateField HeaderText="Vencimiento"><ItemTemplate><%# Fecha(Eval("fechaEstimadaVencimiento")) %></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Última revisión"><ItemTemplate><%# Eval("ultimaRevision") == DBNull.Value ? "—" : Eval("ultimaRevision", "{0:dd/MM/yyyy HH:mm}") %><span class="muted"><%# Eval("ultimoError") == DBNull.Value || String.IsNullOrWhiteSpace(Convert.ToString(Eval("ultimoError"))) ? "" : "● Novedad registrada" %></span></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText=""><ItemTemplate><asp:LinkButton ID="btnDetalle" runat="server" Text="Ver detalle" CssClass="st-btn" CommandName="VerDetalle" CommandArgument='<%# Eval("sec") %>' /></ItemTemplate></asp:TemplateField>
                    </Columns>
                    <PagerStyle HorizontalAlign="Center" />
                </asp:GridView>
            </div>
        </div>

        <asp:Panel ID="pnlDetalle" runat="server" Visible="false" CssClass="detail">
            <asp:HiddenField ID="hfSec" runat="server" />
            <div class="detail-head"><h2><asp:Label ID="lblDetalleProceso" runat="server" /> · <asp:Label ID="lblDetalleCliente" runat="server" /></h2><asp:Button ID="btnCerrarDetalle" runat="server" Text="Cerrar" CssClass="st-btn" OnClick="btnCerrarDetalle_Click" /></div>
            <div class="detail-body">
                <div class="detail-grid">
                    <div class="ditem"><span>Tipo de trámite</span><strong><asp:Label ID="lblDetalleTipo" runat="server" /></strong></div>
                    <div class="ditem"><span>Canal</span><strong><asp:Label ID="lblDetalleCanal" runat="server" /></strong></div>
                    <div class="ditem"><span>Número de trámite</span><strong><asp:Label ID="lblDetalleTramite" runat="server" /></strong></div>
                    <div class="ditem"><span>Estado SRI</span><strong><asp:Label ID="lblDetalleEstadoSri" runat="server" /></strong></div>
                    <div class="ditem"><span>Estado CRM</span><strong><asp:Label ID="lblDetalleEstadoCrm" runat="server" /></strong></div>
                    <div class="ditem wide"><span>Detalle</span><strong><asp:Label ID="lblDetalleDescripcion" runat="server" /></strong></div>
                    <div class="ditem"><span>Valor solicitado</span><strong><asp:Label ID="lblDetalleValorSolicitado" runat="server" /></strong></div>
                    <div class="ditem"><span>Vencimiento estimado</span><strong><asp:Label ID="lblDetalleVencimiento" runat="server" /></strong></div>
                    <div class="ditem"><span>N.º Providencia</span><strong><asp:Label ID="lblDetalleProvidencia" runat="server" /></strong></div>
                    <div class="ditem"><span>Fecha límite</span><strong><asp:Label ID="lblDetalleFechaLimite" runat="server" /></strong></div>
                    <div class="ditem"><span>N.º Contestación</span><strong><asp:Label ID="lblDetalleContestacion" runat="server" /></strong></div>
                    <div class="ditem"><span>Valor aprobado</span><strong><asp:Label ID="lblDetalleValorAprobado" runat="server" /></strong></div>
                    <div class="ditem"><span>Valor + intereses</span><strong><asp:Label ID="lblDetalleValorIntereses" runat="server" /></strong></div>
                    <div class="ditem"><span>Tasa</span><strong><asp:Label ID="lblDetalleTasa" runat="server" /></strong></div>
                    <div class="ditem"><span>Tasa de éxito</span><strong><asp:Label ID="lblDetalleTasaExito" runat="server" /></strong></div>
                    <div class="ditem"><span>Tasa de venta</span><strong><asp:Label ID="lblDetalleTasaVenta" runat="server" /></strong></div>
                    <div class="ditem"><span>Venta pronosticada</span><strong><asp:Label ID="lblDetallePronosticada" runat="server" /></strong></div>
                    <div class="ditem"><span>Venta aproximada</span><strong><asp:Label ID="lblDetalleAproximada" runat="server" /></strong></div>
                    <div class="ditem full"><span>Estado de revisión</span><strong><asp:Literal ID="litErrorDetalle" runat="server" /></strong></div>
                </div>
                <div class="doc-links"><asp:HyperLink ID="lnkProvidencia" runat="server" CssClass="st-btn" Visible="false" /><asp:HyperLink ID="lnkContestacion" runat="server" CssClass="st-btn" Visible="false" /></div>
                <div class="manual">
                    <div class="field"><asp:Label ID="lblCanalManual" runat="server" AssociatedControlID="ddlCanalManual" Text="Canal del trámite" /><asp:DropDownList ID="ddlCanalManual" runat="server" CssClass="input"><asp:ListItem Value="0" Text="Normal" /><asp:ListItem Value="1" Text="En línea" /></asp:DropDownList></div>
                    <div class="field"><label>Forma de pago (manual)</label><asp:TextBox ID="txtFormaPago" runat="server" CssClass="input" placeholder="Ej. Nota de crédito" /></div>
                    <div class="field"><label>Fecha acreditación final</label><asp:TextBox ID="txtFechaAcreditacion" runat="server" CssClass="input" TextMode="Date" /></div>
                    <asp:Button ID="btnGuardarManual" runat="server" Text="Guardar actualización" CssClass="st-btn st-btn-primary" OnClick="btnGuardarManual_Click" />
                </div>
                <div class="bitacora"><h3>Últimos movimientos</h3><asp:GridView ID="gvBitacora" runat="server" AutoGenerateColumns="true" CssClass="log-grid" EmptyDataText="Aún no hay movimientos registrados." /></div>
            </div>
        </asp:Panel>
    </asp:Panel>
</div>
</asp:Content>
