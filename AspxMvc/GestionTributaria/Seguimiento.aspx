<%@ Page Title="Seguimiento de trámites" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" Async="true" %>
<%@ Import Namespace="System" %>
<%@ Import Namespace="System.Collections.Generic" %>
<%@ Import Namespace="System.Configuration" %>
<%@ Import Namespace="System.Data" %>
<%@ Import Namespace="System.Data.SqlClient" %>
<%@ Import Namespace="System.Globalization" %>
<%@ Import Namespace="System.IO" %>
<%@ Import Namespace="System.Linq" %>
<%@ Import Namespace="System.Net.Http" %>
<%@ Import Namespace="System.Text" %>
<%@ Import Namespace="System.Threading.Tasks" %>
<%@ Import Namespace="Newtonsoft.Json" %>
<%@ Import Namespace="Newtonsoft.Json.Linq" %>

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

        if (!IsPostBack)
        {
            CargarEstados();
            CargarPantalla();
        }
    }

    private void CargarPantalla()
    {
        if (!ExisteEstructura())
        {
            pnlSinEstructura.Visible = true;
            pnlContenido.Visible = false;
            lblMensaje.Text = "La estructura de Seguimiento de Trámites todavía no existe en esta base. Ejecute db/20260831_001_seguimiento_tramites.sql.";
            return;
        }

        pnlSinEstructura.Visible = false;
        pnlContenido.Visible = true;
        CargarResumen();
        CargarGrid();
    }

    private bool ExisteEstructura()
    {
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITES','U') IS NULL THEN 0 ELSE 1 END", cn))
        {
            cn.Open();
            return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }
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
SELECT
    COUNT(1) total,
    SUM(CASE WHEN activo = 1 AND estadoCrm <> 'FINALIZADO' THEN 1 ELSE 0 END) activos,
    SUM(CASE WHEN UPPER(ISNULL(estadoSri,'')) = 'NOTIFICADO' THEN 1 ELSE 0 END) notificados,
    SUM(CASE WHEN nroProvidencia IS NOT NULL OR pdfProvidencia IS NOT NULL THEN 1 ELSE 0 END) providencias,
    SUM(CASE WHEN estadoCrm = 'FINALIZADO' OR fechaAcreditacionFinal IS NOT NULL THEN 1 ELSE 0 END) finalizados,
    SUM(CASE WHEN ultimoError IS NOT NULL AND LTRIM(RTRIM(ultimoError)) <> '' THEN 1 ELSE 0 END) conError
FROM dbo.GTSEGUIMIENTOTRAMITES;";

        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(sql, cn))
        {
            cn.Open();
            using (SqlDataReader dr = cmd.ExecuteReader())
            {
                if (!dr.Read()) return;
                lblTotal.Text = ValorEntero(dr["total"]);
                lblActivos.Text = ValorEntero(dr["activos"]);
                lblNotificados.Text = ValorEntero(dr["notificados"]);
                lblProvidencias.Text = ValorEntero(dr["providencias"]);
                lblFinalizados.Text = ValorEntero(dr["finalizados"]);
                lblErrores.Text = ValorEntero(dr["conError"]);
            }
        }
    }

    private static string ValorEntero(object valor)
    {
        return valor == DBNull.Value ? "0" : Convert.ToInt32(valor).ToString(CultureInfo.InvariantCulture);
    }

    private void CargarGrid()
    {
        StringBuilder sql = new StringBuilder(@"
SELECT sec,
       'TRM-' + RIGHT('000000' + CONVERT(VARCHAR(12),sec),6) AS nroProceso,
       nombreRazonSocial, tipoTramite, detalle, valorSolicitado, fechaIngreso,
       tramiteNum, estadoSri, estadoCrm, nroProvidencia, pdfProvidencia,
       fechaLimite, fechaIngresoSri, nroContestacion, pdfContestacion,
       fechaContestacion, valorAprobado, valorAprobadoIntereses,
       formaPago, fechaAcreditacionFinal, fechaEstimadaVencimiento,
       mesAprobacion, comisionista, mesAnioIngreso, tasa, tasaExito,
       tasaVenta, ventaPronosticada, ventaAproximada, ultimaRevision,
       ultimaRevisionExitosa, ultimoError, intentosFallidos, activo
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
            sql.Append(" AND estadoCrm = @estado ");
            parametros.Add(new SqlParameter("@estado", ddlEstado.SelectedValue));
        }

        if (chkSoloActivos.Checked)
            sql.Append(" AND activo = 1 AND estadoCrm <> 'FINALIZADO' ");

        sql.Append(" ORDER BY CASE WHEN ultimoError IS NULL OR LTRIM(RTRIM(ultimoError))='' THEN 1 ELSE 0 END, fechaIngreso DESC, sec DESC");

        DataTable dt = new DataTable();
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(sql.ToString(), cn))
        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
        {
            cmd.Parameters.AddRange(parametros.ToArray());
            da.Fill(dt);
        }

        gvTramites.DataSource = dt;
        gvTramites.DataBind();
        lblResultados.Text = dt.Rows.Count.ToString(CultureInfo.InvariantCulture) + " trámite(s) mostrado(s)";
    }

    protected void btnBuscar_Click(object sender, EventArgs e)
    {
        CargarGrid();
    }

    protected void btnLimpiar_Click(object sender, EventArgs e)
    {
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

    protected void gvTramites_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (!string.Equals(e.CommandName, "VerDetalle", StringComparison.OrdinalIgnoreCase)) return;
        int sec;
        if (!int.TryParse(Convert.ToString(e.CommandArgument), out sec)) return;
        CargarDetalle(sec);
    }

    private void CargarDetalle(int sec)
    {
        const string sql = @"
SELECT *, 'TRM-' + RIGHT('000000' + CONVERT(VARCHAR(12),sec),6) AS nroProceso
FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec=@sec;";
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
        using (SqlCommand cmd = new SqlCommand(@"SELECT TOP 20 fecha,tipo,estadoAnterior,estadoNuevo,mensaje FROM dbo.GTSEGUIMIENTOTRAMITESLOG WHERE idSeguimiento=@sec ORDER BY fecha DESC, sec DESC", cn))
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

    protected void btnCerrarDetalle_Click(object sender, EventArgs e)
    {
        pnlDetalle.Visible = false;
    }

    protected void btnGuardarManual_Click(object sender, EventArgs e)
    {
        int sec;
        if (!int.TryParse(hfSec.Value, out sec)) return;

        DateTime fechaAcreditacion;
        object fecha = DateTime.TryParse(txtFechaAcreditacion.Text, out fechaAcreditacion)
            ? (object)fechaAcreditacion
            : DBNull.Value;

        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET formaPago=@formaPago,
    fechaAcreditacionFinal=@fecha,
    estadoCrm=CASE WHEN @fecha IS NULL THEN estadoCrm ELSE 'FINALIZADO' END,
    activo=CASE WHEN @fecha IS NULL THEN activo ELSE 0 END,
    fechaActualizacion=GETDATE()
WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'MANUAL','Actualización manual de forma de pago/acreditación.');", cn))
        {
            cmd.Parameters.AddWithValue("@formaPago", string.IsNullOrWhiteSpace(txtFormaPago.Text) ? (object)DBNull.Value : txtFormaPago.Text.Trim());
            cmd.Parameters.AddWithValue("@fecha", fecha);
            cmd.Parameters.AddWithValue("@sec", sec);
            cn.Open();
            cmd.ExecuteNonQuery();
        }

        lblMensaje.Text = "Información manual guardada correctamente.";
        CargarPantalla();
        CargarDetalle(sec);
    }

    protected async void btnRevisar_Click(object sender, EventArgs e)
    {
        if (!ExisteEstructura()) return;
        btnRevisar.Enabled = false;
        try
        {
            ResultadoLote resultado = await EjecutarRevisionAsync();
            lblMensaje.Text = string.Format(CultureInfo.InvariantCulture,
                "Revisión terminada: {0} procesados, {1} correctos, {2} con novedad/error. El recorrido no se detuvo por fallos individuales.",
                resultado.Procesados, resultado.Correctos, resultado.ConError);
        }
        catch (Exception ex)
        {
            lblMensaje.Text = "No fue posible iniciar la revisión: " + Server.HtmlEncode(ex.Message);
        }
        finally
        {
            btnRevisar.Enabled = true;
            CargarPantalla();
        }
    }

    private async Task<ResultadoLote> EjecutarRevisionAsync()
    {
        ResultadoLote lote = new ResultadoLote();
        DataTable pendientes = ObtenerTramitesActivos();

        foreach (DataRow row in pendientes.Rows)
        {
            lote.Procesados++;
            int sec = Convert.ToInt32(row["sec"]);
            try
            {
                string tramite = Convert.ToString(row["tramiteNum"]).Trim();
                EstadoApi estado = await ConsultarEstadoAsync(tramite);
                if (!estado.Exitoso)
                {
                    RegistrarError(sec, "ESTADO_API", estado.Mensaje);
                    lote.ConError++;
                    continue;
                }

                string estadoAnterior = Convert.ToString(row["estadoSri"]);
                ActualizarEstadoSri(sec, estado.Estado, estadoAnterior);

                if (!EsNotificado(estado.Estado))
                {
                    MarcarRevisionExitosa(sec);
                    lote.Correctos++;
                    continue;
                }

                CredencialSri credencial = ObtenerCredencialSri(Convert.ToInt32(row["idCliente"]));
                if (credencial == null)
                {
                    RegistrarError(sec, "CREDENCIALES", "El cliente no tiene credenciales SRI disponibles en CLIENTEPASSWORD.");
                    lote.ConError++;
                    continue;
                }

                DocumentoApi documentos = await ConsultarDocumentosAsync(tramite, credencial);
                if (!documentos.Exitoso)
                {
                    RegistrarError(sec, documentos.ErrorCredenciales ? "CREDENCIALES" : "DOCUMENTOS_API", documentos.Mensaje);
                    lote.ConError++;
                    continue;
                }

                await GuardarDocumentosFisicosAsync(tramite, documentos);
                ActualizarDocumentos(sec, documentos);
                MarcarRevisionExitosa(sec);
                lote.Correctos++;
            }
            catch (Exception ex)
            {
                RegistrarError(sec, "EXCEPCION", ex.Message);
                lote.ConError++;
            }
        }
        return lote;
    }

    private DataTable ObtenerTramitesActivos()
    {
        DataTable dt = new DataTable();
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
SELECT sec,idCliente,tramiteNum,estadoSri
FROM dbo.GTSEGUIMIENTOTRAMITES
WHERE activo=1 AND estadoCrm <> 'FINALIZADO' AND tramiteNum IS NOT NULL AND LTRIM(RTRIM(tramiteNum))<>''
ORDER BY ISNULL(ultimaRevision,'19000101'), sec", cn))
        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
        {
            da.Fill(dt);
        }
        return dt;
    }

    private async Task<EstadoApi> ConsultarEstadoAsync(string tramite)
    {
        string plantilla = (ConfigurationManager.AppSettings["SriTramitesEstadoUrl"] ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(plantilla))
            return EstadoApi.Error("Falta configurar SriTramitesEstadoUrl. No se consultaron credenciales ni documentos.");

        string url = plantilla.Replace("{tramite}", Uri.EscapeDataString(tramite));
        using (HttpClient client = CrearClienteApi())
        {
            HttpResponseMessage response = await client.GetAsync(url);
            string body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                return EstadoApi.Error("API de estado respondió HTTP " + (int)response.StatusCode + ".");

            string estado = ExtraerEstado(body);
            return string.IsNullOrWhiteSpace(estado)
                ? EstadoApi.Error("La API respondió, pero no fue posible identificar el estado del trámite.")
                : EstadoApi.Ok(estado);
        }
    }

    private async Task<DocumentoApi> ConsultarDocumentosAsync(string tramite, CredencialSri credencial)
    {
        string url = (ConfigurationManager.AppSettings["SriTramitesDocumentosUrl"] ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(url))
            return DocumentoApi.Error("El trámite está NOTIFICADO, pero falta configurar SriTramitesDocumentosUrl.", false);

        JObject payload = new JObject
        {
            ["tramite"] = tramite,
            ["usuario"] = credencial.Usuario,
            ["usuarioAdicional"] = credencial.Adicional ?? string.Empty,
            ["password"] = credencial.Password
        };

        using (HttpClient client = CrearClienteApi())
        using (StringContent content = new StringContent(payload.ToString(Formatting.None), Encoding.UTF8, "application/json"))
        {
            HttpResponseMessage response = await client.PostAsync(url, content);
            string body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                bool credenciales = response.StatusCode == System.Net.HttpStatusCode.Unauthorized || response.StatusCode == System.Net.HttpStatusCode.Forbidden || ContieneErrorCredenciales(body);
                return DocumentoApi.Error(credenciales ? "Credenciales SRI rechazadas." : "API de documentos respondió HTTP " + (int)response.StatusCode + ".", credenciales);
            }

            JObject json;
            try { json = JObject.Parse(body); }
            catch { return DocumentoApi.Error("La API de documentos no devolvió JSON válido.", false); }

            DocumentoApi r = new DocumentoApi { Exitoso = true };
            r.NroProvidencia = ValorJson(json, "nroProvidencia", "numeroProvidencia", "providencia");
            r.PdfProvidenciaUrl = ValorJson(json, "pdfProvidenciaUrl", "urlProvidencia", "pdfProvidencia");
            r.PdfProvidenciaBase64 = ValorJson(json, "pdfProvidenciaBase64", "providenciaBase64");
            r.FechaLimite = FechaJson(json, "fechaLimite", "fechaVencimiento");
            r.FechaIngresoSri = FechaJson(json, "fechaIngresoSri", "fechaIngresoSRI");
            r.NroContestacion = ValorJson(json, "nroContestacion", "numeroContestacion", "contestacion");
            r.PdfContestacionUrl = ValorJson(json, "pdfContestacionUrl", "urlContestacion", "pdfContestacion");
            r.PdfContestacionBase64 = ValorJson(json, "pdfContestacionBase64", "contestacionBase64");
            r.FechaContestacion = FechaJson(json, "fechaContestacion");
            r.ValorAprobado = DecimalJson(json, "valorAprobado", "valorAprobaado");
            r.ValorAprobadoIntereses = DecimalJson(json, "valorAprobadoIntereses", "valorAprobadoInt");
            return r;
        }
    }

    private HttpClient CrearClienteApi()
    {
        HttpClient client = new HttpClient();
        int segundos;
        if (!int.TryParse(ConfigurationManager.AppSettings["SriTramitesTimeoutSeconds"], out segundos) || segundos < 10)
            segundos = 90;
        client.Timeout = TimeSpan.FromSeconds(segundos);
        string apiKey = (ConfigurationManager.AppSettings["SriTramitesApiKey"] ?? ConfigurationManager.AppSettings["SriApiKey"] ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(apiKey)) client.DefaultRequestHeaders.TryAddWithoutValidation("XApiKey", apiKey);
        return client;
    }

    private CredencialSri ObtenerCredencialSri(int idCliente)
    {
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 1 NombreUsuario, adicional, Password
FROM dbo.CLIENTEPASSWORD
WHERE idCliente=@idCliente
  AND (UPPER(ISNULL(Institucion,'')) LIKE '%SRI%' OR UPPER(ISNULL(Institucion,'')) LIKE '%RENTAS%')
ORDER BY CASE WHEN UPPER(ISNULL(Institucion,'')) LIKE '%SRI%' THEN 0 ELSE 1 END, sec DESC", cn))
        {
            cmd.Parameters.AddWithValue("@idCliente", idCliente);
            cn.Open();
            using (SqlDataReader dr = cmd.ExecuteReader())
            {
                if (!dr.Read()) return null;
                string usuario = Convert.ToString(dr["NombreUsuario"]);
                string password = Convert.ToString(dr["Password"]);
                if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(password)) return null;
                return new CredencialSri
                {
                    Usuario = usuario.Trim(),
                    Adicional = dr["adicional"] == DBNull.Value ? string.Empty : Convert.ToString(dr["adicional"]).Trim(),
                    Password = password
                };
            }
        }
    }

    private void ActualizarEstadoSri(int sec, string nuevo, string anterior)
    {
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET estadoSri=@nuevo,
    estadoCrm=CASE WHEN UPPER(@nuevo)='NOTIFICADO' AND estadoCrm='EN_SEGUIMIENTO' THEN 'NOTIFICADO' ELSE estadoCrm END,
    ultimaRevision=GETDATE(), fechaActualizacion=GETDATE()
WHERE sec=@sec;
IF ISNULL(@anterior,'') <> ISNULL(@nuevo,'')
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,estadoAnterior,estadoNuevo,mensaje)
VALUES(@sec,'ESTADO',@anterior,@nuevo,'Estado SRI actualizado por revisión automática.');", cn))
        {
            cmd.Parameters.AddWithValue("@sec", sec);
            cmd.Parameters.AddWithValue("@nuevo", (object)nuevo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@anterior", string.IsNullOrWhiteSpace(anterior) ? (object)DBNull.Value : anterior);
            cn.Open();
            cmd.ExecuteNonQuery();
        }
    }

    private void ActualizarDocumentos(int sec, DocumentoApi d)
    {
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET nroProvidencia=COALESCE(@nroProvidencia,nroProvidencia),
    pdfProvidencia=COALESCE(@pdfProvidencia,pdfProvidencia),
    fechaLimite=COALESCE(@fechaLimite,fechaLimite),
    fechaIngresoSri=COALESCE(@fechaIngresoSri,fechaIngresoSri),
    nroContestacion=COALESCE(@nroContestacion,nroContestacion),
    pdfContestacion=COALESCE(@pdfContestacion,pdfContestacion),
    fechaContestacion=COALESCE(@fechaContestacion,fechaContestacion),
    valorAprobado=COALESCE(@valorAprobado,valorAprobado),
    valorAprobadoIntereses=COALESCE(@valorIntereses,valorAprobadoIntereses),
    mesAprobacion=CASE WHEN COALESCE(@fechaContestacion,fechaContestacion) IS NULL THEN mesAprobacion ELSE DATENAME(MONTH,COALESCE(@fechaContestacion,fechaContestacion)) END,
    estadoCrm=CASE
        WHEN fechaAcreditacionFinal IS NOT NULL THEN 'FINALIZADO'
        WHEN COALESCE(@nroContestacion,nroContestacion) IS NOT NULL OR COALESCE(@pdfContestacion,pdfContestacion) IS NOT NULL THEN 'CONTESTACION'
        WHEN COALESCE(@nroProvidencia,nroProvidencia) IS NOT NULL OR COALESCE(@pdfProvidencia,pdfProvidencia) IS NOT NULL THEN 'PROVIDENCIA'
        ELSE 'NOTIFICADO' END,
    fechaActualizacion=GETDATE()
WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'DOCUMENTOS','Revisión de documentos SRI completada.');", cn))
        {
            cmd.Parameters.AddWithValue("@sec", sec);
            ParametroNullable(cmd, "@nroProvidencia", d.NroProvidencia);
            ParametroNullable(cmd, "@pdfProvidencia", d.PdfProvidenciaGuardado ?? d.PdfProvidenciaUrl);
            ParametroNullable(cmd, "@fechaLimite", d.FechaLimite);
            ParametroNullable(cmd, "@fechaIngresoSri", d.FechaIngresoSri);
            ParametroNullable(cmd, "@nroContestacion", d.NroContestacion);
            ParametroNullable(cmd, "@pdfContestacion", d.PdfContestacionGuardado ?? d.PdfContestacionUrl);
            ParametroNullable(cmd, "@fechaContestacion", d.FechaContestacion);
            ParametroNullable(cmd, "@valorAprobado", d.ValorAprobado);
            ParametroNullable(cmd, "@valorIntereses", d.ValorAprobadoIntereses);
            cn.Open();
            cmd.ExecuteNonQuery();
        }
    }

    private async Task GuardarDocumentosFisicosAsync(string tramite, DocumentoApi d)
    {
        string carpetaRelativa = "~/Documentos/SeguimientoTramites/" + NombreSeguro(tramite) + "/";
        string carpetaFisica = Server.MapPath(carpetaRelativa);
        Directory.CreateDirectory(carpetaFisica);

        d.PdfProvidenciaGuardado = await GuardarPdfAsync(d.PdfProvidenciaBase64, d.PdfProvidenciaUrl, carpetaFisica, carpetaRelativa, "providencia.pdf");
        d.PdfContestacionGuardado = await GuardarPdfAsync(d.PdfContestacionBase64, d.PdfContestacionUrl, carpetaFisica, carpetaRelativa, "contestacion.pdf");
    }

    private async Task<string> GuardarPdfAsync(string base64, string url, string carpetaFisica, string carpetaRelativa, string nombre)
    {
        byte[] bytes = null;
        if (!string.IsNullOrWhiteSpace(base64))
        {
            try { bytes = Convert.FromBase64String(base64.Contains(",") ? base64.Substring(base64.IndexOf(',') + 1) : base64); }
            catch { bytes = null; }
        }
        else if (!string.IsNullOrWhiteSpace(url) && Uri.IsWellFormedUriString(url, UriKind.Absolute))
        {
            using (HttpClient client = CrearClienteApi())
            {
                HttpResponseMessage response = await client.GetAsync(url);
                if (response.IsSuccessStatusCode) bytes = await response.Content.ReadAsByteArrayAsync();
            }
        }

        if (bytes == null || bytes.Length == 0) return null;
        string rutaFisica = Path.Combine(carpetaFisica, nombre);
        File.WriteAllBytes(rutaFisica, bytes);
        return ResolveUrl(carpetaRelativa + nombre);
    }

    private void MarcarRevisionExitosa(int sec)
    {
        using (SqlConnection cn = new SqlConnection(CadenaConexion))
        using (SqlCommand cmd = new SqlCommand(@"UPDATE dbo.GTSEGUIMIENTOTRAMITES SET ultimaRevision=GETDATE(),ultimaRevisionExitosa=GETDATE(),ultimoError=NULL,intentosFallidos=0,fechaActualizacion=GETDATE() WHERE sec=@sec", cn))
        {
            cmd.Parameters.AddWithValue("@sec", sec);
            cn.Open();
            cmd.ExecuteNonQuery();
        }
    }

    private void RegistrarError(int sec, string tipo, string mensaje)
    {
        string limpio = string.IsNullOrWhiteSpace(mensaje) ? "Error no especificado." : mensaje;
        if (limpio.Length > 1000) limpio = limpio.Substring(0, 1000);
        try
        {
            using (SqlConnection cn = new SqlConnection(CadenaConexion))
            using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES SET ultimaRevision=GETDATE(),ultimoError=@mensaje,intentosFallidos=intentosFallidos+1,fechaActualizacion=GETDATE() WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje) VALUES(@sec,@tipo,@mensaje);", cn))
            {
                cmd.Parameters.AddWithValue("@sec", sec);
                cmd.Parameters.AddWithValue("@tipo", tipo);
                cmd.Parameters.AddWithValue("@mensaje", limpio);
                cn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }

    private static void ParametroNullable(SqlCommand cmd, string nombre, object valor)
    {
        cmd.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
    }

    private static bool EsNotificado(string estado)
    {
        return string.Equals(Normalizar(estado), "NOTIFICADO", StringComparison.OrdinalIgnoreCase);
    }

    private static string Normalizar(string texto)
    {
        return (texto ?? string.Empty).Trim().ToUpperInvariant()
            .Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U");
    }

    private static bool ContieneErrorCredenciales(string texto)
    {
        string t = Normalizar(texto);
        return t.Contains("CREDENCIAL") || t.Contains("PASSWORD") || t.Contains("CONTRASENA") || t.Contains("USUARIO INCORRECTO");
    }

    private static string ExtraerEstado(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return string.Empty;
        try
        {
            JToken token = JToken.Parse(body);
            if (token.Type == JTokenType.String) return token.ToString();
            JObject obj = token as JObject;
            if (obj == null) return string.Empty;
            return ValorJson(obj, "estado", "status", "estadoTramite", "estado_tramite");
        }
        catch { return body.Trim().Trim('"'); }
    }

    private static string ValorJson(JObject json, params string[] nombres)
    {
        foreach (string nombre in nombres)
        {
            JToken token = json.GetValue(nombre, StringComparison.OrdinalIgnoreCase);
            if (token != null && token.Type != JTokenType.Null && !string.IsNullOrWhiteSpace(token.ToString())) return token.ToString().Trim();
        }
        return null;
    }

    private static DateTime? FechaJson(JObject json, params string[] nombres)
    {
        string valor = ValorJson(json, nombres);
        DateTime fecha;
        return DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out fecha) || DateTime.TryParse(valor, new CultureInfo("es-EC"), DateTimeStyles.AllowWhiteSpaces, out fecha)
            ? (DateTime?)fecha : null;
    }

    private static decimal? DecimalJson(JObject json, params string[] nombres)
    {
        string valor = ValorJson(json, nombres);
        decimal numero;
        return decimal.TryParse(valor, NumberStyles.Any, CultureInfo.InvariantCulture, out numero) || decimal.TryParse(valor, NumberStyles.Any, new CultureInfo("es-EC"), out numero)
            ? (decimal?)numero : null;
    }

    private static string NombreSeguro(string texto)
    {
        string resultado = texto ?? "tramite";
        foreach (char c in Path.GetInvalidFileNameChars()) resultado = resultado.Replace(c, '_');
        return resultado.Replace("/", "_").Replace("\\", "_");
    }

    private static string TextoOGuion(object valor) { return valor == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(valor)) ? "—" : Convert.ToString(valor); }
    private static string Fecha(object valor) { return valor == DBNull.Value ? "—" : Convert.ToDateTime(valor).ToString("dd/MM/yyyy"); }
    private static string Moneda(object valor) { return valor == DBNull.Value ? "—" : Convert.ToDecimal(valor).ToString("C2", new CultureInfo("es-EC")); }
    private static string Porcentaje(object valor) { return valor == DBNull.Value ? "—" : (Convert.ToDecimal(valor) * 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%"; }

    protected string EstadoCss(object valor)
    {
        string e = Normalizar(Convert.ToString(valor)).Replace("_", "-");
        return "estado estado-" + (string.IsNullOrWhiteSpace(e) ? "PENDIENTE" : e);
    }

    private sealed class ResultadoLote { public int Procesados; public int Correctos; public int ConError; }
    private sealed class CredencialSri { public string Usuario; public string Adicional; public string Password; }
    private sealed class EstadoApi
    {
        public bool Exitoso; public string Estado; public string Mensaje;
        public static EstadoApi Ok(string estado) { return new EstadoApi { Exitoso = true, Estado = estado }; }
        public static EstadoApi Error(string mensaje) { return new EstadoApi { Mensaje = mensaje }; }
    }
    private sealed class DocumentoApi
    {
        public bool Exitoso; public bool ErrorCredenciales; public string Mensaje;
        public string NroProvidencia, PdfProvidenciaUrl, PdfProvidenciaBase64, PdfProvidenciaGuardado;
        public DateTime? FechaLimite, FechaIngresoSri;
        public string NroContestacion, PdfContestacionUrl, PdfContestacionBase64, PdfContestacionGuardado;
        public DateTime? FechaContestacion;
        public decimal? ValorAprobado, ValorAprobadoIntereses;
        public static DocumentoApi Error(string mensaje, bool credenciales) { return new DocumentoApi { Mensaje = mensaje, ErrorCredenciales = credenciales }; }
    }
</script>

<asp:Content ID="SeguimientoHead" ContentPlaceHolderID="head" runat="server">
<style>
.st-page{max-width:1500px;margin:0 auto;padding:24px;font-family:'Segoe UI',Arial,sans-serif;color:#18324a}.st-header{display:flex;justify-content:space-between;gap:20px;align-items:flex-start;margin-bottom:20px}.st-kicker{font-size:11px;font-weight:800;letter-spacing:.08em;text-transform:uppercase;color:#2870c7}.st-header h1{margin:4px 0 5px;color:#123d67;font-size:28px}.st-header p{margin:0;color:#60758a;font-size:13px;max-width:780px}.st-btn{display:inline-flex;align-items:center;justify-content:center;min-height:40px;padding:0 15px;border:1px solid #bfd0e1;border-radius:9px;background:#fff;color:#204c79;font-weight:800;font-size:12px;cursor:pointer;text-decoration:none}.st-btn:hover{background:#f2f7fd;color:#123d67}.st-btn-primary{background:#1f67bd;border-color:#1f67bd;color:#fff;box-shadow:0 5px 14px rgba(31,103,189,.18)}.st-btn-primary:hover{background:#19579f;color:#fff}.st-message{margin:0 0 16px;padding:11px 14px;border:1px solid #d7e4f1;background:#f7fbff;border-radius:9px;color:#355a7e;font-size:12px}.st-summary{display:grid;grid-template-columns:repeat(6,minmax(0,1fr));gap:12px;margin-bottom:16px}.metric{background:#fff;border:1px solid #dbe6f1;border-radius:12px;padding:14px;box-shadow:0 3px 12px rgba(18,61,103,.045)}.metric span{display:block;font-size:10px;text-transform:uppercase;letter-spacing:.05em;color:#73879a;font-weight:800}.metric strong{display:block;margin-top:5px;font-size:24px;color:#163e67}.metric.metric-alert strong{color:#a4473b}.st-card{background:#fff;border:1px solid #dbe6f1;border-radius:13px;box-shadow:0 4px 16px rgba(18,61,103,.05);overflow:hidden}.filters{display:grid;grid-template-columns:minmax(240px,2fr) minmax(190px,1fr) auto auto;gap:12px;align-items:end;padding:16px;border-bottom:1px solid #e5edf5;background:#f9fbfe}.field label{display:block;margin-bottom:5px;color:#48647f;font-size:10px;font-weight:800;text-transform:uppercase}.input{width:100%;height:40px;box-sizing:border-box;border:1px solid #bfd1e3;border-radius:8px;background:#fff;padding:0 10px;color:#18324a;font-size:12px}.check-line{height:40px;display:flex;align-items:center;gap:7px;color:#48647f;font-size:12px;font-weight:700}.table-meta{display:flex;justify-content:space-between;align-items:center;padding:12px 16px;color:#6b7f91;font-size:11px}.grid-wrap{overflow-x:auto}.st-grid{width:100%;border-collapse:collapse;min-width:1050px}.st-grid th{padding:10px 9px;background:#edf4fb;color:#355574;text-align:left;font-size:10px;text-transform:uppercase;white-space:nowrap;border-bottom:1px solid #d9e5f0}.st-grid td{padding:10px 9px;border-bottom:1px solid #edf2f7;font-size:12px;vertical-align:middle}.st-grid tr:hover td{background:#f8fbff}.cliente{font-weight:800;color:#244969}.muted{display:block;color:#7b8fa2;font-size:10px;margin-top:2px}.estado{display:inline-block;border-radius:999px;padding:4px 8px;background:#eef3f8;color:#4e657b;font-size:10px;font-weight:800;white-space:nowrap}.estado-NOTIFICADO{background:#fff4d8;color:#8a5b00}.estado-PROVIDENCIA{background:#fff0e6;color:#9a4d1e}.estado-CONTESTACION{background:#f3edff;color:#6840a6}.estado-ACREDITACION,.estado-FINALIZADO{background:#e8f6ee;color:#267047}.fila-error td{background:#fff9f7}.empty{padding:30px;text-align:center;color:#71869a}.detail{margin-top:18px;border:1px solid #cfddeb;border-radius:13px;background:#fff;box-shadow:0 8px 24px rgba(20,58,94,.08);overflow:hidden}.detail-head{display:flex;justify-content:space-between;align-items:center;padding:15px 18px;background:#f4f8fc;border-bottom:1px solid #dce7f2}.detail-head h2{margin:0;color:#173f68;font-size:17px}.detail-body{padding:18px}.detail-grid{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:13px}.ditem{padding:10px;border:1px solid #e0e9f2;border-radius:9px;background:#fbfdff}.ditem span{display:block;color:#75899c;font-size:9px;text-transform:uppercase;font-weight:800}.ditem strong{display:block;margin-top:4px;color:#234663;font-size:12px;word-break:break-word}.wide{grid-column:span 2}.full{grid-column:1/-1}.manual{margin-top:16px;padding-top:16px;border-top:1px solid #e5edf5;display:grid;grid-template-columns:1fr 220px auto;gap:12px;align-items:end}.doc-links{display:flex;gap:8px;flex-wrap:wrap;margin-top:14px}.ok-note{color:#2c7049;font-weight:700}.error-note{color:#a13f34;font-weight:700}.bitacora{margin-top:16px}.bitacora h3{font-size:13px;color:#234b70}.log-grid{width:100%;border-collapse:collapse}.log-grid th,.log-grid td{padding:7px;border-bottom:1px solid #edf2f7;font-size:10px;text-align:left}.no-structure{padding:24px;border:1px solid #efc8a4;background:#fff8f1;border-radius:12px;color:#815426}@media(max-width:1100px){.st-summary{grid-template-columns:repeat(3,1fr)}.detail-grid{grid-template-columns:repeat(2,1fr)}.filters{grid-template-columns:1fr 1fr}.manual{grid-template-columns:1fr 1fr}.manual .st-btn{grid-column:1/-1}}@media(max-width:650px){.st-page{padding:14px}.st-header{display:block}.st-header .st-btn{margin-top:12px}.st-summary{grid-template-columns:repeat(2,1fr)}.filters,.detail-grid,.manual{grid-template-columns:1fr}.wide{grid-column:auto}}
</style>
</asp:Content>

<asp:Content ID="SeguimientoBody" ContentPlaceHolderID="MainContent" runat="server">
<div class="st-page">
    <div class="st-header">
        <div><span class="st-kicker">Análisis · Gestión de trámites</span><h1>Seguimiento de trámites</h1><p>Control de trámites reales ingresados al SRI. La revisión de estado no usa credenciales; CLIENTEPASSWORD se consulta únicamente cuando el estado devuelto es NOTIFICADO.</p></div>
        <asp:Button ID="btnRevisar" runat="server" Text="Revisar trámites ahora" CssClass="st-btn st-btn-primary" OnClick="btnRevisar_Click" />
    </div>

    <asp:Label ID="lblMensaje" runat="server" CssClass="st-message" />
    <asp:Panel ID="pnlSinEstructura" runat="server" Visible="false" CssClass="no-structure">La base necesita la migración de Seguimiento de Trámites.</asp:Panel>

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
            <div class="table-meta"><span><asp:Label ID="lblResultados" runat="server" /></span><span>Los errores individuales quedan registrados y no detienen el recorrido.</span></div>
            <div class="grid-wrap">
                <asp:GridView ID="gvTramites" runat="server" AutoGenerateColumns="false" CssClass="st-grid" AllowPaging="true" PageSize="20" OnPageIndexChanging="gvTramites_PageIndexChanging" OnRowCommand="gvTramites_RowCommand" EmptyDataText="No hay trámites que coincidan con los filtros.">
                    <Columns>
                        <asp:TemplateField HeaderText="Proceso"><ItemTemplate><strong><%# Eval("nroProceso") %></strong><span class="muted"><%# Eval("fechaIngreso", "{0:dd/MM/yyyy}") %></span></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Cliente"><ItemTemplate><span class="cliente"><%# Server.HtmlEncode(Convert.ToString(Eval("nombreRazonSocial"))) %></span><span class="muted"><%# Server.HtmlEncode(Convert.ToString(Eval("tipoTramite"))) %></span></ItemTemplate></asp:TemplateField>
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
