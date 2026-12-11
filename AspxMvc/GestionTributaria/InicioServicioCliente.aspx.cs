using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class InicioServicioCliente : Page
    {
        private readonly string connStr = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!IsPostBack)
            {
                EjecutarCargaInicial();
            }
        }

        private void EjecutarCargaInicial()
        {
            try
            {
                CargarFiltros();
                CargarDashboard();
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        protected void btnFiltrar_Click(object sender, EventArgs e)
        {
            gvCasos.PageIndex = 0;
            EjecutarCargaDashboard();
        }

        protected void btnLimpiar_Click(object sender, EventArgs e)
        {
            txtBusqueda.Text = string.Empty;
            ddlEstado.SelectedValue = "0";
            ddlServicio.SelectedValue = "0";
            ddlResponsable.SelectedValue = "0";
            txtFechaDesde.Text = string.Empty;
            txtFechaHasta.Text = string.Empty;
            gvCasos.PageIndex = 0;
            EjecutarCargaDashboard();
        }

        protected void gvCasos_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvCasos.PageIndex = e.NewPageIndex;
            EjecutarCargaDashboard();
        }

        protected void tmrAgenda_Tick(object sender, EventArgs e)
        {
            if (Session["userName"] == null) return;

            try
            {
                CargarTareas(ObtenerEnteroSesion("userId"));
            }
            catch (Exception ex)
            {
                Trace.Warn("ServicioClienteAgenda", ex.Message, ex);
            }
        }

        protected string GetRiskCss(object value)
        {
            string riesgo = Convert.ToString(value);
            if (riesgo == "Vencido") return "sc-badge sc-badge--danger";
            if (riesgo == "Vence hoy") return "sc-badge sc-badge--today";
            if (riesgo == "Próximo") return "sc-badge sc-badge--warning";
            if (riesgo == "En plazo") return "sc-badge sc-badge--ok";
            return "sc-badge sc-badge--muted";
        }

        protected string GetValuePriorityCss(object value)
        {
            return "sc-value-priority sc-value-priority--" + Convert.ToString(value).Trim().ToLowerInvariant();
        }

        protected string GetValuePriorityText(object value)
        {
            string nivel = Convert.ToString(value).Trim().ToUpperInvariant();
            if (nivel == "CRITICO") return "Crítica";
            if (nivel == "ALTO") return "Alta";
            if (nivel == "MEDIO") return "Media";
            return "Baja";
        }

        protected string FormatClientValue(object value)
        {
            decimal total;
            return decimal.TryParse(Convert.ToString(value), out total) ? "$ " + total.ToString("N2") : "$ 0,00";
        }

        protected void gvCasos_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
                return;

            string nivel = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "NivelPrioridadValor")).Trim().ToLowerInvariant();
            e.Row.CssClass = (e.Row.CssClass + " sc-value-row sc-value-row--" + nivel).Trim();
        }

        protected string GetStatusCss(object value)
        {
            string estado = Convert.ToString(value).ToUpperInvariant();
            if (estado.Contains("VENC") || estado.Contains("RECHAZ")) return "sc-badge sc-badge--danger";
            if (estado.Contains("PEND")) return "sc-badge sc-badge--warning";
            if (estado.Contains("RESP") || estado.Contains("ATEND") || estado.Contains("PROGRAM")) return "sc-badge sc-badge--ok";
            return "sc-badge sc-badge--blue";
        }

        protected string GetInitials(object value)
        {
            string nombre = Convert.ToString(value).Trim();
            if (string.IsNullOrEmpty(nombre)) return "--";

            string[] partes = nombre.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string iniciales = partes[0].Substring(0, 1);
            if (partes.Length > 1) iniciales += partes[1].Substring(0, 1);
            return iniciales.ToUpperInvariant();
        }

        private void EjecutarCargaDashboard()
        {
            try
            {
                CargarDashboard();
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void CargarFiltros()
        {
            CargarCombo(
                ddlEstado,
                "SELECT idEstadoProc, descripcion FROM GTESTADOPROCESO WHERE NULLIF(LTRIM(RTRIM(descripcion)), '') IS NOT NULL ORDER BY descripcion",
                "descripcion",
                "idEstadoProc",
                "Todos los estados");

            CargarCombo(
                ddlServicio,
                "SELECT idServicio, descripcion FROM GTSERVICIOS WHERE NULLIF(LTRIM(RTRIM(descripcion)), '') IS NOT NULL ORDER BY descripcion",
                "descripcion",
                "idServicio",
                "Todos los servicios");

            CargarCombo(
                ddlResponsable,
                "SELECT usu_secuencial, usu_nombre FROM Usuario WHERE usu_estado = 'A' ORDER BY usu_nombre",
                "usu_nombre",
                "usu_secuencial",
                "Todos los responsables");
        }

        private void CargarCombo(DropDownList combo, string consulta, string campoTexto, string campoValor, string opcionInicial)
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlDataAdapter da = new SqlDataAdapter(consulta, conn))
            {
                DataTable tabla = new DataTable();
                da.Fill(tabla);
                combo.DataSource = tabla;
                combo.DataTextField = campoTexto;
                combo.DataValueField = campoValor;
                combo.DataBind();
                combo.Items.Insert(0, new ListItem(opcionInicial, "0"));
            }
        }

        private void CargarDashboard()
        {
            pnlError.Visible = false;

            int idUsuario = ObtenerEnteroSesion("userId");
            int tipoUsuario = ObtenerEnteroSesion("tipouser");
            bool esGlobal = EsPerfilGlobal(tipoUsuario);

            lblAlcance.Text = esGlobal ? "Alcance: todos los casos" : "Alcance: mis asignaciones";
            lblActualizacion.Text = "Actualizado " + DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            MostrarFiltrosActivos();

            DataTable casos = ObtenerCasos(idUsuario, tipoUsuario);
            if (gvCasos.PageIndex > 0 && gvCasos.PageIndex * gvCasos.PageSize >= casos.Rows.Count)
            {
                gvCasos.PageIndex = 0;
            }

            gvCasos.DataSource = casos;
            gvCasos.DataBind();
            lblResultados.Text = casos.Rows.Count == 1 ? "1 caso" : casos.Rows.Count + " casos";

            CargarIndicadores(casos, idUsuario, esGlobal);
            CargarIndicadorSaldoFavor(idUsuario, esGlobal);
            DataTable tareasPendientes = CargarTareasPendientes(idUsuario, tipoUsuario);
            CargarPendientesCliente(tareasPendientes);
            CargarTareas(idUsuario);
            CargarMensajes(idUsuario, esGlobal);
        }

        private DataTable ObtenerCasos(int idUsuario, int tipoUsuario)
        {
            string consulta = @"
                ;WITH ValoresCliente AS (
                    SELECT
                        VS.idCliente,
                        SUM(CASE
                            WHEN ISNULL(VS.total, 0) > 0 THEN VS.total
                            WHEN ISNULL(VS.valor, 0) > 0 THEN VS.valor
                            ELSE ISNULL(VS.Tarifa, 0)
                        END) AS ValorCliente
                    FROM GTCLIENTESSERVICIOS VS
                    WHERE UPPER(LTRIM(RTRIM(ISNULL(VS.estado, '')))) = 'PROCESADO'
                      AND ISNULL(VS.estadoEliminado, 'NO') <> 'SI'
                      AND ISNULL(VS.estadoProceso, 0) <> 1
                    GROUP BY VS.idCliente
                ),
                PrioridadCliente AS (
                    SELECT
                        idCliente,
                        ValorCliente,
                        PERCENT_RANK() OVER (ORDER BY ValorCliente) AS PercentilValor
                    FROM ValoresCliente
                )
                SELECT
                    S.sec AS COD,
                    ISNULL(NULLIF(LTRIM(RTRIM(S.proceso)), ''), CAST(S.sec AS varchar(20))) AS Proceso,
                    COALESCE(S.fechaVenta, S.fechaRegistro) AS FechaIngreso,
                    S.FechaEntrega AS FechaLimite,
                    C.codCliente AS IdCliente,
                    ISNULL(C.nombreRazonSocial, '') AS Cliente,
                    ISNULL(C.numeroIdentificacion, '') AS Identificacion,
                    ISNULL(SV.descripcion, 'Sin servicio') AS Servicio,
                    ISNULL(NULLIF(EP.descripcion, ''), 'Sin estado') AS EstadoProceso,
                    COALESCE(NULLIF(UA.usu_nombre, ''), NULLIF(UN.usu_nombre, ''), NULLIF(UR.usu_nombre, ''), 'Sin asignar') AS Responsable,
                    ISNULL(PC.ValorCliente, 0) AS ValorCliente,
                    CASE
                        WHEN ISNULL(PC.PercentilValor, 0) >= 0.90 THEN 'CRITICO'
                        WHEN ISNULL(PC.PercentilValor, 0) >= 0.75 THEN 'ALTO'
                        WHEN ISNULL(PC.PercentilValor, 0) >= 0.50 THEN 'MEDIO'
                        ELSE 'BAJO'
                    END AS NivelPrioridadValor,
                    CASE
                        WHEN S.FechaEntrega IS NULL THEN 'Sin fecha'
                        WHEN CAST(S.FechaEntrega AS date) < CONVERT(date, GETDATE()) THEN 'Vencido'
                        WHEN CAST(S.FechaEntrega AS date) = CONVERT(date, GETDATE()) THEN 'Vence hoy'
                        WHEN CAST(S.FechaEntrega AS date) <= DATEADD(day, 3, CONVERT(date, GETDATE())) THEN 'Próximo'
                        ELSE 'En plazo'
                    END AS Riesgo,
                    CASE WHEN S.FechaEntrega IS NOT NULL AND CAST(S.FechaEntrega AS date) < CONVERT(date, GETDATE()) THEN 1 ELSE 0 END AS EsVencido,
                    CASE WHEN S.FechaEntrega IS NOT NULL AND CAST(S.FechaEntrega AS date) BETWEEN CONVERT(date, GETDATE()) AND DATEADD(day, 3, CONVERT(date, GETDATE())) THEN 1 ELSE 0 END AS EsProximo,
                    CASE
                        WHEN ISNULL(S.asignacionUsuario, 0) = 0
                         AND ISNULL(S.asignacionNovedades, 0) = 0
                         AND NOT EXISTS (
                            SELECT 1
                            FROM GTFLUJOESTADO FP
                            WHERE FP.idServicioFlujo = S.sec
                              AND FP.estado = 'PENDIENTE'
                              AND ISNULL(FP.atendido, 0) = 0
                              AND ISNULL(FP.idReceptor, 0) > 0
                         ) THEN 1 ELSE 0
                    END AS EsSinAsignar,
                    CASE
                        WHEN NULLIF(LTRIM(RTRIM(ISNULL(S.observacionAnalisis, ''))), '') IS NOT NULL
                          OR EXISTS (
                            SELECT 1
                            FROM GTFLUJOESTADO FN
                            WHERE FN.idServicioFlujo = S.sec
                              AND FN.estado = 'PENDIENTE'
                              AND ISNULL(FN.atendido, 0) = 0
                          ) THEN 1 ELSE 0
                    END AS EsNovedad,
                    CASE WHEN S.idServicioTipo = 2 AND UPPER(ISNULL(S.estadoAprobado, '')) = 'APROBADO' THEN 1 ELSE 0 END AS EsPeriodico,
                    LEFT(COALESCE(NULLIF(F.mensajeReceptor, ''), NULLIF(F.mensajeEmisor, ''), 'Sin mensajes'), 120) AS UltimoMensaje,
                    F.FechaUltimoMensaje
                FROM GTCLIENTESSERVICIOS S
                INNER JOIN CLIENTES C ON C.codCliente = S.idCliente
                LEFT JOIN GTSERVICIOS SV ON SV.idServicio = S.idServicio
                LEFT JOIN GTESTADOPROCESO EP ON EP.idEstadoProc = S.estadoProceso
                LEFT JOIN Usuario UA ON UA.usu_secuencial = S.asignacionUsuario
                LEFT JOIN Usuario UN ON UN.usu_secuencial = S.asignacionNovedades
                LEFT JOIN PrioridadCliente PC ON PC.idCliente = S.idCliente
                OUTER APPLY (
                    SELECT TOP (1)
                        FF.idReceptor,
                        FF.mensajeEmisor,
                        FF.mensajeReceptor,
                        COALESCE(FF.fechaReceptor, FF.fechaEmisor) AS FechaUltimoMensaje
                    FROM GTFLUJOESTADO FF
                    WHERE FF.idServicioFlujo = S.sec
                      AND ISNULL(FF.origen, 'FLUJO') = 'FLUJO'
                    ORDER BY FF.sec DESC
                ) F
                LEFT JOIN Usuario UR ON UR.usu_secuencial = F.idReceptor
                WHERE ISNULL(S.ESTADO, '') <> 'ELIMINADO'
                  AND ISNULL(S.estadoEliminado, 'NO') <> 'SI'
                  AND ISNULL(S.estadoProceso, 0) <> 1
                  AND (UPPER(ISNULL(S.estadoAprobado, '')) = 'APROBADO' OR UPPER(ISNULL(S.estadoAprobado, '')) LIKE 'PENDIENTE%')
                  AND " + ConstruirFiltroAlcance(tipoUsuario) + ConstruirFiltrosPantalla() + @"
                ORDER BY
                    S.sec DESC";

            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(consulta, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@IdUsuario", SqlDbType.Int).Value = idUsuario;
                AgregarParametrosFiltros(cmd);
                DataTable tabla = new DataTable();
                da.Fill(tabla);
                return tabla;
            }
        }

        private string ConstruirFiltroAlcance(int tipoUsuario)
        {
            if (EsPerfilGlobal(tipoUsuario))
            {
                return "1 = 1";
            }

            if (tipoUsuario == 2 || tipoUsuario == 3)
            {
                return @"(
                    C.idVendedor = @IdUsuario
                    OR C.idVendedor IN (SELECT sec FROM VENDEDOR WHERE idUsuario = @IdUsuario)
                    OR S.idUser = @IdUsuario
                    OR S.idVendedor1 = @IdUsuario
                    OR S.idVendedor1 IN (SELECT sec FROM VENDEDOR WHERE idUsuario = @IdUsuario)
                )";
            }

            if (tipoUsuario == 5 || tipoUsuario == 8)
            {
                return "C.idEjecutivoCuenta = @IdUsuario";
            }

            if (tipoUsuario == 4 || tipoUsuario == 10)
            {
                return @"(
                    C.idEjecutivoCuenta = @IdUsuario
                    OR S.asignacionUsuario = @IdUsuario
                    OR S.asignacionNovedades = @IdUsuario
                    OR EXISTS (SELECT 1 FROM GTFLUJOESTADO FA WHERE FA.idServicioFlujo = S.sec AND FA.idReceptor = @IdUsuario)
                )";
            }

            if (tipoUsuario == 14 || tipoUsuario == 6 || tipoUsuario == 16)
            {
                return "S.ESTADO = 'PROCESADO'";
            }

            if (tipoUsuario == 15)
            {
                return @"(
                    S.asignacionUsuario = @IdUsuario
                    OR EXISTS (SELECT 1 FROM GTFLUJOESTADO FA WHERE FA.idServicioFlujo = S.sec AND FA.idReceptor = @IdUsuario)
                )";
            }

            return @"(
                S.asignacionUsuario = @IdUsuario
                OR S.asignacionNovedades = @IdUsuario
                OR EXISTS (SELECT 1 FROM GTFLUJOESTADO FA WHERE FA.idServicioFlujo = S.sec AND FA.idReceptor = @IdUsuario)
            )";
        }

        private string ConstruirFiltrosPantalla()
        {
            string filtros = string.Empty;
            int valor;

            if (!string.IsNullOrWhiteSpace(txtBusqueda.Text))
            {
                filtros += @" AND (
                    C.nombreRazonSocial LIKE @Busqueda
                    OR C.numeroIdentificacion LIKE @Busqueda
                    OR S.proceso LIKE @Busqueda
                    OR SV.descripcion LIKE @Busqueda
                )";
            }

            if (int.TryParse(ddlEstado.SelectedValue, out valor) && valor > 0)
            {
                filtros += " AND S.estadoProceso = @Estado";
            }

            if (int.TryParse(ddlServicio.SelectedValue, out valor) && valor > 0)
            {
                filtros += " AND S.idServicio = @Servicio";
            }

            if (int.TryParse(ddlResponsable.SelectedValue, out valor) && valor > 0)
            {
                filtros += @" AND (
                    S.asignacionUsuario = @Responsable
                    OR S.asignacionNovedades = @Responsable
                    OR EXISTS (SELECT 1 FROM GTFLUJOESTADO FR WHERE FR.idServicioFlujo = S.sec AND FR.idReceptor = @Responsable)
                )";
            }

            DateTime fecha;
            if (TryParseHtmlDate(txtFechaDesde.Text, out fecha))
            {
                filtros += " AND COALESCE(S.fechaVenta, S.fechaRegistro) >= @FechaDesde";
            }

            if (TryParseHtmlDate(txtFechaHasta.Text, out fecha))
            {
                filtros += " AND COALESCE(S.fechaVenta, S.fechaRegistro) < @FechaHasta";
            }

            return filtros;
        }

        private void AgregarParametrosFiltros(SqlCommand cmd)
        {
            int valor;
            DateTime fecha;

            if (!string.IsNullOrWhiteSpace(txtBusqueda.Text))
            {
                cmd.Parameters.Add("@Busqueda", SqlDbType.NVarChar, 260).Value = "%" + txtBusqueda.Text.Trim() + "%";
            }

            if (int.TryParse(ddlEstado.SelectedValue, out valor) && valor > 0)
            {
                cmd.Parameters.Add("@Estado", SqlDbType.Int).Value = valor;
            }

            if (int.TryParse(ddlServicio.SelectedValue, out valor) && valor > 0)
            {
                cmd.Parameters.Add("@Servicio", SqlDbType.Int).Value = valor;
            }

            if (int.TryParse(ddlResponsable.SelectedValue, out valor) && valor > 0)
            {
                cmd.Parameters.Add("@Responsable", SqlDbType.Int).Value = valor;
            }

            if (TryParseHtmlDate(txtFechaDesde.Text, out fecha))
            {
                cmd.Parameters.Add("@FechaDesde", SqlDbType.DateTime).Value = fecha.Date;
            }

            if (TryParseHtmlDate(txtFechaHasta.Text, out fecha))
            {
                cmd.Parameters.Add("@FechaHasta", SqlDbType.DateTime).Value = fecha.Date.AddDays(1);
            }
        }

                private void CargarIndicadorSaldoFavor(int idUsuario, bool esGlobal)
        {
            try
            {
                int totalCasos = SaldoFavorRentaService.ObtenerContadorPendientes(idUsuario, esGlobal);
                lblServiciosSaldoFavor.Text = totalCasos.ToString("N0") + (totalCasos == 1 ? " caso" : " casos");

                int nuevos = SaldoFavorRentaService.ObtenerNuevosCasosSinAlerta(idUsuario, esGlobal);
                if (nuevos > 0 && Session["AlertaSaldoFavorCerrada"] == null)
                {
                    pnlAlertaSaldoFavor.Visible = true;
                    lblMensajeAlertaSaldoFavor.Text = string.Format(
                        "Se han detectado <strong>{0}</strong> cliente(s) nuevo(s) con Declaración de Renta finalizada y saldo a favor pendiente de gestión.",
                        nuevos);
                }
                else
                {
                    pnlAlertaSaldoFavor.Visible = false;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("CargarIndicadorSaldoFavor error: " + ex.Message);
                lblServiciosSaldoFavor.Text = "0 casos";
                pnlAlertaSaldoFavor.Visible = false;
            }
        }

        protected void btnCerrarAlertaSaldoFavor_Click(object sender, EventArgs e)
        {
            int idUsuario = ObtenerEnteroSesion("userId");
            int tipoUsuario = ObtenerEnteroSesion("tipouser");
            bool esGlobal = EsPerfilGlobal(tipoUsuario);

            SaldoFavorRentaService.MarcarAlertasComoEnviadas(idUsuario, esGlobal);
            Session["AlertaSaldoFavorCerrada"] = true;
            pnlAlertaSaldoFavor.Visible = false;
        }

        private void CargarIndicadores(DataTable casos, int idUsuario, bool esGlobal)
        {
            int sinAsignar = 0;
            int vencidos = 0;
            int proximos = 0;
            int periodicos = 0;
            int casosHoy = 0;
            HashSet<int> clientesActivos = new HashSet<int>();

            foreach (DataRow row in casos.Rows)
            {
                sinAsignar += ObtenerEntero(row, "EsSinAsignar");
                vencidos += ObtenerEntero(row, "EsVencido");
                proximos += ObtenerEntero(row, "EsProximo");
                periodicos += ObtenerEntero(row, "EsPeriodico");

                clientesActivos.Add(ObtenerEntero(row, "IdCliente"));

                if (row["FechaIngreso"] != DBNull.Value && Convert.ToDateTime(row["FechaIngreso"]).Date == DateTime.Today)
                {
                    casosHoy++;
                }
            }

            int atendidosHoy;
            decimal? minutosPromedio;
            ObtenerResumenConversaciones(idUsuario, esGlobal, out atendidosHoy, out minutosPromedio);

            int nivelServicio = casos.Rows.Count == 0
                ? 0
                : Convert.ToInt32(Math.Round(((casos.Rows.Count - vencidos) * 100m) / casos.Rows.Count, MidpointRounding.AwayFromZero));
            nivelServicio = Math.Max(0, Math.Min(100, nivelServicio));

            lblSinAsignar.Text = sinAsignar.ToString("N0");
            lblVencidos.Text = vencidos.ToString("N0");
            lblProximos.Text = proximos.ToString("N0");
            lblPeriodicos.Text = periodicos.ToString("N0");
            lblTiempoRespuesta.Text = FormatearDuracion(minutosPromedio);
            lblCasosHoy.Text = casosHoy.ToString("N0");
            lblAtendidosHoy.Text = atendidosHoy.ToString("N0");
            lblClientesActivos.Text = clientesActivos.Count.ToString("N0");
            lblNivelServicio.Text = nivelServicio + "%";
            barNivelServicio.Style["width"] = nivelServicio + "%";
        }

        private void ObtenerResumenConversaciones(int idUsuario, bool esGlobal, out int atendidosHoy, out decimal? minutosPromedio)
        {
            atendidosHoy = 0;
            minutosPromedio = null;

            string consulta = @"
                SELECT AVG(CAST(DATEDIFF(minute, fechaEmisor, fechaReceptor) AS decimal(18,2)))
                FROM GTFLUJOESTADO
                WHERE fechaEmisor IS NOT NULL
                  AND fechaReceptor IS NOT NULL
                  AND fechaReceptor >= fechaEmisor
                  AND fechaEmisor >= DATEADD(day, -90, GETDATE())
                  AND ISNULL(origen, 'FLUJO') = 'FLUJO'
                  AND (@EsGlobal = 1 OR idReceptor = @IdUsuario);

                SELECT COUNT(*)
                FROM GTFLUJOESTADO
                WHERE fechaReceptor IS NOT NULL
                  AND CAST(fechaReceptor AS date) = CONVERT(date, GETDATE())
                  AND ISNULL(origen, 'FLUJO') = 'FLUJO'
                  AND (@EsGlobal = 1 OR idReceptor = @IdUsuario);";

            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(consulta, conn))
            {
                cmd.Parameters.Add("@IdUsuario", SqlDbType.Int).Value = idUsuario;
                cmd.Parameters.Add("@EsGlobal", SqlDbType.Bit).Value = esGlobal;
                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read() && !reader.IsDBNull(0))
                    {
                        minutosPromedio = Convert.ToDecimal(reader[0]);
                    }

                    if (reader.NextResult() && reader.Read() && !reader.IsDBNull(0))
                    {
                        atendidosHoy = Convert.ToInt32(reader[0]);
                    }
                }
            }
        }

        private DataTable CargarTareasPendientes(int idUsuario, int tipoUsuario)
        {
            string consulta = @"
                SELECT S.sec AS COD,
                       C.codCliente AS IdCliente,
                       ISNULL(NULLIF(LTRIM(RTRIM(S.proceso)), ''), CAST(S.sec AS varchar(20))) AS Proceso,
                       ISNULL(C.nombreRazonSocial, '') AS Cliente,
                       ISNULL(SV.descripcion, 'Sin servicio') AS Servicio,
                       LTRIM(SUBSTRING(F.mensajeEmisor, LEN('Devuelto a Servicio al Cliente:') + 1, 2000)) AS Solicitud,
                       F.fechaEmisor AS FechaSolicitud,
                       ISNULL(NULLIF(UR.usu_nombre, ''), 'Sin destinatario') AS Destinatario
                FROM GTCLIENTESSERVICIOS S
                INNER JOIN CLIENTES C ON C.codCliente = S.idCliente
                LEFT JOIN GTSERVICIOS SV ON SV.idServicio = S.idServicio
                CROSS APPLY (
                    SELECT TOP (1) FE.mensajeEmisor, FE.fechaEmisor, FE.idReceptor
                    FROM GTFLUJOESTADO FE
                    WHERE FE.idServicioFlujo = S.sec
                      AND ISNULL(FE.origen, 'FLUJO') = 'FLUJO'
                      AND FE.estado = 'PENDIENTE'
                      AND ISNULL(FE.atendido, 0) = 0
                      AND FE.mensajeEmisor LIKE 'Devuelto a Servicio al Cliente:%'
                      AND (@EsGlobal = 1 OR FE.idReceptor = @IdUsuario)
                    ORDER BY FE.sec DESC
                ) F
                LEFT JOIN Usuario UR ON UR.usu_secuencial = F.idReceptor
                WHERE S.estadoProceso = 3
                  AND ISNULL(S.ESTADO, '') <> 'ELIMINADO'
                  AND ISNULL(S.estadoEliminado, 'NO') <> 'SI'
                  AND (UPPER(ISNULL(S.estadoAprobado, '')) = 'APROBADO' OR UPPER(ISNULL(S.estadoAprobado, '')) LIKE 'PENDIENTE%')
                  AND (@EsGlobal = 1 OR @EsServicioCliente = 1)
                " + ConstruirFiltrosPantalla() + @"
                ORDER BY F.fechaEmisor ASC, S.sec ASC";

            DataTable tareas = new DataTable();
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(consulta, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@IdUsuario", SqlDbType.Int).Value = idUsuario;
                cmd.Parameters.Add("@EsGlobal", SqlDbType.Bit).Value = EsPerfilGlobal(tipoUsuario);
                cmd.Parameters.Add("@EsServicioCliente", SqlDbType.Bit).Value = tipoUsuario == 5 || tipoUsuario == 8;
                AgregarParametrosFiltros(cmd);
                da.Fill(tareas);
            }

            int totalGestiones = tareas.Rows.Count;
            int totalClientes = tareas.AsEnumerable()
                .Select(row => row.Field<int>("IdCliente"))
                .Distinct()
                .Count();
            lblTareasPendientes.Text = totalGestiones.ToString("N0") + (totalGestiones == 1 ? " gestión" : " gestiones");
            lblClientesAtencion.Text = totalClientes.ToString("N0") + (totalClientes == 1 ? " cliente" : " clientes");
            rptTareasPendientes.DataSource = tareas;
            rptTareasPendientes.DataBind();
            return tareas;
        }

        private void CargarPendientesCliente(DataTable tareas)
        {
            Dictionary<int, ResumenClientePendiente> resumen = new Dictionary<int, ResumenClientePendiente>();
            foreach (DataRow row in tareas.Rows)
            {
                int idCliente = row.Field<int>("IdCliente");
                ResumenClientePendiente item;
                if (!resumen.TryGetValue(idCliente, out item))
                {
                    string cliente = Convert.ToString(row["Cliente"]).Trim();
                    item = new ResumenClientePendiente { Cliente = string.IsNullOrEmpty(cliente) ? "Cliente sin identificar" : cliente };
                    resumen[idCliente] = item;
                }

                item.Total++;
                string servicio = Convert.ToString(row["Servicio"]).Trim();
                if (!string.IsNullOrEmpty(servicio)) item.Servicios.Add(servicio);
                if (row["FechaSolicitud"] != DBNull.Value)
                {
                    DateTime fecha = Convert.ToDateTime(row["FechaSolicitud"]);
                    if (!item.FechaMasAntigua.HasValue || fecha < item.FechaMasAntigua.Value)
                        item.FechaMasAntigua = fecha;
                }
            }

            DataTable tabla = new DataTable();
            tabla.Columns.Add("Cliente", typeof(string));
            tabla.Columns.Add("IdCliente", typeof(int));
            tabla.Columns.Add("Total", typeof(int));
            tabla.Columns.Add("Servicios", typeof(string));
            tabla.Columns.Add("FechaMasAntigua", typeof(DateTime));
            tabla.Columns.Add("FechaTexto", typeof(string));

            foreach (KeyValuePair<int, ResumenClientePendiente> grupo in resumen.OrderBy(x => x.Value.FechaMasAntigua ?? DateTime.MaxValue).ThenByDescending(x => x.Value.Total))
            {
                ResumenClientePendiente item = grupo.Value;
                string servicios = string.Join(", ", item.Servicios.OrderBy(x => x));
                tabla.Rows.Add(item.Cliente, grupo.Key, item.Total, servicios,
                    item.FechaMasAntigua.HasValue ? (object)item.FechaMasAntigua.Value : DBNull.Value,
                    item.FechaMasAntigua.HasValue ? "Desde " + item.FechaMasAntigua.Value.ToString("dd/MM/yyyy") : "Sin fecha");
            }

            rptPendientesCliente.DataSource = tabla;
            rptPendientesCliente.DataBind();
        }

        private void CargarTareas(int idUsuario)
        {
            const string consulta = @"
                DECLARE @Ahora datetime = GETDATE();
                DECLARE @InicioDia date = CONVERT(date, @Ahora);
                DECLARE @InicioSemana date = DATEADD(day, -(DATEDIFF(day, CONVERT(date, '19000101', 112), @InicioDia) % 7), @InicioDia);
                DECLARE @FinSemana date = DATEADD(day, 7, @InicioSemana);

                SELECT
                    ISNULL(tar_asunto, 'Tarea sin asunto') AS Asunto,
                    ISNULL(tar_descripcion, 'Seguimiento programado') AS Detalle,
                    CASE
                        WHEN tar_fin IS NOT NULL AND tar_fin < @Ahora THEN 'Vencida'
                        WHEN COALESCE(tar_inicio, tar_fin) < @InicioDia THEN 'En curso'
                        ELSE 'Programada'
                    END AS Estado,
                    COALESCE(tar_inicio, tar_fin) AS FechaAgenda
                FROM Tarea
                WHERE usu_asignado = @IdUsuario
                  AND ISNULL(tar_estado, '') NOT IN ('Completada', 'Eliminado')
                  AND COALESCE(tar_inicio, tar_fin) < @FinSemana
                  AND (COALESCE(tar_inicio, tar_fin) >= @InicioSemana OR tar_fin > @InicioSemana)
                ORDER BY
                    CASE
                        WHEN CONVERT(date, COALESCE(tar_inicio, tar_fin)) = @InicioDia THEN 0
                        WHEN COALESCE(tar_inicio, tar_fin) > @InicioDia THEN 1
                        ELSE 2
                    END,
                    COALESCE(tar_inicio, tar_fin) ASC,
                    tar_secuencial ASC";

            DataTable agenda = EjecutarTablaConUsuario(consulta, idUsuario, false);
            int hoy = agenda.AsEnumerable().Count(row => row.Field<DateTime>("FechaAgenda").Date == DateTime.Today);
            int otras = agenda.Rows.Count - hoy;
            lblAgendaResumen.Text = hoy.ToString("N0") + " hoy · " + otras.ToString("N0") + (otras == 1 ? " otra de la semana" : " otras de la semana");
            rptTareas.DataSource = PrimerasFilas(agenda, 5);
            rptTareas.DataBind();
        }

        private void CargarMensajes(int idUsuario, bool esGlobal)
        {
            const string pendientes = @"
                SELECT F.sec AS IdFlujo,
                    S.sec AS COD,
                    ISNULL(C.nombreRazonSocial, 'Cliente sin identificar') AS Cliente,
                    LEFT(COALESCE(NULLIF(F.mensajeEmisor, ''), 'Mensaje de seguimiento'), 300) AS Mensaje,
                    F.fechaEmisor AS Fecha,
                    ISNULL(UR.usu_nombre, 'Sin destinatario') AS Destinatario
                FROM GTFLUJOESTADO F
                INNER JOIN GTCLIENTESSERVICIOS S ON S.sec = F.idServicioFlujo
                INNER JOIN CLIENTES C ON C.codCliente = S.idCliente
                LEFT JOIN Usuario UR ON UR.usu_secuencial = F.idReceptor
                WHERE ISNULL(F.origen, 'FLUJO') = 'FLUJO'
                  AND F.estado = 'PENDIENTE'
                  AND ISNULL(F.atendido, 0) = 0
                  AND (@EsGlobal = 1 OR F.idReceptor = @IdUsuario)
                  AND ISNULL(S.ESTADO, '') <> 'ELIMINADO'
                  AND ISNULL(S.estadoEliminado, 'NO') <> 'SI'
                  AND NOT (S.estadoProceso = 3 AND ISNULL(F.mensajeEmisor, '') LIKE 'Devuelto a Servicio al Cliente:%')
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'Devuelto a Análisis:%'
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'Devuelto a Analisis:%'
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'Devuelto a Comercial:%'
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'Devuelto a Cobranza:%'
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'Devuelto a Legal:%'
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'COMERCIAL(%'
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'COBRANZA(%'
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'ANALISIS(%'
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'LEGAL(%'
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'Servicio finalizado por Análisis.%'
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'Servicio finalizado por Analisis.%'
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'Servicio E-fact finalizado.%'
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'Gestión completada y devuelta a %'
                  AND LTRIM(ISNULL(F.mensajeEmisor, '')) NOT LIKE 'Gestion completada y devuelta a %'
                ORDER BY F.fechaEmisor DESC, F.sec DESC";

            DataTable porResponder = EjecutarTablaConUsuario(pendientes, idUsuario, esGlobal);
            lblMensajes.Text = porResponder.Rows.Count.ToString("N0");
            rptMensajesPendientes.DataSource = porResponder;
            rptMensajesPendientes.DataBind();

            const string recientes = @"
                SELECT TOP (5)
                    ISNULL(C.nombreRazonSocial, 'Cliente sin identificar') AS Cliente,
                    LEFT(COALESCE(NULLIF(F.mensajeReceptor, ''), NULLIF(F.mensajeEmisor, ''), 'Mensaje de seguimiento'), 160) AS Mensaje,
                    COALESCE(F.fechaReceptor, F.fechaEmisor) AS Fecha,
                    ISNULL(UR.usu_nombre, 'Sin asignar') AS Responsable,
                    CASE
                        WHEN F.estado = 'PENDIENTE' AND ISNULL(F.atendido, 0) = 0 THEN 'Pendiente'
                        WHEN F.fechaReceptor IS NOT NULL OR ISNULL(F.atendido, 0) = 1 THEN 'Respondido'
                        ELSE ISNULL(NULLIF(F.estado, ''), 'En atención')
                    END AS Estado
                FROM GTFLUJOESTADO F
                INNER JOIN GTCLIENTESSERVICIOS S ON S.sec = F.idServicioFlujo
                INNER JOIN CLIENTES C ON C.codCliente = S.idCliente
                LEFT JOIN Usuario UR ON UR.usu_secuencial = F.idReceptor
                WHERE ISNULL(F.origen, 'FLUJO') = 'FLUJO'
                  AND (@EsGlobal = 1 OR F.idReceptor = @IdUsuario OR F.idEmisor = @IdUsuario)
                ORDER BY COALESCE(F.fechaReceptor, F.fechaEmisor) DESC, F.sec DESC";

            rptMensajes.DataSource = EjecutarTablaConUsuario(recientes, idUsuario, esGlobal);
            rptMensajes.DataBind();
        }

        private static DataTable PrimerasFilas(DataTable tabla, int cantidad)
        {
            DataTable primeras = tabla.Clone();
            foreach (DataRow row in tabla.Rows.Cast<DataRow>().Take(cantidad)) primeras.ImportRow(row);
            return primeras;
        }

        private void MostrarFiltrosActivos()
        {
            List<string> filtros = new List<string>();
            if (!string.IsNullOrWhiteSpace(txtBusqueda.Text)) filtros.Add("Búsqueda: " + txtBusqueda.Text.Trim());
            if (ddlEstado.SelectedValue != "0") filtros.Add("Estado: " + ddlEstado.SelectedItem.Text);
            if (ddlServicio.SelectedValue != "0") filtros.Add("Servicio: " + ddlServicio.SelectedItem.Text);
            if (ddlResponsable.SelectedValue != "0") filtros.Add("Responsable: " + ddlResponsable.SelectedItem.Text);
            DateTime fecha;
            if (TryParseHtmlDate(txtFechaDesde.Text, out fecha)) filtros.Add("Venta desde: " + fecha.ToString("dd/MM/yyyy"));
            if (TryParseHtmlDate(txtFechaHasta.Text, out fecha)) filtros.Add("Venta hasta: " + fecha.ToString("dd/MM/yyyy"));
            lblFiltrosActivos.Text = filtros.Count == 0
                ? "Sin filtros aplicados"
                : "Filtros aplicados: " + Server.HtmlEncode(string.Join(" · ", filtros));
        }

        private DataTable EjecutarTablaConUsuario(string consulta, int idUsuario, bool esGlobal)
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(consulta, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@IdUsuario", SqlDbType.Int).Value = idUsuario;
                if (consulta.Contains("@EsGlobal"))
                {
                    cmd.Parameters.Add("@EsGlobal", SqlDbType.Bit).Value = esGlobal;
                }

                DataTable tabla = new DataTable();
                da.Fill(tabla);
                return tabla;
            }
        }

        private sealed class ResumenClientePendiente
        {
            public string Cliente { get; set; }
            public int Total { get; set; }
            public DateTime? FechaMasAntigua { get; set; }
            public HashSet<string> Servicios { get; private set; }

            public ResumenClientePendiente()
            {
                Servicios = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }
        }

        private static bool TryParseHtmlDate(string value, out DateTime result)
        {
            return DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out result);
        }

        private int ObtenerEnteroSesion(string clave)
        {
            int valor;
            return Session[clave] != null && int.TryParse(Session[clave].ToString(), out valor) ? valor : 0;
        }

        private static int ObtenerEntero(DataRow row, string columna)
        {
            return row[columna] == DBNull.Value ? 0 : Convert.ToInt32(row[columna]);
        }

        private static bool EsPerfilGlobal(int tipoUsuario)
        {
            return tipoUsuario == 1 || tipoUsuario == 7 || tipoUsuario == 13;
        }

        private static string FormatearDuracion(decimal? minutos)
        {
            if (!minutos.HasValue) return "-";
            int total = Convert.ToInt32(Math.Round(minutos.Value, MidpointRounding.AwayFromZero));
            if (total < 60) return total + " min";
            if (total < 1440) return (total / 60) + " h";
            return (total / 1440) + " d " + ((total % 1440) / 60) + " h";
        }

        private void MostrarError(Exception ex)
        {
            pnlError.Visible = true;
            lblError.Text = "No fue posible cargar el dashboard. Revise la conexión y la estructura de datos del módulo.";
            Trace.Warn("ServicioClienteDashboard", ex.Message, ex);
        }
    }
}
