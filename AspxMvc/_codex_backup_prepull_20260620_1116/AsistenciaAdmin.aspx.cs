using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Text;
using System.IO;
using System.Web;
using AspxMvc.Clases;
using SpreadsheetLight;
using DocumentFormat.OpenXml.Spreadsheet;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

namespace AspxMvc.rrhh
{
    public partial class AsistenciaAdmin : System.Web.UI.Page
    {
        private bool omitirRenderPagina;
        private DataTable usuariosAdministrativos;
        private sealed class DirectorioPersona
        {
            public string Area { get; set; }
            public string Alias { get; set; }
            public string UsernameObjetivo { get; set; }
            public string NombreObjetivo { get; set; }
            public string NombreMostrar { get; set; }
            public int UsuarioId { get; set; }
            public string NombreCompleto { get; set; }
        }

        // Propiedades públicas para enlazar en la interfaz (Estadísticas Hoy)
        public int IndTrabajando { get; set; }
        public int IndAlmuerzo { get; set; }
        public int IndPermiso { get; set; }
        public int IndVisita { get; set; }
        public int IndAusente { get; set; }
        public int TotalPersonalActivo { get; set; }
        public int TotalSolicitudesPendientes { get; set; }
        public int TotalVacacionesMes { get; set; }
        public int TotalVestimentaMes { get; set; }
        public int TotalMultasMes { get; set; }
        public decimal ValorMultasMes { get; set; }
        public int TotalPersonalConHorario { get; set; }
        public int TotalMarcacionesMes { get; set; }
        public string NombrePeriodoReporte { get; set; }
        public string ChartAreasLabelsJson { get; set; }
        public string ChartAreasDataJson { get; set; }
        public string ChartResumenLabelsJson { get; set; }
        public string ChartResumenDataJson { get; set; }
        protected void Page_Load(object sender, EventArgs e)
        {
            string modulo = Convert.ToString(Session["modulo"] ?? string.Empty).Trim().ToUpperInvariant();
            bool autorizado = modulo == "ADMINISRTADOR" || modulo == "ADMINISTRATIVO";

            if (Session["userId"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!autorizado)
            {
                Response.Redirect("~/Comercial/Index", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (Session["UsuarioID"] == null)
                Session["UsuarioID"] = Session["userId"];

            if (Session["UsuarioNombre"] == null)
                Session["UsuarioNombre"] = Session["userName"] ?? "Administrador";

            if (!string.IsNullOrWhiteSpace(Request.QueryString["auditExport"]))
            {
                omitirRenderPagina = true;
                ExportarAuditoriaDesdeQuery();
                return;
            }

            if (!string.IsNullOrWhiteSpace(Request.QueryString["reportExport"]))
            {
                omitirRenderPagina = true;
                ExportarReporteDesdeQuery();
                return;
            }

            if (!IsPostBack)
            {
                DateTime hoy = Asistencia_DataAccess.ObtenerHoyEcuador();
                txtFechaReporte.Text = hoy.ToString("yyyy-MM-dd");
                ddlAnio.SelectedValue = hoy.Year.ToString();
                ddlMes.SelectedValue = hoy.Month.ToString();
                ddlReporteGeneralAnio.SelectedValue = hoy.Year.ToString();
                ddlReporteGeneralMes.SelectedValue = hoy.Month.ToString();
                txtFechaMulta.Text = hoy.ToString("yyyy-MM-dd");
                hfActiveTab.Value = "tab-personal";
                hfHorariosTab.Value = "horarios-diario";
                CargarDatosDashboard();
            }
        }
        protected override void Render(HtmlTextWriter writer)
        {
            if (omitirRenderPagina)
                return;

            base.Render(writer);
        }
        protected override void OnPreRender(EventArgs e)
        {
            if (!omitirRenderPagina)
            {
                CargarResumenAdministrativoGeneral();
                if (usuariosAdministrativos == null)
                    CargarUsuariosDropDown();
                ConstruirMenusModulos();
            }
            base.OnPreRender(e);
        }
        private bool TryParseHtmlDate(string valor, out DateTime fecha)
        {
            return DateTime.TryParseExact(valor, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha)
                || DateTime.TryParse(valor, new CultureInfo("es-EC"), DateTimeStyles.None, out fecha)
                || DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha);
        }
        protected string FormatearHora(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return "--";

            if (valor is TimeSpan timeSpan)
                return timeSpan.ToString(@"hh\:mm");

            if (valor is DateTime fechaHora)
                return fechaHora.ToString("HH:mm");

            string texto = Convert.ToString(valor);
            if (string.IsNullOrWhiteSpace(texto))
                return "--";

            if (TimeSpan.TryParse(texto, out TimeSpan ts))
                return ts.ToString(@"hh\:mm");

            if (DateTime.TryParse(texto, out DateTime dt))
                return dt.ToString("HH:mm");

            return texto;
        }
        protected string FormatearHoraInput(object valor)
        {
            string hora = FormatearHora(valor);
            return hora == "--" ? string.Empty : hora;
        }
        protected string FormatearHorasReporte(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return "--";

            double numero;
            if (double.TryParse(Convert.ToString(valor, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out numero) ||
                double.TryParse(Convert.ToString(valor), NumberStyles.Any, new CultureInfo("es-EC"), out numero))
            {
                return Math.Round(numero, 1).ToString("0.0", CultureInfo.InvariantCulture) + " hrs";
            }

            return "--";
        }
        protected string FormatearMinutosReporte(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return "--";

            int numero;
            if (int.TryParse(Convert.ToString(valor), out numero))
                return numero + " min";

            double decimalNumero;
            if (double.TryParse(Convert.ToString(valor), NumberStyles.Any, CultureInfo.InvariantCulture, out decimalNumero) ||
                double.TryParse(Convert.ToString(valor), NumberStyles.Any, new CultureInfo("es-EC"), out decimalNumero))
            {
                return Convert.ToInt32(Math.Round(decimalNumero, 0)) + " min";
            }

            return "--";
        }
        protected string ObtenerEstiloMinutosReporte(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return string.Empty;

            int numero;
            if (int.TryParse(Convert.ToString(valor), out numero) && numero > 0)
                return "color:#dc2626;";

            double decimalNumero;
            if ((double.TryParse(Convert.ToString(valor), NumberStyles.Any, CultureInfo.InvariantCulture, out decimalNumero) ||
                double.TryParse(Convert.ToString(valor), NumberStyles.Any, new CultureInfo("es-EC"), out decimalNumero)) && decimalNumero > 0)
            {
                return "color:#dc2626;";
            }

            return string.Empty;
        }
        private void CargarDatosDashboard()
        {
            CargarSolicitudesPendientes();
            CargarIndicadoresHoy();
            CargarUsuariosDropDown();
            CargarResumenAdministrativoGeneral();
            ConstruirMenusModulos();
            CargarResumenPersonal();
            CargarHistorialAuditoria();
            CargarReporteActual();
            CargarDiasFinSemanaGlobal();
            CargarConfiguracionUsuarioSeleccionado();
            CargarHorariosUsuarioSeleccionado();
            CargarVacacionesSeleccionadas();
            CargarVestimentaSeleccionada();
            CargarMultasSeleccionadas();
            CargarFichaSeleccionada();
            CargarReportesGenerales();
        }
        private void CargarSolicitudesPendientes()
        {
            try
            {
                DataTable dt = Asistencia_DataAccess.ObtenerSolicitudesPendientes();
                gridSolicitudes.DataSource = dt;
                gridSolicitudes.DataBind();
                lblSolicitudesCount.Text = dt.Rows.Count.ToString();
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al cargar solicitudes: " + ex.Message);
            }
        }
        private void CargarIndicadoresHoy()
        {
            try
            {
                var ind = Asistencia_DataAccess.ObtenerIndicadoresPersonal();
                IndTrabajando = ind.ContainsKey("Trabajando") ? ind["Trabajando"] : 0;
                IndAlmuerzo = ind.ContainsKey("Almuerzo") ? ind["Almuerzo"] : 0;
                IndPermiso = ind.ContainsKey("Permiso") ? ind["Permiso"] : 0;
                IndVisita = ind.ContainsKey("VisitaClientes") ? ind["VisitaClientes"] : 0;

                IndAusente = ind.ContainsKey("Ausente") ? ind["Ausente"] : 0;
            }
            catch (Exception)
            {
                IndTrabajando = 0;
                IndAlmuerzo = 0;
                IndPermiso = 0;
                IndVisita = 0;
                IndAusente = 0;
            }
        }
        private void CargarReporteActual()
        {
            if (ddlTipoReporte.SelectedValue == "Diario")
            {
                CargarReporteDiario();
            }
            else
            {
                CargarReporteMensual();
            }
        }
        private void CargarReporteDiario()
        {
            try
            {
                DateTime fecha = Asistencia_DataAccess.ObtenerHoyEcuador();
                if (!string.IsNullOrEmpty(txtFechaReporte.Text) && TryParseHtmlDate(txtFechaReporte.Text, out DateTime fechaIngresada))
                {
                    fecha = fechaIngresada;
                }
                DataTable dt = Asistencia_DataAccess.ObtenerReporteDiario(fecha);
                gridReporteDiario.DataSource = dt;
                gridReporteDiario.DataBind();
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al cargar reporte diario: " + ex.Message);
            }
        }
        private void CargarReporteMensual()
        {
            try
            {
                int anio = Convert.ToInt32(ddlAnio.SelectedValue);
                int mes = Convert.ToInt32(ddlMes.SelectedValue);
                DataTable dt = Asistencia_DataAccess.ObtenerReporteMensual(anio, mes);
                gridReporteMensual.DataSource = dt;
                gridReporteMensual.DataBind();
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al cargar reporte mensual: " + ex.Message);
            }
        }
        private void CargarHistorialAuditoria()
        {
            try
            {
                gridAuditoria.DataSource = ObtenerAuditoriaData(ObtenerUsuarioAuditoriaSeleccionado(), ObtenerFechaFiltro(txtAuditoriaDesde.Text), ObtenerFechaFiltro(txtAuditoriaHasta.Text), true);
                gridAuditoria.DataBind();
            }
            catch (Exception)
            {
            }
        }

        private string ObtenerConnectionString()
        {
            return ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"]?.ConnectionString
                ?? ConfigurationManager.ConnectionStrings["DefaultConnection"]?.ConnectionString;
        }

        private int? ObtenerUsuarioAuditoriaSeleccionado()
        {
            int usuarioId;
            return int.TryParse(ddlAuditoriaUsuario.SelectedValue, out usuarioId) && usuarioId > 0
                ? (int?)usuarioId
                : null;
        }

        private DateTime? ObtenerFechaFiltro(string valor)
        {
            DateTime fecha;
            return TryParseHtmlDate(valor, out fecha) ? fecha.Date : (DateTime?)null;
        }

        private void NormalizarRangoAuditoria(ref DateTime? desde, ref DateTime? hasta, bool usarMesActualSiVacio)
        {
            if (!desde.HasValue && !hasta.HasValue && usarMesActualSiVacio)
            {
                DateTime hoy = Asistencia_DataAccess.ObtenerHoyEcuador();
                desde = new DateTime(hoy.Year, hoy.Month, 1);
                hasta = hoy;
                return;
            }

            if (desde.HasValue && !hasta.HasValue)
                hasta = desde.Value;

            if (!desde.HasValue && hasta.HasValue)
                desde = hasta.Value;

            if (desde.HasValue && hasta.HasValue && desde.Value > hasta.Value)
            {
                DateTime temporal = desde.Value;
                desde = hasta.Value;
                hasta = temporal;
            }
        }

        private DataTable ObtenerAuditoriaData(int? usuarioId, DateTime? desde, DateTime? hasta, bool usarMesActualSiVacio)
        {
            NormalizarRangoAuditoria(ref desde, ref hasta, usarMesActualSiVacio);

            string connString = ObtenerConnectionString();
            DataTable dt = new DataTable();
            if (string.IsNullOrEmpty(connString))
                return dt;

            StringBuilder query = new StringBuilder(@"
                SELECT
                    A.FechaHora,
                    ISNULL(NULLIF(LTRIM(RTRIM(ISNULL(U.Apellidos, '') + ' ' + ISNULL(U.Nombres, ''))), ''), U.usu_nombre) AS NombreUsuario,
                    A.AccionRealizada,
                    A.Motivo,
                    ISNULL(NULLIF(LTRIM(RTRIM(ISNULL(AP.Apellidos, '') + ' ' + ISNULL(AP.Nombres, ''))), ''), AP.usu_nombre) AS NombreAprobador
                FROM Asistencia_Auditoria A
                LEFT JOIN Usuario U ON U.usu_secuencial = A.UsuarioId
                LEFT JOIN Usuario AP ON AP.usu_secuencial = A.AprobadorId
                WHERE 1 = 1");

            using (SqlConnection conn = new SqlConnection(connString))
            using (SqlCommand cmd = new SqlCommand())
            {
                cmd.Connection = conn;

                if (usuarioId.HasValue)
                {
                    query.Append(" AND A.UsuarioId = @UsuarioId");
                    cmd.Parameters.AddWithValue("@UsuarioId", usuarioId.Value);
                }

                if (desde.HasValue)
                {
                    query.Append(" AND CAST(A.FechaHora AS date) >= @Desde");
                    cmd.Parameters.AddWithValue("@Desde", desde.Value.Date);
                }

                if (hasta.HasValue)
                {
                    query.Append(" AND CAST(A.FechaHora AS date) <= @Hasta");
                    cmd.Parameters.AddWithValue("@Hasta", hasta.Value.Date);
                }

                query.Append(" ORDER BY A.FechaHora DESC");
                cmd.CommandText = query.ToString();

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }

            return dt;
        }
        protected void ddlTipoReporte_SelectedIndexChanged(object sender, EventArgs e)
        {
            bool esDiario = ddlTipoReporte.SelectedValue == "Diario";
            phFiltroDiario.Visible = esDiario;
            phGridDiario.Visible = esDiario;
            phFiltroMensual.Visible = !esDiario;
            phGridMensual.Visible = !esDiario;
            CargarReporteActual();
        }
        protected void btnFiltrar_Click(object sender, EventArgs e)
        {
            CargarReporteActual();
        }
        protected void btnFiltrarAuditoria_Click(object sender, EventArgs e)
        {
            gridAuditoria.PageIndex = 0;
            CargarHistorialAuditoria();
        }
        protected void btnLimpiarAuditoria_Click(object sender, EventArgs e)
        {
            ddlAuditoriaUsuario.SelectedIndex = 0;
            txtAuditoriaDesde.Text = string.Empty;
            txtAuditoriaHasta.Text = string.Empty;
            gridAuditoria.PageIndex = 0;
            CargarHistorialAuditoria();
        }
        protected void gridAuditoria_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gridAuditoria.PageIndex = e.NewPageIndex;
            CargarHistorialAuditoria();
        }
        protected void btnPostAprobar_Click(object sender, EventArgs e)
        {
            try
            {
                int novedadId = Convert.ToInt32(hfSelectedNovedadId.Value);
                int minutosAprobados = Convert.ToInt32(hfAprobacionMinutos.Value);
                string comentario = hfAprobacionComentario.Value;
                int aprobadorId = Convert.ToInt32(Session["UsuarioID"]);
                bool ok = Asistencia_DataAccess.ProcesarSolicitud(novedadId, "APROBADO", aprobadorId, minutosAprobados, comentario);
                if (ok)
                {
                    MostrarMensajeAlert("La solicitud ha sido APROBADA y registrada en auditoría.");
                    CargarDatosDashboard();
                }
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al procesar aprobación: " + ex.Message);
            }
        }
        protected void btnPostRechazar_Click(object sender, EventArgs e)
        {
            try
            {
                int novedadId = Convert.ToInt32(hfSelectedNovedadId.Value);
                string motivo = hfRechazoMotivo.Value;
                int aprobadorId = Convert.ToInt32(Session["UsuarioID"]);
                bool ok = Asistencia_DataAccess.ProcesarSolicitud(novedadId, "RECHAZADO", aprobadorId, 0, motivo);
                if (ok)
                {
                    MostrarMensajeAlert("La solicitud ha sido RECHAZADA.");
                    CargarDatosDashboard();
                }
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al procesar rechazo: " + ex.Message);
            }
        }
        protected void gridSolicitudes_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            // Las acciones se manejan a través de diálogos modales JS en el cliente, 
            // los cuales llenan los HiddenFields y disparan los botones btnPostAprobar o btnPostRechazar.
        }
        protected void btnExportar_Click(object sender, EventArgs e)
        {
            try
            {
                omitirRenderPagina = true;
                DataTable dt = null;
                string filename = "";
                DateTime? fechaReporte = null;
                int? anioReporte = null;
                int? mesReporte = null;
                if (ddlTipoReporte.SelectedValue == "Diario")
                {
                    DateTime fecha = Asistencia_DataAccess.ObtenerHoyEcuador();
                    if (!string.IsNullOrEmpty(txtFechaReporte.Text) && TryParseHtmlDate(txtFechaReporte.Text, out DateTime fechaIngresada))
                    {
                        fecha = fechaIngresada;
                    }
                    dt = Asistencia_DataAccess.ObtenerReporteDiario(fecha);
                    fechaReporte = fecha;
                    filename = "Reporte_Diario_Asistencia_" + fecha.ToString("yyyyMMdd") + ".xlsx";
                }
                else
                {
                    int anio = Convert.ToInt32(ddlAnio.SelectedValue);
                    int mes = Convert.ToInt32(ddlMes.SelectedValue);
                    dt = Asistencia_DataAccess.ObtenerReporteMensual(anio, mes);
                    anioReporte = anio;
                    mesReporte = mes;
                    filename = "Reporte_Mensual_Asistencia_" + anio + "_" + mes.ToString("00") + ".xlsx";
                }
                if (dt == null || dt.Rows.Count == 0)
                {
                    omitirRenderPagina = false;
                    MostrarMensajeAlert("No hay datos disponibles para exportar.");
                    return;
                }
                ExportarReporteAsistenciaExcel(dt, filename, ddlTipoReporte.SelectedValue == "Diario", fechaReporte, anioReporte, mesReporte);
            }
            catch (Exception ex)
            {
                omitirRenderPagina = false;
                MostrarMensajeAlert("Error al exportar archivo: " + ex.Message);
            }
        }
        private void ExportarReporteDesdeQuery()
        {
            string formato = Convert.ToString(Request.QueryString["reportExport"] ?? string.Empty).Trim().ToLowerInvariant();
            if (formato != "excel")
                return;

            DataTable dt;
            string filename;
            DateTime? fechaReporte = null;
            int? anioReporte = null;
            int? mesReporte = null;
            string tipo = Convert.ToString(Request.QueryString["reportType"] ?? "Diario").Trim();

            if (string.Equals(tipo, "Mensual", StringComparison.OrdinalIgnoreCase))
            {
                int anio;
                int mes;
                if (!int.TryParse(Convert.ToString(Request.QueryString["reportAnio"]), out anio))
                    anio = Asistencia_DataAccess.ObtenerHoyEcuador().Year;
                if (!int.TryParse(Convert.ToString(Request.QueryString["reportMes"]), out mes))
                    mes = Asistencia_DataAccess.ObtenerHoyEcuador().Month;

                dt = Asistencia_DataAccess.ObtenerReporteMensual(anio, mes);
                anioReporte = anio;
                mesReporte = mes;
                filename = "Reporte_Mensual_Asistencia_" + anio + "_" + mes.ToString("00") + ".xlsx";
                ExportarReporteAsistenciaExcel(dt, filename, false, fechaReporte, anioReporte, mesReporte);
                return;
            }

            DateTime fecha = Asistencia_DataAccess.ObtenerHoyEcuador();
            DateTime fechaIngresada;
            if (TryParseHtmlDate(Convert.ToString(Request.QueryString["reportFecha"]), out fechaIngresada))
                fecha = fechaIngresada;

            dt = Asistencia_DataAccess.ObtenerReporteDiario(fecha);
            fechaReporte = fecha;
            filename = "Reporte_Diario_Asistencia_" + fecha.ToString("yyyyMMdd") + ".xlsx";
            ExportarReporteAsistenciaExcel(dt, filename, true, fechaReporte, anioReporte, mesReporte);
        }
        private void ExportarAuditoriaDesdeQuery()
        {
            string formato = Convert.ToString(Request.QueryString["auditExport"] ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(formato))
                return;

            int usuarioId;
            int? usuarioFiltro = int.TryParse(Request.QueryString["auditUsuarioId"], out usuarioId) && usuarioId > 0
                ? (int?)usuarioId
                : null;
            DateTime? desde = ObtenerFechaFiltro(Request.QueryString["auditDesde"]);
            DateTime? hasta = ObtenerFechaFiltro(Request.QueryString["auditHasta"]);
            DataTable dt = ObtenerAuditoriaData(usuarioFiltro, desde, hasta, true);

            if (formato == "excel")
            {
                ExportarAuditoriaExcel(dt);
            }
            else if (formato == "pdf")
            {
                ExportarAuditoriaPdfHtml(dt);
            }
        }
        private void ExportarAuditoriaExcel(DataTable dt)
        {
            using (SLDocument documento = new SLDocument())
            {
                documento.RenameWorksheet(SLDocument.DefaultFirstSheetName, "Auditoria");
                documento.SetCellValue("A1", "Auditoría de asistencia");
                documento.SetCellValue("A2", "Reporte de auditoría y trazabilidad de cambios del módulo de asistencia.");
                documento.SetCellValue("A3", "Registros: " + dt.Rows.Count);
                documento.MergeWorksheetCells("A1", "E1");
                documento.MergeWorksheetCells("A2", "E2");
                documento.MergeWorksheetCells("A3", "E3");

                SLStyle estiloTitulo = CrearEstiloTituloExcel(documento, "#0E6687", 16);
                SLStyle estiloSubtitulo = CrearEstiloTextoSuaveExcel(documento);
                SLStyle estiloContador = CrearEstiloEtiquetaResaltadaExcel(documento);
                SLStyle estiloBloque = CrearEstiloBloqueExcel(documento);
                SLStyle estiloEtiqueta = CrearEstiloEtiquetaExcel(documento);
                SLStyle estiloValor = CrearEstiloValorExcel(documento, false);
                SLStyle estiloValorDetalle = CrearEstiloValorExcel(documento, true);

                documento.SetCellStyle("A1", "E1", estiloTitulo);
                documento.SetCellStyle("A2", "E2", estiloSubtitulo);
                documento.SetCellStyle("A3", "E3", estiloContador);
                documento.SetColumnWidth(1, 1, 18);
                documento.SetColumnWidth(2, 2, 28);
                documento.SetColumnWidth(3, 3, 18);
                documento.SetColumnWidth(4, 4, 28);
                documento.SetColumnWidth(5, 5, 24);

                int fila = 5;
                if (dt.Rows.Count == 0)
                {
                    documento.SetCellValue(fila, 1, "No se encontraron registros para los filtros seleccionados.");
                    documento.MergeWorksheetCells(fila, 1, fila, 5);
                    documento.SetCellStyle(fila, 1, fila, 5, estiloValorDetalle);
                }

                int indice = 1;
                foreach (DataRow row in dt.Rows)
                {
                    documento.SetCellValue(fila, 1, "Registro " + indice);
                    documento.MergeWorksheetCells(fila, 1, fila, 5);
                    documento.SetCellStyle(fila, 1, fila, 5, estiloBloque);
                    fila++;

                    documento.SetCellValue(fila, 1, "Fecha y hora");
                    documento.SetCellValue(fila, 2, Convert.ToDateTime(row["FechaHora"]).ToString("dd/MM/yyyy HH:mm:ss"));
                    documento.SetCellValue(fila, 4, "Colaborador");
                    documento.SetCellValue(fila, 5, Convert.ToString(row["NombreUsuario"]));
                    documento.SetCellStyle(fila, 1, fila, 1, estiloEtiqueta);
                    documento.SetCellStyle(fila, 2, fila, 2, estiloValor);
                    documento.SetCellStyle(fila, 4, fila, 4, estiloEtiqueta);
                    documento.SetCellStyle(fila, 5, fila, 5, estiloValor);
                    fila++;

                    documento.SetCellValue(fila, 1, "Acción auditada");
                    documento.SetCellValue(fila, 2, Convert.ToString(row["AccionRealizada"]));
                    documento.MergeWorksheetCells(fila, 2, fila, 3);
                    documento.SetCellValue(fila, 4, "Administrador / aprobador");
                    documento.SetCellValue(fila, 5, Convert.ToString(row["NombreAprobador"]));
                    documento.SetCellStyle(fila, 1, fila, 1, estiloEtiqueta);
                    documento.SetCellStyle(fila, 2, fila, 3, estiloValor);
                    documento.SetCellStyle(fila, 4, fila, 4, estiloEtiqueta);
                    documento.SetCellStyle(fila, 5, fila, 5, estiloValor);
                    fila++;

                    documento.SetCellValue(fila, 1, "Detalle / justificación");
                    documento.MergeWorksheetCells(fila, 1, fila, 5);
                    documento.SetCellStyle(fila, 1, fila, 5, estiloEtiqueta);
                    fila++;

                    documento.SetCellValue(fila, 1, Convert.ToString(row["Motivo"]));
                    documento.MergeWorksheetCells(fila, 1, fila, 5);
                    documento.SetCellStyle(fila, 1, fila, 5, estiloValorDetalle);
                    fila += 2;
                    indice++;
                }

                DescargarExcel(documento, "Auditoria_Asistencia.xlsx");
            }
        }
        private void ExportarReporteAsistenciaExcel(DataTable dt, string nombreArchivo, bool esDiario, DateTime? fecha, int? anio, int? mes)
        {
            using (SLDocument documento = new SLDocument())
            {
                documento.RenameWorksheet(SLDocument.DefaultFirstSheetName, "Reporte");

                string periodo = esDiario && fecha.HasValue
                    ? "Fecha: " + fecha.Value.ToString("dd/MM/yyyy")
                    : "Periodo: " + ObtenerNombreMes(mes.GetValueOrDefault()) + " " + anio.GetValueOrDefault();

                documento.SetCellValue("A1", esDiario ? "Reporte diario de asistencia" : "Reporte mensual de asistencia");
                documento.SetCellValue("A2", periodo);
                documento.SetCellValue("A3", "Generado: " + Asistencia_DataAccess.ObtenerHoyEcuador().ToString("dd/MM/yyyy"));

                int totalColumnas = esDiario ? 13 : 10;
                documento.MergeWorksheetCells(1, 1, 1, totalColumnas);
                documento.MergeWorksheetCells(2, 1, 2, totalColumnas);
                documento.MergeWorksheetCells(3, 1, 3, totalColumnas);
                documento.SetCellStyle("A1", ObtenerColumnaExcel(totalColumnas) + "1", CrearEstiloTituloExcel(documento, "#0E6687", 16));
                documento.SetCellStyle("A2", ObtenerColumnaExcel(totalColumnas) + "2", CrearEstiloTextoSuaveExcel(documento));
                documento.SetCellStyle("A3", ObtenerColumnaExcel(totalColumnas) + "3", CrearEstiloEtiquetaResaltadaExcel(documento));

                string[] columnas = esDiario
                    ? new[] { "NombreUsuario", "Fecha", "HoraEntrada", "HoraSalidaAlmuerzo", "HoraEntradaAlmuerzo", "HoraSalida", "MinutosAlmuerzo", "MinutosTrabajados", "MinutosConcedidos", "MinutosUtilizados", "MinutosDiferencia", "AusenciasLaborales", "AusenciasAutomaticas" }
                    : new[] { "NombreUsuario", "DiasLaborados", "HorasTrabajadas", "NumeroPermisos", "HorasAutorizadas", "AusenciasLaborales", "AusenciasDetectadas", "MinutosConcedidos", "MinutosUtilizados", "DiferenciaAcumulada" };
                string[] encabezados = esDiario
                    ? new[] { "Colaborador", "Fecha", "Ingreso", "Sal. almuerzo", "Reg. almuerzo", "Salida", "Almuerzo", "Total laborado", "Min. concedidos", "Min. utilizados", "Diferencia", "Aus. laborales", "Aus. automáticas" }
                    : new[] { "Colaborador", "Días laborados", "Horas trabajadas", "Permisos aprobados", "Horas autorizadas", "Aus. laborales", "Aus. detectadas", "Min. concedidos", "Min. utilizados", "Diferencia acumulada" };
                double[] anchos = esDiario
                    ? new[] { 28d, 14d, 12d, 15d, 15d, 12d, 12d, 14d, 14d, 14d, 12d, 12d, 14d }
                    : new[] { 28d, 14d, 15d, 16d, 16d, 14d, 15d, 14d, 14d, 16d };

                SLStyle estiloHeader = CrearEstiloHeaderTablaExcel(documento);
                SLStyle estiloDato = CrearEstiloTablaDatoExcel(documento, false);
                SLStyle estiloDatoCentro = CrearEstiloTablaDatoExcel(documento, true);

                int filaEncabezado = 5;
                for (int i = 0; i < encabezados.Length; i++)
                {
                    documento.SetCellValue(filaEncabezado, i + 1, encabezados[i]);
                    documento.SetCellStyle(filaEncabezado, i + 1, estiloHeader);
                    documento.SetColumnWidth(i + 1, anchos[i]);
                }

                int fila = filaEncabezado + 1;
                foreach (DataRow row in dt.Rows)
                {
                    for (int i = 0; i < columnas.Length; i++)
                    {
                        string texto = ObtenerTextoReporteExcel(columnas[i], row[columnas[i]]);
                        documento.SetCellValue(fila, i + 1, texto);
                        bool centrar = i > 0;
                        documento.SetCellStyle(fila, i + 1, centrar ? estiloDatoCentro : estiloDato);
                    }
                    fila++;
                }

                documento.FreezePanes(6, 1);
                DescargarExcel(documento, nombreArchivo);
            }
        }
        private string ObtenerTextoReporteExcel(string columna, object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return "--";

            switch (columna)
            {
                case "Fecha":
                    return Convert.ToDateTime(valor).ToString("dd/MM/yyyy");
                case "HoraEntrada":
                case "HoraSalidaAlmuerzo":
                case "HoraEntradaAlmuerzo":
                case "HoraSalida":
                    return FormatearHora(valor);
                case "MinutosAlmuerzo":
                case "MinutosConcedidos":
                case "MinutosUtilizados":
                case "MinutosDiferencia":
                case "DiferenciaAcumulada":
                    return FormatearMinutosReporte(valor);
                case "MinutosTrabajados":
                    return FormatearHorasDesdeMinutos(valor);
                case "HorasTrabajadas":
                case "HorasAutorizadas":
                    return FormatearHorasReporte(valor);
                default:
                    return Convert.ToString(valor);
            }
        }
        private string FormatearHorasDesdeMinutos(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return "--";

            double minutos;
            if (double.TryParse(Convert.ToString(valor), NumberStyles.Any, CultureInfo.InvariantCulture, out minutos) ||
                double.TryParse(Convert.ToString(valor), NumberStyles.Any, new CultureInfo("es-EC"), out minutos))
            {
                return Math.Round(minutos / 60.0, 1).ToString("0.0", CultureInfo.InvariantCulture) + " hrs";
            }

            return "--";
        }
        private void DescargarExcel(SLDocument documento, string nombreArchivo)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                documento.SaveAs(stream);
                byte[] contenido = stream.ToArray();
                omitirRenderPagina = true;
                Response.Clear();
                Response.ClearHeaders();
                Response.ClearContent();
                Response.Buffer = true;
                Response.Charset = string.Empty;
                Response.ContentEncoding = Encoding.UTF8;
                Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                Response.AddHeader("content-disposition", "attachment; filename=\"" + nombreArchivo + "\"");
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.Cache.SetNoStore();
                Response.BinaryWrite(contenido);
                Response.Flush();
                Context.ApplicationInstance.CompleteRequest();
            }
        }
        private SLStyle CrearEstiloTituloExcel(SLDocument documento, string colorHex, int fontSize)
        {
            SLStyle estilo = documento.CreateStyle();
            estilo.Font.Bold = true;
            estilo.Font.FontSize = fontSize;
            estilo.Font.FontColor = System.Drawing.ColorTranslator.FromHtml(colorHex);
            estilo.Alignment.Horizontal = HorizontalAlignmentValues.Left;
            return estilo;
        }
        private SLStyle CrearEstiloTextoSuaveExcel(SLDocument documento)
        {
            SLStyle estilo = documento.CreateStyle();
            estilo.Font.FontSize = 11;
            estilo.Font.FontColor = System.Drawing.ColorTranslator.FromHtml("#475569");
            return estilo;
        }
        private SLStyle CrearEstiloEtiquetaResaltadaExcel(SLDocument documento)
        {
            SLStyle estilo = documento.CreateStyle();
            estilo.Font.Bold = true;
            estilo.Font.FontSize = 10;
            estilo.Font.FontColor = System.Drawing.ColorTranslator.FromHtml("#0E6687");
            return estilo;
        }
        private SLStyle CrearEstiloBloqueExcel(SLDocument documento)
        {
            SLStyle estilo = documento.CreateStyle();
            estilo.Font.Bold = true;
            estilo.Font.FontColor = System.Drawing.ColorTranslator.FromHtml("#FFFFFF");
            estilo.Fill.SetPattern(PatternValues.Solid, System.Drawing.ColorTranslator.FromHtml("#0E6687"), System.Drawing.ColorTranslator.FromHtml("#0E6687"));
            estilo.Alignment.Horizontal = HorizontalAlignmentValues.Left;
            return estilo;
        }
        private SLStyle CrearEstiloEtiquetaExcel(SLDocument documento)
        {
            SLStyle estilo = documento.CreateStyle();
            estilo.Font.Bold = true;
            estilo.Font.FontSize = 10;
            estilo.Font.FontColor = System.Drawing.ColorTranslator.FromHtml("#64748B");
            estilo.Border.BottomBorder.BorderStyle = BorderStyleValues.Thin;
            estilo.Border.BottomBorder.Color = System.Drawing.ColorTranslator.FromHtml("#D7E3ED");
            return estilo;
        }
        private SLStyle CrearEstiloValorExcel(SLDocument documento, bool wrap)
        {
            SLStyle estilo = documento.CreateStyle();
            estilo.Font.FontSize = 11;
            estilo.Font.FontColor = System.Drawing.ColorTranslator.FromHtml("#0F172A");
            estilo.Alignment.WrapText = wrap;
            estilo.Alignment.Vertical = VerticalAlignmentValues.Top;
            estilo.Border.BottomBorder.BorderStyle = BorderStyleValues.Thin;
            estilo.Border.BottomBorder.Color = System.Drawing.ColorTranslator.FromHtml("#E2E8F0");
            return estilo;
        }
        private SLStyle CrearEstiloHeaderTablaExcel(SLDocument documento)
        {
            SLStyle estilo = documento.CreateStyle();
            estilo.Font.Bold = true;
            estilo.Font.FontColor = System.Drawing.ColorTranslator.FromHtml("#FFFFFF");
            estilo.Fill.SetPattern(PatternValues.Solid, System.Drawing.ColorTranslator.FromHtml("#0E6687"), System.Drawing.ColorTranslator.FromHtml("#0E6687"));
            estilo.Alignment.Horizontal = HorizontalAlignmentValues.Center;
            estilo.Alignment.Vertical = VerticalAlignmentValues.Center;
            estilo.Alignment.WrapText = true;
            return estilo;
        }
        private SLStyle CrearEstiloTablaDatoExcel(SLDocument documento, bool center)
        {
            SLStyle estilo = documento.CreateStyle();
            estilo.Font.FontSize = 10;
            estilo.Alignment.WrapText = true;
            estilo.Alignment.Vertical = VerticalAlignmentValues.Center;
            estilo.Alignment.Horizontal = center ? HorizontalAlignmentValues.Center : HorizontalAlignmentValues.Left;
            estilo.Border.BottomBorder.BorderStyle = BorderStyleValues.Thin;
            estilo.Border.BottomBorder.Color = System.Drawing.ColorTranslator.FromHtml("#E2E8F0");
            return estilo;
        }
        private string ObtenerColumnaExcel(int indice)
        {
            string resultado = string.Empty;
            while (indice > 0)
            {
                indice--;
                resultado = Convert.ToChar('A' + (indice % 26)) + resultado;
                indice /= 26;
            }
            return resultado;
        }
        private string ObtenerNombreMes(int mes)
        {
            if (mes < 1 || mes > 12)
                return string.Empty;

            return CultureInfo.GetCultureInfo("es-EC").DateTimeFormat.GetMonthName(mes);
        }
        private void ExportarAuditoriaPdfHtml(DataTable dt)
        {
            StringBuilder html = new StringBuilder();
            html.Append("<!DOCTYPE html><html><head><meta charset='utf-8'><title>Auditoría</title><style>");
            html.Append("@page{size:A4 portrait;margin:14mm 12mm;}body{font-family:Arial,sans-serif;margin:0;color:#0f172a;background:#fff;}h1{margin:0;font-size:22px;color:#0e6687;}p{margin:6px 0 0 0;color:#475569;font-size:12px;line-height:1.5;}.pdf-header{border:1px solid #dbe7f0;border-radius:14px;padding:18px 20px;background:#f8fbfd;margin-bottom:16px;}.pdf-count{margin-top:10px;font-size:11px;font-weight:700;color:#0e6687;}.pdf-item{border:1px solid #cbd5e1;border-left:5px solid #0e6687;border-radius:12px;padding:14px 16px;margin-bottom:12px;page-break-inside:avoid;background:#fff;}.pdf-grid{font-size:0;}.pdf-field{display:inline-block;width:48%;vertical-align:top;margin:0 2% 10px 0;}.pdf-field.full{width:100%;margin-right:0;}.pdf-label{display:block;margin-bottom:4px;font-size:10px;font-weight:700;letter-spacing:.08em;text-transform:uppercase;color:#64748b;}.pdf-value{display:block;font-size:12px;line-height:1.55;color:#0f172a;white-space:pre-wrap;word-break:break-word;}.pdf-empty{padding:18px;border:1px dashed #cbd5e1;border-radius:12px;color:#475569;font-size:12px;}@media print{body{padding:0;}button{display:none;}}</style>");
            html.Append("<script>window.onload=function(){setTimeout(function(){window.print();},150);};</script></head><body>");
            html.Append("<div class='pdf-header'><h1>Auditoría de asistencia</h1><p>Reporte de auditoría y trazabilidad de cambios del módulo de asistencia.</p><div class='pdf-count'>Registros: " + dt.Rows.Count + "</div></div>");

            if (dt.Rows.Count == 0)
            {
                html.Append("<div class='pdf-empty'>No se encontraron registros para los filtros seleccionados.</div>");
            }

            foreach (DataRow row in dt.Rows)
            {
                html.Append("<div class='pdf-item'><div class='pdf-grid'>");
                html.Append("<div class='pdf-field'><span class='pdf-label'>Fecha y hora</span><span class='pdf-value'>" + HttpUtility.HtmlEncode(Convert.ToDateTime(row["FechaHora"]).ToString("dd/MM/yyyy HH:mm:ss")) + "</span></div>");
                html.Append("<div class='pdf-field'><span class='pdf-label'>Colaborador</span><span class='pdf-value'>" + HttpUtility.HtmlEncode(Convert.ToString(row["NombreUsuario"])) + "</span></div>");
                html.Append("<div class='pdf-field'><span class='pdf-label'>Acción auditada</span><span class='pdf-value'>" + HttpUtility.HtmlEncode(Convert.ToString(row["AccionRealizada"])) + "</span></div>");
                html.Append("<div class='pdf-field'><span class='pdf-label'>Administrador / aprobador</span><span class='pdf-value'>" + HttpUtility.HtmlEncode(Convert.ToString(row["NombreAprobador"])) + "</span></div>");
                html.Append("<div class='pdf-field full'><span class='pdf-label'>Detalle / justificación</span><span class='pdf-value'>" + FormatearDetalleAuditoriaPdf(Convert.ToString(row["Motivo"])) + "</span></div>");
                html.Append("</div></div>");
            }

            html.Append("</body></html>");
            Response.Clear();
            Response.ClearHeaders();
            Response.ClearContent();
            Response.Buffer = true;
            Response.ContentType = "text/html";
            Response.Write(html.ToString());
            Response.Flush();
            Context.ApplicationInstance.CompleteRequest();
        }
        private string FormatearDetalleAuditoriaPdf(string detalle)
        {
            if (string.IsNullOrWhiteSpace(detalle))
                return "Sin detalle registrado.";

            string[] partes = detalle.Trim().Split(new[] { ". " }, StringSplitOptions.RemoveEmptyEntries);
            if (partes.Length == 0)
                return HttpUtility.HtmlEncode(detalle.Trim());

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < partes.Length; i++)
            {
                if (i > 0)
                    sb.Append("<br />");

                string linea = partes[i].Trim();
                if (!linea.EndsWith("."))
                    linea += ".";

                sb.Append(HttpUtility.HtmlEncode(linea));
            }

