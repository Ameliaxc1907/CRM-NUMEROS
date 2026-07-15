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


        private bool esPostbackLigero;


        private bool resumenAdministrativoCargado;


        private DataTable usuariosAdministrativos;


        private readonly Dictionary<string, string> fichaActual = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);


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





        private sealed class ResumenVacacionesCalculado


        {


            public DateTime? FechaIngreso { get; set; }


            public DateTime? PeriodoInicio { get; set; }


            public DateTime? PeriodoFin { get; set; }


            public decimal DiasDisponiblesPeriodo { get; set; }


            public decimal DiasTomadosPeriodo { get; set; }


            public decimal SaldoAcumulado { get; set; }


        }





        // Propiedades públicas para enlazar en la interfaz (Estadísticas Hoy)


        public int IndTrabajando { get; set; }


        public int IndAlmuerzo { get; set; }


        public int IndPermiso { get; set; }


        public int IndVisita { get; set; }


        public int IndAusente { get; set; }


        public int TotalPersonalActivo { get; set; }


        public int TotalSolicitudesPendientes { get; set; }

        public int TotalSolicitudesEmpleadoPendientes { get; set; }

        public int TotalAusenciasAutomaticasPendientes { get; set; }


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


        public string ChartEstadoPersonalLabelsJson { get; set; }


        public string ChartEstadoPersonalDataJson { get; set; }


        public string ChartRadarOperativoLabelsJson { get; set; }


        public string ChartRadarOperativoDataJson { get; set; }


        public string ChartSolicitudesTipoLabelsJson { get; set; }


        public string ChartSolicitudesTipoDataJson { get; set; }


        public string ChartIncidenciasLabelsJson { get; set; }


        public string ChartIncidenciasDataJson { get; set; }


        public string ChartMarcacionesDiaLabelsJson { get; set; }


        public string ChartMarcacionesDiaDataJson { get; set; }


        public string ChartAusenciasLabelsJson { get; set; }


        public string ChartAusenciasDataJson { get; set; }


        public string ChartHorasExtraLabelsJson { get; set; }


        public string ChartHorasExtraDataJson { get; set; }


        public string ChartAtrasosLabelsJson { get; set; }


        public string ChartAtrasosDataJson { get; set; }


        public string ChartMultasLabelsJson { get; set; }


        public string ChartMultasDataJson { get; set; }


        public string ChartMensajesLabelsJson { get; set; }


        public string ChartMensajesDataJson { get; set; }


        public int DashboardTimbraronEntrada { get; set; }


        public int DashboardSinTimbrarEntrada { get; set; }


        public int DashboardPersonasConHorasExtra { get; set; }


        public int DashboardPersonasConAtraso { get; set; }


        public int DashboardPersonasConMulta { get; set; }


        public int DashboardMensajesPendientesTotal { get; set; }


        public int DashboardVacacionesActivas { get; set; }


        public int DashboardRepososPendientes { get; set; }


        public int DashboardMayorAtrasoMin { get; set; }


        public int DashboardEventosProximosTotal { get; set; }


        public string DashboardHorasExtraResumenHtml { get; set; }


        public string DashboardAtrasosResumenHtml { get; set; }


        public string DashboardMultasResumenHtml { get; set; }


        public string DashboardMensajesResumenHtml { get; set; }


        public string DashboardResumenOperativoHtml { get; set; }


        public string DashboardResumenNominaHtml { get; set; }


        public string DashboardAlertasHtml { get; set; }


        public string DashboardEventosHtml { get; set; }


        public string DashboardHorariosResumenHtml { get; set; }


        public string DashboardVacacionesResumenHtml { get; set; }


        public string DashboardTopAtrasosHtml { get; set; }


        public string DashboardTopActivosHtml { get; set; }


        public string DashboardTopHorasExtraHtml { get; set; }


        public string DashboardTopPermisosHtml { get; set; }


        public string DashboardCentroAlertasHtml { get; set; }


        public string DashboardMarcacionesDiariasHtml { get; set; }


        public string DashboardEstadoAusenciasHtml { get; set; }


        public string DashboardHorasExtraColaboradoresHtml { get; set; }


        public string DashboardAtrasosDiariosHtml { get; set; }


        public string DashboardMultasColaboradoresHtml { get; set; }


        public string DashboardMensajesPendientesHtml { get; set; }


        public decimal RolPagosTotalIngresos { get; set; }


        public decimal RolPagosTotalEgresos { get; set; }


        public decimal RolPagosTotalRecibir { get; set; }


        public decimal RolPagosTotalMultas { get; set; }


        public decimal RolPagosTotalIess { get; set; }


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


                DateTime primerDiaMes = new DateTime(hoy.Year, hoy.Month, 1);

                DateTime ultimoDiaMes = new DateTime(hoy.Year, hoy.Month, DateTime.DaysInMonth(hoy.Year, hoy.Month));


                txtFechaInicioGerencial.Text = primerDiaMes.ToString("yyyy-MM-dd");


                txtFechaFinGerencial.Text = hoy.ToString("yyyy-MM-dd");


                txtFechaInicioRolPagos.Text = primerDiaMes.ToString("yyyy-MM-dd");


                txtFechaFinRolPagos.Text = ultimoDiaMes.ToString("yyyy-MM-dd");


                hfActiveTab.Value = "tab-personal";


                hfHorariosTab.Value = "horarios-diario";


                CargarDatosDashboard();

                AplicarHorarioPredeterminado();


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


                CargarDiasFinSemanaGlobal();


                CargarVacacionesSeleccionadas();


                CargarVestimentaSeleccionada();


                CargarEventosAdministrativos();


                CargarFichaSeleccionada();

                CargarRolPagos(false);





                if (usuariosAdministrativos == null)


                    CargarUsuariosDropDown();





                CargarRolPagoEditor();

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


        private decimal? TryParseDecimalFlexible(string valor)


        {


            if (string.IsNullOrWhiteSpace(valor))


                return null;





            if (decimal.TryParse(valor.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal numero) ||


                decimal.TryParse(valor.Trim(), NumberStyles.Any, new CultureInfo("es-EC"), out numero))


            {


                return numero;


            }





            return null;


        }


        private int? TryParseIntFlexible(string valor)


        {


            if (string.IsNullOrWhiteSpace(valor))


                return null;





            if (int.TryParse(valor.Trim(), out int numero))


                return numero;





            decimal? decimalNumero = TryParseDecimalFlexible(valor);


            return decimalNumero.HasValue ? Convert.ToInt32(decimal.Truncate(decimalNumero.Value)) : (int?)null;


        }


        private string ObtenerValorFormulario(string clave, string valorActual = "")


        {


            string valorPost = Request.Form[clave];


            return valorPost ?? valorActual ?? string.Empty;


        }


        private bool ObtenerCheckFormulario(string clave, bool valorActual = false)


        {


            string valorPost = Request.Form[clave];


            if (valorPost != null)


                return valorPost == "1" || valorPost.Equals("true", StringComparison.OrdinalIgnoreCase) || valorPost.Equals("on", StringComparison.OrdinalIgnoreCase);





            return valorActual;


        }


        private string AtributoChecked(bool marcado)


        {


            return marcado ? " checked=\"checked\"" : string.Empty;


        }


        private string AtributoSelected(bool seleccionado)


        {


            return seleccionado ? " selected=\"selected\"" : string.Empty;


        }


        private string ValorFichaActual(string clave)


        {


            return fichaActual.ContainsKey(clave) ? fichaActual[clave] : string.Empty;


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


            CargarUsuariosDropDown();


            CargarSolicitudesPendientes();


            CargarIndicadoresHoy();

            CargarResumenAdministrativoGeneral();


            ConstruirMenusModulos();


            CargarResumenPersonal();


            CargarHistorialAuditoria();


            CargarReporteActual();


            CargarDiasFinSemanaGlobal();


            CargarConfiguracionUsuarioSeleccionado();


            CargarHorariosUsuarioSeleccionado();


            CargarParametrosGlobales();


            CargarVacacionesSeleccionadas();


            CargarVestimentaSeleccionada();


            CargarEventosAdministrativos();


            CargarMultasSeleccionadas();


            CargarFichaSeleccionada();


            CargarReportesGenerales();


        }


        private void CargarSolicitudesPendientes()


        {


            try


            {


                DataTable dt = Asistencia_DataAccess.ObtenerSolicitudesPendientes();
                DataTable dtSolicitudesEmpleado = FiltrarSolicitudesPendientes(dt, false);
                DataTable dtAusenciasAutomaticas = FiltrarSolicitudesPendientes(dt, true);
                CargarFiltroTipoSolicitudes(dtSolicitudesEmpleado);
                DataTable dtSolicitudesFiltradas = FiltrarSolicitudesPorTipo(dtSolicitudesEmpleado, ddlTipoSolicitud.SelectedValue);

                AjustarPaginacionGrid(gridSolicitudes, dtSolicitudesFiltradas.Rows.Count);
                AjustarPaginacionGrid(gridAusenciasAutomaticas, dtAusenciasAutomaticas.Rows.Count);

                gridSolicitudes.DataSource = dtSolicitudesFiltradas;
                gridSolicitudes.DataBind();

                gridAusenciasAutomaticas.DataSource = dtAusenciasAutomaticas;
                gridAusenciasAutomaticas.DataBind();

                TotalSolicitudesPendientes = dt.Rows.Count;
                TotalSolicitudesEmpleadoPendientes = dtSolicitudesEmpleado.Rows.Count;
                TotalAusenciasAutomaticasPendientes = dtAusenciasAutomaticas.Rows.Count;
                lblSolicitudesCount.Text = dtSolicitudesFiltradas.Rows.Count.ToString();


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al cargar solicitudes: " + ex.Message);


            }


        }

        private static DataTable FiltrarSolicitudesPendientes(DataTable origen, bool soloAusenciasAutomaticas)


        {


            DataTable resultado = origen != null ? origen.Clone() : new DataTable();


            if (origen == null)


                return resultado;


            foreach (DataRow row in origen.Rows)


            {


                bool esAusenciaAutomatica = EsAusenciaAutomatica(row);


                if (soloAusenciasAutomaticas == esAusenciaAutomatica)


                    resultado.ImportRow(row);


            }


            return resultado;


        }

        private static bool EsAusenciaAutomatica(DataRow row)


        {


            return string.Equals(Convert.ToString(row["SubTipo"]), "INACTIVIDAD_AUTO", StringComparison.OrdinalIgnoreCase);


        }

        private static void AjustarPaginacionGrid(GridView grid, int totalFilas)


        {


            if (grid == null)


                return;


            int totalPaginas = totalFilas == 0 ? 1 : (int)Math.Ceiling((double)totalFilas / grid.PageSize);


            if (grid.PageIndex >= totalPaginas)


                grid.PageIndex = Math.Max(0, totalPaginas - 1);


        }


        private void CargarIndicadoresHoy()


        {


            try


            {


                int usuarioId = ObtenerUsuarioDashboardSeleccionado();
                var ind = Asistencia_DataAccess.ObtenerIndicadoresPersonal(usuarioId > 0 ? (int?)usuarioId : null);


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


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al cargar historial de auditoría: " + ex.Message);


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


                cmd.CommandTimeout = 120;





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


        protected void gridSolicitudes_PageIndexChanging(object sender, GridViewPageEventArgs e)


        {


            GridView grid = sender as GridView;


            if (grid != null)


                grid.PageIndex = e.NewPageIndex;


            CargarSolicitudesPendientes();


        }


        protected void ddlTipoSolicitud_SelectedIndexChanged(object sender, EventArgs e)


        {


            gridSolicitudes.PageIndex = 0;


            CargarSolicitudesPendientes();


        }


        protected void btnPostAprobar_Click(object sender, EventArgs e)


        {


            try


            {


                esPostbackLigero = true;


                if (string.IsNullOrWhiteSpace(hfSelectedNovedadId.Value))


                {


                    MostrarMensajeAlert("No se encontróó la solicitud seleccionada.");


                    return;


                }





                int novedadId = Convert.ToInt32(hfSelectedNovedadId.Value);


                int minutosAprobados = Convert.ToInt32(hfAprobacionMinutos.Value);


                string comentario = hfAprobacionComentario.Value;


                int aprobadorId = Convert.ToInt32(Session["UsuarioID"] ?? Session["userId"] ?? 0);


                if (aprobadorId <= 0)


                {


                    MostrarMensajeAlert("Tu sesi\u00F3n administrativa no es v\u00E1lida. Vuelve a iniciar sesi\u00F3n.");


                    return;


                }





                bool ok = Asistencia_DataAccess.ProcesarSolicitud(novedadId, "APROBADO", aprobadorId, minutosAprobados, comentario);


                if (ok)


                {


                    MostrarMensajeAlert("La solicitud ha sido APROBADA y registrada en auditoría.");


                    CargarSolicitudesPendientes();


                    CargarHistorialAuditoria();





                    string script = "document.getElementById('hfActiveTab').value = 'tab-horarios'; " +


                                    "switchTab('tab-horarios'); switchHorarioTab('horarios-diario');";


                    ScriptManager.RegisterStartupScript(this, GetType(), "ReloadTabHorarios", script, true);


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


                esPostbackLigero = true;


                if (string.IsNullOrWhiteSpace(hfSelectedNovedadId.Value))


                {


                    MostrarMensajeAlert("No se encontróó la solicitud seleccionada.");


                    return;


                }





                int novedadId = Convert.ToInt32(hfSelectedNovedadId.Value);


                string motivo = hfRechazoMotivo.Value;


                string valorMultaTexto = Request.Form[hfRechazoValorMulta.UniqueID] ?? hfRechazoValorMulta.Value;


                int aprobadorId = Convert.ToInt32(Session["UsuarioID"] ?? Session["userId"] ?? 0);


                if (aprobadorId <= 0)


                {


                    MostrarMensajeAlert("Tu sesión administrativa no es válida. Vuelve a iniciar sesión.");


                    return;


                }





                decimal? valorMultaEditado = null;


                if (!string.IsNullOrWhiteSpace(valorMultaTexto))


                {


                    valorMultaEditado = TryParseDecimalFlexible(valorMultaTexto);


                    if (!valorMultaEditado.HasValue || valorMultaEditado.Value < 0)


                    {


                        MostrarMensajeAlert("El valor de la multa no es v\u00E1lido.");


                        return;


                    }


                }





                DataTable dtSolicitud = Asistencia_DataAccess.ObtenerSolicitudDetalle(novedadId);


                bool ok = Asistencia_DataAccess.ProcesarSolicitud(novedadId, "RECHAZADO", aprobadorId, 0, motivo);


                if (ok)


                {


                    decimal multaCalculada = 0m;


                    int usuarioIdSolicitud = 0;


                    if (dtSolicitud.Rows.Count > 0)


                    {


                        DataRow solicitud = dtSolicitud.Rows[0];


                        int usuarioId = solicitud["UsuarioId"] != DBNull.Value ? Convert.ToInt32(solicitud["UsuarioId"]) : 0;


                        usuarioIdSolicitud = usuarioId;


                        if (usuarioId > 0)


                        {


                            DateTime fechaMulta = solicitud["FechaInicio"] != DBNull.Value


                                ? Convert.ToDateTime(solicitud["FechaInicio"]).Date


                                : Asistencia_DataAccess.ObtenerHoyEcuador().Date;


                            string tipoSolicitud = Convert.ToString(solicitud["SubTipo"]);


                            string observacionMulta = "Multa por rechazo de solicitud";


                            if (!string.IsNullOrWhiteSpace(tipoSolicitud))


                                observacionMulta += " " + tipoSolicitud.Trim();


                            if (!string.IsNullOrWhiteSpace(motivo))


                                observacionMulta += ". " + motivo.Trim();





                            multaCalculada = valorMultaEditado ?? CalcularMultaPorSolicitudRechazada(solicitud, usuarioId);


                            if (multaCalculada > 0)


                                Administrativo_DataAccess.AgregarMultaUsuario(usuarioId, fechaMulta, multaCalculada, observacionMulta, aprobadorId);


                        }


                    }





                    if (usuarioIdSolicitud > 0)


                        SincronizarUsuarioSeleccionado(usuarioIdSolicitud);





                    MostrarMensajeAlert(multaCalculada > 0


                        ? "La solicitud ha sido RECHAZADA. Se registr\u00F3 una multa de " + multaCalculada.ToString("0.00", CultureInfo.InvariantCulture) + "."


                        : "La solicitud ha sido RECHAZADA.");


                    CargarSolicitudesPendientes();


                    CargarHistorialAuditoria();


                    CargarReporteActual();


                    CargarMultasSeleccionadas();


                    CargarResumenAdministrativoGeneral();


                    CargarFichaSeleccionada();


                    CargarReportesGenerales();





                    string script = "document.getElementById('hfActiveTab').value = 'tab-horarios'; " +


                                    "switchTab('tab-horarios'); switchHorarioTab('horarios-diario');";


                    ScriptManager.RegisterStartupScript(this, GetType(), "ReloadTabHorarios", script, true);


                }


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al procesar rechazo: " + ex.Message);


            }


        }


        private void RecargarDespuesProcesarSolicitud()


        {


            CargarSolicitudesPendientes();


            CargarHistorialAuditoria();


            CargarReporteActual();


        }


        protected void gridSolicitudes_RowCommand(object sender, GridViewCommandEventArgs e)


        {


            if (e.CommandName == "AprobarRapido" || e.CommandName == "RechazarRapido")


            {


                try


                {


                    esPostbackLigero = true;


                    GridView grid = sender as GridView;


                    if (grid == null)


                        return;


                    int rowIndex = Convert.ToInt32(e.CommandArgument);


                    int novedadId = Convert.ToInt32(grid.DataKeys[rowIndex].Values["IdNovedad"]);


                    int minutos = grid.DataKeys[rowIndex].Values["MinutosSolicitados"] != DBNull.Value


                                    ? Convert.ToInt32(grid.DataKeys[rowIndex].Values["MinutosSolicitados"])


                                    : 0;





                    int aprobadorId = Convert.ToInt32(Session["UsuarioID"] ?? Session["userId"] ?? 0);


                    if (aprobadorId <= 0)


                    {


                        MostrarMensajeAlert("Tu sesión administrativa no es válida. Vuelve a iniciar sesión.");


                        return;


                    }





                    if (e.CommandName == "AprobarRapido")


                    {


                        bool ok = Asistencia_DataAccess.ProcesarSolicitud(novedadId, "APROBADO", aprobadorId, minutos, "Aprobado rápidamente desde panel de solicitudes");


                        if (ok) MostrarMensajeAlert("La solicitud ha sido APROBADA exitosamente.");


                    }


                    else if (e.CommandName == "RechazarRapido")


                    {


                        bool ok = Asistencia_DataAccess.ProcesarSolicitud(novedadId, "RECHAZADO", aprobadorId, 0, "Rechazado rápidamente desde panel de solicitudes");


                        if (ok) MostrarMensajeAlert("La solicitud ha sido RECHAZADA.");


                    }





                    CargarSolicitudesPendientes();


                    CargarHistorialAuditoria();


                    CargarReporteActual();





                    string script = "document.getElementById('hfActiveTab').value = 'tab-horarios'; " +


                                    "switchTab('tab-horarios'); switchHorarioTab('horarios-diario');";


                    ScriptManager.RegisterStartupScript(this, GetType(), "ReloadTabHorarios", script, true);


                }


                catch (Exception ex)


                {


                    MostrarMensajeAlert("Error al procesar la acción: " + ex.Message);


                }


            }


        }


        protected void gridSolicitudes_RowDataBound(object sender, GridViewRowEventArgs e)


        {


            if (e.Row.RowType != DataControlRowType.DataRow)


                return;





            Button btnRechazar = e.Row.FindControl("btnRechazarDirecto") as Button;


            if (btnRechazar == null)


                return;





            int novedadId = DataBinder.Eval(e.Row.DataItem, "IdNovedad") != DBNull.Value


                ? Convert.ToInt32(DataBinder.Eval(e.Row.DataItem, "IdNovedad"))


                : 0;


            int usuarioId = DataBinder.Eval(e.Row.DataItem, "UsuarioId") != DBNull.Value


                ? Convert.ToInt32(DataBinder.Eval(e.Row.DataItem, "UsuarioId"))


                : 0;


            int minutosSolicitados = DataBinder.Eval(e.Row.DataItem, "MinutosSolicitados") != DBNull.Value


                ? Convert.ToInt32(DataBinder.Eval(e.Row.DataItem, "MinutosSolicitados"))


                : 0;


            string nombreUsuario = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "NombreUsuario"));


            string nombreEscapado = HttpUtility.JavaScriptStringEncode(nombreUsuario ?? string.Empty);


            string multaCalculada = CalcularMultaPorMinutos(usuarioId, minutosSolicitados).ToString("0.00", CultureInfo.InvariantCulture);





            btnRechazar.UseSubmitBehavior = false;


            btnRechazar.OnClientClick = "abrirModalRechazo(" + novedadId.ToString(CultureInfo.InvariantCulture) + ", '" + nombreEscapado + "', " + minutosSolicitados.ToString(CultureInfo.InvariantCulture) + ", '" + multaCalculada + "'); return false;";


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


                    documento.SetCellValue(fila, 1, "No se encontróaron registros para los filtros seleccionados.");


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





                int totalColumnas = esDiario ? 15 : 12;


                documento.MergeWorksheetCells(1, 1, 1, totalColumnas);


                documento.MergeWorksheetCells(2, 1, 2, totalColumnas);


                documento.MergeWorksheetCells(3, 1, 3, totalColumnas);


                documento.SetCellStyle("A1", ObtenerColumnaExcel(totalColumnas) + "1", CrearEstiloTituloExcel(documento, "#0E6687", 16));


                documento.SetCellStyle("A2", ObtenerColumnaExcel(totalColumnas) + "2", CrearEstiloTextoSuaveExcel(documento));


                documento.SetCellStyle("A3", ObtenerColumnaExcel(totalColumnas) + "3", CrearEstiloEtiquetaResaltadaExcel(documento));





                string[] columnas = esDiario


                    ? new[] { "NombreUsuario", "Fecha", "HoraEntrada", "HoraSalidaAlmuerzo", "HoraEntradaAlmuerzo", "HoraSalida", "MinutosAlmuerzo", "MinutosTrabajados", "MinutosConcedidos", "MinutosUtilizados", "MinutosDiferencia", "JustificacionesPendientes", "JustificacionesAprobadas", "AusenciasLaborales", "AusenciasAutomaticas" }


                    : new[] { "NombreUsuario", "DiasLaborados", "HorasTrabajadas", "NumeroPermisos", "HorasAutorizadas", "AusenciasLaborales", "AusenciasDetectadas", "MinutosConcedidos", "MinutosUtilizados", "DiferenciaAcumulada", "JustificacionesPendientes", "JustificacionesAprobadas" };


                string[] encabezados = esDiario


                    ? new[] { "Colaborador", "Fecha", "Ingreso", "Sal. almuerzo", "Reg. almuerzo", "Salida", "Almuerzo", "Total laborado", "Min. concedidos", "Min. utilizados", "Diferencia", "Just. pendientes", "Just. aprobadas", "Aus. laborales", "Aus. automáticas" }


                    : new[] { "Colaborador", "Días laborados", "Horas trabajadas", "Permisos aprobados", "Horas autorizadas", "Aus. laborales", "Aus. detectadas", "Min. concedidos", "Min. utilizados", "Diferencia acumulada", "Just. pendientes", "Just. aprobadas" };


                double[] anchos = esDiario


                    ? new[] { 28d, 14d, 12d, 15d, 15d, 12d, 12d, 14d, 14d, 14d, 12d, 12d, 12d, 12d, 14d }


                    : new[] { 28d, 14d, 15d, 16d, 16d, 14d, 15d, 14d, 14d, 16d, 12d, 12d };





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


                html.Append("<div class='pdf-empty'>No se encontróaron registros para los filtros seleccionados.</div>");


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


                BindCheckBoxListPreservando(cblHorarioUsuarios, fuente, "NombreCompleto", "usu_secuencial");


                BindDropDownPreservando(ddlPersonalUsuario, fuente, "NombreCompleto", "usu_secuencial", false);


                BindDropDownPreservando(ddlVacacionesUsuario, fuente, "NombreCompleto", "usu_secuencial", false);


                BindCheckBoxListPreservando(cblVestimentaUsuarios, fuente, "NombreCompleto", "usu_secuencial");


                BindDropDownPreservando(ddlMultasUsuario, fuente, "NombreCompleto", "usu_secuencial", false);


                BindDropDownPreservando(ddlFichaUsuario, fuente, "NombreCompleto", "usu_secuencial", false);


                BindDropDownPreservando(ddlRolPagoUsuario, fuente, "NombreCompleto", "usu_secuencial", false);


                BindDropDownPreservando(ddlAuditoriaUsuario, fuente, "NombreCompleto", "usu_secuencial", true);


                BindDropDownPreservando(ddlDashboardUsuario, fuente, "NombreCompleto", "usu_secuencial", true, false);


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al cargar usuarios: " + ex.Message);


            }


        }


        private void BindDropDownPreservando(DropDownList ddl, DataTable fuente, string textField, string valueField, bool incluirTodos, bool seleccionarPrimeroPorDefecto = true)


        {


            string seleccionado = ddl.SelectedValue;


            if (string.IsNullOrEmpty(seleccionado) && Page.IsPostBack)


                seleccionado = Request.Form[ddl.UniqueID];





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





            if (seleccionarPrimeroPorDefecto && ddl.Items.Count > (incluirTodos ? 1 : 0))


            {


                ddl.SelectedIndex = incluirTodos ? 1 : 0;


            }


            else if (incluirTodos && ddl.Items.Count > 0)


            {


                ddl.SelectedIndex = 0;


            }


        }


        private void BindCheckBoxListPreservando(CheckBoxList cbl, DataTable fuente, string textField, string valueField)


        {


            List<string> seleccionados = cbl.Items.Cast<ListItem>()


                .Where(item => item.Selected)


                .Select(item => item.Value)


                .ToList();





            cbl.Items.Clear();


            cbl.DataSource = fuente;


            cbl.DataTextField = textField;


            cbl.DataValueField = valueField;


            cbl.DataBind();





            if (seleccionados.Count == 0)


                return;





            foreach (ListItem item in cbl.Items)


            {


                item.Selected = seleccionados.Contains(item.Value);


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


            HashSet<int> usuariosAgregados = new HashSet<int>();


            foreach (DirectorioPersona persona in ObtenerDirectorioBase())


            {


                DataRow usuario = BuscarUsuarioPorReferencia(activos, persona);


                if (usuario == null)


                    continue;


                int usuarioId = Convert.ToInt32(usuario["usu_secuencial"]);


                if (usuariosAgregados.Contains(usuarioId))


                    continue;


                DataRow row = dt.NewRow();


                row["usu_secuencial"] = usuarioId;


                row["NombreCompleto"] = string.IsNullOrWhiteSpace(persona.NombreMostrar)


                    ? Convert.ToString(usuario["NombreCompleto"])


                    : persona.NombreMostrar;


                row["usu_userName"] = Convert.ToString(usuario["usu_userName"]);


                row["Area"] = persona.Area;


                row["Alias"] = persona.Alias;


                dt.Rows.Add(row);


                usuariosAgregados.Add(usuarioId);


            }


            foreach (DataRow usuario in activos.Rows)


            {


                int usuarioId = Convert.ToInt32(usuario["usu_secuencial"]);


                if (usuariosAgregados.Contains(usuarioId))


                    continue;


                DataRow row = dt.NewRow();


                row["usu_secuencial"] = usuarioId;


                row["NombreCompleto"] = Convert.ToString(usuario["NombreCompleto"]);


                row["usu_userName"] = Convert.ToString(usuario["usu_userName"]);


                row["Area"] = "Otros colaboradores";


                row["Alias"] = Convert.ToString(usuario["NombreCompleto"]);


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


                new DirectorioPersona { Area = "Comercial", Alias = "Erick", UsernameObjetivo = "COORDINADORC", NombreObjetivo = "E CEDEÃ‘O" },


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


            litMenuVacaciones.Text = RenderizarMenuPersonas("tab-vacaciones", directorio, false);


            litMenuMultas.Text = RenderizarMenuPersonas("tab-multas", directorio, false);


            litMenuFicha.Text = RenderizarMenuPersonas("tab-ficha", directorio, false);


            litMenuHorarios.Text = RenderizarMenuHorarios();


        }


        private List<DirectorioPersona> ObtenerDirectorioResuelto()


        {


            List<DirectorioPersona> resultado = new List<DirectorioPersona>();


            DataTable fuente = usuariosAdministrativos;


            if (fuente != null && fuente.Rows.Count > 0)


            {


                foreach (DataRow row in fuente.Rows)


                {


                    resultado.Add(new DirectorioPersona


                    {


                        Area = Convert.ToString(row["Area"]),


                        Alias = Convert.ToString(row["Alias"]),


                        UsuarioId = Convert.ToInt32(row["usu_secuencial"]),


                        NombreCompleto = Convert.ToString(row["NombreCompleto"])


                    });


                }


                return resultado;


            }


            foreach (DirectorioPersona baseItem in ObtenerDirectorioBase())


            {


                resultado.Add(new DirectorioPersona


                {


                    Area = baseItem.Area,


                    Alias = baseItem.Alias,


                    UsuarioId = 0,


                    NombreCompleto = string.IsNullOrWhiteSpace(baseItem.NombreMostrar) ? baseItem.Alias : baseItem.NombreMostrar


                });


            }


            return resultado;


        }

        private void CargarFiltroTipoSolicitudes(DataTable solicitudes)


        {


            string seleccionado = ddlTipoSolicitud.SelectedValue;


            if (string.IsNullOrEmpty(seleccionado) && Page.IsPostBack)


                seleccionado = Request.Form[ddlTipoSolicitud.UniqueID];


            ddlTipoSolicitud.Items.Clear();
            ddlTipoSolicitud.Items.Add(new ListItem("Atraso entrada", "ATRASO_ENTRADA"));
            ddlTipoSolicitud.Items.Add(new ListItem("Todos los tipos", ""));


            if (solicitudes != null)


            {


                foreach (string tipo in solicitudes.AsEnumerable()
                    .Select(r => Convert.ToString(r["SubTipo"]).Trim())
                    .Where(tipo => !string.IsNullOrEmpty(tipo) && !string.Equals(tipo, "ATRASO_ENTRADA", StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(tipo => tipo))


                {


                    ddlTipoSolicitud.Items.Add(new ListItem(FormatearTipoSolicitud(tipo), tipo));


                }


            }


            ListItem itemSeleccionado = ddlTipoSolicitud.Items.FindByValue(string.IsNullOrEmpty(seleccionado) && !Page.IsPostBack ? "ATRASO_ENTRADA" : seleccionado);


            ddlTipoSolicitud.ClearSelection();


            (itemSeleccionado ?? ddlTipoSolicitud.Items.FindByValue("ATRASO_ENTRADA")).Selected = true;


        }


        private static DataTable FiltrarSolicitudesPorTipo(DataTable origen, string tipo)


        {


            if (origen == null || string.IsNullOrWhiteSpace(tipo))


                return origen ?? new DataTable();


            DataTable resultado = origen.Clone();


            foreach (DataRow row in origen.Rows)


            {


                if (string.Equals(Convert.ToString(row["SubTipo"]), tipo, StringComparison.OrdinalIgnoreCase))


                    resultado.ImportRow(row);


            }


            return resultado;


        }


        private static string FormatearTipoSolicitud(string tipo)


        {


            return CultureInfo.CurrentCulture.TextInfo.ToTitleCase((tipo ?? string.Empty).Replace("_", " ").ToLower());


        }

        private int ObtenerUsuarioDashboardSeleccionado()


        {


            int usuarioId;


            return int.TryParse(ddlDashboardUsuario.SelectedValue, out usuarioId) && usuarioId > 0


                ? usuarioId


                : 0;


        }


        private static DataTable FiltrarPorUsuario(DataTable origen, int usuarioId)


        {


            if (origen == null || usuarioId <= 0 || !origen.Columns.Contains("UsuarioId"))


                return origen ?? new DataTable();


            DataTable resultado = origen.Clone();


            foreach (DataRow row in origen.Rows)


            {


                if (row["UsuarioId"] != DBNull.Value && Convert.ToInt32(row["UsuarioId"]) == usuarioId)


                    resultado.ImportRow(row);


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


        private string RenderizarBadgePendientesHorarios()


        {


            int total = TotalSolicitudesEmpleadoPendientes + TotalAusenciasAutomaticasPendientes;


            if (total <= 0)


                return string.Empty;




            return "<span class='nav-alert-badge' title='Solicitudes o ausencias pendientes por aprobar/rechazar'>"


                + total.ToString(CultureInfo.InvariantCulture)


                + "</span>";


        }


        private string RenderizarMenuHorarios()


        {


            return string.Join(string.Empty, new[]


            {


                "<div class='module-menu-group'>",


                "<span class='module-menu-title'>Accesos rápidos</span>",


                "<button type='button' class='module-menu-link module-menu-link-alert' onclick=\"seleccionarHorarioSubtab('horarios-diario'); return false;\"><span>Control diario</span>" + RenderizarBadgePendientesHorarios() + "</button>",


                "<button type='button' class='module-menu-link' onclick=\"seleccionarHorarioSubtab('horarios-reportes'); return false;\">Reportes de horarios</button>",


                "<button type='button' class='module-menu-link' onclick=\"seleccionarHorarioSubtab('horarios-auditoria'); return false;\">Auditoría</button>",


                "<button type='button' class='module-menu-link' onclick=\"seleccionarHorarioSubtab('horarios-config'); return false;\">Horario regular y especial</button>",


                "<button type='button' class='module-menu-link' onclick=\"switchTab('tab-parametros'); return false;\">Parámetros globales</button>",


                "<button type='button' class='module-menu-link' onclick=\"switchTab('tab-gerencial'); return false;\">Dashboard gerencial</button>",


                "</div>"


            });


        }


        private void CargarResumenAdministrativoGeneral()


        {


            if (resumenAdministrativoCargado)


                return;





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


                int usuarioDashboard = ObtenerUsuarioDashboardSeleccionado();


                foreach (DirectorioPersona persona in ObtenerDirectorioResuelto())


                {


                    if (usuarioDashboard > 0 && persona.UsuarioId != usuarioDashboard)


                        continue;


                    if (!areas.ContainsKey(persona.Area))


                        areas[persona.Area] = 0;


                    if (persona.UsuarioId > 0)


                        areas[persona.Area]++;


                }





                if (areas.Values.Sum() == 0)


                {


                    foreach (DirectorioPersona persona in ObtenerDirectorioBase())


                    {


                        if (usuarioDashboard > 0 && persona.UsuarioId != usuarioDashboard)


                            continue;


                        if (!areas.ContainsKey(persona.Area))


                            areas[persona.Area] = 0;


                        areas[persona.Area]++;


                    }


                }





                ChartAreasLabelsJson = serializer.Serialize(areas.Keys.ToList());


                ChartAreasDataJson = serializer.Serialize(areas.Values.ToList());


                ChartResumenLabelsJson = serializer.Serialize(new[] { "Vacaciones", "Vestimenta", "Multas", "Solicitudes", "Horarios" });


                ChartResumenDataJson = serializer.Serialize(new[] { TotalVacacionesMes, TotalVestimentaMes, TotalMultasMes, TotalSolicitudesPendientes, TotalPersonalConHorario });


                CargarDashboardComplementario(anio, mes);


                resumenAdministrativoCargado = true;


            }


            catch


            {


                ChartAreasLabelsJson = "[]";


                ChartAreasDataJson = "[]";


                ChartResumenLabelsJson = "[]";


                ChartResumenDataJson = "[]";



                ChartEstadoPersonalLabelsJson = "[]";
                ChartEstadoPersonalDataJson = "[]";
                ChartRadarOperativoLabelsJson = "[]";
                ChartRadarOperativoDataJson = "[]";
                ChartSolicitudesTipoLabelsJson = "[]";
                ChartSolicitudesTipoDataJson = "[]";
                ChartIncidenciasLabelsJson = "[]";
                ChartIncidenciasDataJson = "[]";
                ChartMarcacionesDiaLabelsJson = "[]";
                ChartMarcacionesDiaDataJson = "[]";
                ChartAusenciasLabelsJson = "[]";
                ChartAusenciasDataJson = "[]";
                ChartHorasExtraLabelsJson = "[]";
                ChartHorasExtraDataJson = "[]";
                ChartAtrasosLabelsJson = "[]";
                ChartAtrasosDataJson = "[]";
                ChartMultasLabelsJson = "[]";
                ChartMultasDataJson = "[]";
                ChartMensajesLabelsJson = "[]";
                ChartMensajesDataJson = "[]";
                DashboardTimbraronEntrada = 0;
                DashboardSinTimbrarEntrada = 0;
                DashboardPersonasConHorasExtra = 0;
                DashboardPersonasConAtraso = 0;
                DashboardPersonasConMulta = 0;
                DashboardMensajesPendientesTotal = 0;
                DashboardVacacionesActivas = 0;
                DashboardRepososPendientes = 0;
                DashboardMayorAtrasoMin = 0;
                DashboardEventosProximosTotal = 0;
                DashboardHorasExtraResumenHtml = string.Empty;
                DashboardAtrasosResumenHtml = string.Empty;
                DashboardMultasResumenHtml = string.Empty;
                DashboardMensajesResumenHtml = string.Empty;

                NombrePeriodoReporte = string.Empty;


                string vacio = "<div class='empty-box'>No se pudo cargar el resumen del dashboard.</div>";


                DashboardResumenOperativoHtml = vacio;


                DashboardResumenNominaHtml = vacio;


                DashboardAlertasHtml = vacio;


                DashboardEventosHtml = vacio;


                DashboardHorariosResumenHtml = vacio;


                DashboardVacacionesResumenHtml = vacio;


                DashboardTopAtrasosHtml = vacio;


                DashboardTopActivosHtml = vacio;


                DashboardTopHorasExtraHtml = vacio;


                DashboardTopPermisosHtml = vacio;


                DashboardCentroAlertasHtml = vacio;


                DashboardMarcacionesDiariasHtml = vacio;


                DashboardEstadoAusenciasHtml = vacio;


                DashboardHorasExtraColaboradoresHtml = vacio;


                DashboardAtrasosDiariosHtml = vacio;


                DashboardMultasColaboradoresHtml = vacio;


                DashboardMensajesPendientesHtml = vacio;


                resumenAdministrativoCargado = true;


            }


        }


        private void CargarDashboardComplementario(int anio, int mes)


        {

            int usuarioId = ObtenerUsuarioDashboardSeleccionado();


            DateTime fechaInicio = new DateTime(anio, mes, 1);


            DateTime fechaFin = new DateTime(anio, mes, DateTime.DaysInMonth(anio, mes));


            DateTime hoy = Asistencia_DataAccess.ObtenerHoyEcuador().Date;




            DataTable dtGerencial = ConstruirReporteGerencialDataTable(fechaInicio, fechaFin);


            DataTable dtSolicitudes = Asistencia_DataAccess.ObtenerSolicitudesPendientes();


            DataTable dtSolicitudesEmpleado = FiltrarSolicitudesPendientes(dtSolicitudes, false);


            DataTable dtAusenciasAutomaticas = FiltrarSolicitudesPendientes(dtSolicitudes, true);


            DataTable dtVacacionesMes = Administrativo_DataAccess.ObtenerVacacionesMes(anio, mes);


            DataTable dtEventosPersonal = Administrativo_DataAccess.ObtenerEventosPersonalDashboard();


            DataTable dtEventosAdmin = Administrativo_DataAccess.ObtenerEventosAdministrativosDashboard(hoy, 45);


            DataTable dtReporteDiario = ObtenerReporteDiarioSeguro(hoy);


            DataTable dtTopMultas = ObtenerTopMultasSeguro(anio, mes);


            DataTable dtMensajesPendientes = ObtenerMensajesPendientesDashboard(usuarioId > 0 ? (int?)usuarioId : null);


            if (usuarioId > 0)


            {


                dtGerencial = FiltrarPorUsuario(dtGerencial, usuarioId);
                dtSolicitudes = FiltrarPorUsuario(dtSolicitudes, usuarioId);
                dtSolicitudesEmpleado = FiltrarSolicitudesPendientes(dtSolicitudes, false);
                dtAusenciasAutomaticas = FiltrarSolicitudesPendientes(dtSolicitudes, true);
                dtVacacionesMes = FiltrarPorUsuario(dtVacacionesMes, usuarioId);
                dtEventosPersonal = FiltrarPorUsuario(dtEventosPersonal, usuarioId);
                dtEventosAdmin = dtEventosAdmin.Clone();
                dtReporteDiario = FiltrarPorUsuario(dtReporteDiario, usuarioId);
                dtTopMultas = FiltrarPorUsuario(dtTopMultas, usuarioId);


                TotalPersonalActivo = 1;
                TotalPersonalConHorario = Asistencia_DataAccess.ObtenerHorariosUsuario(usuarioId).Rows.Count > 0 ? 1 : 0;
                TotalMarcacionesMes = ObtenerSumaEntera(dtGerencial, "DiasLaborados");
                TotalVacacionesMes = dtVacacionesMes.Rows.Count;
                TotalVestimentaMes = Administrativo_DataAccess.ObtenerVestimentaUsuario(usuarioId).AsEnumerable()
                    .Count(r => r.Field<DateTime>("FechaRegistro").Year == anio && r.Field<DateTime>("FechaRegistro").Month == mes);
                TotalMultasMes = ObtenerSumaEntera(dtTopMultas, "TotalMultas");
                ValorMultasMes = ObtenerSumaDecimal(dtTopMultas, "ValorAcumulado");


            }




            TotalSolicitudesPendientes = dtSolicitudes != null ? dtSolicitudes.Rows.Count : 0;


            TotalSolicitudesEmpleadoPendientes = dtSolicitudesEmpleado != null ? dtSolicitudesEmpleado.Rows.Count : 0;


            TotalAusenciasAutomaticasPendientes = dtAusenciasAutomaticas != null ? dtAusenciasAutomaticas.Rows.Count : 0;




            int totalAtrasoIngreso = ObtenerSumaEntera(dtGerencial, "AtrasoMinutos");


            int totalAtrasoAlmuerzo = ObtenerSumaEntera(dtGerencial, "AtrasoAlmuerzoMinutos");


            int eventosAtrasoIngreso = ObtenerSumaEntera(dtGerencial, "EventosAtrasoIngreso");


            int eventosAtrasoAlmuerzo = ObtenerSumaEntera(dtGerencial, "EventosAtrasoAlmuerzo");


            int diasLaborados = ObtenerSumaEntera(dtGerencial, "DiasLaborados");


            decimal multasCalculadas = ObtenerSumaDecimal(dtGerencial, "MultaAtraso");


            decimal horasExtras50Valor = ObtenerSumaDecimal(dtGerencial, "HorasExtras50Val");


            decimal horasExtras100Valor = ObtenerSumaDecimal(dtGerencial, "HorasExtras100Val");


            double horasExtras50Horas = ObtenerSumaDouble(dtGerencial, "HorasExtras50Horas");


            double horasExtras100Horas = ObtenerSumaDouble(dtGerencial, "HorasExtras100Horas");


            decimal netoEstimado = ObtenerSumaDecimal(dtGerencial, "NetoPagar");




            int vacacionesPendientes = dtVacacionesMes != null


                ? dtVacacionesMes.AsEnumerable().Count(r => string.Equals(ValorTexto(r, "EstadoSolicitud"), "PENDIENTE", StringComparison.OrdinalIgnoreCase))


                : 0;


            int vacacionesAprobadas = dtVacacionesMes != null ? dtVacacionesMes.Rows.Count - vacacionesPendientes : 0;


            int vacacionesActivasHoy = ContarVacacionesActivas(dtVacacionesMes, hoy);


            int repososPendientes = ContarRepososPendientes(dtSolicitudes);


            int timbraronEntrada = ContarMarcacionesConEntrada(dtReporteDiario);


            int sinTimbrarEntrada = Math.Max(0, TotalPersonalActivo - timbraronEntrada);


            int mensajesPendientes = ObtenerSumaEntera(dtMensajesPendientes, "Pendientes");


            int totalHorasExtraPersonas = dtGerencial != null


                ? dtGerencial.AsEnumerable().Count(r => ValorDouble(r, "HorasExtras50Horas") > 0 || ValorDouble(r, "HorasExtras100Horas") > 0)


                : 0;


            int totalPersonasConAtraso = dtGerencial != null


                ? dtGerencial.AsEnumerable().Count(r => ValorEntero(r, "AtrasoMinutos") > 0 || ValorEntero(r, "AtrasoAlmuerzoMinutos") > 0)


                : 0;


            int totalPersonasConMulta = dtTopMultas != null && dtTopMultas.Rows.Count > 0


                ? dtTopMultas.Rows.Count


                : (dtGerencial != null ? dtGerencial.AsEnumerable().Count(r => ValorDecimal(r, "MultaAtraso") > 0) : 0);


            int mayorAtrasoMin = dtGerencial != null && dtGerencial.Rows.Count > 0


                ? dtGerencial.AsEnumerable().Select(r => ValorEntero(r, "AtrasoMinutos") + ValorEntero(r, "AtrasoAlmuerzoMinutos")).DefaultIfEmpty(0).Max()


                : 0;


            DashboardTimbraronEntrada = timbraronEntrada;
            DashboardSinTimbrarEntrada = sinTimbrarEntrada;
            DashboardPersonasConHorasExtra = totalHorasExtraPersonas;
            DashboardPersonasConAtraso = totalPersonasConAtraso;
            DashboardPersonasConMulta = totalPersonasConMulta;
            DashboardMensajesPendientesTotal = mensajesPendientes;
            DashboardVacacionesActivas = vacacionesActivasHoy;
            DashboardRepososPendientes = repososPendientes;
            DashboardMayorAtrasoMin = mayorAtrasoMin;


            JavaScriptSerializer dashboardSerializer = new JavaScriptSerializer();


            ChartEstadoPersonalLabelsJson = dashboardSerializer.Serialize(new[] { "Trabajando", "Almuerzo", "Permiso", "Visita", "Ausente" });
            ChartEstadoPersonalDataJson = dashboardSerializer.Serialize(new[] { IndTrabajando, IndAlmuerzo, IndPermiso, IndVisita, IndAusente });


            int basePersonal = Math.Max(1, TotalPersonalActivo);
            int indiceAsistencia = Math.Min(100, Math.Max(0, Convert.ToInt32(Math.Round(((decimal)(IndTrabajando + IndAlmuerzo + IndPermiso + IndVisita) / basePersonal) * 100m))));
            int indicePuntualidad = Math.Max(0, 100 - Math.Min(100, totalPersonasConAtraso * 8));
            int indiceControl = TotalSolicitudesPendientes > 0 ? Math.Max(0, 100 - Math.Min(100, TotalSolicitudesPendientes)) : 100;
            int indiceCobertura = Math.Min(100, Math.Max(0, Convert.ToInt32(Math.Round(((decimal)TotalPersonalConHorario / basePersonal) * 100m))));
            int indiceActividad = Math.Min(100, Math.Max(0, Convert.ToInt32(Math.Round(((decimal)Math.Max(1, timbraronEntrada) / basePersonal) * 100m))));


            ChartRadarOperativoLabelsJson = dashboardSerializer.Serialize(new[] { "Asistencia", "Puntualidad", "Control", "Cobertura", "Actividad" });
            ChartRadarOperativoDataJson = dashboardSerializer.Serialize(new[] { indiceAsistencia, indicePuntualidad, indiceControl, indiceCobertura, indiceActividad });


            List<KeyValuePair<string, int>> solicitudesPorTipo = dtSolicitudes != null
                ? dtSolicitudes.AsEnumerable()
                    .GroupBy(r => string.IsNullOrWhiteSpace(ValorTexto(r, "SubTipo")) ? "Sin tipo" : ValorTexto(r, "SubTipo"))
                    .OrderByDescending(g => g.Count())
                    .Take(5)
                    .Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))
                    .ToList()
                : new List<KeyValuePair<string, int>>();
            ChartSolicitudesTipoLabelsJson = dashboardSerializer.Serialize(solicitudesPorTipo.Select(i => i.Key).ToArray());
            ChartSolicitudesTipoDataJson = dashboardSerializer.Serialize(solicitudesPorTipo.Select(i => i.Value).ToArray());


            int permisosPendientes = dtSolicitudes != null
                ? dtSolicitudes.AsEnumerable().Count(r => ValorTexto(r, "SubTipo").ToUpperInvariant().Contains("PERMISO"))
                : 0;
            ChartIncidenciasLabelsJson = dashboardSerializer.Serialize(new[] { "Atrasos", "Ausencias", "Permisos", "Multas", "Horas extra" });
            ChartIncidenciasDataJson = dashboardSerializer.Serialize(new[] { eventosAtrasoIngreso + eventosAtrasoAlmuerzo, IndAusente + TotalAusenciasAutomaticasPendientes, permisosPendientes + IndPermiso, totalPersonasConMulta, totalHorasExtraPersonas });


            string[] franjasMarcacion = new[] { "06-08", "08-10", "10-12", "12-14", "14-16", "16-18", "18-20" };
            int[] datosMarcacion = new[]
            {
                ContarMarcacionesRangoHora(dtReporteDiario, 6, 8),
                ContarMarcacionesRangoHora(dtReporteDiario, 8, 10),
                ContarMarcacionesRangoHora(dtReporteDiario, 10, 12),
                ContarMarcacionesRangoHora(dtReporteDiario, 12, 14),
                ContarMarcacionesRangoHora(dtReporteDiario, 14, 16),
                ContarMarcacionesRangoHora(dtReporteDiario, 16, 18),
                ContarMarcacionesRangoHora(dtReporteDiario, 18, 20)
            };
            ChartMarcacionesDiaLabelsJson = dashboardSerializer.Serialize(franjasMarcacion);
            ChartMarcacionesDiaDataJson = dashboardSerializer.Serialize(datosMarcacion);


            int ausenciasAutomaticas = dtAusenciasAutomaticas != null ? dtAusenciasAutomaticas.Rows.Count : 0;
            ChartAusenciasLabelsJson = dashboardSerializer.Serialize(new[] { "Vacaciones", "Reposos", "Ausentes", "Automáticas" });
            ChartAusenciasDataJson = dashboardSerializer.Serialize(new[] { vacacionesActivasHoy, repososPendientes, IndAusente, ausenciasAutomaticas });


            List<KeyValuePair<string, decimal>> horasExtraTop = dtGerencial != null
                ? dtGerencial.AsEnumerable()
                    .Where(r => ValorDouble(r, "HorasExtras50Horas") > 0 || ValorDouble(r, "HorasExtras100Horas") > 0)
                    .OrderByDescending(r => ValorDouble(r, "HorasExtras50Horas") + ValorDouble(r, "HorasExtras100Horas"))
                    .Take(5)
                    .Select(r => new KeyValuePair<string, decimal>(ValorTexto(r, "NombreCompleto"), Convert.ToDecimal(ValorDouble(r, "HorasExtras50Horas") + ValorDouble(r, "HorasExtras100Horas"))))
                    .ToList()
                : new List<KeyValuePair<string, decimal>>();
            ChartHorasExtraLabelsJson = dashboardSerializer.Serialize(horasExtraTop.Select(i => i.Key).ToArray());
            ChartHorasExtraDataJson = dashboardSerializer.Serialize(horasExtraTop.Select(i => Math.Round(i.Value, 2)).ToArray());
            DashboardHorasExtraResumenHtml = horasExtraTop.Count > 0 ? "Top " + horasExtraTop.Count + " colaboradores con horas extra." : "Sin horas extra en el periodo.";


            List<KeyValuePair<string, int>> atrasosTop = dtGerencial != null
                ? dtGerencial.AsEnumerable()
                    .Where(r => ValorEntero(r, "AtrasoMinutos") > 0 || ValorEntero(r, "AtrasoAlmuerzoMinutos") > 0)
                    .OrderByDescending(r => ValorEntero(r, "AtrasoMinutos") + ValorEntero(r, "AtrasoAlmuerzoMinutos"))
                    .Take(5)
                    .Select(r => new KeyValuePair<string, int>(ValorTexto(r, "NombreCompleto"), ValorEntero(r, "AtrasoMinutos") + ValorEntero(r, "AtrasoAlmuerzoMinutos")))
                    .ToList()
                : new List<KeyValuePair<string, int>>();
            ChartAtrasosLabelsJson = dashboardSerializer.Serialize(atrasosTop.Select(i => i.Key).ToArray());
            ChartAtrasosDataJson = dashboardSerializer.Serialize(atrasosTop.Select(i => i.Value).ToArray());
            DashboardAtrasosResumenHtml = atrasosTop.Count > 0 ? "Top " + atrasosTop.Count + " atrasos acumulados." : "Sin atrasos registrados.";


            List<KeyValuePair<string, decimal>> multasTop = ObtenerMultasTop(dtTopMultas, dtGerencial, 5);
            ChartMultasLabelsJson = dashboardSerializer.Serialize(multasTop.Select(i => i.Key).ToArray());
            ChartMultasDataJson = dashboardSerializer.Serialize(multasTop.Select(i => Math.Round(i.Value, 2)).ToArray());
            DashboardMultasResumenHtml = multasTop.Count > 0 ? "Top " + multasTop.Count + " colaboradores con multa." : "Sin multas en el periodo.";


            List<KeyValuePair<string, int>> mensajesTop = dtMensajesPendientes != null
                ? dtMensajesPendientes.AsEnumerable()
                    .Where(r => ValorEntero(r, "Pendientes") > 0)
                    .OrderByDescending(r => ValorEntero(r, "Pendientes"))
                    .Take(5)
                    .Select(r => new KeyValuePair<string, int>(ValorTexto(r, "NombreUsuario"), ValorEntero(r, "Pendientes")))
                    .ToList()
                : new List<KeyValuePair<string, int>>();
            ChartMensajesLabelsJson = dashboardSerializer.Serialize(mensajesTop.Select(i => i.Key).ToArray());
            ChartMensajesDataJson = dashboardSerializer.Serialize(mensajesTop.Select(i => i.Value).ToArray());
            DashboardMensajesResumenHtml = mensajesTop.Count > 0 ? "Hay " + mensajesPendientes + " pendientes por revisar." : "Sin mensajes pendientes.";


            DashboardEventosProximosTotal = ContarEventosProximosDashboard(dtVacacionesMes, dtEventosPersonal, dtEventosAdmin, hoy);


            ChartResumenLabelsJson = dashboardSerializer.Serialize(new[] { "Solicitudes", "Ausencias", "Atrasos", "Horas extra", "Multas" });
            ChartResumenDataJson = dashboardSerializer.Serialize(new[] { TotalSolicitudesPendientes, IndAusente + TotalAusenciasAutomaticasPendientes, eventosAtrasoIngreso + eventosAtrasoAlmuerzo, totalHorasExtraPersonas, totalPersonasConMulta });



            DashboardCentroAlertasHtml = ConstruirCentroAlertasHtml(


                TotalSolicitudesPendientes,


                IndTrabajando,


                vacacionesActivasHoy,


                repososPendientes,


                IndAusente,


                timbraronEntrada,


                sinTimbrarEntrada,


                totalHorasExtraPersonas,


                totalPersonasConAtraso,


                totalPersonasConMulta,


                mensajesPendientes);




            DashboardResumenOperativoHtml = ConstruirStatsHtml(new[]


            {


                new KeyValuePair<string, string>("Trabajando ahora", IndTrabajando.ToString()),


                new KeyValuePair<string, string>("En almuerzo", IndAlmuerzo.ToString()),


                new KeyValuePair<string, string>("Con permiso", IndPermiso.ToString()),


                new KeyValuePair<string, string>("Ausentes detectados", IndAusente.ToString()),


                new KeyValuePair<string, string>("Solicitudes pendientes", TotalSolicitudesPendientes.ToString()),


                new KeyValuePair<string, string>("Eventos de atraso", eventosAtrasoIngreso.ToString()),


                new KeyValuePair<string, string>("Eventos almuerzo tarde", eventosAtrasoAlmuerzo.ToString()),


                new KeyValuePair<string, string>("Marcaciones del mes", TotalMarcacionesMes.ToString())


            });




            DashboardResumenNominaHtml = ConstruirStatsHtml(new[]


            {


                new KeyValuePair<string, string>("Multas estimadas", multasCalculadas.ToString("0.00", CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("H.E. 50% (horas)", horasExtras50Horas.ToString("0.0", CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("H.E. 100% (horas)", horasExtras100Horas.ToString("0.0", CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("H.E. 50% (valor)", horasExtras50Valor.ToString("0.00", CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("H.E. 100% (valor)", horasExtras100Valor.ToString("0.00", CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("Nómina estimada", netoEstimado.ToString("0.00", CultureInfo.InvariantCulture))


            });




            DashboardHorariosResumenHtml = ConstruirStatsHtml(new[]


            {


                new KeyValuePair<string, string>("Personal con horario", TotalPersonalConHorario.ToString()),


                new KeyValuePair<string, string>("Días laborados", diasLaborados.ToString()),


                new KeyValuePair<string, string>("Min. tarde ingreso", totalAtrasoIngreso.ToString()),


                new KeyValuePair<string, string>("Min. tarde almuerzo", totalAtrasoAlmuerzo.ToString()),


                new KeyValuePair<string, string>("Horas extra 50%", horasExtras50Horas.ToString("0.0", CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("Horas extra 100%", horasExtras100Horas.ToString("0.0", CultureInfo.InvariantCulture))


            });




            DashboardVacacionesResumenHtml = ConstruirStatsHtml(new[]


            {


                new KeyValuePair<string, string>("Registros del mes", dtVacacionesMes != null ? dtVacacionesMes.Rows.Count.ToString() : "0"),


                new KeyValuePair<string, string>("Pendientes", vacacionesPendientes.ToString()),


                new KeyValuePair<string, string>("Aprobadas", vacacionesAprobadas.ToString()),


                new KeyValuePair<string, string>("Vestimenta registrada", TotalVestimentaMes.ToString()),


                new KeyValuePair<string, string>("Multas registradas", TotalMultasMes.ToString()),


                new KeyValuePair<string, string>("Periodo", NombrePeriodoReporte)


            });




            DashboardAlertasHtml = ConstruirAlertasDashboard(dtSolicitudes, dtGerencial);


            DashboardEventosHtml = RepararTextoVisible(ConstruirEventosDashboard(dtVacacionesMes, dtEventosPersonal, dtEventosAdmin, hoy));


            DashboardMarcacionesDiariasHtml = ConstruirMarcacionesDiariasHtml(timbraronEntrada, sinTimbrarEntrada, IndTrabajando, IndAlmuerzo, IndPermiso, IndAusente);


            DashboardEstadoAusenciasHtml = ConstruirEstadoAusenciasHtml(vacacionesActivasHoy, repososPendientes, IndAusente, dtAusenciasAutomaticas);




            DashboardTopAtrasosHtml = ConstruirRankingHtml(


                dtGerencial != null ? dtGerencial.AsEnumerable()


                    .Where(r => ValorEntero(r, "AtrasoMinutos") > 0 || ValorEntero(r, "AtrasoAlmuerzoMinutos") > 0)


                    .OrderByDescending(r => ValorEntero(r, "AtrasoMinutos") + ValorEntero(r, "AtrasoAlmuerzoMinutos"))


                    .Take(5)


                    .Select(r => new KeyValuePair<string, string>(


                        ValorTexto(r, "NombreCompleto"),


                        (ValorEntero(r, "AtrasoMinutos") + ValorEntero(r, "AtrasoAlmuerzoMinutos")) + " min"))


                    : Enumerable.Empty<KeyValuePair<string, string>>(),


                "No hay atrasos acumulados en el periodo.");




            DashboardAtrasosDiariosHtml = ConstruirGraficoRankingHtml(


                dtGerencial != null ? dtGerencial.AsEnumerable()


                    .Where(r => ValorEntero(r, "AtrasoMinutos") > 0 || ValorEntero(r, "AtrasoAlmuerzoMinutos") > 0)


                    .OrderByDescending(r => ValorEntero(r, "AtrasoMinutos") + ValorEntero(r, "AtrasoAlmuerzoMinutos"))


                    .Take(8)


                    .Select(r => new KeyValuePair<string, decimal>(


                        ValorTexto(r, "NombreCompleto"),


                        ValorEntero(r, "AtrasoMinutos") + ValorEntero(r, "AtrasoAlmuerzoMinutos")))


                    : Enumerable.Empty<KeyValuePair<string, decimal>>(),


                "bar",


                "No hay atrasos registrados en el periodo.",


                "min");




            DashboardTopActivosHtml = ConstruirRankingHtml(


                dtGerencial != null ? dtGerencial.AsEnumerable()


                    .Where(r => ValorEntero(r, "DiasLaborados") > 0)


                    .OrderByDescending(r => ValorEntero(r, "DiasLaborados"))


                    .ThenBy(r => ValorTexto(r, "NombreCompleto"))


                    .Take(5)


                    .Select(r => new KeyValuePair<string, string>(


                        ValorTexto(r, "NombreCompleto"),


                        ValorEntero(r, "DiasLaborados") + " días"))


                    : Enumerable.Empty<KeyValuePair<string, string>>(),


                "No hay actividad registrada en el periodo.");




            DashboardTopHorasExtraHtml = ConstruirRankingHtml(


                dtGerencial != null ? dtGerencial.AsEnumerable()


                    .Where(r => ValorDouble(r, "HorasExtras50Horas") > 0 || ValorDouble(r, "HorasExtras100Horas") > 0)


                    .OrderByDescending(r => ValorDecimal(r, "HorasExtras50Val") + ValorDecimal(r, "HorasExtras100Val"))


                    .Take(5)


                    .Select(r => new KeyValuePair<string, string>(


                        ValorTexto(r, "NombreCompleto"),


                        (ValorDecimal(r, "HorasExtras50Val") + ValorDecimal(r, "HorasExtras100Val")).ToString("0.00", CultureInfo.InvariantCulture)))


                    : Enumerable.Empty<KeyValuePair<string, string>>(),


                "No hay horas extra acumuladas en el periodo.");




            DashboardHorasExtraColaboradoresHtml = ConstruirGraficoRankingHtml(


                dtGerencial != null ? dtGerencial.AsEnumerable()


                    .Where(r => ValorDouble(r, "HorasExtras50Horas") > 0 || ValorDouble(r, "HorasExtras100Horas") > 0)


                    .OrderByDescending(r => ValorDouble(r, "HorasExtras50Horas") + ValorDouble(r, "HorasExtras100Horas"))


                    .Take(8)


                    .Select(r => new KeyValuePair<string, decimal>(


                        ValorTexto(r, "NombreCompleto"),


                        Convert.ToDecimal(ValorDouble(r, "HorasExtras50Horas") + ValorDouble(r, "HorasExtras100Horas"))))


                    : Enumerable.Empty<KeyValuePair<string, decimal>>(),


                "bar",


                "No hay horas extra registradas en el periodo.",


                "hrs");




            DashboardMultasColaboradoresHtml = ConstruirMultasColaboradoresHtml(dtTopMultas, dtGerencial);




            DashboardTopPermisosHtml = ConstruirRankingHtml(


                dtSolicitudes != null ? dtSolicitudes.AsEnumerable()


                    .GroupBy(r => ValorTexto(r, "NombreUsuario"))


                    .OrderByDescending(g => g.Count())


                    .ThenBy(g => g.Key)


                    .Take(5)


                    .Select(g => new KeyValuePair<string, string>(g.Key, g.Count() + " pendientes"))


                    : Enumerable.Empty<KeyValuePair<string, string>>(),


                "No hay solicitudes pendientes en este momento.");




            DashboardMensajesPendientesHtml = ConstruirMensajesPendientesHtml(dtMensajesPendientes);


        }




        private string NormalizarTextoDashboard(string texto)

        {

            if (string.IsNullOrEmpty(texto))

                return texto ?? string.Empty;



            return texto

                .Replace("Ãƒâ€šÃ‚Â·", " - ")

                .Replace("Ã‚Â·", " - ")

                .Replace("Â·", " - ")

                .Replace("CumpleaÃ±os", "Cumpleaños")

                .Replace("RenovaciÃ³n", "Renovación")

                .Replace("prÃ³ximos", "próximos")

                .Replace("administrativa Ã‚Â·", "administrativa -")

                .Replace("Agenda Ã‚Â·", "Agenda -");

        }



        private string RepararTextoVisible(string texto)

        {

            if (string.IsNullOrEmpty(texto))

                return texto ?? string.Empty;



            if (texto.IndexOf('Ã') < 0 && texto.IndexOf('Â') < 0)

                return texto;



            string normalizado = texto;



            try

            {

                normalizado = Encoding.UTF8.GetString(Encoding.GetEncoding(1252).GetBytes(normalizado));

            }

            catch

            {

                normalizado = texto;

            }



            return normalizado

                .Replace(" · ", " - ")

                .Replace("Â·", " - ")

                .Replace("·", " - ");

        }



        private DataTable ObtenerReporteDiarioSeguro(DateTime fecha)


        {


            try


            {


                return Asistencia_DataAccess.ObtenerReporteDiario(fecha) ?? new DataTable();


            }


            catch


            {


                return new DataTable();


            }


        }


        private DataTable ObtenerTopMultasSeguro(int anio, int mes)


        {


            try


            {


                return Administrativo_DataAccess.ObtenerTopMultasMes(anio, mes) ?? new DataTable();


            }


            catch


            {


                return new DataTable();


            }


        }


        private bool TieneColumna(DataRow row, string columna)


        {


            return row != null && row.Table != null && row.Table.Columns.Contains(columna);


        }


        private string ValorTexto(DataRow row, string columna)


        {


            if (!TieneColumna(row, columna) || row[columna] == DBNull.Value)


                return string.Empty;


            return Convert.ToString(row[columna]);


        }


        private int ValorEntero(DataRow row, string columna)


        {


            if (!TieneColumna(row, columna) || row[columna] == DBNull.Value)


                return 0;


            int valor;


            if (int.TryParse(Convert.ToString(row[columna]), NumberStyles.Any, CultureInfo.InvariantCulture, out valor))


                return valor;


            decimal decimalValor;


            return decimal.TryParse(Convert.ToString(row[columna]), NumberStyles.Any, CultureInfo.InvariantCulture, out decimalValor)


                ? Convert.ToInt32(Math.Truncate(decimalValor))


                : 0;


        }


        private decimal ValorDecimal(DataRow row, string columna)


        {


            if (!TieneColumna(row, columna) || row[columna] == DBNull.Value)


                return 0m;


            decimal valor;


            return decimal.TryParse(Convert.ToString(row[columna]), NumberStyles.Any, CultureInfo.InvariantCulture, out valor)


                || decimal.TryParse(Convert.ToString(row[columna]), NumberStyles.Any, new CultureInfo("es-EC"), out valor)


                ? valor


                : 0m;


        }


        private double ValorDouble(DataRow row, string columna)


        {


            if (!TieneColumna(row, columna) || row[columna] == DBNull.Value)


                return 0d;


            double valor;


            return double.TryParse(Convert.ToString(row[columna]), NumberStyles.Any, CultureInfo.InvariantCulture, out valor)


                || double.TryParse(Convert.ToString(row[columna]), NumberStyles.Any, new CultureInfo("es-EC"), out valor)


                ? valor


                : 0d;


        }


        private DateTime? ValorFecha(DataRow row, string columna)


        {


            if (!TieneColumna(row, columna) || row[columna] == DBNull.Value)


                return null;


            DateTime fecha;


            return DateTime.TryParse(Convert.ToString(row[columna]), out fecha) ? (DateTime?)fecha : null;


        }


        private int ContarVacacionesActivas(DataTable dtVacacionesMes, DateTime hoy)


        {


            if (dtVacacionesMes == null)


                return 0;


            return dtVacacionesMes.AsEnumerable().Count(row =>


            {


                string estado = ValorTexto(row, "EstadoSolicitud");


                if (string.Equals(estado, "PENDIENTE", StringComparison.OrdinalIgnoreCase) ||


                    string.Equals(estado, "RECHAZADO", StringComparison.OrdinalIgnoreCase))


                    return false;


                DateTime? inicio = ValorFecha(row, "FechaInicio");


                DateTime? fin = ValorFecha(row, "FechaRetorno") ?? ValorFecha(row, "FechaFin");


                return inicio.HasValue && fin.HasValue && inicio.Value.Date <= hoy && fin.Value.Date >= hoy;


            });


        }


        private int ContarRepososPendientes(DataTable dtSolicitudes)


        {


            if (dtSolicitudes == null)


                return 0;


            return dtSolicitudes.AsEnumerable().Count(row =>


            {


                string subtipo = ValorTexto(row, "SubTipo").ToUpperInvariant();


                string observacion = ValorTexto(row, "Observacion").ToUpperInvariant();


                return subtipo.Contains("REPOSO") || subtipo.Contains("MEDIC") || observacion.Contains("REPOSO") || observacion.Contains("MEDIC");


            });


        }


        private int ContarMarcacionesConEntrada(DataTable dtReporteDiario)


        {


            if (dtReporteDiario == null || !dtReporteDiario.Columns.Contains("HoraEntrada"))


                return 0;


            return dtReporteDiario.AsEnumerable().Count(row => row["HoraEntrada"] != DBNull.Value && !string.IsNullOrWhiteSpace(Convert.ToString(row["HoraEntrada"])));


        }



        private int ContarMarcacionesRangoHora(DataTable dtReporteDiario, int horaInicio, int horaFin)


        {


            if (dtReporteDiario == null || !dtReporteDiario.Columns.Contains("HoraEntrada"))


                return 0;


            return dtReporteDiario.AsEnumerable().Count(row =>


            {


                DateTime? hora = ObtenerHoraMarcacion(row["HoraEntrada"]);


                return hora.HasValue && hora.Value.Hour >= horaInicio && hora.Value.Hour < horaFin;


            });


        }


        private DateTime? ObtenerHoraMarcacion(object valor)


        {


            if (valor == null || valor == DBNull.Value)


                return null;


            if (valor is DateTime)


                return ((DateTime)valor);


            if (valor is TimeSpan)


                return DateTime.Today.Add((TimeSpan)valor);


            DateTime fecha;


            if (DateTime.TryParse(Convert.ToString(valor), out fecha))


                return fecha;


            TimeSpan hora;


            return TimeSpan.TryParse(Convert.ToString(valor), out hora) ? (DateTime?)DateTime.Today.Add(hora) : null;


        }


        private List<KeyValuePair<string, decimal>> ObtenerMultasTop(DataTable dtTopMultas, DataTable dtGerencial, int limite)


        {


            IEnumerable<KeyValuePair<string, decimal>> fuente = Enumerable.Empty<KeyValuePair<string, decimal>>();


            if (dtTopMultas != null && dtTopMultas.Rows.Count > 0)


            {


                fuente = dtTopMultas.AsEnumerable()


                    .Where(r => ValorDecimal(r, "ValorAcumulado") > 0 || ValorEntero(r, "TotalMultas") > 0)


                    .OrderByDescending(r => ValorDecimal(r, "ValorAcumulado"))


                    .Select(r => new KeyValuePair<string, decimal>(ValorTexto(r, "NombreUsuario"), ValorDecimal(r, "ValorAcumulado")));


            }


            else if (dtGerencial != null)


            {


                fuente = dtGerencial.AsEnumerable()


                    .Where(r => ValorDecimal(r, "MultaAtraso") > 0)


                    .OrderByDescending(r => ValorDecimal(r, "MultaAtraso"))


                    .Select(r => new KeyValuePair<string, decimal>(ValorTexto(r, "NombreCompleto"), ValorDecimal(r, "MultaAtraso")));


            }


            return fuente.Take(Math.Max(1, limite)).ToList();


        }


        private int ContarEventosProximosDashboard(DataTable dtVacacionesMes, DataTable dtEventosPersonal, DataTable dtEventosAdmin, DateTime hoy)


        {


            int total = 0;


            if (dtEventosPersonal != null)


            {


                foreach (DataRow row in dtEventosPersonal.Rows)


                {


                    DateTime? nacimiento = ValorFecha(row, "FechaNacimiento");


                    if (nacimiento.HasValue)


                    {


                        int dia = Math.Min(nacimiento.Value.Day, DateTime.DaysInMonth(hoy.Year, nacimiento.Value.Month));


                        DateTime proximo = new DateTime(hoy.Year, nacimiento.Value.Month, dia);


                        if (proximo < hoy)


                            proximo = new DateTime(hoy.Year + 1, nacimiento.Value.Month, Math.Min(nacimiento.Value.Day, DateTime.DaysInMonth(hoy.Year + 1, nacimiento.Value.Month)));


                        if ((proximo - hoy).TotalDays <= 45)


                            total++;


                    }


                    DateTime? renovacion = ValorFecha(row, "FechaRenovacionContrato");


                    if (renovacion.HasValue && renovacion.Value.Date >= hoy && (renovacion.Value.Date - hoy).TotalDays <= 45)


                        total++;


                    DateTime? salida = ValorFecha(row, "FechaSalida");


                    if (salida.HasValue && salida.Value.Date >= hoy && (salida.Value.Date - hoy).TotalDays <= 45)


                        total++;


                }


            }


            if (dtVacacionesMes != null)


            {


                foreach (DataRow row in dtVacacionesMes.Rows)


                {


                    DateTime? inicio = ValorFecha(row, "FechaInicio");


                    if (inicio.HasValue && inicio.Value.Date >= hoy && (inicio.Value.Date - hoy).TotalDays <= 45)


                        total++;


                    DateTime? retorno = ValorFecha(row, "FechaRetorno");


                    if (retorno.HasValue && retorno.Value.Date >= hoy && (retorno.Value.Date - hoy).TotalDays <= 45)


                        total++;


                }


            }


            if (dtEventosAdmin != null)


            {


                total += dtEventosAdmin.AsEnumerable().Count(row => ValorFecha(row, "Fecha").HasValue && ValorFecha(row, "Fecha").Value.Date >= hoy && (ValorFecha(row, "Fecha").Value.Date - hoy).TotalDays <= 45);


            }


            return total;


        }


        private string ConstruirCentroAlertasHtml(int solicitudesPendientes, int operativosHoy, int vacacionesActivas, int repososPendientes, int ausentes, int timbraronEntrada, int sinTimbrarEntrada, int personasHorasExtra, int personasAtraso, int personasMulta, int mensajesPendientes)


        {


            StringBuilder sb = new StringBuilder();


            sb.Append("<div class='alert-center-grid'>");


            sb.Append(ConstruirAlertCard("Solicitudes pendientes", solicitudesPendientes.ToString(CultureInfo.InvariantCulture), "Aprobar o rechazar en Horarios > Control diario.", solicitudesPendientes > 0 ? "danger" : "success"));


            sb.Append(ConstruirAlertCard("Operativos hoy", operativosHoy.ToString(CultureInfo.InvariantCulture), "Personal trabajando actualmente.", "info"));


            sb.Append(ConstruirAlertCard("Vacaciones activas", vacacionesActivas.ToString(CultureInfo.InvariantCulture), "Colaboradores fuera por vacaciones hoy.", vacacionesActivas > 0 ? "warning" : "success"));


            sb.Append(ConstruirAlertCard("Reposos pendientes", repososPendientes.ToString(CultureInfo.InvariantCulture), "Reposos o novedades médicas por revisar.", repososPendientes > 0 ? "warning" : "success"));


            sb.Append(ConstruirAlertCard("Ausentes / fuera", ausentes.ToString(CultureInfo.InvariantCulture), "Personal sin actividad o fuera de jornada.", ausentes > 0 ? "warning" : "success"));


            sb.Append(ConstruirAlertCard("Timbraron entrada", timbraronEntrada.ToString(CultureInfo.InvariantCulture), "Marcaciones detectadas hoy.", "info"));


            sb.Append(ConstruirAlertCard("Sin timbrar", sinTimbrarEntrada.ToString(CultureInfo.InvariantCulture), "Personal activo sin entrada detectada hoy.", sinTimbrarEntrada > 0 ? "danger" : "success"));


            sb.Append(ConstruirAlertCard("Con horas extra", personasHorasExtra.ToString(CultureInfo.InvariantCulture), "Solo colaboradores con horas extra en el periodo.", personasHorasExtra > 0 ? "warning" : "success"));


            sb.Append(ConstruirAlertCard("Con atrasos", personasAtraso.ToString(CultureInfo.InvariantCulture), "Colaboradores con minutos de atraso acumulados.", personasAtraso > 0 ? "warning" : "success"));


            sb.Append(ConstruirAlertCard("Con multas", personasMulta.ToString(CultureInfo.InvariantCulture), "Solo colaboradores con multa registrada o calculada.", personasMulta > 0 ? "warning" : "success"));


            sb.Append(ConstruirAlertCard("Mensajes pendientes", mensajesPendientes.ToString(CultureInfo.InvariantCulture), "Pendientes por revisar en ToDo o mensajes internos.", mensajesPendientes > 0 ? "danger" : "success"));


            sb.Append("</div>");


            return sb.ToString();


        }


        private string ConstruirAlertCard(string titulo, string valor, string ayuda, string severidad)


        {


            string css = "alert-card alert-card-" + HttpUtility.HtmlAttributeEncode(string.IsNullOrWhiteSpace(severidad) ? "info" : severidad);


            return "<div class='" + css + "'>"


                + "<span class='alert-card-title'>" + HttpUtility.HtmlEncode(titulo) + "</span>"


                + "<span class='alert-card-value'>" + HttpUtility.HtmlEncode(valor) + "</span>"


                + "<span class='alert-card-help'>" + HttpUtility.HtmlEncode(ayuda) + "</span>"


                + "</div>";


        }


        private string ConstruirAlertList(IEnumerable<KeyValuePair<string, string>> items, string emptyMessage)


        {


            List<KeyValuePair<string, string>> lista = items != null ? items.ToList() : new List<KeyValuePair<string, string>>();


            if (!lista.Any())


                return "<div class='empty-box'>" + HttpUtility.HtmlEncode(emptyMessage) + "</div>";


            StringBuilder sb = new StringBuilder();


            sb.Append("<div class='alert-list'>");


            foreach (KeyValuePair<string, string> item in lista)


            {


                sb.Append("<div class='alert-list-row'>");


                sb.Append("<span>" + HttpUtility.HtmlEncode(item.Key) + "</span>");


                sb.Append("<strong>" + HttpUtility.HtmlEncode(item.Value) + "</strong>");


                sb.Append("</div>");


            }


            sb.Append("</div>");


            return sb.ToString();


        }


        private string ConstruirGraficoRankingHtml(IEnumerable<KeyValuePair<string, decimal>> items, string tipo, string mensajeVacio, string sufijo)


        {


            List<KeyValuePair<string, decimal>> lista = items != null ? items.Where(i => i.Value > 0).ToList() : new List<KeyValuePair<string, decimal>>();


            if (!lista.Any())


                return "<div class='empty-box'>" + HttpUtility.HtmlEncode(mensajeVacio) + "</div>";


            JavaScriptSerializer serializer = new JavaScriptSerializer();


            string labelsJson = HttpUtility.HtmlAttributeEncode(serializer.Serialize(lista.Select(i => i.Key).ToArray()));


            string valuesJson = HttpUtility.HtmlAttributeEncode(serializer.Serialize(lista.Select(i => Math.Round(i.Value, 2)).ToArray()));


            StringBuilder sb = new StringBuilder();


            sb.Append("<div class='mini-chart-wrap'>");


            sb.Append("<canvas class='dynamic-chart' data-type='" + HttpUtility.HtmlAttributeEncode(tipo) + "' data-axis='y' data-suffix='" + HttpUtility.HtmlAttributeEncode(sufijo ?? string.Empty) + "' data-labels='" + labelsJson + "' data-values='" + valuesJson + "'></canvas>");


            sb.Append("</div>");


            sb.Append(ConstruirAlertList(lista.Select(i => new KeyValuePair<string, string>(i.Key, i.Value.ToString("0.##", CultureInfo.InvariantCulture) + (string.IsNullOrWhiteSpace(sufijo) ? string.Empty : " " + sufijo))), mensajeVacio));


            return sb.ToString();


        }


        private string ConstruirMarcacionesDiariasHtml(int timbraronEntrada, int sinTimbrarEntrada, int trabajando, int almuerzo, int permiso, int ausente)


        {


            return ConstruirAlertList(new[]


            {


                new KeyValuePair<string, string>("Timbraron entrada", timbraronEntrada.ToString(CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("Sin timbrar entrada", sinTimbrarEntrada.ToString(CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("Trabajando ahora", trabajando.ToString(CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("En almuerzo", almuerzo.ToString(CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("Con permiso", permiso.ToString(CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("Ausentes / fuera", ausente.ToString(CultureInfo.InvariantCulture))


            }, "No hay datos de marcación para hoy.");


        }


        private string ConstruirEstadoAusenciasHtml(int vacacionesActivas, int repososPendientes, int ausentes, DataTable dtAusenciasAutomaticas)


        {


            int automaticas = dtAusenciasAutomaticas != null ? dtAusenciasAutomaticas.Rows.Count : 0;


            return ConstruirAlertList(new[]


            {


                new KeyValuePair<string, string>("Personal en vacaciones hoy", vacacionesActivas.ToString(CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("Reposos por revisar", repososPendientes.ToString(CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("Ausentes detectados", ausentes.ToString(CultureInfo.InvariantCulture)),


                new KeyValuePair<string, string>("Ausencias automáticas pendientes", automaticas.ToString(CultureInfo.InvariantCulture))


            }, "No hay ausencias relevantes para mostrar.");


        }


        private string ConstruirMultasColaboradoresHtml(DataTable dtTopMultas, DataTable dtGerencial)


        {


            IEnumerable<KeyValuePair<string, decimal>> fuente = Enumerable.Empty<KeyValuePair<string, decimal>>();


            if (dtTopMultas != null && dtTopMultas.Rows.Count > 0)


            {


                fuente = dtTopMultas.AsEnumerable()


                    .Where(r => ValorDecimal(r, "ValorAcumulado") > 0 || ValorEntero(r, "TotalMultas") > 0)


                    .OrderByDescending(r => ValorDecimal(r, "ValorAcumulado"))


                    .Take(8)


                    .Select(r => new KeyValuePair<string, decimal>(ValorTexto(r, "NombreUsuario"), ValorDecimal(r, "ValorAcumulado")));


            }


            else if (dtGerencial != null)


            {


                fuente = dtGerencial.AsEnumerable()


                    .Where(r => ValorDecimal(r, "MultaAtraso") > 0)


                    .OrderByDescending(r => ValorDecimal(r, "MultaAtraso"))


                    .Take(8)


                    .Select(r => new KeyValuePair<string, decimal>(ValorTexto(r, "NombreCompleto"), ValorDecimal(r, "MultaAtraso")));


            }


            return ConstruirGraficoRankingHtml(fuente, "bar", "No hay multas registradas en el periodo.", "USD");


        }


        private DataTable ObtenerMensajesPendientesDashboard(int? usuarioId = null)


        {


            DataTable dt = new DataTable();


            dt.Columns.Add("NombreUsuario", typeof(string));


            dt.Columns.Add("Pendientes", typeof(int));




            string connString = ObtenerConnectionString();


            if (string.IsNullOrWhiteSpace(connString))


                return dt;




            try


            {


                using (SqlConnection conn = new SqlConnection(connString))


                using (SqlCommand cmd = new SqlCommand(@"


                    IF OBJECT_ID('dbo.Todo', 'U') IS NOT NULL


                    BEGIN


                        SELECT TOP 8


                            ISNULL(NULLIF(LTRIM(RTRIM(ISNULL(U.Apellidos, '') + ' ' + ISNULL(U.Nombres, ''))), ''), U.usu_nombre) AS NombreUsuario,


                            COUNT(1) AS Pendientes


                        FROM dbo.Todo T


                        LEFT JOIN Usuario U ON U.usu_secuencial = T.UsuarioId


                        WHERE ISNULL(T.Estado, 'PENDIENTE') IN ('PENDIENTE', 'ABIERTO', 'POR_REVISAR')

                          AND (@UsuarioId IS NULL OR T.UsuarioId = @UsuarioId)


                        GROUP BY ISNULL(NULLIF(LTRIM(RTRIM(ISNULL(U.Apellidos, '') + ' ' + ISNULL(U.Nombres, ''))), ''), U.usu_nombre)


                        ORDER BY COUNT(1) DESC


                    END", conn))


                {


                    cmd.CommandTimeout = 30;
                    cmd.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = (object)usuarioId ?? DBNull.Value;


                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))


                    {


                        da.Fill(dt);


                    }


                }


            }


            catch


            {


                dt.Rows.Clear();


            }




            return dt;


        }


        private string ConstruirMensajesPendientesHtml(DataTable dtMensajesPendientes)


        {


            if (dtMensajesPendientes == null || dtMensajesPendientes.Rows.Count == 0)


                return "<div class='empty-box'>No hay mensajes pendientes por revisar.</div>";


            return ConstruirAlertList(


                dtMensajesPendientes.AsEnumerable()


                    .Where(r => ValorEntero(r, "Pendientes") > 0)


                    .OrderByDescending(r => ValorEntero(r, "Pendientes"))


                    .Take(8)


                    .Select(r => new KeyValuePair<string, string>(ValorTexto(r, "NombreUsuario"), ValorEntero(r, "Pendientes") + " pendientes")),


                "No hay mensajes pendientes por revisar.");


        }




        private int ObtenerSumaEntera(DataTable dt, string columna)


        {


            if (dt == null || !dt.Columns.Contains(columna))


                return 0;





            return dt.AsEnumerable().Sum(r => r[columna] == DBNull.Value ? 0 : Convert.ToInt32(r[columna]));


        }


        private decimal ObtenerSumaDecimal(DataTable dt, string columna)


        {


            if (dt == null || !dt.Columns.Contains(columna))


                return 0m;





            return dt.AsEnumerable().Sum(r => r[columna] == DBNull.Value ? 0m : Convert.ToDecimal(r[columna]));


        }


        private double ObtenerSumaDouble(DataTable dt, string columna)


        {


            if (dt == null || !dt.Columns.Contains(columna))


                return 0d;





            return dt.AsEnumerable().Sum(r => r[columna] == DBNull.Value ? 0d : Convert.ToDouble(r[columna]));


        }


        private string ConstruirStatsHtml(IEnumerable<KeyValuePair<string, string>> items)


        {


            if (items == null || !items.Any())


                return "<div class='empty-box'>Sin información disponible.</div>";





            var labels = items.Select(i => i.Key).ToArray();


            var values = items.Select(i =>
            {


                double val = 0;


                double.TryParse(i.Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out val);


                return val;


            }).ToArray();





            var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();


            string labelsJson = HttpUtility.HtmlAttributeEncode(serializer.Serialize(labels));


            string valuesJson = HttpUtility.HtmlAttributeEncode(serializer.Serialize(values));





            string chartType = items.Count() <= 4 ? "doughnut" : "bar";





            StringBuilder sb = new StringBuilder();


            sb.Append("<div class='summary-panel compact-panel' style='grid-template-columns: 1fr;'>");


            sb.Append($"<canvas class='dynamic-chart' data-type='{chartType}' data-labels='{labelsJson}' data-values='{valuesJson}' style='max-height:240px; width:100%;'></canvas>");


            sb.Append("</div>");


            return sb.ToString();


        }


        private string ConstruirRankingHtml(IEnumerable<KeyValuePair<string, string>> items, string mensajeVacio)


        {


            if (items == null || !items.Any())


                return "<div class='empty-box'>" + HttpUtility.HtmlEncode(mensajeVacio) + "</div>";





            StringBuilder sb = new StringBuilder();


            sb.Append("<div class='stats-list compact-list'>");


            foreach (KeyValuePair<string, string> item in items)


            {


                sb.Append("<div class='stats-item compact-item'>");


                sb.Append("<span>" + HttpUtility.HtmlEncode(item.Key) + "</span>");


                sb.Append("<strong>" + HttpUtility.HtmlEncode(item.Value) + "</strong>");


                sb.Append("</div>");


            }


            sb.Append("</div>");


            return sb.ToString();


        }


        private string ConstruirAlertasDashboard(DataTable dtSolicitudes, DataTable dtGerencial)


        {


            List<KeyValuePair<string, string>> alertas = new List<KeyValuePair<string, string>>();





            if (dtSolicitudes != null && dtSolicitudes.Rows.Count > 0)


            {


                alertas.Add(new KeyValuePair<string, string>("Solicitudes pendientes de aprobación", dtSolicitudes.Rows.Count.ToString()));


                IGrouping<string, DataRow> grupoPendiente = dtSolicitudes.AsEnumerable()


                    .GroupBy(r => Convert.ToString(r["NombreUsuario"]))


                    .OrderByDescending(g => g.Count())


                    .FirstOrDefault();


                if (grupoPendiente != null)


                    alertas.Add(new KeyValuePair<string, string>(grupoPendiente.Key, grupoPendiente.Count() + " gestiones"));


            }





            if (dtGerencial != null && dtGerencial.Rows.Count > 0)


            {


                DataRow mayorIngreso = dtGerencial.AsEnumerable()


                    .Where(r => Convert.ToInt32(r["AtrasoMinutos"]) > 0)


                    .OrderByDescending(r => Convert.ToInt32(r["AtrasoMinutos"]))


                    .FirstOrDefault();


                if (mayorIngreso != null)


                {


                    alertas.Add(new KeyValuePair<string, string>(


                        "Mayor atraso de ingreso: " + Convert.ToString(mayorIngreso["NombreCompleto"]),


                        Convert.ToInt32(mayorIngreso["AtrasoMinutos"]) + " min"));


                }





                DataRow mayorAlmuerzo = dtGerencial.AsEnumerable()


                    .Where(r => Convert.ToInt32(r["AtrasoAlmuerzoMinutos"]) > 0)


                    .OrderByDescending(r => Convert.ToInt32(r["AtrasoAlmuerzoMinutos"]))


                    .FirstOrDefault();


                if (mayorAlmuerzo != null)


                {


                    alertas.Add(new KeyValuePair<string, string>(


                        "Almuerzo fuera de horario: " + Convert.ToString(mayorAlmuerzo["NombreCompleto"]),


                        Convert.ToInt32(mayorAlmuerzo["AtrasoAlmuerzoMinutos"]) + " min"));


                }


            }





            return ConstruirRankingHtml(alertas.Take(6), "No hay alertas relevantes para mostrar.");


        }


        private string ConstruirEventosDashboard(DataTable dtVacacionesMes, DataTable dtEventosPersonal, DataTable dtEventosAdmin, DateTime hoy)


        {


            List<System.Tuple<DateTime, string, string>> eventos = new List<System.Tuple<DateTime, string, string>>();





            if (dtEventosPersonal != null)


            {


                foreach (DataRow row in dtEventosPersonal.Rows)


                {


                    string nombre = RepararTextoVisible(Convert.ToString(row["NombreUsuario"]));





                    if (row["FechaNacimiento"] != DBNull.Value)


                    {


                        DateTime nacimiento = Convert.ToDateTime(row["FechaNacimiento"]);


                        int dia = Math.Min(nacimiento.Day, DateTime.DaysInMonth(hoy.Year, nacimiento.Month));


                        DateTime proximoCumple = new DateTime(hoy.Year, nacimiento.Month, dia);


                        if (proximoCumple < hoy)


                        {


                            int diaSiguiente = Math.Min(nacimiento.Day, DateTime.DaysInMonth(hoy.Year + 1, nacimiento.Month));


                            proximoCumple = new DateTime(hoy.Year + 1, nacimiento.Month, diaSiguiente);


                        }





                        if ((proximoCumple - hoy).TotalDays <= 30)


                            eventos.Add(System.Tuple.Create(proximoCumple, nombre, "Cumpleaños"));


                    }





                    if (row["FechaRenovacionContrato"] != DBNull.Value)


                    {


                        DateTime renovacion = Convert.ToDateTime(row["FechaRenovacionContrato"]).Date;


                        if (renovacion >= hoy && (renovacion - hoy).TotalDays <= 45)


                            eventos.Add(System.Tuple.Create(renovacion, nombre, "Renovación de contrato"));


                    }





                    if (row["FechaSalida"] != DBNull.Value)


                    {


                        DateTime salida = Convert.ToDateTime(row["FechaSalida"]).Date;


                        if (salida >= hoy && (salida - hoy).TotalDays <= 45)


                            eventos.Add(System.Tuple.Create(salida, nombre, "Salida registrada"));


                    }


                }


            }





            if (dtVacacionesMes != null)


            {


                foreach (DataRow row in dtVacacionesMes.Rows)


                {


                    string nombre = RepararTextoVisible(Convert.ToString(row["NombreUsuario"]));


                    if (row["FechaInicio"] != DBNull.Value)


                    {


                        DateTime inicio = Convert.ToDateTime(row["FechaInicio"]).Date;


                        if (inicio >= hoy && (inicio - hoy).TotalDays <= 45)


                            eventos.Add(System.Tuple.Create(inicio, nombre, "Inicio de vacaciones"));


                    }





                    if (row["FechaRetorno"] != DBNull.Value)


                    {


                        DateTime retorno = Convert.ToDateTime(row["FechaRetorno"]).Date;


                        if (retorno >= hoy && (retorno - hoy).TotalDays <= 45)


                            eventos.Add(System.Tuple.Create(retorno, nombre, "Retorno de vacaciones"));


                    }


                }


            }





            if (dtEventosAdmin != null)


            {


                foreach (DataRow row in dtEventosAdmin.Rows)


                {


                    if (row["Fecha"] == DBNull.Value)


                        continue;





                    DateTime fechaEvento = Convert.ToDateTime(row["Fecha"]).Date;


                    if (fechaEvento < hoy || (fechaEvento - hoy).TotalDays > 45)


                        continue;





                    string tipoEvento = RepararTextoVisible(Convert.ToString(row["TipoEvento"]));


                    string motivo = RepararTextoVisible(Convert.ToString(row["Motivo"]));


                    string descripcion = string.IsNullOrWhiteSpace(motivo)


                        ? "Administrativo - " + tipoEvento


                        : "Administrativo - " + tipoEvento + " - " + motivo;





                    eventos.Add(System.Tuple.Create(fechaEvento, "Agenda", descripcion));


                }


            }





            return ConstruirRankingHtml(


                eventos.OrderBy(t => t.Item1)


                    .Take(6)


                    .Select(t => new KeyValuePair<string, string>(t.Item1.ToString("dd/MM"), t.Item2 + " Â· " + t.Item3)),


                "No hay eventos próximos dentro del rango de control.");


        }


        private int ObtenerUsuarioSeleccionado(DropDownList ddl)


        {


            if (ddl == null || ddl.SelectedItem == null)


                return 0;





            int usuarioId;


            return int.TryParse(ddl.SelectedValue, out usuarioId) ? usuarioId : 0;


        }


        private List<int> ObtenerUsuariosVestimentaSeleccionados()


        {


            return cblVestimentaUsuarios.Items.Cast<ListItem>()


                .Where(item => item.Selected)


                .Select(item =>


                {


                    int usuarioId;


                    return int.TryParse(item.Value, out usuarioId) ? usuarioId : 0;


                })


                .Where(usuarioId => usuarioId > 0)


                .Distinct()


                .ToList();


        }


        private List<int> ObtenerUsuariosHorarioSeleccionados()


        {


            return cblHorarioUsuarios.Items.Cast<ListItem>()


                .Where(item => item.Selected)


                .Select(item =>


                {


                    int usuarioId;


                    return int.TryParse(item.Value, out usuarioId) ? usuarioId : 0;


                })


                .Where(usuarioId => usuarioId > 0)


                .Distinct()


                .ToList();


        }


        private List<int> ObtenerUsuariosHorarioDestino()


        {


            List<int> usuariosSeleccionados = ObtenerUsuariosHorarioSeleccionados();


            if (usuariosSeleccionados.Count > 0)


                return usuariosSeleccionados;





            int usuarioId = ObtenerUsuarioSeleccionado(ddlUsuariosHorario);


            if (usuarioId > 0)


                usuariosSeleccionados.Add(usuarioId);





            return usuariosSeleccionados.Distinct().ToList();


        }


        private Dictionary<string, int> ConstruirMapaMinutosJustificados(DataTable dtJustificaciones)


        {


            Dictionary<string, int> mapa = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);


            if (dtJustificaciones == null)


                return mapa;





            foreach (DataRow row in dtJustificaciones.Rows)


            {


                int usuarioId = row["UsuarioId"] != DBNull.Value ? Convert.ToInt32(row["UsuarioId"]) : 0;


                if (usuarioId <= 0 || row["Fecha"] == DBNull.Value)


                    continue;





                string subTipo = Convert.ToString(row["SubTipo"]);


                string clave = usuarioId.ToString(CultureInfo.InvariantCulture)


                    + "|"


                    + Convert.ToDateTime(row["Fecha"]).ToString("yyyyMMdd", CultureInfo.InvariantCulture)


                    + "|"


                    + (subTipo ?? string.Empty).Trim().ToUpperInvariant();


                int minutos = row.Table.Columns.Contains("MinutosAprobados") && row["MinutosAprobados"] != DBNull.Value


                    ? Convert.ToInt32(row["MinutosAprobados"])


                    : 0;





                if (mapa.ContainsKey(clave))


                    mapa[clave] += minutos;


                else


                    mapa[clave] = minutos;


            }





            return mapa;


        }


        private int ObtenerMinutosAtrasoPendientes(Dictionary<string, int> mapaJustificaciones, string clave, double minutosReales)


        {


            int minutosAtraso = Math.Max(0, Convert.ToInt32(Math.Floor(minutosReales)));


            if (minutosAtraso <= 0)


                return 0;





            int minutosJustificados = 0;


            if (mapaJustificaciones != null)


                mapaJustificaciones.TryGetValue(clave, out minutosJustificados);





            return Math.Max(0, minutosAtraso - minutosJustificados);


        }


        private decimal CalcularMultaPorSolicitudRechazada(DataRow solicitud, int usuarioId)


        {


            if (solicitud == null || usuarioId <= 0)


                return 0m;





            int minutosSolicitados = solicitud.Table.Columns.Contains("MinutosSolicitados") && solicitud["MinutosSolicitados"] != DBNull.Value


                ? Convert.ToInt32(solicitud["MinutosSolicitados"])


                : 0;





            return CalcularMultaPorMinutos(usuarioId, minutosSolicitados);


        }


        private decimal CalcularMultaPorMinutos(int usuarioId, int minutosSolicitados)


        {


            if (usuarioId <= 0 || minutosSolicitados <= 0)


                return 0m;





            decimal? sueldo = Asistencia_DataAccess.ObtenerSueldoUsuario(usuarioId);


            if (!sueldo.HasValue || sueldo.Value <= 0)


                return 0m;





            string porcentajeTexto = Asistencia_DataAccess.ObtenerParametroGlobal("PorcentajeDescuentoAtraso");


            decimal porcentajeDescuento = 0m;


            if (!string.IsNullOrWhiteSpace(porcentajeTexto))


                decimal.TryParse(porcentajeTexto, NumberStyles.Any, CultureInfo.InvariantCulture, out porcentajeDescuento);





            if (porcentajeDescuento <= 0)


                return 0m;





            decimal valorPorMinuto = sueldo.Value * (porcentajeDescuento / 100m);


            decimal multa = minutosSolicitados * valorPorMinuto;


            return Math.Round(multa, 2, MidpointRounding.AwayFromZero);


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


                return "<div class='empty-box'>No se encontróó información del colaborador seleccionado.</div>";





            DataRow row = dt.Rows[0];


            StringBuilder sb = new StringBuilder();


            sb.Append("<div class='richtext'>");


            sb.Append("<div class='rich-grid'>");


            AgregarItemResumen(sb, "Nombre", Convert.ToString(row["NombreCompleto"]));


            AgregarItemResumen(sb, "Ãrea", Convert.ToString(row["Area"]));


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


        private string CrearCampoHtml(string nombre, string etiqueta, string tipo, string valor, string span = "span-4")


        {


            return "<div class='field " + span + "'>"


                + "<label>" + HttpUtility.HtmlEncode(etiqueta) + "</label>"


                + "<input type='" + HttpUtility.HtmlAttributeEncode(tipo) + "' name='" + HttpUtility.HtmlAttributeEncode(nombre) + "' value='" + HttpUtility.HtmlAttributeEncode(valor ?? string.Empty) + "' class='form-control' />"


                + "</div>";


        }


        private string CrearAreaHtml(string nombre, string etiqueta, string valor, string span = "span-12")


        {


            return "<div class='field " + span + "'>"


                + "<label>" + HttpUtility.HtmlEncode(etiqueta) + "</label>"


                + "<textarea name='" + HttpUtility.HtmlAttributeEncode(nombre) + "' class='admin-textarea'>"


                + HttpUtility.HtmlEncode(valor ?? string.Empty)


                + "</textarea></div>";


        }


        private string CrearSelectHtml(string nombre, string etiqueta, IEnumerable<KeyValuePair<string, string>> opciones, string seleccionado, string span = "span-4")


        {


            StringBuilder sb = new StringBuilder();


            sb.Append("<div class='field ").Append(span).Append("'>");


            sb.Append("<label>").Append(HttpUtility.HtmlEncode(etiqueta)).Append("</label>");


            sb.Append("<select name='").Append(HttpUtility.HtmlAttributeEncode(nombre)).Append("' class='form-control'>");


            sb.Append("<option value=''></option>");


            foreach (KeyValuePair<string, string> opcion in opciones)


            {


                sb.Append("<option value='").Append(HttpUtility.HtmlAttributeEncode(opcion.Key)).Append("'");


                sb.Append(AtributoSelected(string.Equals(opcion.Key, seleccionado ?? string.Empty, StringComparison.OrdinalIgnoreCase)));


                sb.Append(">").Append(HttpUtility.HtmlEncode(opcion.Value)).Append("</option>");


            }


            sb.Append("</select></div>");


            return sb.ToString();


        }


        private string CrearCheckHtml(string nombre, string etiqueta, bool marcado)


        {


            return "<label class='sheet-inline-check'><input type='checkbox' name='" + HttpUtility.HtmlAttributeEncode(nombre) + "' value='1'" + AtributoChecked(marcado) + " />"


                + "<span>" + HttpUtility.HtmlEncode(etiqueta) + "</span></label>";


        }


        private ResumenVacacionesCalculado CalcularResumenVacaciones(DateTime? fechaIngreso, DataTable vacaciones)


        {


            ResumenVacacionesCalculado resumen = new ResumenVacacionesCalculado


            {


                FechaIngreso = fechaIngreso


            };





            if (!fechaIngreso.HasValue)


                return resumen;





            DateTime hoy = Asistencia_DataAccess.ObtenerHoyEcuador();


            DateTime ingreso = fechaIngreso.Value.Date;


            int diasServicio = Math.Max(0, (hoy.Date - ingreso).Days);


            int periodoIndex = diasServicio / 365;


            DateTime periodoInicio = ingreso.AddDays(periodoIndex * 365);


            DateTime periodoFin = periodoInicio.AddDays(364);


            int aniosCompletos = diasServicio / 365;


            decimal diasBase = aniosCompletos >= 5 ? 15m + (aniosCompletos - 4) : 15m;


            decimal diasDisponibles = Math.Max(0m, Math.Round(diasBase - (decimal)Math.Max(0, (periodoFin.Date - hoy.Date).Days) / 30m, 2));


            decimal diasTomados = 0m;





            if (vacaciones != null)


            {


                foreach (DataRow row in vacaciones.Rows)


                {


                    string estado = Convert.ToString(row["EstadoSolicitud"]);


                    if (string.Equals(estado, "RECHAZADA", StringComparison.OrdinalIgnoreCase))


                        continue;





                    DateTime fechaSolicitud = row["FechaInicio"] == DBNull.Value


                        ? DateTime.MinValue


                        : Convert.ToDateTime(row["FechaInicio"]).Date;





                    if (fechaSolicitud < periodoInicio || fechaSolicitud > periodoFin)


                        continue;





                    decimal dias = row["DiasSolicitados"] == DBNull.Value ? 0m : Convert.ToDecimal(row["DiasSolicitados"]);


                    decimal horas = row["HorasSolicitadas"] == DBNull.Value ? 0m : Convert.ToDecimal(row["HorasSolicitadas"]);


                    diasTomados += dias + (horas > 0m ? Math.Round(horas / 8m, 2) : 0m);


                }


            }





            resumen.PeriodoInicio = periodoInicio;


            resumen.PeriodoFin = periodoFin;


            resumen.DiasDisponiblesPeriodo = diasDisponibles;


            resumen.DiasTomadosPeriodo = Math.Round(diasTomados, 2);


            resumen.SaldoAcumulado = Math.Round(diasDisponibles - diasTomados, 2);


            return resumen;


        }


        private string ConstruirFormularioVacaciones(int usuarioId, DataTable vacaciones)


        {


            DateTime? fechaIngreso = null;


            DataTable ficha = usuarioId > 0 ? Administrativo_DataAccess.ObtenerFichaPersonal(usuarioId) : new DataTable();


            if (ficha.Rows.Count > 0 && ficha.Rows[0]["FechaIngreso"] != DBNull.Value)


                fechaIngreso = Convert.ToDateTime(ficha.Rows[0]["FechaIngreso"]);





            ResumenVacacionesCalculado resumen = CalcularResumenVacaciones(fechaIngreso, vacaciones);


            StringBuilder sb = new StringBuilder();


            sb.Append("<div class='summary-panel'>");


            sb.Append("<div class='summary-block'><span class='small-label'>Periodo</span><span class='big-value'>")


                .Append(resumen.PeriodoInicio.HasValue ? resumen.PeriodoInicio.Value.ToString("dd/MM/yyyy") + " - " + resumen.PeriodoFin.Value.ToString("dd/MM/yyyy") : "Sin fecha de ingreso")


                .Append("</span><span class='muted-copy'>Cálculo usando el criterio del archivo de vacaciones.</span></div>");


            sb.Append("<div class='summary-block'><span class='small-label'>Saldo actual</span><span class='big-value'>")


                .Append(resumen.PeriodoInicio.HasValue ? resumen.SaldoAcumulado.ToString("0.##", CultureInfo.InvariantCulture) + " días" : "Pendiente")


                .Append("</span><span class='muted-copy'>Disponibles: ")


                .Append(resumen.DiasDisponiblesPeriodo.ToString("0.##", CultureInfo.InvariantCulture))


                .Append(" | Tomados: ")


                .Append(resumen.DiasTomadosPeriodo.ToString("0.##", CultureInfo.InvariantCulture))


                .Append("</span></div>");


            sb.Append("</div>");


            sb.Append("<div class='sheet-box'><h4>Solicitud</h4><div class='admin-grid' style='gap:12px;'>");


            sb.Append(CrearCampoHtml("vacFechaInicio", "Fecha inicio", "date", ObtenerValorFormulario("vacFechaInicio"), "span-4"));


            sb.Append(CrearCampoHtml("vacFechaRetorno", "Fecha retorno", "date", ObtenerValorFormulario("vacFechaRetorno"), "span-4"));


            sb.Append(CrearCampoHtml("vacDiasSolicitados", "Vacación solicitada (días)", "number", ObtenerValorFormulario("vacDiasSolicitados"), "span-4"));


            sb.Append(CrearCampoHtml("vacHorasSolicitadas", "Por horas", "number", ObtenerValorFormulario("vacHorasSolicitadas"), "span-4"));


            sb.Append("<div class='field span-8'><label>Observación</label><textarea name='vacObservacion' class='admin-textarea'>")


                .Append(HttpUtility.HtmlEncode(ObtenerValorFormulario("vacObservacion")))


                .Append("</textarea></div>");


            sb.Append("<div class='field span-4'><label>Autorización</label>")


                .Append(CrearCheckHtml("vacAutorizadoSinSaldo", "Autorizar aunque supere saldo", ObtenerCheckFormulario("vacAutorizadoSinSaldo")))


                .Append("</div>");


            sb.Append("</div></div>");


            return sb.ToString();


        }


        private string ConstruirFormularioVestimenta()


        {


            DataTable catalogo = Administrativo_DataAccess.ObtenerCatalogoUniformes();


            StringBuilder opciones = new StringBuilder();


            string seleccionado = ObtenerValorFormulario("vestCatalogoId");


            foreach (DataRow row in catalogo.Rows)


            {


                string valor = Convert.ToString(row["IdUniformeCatalogo"]);


                opciones.Append("<option value='").Append(HttpUtility.HtmlAttributeEncode(valor)).Append("'")


                    .Append(AtributoSelected(valor == seleccionado)).Append(">")


                    .Append(HttpUtility.HtmlEncode(Convert.ToString(row["Nombre"]))).Append("</option>");


            }





            StringBuilder sb = new StringBuilder();


            sb.Append("<div class='sheet-box'><h4>Estado del uniforme</h4><div class='admin-grid' style='gap:12px;'>");


            sb.Append("<div class='field span-6'><label>Prenda catálogo</label><select name='vestCatalogoId' class='form-control'><option value=''></option>")


                .Append(opciones)


                .Append("</select></div>");


            sb.Append(CrearCampoHtml("vestTipoPrenda", "Tipo de prenda", "text", ObtenerValorFormulario("vestTipoPrenda"), "span-3"));


            sb.Append(CrearCampoHtml("vestTalla", "Talla", "text", ObtenerValorFormulario("vestTalla"), "span-3"));


            sb.Append(CrearSelectHtml("vestEstadoPrenda", "Estado", new[]


            {


                new KeyValuePair<string,string>("Normal", "Normal"),


                new KeyValuePair<string,string>("Desgastada", "Desgastada"),


                new KeyValuePair<string,string>("Descolorida", "Descolorida"),


                new KeyValuePair<string,string>("Mal estado", "Mal estado"),


                new KeyValuePair<string,string>("Nueva", "Nueva")


            }, ObtenerValorFormulario("vestEstadoPrenda"), "span-3"));


            sb.Append(CrearCampoHtml("vestDiaUso", "Tiempo / día de uso", "text", ObtenerValorFormulario("vestDiaUso"), "span-3"));


            sb.Append(CrearCampoHtml("vestDurabilidadMeses", "Durabilidad (meses)", "number", ObtenerValorFormulario("vestDurabilidadMeses"), "span-3"));


            sb.Append(CrearSelectHtml("vestEstadoRenovacion", "Estado renovación", new[]


            {


                new KeyValuePair<string,string>("Vigente", "Vigente"),


                new KeyValuePair<string,string>("Por renovar", "Por renovar"),


                new KeyValuePair<string,string>("Renovada", "Renovada"),


                new KeyValuePair<string,string>("Pendiente", "Pendiente")


            }, ObtenerValorFormulario("vestEstadoRenovacion"), "span-3"));


            sb.Append(CrearCampoHtml("vestFechaInicio", "Fecha inicio", "date", ObtenerValorFormulario("vestFechaInicio"), "span-3"));


            sb.Append(CrearCampoHtml("vestFechaRenovacion", "Fecha renovación", "date", ObtenerValorFormulario("vestFechaRenovacion"), "span-3"));


            sb.Append(CrearCampoHtml("vestCantidad", "Cantidad", "number", ObtenerValorFormulario("vestCantidad"), "span-2"));


            sb.Append(CrearCampoHtml("vestValorUnitario", "Valor USD", "number", ObtenerValorFormulario("vestValorUnitario"), "span-2"));


            sb.Append(CrearCampoHtml("vestAnticipo", "Anticipo", "number", ObtenerValorFormulario("vestAnticipo"), "span-2"));


            sb.Append("<div class='field span-3'><label>Pedido</label>")


                .Append(CrearCheckHtml("vestPedidoNuevo", "Pedido nuevo", ObtenerCheckFormulario("vestPedidoNuevo")))


                .Append("</div>");


            sb.Append(CrearCampoHtml("vestCotizacion", "Cotización", "text", ObtenerValorFormulario("vestCotizacion"), "span-3"));


            sb.Append(CrearAreaHtml("vestObservacion", "Observación", ObtenerValorFormulario("vestObservacion"), "span-12"));


            sb.Append("</div></div>");


            return sb.ToString();


        }


        private string ConstruirFormularioFicha()


        {


            StringBuilder sb = new StringBuilder();


            sb.Append("<div class='ficha-form-shell'>");


            sb.Append("<div class='ficha-form-grid'>");





            sb.Append("<div class='ficha-card ficha-card-basicos span-12'>");


            sb.Append("<div class='ficha-card-heading'><div class='ficha-card-title'><span class='ficha-card-icon'>ðŸ‘¤</span><div><h4>Datos básicos</h4><small>Identificación, contacto y datos personales principales.</small></div></div><span class='ficha-chip'>Personal</span></div>");


            sb.Append("<div class='admin-grid'>");


            sb.Append(CrearCampoHtml("fichaArea", "Ãrea", "text", ObtenerValorFormulario("fichaArea", ValorFichaActual("Area")), "span-3"));


            sb.Append(CrearCampoHtml("fichaCargo", "Cargo", "text", ObtenerValorFormulario("fichaCargo", ValorFichaActual("Cargo")), "span-3"));


            sb.Append(CrearCampoHtml("fichaJefeInmediato", "Jefe inmediato", "text", ObtenerValorFormulario("fichaJefeInmediato", ValorFichaActual("JefeInmediato")), "span-3"));


            sb.Append(CrearCampoHtml("fichaEstadoPersonal", "Estado personal", "text", ObtenerValorFormulario("fichaEstadoPersonal", ValorFichaActual("EstadoPersonal")), "span-3"));


            sb.Append(CrearCampoHtml("fichaCedulaIdentidad", "Cédula", "text", ObtenerValorFormulario("fichaCedulaIdentidad", ValorFichaActual("CedulaIdentidad")), "span-3"));


            sb.Append(CrearCampoHtml("fichaGenero", "Género", "text", ObtenerValorFormulario("fichaGenero", ValorFichaActual("Genero")), "span-3"));


            sb.Append(CrearCampoHtml("fichaEstadoCivil", "Estado civil", "text", ObtenerValorFormulario("fichaEstadoCivil", ValorFichaActual("EstadoCivil")), "span-3"));


            sb.Append(CrearCampoHtml("fichaFechaNacimiento", "Fecha nacimiento", "date", ObtenerValorFormulario("fichaFechaNacimiento", ValorFichaActual("FechaNacimiento")), "span-3"));


            sb.Append(CrearCampoHtml("fichaMesNacimiento", "Mes nacimiento", "number", ObtenerValorFormulario("fichaMesNacimiento", ValorFichaActual("MesNacimiento")), "span-2"));


            sb.Append(CrearCampoHtml("fichaCiudadNacimiento", "Ciudad nacimiento", "text", ObtenerValorFormulario("fichaCiudadNacimiento", ValorFichaActual("CiudadNacimiento")), "span-4"));


            sb.Append(CrearCampoHtml("fichaProvincia", "Provincia", "text", ObtenerValorFormulario("fichaProvincia", ValorFichaActual("Provincia")), "span-3"));


            sb.Append(CrearCampoHtml("fichaPais", "País", "text", ObtenerValorFormulario("fichaPais", ValorFichaActual("Pais")), "span-3"));


            sb.Append(CrearCampoHtml("fichaDireccion", "Dirección", "text", ObtenerValorFormulario("fichaDireccion", ValorFichaActual("Direccion")), "span-6"));


            sb.Append(CrearCampoHtml("fichaCorreoPersonal", "Correo personal", "email", ObtenerValorFormulario("fichaCorreoPersonal", ValorFichaActual("CorreoPersonal")), "span-3"));


            sb.Append(CrearCampoHtml("fichaCorreoCorporativo", "Correo corporativo", "email", ObtenerValorFormulario("fichaCorreoCorporativo", ValorFichaActual("CorreoCorporativo")), "span-3"));


            sb.Append(CrearCampoHtml("fichaTelefono", "Teléfono", "text", ObtenerValorFormulario("fichaTelefono", ValorFichaActual("Telefono")), "span-3"));


            sb.Append(CrearCampoHtml("fichaCelular", "Celular", "text", ObtenerValorFormulario("fichaCelular", ValorFichaActual("Celular")), "span-3"));


            sb.Append(CrearCampoHtml("fichaTipoSangre", "Tipo sangre", "text", ObtenerValorFormulario("fichaTipoSangre", ValorFichaActual("TipoSangre")), "span-3"));


            sb.Append(CrearCampoHtml("fichaLicenciaConducir", "Licencia conducir", "text", ObtenerValorFormulario("fichaLicenciaConducir", ValorFichaActual("LicenciaConducir")), "span-3"));


            sb.Append(CrearCampoHtml("fichaNombreConyuge", "Nombre cónyuge", "text", ObtenerValorFormulario("fichaNombreConyuge", ValorFichaActual("NombreConyuge")), "span-6"));


            sb.Append("</div></div>");





            sb.Append("<div class='ficha-card ficha-card-laboral span-12'>");


            sb.Append("<div class='ficha-card-heading'><div class='ficha-card-title'><span class='ficha-card-icon'>ðŸ’¼</span><div><h4>Datos laborales y salud</h4><small>Contrato, fechas, sueldo referencial y condiciones médicas relevantes.</small></div></div><span class='ficha-chip'>Laboral</span></div>");


            sb.Append("<div class='admin-grid'>");


            sb.Append(CrearCampoHtml("fichaTipoContrato", "Tipo de contrato", "text", ObtenerValorFormulario("fichaTipoContrato", ValorFichaActual("TipoContrato")), "span-3"));


            sb.Append(CrearCampoHtml("fichaFechaIngreso", "Fecha ingreso", "date", ObtenerValorFormulario("fichaFechaIngreso", ValorFichaActual("FechaIngreso")), "span-3"));


            sb.Append(CrearCampoHtml("fichaFechaSalida", "Fecha salida", "date", ObtenerValorFormulario("fichaFechaSalida", ValorFichaActual("FechaSalida")), "span-3"));


            sb.Append(CrearCampoHtml("fichaFechaRenovacionContrato", "Renovación contrato", "date", ObtenerValorFormulario("fichaFechaRenovacionContrato", ValorFichaActual("FechaRenovacionContrato")), "span-3"));


            sb.Append(CrearCampoHtml("fichaSueldoReferencial", "Sueldo referencial", "number", ObtenerValorFormulario("fichaSueldoReferencial", ValorFichaActual("SueldoReferencial")), "span-3"));


            sb.Append(CrearCampoHtml("fichaDiscapacidad", "Discapacidad", "text", ObtenerValorFormulario("fichaDiscapacidad", ValorFichaActual("Discapacidad")), "span-3"));


            sb.Append(CrearCampoHtml("fichaTipoDiscapacidad", "Tipo discapacidad", "text", ObtenerValorFormulario("fichaTipoDiscapacidad", ValorFichaActual("TipoDiscapacidad")), "span-3"));


            sb.Append(CrearCampoHtml("fichaPorcentajeDiscapacidad", "Porcentaje discapacidad", "number", ObtenerValorFormulario("fichaPorcentajeDiscapacidad", ValorFichaActual("PorcentajeDiscapacidad")), "span-3"));


            sb.Append(CrearAreaHtml("fichaEnfermedades", "Enfermedades", ObtenerValorFormulario("fichaEnfermedades", ValorFichaActual("Enfermedades")), "span-4"));


            sb.Append(CrearAreaHtml("fichaMemorandos", "Memorandos", ObtenerValorFormulario("fichaMemorandos", ValorFichaActual("Memorandos")), "span-4"));


            sb.Append(CrearAreaHtml("fichaObservaciones", "Observaciones", ObtenerValorFormulario("fichaObservaciones", ValorFichaActual("Observaciones")), "span-4"));


            sb.Append("</div></div>");





            sb.Append("<div class='ficha-card ficha-card-academica span-6'>");


            sb.Append("<div class='ficha-card-heading'><div class='ficha-card-title'><span class='ficha-card-icon'>ðŸŽ“</span><div><h4>Información académica</h4><small>Formación, carrera, título y cursos registrados.</small></div></div><span class='ficha-chip'>Estudios</span></div>");


            sb.Append("<div class='admin-grid'>");


            sb.Append(CrearCampoHtml("fichaNivelAcademico", "Nivel académico", "text", ObtenerValorFormulario("fichaNivelAcademico", ValorFichaActual("NivelAcademico")), "span-6"));


            sb.Append(CrearCampoHtml("fichaInstitucionAcademica", "Institución", "text", ObtenerValorFormulario("fichaInstitucionAcademica", ValorFichaActual("InstitucionAcademica")), "span-6"));


            sb.Append(CrearCampoHtml("fichaCarreraAcademica", "Carrera", "text", ObtenerValorFormulario("fichaCarreraAcademica", ValorFichaActual("CarreraAcademica")), "span-6"));


            sb.Append(CrearCampoHtml("fichaTituloAcademico", "Título", "text", ObtenerValorFormulario("fichaTituloAcademico", ValorFichaActual("TituloAcademico")), "span-6"));


            for (int i = 1; i <= 4; i++)


            {


                sb.Append(CrearCampoHtml("fichaCurso" + i, "Curso " + i, "text", ObtenerValorFormulario("fichaCurso" + i, ValorFichaActual("Curso" + i)), "span-8"));


                sb.Append(CrearCampoHtml("fichaCurso" + i + "Anio", "Año " + i, "number", ObtenerValorFormulario("fichaCurso" + i + "Anio", ValorFichaActual("Curso" + i + "Anio")), "span-4"));


            }


            sb.Append("</div></div>");





            sb.Append("<div class='ficha-card ficha-card-emergencia span-6'>");


            sb.Append("<div class='ficha-card-heading'><div class='ficha-card-title'><span class='ficha-card-icon'>ðŸš‘</span><div><h4>Emergencia y banco</h4><small>Contacto de emergencia y datos bancarios para gestión interna.</small></div></div><span class='ficha-chip'>Soporte</span></div>");


            sb.Append("<div class='admin-grid'>");


            sb.Append(CrearCampoHtml("fichaContactoEmergenciaNombre", "Contacto emergencia", "text", ObtenerValorFormulario("fichaContactoEmergenciaNombre", ValorFichaActual("ContactoEmergenciaNombre")), "span-6"));


            sb.Append(CrearCampoHtml("fichaContactoEmergenciaTelefono", "Teléfono emergencia", "text", ObtenerValorFormulario("fichaContactoEmergenciaTelefono", ValorFichaActual("ContactoEmergenciaTelefono")), "span-6"));


            sb.Append(CrearCampoHtml("fichaBanco", "Banco", "text", ObtenerValorFormulario("fichaBanco", ValorFichaActual("Banco")), "span-4"));


            sb.Append(CrearCampoHtml("fichaNumeroCuenta", "Número cuenta", "text", ObtenerValorFormulario("fichaNumeroCuenta", ValorFichaActual("NumeroCuenta")), "span-4"));


            sb.Append(CrearCampoHtml("fichaTipoCuenta", "Tipo cuenta", "text", ObtenerValorFormulario("fichaTipoCuenta", ValorFichaActual("TipoCuenta")), "span-4"));


            sb.Append("</div></div>");





            sb.Append("<div class='ficha-card ficha-card-familia span-12'>");


            sb.Append("<div class='ficha-card-heading'><div class='ficha-card-title'><span class='ficha-card-icon'>ðŸ‘¨â€ðŸ‘©â€ðŸ‘§</span><div><h4>Cargas familiares</h4><small>Cada carga queda agrupada en una mini tarjeta para no mezclar nombres, género y nacimiento.</small></div></div><span class='ficha-chip'>Familia</span></div>");


            sb.Append("<div class='ficha-family-grid'>");


            for (int i = 1; i <= 6; i++)


            {


                sb.Append("<div class='ficha-family-item'>");


                sb.Append("<span class='ficha-family-item-title'>Carga " + i + "</span>");


                sb.Append("<div class='admin-grid'>");


                sb.Append(CrearCampoHtml("fichaCarga" + i + "Nombre", "Nombre", "text", ObtenerValorFormulario("fichaCarga" + i + "Nombre", ValorFichaActual("Carga" + i + "Nombre")), "span-5"));


                sb.Append(CrearCampoHtml("fichaCarga" + i + "Genero", "Género", "text", ObtenerValorFormulario("fichaCarga" + i + "Genero", ValorFichaActual("Carga" + i + "Genero")), "span-3"));


                sb.Append(CrearCampoHtml("fichaCarga" + i + "FechaNacimiento", "Nacimiento", "date", ObtenerValorFormulario("fichaCarga" + i + "FechaNacimiento", ValorFichaActual("Carga" + i + "FechaNacimiento")), "span-4"));


                sb.Append("</div></div>");


            }


            sb.Append("</div></div>");





            sb.Append("</div>");


            sb.Append("</div>");


            return sb.ToString();


        }


        private void CargarVacacionesSeleccionadas()


        {


            try


            {


                int usuarioId = ObtenerUsuarioSeleccionado(ddlVacacionesUsuario);


                DataTable dt = usuarioId > 0 ? Administrativo_DataAccess.ObtenerVacacionesUsuario(usuarioId) : new DataTable();


                gridVacaciones.DataSource = dt;


                gridVacaciones.DataBind();


                litVacacionesFormulario.Text = ConstruirFormularioVacaciones(usuarioId, dt);


                hfFechasVacaciones.Value = string.Empty;


                txtFechaVacaciones.Text = string.Empty;


            }


            catch


            {


                gridVacaciones.DataSource = null;


                gridVacaciones.DataBind();


                litVacacionesFormulario.Text = "<div class='empty-box'>No se pudo cargar el formulario de vacaciones.</div>";


            }


        }


        private void CargarVestimentaSeleccionada()


        {


            try


            {


                List<int> usuariosSeleccionados = ObtenerUsuariosVestimentaSeleccionados();


                DataTable dt = Administrativo_DataAccess.ObtenerVestimentaUsuarios(usuariosSeleccionados);


                gridVestimenta.DataSource = dt;


                gridVestimenta.DataBind();


                litVestimentaFormulario.Text = ConstruirFormularioVestimenta();


            }


            catch


            {


                gridVestimenta.DataSource = null;


                gridVestimenta.DataBind();


                litVestimentaFormulario.Text = "<div class='empty-box'>No se pudo cargar el formulario de uniformes.</div>";


            }


        }


        private void CargarEventosAdministrativos()


        {


            try


            {


                gridEventos.DataSource = Administrativo_DataAccess.ObtenerEventosAdministrativos();


                gridEventos.DataBind();


            }


            catch


            {


                gridEventos.DataSource = null;


                gridEventos.DataBind();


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


                fichaActual.Clear();


                int usuarioId = ObtenerUsuarioSeleccionado(ddlFichaUsuario);


                if (usuarioId <= 0)


                {


                    litFichaResumen.Text = "<div class='empty-box'>No hay colaborador seleccionado.</div>";


                    litFichaVacaciones.Text = "<div class='empty-box'>Sin datos.</div>";


                    litFichaVestimenta.Text = "<div class='empty-box'>Sin datos.</div>";


                    litFichaMultas.Text = "<div class='empty-box'>Sin datos.</div>";


                    litFichaFormulario.Text = "<div class='empty-box'>Seleccione un colaborador para editar su ficha.</div>";


                    gridHistorialSalarial.DataSource = null;


                    gridHistorialSalarial.DataBind();


                    return;


                }





                DataTable ficha = Administrativo_DataAccess.ObtenerFichaPersonal(usuarioId);


                if (ficha.Rows.Count == 0)


                    return;





                DataRow row = ficha.Rows[0];


                foreach (DataColumn column in ficha.Columns)


                {


                    object valor = row[column];


                    if (valor == DBNull.Value)


                    {


                        fichaActual[column.ColumnName] = string.Empty;


                    }


                    else if (valor is DateTime fecha)


                    {


                        fichaActual[column.ColumnName] = fecha.ToString("yyyy-MM-dd");


                    }


                    else if (valor is decimal || valor is double || valor is float)


                    {


                        fichaActual[column.ColumnName] = Convert.ToDecimal(valor).ToString("0.##", CultureInfo.InvariantCulture);


                    }


                    else


                    {


                        fichaActual[column.ColumnName] = Convert.ToString(valor);


                    }


                }





                litFichaFormulario.Text = ConstruirFormularioFicha();


                litFichaResumen.Text = ConstruirBloqueResumenUsuario(usuarioId, false);





                DataTable vacaciones = Administrativo_DataAccess.ObtenerVacacionesUsuario(usuarioId);


                DataTable vestimenta = Administrativo_DataAccess.ObtenerVestimentaUsuario(usuarioId);


                DataTable multas = Administrativo_DataAccess.ObtenerMultasUsuario(usuarioId);





                litFichaVacaciones.Text = ConstruirListaSimple(vacaciones, "FechaInicio", "EstadoSolicitud", "No hay vacaciones registradas.");


                litFichaVestimenta.Text = ConstruirListaSimple(vestimenta, "TipoPrenda", "Observacion", "No hay observaciones de vestimenta.");


                litFichaMultas.Text = ConstruirListaSimple(multas, "Fecha", "Observacion", "No hay multas registradas.");





                gridHistorialSalarial.DataSource = Administrativo_DataAccess.ObtenerHistorialSalarial(usuarioId);


                gridHistorialSalarial.DataBind();


            }


            catch


            {


                litFichaFormulario.Text = "<div class='empty-box'>No se pudo cargar la ficha estructurada.</div>";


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


        private void AplicarHorarioPredeterminado()

        {

            txtHoraEntrada.Text = "09:00";

            txtHoraSalida.Text = "18:00";

        }


        private void ReiniciarFormularioHorario()

        {

            AplicarHorarioPredeterminado();

            txtSalidaAlmuerzo.Text = string.Empty;

            txtEntradaAlmuerzo.Text = string.Empty;

            btnGuardarHorario.Text = "ðŸ’¾ Guardar Horario";

        }


        private void CargarDiasFinSemanaGlobal()


        {


            Asistencia_DataAccess.EliminarFechasFinSemanaVencidas(Asistencia_DataAccess.ObtenerHoyEcuador().Date);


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


            string tipoHorario = Asistencia_DataAccess.ObtenerTipoHorarioUsuario(usuarioId);


            ddlTipoHorarioColaborador.SelectedValue = string.IsNullOrEmpty(tipoHorario) ? "REGULAR" : tipoHorario;





            DataTable dt = Asistencia_DataAccess.ObtenerFechasEntradaTempranaUsuario(usuarioId);


            gridEntradaTemprana.DataSource = dt;


            gridEntradaTemprana.DataBind();


            chkPermitirEntradaTemprana.Checked = dt.Rows.Count > 0;


            hfFechasEntradaTemprana.Value = string.Empty;


            txtFechaEntradaTemprana.Text = string.Empty;


            CargarFechasHorarioEspecialUsuario(usuarioId);


        }


        protected void ddlUsuariosHorario_SelectedIndexChanged(object sender, EventArgs e)


        {


            int usuarioId = ObtenerUsuarioSeleccionado(ddlUsuariosHorario);


            SincronizarUsuarioSeleccionado(usuarioId);


            RecargarTodasLasSecciones();


            ReiniciarFormularioHorario();








            txtFechaEntradaTemprana.Text = "";


            hfFechasEntradaTemprana.Value = "";


            txtFechaHorarioEspecial.Text = "";


            hfFechasHorarioEspecial.Value = "";


            btnGuardarHorario.Text = "ðŸ’¾ Guardar Horario";


        }


        protected void btnGuardarHorario_Click(object sender, EventArgs e)


        {


            try


            {


                List<int> usuariosDestino = ObtenerUsuariosHorarioDestino();


                if (usuariosDestino.Count == 0)


                {


                    MostrarMensajeAlert("Seleccione al menos un colaborador para aplicar el horario.");


                    return;


                }


                if (string.IsNullOrEmpty(txtHoraEntrada.Text) || string.IsNullOrEmpty(txtHoraSalida.Text))


                {


                    MostrarMensajeAlert("Debe especificar la Hora de Entrada y la Hora de Salida.");


                    return;


                }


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





                foreach (int usuarioId in usuariosDestino)


                {


                    if (diaSemana == 0)


                    {


                        for (int dia = 1; dia <= 5; dia++)


                        {


                            ok = Asistencia_DataAccess.GuardarHorarioUsuario(usuarioId, dia, entrada, salidaAlm, entradaAlm, salida) && ok;


                        }


                    }


                    else


                    {


                        ok = Asistencia_DataAccess.GuardarHorarioUsuario(usuarioId, diaSemana, entrada, salidaAlm, entradaAlm, salida) && ok;


                    }


                }





                if (ok)


                {


                    string mensajeHorario = diaSemana == 0 ? "Horario guardado para lunes a viernes" : "Horario guardado correctamente";


                    MostrarMensajeAlert(usuariosDestino.Count == 1


                        ? mensajeHorario + "."


                        : mensajeHorario + " para " + usuariosDestino.Count + " colaboradores.");





                    ReiniciarFormularioHorario();








                    btnGuardarHorario.Text = "ðŸ’¾ Guardar Horario";


                    CargarHorariosUsuarioSeleccionado();


                    CargarResumenAdministrativoGeneral();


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





                                    btnGuardarHorario.Text = "ðŸ’¾ Actualizar Horario";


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





                    ReiniciarFormularioHorario();








                    btnGuardarHorario.Text = "ðŸ’¾ Guardar Horario";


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


                int modificadoPorId = Convert.ToInt32(Session["userId"] ?? Session["UsuarioID"] ?? 0);


                string tipoHorario = ddlTipoHorarioColaborador.SelectedValue;


                sueldoAnterior = Asistencia_DataAccess.ObtenerSueldoUsuario(usuarioId);


                Asistencia_DataAccess.GuardarConfiguracionUsuario(usuarioId, sueldoGuardar, tipoHorario, modificadoPorId);


                Administrativo_DataAccess.RegistrarCambioSalarial(usuarioId, sueldoAnterior, sueldoGuardar, "Actualización desde configuración de horarios.", modificadoPorId);


                MostrarMensajeAlert("Configuración del colaborador guardada correctamente.");


                CargarConfiguracionUsuarioSeleccionado();


                CargarFechasHorarioEspecialUsuario(usuarioId);


                if (ObtenerUsuarioSeleccionado(ddlFichaUsuario) == usuarioId)


                    CargarFichaSeleccionada();


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al guardar configuración del colaborador: " + ex.Message);


            }


        }


        protected void ddlTipoHorarioColaborador_SelectedIndexChanged(object sender, EventArgs e)


        {


        }


        private void CargarFechasHorarioEspecialUsuario(int usuarioId)


        {


            try


            {


                DataTable dt = Asistencia_DataAccess.ObtenerFechasHorarioEspecial(usuarioId);


                gridHorarioEspecial.DataSource = dt;


                gridHorarioEspecial.DataBind();





                List<string> fechas = new List<string>();


                foreach (DataRow row in dt.Rows)


                {


                    fechas.Add(Convert.ToDateTime(row["Fecha"]).ToString("yyyy-MM-dd"));


                }


                hfFechasHorarioEspecial.Value = string.Join(",", fechas);


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al cargar fechas especiales del colaborador: " + ex.Message);


            }


        }


        protected void btnAgregarHorarioEspecial_Click(object sender, EventArgs e)


        {


            try


            {


                if (ddlUsuariosHorario.SelectedItem == null)


                {


                    MostrarMensajeAlert("Seleccione un colaborador.");


                    return;


                }





                int usuarioId = Convert.ToInt32(ddlUsuariosHorario.SelectedValue);


                string fechasRaw = hfFechasHorarioEspecial.Value;


                if (string.IsNullOrWhiteSpace(fechasRaw))


                {


                    MostrarMensajeAlert("No ha seleccionado ninguna fecha en el calendario.");


                    return;


                }





                string[] partes = fechasRaw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);


                int modificadoPorId = Convert.ToInt32(Session["UsuarioID"] ?? Session["userId"] ?? 0);


                foreach (string parte in partes)


                {


                    if (DateTime.TryParseExact(parte.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fecha))


                    {


                        Asistencia_DataAccess.AgregarFechaHorarioEspecial(usuarioId, fecha, modificadoPorId);


                    }


                }





                MostrarMensajeAlert("Días laborables especiales actualizados.");


                CargarFechasHorarioEspecialUsuario(usuarioId);


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al agregar fechas especiales: " + ex.Message);


            }


        }


        protected void gridHorarioEspecial_RowDeleting(object sender, GridViewDeleteEventArgs e)


        {


            try


            {


                int idCalendario = Convert.ToInt32(gridHorarioEspecial.DataKeys[e.RowIndex].Value);


                Asistencia_DataAccess.EliminarFechaHorarioEspecial(idCalendario);


                int usuarioId = Convert.ToInt32(ddlUsuariosHorario.SelectedValue);


                CargarFechasHorarioEspecialUsuario(usuarioId);


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al quitar fecha especial: " + ex.Message);


            }


        }


        private void CargarParametrosGlobales()


        {


            try


            {


                string porcentaje = Asistencia_DataAccess.ObtenerParametroGlobal("PorcentajeDescuentoAtraso");


                txtDescuentoAtraso.Text = !string.IsNullOrEmpty(porcentaje) ? porcentaje : "10.00";


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al cargar parámetros globales: " + ex.Message);


            }


        }


        protected void btnGuardarParametros_Click(object sender, EventArgs e)


        {


            try


            {


                string valor = txtDescuentoAtraso.Text.Trim();


                if (string.IsNullOrEmpty(valor))


                {


                    MostrarMensajeAlert("El porcentaje de descuento no puede estar vacío.");


                    return;


                }





                if (!decimal.TryParse(valor, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal porcentaje) &&


                    !decimal.TryParse(valor, NumberStyles.Any, new CultureInfo("es-EC"), out porcentaje))


                {


                    MostrarMensajeAlert("El porcentaje de descuento debe ser un número decimal válido.");


                    return;


                }





                if (porcentaje < 0 || porcentaje > 100)


                {


                    MostrarMensajeAlert("El porcentaje de descuento debe estar entre 0 y 100.");


                    return;


                }





                int modificadoPorId = Convert.ToInt32(Session["UsuarioID"] ?? Session["userId"] ?? 0);


                string valorAGuardar = porcentaje.ToString("0.00", CultureInfo.InvariantCulture);


                Asistencia_DataAccess.GuardarParametroGlobal("PorcentajeDescuentoAtraso", valorAGuardar, modificadoPorId);


                MostrarMensajeAlert("Parámetros globales guardados correctamente.");


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al guardar parámetros globales: " + ex.Message);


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





            RecargarTodasLasSecciones();


        }


        private void RecargarTodasLasSecciones()


        {


            CargarResumenPersonal();


            CargarDiasFinSemanaGlobal();


            CargarConfiguracionUsuarioSeleccionado();


            CargarHorariosUsuarioSeleccionado();


            CargarVacacionesSeleccionadas();


            CargarVestimentaSeleccionada();


            CargarEventosAdministrativos();


            CargarMultasSeleccionadas();


            CargarFichaSeleccionada();


            CargarReportesGenerales();


        }


        private void SincronizarUsuarioSeleccionado(int usuarioId)


        {


            SeleccionarValorSiExiste(ddlPersonalUsuario, usuarioId);


            SeleccionarValorSiExiste(ddlUsuariosHorario, usuarioId);


            SeleccionarValorSiExiste(cblHorarioUsuarios, usuarioId);


            SeleccionarValorSiExiste(ddlVacacionesUsuario, usuarioId);


            SeleccionarValorSiExiste(cblVestimentaUsuarios, usuarioId);


            SeleccionarValorSiExiste(ddlMultasUsuario, usuarioId);


            SeleccionarValorSiExiste(ddlFichaUsuario, usuarioId);


            SeleccionarValorSiExiste(ddlRolPagoUsuario, usuarioId);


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


        private void SeleccionarValorSiExiste(CheckBoxList cbl, int usuarioId)


        {


            if (cbl == null)


                return;





            string valor = usuarioId.ToString();


            foreach (ListItem item in cbl.Items)


            {


                item.Selected = item.Value == valor;


            }


        }


        protected void ddlDashboardUsuario_SelectedIndexChanged(object sender, EventArgs e)


        {


            resumenAdministrativoCargado = false;


            hfActiveTab.Value = "tab-personal";


            CargarDatosDashboard();


        }


        protected void ddlPersonalUsuario_SelectedIndexChanged(object sender, EventArgs e)


        {


            int usuarioId = ObtenerUsuarioSeleccionado(ddlPersonalUsuario);


            SincronizarUsuarioSeleccionado(usuarioId);


            RecargarTodasLasSecciones();


        }


        protected void ddlVacacionesUsuario_SelectedIndexChanged(object sender, EventArgs e)


        {


            int usuarioId = ObtenerUsuarioSeleccionado(ddlVacacionesUsuario);


            SincronizarUsuarioSeleccionado(usuarioId);


            RecargarTodasLasSecciones();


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





                if (!TryParseHtmlDate(Request.Form["vacFechaInicio"], out DateTime fechaInicio))


                {


                    MostrarMensajeAlert("La fecha de inicio de vacaciones no es válida.");


                    return;


                }


                if (!TryParseHtmlDate(Request.Form["vacFechaRetorno"], out DateTime fechaRetorno))


                {


                    MostrarMensajeAlert("La fecha de retorno no es válida.");


                    return;


                }


                if (fechaRetorno.Date < fechaInicio.Date)


                {


                    MostrarMensajeAlert("La fecha de retorno no puede ser menor que la fecha de inicio.");


                    return;


                }





                decimal diasSolicitados = TryParseDecimalFlexible(Request.Form["vacDiasSolicitados"]) ?? 0m;


                decimal? horasSolicitadas = TryParseDecimalFlexible(Request.Form["vacHorasSolicitadas"]);


                if (diasSolicitados <= 0m && (!horasSolicitadas.HasValue || horasSolicitadas.Value <= 0m))


                {


                    MostrarMensajeAlert("Ingrese días solicitados o una cantidad de horas.");


                    return;


                }





                DataTable vacacionesActuales = Administrativo_DataAccess.ObtenerVacacionesUsuario(usuarioId);


                DataTable ficha = Administrativo_DataAccess.ObtenerFichaPersonal(usuarioId);


                DateTime? fechaIngreso = ficha.Rows.Count > 0 && ficha.Rows[0]["FechaIngreso"] != DBNull.Value


                    ? (DateTime?)Convert.ToDateTime(ficha.Rows[0]["FechaIngreso"])


                    : null;


                ResumenVacacionesCalculado resumen = CalcularResumenVacaciones(fechaIngreso, vacacionesActuales);


                decimal diasEquivalentes = diasSolicitados + ((horasSolicitadas.HasValue && horasSolicitadas.Value > 0m) ? Math.Round(horasSolicitadas.Value / 8m, 2) : 0m);


                bool autorizadoSinSaldo = ObtenerCheckFormulario("vacAutorizadoSinSaldo");


                decimal saldoFinal = resumen.SaldoAcumulado - diasEquivalentes;


                if (!autorizadoSinSaldo && resumen.FechaIngreso.HasValue && saldoFinal < 0m)


                {


                    MostrarMensajeAlert("La solicitud supera el saldo disponible del periodo actual.");


                    return;


                }





                Administrativo_DataAccess.GuardarSolicitudVacacion(


                    usuarioId,


                    fechaInicio,


                    fechaRetorno,


                    diasSolicitados,


                    horasSolicitadas.HasValue && horasSolicitadas.Value > 0m ? horasSolicitadas : null,


                    (Request.Form["vacObservacion"] ?? string.Empty).Trim(),


                    "APROBADA",


                    autorizadoSinSaldo,


                    resumen.PeriodoInicio,


                    resumen.PeriodoFin,


                    resumen.DiasDisponiblesPeriodo,


                    resumen.DiasTomadosPeriodo + diasEquivalentes,


                    resumen.SaldoAcumulado - diasEquivalentes,


                    Convert.ToInt32(Session["userId"]));





                hfFechasVacaciones.Value = string.Empty;


                txtFechaVacaciones.Text = string.Empty;


                CargarVacacionesSeleccionadas();


                CargarResumenAdministrativoGeneral();


                CargarFichaSeleccionada();


                MostrarMensajeAlert("Vacaciones registradas correctamente.");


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


        protected void btnGuardarVestimenta_Click(object sender, EventArgs e)


        {


            try


            {


                List<int> usuariosSeleccionados = ObtenerUsuariosVestimentaSeleccionados();


                if (usuariosSeleccionados.Count == 0)


                {


                    MostrarMensajeAlert("Seleccione al menos un colaborador.");


                    return;


                }





                int? catalogoId = TryParseIntFlexible(Request.Form["vestCatalogoId"]);


                string tipoPrenda = (Request.Form["vestTipoPrenda"] ?? string.Empty).Trim();


                string observacion = (Request.Form["vestObservacion"] ?? string.Empty).Trim();


                if (catalogoId.GetValueOrDefault() <= 0 && string.IsNullOrWhiteSpace(tipoPrenda) && string.IsNullOrWhiteSpace(observacion))


                {


                    MostrarMensajeAlert("Complete al menos la prenda o una observación del uniforme.");


                    return;


                }





                DateTime fechaTemporal;


                DateTime? fechaInicio = TryParseHtmlDate(Request.Form["vestFechaInicio"], out fechaTemporal) ? fechaTemporal : (DateTime?)null;


                DateTime? fechaRenovacion = TryParseHtmlDate(Request.Form["vestFechaRenovacion"], out fechaTemporal) ? fechaTemporal : (DateTime?)null;


                string estadoPrenda = (Request.Form["vestEstadoPrenda"] ?? string.Empty).Trim();


                string diaUso = (Request.Form["vestDiaUso"] ?? string.Empty).Trim();


                int? durabilidadMeses = TryParseIntFlexible(Request.Form["vestDurabilidadMeses"]);


                string estadoRenovacion = (Request.Form["vestEstadoRenovacion"] ?? string.Empty).Trim();


                bool pedidoNuevo = ObtenerCheckFormulario("vestPedidoNuevo");


                string cotizacion = (Request.Form["vestCotizacion"] ?? string.Empty).Trim();


                int? cantidad = TryParseIntFlexible(Request.Form["vestCantidad"]);


                decimal? valorUnitario = TryParseDecimalFlexible(Request.Form["vestValorUnitario"]);


                decimal? anticipo = TryParseDecimalFlexible(Request.Form["vestAnticipo"]);


                string talla = (Request.Form["vestTalla"] ?? string.Empty).Trim();


                int registradoPorId = Convert.ToInt32(Session["userId"]);





                foreach (int usuarioId in usuariosSeleccionados)


                {


                    Administrativo_DataAccess.GuardarVestimentaDetalle(


                        usuarioId,


                        catalogoId,


                        tipoPrenda,


                        estadoPrenda,


                        diaUso,


                        durabilidadMeses,


                        fechaInicio,


                        fechaRenovacion,


                        estadoRenovacion,


                        pedidoNuevo,


                        cotizacion,


                        cantidad,


                        valorUnitario,


                        anticipo,


                        talla,


                        observacion,


                        registradoPorId);


                }





                CargarVestimentaSeleccionada();


                CargarResumenAdministrativoGeneral();


                CargarFichaSeleccionada();


                CargarReportesGenerales();


                MostrarMensajeAlert(usuariosSeleccionados.Count == 1


                    ? "Registro de uniforme guardado correctamente."


                    : "Registro de uniforme guardado para " + usuariosSeleccionados.Count + " colaboradores.");


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al guardar vestimenta: " + ex.Message);


            }


        }


        protected void btnActualizarVestimentaSeleccion_Click(object sender, EventArgs e)


        {


            CargarVestimentaSeleccionada();


        }


        protected void btnGuardarEvento_Click(object sender, EventArgs e)


        {


            try


            {


                DateTime fechaEvento;


                if (!TryParseHtmlDate(txtFechaEvento.Text, out fechaEvento))


                {


                    MostrarMensajeAlert("La fecha del evento no es vÃƒÂ¡lida.");


                    return;


                }





                string tipoEvento = ddlTipoEvento.SelectedValue;


                string motivo = txtMotivoEvento.Text.Trim();


                if (string.IsNullOrWhiteSpace(tipoEvento))


                {


                    MostrarMensajeAlert("Seleccione el tipo de evento.");


                    return;


                }





                if (string.IsNullOrWhiteSpace(motivo))


                {


                    MostrarMensajeAlert("Ingrese el motivo del evento.");


                    return;


                }





                int registradoPorId = Convert.ToInt32(Session["UsuarioID"] ?? Session["userId"] ?? 0);


                Administrativo_DataAccess.GuardarEventoAdministrativo(tipoEvento, fechaEvento, motivo, registradoPorId);


                txtFechaEvento.Text = string.Empty;


                txtMotivoEvento.Text = string.Empty;


                CargarEventosAdministrativos();


                CargarResumenAdministrativoGeneral();


                CargarReportesGenerales();


                DateTime hoy = Asistencia_DataAccess.ObtenerHoyEcuador();


                CargarDashboardComplementario(hoy.Year, hoy.Month);


                MostrarMensajeAlert("Evento registrado correctamente.");


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al guardar evento: " + ex.Message);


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


        protected void gridEventos_RowDeleting(object sender, GridViewDeleteEventArgs e)


        {


            try


            {


                int idEvento = Convert.ToInt32(gridEventos.DataKeys[e.RowIndex].Value);


                int registradoPorId = Convert.ToInt32(Session["UsuarioID"] ?? Session["userId"] ?? 0);


                Administrativo_DataAccess.EliminarEventoAdministrativo(idEvento, registradoPorId);


                CargarEventosAdministrativos();


                CargarResumenAdministrativoGeneral();


                CargarReportesGenerales();


                DateTime hoy = Asistencia_DataAccess.ObtenerHoyEcuador();


                CargarDashboardComplementario(hoy.Year, hoy.Month);


                MostrarMensajeAlert("Evento eliminado correctamente.");


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al eliminar evento: " + ex.Message);


            }


        }


        protected void ddlMultasUsuario_SelectedIndexChanged(object sender, EventArgs e)


        {


            int usuarioId = ObtenerUsuarioSeleccionado(ddlMultasUsuario);


            SincronizarUsuarioSeleccionado(usuarioId);


            RecargarTodasLasSecciones();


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


            int usuarioId = ObtenerUsuarioSeleccionado(ddlFichaUsuario);


            SincronizarUsuarioSeleccionado(usuarioId);


            RecargarTodasLasSecciones();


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





                DateTime fechaTemporal;


                DateTime? fechaIngreso = TryParseHtmlDate(Request.Form["fichaFechaIngreso"], out fechaTemporal) ? fechaTemporal : (DateTime?)null;


                DateTime? fechaNacimiento = TryParseHtmlDate(Request.Form["fichaFechaNacimiento"], out fechaTemporal) ? fechaTemporal : (DateTime?)null;


                DateTime? fechaSalida = TryParseHtmlDate(Request.Form["fichaFechaSalida"], out fechaTemporal) ? fechaTemporal : (DateTime?)null;


                DateTime? fechaRenovacionContrato = TryParseHtmlDate(Request.Form["fichaFechaRenovacionContrato"], out fechaTemporal) ? fechaTemporal : (DateTime?)null;





                Administrativo_DataAccess.GuardarFichaPersonal(


                    usuarioId,


                    (Request.Form["fichaArea"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCargo"] ?? string.Empty).Trim(),


                    (Request.Form["fichaJefeInmediato"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCorreoCorporativo"] ?? string.Empty).Trim(),


                    (Request.Form["fichaTelefono"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCelular"] ?? string.Empty).Trim(),


                    (Request.Form["fichaTipoContrato"] ?? string.Empty).Trim(),


                    fechaIngreso,


                    (Request.Form["fichaObservaciones"] ?? string.Empty).Trim(),


                    Convert.ToInt32(Session["userId"]));





                Administrativo_DataAccess.GuardarFichaPersonalComplementaria(


                    usuarioId,


                    (Request.Form["fichaEstadoPersonal"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCedulaIdentidad"] ?? string.Empty).Trim(),


                    (Request.Form["fichaGenero"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCiudadNacimiento"] ?? string.Empty).Trim(),


                    (Request.Form["fichaPais"] ?? string.Empty).Trim(),


                    (Request.Form["fichaProvincia"] ?? string.Empty).Trim(),


                    fechaNacimiento,


                    TryParseIntFlexible(Request.Form["fichaMesNacimiento"]),


                    (Request.Form["fichaEstadoCivil"] ?? string.Empty).Trim(),


                    (Request.Form["fichaDireccion"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCorreoPersonal"] ?? string.Empty).Trim(),


                    (Request.Form["fichaTipoSangre"] ?? string.Empty).Trim(),


                    (Request.Form["fichaLicenciaConducir"] ?? string.Empty).Trim(),


                    (Request.Form["fichaNombreConyuge"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCarga1Nombre"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCarga1Genero"] ?? string.Empty).Trim(),


                    TryParseHtmlDate(Request.Form["fichaCarga1FechaNacimiento"], out fechaTemporal) ? fechaTemporal : (DateTime?)null,


                    (Request.Form["fichaCarga2Nombre"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCarga2Genero"] ?? string.Empty).Trim(),


                    TryParseHtmlDate(Request.Form["fichaCarga2FechaNacimiento"], out fechaTemporal) ? fechaTemporal : (DateTime?)null,


                    (Request.Form["fichaCarga3Nombre"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCarga3Genero"] ?? string.Empty).Trim(),


                    TryParseHtmlDate(Request.Form["fichaCarga3FechaNacimiento"], out fechaTemporal) ? fechaTemporal : (DateTime?)null,


                    (Request.Form["fichaCarga4Nombre"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCarga4Genero"] ?? string.Empty).Trim(),


                    TryParseHtmlDate(Request.Form["fichaCarga4FechaNacimiento"], out fechaTemporal) ? fechaTemporal : (DateTime?)null,


                    (Request.Form["fichaCarga5Nombre"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCarga5Genero"] ?? string.Empty).Trim(),


                    TryParseHtmlDate(Request.Form["fichaCarga5FechaNacimiento"], out fechaTemporal) ? fechaTemporal : (DateTime?)null,


                    (Request.Form["fichaCarga6Nombre"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCarga6Genero"] ?? string.Empty).Trim(),


                    TryParseHtmlDate(Request.Form["fichaCarga6FechaNacimiento"], out fechaTemporal) ? fechaTemporal : (DateTime?)null,


                    (Request.Form["fichaNivelAcademico"] ?? string.Empty).Trim(),


                    (Request.Form["fichaInstitucionAcademica"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCarreraAcademica"] ?? string.Empty).Trim(),


                    (Request.Form["fichaTituloAcademico"] ?? string.Empty).Trim(),


                    (Request.Form["fichaCurso1"] ?? string.Empty).Trim(),


                    TryParseIntFlexible(Request.Form["fichaCurso1Anio"]),


                    (Request.Form["fichaCurso2"] ?? string.Empty).Trim(),


                    TryParseIntFlexible(Request.Form["fichaCurso2Anio"]),


                    (Request.Form["fichaCurso3"] ?? string.Empty).Trim(),


                    TryParseIntFlexible(Request.Form["fichaCurso3Anio"]),


                    (Request.Form["fichaCurso4"] ?? string.Empty).Trim(),


                    TryParseIntFlexible(Request.Form["fichaCurso4Anio"]),


                    fechaSalida,


                    fechaRenovacionContrato,


                    TryParseDecimalFlexible(Request.Form["fichaSueldoReferencial"]),


                    (Request.Form["fichaDiscapacidad"] ?? string.Empty).Trim(),


                    (Request.Form["fichaTipoDiscapacidad"] ?? string.Empty).Trim(),


                    TryParseDecimalFlexible(Request.Form["fichaPorcentajeDiscapacidad"]),


                    (Request.Form["fichaEnfermedades"] ?? string.Empty).Trim(),


                    (Request.Form["fichaMemorandos"] ?? string.Empty).Trim(),


                    (Request.Form["fichaContactoEmergenciaNombre"] ?? string.Empty).Trim(),


                    (Request.Form["fichaContactoEmergenciaTelefono"] ?? string.Empty).Trim(),


                    (Request.Form["fichaBanco"] ?? string.Empty).Trim(),


                    (Request.Form["fichaNumeroCuenta"] ?? string.Empty).Trim(),


                    (Request.Form["fichaTipoCuenta"] ?? string.Empty).Trim(),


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


        protected void btnFiltrarGerencial_Click(object sender, EventArgs e)


        {


            CargarReporteGerencial();


            phDetalleEmpleadoGerencial.Visible = false;


        }


        protected void btnFiltrarRolPagos_Click(object sender, EventArgs e)


        {


            CargarRolPagos(true);


            CargarRolPagoEditor();


        }


        protected void ddlRolPagoUsuario_SelectedIndexChanged(object sender, EventArgs e)


        {


            int usuarioId = ObtenerUsuarioSeleccionado(ddlRolPagoUsuario);


            if (usuarioId > 0)


                SincronizarUsuarioSeleccionado(usuarioId);


            CargarRolPagoEditor();


        }


        protected void btnGuardarRolPagoDatos_Click(object sender, EventArgs e)


        {


            try


            {


                int usuarioId = ObtenerUsuarioSeleccionado(ddlRolPagoUsuario);


                if (usuarioId <= 0)


                {


                    MostrarMensajeAlert("Seleccione un colaborador para actualizar datos del rol de pagos.");


                    return;


                }


                int actualizadoPorId = Convert.ToInt32(Session["UsuarioID"] ?? Session["userId"] ?? 0);


                Administrativo_DataAccess.GuardarDatosRolPagoEmpleado(


                    usuarioId,


                    txtRolPagoCentroCosto.Text.Trim(),


                    txtRolPagoBanco.Text.Trim(),


                    txtRolPagoNumeroCuenta.Text.Trim(),


                    actualizadoPorId);


                CargarRolPagoEditor();


                CargarRolPagos(false);


                MostrarMensajeAlert("Datos base del rol de pagos guardados correctamente.");


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al guardar datos base del rol de pagos: " + ex.Message);


            }


        }


        protected void btnGuardarRolPagoAjustes_Click(object sender, EventArgs e)


        {


            try


            {


                int usuarioId = ObtenerUsuarioSeleccionado(ddlRolPagoUsuario);


                if (usuarioId <= 0)


                {


                    MostrarMensajeAlert("Seleccione un colaborador para guardar rubros manuales.");


                    return;


                }


                if (!TryObtenerRangoRolPagos(out DateTime fechaInicio, out DateTime fechaFin))


                {


                    MostrarMensajeAlert("Seleccione un período mensual válido para guardar el rol de pagos.");


                    return;


                }


                int actualizadoPorId = Convert.ToInt32(Session["UsuarioID"] ?? Session["userId"] ?? 0);


                Administrativo_DataAccess.GuardarAjusteRolPago(


                    usuarioId,


                    fechaInicio,


                    fechaFin,


                    TryParseDecimalFlexible(txtRolPagoAlimentacion.Text.Trim()) ?? 0m,


                    TryParseDecimalFlexible(txtRolPagoBonoIncentivo.Text.Trim()) ?? 0m,


                    TryParseDecimalFlexible(txtRolPagoAnticipo.Text.Trim()) ?? 0m,


                    TryParseDecimalFlexible(txtRolPagoDescuentosVarios.Text.Trim()) ?? 0m,


                    TryParseDecimalFlexible(txtRolPagoOtrosDescuentos.Text.Trim()) ?? 0m,


                    TryParseDecimalFlexible(txtRolPagoPrestamoEmpleado.Text.Trim()) ?? 0m,


                    actualizadoPorId);


                CargarRolPagoEditor();


                CargarRolPagos(false);


                MostrarMensajeAlert("Rubros manuales del rol guardados correctamente.");


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al guardar rubros manuales del rol: " + ex.Message);


            }


        }


        protected void btnGuardarRolPagoParametros_Click(object sender, EventArgs e)


        {


            try


            {


                decimal sbu = TryParseDecimalFlexible(txtRolPagoSbu.Text.Trim()) ?? -1m;


                if (sbu < 0)


                {


                    MostrarMensajeAlert("El SBU debe ser un valor numérico válido.");


                    return;


                }


                int actualizadoPorId = Convert.ToInt32(Session["UsuarioID"] ?? Session["userId"] ?? 0);


                Asistencia_DataAccess.GuardarParametroGlobal("SalarioBasicoUnificado", sbu.ToString("0.00", CultureInfo.InvariantCulture), actualizadoPorId);


                CargarRolPagoEditor();


                CargarRolPagos(false);


                MostrarMensajeAlert("Parámetro SBU guardado correctamente.");


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al guardar el SBU: " + ex.Message);


            }


        }


        protected void gridReporteGerencial_RowCommand(object sender, GridViewCommandEventArgs e)


        {


            if (e.CommandName == "VerDetalle")


            {


                int usuarioId = Convert.ToInt32(e.CommandArgument);


                CargarDetalleEmpleadoGerencial(usuarioId);


            }


        }


        protected void gridDetalleMarcacionesGerencial_RowDataBound(object sender, GridViewRowEventArgs e)


        {


            if (e.Row.RowType == DataControlRowType.DataRow)


            {


                DropDownList ddl = (DropDownList)e.Row.FindControl("ddlDecisionDiaDescanso");


                if (ddl != null)


                {


                    string decision = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "DecisionDiaDescanso"));


                    if (!string.IsNullOrEmpty(decision))


                        ddl.SelectedValue = decision;


                }


            }


        }


        protected void ddlDecisionDiaDescanso_SelectedIndexChanged(object sender, EventArgs e)


        {


            try


            {


                DropDownList ddl = (DropDownList)sender;


                GridViewRow row = (GridViewRow)ddl.NamingContainer;


                DateTime fecha = Convert.ToDateTime(gridDetalleMarcacionesGerencial.DataKeys[row.RowIndex].Value);


                int usuarioId = Convert.ToInt32(hfSelectedGerencialUsuarioId.Value);


                string decision = ddl.SelectedValue;





                Asistencia_DataAccess.GuardarDecisionDiaDescanso(usuarioId, fecha, decision);


                CargarDetalleEmpleadoGerencial(usuarioId);


                CargarReporteGerencial();


                MostrarMensajeAlert("Decisión del día de descanso actualizada.");


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al actualizar decisión: " + ex.Message);


            }


        }


        private void CargarReporteGerencial()


        {


            try


            {


                if (!DateTime.TryParse(txtFechaInicioGerencial.Text, out DateTime fechaInicio) ||


                    !DateTime.TryParse(txtFechaFinGerencial.Text, out DateTime fechaFin))


                {


                    MostrarMensajeAlert("Especifique un rango de fechas válido.");


                    return;


                }





                if (fechaInicio > fechaFin)


                {


                    MostrarMensajeAlert("La fecha de inicio no puede ser posterior a la fecha de fin.");


                    return;


                }





                gridReporteGerencial.DataSource = ConstruirReporteGerencialDataTable(fechaInicio, fechaFin);


                gridReporteGerencial.DataBind();


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al generar reporte gerencial: " + ex.Message);


            }


        }


        private bool TryObtenerRangoRolPagos(out DateTime fechaInicio, out DateTime fechaFin)


        {


            fechaInicio = DateTime.MinValue;


            fechaFin = DateTime.MinValue;


            return DateTime.TryParse(txtFechaInicioRolPagos.Text, out fechaInicio)


                && DateTime.TryParse(txtFechaFinRolPagos.Text, out fechaFin)


                && fechaInicio <= fechaFin


                && fechaInicio.Year == fechaFin.Year


                && fechaInicio.Month == fechaFin.Month;


        }


        private void CargarRolPagoEditor()


        {


            try


            {


                string sbu = Asistencia_DataAccess.ObtenerParametroGlobal("SalarioBasicoUnificado");


                txtRolPagoSbu.Text = !string.IsNullOrWhiteSpace(sbu) ? sbu : "0.00";


                int usuarioId = ObtenerUsuarioSeleccionado(ddlRolPagoUsuario);


                if (usuarioId <= 0)


                {


                    txtRolPagoCentroCosto.Text = string.Empty;


                    txtRolPagoBanco.Text = string.Empty;


                    txtRolPagoNumeroCuenta.Text = string.Empty;


                    txtRolPagoAlimentacion.Text = "0.00";


                    txtRolPagoBonoIncentivo.Text = "0.00";


                    txtRolPagoAnticipo.Text = "0.00";


                    txtRolPagoDescuentosVarios.Text = "0.00";


                    txtRolPagoOtrosDescuentos.Text = "0.00";


                    txtRolPagoPrestamoEmpleado.Text = "0.00";


                    return;


                }


                DataTable ficha = Administrativo_DataAccess.ObtenerFichaPersonal(usuarioId);


                txtRolPagoCentroCosto.Text = string.Empty;


                txtRolPagoBanco.Text = string.Empty;


                txtRolPagoNumeroCuenta.Text = string.Empty;


                txtRolPagoAlimentacion.Text = "0.00";


                txtRolPagoBonoIncentivo.Text = "0.00";


                txtRolPagoAnticipo.Text = "0.00";


                txtRolPagoDescuentosVarios.Text = "0.00";


                txtRolPagoOtrosDescuentos.Text = "0.00";


                txtRolPagoPrestamoEmpleado.Text = "0.00";


                if (ficha.Rows.Count > 0)


                {


                    DataRow row = ficha.Rows[0];


                    txtRolPagoCentroCosto.Text = Convert.ToString(row["CentroCosto"]);


                    txtRolPagoBanco.Text = Convert.ToString(row["Banco"]);


                    txtRolPagoNumeroCuenta.Text = Convert.ToString(row["NumeroCuenta"]);


                }


                if (TryObtenerRangoRolPagos(out DateTime fechaInicio, out DateTime fechaFin))


                {


                    DataTable ajuste = Administrativo_DataAccess.ObtenerAjusteRolPagoUsuario(usuarioId, fechaInicio, fechaFin);


                    if (ajuste.Rows.Count > 0)


                    {


                        DataRow row = ajuste.Rows[0];


                        txtRolPagoAlimentacion.Text = Convert.ToDecimal(row["Alimentacion"]).ToString("0.00", CultureInfo.InvariantCulture);


                        txtRolPagoBonoIncentivo.Text = Convert.ToDecimal(row["BonoIncentivo"]).ToString("0.00", CultureInfo.InvariantCulture);


                        txtRolPagoAnticipo.Text = Convert.ToDecimal(row["Anticipo"]).ToString("0.00", CultureInfo.InvariantCulture);


                        txtRolPagoDescuentosVarios.Text = Convert.ToDecimal(row["DescuentosVarios"]).ToString("0.00", CultureInfo.InvariantCulture);


                        txtRolPagoOtrosDescuentos.Text = Convert.ToDecimal(row["OtrosDescuentos"]).ToString("0.00", CultureInfo.InvariantCulture);


                        txtRolPagoPrestamoEmpleado.Text = Convert.ToDecimal(row["PrestamoEmpleado"]).ToString("0.00", CultureInfo.InvariantCulture);


                    }


                }


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al cargar editor de rol de pagos: " + ex.Message);


            }


        }


        private void LimpiarRolPagos()


        {


            RolPagosTotalIngresos = 0m;


            RolPagosTotalEgresos = 0m;


            RolPagosTotalRecibir = 0m;


            RolPagosTotalMultas = 0m;


            RolPagosTotalIess = 0m;


            gridRolPagos.DataSource = null;


            gridRolPagos.DataBind();


        }


        private void CargarRolPagos(bool mostrarError)


        {


            try


            {


                if (!TryObtenerRangoRolPagos(out DateTime fechaInicio, out DateTime fechaFin))


                {


                    LimpiarRolPagos();


                    if (mostrarError)


                        MostrarMensajeAlert("Especifique un rango mensual válido para rol de pagos.");


                    return;


                }


                DataTable dt = ConstruirRolPagosDataTable(fechaInicio, fechaFin);


                RolPagosTotalIngresos = ObtenerSumaDecimal(dt, "TotalIngresos");


                RolPagosTotalEgresos = ObtenerSumaDecimal(dt, "TotalEgresos");


                RolPagosTotalRecibir = ObtenerSumaDecimal(dt, "TotalRecibir");


                RolPagosTotalMultas = ObtenerSumaDecimal(dt, "MultasYSanciones");


                RolPagosTotalIess = ObtenerSumaDecimal(dt, "AportePersonalIess");


                gridRolPagos.DataSource = dt;


                gridRolPagos.DataBind();


            }


            catch (Exception ex)


            {


                LimpiarRolPagos();


                if (mostrarError)


                    MostrarMensajeAlert("Error al generar rol de pagos: " + ex.Message);


            }


        }


        private DataTable ConstruirRolPagosDataTable(DateTime fechaInicio, DateTime fechaFin)


        {


            DataTable dtGerencial = ConstruirReporteGerencialDataTable(fechaInicio, fechaFin);


            DataTable dtDatosUsuarios = Administrativo_DataAccess.ObtenerDatosRolPagosUsuarios(fechaInicio, fechaFin);


            DataTable dtAjustes = Administrativo_DataAccess.ObtenerAjustesRolPago(fechaInicio, fechaFin);


            Dictionary<int, DataRow> datosUsuarioPorId = dtDatosUsuarios.AsEnumerable()


                .GroupBy(r => Convert.ToInt32(r["UsuarioId"]))


                .ToDictionary(g => g.Key, g => g.First());


            Dictionary<int, DataRow> ajustesPorUsuarioId = dtAjustes.AsEnumerable()


                .GroupBy(r => Convert.ToInt32(r["UsuarioId"]))


                .ToDictionary(g => g.Key, g => g.First());


            decimal salarioBasicoUnificado = 0m;


            string sbuTexto = Asistencia_DataAccess.ObtenerParametroGlobal("SalarioBasicoUnificado");


            if (!string.IsNullOrWhiteSpace(sbuTexto))


                decimal.TryParse(sbuTexto, NumberStyles.Any, CultureInfo.InvariantCulture, out salarioBasicoUnificado);


            DataTable dtRol = new DataTable();


            dtRol.Columns.Add("Cedula", typeof(string));


            dtRol.Columns.Add("Empleado", typeof(string));


            dtRol.Columns.Add("Cargo", typeof(string));


            dtRol.Columns.Add("Departamento", typeof(string));


            dtRol.Columns.Add("CentroCosto", typeof(string));


            dtRol.Columns.Add("Banco", typeof(string));


            dtRol.Columns.Add("NumeroCuenta", typeof(string));


            dtRol.Columns.Add("FechaRegistro", typeof(string));


            dtRol.Columns.Add("DiasTrabajados", typeof(int));


            dtRol.Columns.Add("Alimentacion", typeof(decimal));


            dtRol.Columns.Add("BonoIncentivo", typeof(decimal));


            dtRol.Columns.Add("Comisiones", typeof(decimal));


            dtRol.Columns.Add("DecimoCuarto", typeof(decimal));


            dtRol.Columns.Add("DecimoTercero", typeof(decimal));


            dtRol.Columns.Add("FondosReserva", typeof(decimal));


            dtRol.Columns.Add("HorasExtraordinarias", typeof(decimal));


            dtRol.Columns.Add("HorasSuplementarias", typeof(decimal));


            dtRol.Columns.Add("Sueldo", typeof(decimal));


            dtRol.Columns.Add("TotalIngresos", typeof(decimal));


            dtRol.Columns.Add("Anticipo", typeof(decimal));


            dtRol.Columns.Add("AportePersonalIess", typeof(decimal));


            dtRol.Columns.Add("DescuentosVarios", typeof(decimal));


            dtRol.Columns.Add("MultasYSanciones", typeof(decimal));


            dtRol.Columns.Add("OtrosDescuentos", typeof(decimal));


            dtRol.Columns.Add("PrestamoEmpleado", typeof(decimal));


            dtRol.Columns.Add("PrestamoQuirografario", typeof(decimal));


            dtRol.Columns.Add("TotalEgresos", typeof(decimal));


            dtRol.Columns.Add("TotalRecibir", typeof(decimal));


            foreach (DataRow row in dtGerencial.Rows)


            {


                int usuarioId = Convert.ToInt32(row["UsuarioId"]);


                DataRow datosUsuario = datosUsuarioPorId.ContainsKey(usuarioId) ? datosUsuarioPorId[usuarioId] : null;


                DataRow ajuste = ajustesPorUsuarioId.ContainsKey(usuarioId) ? ajustesPorUsuarioId[usuarioId] : null;


                int diasTrabajados = Math.Min(Convert.ToInt32(row["DiasLaborados"]), 30);

                decimal alimentacion = ajuste != null ? Convert.ToDecimal(ajuste["Alimentacion"]) : 0m;

                decimal bonoIncentivo = ajuste != null ? Convert.ToDecimal(ajuste["BonoIncentivo"]) : 0m;


                decimal comisiones = 0m;


                decimal decimoCuarto = salarioBasicoUnificado > 0m


                    ? Math.Round((salarioBasicoUnificado / 12m) * (diasTrabajados / 30m), 2, MidpointRounding.AwayFromZero)


                    : 0m;


                decimal decimoTercero = 0m;


                decimal fondosReserva = 0m;


                decimal anticipo = ajuste != null ? Convert.ToDecimal(ajuste["Anticipo"]) : 0m;


                decimal descuentosVarios = ajuste != null ? Convert.ToDecimal(ajuste["DescuentosVarios"]) : 0m;


                decimal otrosDescuentos = ajuste != null ? Convert.ToDecimal(ajuste["OtrosDescuentos"]) : 0m;


                decimal prestamoEmpleado = ajuste != null ? Convert.ToDecimal(ajuste["PrestamoEmpleado"]) : 0m;


                decimal prestamoQuirografario = 0m;


                decimal sueldo = Convert.ToDecimal(row["Sueldo"]);


                decimal horasExtraordinarias = Math.Round(Convert.ToDecimal(row["HorasExtras100Val"]), 2, MidpointRounding.AwayFromZero);


                decimal horasSuplementarias = Math.Round(Convert.ToDecimal(row["HorasExtras50Val"]), 2, MidpointRounding.AwayFromZero);


                decimal multasYSanciones = Math.Round(


                    Convert.ToDecimal(row["MultaAtraso"]) + (datosUsuario != null ? Convert.ToDecimal(datosUsuario["MultasRegistradasPeriodo"]) : 0m),


                    2,


                    MidpointRounding.AwayFromZero);


                decimal totalIngresos = Math.Round(


                    sueldo + alimentacion + bonoIncentivo + comisiones + decimoCuarto + decimoTercero + fondosReserva + horasExtraordinarias + horasSuplementarias,


                    2,


                    MidpointRounding.AwayFromZero);


                decimal baseAportableIess = sueldo + alimentacion + bonoIncentivo + comisiones + horasExtraordinarias + horasSuplementarias;


                decimal aportePersonalIess = Math.Round(baseAportableIess * 0.0945m, 2, MidpointRounding.AwayFromZero);


                decimal totalEgresos = Math.Round(


                    anticipo + aportePersonalIess + descuentosVarios + multasYSanciones + otrosDescuentos + prestamoEmpleado + prestamoQuirografario,


                    2,


                    MidpointRounding.AwayFromZero);


                decimal totalRecibir = Math.Round(totalIngresos - totalEgresos, 2, MidpointRounding.AwayFromZero);


                if (totalRecibir < 0)


                    totalRecibir = 0m;


                DateTime? fechaRegistro = ajuste != null && ajuste["FechaRegistro"] != DBNull.Value


                    ? (DateTime?)Convert.ToDateTime(ajuste["FechaRegistro"])


                    : Asistencia_DataAccess.ObtenerHoyEcuador().Date;


                dtRol.Rows.Add(


                    datosUsuario != null ? Convert.ToString(datosUsuario["Cedula"]) : string.Empty,


                    datosUsuario != null && !string.IsNullOrWhiteSpace(Convert.ToString(datosUsuario["NombreCompleto"]))


                        ? Convert.ToString(datosUsuario["NombreCompleto"])


                        : Convert.ToString(row["NombreCompleto"]),


                    datosUsuario != null ? Convert.ToString(datosUsuario["Cargo"]) : string.Empty,


                    datosUsuario != null ? Convert.ToString(datosUsuario["Departamento"]) : string.Empty,


                    datosUsuario != null ? Convert.ToString(datosUsuario["CentroCosto"]) : string.Empty,


                    datosUsuario != null ? Convert.ToString(datosUsuario["Banco"]) : string.Empty,


                    datosUsuario != null ? Convert.ToString(datosUsuario["NumeroCuenta"]) : string.Empty,


                    fechaRegistro.HasValue ? fechaRegistro.Value.ToString("dd/MM/yyyy") : string.Empty,


                    diasTrabajados,


                    alimentacion,


                    bonoIncentivo,


                    comisiones,


                    decimoCuarto,


                    decimoTercero,


                    fondosReserva,


                    horasExtraordinarias,


                    horasSuplementarias,


                    sueldo,


                    totalIngresos,


                    anticipo,


                    aportePersonalIess,


                    descuentosVarios,


                    multasYSanciones,


                    otrosDescuentos,


                    prestamoEmpleado,


                    prestamoQuirografario,


                    totalEgresos,


                    totalRecibir);


            }


            return dtRol;


        }


        private DataTable ConstruirReporteGerencialDataTable(DateTime fechaInicio, DateTime fechaFin)


        {


            DataTable dtUsuarios = Asistencia_DataAccess.ObtenerUsuariosActivos();


            DataTable dtHorarios = Asistencia_DataAccess.ObtenerHorariosTodos();


            DataTable dtCalendariosEspeciales = Asistencia_DataAccess.ObtenerHorariosEspecialesTodos();


            DataTable dtConfiguraciones = Asistencia_DataAccess.ObtenerConfiguracionesUsuariosTodos();


            DataTable dtMarcaciones = Asistencia_DataAccess.ObtenerMarcacionesRangoTodos(fechaInicio, fechaFin);


            DataTable dtJustificaciones = Asistencia_DataAccess.ObtenerJustificacionesAtrasoAprobadas(fechaInicio, fechaFin);





            string strPorcentaje = Asistencia_DataAccess.ObtenerParametroGlobal("PorcentajeDescuentoAtraso");


            decimal porcentajeDescuento = 10.00m;


            if (!string.IsNullOrEmpty(strPorcentaje))


                decimal.TryParse(strPorcentaje, NumberStyles.Any, CultureInfo.InvariantCulture, out porcentajeDescuento);





            Dictionary<string, int> minutosJustificados = ConstruirMapaMinutosJustificados(dtJustificaciones);





            DataTable dtResultados = new DataTable();


            dtResultados.Columns.Add("UsuarioId", typeof(int));


            dtResultados.Columns.Add("NombreCompleto", typeof(string));


            dtResultados.Columns.Add("TipoHorario", typeof(string));


            dtResultados.Columns.Add("Sueldo", typeof(decimal));


            dtResultados.Columns.Add("DiasLaborados", typeof(int));


            dtResultados.Columns.Add("AtrasoMinutos", typeof(int));


            dtResultados.Columns.Add("AtrasoAlmuerzoMinutos", typeof(int));


            dtResultados.Columns.Add("EventosAtrasoIngreso", typeof(int));


            dtResultados.Columns.Add("EventosAtrasoAlmuerzo", typeof(int));


            dtResultados.Columns.Add("LunchFinSemanaRequeridoMinutos", typeof(int));


            dtResultados.Columns.Add("LunchFinSemanaRegistradoMinutos", typeof(int));


            dtResultados.Columns.Add("IncumplimientosLunchFinSemana", typeof(int));


            dtResultados.Columns.Add("MultaAtraso", typeof(decimal));


            dtResultados.Columns.Add("HorasExtras50Horas", typeof(double));


            dtResultados.Columns.Add("HorasExtras100Horas", typeof(double));


            dtResultados.Columns.Add("HorasExtras50Val", typeof(decimal));


            dtResultados.Columns.Add("HorasExtras100Val", typeof(decimal));


            dtResultados.Columns.Add("NetoPagar", typeof(decimal));





            foreach (DataRow rowUser in dtUsuarios.Rows)


            {


                int usuarioId = Convert.ToInt32(rowUser["usu_secuencial"]);


                string nombreCompleto = Convert.ToString(rowUser["NombreCompleto"]);





                decimal sueldo = 0m;


                string tipoHorario = "REGULAR";


                DataRow[] configRows = dtConfiguraciones.Select("UsuarioId = " + usuarioId);


                if (configRows.Length > 0)


                {


                    sueldo = configRows[0]["Sueldo"] != DBNull.Value ? Convert.ToDecimal(configRows[0]["Sueldo"]) : 0m;


                    tipoHorario = Convert.ToString(configRows[0]["TipoHorario"]);


                    if (string.IsNullOrEmpty(tipoHorario))


                        tipoHorario = "REGULAR";


                }





                DataRow[] userMarcaciones = dtMarcaciones.Select("UsuarioId = " + usuarioId);


                int diasLaborados = 0;


                int totalAtrasoMinutos = 0;


                int totalAtrasoAlmuerzoMinutos = 0;


                int eventosAtrasoIngreso = 0;


                int eventosAtrasoAlmuerzo = 0;


                int totalLunchFinSemanaRequerido = 0;


                int totalLunchFinSemanaRegistrado = 0;


                int incumplimientosLunchFinSemana = 0;


                double totalHorasExtras50 = 0;


                double totalHorasExtras100 = 0;





                for (DateTime fecha = fechaInicio.Date; fecha <= fechaFin.Date; fecha = fecha.AddDays(1))


                {


                    DataRow marcacion = null;


                    foreach (DataRow m in userMarcaciones)


                    {


                        if (Convert.ToDateTime(m["Fecha"]).Date == fecha)


                        {


                            marcacion = m;


                            break;


                        }


                    }





                    bool esDiaLaborable = tipoHorario == "REGULAR"


                        ? fecha.DayOfWeek != DayOfWeek.Saturday && fecha.DayOfWeek != DayOfWeek.Sunday


                        : dtCalendariosEspeciales.Select("UsuarioId = " + usuarioId + " AND Fecha = '" + fecha.ToString("yyyy-MM-dd") + "'").Length > 0;





                    if (marcacion == null || marcacion["HoraEntrada"] == DBNull.Value)


                        continue;





                    diasLaborados++;





                    DateTime entrada = Convert.ToDateTime(marcacion["HoraEntrada"]);


                    DateTime? salida = marcacion["HoraSalida"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(marcacion["HoraSalida"]) : null;


                    int lunchFinSemanaRequerido;


                    int lunchFinSemanaRegistrado;


                    double minutosTrabajados = CalcularMinutosTrabajadosParaPago(
                        fecha,
                        entrada,
                        salida,
                        marcacion,
                        out lunchFinSemanaRequerido,
                        out lunchFinSemanaRegistrado);


                    if (lunchFinSemanaRequerido > 0)


                    {


                        totalLunchFinSemanaRequerido += lunchFinSemanaRequerido;


                        totalLunchFinSemanaRegistrado += lunchFinSemanaRegistrado;


                        if (lunchFinSemanaRegistrado < lunchFinSemanaRequerido)


                            incumplimientosLunchFinSemana++;


                    }





                    int diaSemana = ObtenerDiaSemanaInt(fecha);


                    DataRow[] horarioRows = dtHorarios.Select("UsuarioId = " + usuarioId + " AND DiaSemana = " + diaSemana);


                    TimeSpan horaEntradaProg = new TimeSpan(8, 0, 0);


                    TimeSpan? horaSalidaAlmuerzoProg = null;


                    TimeSpan? horaEntradaAlmuerzoProg = null;


                    if (horarioRows.Length > 0 && horarioRows[0]["HoraEntrada"] != DBNull.Value)


                        horaEntradaProg = (TimeSpan)horarioRows[0]["HoraEntrada"];


                    if (horarioRows.Length > 0 && horarioRows[0]["HoraSalidaAlmuerzo"] != DBNull.Value)


                        horaSalidaAlmuerzoProg = (TimeSpan)horarioRows[0]["HoraSalidaAlmuerzo"];


                    if (horarioRows.Length > 0 && horarioRows[0]["HoraEntradaAlmuerzo"] != DBNull.Value)


                        horaEntradaAlmuerzoProg = (TimeSpan)horarioRows[0]["HoraEntradaAlmuerzo"];





                    if (esDiaLaborable)


                    {


                        string claveBase = usuarioId.ToString(CultureInfo.InvariantCulture) + "|" + fecha.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "|";





                        if (entrada.TimeOfDay > horaEntradaProg.Add(TimeSpan.FromSeconds(59)))


                        {


                            int atrasoPendiente = ObtenerMinutosAtrasoPendientes(minutosJustificados, claveBase + "ATRASO_ENTRADA", (entrada.TimeOfDay - horaEntradaProg).TotalMinutes);


                            if (atrasoPendiente > 0)


                            {


                                totalAtrasoMinutos += atrasoPendiente;


                                eventosAtrasoIngreso++;


                            }


                        }





                        if (horaSalidaAlmuerzoProg.HasValue && marcacion["HoraSalidaAlmuerzo"] != DBNull.Value)


                        {


                            DateTime salidaAlmuerzo = Convert.ToDateTime(marcacion["HoraSalidaAlmuerzo"]);


                            if (salidaAlmuerzo.TimeOfDay > horaSalidaAlmuerzoProg.Value.Add(TimeSpan.FromSeconds(59)))


                            {


                                int atrasoPendiente = ObtenerMinutosAtrasoPendientes(minutosJustificados, claveBase + "ATRASO_SALIDAALMUERZO", (salidaAlmuerzo.TimeOfDay - horaSalidaAlmuerzoProg.Value).TotalMinutes);


                                if (atrasoPendiente > 0)


                                {


                                    totalAtrasoAlmuerzoMinutos += atrasoPendiente;


                                    eventosAtrasoAlmuerzo++;


                                }


                            }


                        }





                        if (horaEntradaAlmuerzoProg.HasValue && marcacion["HoraEntradaAlmuerzo"] != DBNull.Value)


                        {


                            DateTime entradaAlmuerzo = Convert.ToDateTime(marcacion["HoraEntradaAlmuerzo"]);


                            if (entradaAlmuerzo.TimeOfDay > horaEntradaAlmuerzoProg.Value.Add(TimeSpan.FromSeconds(59)))


                            {


                                int atrasoPendiente = ObtenerMinutosAtrasoPendientes(minutosJustificados, claveBase + "ATRASO_ENTRADAALMUERZO", (entradaAlmuerzo.TimeOfDay - horaEntradaAlmuerzoProg.Value).TotalMinutes);


                                if (atrasoPendiente > 0)


                                {


                                    totalAtrasoAlmuerzoMinutos += atrasoPendiente;


                                    eventosAtrasoAlmuerzo++;


                                }


                            }


                        }





                        if (minutosTrabajados > 480)


                            totalHorasExtras50 += (minutosTrabajados - 480) / 60.0;


                    }


                    else


                    {


                        if (tipoHorario == "REGULAR")


                        {


                            totalHorasExtras100 += minutosTrabajados / 60.0;


                        }


                        else


                        {


                            string decision = marcacion["DecisionDiaDescanso"] != DBNull.Value ? Convert.ToString(marcacion["DecisionDiaDescanso"]) : "PENDIENTE";


                            if (decision == "PAGAR")


                                totalHorasExtras100 += minutosTrabajados / 60.0;


                        }


                    }


                }





                decimal valorHora = sueldo / 240m;


                decimal valorMinuto = sueldo / 14400m;


                decimal multaAtraso = totalAtrasoMinutos * valorMinuto * (porcentajeDescuento / 100m);


                decimal he50Val = Convert.ToDecimal(totalHorasExtras50) * valorHora * 1.50m;


                decimal he100Val = Convert.ToDecimal(totalHorasExtras100) * valorHora * 2.00m;


                decimal netoPagar = sueldo + he50Val + he100Val - multaAtraso;


                if (netoPagar < 0)


                    netoPagar = 0;





                dtResultados.Rows.Add(


                    usuarioId,


                    nombreCompleto,


                    tipoHorario,


                    sueldo,


                    diasLaborados,


                    totalAtrasoMinutos,


                    totalAtrasoAlmuerzoMinutos,


                    eventosAtrasoIngreso,


                    eventosAtrasoAlmuerzo,



                    totalLunchFinSemanaRequerido,


                    totalLunchFinSemanaRegistrado,


                    incumplimientosLunchFinSemana,


                    multaAtraso,


                    totalHorasExtras50,


                    totalHorasExtras100,


                    he50Val,


                    he100Val,


                    netoPagar);


            }





            return dtResultados;


        }



        private static bool EsFinDeSemana(DateTime fecha)


        {


            return fecha.DayOfWeek == DayOfWeek.Saturday || fecha.DayOfWeek == DayOfWeek.Sunday;


        }


        private static double CalcularMinutosTrabajadosParaPago(
            DateTime fecha,
            DateTime entrada,
            DateTime? salida,
            DataRow marcacion,
            out int lunchFinSemanaRequerido,
            out int lunchFinSemanaRegistrado)


        {


            lunchFinSemanaRequerido = 0;


            lunchFinSemanaRegistrado = 0;


            if (!salida.HasValue)


                return 0;


            double minutosBrutos = Math.Max(0, (salida.Value - entrada).TotalMinutes);


            bool tieneLunchRegistrado = marcacion["HoraSalidaAlmuerzo"] != DBNull.Value
                && marcacion["HoraEntradaAlmuerzo"] != DBNull.Value;


            int minutosLunchRegistrado = 0;


            if (tieneLunchRegistrado)


            {


                DateTime salidaAlmuerzo = Convert.ToDateTime(marcacion["HoraSalidaAlmuerzo"]);
                DateTime entradaAlmuerzo = Convert.ToDateTime(marcacion["HoraEntradaAlmuerzo"]);
                minutosLunchRegistrado = Math.Max(0, Convert.ToInt32(Math.Round((entradaAlmuerzo - salidaAlmuerzo).TotalMinutes)));


            }


            if (EsFinDeSemana(fecha))


            {


                lunchFinSemanaRequerido = minutosBrutos >= 240 ? 30 : 15;
                lunchFinSemanaRegistrado = minutosLunchRegistrado;


                return Math.Max(0, minutosBrutos - Math.Max(lunchFinSemanaRegistrado, lunchFinSemanaRequerido));


            }


            if (tieneLunchRegistrado)


                return Math.Max(0, minutosBrutos - minutosLunchRegistrado);


            return minutosBrutos > 300 ? minutosBrutos - 60 : minutosBrutos;


        }


        private int ObtenerDiaSemanaInt(DateTime fecha)


        {


            switch (fecha.DayOfWeek)


            {


                case DayOfWeek.Monday: return 1;


                case DayOfWeek.Tuesday: return 2;


                case DayOfWeek.Wednesday: return 3;


                case DayOfWeek.Thursday: return 4;


                case DayOfWeek.Friday: return 5;


                case DayOfWeek.Saturday: return 6;


                default: return 7;


            }


        }


        private void CargarDetalleEmpleadoGerencial(int usuarioId)


        {


            try


            {


                if (!DateTime.TryParse(txtFechaInicioGerencial.Text, out DateTime fechaInicio) ||


                    !DateTime.TryParse(txtFechaFinGerencial.Text, out DateTime fechaFin))


                    return;





                string nombreCompleto = "Colaborador";


                DataTable dtUsuarios = Asistencia_DataAccess.ObtenerUsuariosActivos();


                DataRow[] userRows = dtUsuarios.Select("usu_secuencial = " + usuarioId);


                if (userRows.Length > 0)


                    nombreCompleto = Convert.ToString(userRows[0]["NombreCompleto"]);





                lblDetalleEmpleadoNombre.Text = nombreCompleto;


                hfSelectedGerencialUsuarioId.Value = usuarioId.ToString();





                string tipoHorario = Asistencia_DataAccess.ObtenerTipoHorarioUsuario(usuarioId);


                DataTable dtHorarios = Asistencia_DataAccess.ObtenerHorariosTodos();


                DataTable dtCalendariosEspeciales = Asistencia_DataAccess.ObtenerHorariosEspecialesTodos();


                DataTable dtMarcaciones = Asistencia_DataAccess.ObtenerMarcacionesUsuarioRango(usuarioId, fechaInicio, fechaFin);


                DataTable dtJustificaciones = Asistencia_DataAccess.ObtenerJustificacionesAtrasoAprobadas(fechaInicio, fechaFin);


                Dictionary<string, int> minutosJustificados = ConstruirMapaMinutosJustificados(dtJustificaciones);





                DataTable dtDetalle = new DataTable();


                dtDetalle.Columns.Add("Fecha", typeof(DateTime));


                dtDetalle.Columns.Add("NombreDia", typeof(string));


                dtDetalle.Columns.Add("TipoDia", typeof(string));


                dtDetalle.Columns.Add("HoraEntrada", typeof(object));


                dtDetalle.Columns.Add("HoraSalida", typeof(object));


                dtDetalle.Columns.Add("AtrasoMinutos", typeof(object));


                dtDetalle.Columns.Add("LunchFinSemanaRequerido", typeof(object));


                dtDetalle.Columns.Add("LunchFinSemanaRegistrado", typeof(object));


                dtDetalle.Columns.Add("EstadoLunchFinSemana", typeof(string));


                dtDetalle.Columns.Add("MinutosPagables", typeof(object));


                dtDetalle.Columns.Add("HorasExtras50", typeof(object));


                dtDetalle.Columns.Add("HorasExtras100", typeof(object));


                dtDetalle.Columns.Add("DecisionDiaDescanso", typeof(string));





                for (DateTime fecha = fechaInicio.Date; fecha <= fechaFin.Date; fecha = fecha.AddDays(1))


                {


                    DataRow marcacion = null;


                    foreach (DataRow m in dtMarcaciones.Rows)


                    {


                        if (Convert.ToDateTime(m["Fecha"]).Date == fecha)


                        {


                            marcacion = m;


                            break;


                        }


                    }





                    bool esDiaLaborable = false;


                    if (tipoHorario == "REGULAR")


                    {


                        esDiaLaborable = fecha.DayOfWeek != DayOfWeek.Saturday && fecha.DayOfWeek != DayOfWeek.Sunday;


                    }


                    else


                    {


                        DataRow[] especialRows = dtCalendariosEspeciales.Select("UsuarioId = " + usuarioId + " AND Fecha = '" + fecha.ToString("yyyy-MM-dd") + "'");


                        esDiaLaborable = especialRows.Length > 0;


                    }





                    string tipoDia = esDiaLaborable ? "Laborable" : "Descanso";


                    string nombreDia = ObtenerNombreDiaEsp(fecha);


                    object horaEntrada = DBNull.Value;


                    object horaSalida = DBNull.Value;


                    object atrasoMin = DBNull.Value;


                    object lunchFinSemanaRequerido = DBNull.Value;


                    object lunchFinSemanaRegistrado = DBNull.Value;


                    string estadoLunchFinSemana = "No aplica";


                    object minutosPagables = DBNull.Value;


                    object he50 = DBNull.Value;


                    object he100 = DBNull.Value;


                    string decision = "PENDIENTE";





                    if (marcacion != null)


                    {


                        decision = marcacion["DecisionDiaDescanso"] != DBNull.Value ? Convert.ToString(marcacion["DecisionDiaDescanso"]) : "PENDIENTE";


                        if (marcacion["HoraEntrada"] != DBNull.Value)


                        {


                            DateTime entrada = Convert.ToDateTime(marcacion["HoraEntrada"]);


                            horaEntrada = entrada;


                            DateTime? salida = marcacion["HoraSalida"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(marcacion["HoraSalida"]) : null;


                            if (salida.HasValue)


                                horaSalida = salida.Value;





                            int lunchRequerido;


                            int lunchRegistrado;


                            double minutosTrabajados = CalcularMinutosTrabajadosParaPago(
                                fecha,
                                entrada,
                                salida,
                                marcacion,
                                out lunchRequerido,
                                out lunchRegistrado);


                            minutosPagables = Math.Round(minutosTrabajados, 0);


                            if (EsFinDeSemana(fecha))


                            {


                                if (salida.HasValue)


                                {


                                    lunchFinSemanaRequerido = lunchRequerido;
                                    lunchFinSemanaRegistrado = lunchRegistrado;
                                    estadoLunchFinSemana = lunchRegistrado >= lunchRequerido
                                        ? "Cumple"
                                        : "Pendiente: requiere " + lunchRequerido + " min";


                                }


                                else


                                {


                                    estadoLunchFinSemana = "Pendiente de salida";


                                }


                            }





                            int diaSemana = ObtenerDiaSemanaInt(fecha);


                            DataRow[] horarioRows = dtHorarios.Select("UsuarioId = " + usuarioId + " AND DiaSemana = " + diaSemana);


                            TimeSpan horaEntradaProg = new TimeSpan(8, 0, 0);


                            if (horarioRows.Length > 0 && horarioRows[0]["HoraEntrada"] != DBNull.Value)


                                horaEntradaProg = (TimeSpan)horarioRows[0]["HoraEntrada"];





                            if (esDiaLaborable)


                            {


                                if (entrada.TimeOfDay > horaEntradaProg)


                                {


                                    string clave = usuarioId.ToString(CultureInfo.InvariantCulture)


                                        + "|"


                                        + fecha.ToString("yyyyMMdd", CultureInfo.InvariantCulture)


                                        + "|ATRASO_ENTRADA";


                                    int atrasoPendiente = ObtenerMinutosAtrasoPendientes(minutosJustificados, clave, (entrada.TimeOfDay - horaEntradaProg).TotalMinutes);


                                    if (atrasoPendiente > 0)


                                        atrasoMin = atrasoPendiente;


                                }





                                if (minutosTrabajados > 480)


                                    he50 = Math.Round((minutosTrabajados - 480) / 60.0, 2);


                            }


                            else


                            {


                                if (tipoHorario == "REGULAR")


                                {


                                    he100 = Math.Round(minutosTrabajados / 60.0, 2);


                                }


                                else if (decision == "PAGAR")


                                {


                                    he100 = Math.Round(minutosTrabajados / 60.0, 2);


                                }


                            }


                        }


                    }





                    dtDetalle.Rows.Add(
                        fecha,
                        nombreDia,
                        tipoDia,
                        horaEntrada,
                        horaSalida,
                        atrasoMin,
                        lunchFinSemanaRequerido,
                        lunchFinSemanaRegistrado,
                        estadoLunchFinSemana,
                        minutosPagables,
                        he50,
                        he100,
                        decision);


                }





                gridDetalleMarcacionesGerencial.DataSource = dtDetalle;


                gridDetalleMarcacionesGerencial.DataBind();


                phDetalleEmpleadoGerencial.Visible = true;


            }


            catch (Exception ex)


            {


                MostrarMensajeAlert("Error al cargar detalle gerencial: " + ex.Message);


            }


        }


        private string ObtenerNombreDiaEsp(DateTime fecha)


        {


            switch (fecha.DayOfWeek)


            {


                case DayOfWeek.Monday: return "Lunes";


                case DayOfWeek.Tuesday: return "Martes";


                case DayOfWeek.Wednesday: return "Miércoles";


                case DayOfWeek.Thursday: return "Jueves";


                case DayOfWeek.Friday: return "Viernes";


                case DayOfWeek.Saturday: return "Sábado";


                default: return "Domingo";


            }


        }


        private void MostrarMensajeAlert(string mensaje)


        {


            string cleanMsg = HttpUtility.JavaScriptStringEncode(mensaje ?? string.Empty);


            ScriptManager.RegisterStartupScript(this, GetType(), "Alert", $"alert('{cleanMsg}');", true);


        }


    }


}