            return sb.ToString();
        }
        private void CargarUsuariosDropDown()
        {
            try
            {
                DataTable activos = Asistencia_DataAccess.ObtenerUsuariosActivos();
                usuariosAdministrativos = ConstruirUsuariosAdministrativos(activos);
                DataTable fuente = usuariosAdministrativos.Rows.Count > 0 ? usuariosAdministrativos : activos;

                BindDropDownPreservando(ddlUsuariosHorario, fuente, "NombreCompleto", "usu_secuencial", false);
                BindDropDownPreservando(ddlPersonalUsuario, fuente, "NombreCompleto", "usu_secuencial", false);
                BindDropDownPreservando(ddlVacacionesUsuario, fuente, "NombreCompleto", "usu_secuencial", false);
                BindDropDownPreservando(ddlVestimentaUsuario, fuente, "NombreCompleto", "usu_secuencial", false);
                BindDropDownPreservando(ddlMultasUsuario, fuente, "NombreCompleto", "usu_secuencial", false);
                BindDropDownPreservando(ddlFichaUsuario, fuente, "NombreCompleto", "usu_secuencial", false);
                BindDropDownPreservando(ddlAuditoriaUsuario, fuente, "NombreCompleto", "usu_secuencial", true);
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al cargar usuarios: " + ex.Message);
            }
        }
        private void BindDropDownPreservando(DropDownList ddl, DataTable fuente, string textField, string valueField, bool incluirTodos)
        {
            string seleccionado = string.Empty;
            if (Page.IsPostBack)
                seleccionado = Request.Form[ddl.UniqueID] ?? ddl.SelectedValue;
            else
                seleccionado = ddl.SelectedValue;

            ddl.Items.Clear();
            ddl.DataSource = fuente;
            ddl.DataTextField = textField;
            ddl.DataValueField = valueField;
            ddl.DataBind();

            if (incluirTodos)
                ddl.Items.Insert(0, new ListItem("Todos", ""));

            if (!string.IsNullOrWhiteSpace(seleccionado))
            {
                ListItem item = ddl.Items.FindByValue(seleccionado);
                if (item != null)
                {
                    ddl.ClearSelection();
                    item.Selected = true;
                    return;
                }
            }

            if (ddl.Items.Count > (incluirTodos ? 1 : 0))
            {
                ddl.SelectedIndex = incluirTodos ? 1 : 0;
            }
        }
        private DataTable ConstruirUsuariosAdministrativos(DataTable activos)
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("usu_secuencial", typeof(int));
            dt.Columns.Add("NombreCompleto", typeof(string));
            dt.Columns.Add("usu_userName", typeof(string));
            dt.Columns.Add("Area", typeof(string));
            dt.Columns.Add("Alias", typeof(string));

            foreach (DirectorioPersona persona in ObtenerDirectorioBase())
            {
                DataRow usuario = BuscarUsuarioPorReferencia(activos, persona);
                if (usuario == null)
                    continue;

                DataRow row = dt.NewRow();
                row["usu_secuencial"] = Convert.ToInt32(usuario["usu_secuencial"]);
                row["NombreCompleto"] = string.IsNullOrWhiteSpace(persona.NombreMostrar)
                    ? Convert.ToString(usuario["NombreCompleto"])
                    : persona.NombreMostrar;
                row["usu_userName"] = Convert.ToString(usuario["usu_userName"]);
                row["Area"] = persona.Area;
                row["Alias"] = persona.Alias;
                dt.Rows.Add(row);
            }

            return dt;
        }
        private List<DirectorioPersona> ObtenerDirectorioBase()
        {
            return new List<DirectorioPersona>
            {
                new DirectorioPersona { Area = "Administrativo", Alias = "Katherine", UsernameObjetivo = "ADMINISTRATIVO", NombreObjetivo = "K CABEZAS" },
                new DirectorioPersona { Area = "Contabilidad", Alias = "Leidy", UsernameObjetivo = "COORDINADORCONT", NombreObjetivo = "GUAYRACAJA LEIDY" },
                new DirectorioPersona { Area = "Contabilidad", Alias = "Mayra", UsernameObjetivo = "ASISTENTEC1", NombreObjetivo = "M PINCAY" },
                new DirectorioPersona { Area = "Analisis", Alias = "Andrea", UsernameObjetivo = "COORDINACIONANALISIS", NombreObjetivo = "A VARGAS" },
                new DirectorioPersona { Area = "Analisis", Alias = "Leonel", UsernameObjetivo = "ANALISTA2", NombreObjetivo = "L NINABANDA" },
                new DirectorioPersona { Area = "Legal", Alias = "Barbara", UsernameObjetivo = "EJECUTIVA1", NombreObjetivo = "B DAVID" },
                new DirectorioPersona { Area = "Legal", Alias = "Jean Carlos", UsernameObjetivo = "JCARLOS", NombreObjetivo = "JEAN CARLOS" },
                new DirectorioPersona { Area = "Legal", Alias = "Diana", UsernameObjetivo = "COORDINACIONL", NombreObjetivo = "D TIMBILA" },
                new DirectorioPersona { Area = "Comercial", Alias = "Erick", UsernameObjetivo = "COORDINADORC", NombreObjetivo = "E CEDEÑO" },
                new DirectorioPersona { Area = "Comercial", Alias = "Silvi", UsernameObjetivo = "VENDEDOR1", NombreObjetivo = "S MORALES" },
                new DirectorioPersona { Area = "Comercial", Alias = "Margarita", UsernameObjetivo = "VENDEDOR2", NombreObjetivo = "M VACA" },
                new DirectorioPersona { Area = "Comercial", Alias = "Santiago", UsernameObjetivo = "SMOYA", NombreObjetivo = "SANTIAGO" },
                new DirectorioPersona { Area = "Servicio al Cliente", Alias = "Carlos", UsernameObjetivo = "SERVICIO AL CLIENTE", NombreObjetivo = "SERVICIO AL CLIENTE", NombreMostrar = "Carlos" },
                new DirectorioPersona { Area = "Cobranzas", Alias = "Angel", UsernameObjetivo = "COBRANZA", NombreObjetivo = "ROSARIO A" }
            };
        }
        private DataRow BuscarUsuarioPorReferencia(DataTable activos, DirectorioPersona persona)
        {
            foreach (DataRow row in activos.Rows)
            {
                if (CoincideReferenciaUsuario(row, persona))
                    return row;
            }

            return null;
        }
        private bool CoincideReferenciaUsuario(DataRow row, DirectorioPersona persona)
        {
            string username = NormalizarTexto(Convert.ToString(row["usu_userName"]));
            string nombre = NormalizarTexto(Convert.ToString(row["NombreCompleto"]));
            string usernameObjetivo = NormalizarTexto(persona.UsernameObjetivo);
            string nombreObjetivo = NormalizarTexto(persona.NombreObjetivo);

            if (!string.IsNullOrEmpty(usernameObjetivo) &&
                string.Equals(username, usernameObjetivo, StringComparison.OrdinalIgnoreCase))
                return true;

            if (!string.IsNullOrEmpty(nombreObjetivo) &&
                string.Equals(nombre, nombreObjetivo, StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }
        private string NormalizarTexto(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;

            string normalizado = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < normalizado.Length; i++)
            {
                char c = normalizado[i];
                UnicodeCategory categoria = CharUnicodeInfo.GetUnicodeCategory(c);
                if (categoria != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
        private void ConstruirMenusModulos()
        {
            List<DirectorioPersona> directorio = ObtenerDirectorioResuelto();
            litMenuPersonal.Text = RenderizarMenuPersonas("tab-personal", directorio, true);
            litMenuVacaciones.Text = RenderizarMenuPersonas("tab-vacaciones", directorio, false);
            litMenuVestimenta.Text = RenderizarMenuPersonas("tab-vestimenta", directorio, false);
            litMenuMultas.Text = RenderizarMenuPersonas("tab-multas", directorio, false);
            litMenuFicha.Text = RenderizarMenuPersonas("tab-ficha", directorio, false);
            litMenuHorarios.Text = RenderizarMenuHorarios();
        }
        private List<DirectorioPersona> ObtenerDirectorioResuelto()
        {
            List<DirectorioPersona> resultado = new List<DirectorioPersona>();
            DataTable fuente = usuariosAdministrativos;

            foreach (DirectorioPersona baseItem in ObtenerDirectorioBase())
            {
                DirectorioPersona persona = new DirectorioPersona
                {
                    Area = baseItem.Area,
                    Alias = baseItem.Alias,
                    UsuarioId = 0,
                    NombreCompleto = string.IsNullOrWhiteSpace(baseItem.NombreMostrar) ? baseItem.Alias : baseItem.NombreMostrar
                };

                if (fuente != null)
                {
                    foreach (DataRow row in fuente.Rows)
                    {
                        if (string.Equals(Convert.ToString(row["Alias"]), baseItem.Alias, StringComparison.OrdinalIgnoreCase))
                        {
                            persona.UsuarioId = Convert.ToInt32(row["usu_secuencial"]);
                            persona.NombreCompleto = string.IsNullOrWhiteSpace(baseItem.NombreMostrar)
                                ? Convert.ToString(row["NombreCompleto"])
                                : baseItem.NombreMostrar;
                            break;
                        }
                    }
                }

                resultado.Add(persona);
            }

            return resultado;
        }
        private string RenderizarMenuPersonas(string tabId, List<DirectorioPersona> directorio, bool incluirResumen)
        {
            StringBuilder sb = new StringBuilder();
            if (incluirResumen)
            {
                sb.Append("<div class='module-menu-group'>");
                sb.Append("<span class='module-menu-title'>Vista general</span>");
                sb.Append("<button type='button' class='module-menu-link' onclick=\"switchTab('tab-personal'); return false;\">Dashboard general</button>");
                sb.Append("</div>");
            }

            string areaActual = string.Empty;
            foreach (DirectorioPersona persona in directorio)
            {
                if (!string.Equals(areaActual, persona.Area, StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrEmpty(areaActual))
                        sb.Append("</div>");

                    areaActual = persona.Area;
                    sb.Append("<div class='module-menu-group'>");
                    sb.Append("<span class='module-menu-title'>" + HttpUtility.HtmlEncode(areaActual) + "</span>");
                }

                if (persona.UsuarioId > 0)
                {
                    sb.Append("<button type='button' class='module-menu-link' onclick=\"seleccionarModulo('" + tabId + "','" + persona.UsuarioId + "'); return false;\">");
                    sb.Append(HttpUtility.HtmlEncode(persona.Alias));
                    sb.Append("</button>");
                }
                else
                {
                    sb.Append("<span class='module-menu-link disabled'>");
                    sb.Append(HttpUtility.HtmlEncode(persona.Alias));
                    sb.Append("</span>");
                }
            }

            if (!string.IsNullOrEmpty(areaActual))
                sb.Append("</div>");

            return sb.ToString();
        }
        private string RenderizarMenuHorarios()
        {
            return string.Join(string.Empty, new[]
            {
                "<div class='module-menu-group'>",
                "<span class='module-menu-title'>Accesos rápidos</span>",
                "<button type='button' class='module-menu-link' onclick=\"seleccionarHorarioSubtab('horarios-diario'); return false;\">Control diario</button>",
                "<button type='button' class='module-menu-link' onclick=\"seleccionarHorarioSubtab('horarios-reportes'); return false;\">Reportes de horarios</button>",
                "<button type='button' class='module-menu-link' onclick=\"seleccionarHorarioSubtab('horarios-auditoria'); return false;\">Auditoría</button>",
                "<button type='button' class='module-menu-link' onclick=\"seleccionarHorarioSubtab('horarios-config'); return false;\">Horario regular y especial</button>",
                "</div>"
            });
        }
        private void CargarResumenAdministrativoGeneral()
        {
            try
            {
                DateTime hoy = Asistencia_DataAccess.ObtenerHoyEcuador();
                int anio = ddlReporteGeneralAnio.Items.Count > 0 ? Convert.ToInt32(ddlReporteGeneralAnio.SelectedValue) : hoy.Year;
                int mes = ddlReporteGeneralMes.Items.Count > 0 ? Convert.ToInt32(ddlReporteGeneralMes.SelectedValue) : hoy.Month;
                DataTable dt = Administrativo_DataAccess.ObtenerIndicadoresAdministrativosMes(anio, mes);

                if (dt.Rows.Count > 0)
                {
                    DataRow row = dt.Rows[0];
                    TotalPersonalActivo = Convert.ToInt32(row["TotalPersonal"]);
                    TotalSolicitudesPendientes = Convert.ToInt32(row["SolicitudesPendientes"]);
                    TotalVacacionesMes = Convert.ToInt32(row["VacacionesMes"]);
                    TotalVestimentaMes = Convert.ToInt32(row["VestimentaMes"]);
                    TotalMultasMes = Convert.ToInt32(row["MultasMes"]);
                    ValorMultasMes = Convert.ToDecimal(row["ValorMultasMes"]);
                    TotalPersonalConHorario = Convert.ToInt32(row["PersonalConHorario"]);
                    TotalMarcacionesMes = Convert.ToInt32(row["MarcacionesMes"]);
                }

                NombrePeriodoReporte = ObtenerNombreMes(mes) + " " + anio;
                JavaScriptSerializer serializer = new JavaScriptSerializer();

                Dictionary<string, int> areas = new Dictionary<string, int>();
                foreach (DirectorioPersona persona in ObtenerDirectorioResuelto())
                {
                    if (!areas.ContainsKey(persona.Area))
                        areas[persona.Area] = 0;
                    if (persona.UsuarioId > 0)
                        areas[persona.Area]++;
                }

                if (areas.Values.Sum() == 0)
                {
                    foreach (DirectorioPersona persona in ObtenerDirectorioBase())
                    {
                        if (!areas.ContainsKey(persona.Area))
                            areas[persona.Area] = 0;
                        areas[persona.Area]++;
                    }
                }

                ChartAreasLabelsJson = serializer.Serialize(areas.Keys.ToList());
                ChartAreasDataJson = serializer.Serialize(areas.Values.ToList());
                ChartResumenLabelsJson = serializer.Serialize(new[] { "Vacaciones", "Vestimenta", "Multas", "Solicitudes", "Horarios" });
                ChartResumenDataJson = serializer.Serialize(new[] { TotalVacacionesMes, TotalVestimentaMes, TotalMultasMes, TotalSolicitudesPendientes, TotalPersonalConHorario });
            }
            catch
            {
                ChartAreasLabelsJson = "[]";
                ChartAreasDataJson = "[]";
                ChartResumenLabelsJson = "[]";
                ChartResumenDataJson = "[]";
                NombrePeriodoReporte = string.Empty;
            }
        }
        private int ObtenerUsuarioSeleccionado(DropDownList ddl)
        {
            if (ddl == null || ddl.SelectedItem == null)
                return 0;

            int usuarioId;
            return int.TryParse(ddl.SelectedValue, out usuarioId) ? usuarioId : 0;
        }
        private void CargarResumenPersonal()
        {
            try
            {
                int usuarioId = ObtenerUsuarioSeleccionado(ddlPersonalUsuario);
                litPersonalResumen.Text = ConstruirBloqueResumenUsuario(usuarioId, true);
            }
            catch
            {
                litPersonalResumen.Text = "<div class='empty-box'>Pendiente de aplicar tablas nuevas para la ficha ampliada.</div>";
            }
        }
        private string ConstruirBloqueResumenUsuario(int usuarioId, bool incluirHorario)
        {
            if (usuarioId <= 0)
                return "<div class='empty-box'>No hay colaborador seleccionado.</div>";

            DataTable dt = Administrativo_DataAccess.ObtenerFichaPersonal(usuarioId);
            if (dt.Rows.Count == 0)
                return "<div class='empty-box'>No se encontró información del colaborador seleccionado.</div>";

            DataRow row = dt.Rows[0];
            StringBuilder sb = new StringBuilder();
            sb.Append("<div class='richtext'>");
            sb.Append("<div class='rich-grid'>");
            AgregarItemResumen(sb, "Nombre", Convert.ToString(row["NombreCompleto"]));
            AgregarItemResumen(sb, "Área", Convert.ToString(row["Area"]));
            AgregarItemResumen(sb, "Cargo", Convert.ToString(row["Cargo"]));
            AgregarItemResumen(sb, "Correo", PrimerValorNoVacio(Convert.ToString(row["CorreoCorporativo"]), Convert.ToString(row["CorreoPersonal"])));
            AgregarItemResumen(sb, "Jefe inmediato", Convert.ToString(row["JefeInmediato"]));
            AgregarItemResumen(sb, "Tipo de contrato", Convert.ToString(row["TipoContrato"]));
            AgregarItemResumen(sb, "Teléfono", Convert.ToString(row["Telefono"]));
            AgregarItemResumen(sb, "Celular", Convert.ToString(row["Celular"]));
            AgregarItemResumen(sb, "Sueldo base", Convert.ToDecimal(row["Sueldo"] == DBNull.Value ? 0m : row["Sueldo"]).ToString("0.00", CultureInfo.InvariantCulture));
            if (incluirHorario)
                AgregarItemResumen(sb, "Horarios configurados", Convert.ToString(row["HorariosConfigurados"]));
            AgregarItemResumen(sb, "Vacaciones", Convert.ToString(row["TotalVacaciones"]));
            AgregarItemResumen(sb, "Multas", Convert.ToString(row["TotalMultas"]));
            sb.Append("</div>");
            sb.Append("</div>");
            return sb.ToString();
        }
        private void AgregarItemResumen(StringBuilder sb, string titulo, string valor)
        {
            sb.Append("<div class='rich-item'>");
            sb.Append("<span class='name'>" + HttpUtility.HtmlEncode(titulo) + "</span>");
            sb.Append("<span class='value'>" + HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(valor) ? "Sin registrar" : valor) + "</span>");
            sb.Append("</div>");
        }
        private string PrimerValorNoVacio(string valor1, string valor2)
        {
            if (!string.IsNullOrWhiteSpace(valor1))
                return valor1;
            if (!string.IsNullOrWhiteSpace(valor2))
                return valor2;
            return "Sin registrar";
        }
        private void CargarVacacionesSeleccionadas()
        {
            try
            {
                int usuarioId = ObtenerUsuarioSeleccionado(ddlVacacionesUsuario);
                DataTable dt = usuarioId > 0 ? Administrativo_DataAccess.ObtenerVacacionesUsuario(usuarioId) : new DataTable();
                gridVacaciones.DataSource = dt;
                gridVacaciones.DataBind();
                hfFechasVacaciones.Value = string.Empty;
                txtFechaVacaciones.Text = string.Empty;
            }
            catch
            {
                gridVacaciones.DataSource = null;
                gridVacaciones.DataBind();
            }
        }
        private void CargarVestimentaSeleccionada()
        {
            try
            {
                int usuarioId = ObtenerUsuarioSeleccionado(ddlVestimentaUsuario);
                DataTable dt = usuarioId > 0 ? Administrativo_DataAccess.ObtenerVestimentaUsuario(usuarioId) : new DataTable();
                gridVestimenta.DataSource = dt;
                gridVestimenta.DataBind();
            }
            catch
            {
                gridVestimenta.DataSource = null;
                gridVestimenta.DataBind();
            }
        }
        private void CargarMultasSeleccionadas()
        {
            try
            {
                int usuarioId = ObtenerUsuarioSeleccionado(ddlMultasUsuario);
                DataTable dt = usuarioId > 0 ? Administrativo_DataAccess.ObtenerMultasUsuario(usuarioId) : new DataTable();
                gridMultas.DataSource = dt;
                gridMultas.DataBind();
            }
            catch
            {
                gridMultas.DataSource = null;
                gridMultas.DataBind();
            }
        }
        private void CargarFichaSeleccionada()
        {
            try
            {
                int usuarioId = ObtenerUsuarioSeleccionado(ddlFichaUsuario);
                if (usuarioId <= 0)
                {
                    litFichaResumen.Text = "<div class='empty-box'>No hay colaborador seleccionado.</div>";
                    litFichaVacaciones.Text = "<div class='empty-box'>Sin datos.</div>";
                    litFichaVestimenta.Text = "<div class='empty-box'>Sin datos.</div>";
                    litFichaMultas.Text = "<div class='empty-box'>Sin datos.</div>";
                    gridHistorialSalarial.DataSource = null;
                    gridHistorialSalarial.DataBind();
                    return;
                }

                DataTable ficha = Administrativo_DataAccess.ObtenerFichaPersonal(usuarioId);
                if (ficha.Rows.Count == 0)
                    return;

                DataRow row = ficha.Rows[0];
                txtFichaArea.Text = Convert.ToString(row["Area"]);
                txtFichaCargo.Text = Convert.ToString(row["Cargo"]);
                txtFichaJefe.Text = Convert.ToString(row["JefeInmediato"]);
                txtFichaCorreoCorporativo.Text = Convert.ToString(row["CorreoCorporativo"]);
                txtFichaTelefono.Text = Convert.ToString(row["Telefono"]);
                txtFichaCelular.Text = Convert.ToString(row["Celular"]);
                txtFichaTipoContrato.Text = Convert.ToString(row["TipoContrato"]);
                txtFichaFechaIngreso.Text = row["FechaIngreso"] == DBNull.Value ? string.Empty : Convert.ToDateTime(row["FechaIngreso"]).ToString("yyyy-MM-dd");
                txtFichaObservaciones.Text = Convert.ToString(row["Observaciones"]);
                litFichaResumen.Text = ConstruirBloqueResumenUsuario(usuarioId, false);

                DataTable vacaciones = Administrativo_DataAccess.ObtenerVacacionesUsuario(usuarioId);
                DataTable vestimenta = Administrativo_DataAccess.ObtenerVestimentaUsuario(usuarioId);
                DataTable multas = Administrativo_DataAccess.ObtenerMultasUsuario(usuarioId);

                litFichaVacaciones.Text = ConstruirListaSimple(vacaciones, "Fecha", "NombreDia", "No hay vacaciones registradas.");
                litFichaVestimenta.Text = ConstruirListaSimple(vestimenta, "FechaRegistro", "Observacion", "No hay observaciones de vestimenta.");
                litFichaMultas.Text = ConstruirListaSimple(multas, "Fecha", "Observacion", "No hay multas registradas.");

                gridHistorialSalarial.DataSource = Administrativo_DataAccess.ObtenerHistorialSalarial(usuarioId);
                gridHistorialSalarial.DataBind();
            }
            catch
            {
                litFichaVacaciones.Text = "<div class='empty-box'>Pendiente de aplicar tablas nuevas.</div>";
                litFichaVestimenta.Text = "<div class='empty-box'>Pendiente de aplicar tablas nuevas.</div>";
                litFichaMultas.Text = "<div class='empty-box'>Pendiente de aplicar tablas nuevas.</div>";
                gridHistorialSalarial.DataSource = null;
                gridHistorialSalarial.DataBind();
            }
        }
        private string ConstruirListaSimple(DataTable dt, string campoPrincipal, string campoSecundario, string mensajeVacio)
        {
            if (dt == null || dt.Rows.Count == 0)
                return "<div class='empty-box'>" + HttpUtility.HtmlEncode(mensajeVacio) + "</div>";

            StringBuilder sb = new StringBuilder();
            sb.Append("<div class='richtext'>");
            int limite = Math.Min(dt.Rows.Count, 5);
            for (int i = 0; i < limite; i++)
            {
                DataRow row = dt.Rows[i];
                string principal;
                if (row[campoPrincipal] is DateTime)
                    principal = Convert.ToDateTime(row[campoPrincipal]).ToString("dd/MM/yyyy");
                else
                    principal = Convert.ToString(row[campoPrincipal]);

                sb.Append("<div class='rich-item'>");
                sb.Append("<span class='name'>" + HttpUtility.HtmlEncode(principal) + "</span>");
                sb.Append("<span class='value'>" + HttpUtility.HtmlEncode(Convert.ToString(row[campoSecundario])) + "</span>");
                sb.Append("</div>");
            }
            sb.Append("</div>");
            return sb.ToString();
        }
        private void CargarReportesGenerales()
        {
            try
            {
                DateTime hoy = Asistencia_DataAccess.ObtenerHoyEcuador();
                int anio = ddlReporteGeneralAnio.Items.Count > 0 ? Convert.ToInt32(ddlReporteGeneralAnio.SelectedValue) : hoy.Year;
                int mes = ddlReporteGeneralMes.Items.Count > 0 ? Convert.ToInt32(ddlReporteGeneralMes.SelectedValue) : hoy.Month;

                gridTopMultas.DataSource = Administrativo_DataAccess.ObtenerTopMultasMes(anio, mes);
                gridTopMultas.DataBind();

                gridTopVestimenta.DataSource = Administrativo_DataAccess.ObtenerTopVestimentaMes(anio, mes);
                gridTopVestimenta.DataBind();
            }
            catch
            {
                gridTopMultas.DataSource = null;
                gridTopMultas.DataBind();
                gridTopVestimenta.DataSource = null;
                gridTopVestimenta.DataBind();
            }
        }
        private void CargarHorariosUsuarioSeleccionado()
        {
            try
            {
                if (ddlUsuariosHorario.SelectedItem != null)
                {
                    int usuarioId = Convert.ToInt32(ddlUsuariosHorario.SelectedValue);
                    DataTable dt = Asistencia_DataAccess.ObtenerHorariosUsuario(usuarioId);
                    gridHorarios.DataSource = dt;
                    gridHorarios.DataBind();
                }
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al cargar horarios: " + ex.Message);
            }
        }
        private void CargarDiasFinSemanaGlobal()
        {
            DataTable dt = Asistencia_DataAccess.ObtenerFechasFinSemanaPermitidas();
            gridFinSemanaGlobal.DataSource = dt;
            gridFinSemanaGlobal.DataBind();
            chkPermiteFinSemana.Checked = dt.Rows.Count > 0;
        }
        private void CargarConfiguracionUsuarioSeleccionado()
        {
            if (ddlUsuariosHorario.SelectedItem == null)
                return;

            int usuarioId = Convert.ToInt32(ddlUsuariosHorario.SelectedValue);
            decimal? sueldo = Asistencia_DataAccess.ObtenerSueldoUsuario(usuarioId);
            txtSueldoColaborador.Text = sueldo.HasValue
                ? sueldo.Value.ToString("0.00", CultureInfo.InvariantCulture)
                : string.Empty;

            DataTable dt = Asistencia_DataAccess.ObtenerFechasEntradaTempranaUsuario(usuarioId);
            gridEntradaTemprana.DataSource = dt;
            gridEntradaTemprana.DataBind();
            chkPermitirEntradaTemprana.Checked = dt.Rows.Count > 0;
            hfFechasEntradaTemprana.Value = string.Empty;
            txtFechaEntradaTemprana.Text = string.Empty;
        }
        protected void ddlUsuariosHorario_SelectedIndexChanged(object sender, EventArgs e)
        {
            txtHoraEntrada.Text = "";
            txtSalidaAlmuerzo.Text = "";
            txtEntradaAlmuerzo.Text = "";
            txtHoraSalida.Text = "";
            txtFechaEntradaTemprana.Text = "";
            hfFechasEntradaTemprana.Value = "";
            btnGuardarHorario.Text = "💾 Guardar Horario";
            CargarConfiguracionUsuarioSeleccionado();
            CargarHorariosUsuarioSeleccionado();
        }
        protected void btnGuardarHorario_Click(object sender, EventArgs e)
        {
            try
            {
                if (ddlUsuariosHorario.SelectedItem == null)
                {
                    MostrarMensajeAlert("Seleccione un colaborador.");
                    return;
                }
                if (string.IsNullOrEmpty(txtHoraEntrada.Text) || string.IsNullOrEmpty(txtHoraSalida.Text))
                {
                    MostrarMensajeAlert("Debe especificar la Hora de Entrada y la Hora de Salida.");
                    return;
                }
                int usuarioId = Convert.ToInt32(ddlUsuariosHorario.SelectedValue);
                int diaSemana = Convert.ToInt32(ddlDiaSemana.SelectedValue);
                TimeSpan entrada = TimeSpan.Parse(txtHoraEntrada.Text);
                TimeSpan? salidaAlm = null;
                if (!string.IsNullOrEmpty(txtSalidaAlmuerzo.Text))
                {
                    salidaAlm = TimeSpan.Parse(txtSalidaAlmuerzo.Text);
                }
                TimeSpan? entradaAlm = null;
                if (!string.IsNullOrEmpty(txtEntradaAlmuerzo.Text))
                {
                    entradaAlm = TimeSpan.Parse(txtEntradaAlmuerzo.Text);
                }
                TimeSpan salida = TimeSpan.Parse(txtHoraSalida.Text);
                bool ok = true;

                if (diaSemana == 0)
                {
                    for (int dia = 1; dia <= 5; dia++)
                    {
                        ok = Asistencia_DataAccess.GuardarHorarioUsuario(usuarioId, dia, entrada, salidaAlm, entradaAlm, salida) && ok;
                    }
                }
                else
                {
                    ok = Asistencia_DataAccess.GuardarHorarioUsuario(usuarioId, diaSemana, entrada, salidaAlm, entradaAlm, salida);
                }

                if (ok)
                {
                    MostrarMensajeAlert(diaSemana == 0 ? "Horario guardado para lunes a viernes." : "Horario guardado correctamente.");

                    txtHoraEntrada.Text = "";
                    txtSalidaAlmuerzo.Text = "";
                    txtEntradaAlmuerzo.Text = "";
                    txtHoraSalida.Text = "";
                    btnGuardarHorario.Text = "💾 Guardar Horario";
                    CargarHorariosUsuarioSeleccionado();
                }
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al guardar horario: " + ex.Message);
            }
        }
        protected void gridHorarios_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "EditarHorario")
            {
                try
                {
                    int idHorario = Convert.ToInt32(e.CommandArgument);
                    string connString = ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"]?.ConnectionString
                        ?? ConfigurationManager.ConnectionStrings["DefaultConnection"]?.ConnectionString;
                    using (SqlConnection conn = new SqlConnection(connString))
                    {
                        string query = "SELECT DiaSemana, HoraEntrada, HoraSalidaAlmuerzo, HoraEntradaAlmuerzo, HoraSalida FROM Asistencia_Horarios WHERE IdHorario = @IdHorario";
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@IdHorario", idHorario);
                            conn.Open();
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    ddlDiaSemana.SelectedValue = reader["DiaSemana"].ToString();
                                    txtHoraEntrada.Text = FormatearHoraInput(reader["HoraEntrada"]);
                                    txtSalidaAlmuerzo.Text = FormatearHoraInput(reader["HoraSalidaAlmuerzo"]);
                                    txtEntradaAlmuerzo.Text = FormatearHoraInput(reader["HoraEntradaAlmuerzo"]);
                                    txtHoraSalida.Text = FormatearHoraInput(reader["HoraSalida"]);

                                    btnGuardarHorario.Text = "💾 Actualizar Horario";
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MostrarMensajeAlert("Error al cargar horario para editar: " + ex.Message);
                }
            }
        }
        protected void gridHorarios_RowDeleting(object sender, GridViewDeleteEventArgs e)
        {
            try
            {
                int idHorario = Convert.ToInt32(gridHorarios.DataKeys[e.RowIndex].Value);
                bool ok = Asistencia_DataAccess.EliminarHorarioUsuario(idHorario);
                if (ok)
                {
                    MostrarMensajeAlert("Horario eliminado correctamente.");

                    txtHoraEntrada.Text = "";
                    txtSalidaAlmuerzo.Text = "";
                    txtEntradaAlmuerzo.Text = "";
                    txtHoraSalida.Text = "";
                    btnGuardarHorario.Text = "💾 Guardar Horario";
                    CargarHorariosUsuarioSeleccionado();
                }
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al eliminar horario: " + ex.Message);
            }
        }
        protected void btnGuardarConfiguracionUsuario_Click(object sender, EventArgs e)
        {
            try
            {
                if (ddlUsuariosHorario.SelectedItem == null)
                {
                    MostrarMensajeAlert("Seleccione un colaborador.");
                    return;
                }

                decimal sueldo;
                decimal? sueldoGuardar = null;
                decimal? sueldoAnterior = null;
                if (!string.IsNullOrWhiteSpace(txtSueldoColaborador.Text))
                {
                    if (!decimal.TryParse(txtSueldoColaborador.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out sueldo) &&
                        !decimal.TryParse(txtSueldoColaborador.Text.Trim(), NumberStyles.Any, new CultureInfo("es-EC"), out sueldo))
                    {
                        MostrarMensajeAlert("El sueldo no tiene un formato válido.");
                        return;
                    }
                    sueldoGuardar = sueldo;
                }

                int usuarioId = Convert.ToInt32(ddlUsuariosHorario.SelectedValue);
                int modificadoPorId = Convert.ToInt32(Session["userId"]);
                sueldoAnterior = Asistencia_DataAccess.ObtenerSueldoUsuario(usuarioId);
                Asistencia_DataAccess.GuardarConfiguracionUsuario(usuarioId, sueldoGuardar, modificadoPorId);
                Administrativo_DataAccess.RegistrarCambioSalarial(usuarioId, sueldoAnterior, sueldoGuardar, "Actualización desde configuración de horarios.", modificadoPorId);
                MostrarMensajeAlert("Configuración del colaborador guardada correctamente.");
                CargarConfiguracionUsuarioSeleccionado();
                if (ObtenerUsuarioSeleccionado(ddlFichaUsuario) == usuarioId)
                    CargarFichaSeleccionada();
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al guardar configuración del colaborador: " + ex.Message);
            }
        }
        protected void btnAgregarFinSemanaGlobal_Click(object sender, EventArgs e)
        {
            try
            {
                string fechasRaw = txtFechaFinSemanaGlobal.Text;
                if (string.IsNullOrWhiteSpace(fechasRaw))
                {
                    MostrarMensajeAlert("Seleccione al menos un sábado válido.");
                    return;
                }

                string[] fechas = fechasRaw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                int agregadas = 0;
                foreach (string fechaTexto in fechas)
                {
                    if (!TryParseHtmlDate(fechaTexto.Trim(), out DateTime fecha))
                        continue;

                    Asistencia_DataAccess.AgregarFechaFinSemanaPermitida(fecha, Convert.ToInt32(Session["userId"]));
                    agregadas++;
                }

                if (agregadas == 0)
                {
                    MostrarMensajeAlert("No se pudo interpretar ningún sábado seleccionado.");
                    return;
                }

                txtFechaFinSemanaGlobal.Text = "";
                CargarDiasFinSemanaGlobal();
                MostrarMensajeAlert(agregadas == 1 ? "Sábado habilitado correctamente." : "Sábados habilitados correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al habilitar fin de semana: " + ex.Message);
            }
        }
        protected void gridFinSemanaGlobal_RowDeleting(object sender, GridViewDeleteEventArgs e)
        {
            try
            {
                int idFecha = Convert.ToInt32(gridFinSemanaGlobal.DataKeys[e.RowIndex].Value);
                Asistencia_DataAccess.EliminarFechaFinSemanaPermitida(idFecha, Convert.ToInt32(Session["userId"]));
                CargarDiasFinSemanaGlobal();
                MostrarMensajeAlert("Fecha de fin de semana eliminada correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al eliminar fecha de fin de semana: " + ex.Message);
            }
        }
        protected void btnAgregarEntradaTemprana_Click(object sender, EventArgs e)
        {
            try
            {
                if (ddlUsuariosHorario.SelectedItem == null)
                {
                    MostrarMensajeAlert("Seleccione un colaborador.");
                    return;
                }

                string fechasRaw = !string.IsNullOrWhiteSpace(hfFechasEntradaTemprana.Value)
                    ? hfFechasEntradaTemprana.Value
                    : txtFechaEntradaTemprana.Text;

                if (string.IsNullOrWhiteSpace(fechasRaw))
                {
                    MostrarMensajeAlert("Seleccione al menos una fecha válida para entrada temprana.");
                    return;
                }

                int usuarioId = Convert.ToInt32(ddlUsuariosHorario.SelectedValue);
                string[] fechas = fechasRaw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                int agregadas = 0;
                foreach (string fechaTexto in fechas)
                {
                    if (!TryParseHtmlDate(fechaTexto.Trim(), out DateTime fecha))
                        continue;

                    Asistencia_DataAccess.AgregarFechaEntradaTemprana(usuarioId, fecha, Convert.ToInt32(Session["userId"]));
                    agregadas++;
                }

                if (agregadas == 0)
                {
                    MostrarMensajeAlert("No se pudo interpretar ninguna fecha seleccionada.");
                    return;
                }

                txtFechaEntradaTemprana.Text = "";
                hfFechasEntradaTemprana.Value = "";
                CargarConfiguracionUsuarioSeleccionado();
                MostrarMensajeAlert(agregadas == 1 ? "Fecha de entrada temprana agregada correctamente." : "Fechas de entrada temprana agregadas correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al agregar fecha de entrada temprana: " + ex.Message);
            }
        }
        protected void gridEntradaTemprana_RowDeleting(object sender, GridViewDeleteEventArgs e)
        {
            try
            {
                int idFecha = Convert.ToInt32(gridEntradaTemprana.DataKeys[e.RowIndex].Value);
                Asistencia_DataAccess.EliminarFechaEntradaTemprana(idFecha, Convert.ToInt32(Session["userId"]));
                CargarConfiguracionUsuarioSeleccionado();
                MostrarMensajeAlert("Fecha de entrada temprana eliminada correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al eliminar fecha de entrada temprana: " + ex.Message);
            }
        }
        protected void btnShortcutSelect_Click(object sender, EventArgs e)
        {
            int usuarioId;
            if (int.TryParse(hfShortcutUserId.Value, out usuarioId) && usuarioId > 0)
                SincronizarUsuarioSeleccionado(usuarioId);

            if (!string.IsNullOrWhiteSpace(hfShortcutTab.Value))
                hfActiveTab.Value = hfShortcutTab.Value;

            CargarResumenPersonal();
            CargarConfiguracionUsuarioSeleccionado();
            CargarHorariosUsuarioSeleccionado();
            CargarVacacionesSeleccionadas();
            CargarVestimentaSeleccionada();
            CargarMultasSeleccionadas();
            CargarFichaSeleccionada();
            CargarReportesGenerales();
        }
        private void SincronizarUsuarioSeleccionado(int usuarioId)
        {
            SeleccionarValorSiExiste(ddlPersonalUsuario, usuarioId);
            SeleccionarValorSiExiste(ddlUsuariosHorario, usuarioId);
            SeleccionarValorSiExiste(ddlVacacionesUsuario, usuarioId);
            SeleccionarValorSiExiste(ddlVestimentaUsuario, usuarioId);
            SeleccionarValorSiExiste(ddlMultasUsuario, usuarioId);
            SeleccionarValorSiExiste(ddlFichaUsuario, usuarioId);
        }
        private void SeleccionarValorSiExiste(DropDownList ddl, int usuarioId)
        {
            if (ddl == null)
                return;

            ListItem item = ddl.Items.FindByValue(usuarioId.ToString());
            if (item != null)
            {
                ddl.ClearSelection();
                item.Selected = true;
            }
        }
        protected void ddlPersonalUsuario_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarResumenPersonal();
        }
        protected void ddlVacacionesUsuario_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarVacacionesSeleccionadas();
        }
        protected void btnGuardarVacaciones_Click(object sender, EventArgs e)
        {
            try
            {
                int usuarioId = ObtenerUsuarioSeleccionado(ddlVacacionesUsuario);
                if (usuarioId <= 0)
                {
                    MostrarMensajeAlert("Seleccione un colaborador.");
                    return;
                }

                string fechasRaw = !string.IsNullOrWhiteSpace(hfFechasVacaciones.Value) ? hfFechasVacaciones.Value : txtFechaVacaciones.Text;
                if (string.IsNullOrWhiteSpace(fechasRaw))
                {
                    MostrarMensajeAlert("Seleccione al menos una fecha de vacaciones.");
                    return;
                }

                string[] fechas = fechasRaw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                int agregadas = 0;
                foreach (string fechaTexto in fechas)
                {
                    DateTime fecha;
                    if (!TryParseHtmlDate(fechaTexto.Trim(), out fecha))
                        continue;

                    Administrativo_DataAccess.AgregarVacacionUsuario(usuarioId, fecha, Convert.ToInt32(Session["userId"]));
                    agregadas++;
                }

                hfFechasVacaciones.Value = string.Empty;
                txtFechaVacaciones.Text = string.Empty;
                CargarVacacionesSeleccionadas();
                CargarResumenAdministrativoGeneral();
                CargarFichaSeleccionada();
                MostrarMensajeAlert(agregadas > 0 ? "Vacaciones registradas correctamente." : "No se pudo guardar ninguna fecha.");
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al guardar vacaciones: " + ex.Message);
            }
        }
        protected void gridVacaciones_RowDeleting(object sender, GridViewDeleteEventArgs e)
        {
            try
            {
                int idVacacion = Convert.ToInt32(gridVacaciones.DataKeys[e.RowIndex].Value);
                Administrativo_DataAccess.EliminarVacacionUsuario(idVacacion, Convert.ToInt32(Session["userId"]));
                CargarVacacionesSeleccionadas();
                CargarResumenAdministrativoGeneral();
                CargarFichaSeleccionada();
                MostrarMensajeAlert("Fecha de vacaciones eliminada correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al eliminar vacaciones: " + ex.Message);
            }
        }
        protected void ddlVestimentaUsuario_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarVestimentaSeleccionada();
        }
        protected void btnGuardarVestimenta_Click(object sender, EventArgs e)
        {
            try
            {
                int usuarioId = ObtenerUsuarioSeleccionado(ddlVestimentaUsuario);
                if (usuarioId <= 0)
                {
                    MostrarMensajeAlert("Seleccione un colaborador.");
                    return;
                }
                if (string.IsNullOrWhiteSpace(txtVestimentaObservacion.Text))
                {
                    MostrarMensajeAlert("Ingrese una observación.");
                    return;
                }

                Administrativo_DataAccess.AgregarVestimentaUsuario(usuarioId, txtVestimentaObservacion.Text.Trim(), Convert.ToInt32(Session["userId"]));
                txtVestimentaObservacion.Text = string.Empty;
                CargarVestimentaSeleccionada();
                CargarResumenAdministrativoGeneral();
                CargarFichaSeleccionada();
                CargarReportesGenerales();
                MostrarMensajeAlert("Observación de vestimenta guardada correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al guardar vestimenta: " + ex.Message);
            }
        }
        protected void gridVestimenta_RowDeleting(object sender, GridViewDeleteEventArgs e)
        {
            try
            {
                int idVestimenta = Convert.ToInt32(gridVestimenta.DataKeys[e.RowIndex].Value);
                Administrativo_DataAccess.EliminarVestimentaUsuario(idVestimenta, Convert.ToInt32(Session["userId"]));
                CargarVestimentaSeleccionada();
                CargarResumenAdministrativoGeneral();
                CargarFichaSeleccionada();
                CargarReportesGenerales();
                MostrarMensajeAlert("Observación eliminada correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al eliminar observación: " + ex.Message);
            }
        }
        protected void ddlMultasUsuario_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarMultasSeleccionadas();
        }
        protected void btnGuardarMulta_Click(object sender, EventArgs e)
        {
            try
            {
                int usuarioId = ObtenerUsuarioSeleccionado(ddlMultasUsuario);
                if (usuarioId <= 0)
                {
                    MostrarMensajeAlert("Seleccione un colaborador.");
                    return;
                }

                DateTime fecha;
                if (!TryParseHtmlDate(txtFechaMulta.Text, out fecha))
                {
                    MostrarMensajeAlert("La fecha de la multa no es válida.");
                    return;
                }

                decimal monto;
                decimal? valor = null;
                if (!string.IsNullOrWhiteSpace(txtValorMulta.Text))
                {
                    if (!decimal.TryParse(txtValorMulta.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out monto) &&
                        !decimal.TryParse(txtValorMulta.Text, NumberStyles.Any, new CultureInfo("es-EC"), out monto))
                    {
                        MostrarMensajeAlert("El valor de la multa no es válido.");
                        return;
                    }
                    valor = monto;
                }

                Administrativo_DataAccess.AgregarMultaUsuario(usuarioId, fecha, valor, txtObservacionMulta.Text.Trim(), Convert.ToInt32(Session["userId"]));
                txtValorMulta.Text = string.Empty;
                txtObservacionMulta.Text = string.Empty;
                CargarMultasSeleccionadas();
                CargarResumenAdministrativoGeneral();
                CargarFichaSeleccionada();
                CargarReportesGenerales();
                MostrarMensajeAlert("Multa registrada correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al guardar multa: " + ex.Message);
            }
        }
        protected void gridMultas_RowDeleting(object sender, GridViewDeleteEventArgs e)
        {
            try
            {
                int idMulta = Convert.ToInt32(gridMultas.DataKeys[e.RowIndex].Value);
                Administrativo_DataAccess.EliminarMultaUsuario(idMulta, Convert.ToInt32(Session["userId"]));
                CargarMultasSeleccionadas();
                CargarResumenAdministrativoGeneral();
                CargarFichaSeleccionada();
                CargarReportesGenerales();
                MostrarMensajeAlert("Multa eliminada correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al eliminar multa: " + ex.Message);
            }
        }
        protected void ddlFichaUsuario_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarFichaSeleccionada();
        }
        protected void btnGuardarFicha_Click(object sender, EventArgs e)
        {
            try
            {
                int usuarioId = ObtenerUsuarioSeleccionado(ddlFichaUsuario);
                if (usuarioId <= 0)
                {
                    MostrarMensajeAlert("Seleccione un colaborador.");
                    return;
                }

                DateTime fechaIngreso;
                DateTime? fecha = TryParseHtmlDate(txtFichaFechaIngreso.Text, out fechaIngreso) ? fechaIngreso : (DateTime?)null;

                Administrativo_DataAccess.GuardarFichaPersonal(
                    usuarioId,
                    txtFichaArea.Text.Trim(),
                    txtFichaCargo.Text.Trim(),
                    txtFichaJefe.Text.Trim(),
                    txtFichaCorreoCorporativo.Text.Trim(),
                    txtFichaTelefono.Text.Trim(),
                    txtFichaCelular.Text.Trim(),
                    txtFichaTipoContrato.Text.Trim(),
                    fecha,
                    txtFichaObservaciones.Text.Trim(),
                    Convert.ToInt32(Session["userId"]));

                CargarFichaSeleccionada();
                CargarResumenPersonal();
                MostrarMensajeAlert("Ficha personal guardada correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensajeAlert("Error al guardar ficha personal: " + ex.Message);
            }
        }
        protected void btnActualizarReportesGenerales_Click(object sender, EventArgs e)
        {
            CargarResumenAdministrativoGeneral();
            CargarReportesGenerales();
        }
        private void MostrarMensajeAlert(string mensaje)
        {
            string cleanMsg = mensaje.Replace("'", "\\'").Replace("\n", "\\n").Replace("\r", "");
            ScriptManager.RegisterStartupScript(this, GetType(), "Alert", $"alert('{cleanMsg}');", true);
        }
    }
}
