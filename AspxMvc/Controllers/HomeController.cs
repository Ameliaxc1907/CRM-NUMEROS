using System.Web.Mvc;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Data.SqlClient;
using AspxMvc.Models;
using System.Linq;
using System;
using AspxMvc.Datos;
using AspxMvc.Clases;
using OfficeOpenXml;

namespace AspxMvc.Controllers
{
    public class HomeController : Controller
    {
        // NOTA: En MVC, la Session se accede mediante Session["Key"]
        private const string SessionKey = "userId";
        private readonly string ConnString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        private static string FormatoMoneda(decimal valor)
        {
            return string.Format("{0:C2}", valor);
        }

        private static string FormatoCambio(decimal actual, decimal anterior, string sufijo)
        {
            if (anterior == 0)
                return actual > 0 ? "Nuevo " + sufijo : "Sin cambio";

            decimal variacion = ((actual - anterior) / anterior) * 100m;
            string signo = variacion >= 0 ? "+" : "";
            return signo + variacion.ToString("0.0") + "% vs " + sufijo;
        }

        // ==========================================================
        // VISTA PRINCIPAL (GET: /Home/Index)
        // ==========================================================
        public ActionResult Index()
        {
            // 1. Manejo de Sesión y Redirección (Middleware en MVC)
            int currentUserId;
            if (Session[SessionKey] == null || !int.TryParse(Convert.ToString(Session[SessionKey]), out currentUserId))
            {
                // Redirige al login si la sesión no existe
                return RedirectToAction("IngresoSistema", "PaginasUsuarios");
            }

            // 2. Pasar el ID de Usuario a la vista a través del ViewBag
            ViewBag.CurrentUserId = currentUserId;
            ViewBag.MiEspacioPendientes = 0;
            try
            {
                ViewBag.MiEspacioPendientes = MiEspacio_DataAccess.ContarPendientes(currentUserId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("No fue posible contar pendientes de Mi Espacio: " + ex);
            }

            DateTime hoy = Asistencia_DataAccess.ObtenerHoyEcuador();
            DateTime inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
            DateTime inicioProximoMes = inicioMes.AddMonths(1);
            DateTime inicioMesAnterior = inicioMes.AddMonths(-1);

            const string dashboardSql = @"
                ;WITH MovimientosIngresos AS
                (
                    " + IngresosDashboardDataAccess.MovimientosSql + @"
                ),
                Ingresos AS
                (
                    SELECT
                        IngresosMes = COALESCE(SUM(CASE
                            WHEN FechaMovimiento >= @InicioMes AND FechaMovimiento < @Hasta
                            THEN Monto ELSE 0 END), 0),
                        IngresosMesAnterior = COALESCE(SUM(CASE
                            WHEN FechaMovimiento >= @Desde AND FechaMovimiento < @InicioMes
                            THEN Monto ELSE 0 END), 0),
                        IngresosAuditados = COALESCE(SUM(CASE
                            WHEN FechaMovimiento >= @InicioMes AND FechaMovimiento < @Hasta
                            THEN 1 ELSE 0 END), 0)
                    FROM MovimientosIngresos
                ),
                Compras AS
                (
                    SELECT
                        GastosMes = COALESCE(SUM(CASE
                            WHEN fechaEmision >= @InicioMes AND fechaEmision < @Hasta
                            THEN ISNULL([base], 0) ELSE 0 END), 0),
                        GastosMesAnterior = COALESCE(SUM(CASE
                            WHEN fechaEmision >= @Desde AND fechaEmision < @InicioMes
                            THEN ISNULL([base], 0) ELSE 0 END), 0)
                    FROM dbo.GTCOMPRAS WITH (NOLOCK)
                    WHERE estado = 1
                      AND fechaEmision >= @Desde
                      AND fechaEmision < @Hasta
                ),
                Clientes AS
                (
                    SELECT
                        ClientesActivos = COUNT(1),
                        ClientesMesAnterior = COALESCE(SUM(CASE
                            WHEN fechaIngreso < @InicioMes THEN 1 ELSE 0 END), 0)
                    FROM dbo.CLIENTES WITH (NOLOCK)
                    WHERE estado = 'A'
                ),
                ServiciosActivos AS
                (
                    SELECT
                        sec,
                        Total = ISNULL(total, 0),
                        estadoAprobado,
                        asignacionUsuario,
                        fechaAnalisis
                    FROM dbo.GTCLIENTESSERVICIOS WITH (NOLOCK)
                    WHERE ISNULL(estado, '') <> 'ELIMINADO'
                      AND ISNULL(estadoEliminado, '') <> 'SI'
                ),
                Pagos AS
                (
                    SELECT
                        P.idClienteServicio,
                        Pagado = SUM(ISNULL(P.valor, 0))
                    FROM dbo.GTPAGOS P WITH (NOLOCK)
                    INNER JOIN ServiciosActivos S ON S.sec = P.idClienteServicio
                    WHERE P.estado = 'true'
                      AND P.idClienteServicio IS NOT NULL
                    GROUP BY P.idClienteServicio
                ),
                Servicios AS
                (
                    SELECT
                        CuentasPorCobrar = COALESCE(SUM(CASE
                            WHEN S.Total - ISNULL(P.Pagado, 0) > 0
                            THEN S.Total - ISNULL(P.Pagado, 0) ELSE 0 END), 0),
                        CobranzasPendientes = COALESCE(SUM(CASE
                            WHEN S.Total - ISNULL(P.Pagado, 0) > 0 THEN 1 ELSE 0 END), 0),
                        CotizacionesPendientes = COALESCE(SUM(CASE
                            WHEN ISNULL(S.estadoAprobado, '') <> 'APROBADO' THEN 1 ELSE 0 END), 0),
                        AnalisisPendientes = COALESCE(SUM(CASE
                            WHEN S.estadoAprobado = 'APROBADO' AND S.fechaAnalisis IS NULL THEN 1 ELSE 0 END), 0),
                        ServiciosAsignados = COALESCE(SUM(CASE
                            WHEN S.asignacionUsuario = @UsuarioId THEN 1 ELSE 0 END), 0)
                    FROM ServiciosActivos S
                    LEFT JOIN Pagos P ON P.idClienteServicio = S.sec
                ),
                Tareas AS
                (
                    SELECT
                        TareasPendientes = COUNT(1),
                        TareasHoy = COALESCE(SUM(CASE
                            WHEN tar_inicio >= @InicioMes THEN 1 ELSE 0 END), 0)
                    FROM dbo.Tarea WITH (NOLOCK)
                    WHERE usu_asignado = @UsuarioId
                      AND ISNULL(tar_estado, N'') <> N'Finalizado'
                      AND ISNULL(tar_estado, N'') <> N'Completada'
                ),
                Usuarios AS
                (
                    SELECT
                        UsuariosActivos = COUNT(1),
                        CobradoresActivos = COALESCE(SUM(CASE
                            WHEN cobranza = 1 THEN 1 ELSE 0 END), 0)
                    FROM dbo.Usuario WITH (NOLOCK)
                    WHERE usu_estado = 'A'
                ),
                MensajesPendientes AS
                (
                    SELECT Total = COUNT(1)
                    FROM dbo.Mensajes WITH (NOLOCK)
                    WHERE DestinatarioID = @UsuarioId
                      AND (Leido = 0 OR (origen IN ('AUTORIZACION_TARIFA', 'AUTORIZACION_SIN_ANTICIPO') AND estado = 'PENDIENTE'))
                )
                SELECT
                    Usuario = (SELECT TOP (1) usu_nombre FROM dbo.Usuario WITH (NOLOCK) WHERE usu_secuencial = @UsuarioId),
                    I.IngresosMes,
                    I.IngresosMesAnterior,
                    I.IngresosAuditados,
                    C.GastosMes,
                    C.GastosMesAnterior,
                    CL.ClientesActivos,
                    CL.ClientesMesAnterior,
                    S.CuentasPorCobrar,
                    S.CobranzasPendientes,
                    S.CotizacionesPendientes,
                    S.AnalisisPendientes,
                    S.ServiciosAsignados,
                    T.TareasPendientes,
                    T.TareasHoy,
                    U.UsuariosActivos,
                    U.CobradoresActivos,
                    M.Total AS MensajesPendientes
                FROM Ingresos I
                CROSS JOIN Compras C
                CROSS JOIN Clientes CL
                CROSS JOIN Servicios S
                CROSS JOIN Tareas T
                CROSS JOIN Usuarios U
                CROSS JOIN MensajesPendientes M;";

            using (var conexion = new SqlConnection(ConnString))
            using (var comando = new SqlCommand(dashboardSql, conexion))
            {
                comando.CommandTimeout = 60;
                comando.Parameters.Add("@UsuarioId", System.Data.SqlDbType.Int).Value = currentUserId;
                comando.Parameters.Add("@InicioMes", System.Data.SqlDbType.DateTime).Value = inicioMes;
                comando.Parameters.Add("@Hasta", System.Data.SqlDbType.DateTime).Value = inicioProximoMes;
                comando.Parameters.Add("@Desde", System.Data.SqlDbType.DateTime).Value = inicioMesAnterior;

                conexion.Open();
                using (var reader = comando.ExecuteReader(System.Data.CommandBehavior.SingleRow))
                {
                    if (!reader.Read())
                        throw new InvalidOperationException("No fue posible obtener los indicadores del inicio.");

                    string usuario = Convert.ToString(reader["Usuario"]);
                    if (string.IsNullOrWhiteSpace(usuario))
                        usuario = Convert.ToString(Session["userName"]);
                    if (string.IsNullOrWhiteSpace(usuario))
                        usuario = "Usuario";

                    decimal ingresosMes = Convert.ToDecimal(reader["IngresosMes"]);
                    decimal ingresosMesAnterior = Convert.ToDecimal(reader["IngresosMesAnterior"]);
                    decimal gastosMes = Convert.ToDecimal(reader["GastosMes"]);
                    decimal gastosMesAnterior = Convert.ToDecimal(reader["GastosMesAnterior"]);
                    int clientesActivos = Convert.ToInt32(reader["ClientesActivos"]);
                    int clientesMesAnterior = Convert.ToInt32(reader["ClientesMesAnterior"]);
                    decimal cuentasPorCobrar = Convert.ToDecimal(reader["CuentasPorCobrar"]);
                    int cobranzasPendientes = Convert.ToInt32(reader["CobranzasPendientes"]);
                    int tareasPendientes = Convert.ToInt32(reader["TareasPendientes"]);
                    int tareasHoy = Convert.ToInt32(reader["TareasHoy"]);
                    int cotizacionesPendientes = Convert.ToInt32(reader["CotizacionesPendientes"]);
                    int analisisPendientes = Convert.ToInt32(reader["AnalisisPendientes"]);
                    int serviciosAsignados = Convert.ToInt32(reader["ServiciosAsignados"]);
                    int usuariosActivos = Convert.ToInt32(reader["UsuariosActivos"]);
                    int cobradoresActivos = Convert.ToInt32(reader["CobradoresActivos"]);

                    ViewBag.Usuario = usuario;
                    int msgPend = Convert.ToInt32(reader["MensajesPendientes"]);
                    try
                    {
                        msgPend += ObtenerSolicitudesPendientesNoNotificadas(currentUserId).Count;
                    }
                    catch { }
                    ViewBag.MessageCount = msgPend;
                    ViewBag.IngresosMes = FormatoMoneda(ingresosMes);
                    ViewBag.IngresosMesMeta = FormatoCambio(ingresosMes, ingresosMesAnterior, "mes anterior");
                    ViewBag.GastosMes = FormatoMoneda(gastosMes);
                    ViewBag.GastosMesMeta = FormatoCambio(gastosMes, gastosMesAnterior, "mes anterior");
                    ViewBag.ClientesActivos = clientesActivos.ToString("N0");
                    ViewBag.ClientesActivosMeta = (clientesActivos - clientesMesAnterior).ToString("+#,0;-#,0;0") + " este mes";
                    ViewBag.CuentasPorCobrar = FormatoMoneda(cuentasPorCobrar);
                    ViewBag.CuentasPorCobrarMeta = cobranzasPendientes.ToString("N0") + " servicios con saldo";
                    ViewBag.TareasPendientes = tareasPendientes.ToString("N0");
                    ViewBag.TareasPendientesMeta = tareasHoy.ToString("N0") + " registradas este mes";

                    ViewBag.ComercialEstado = cotizacionesPendientes.ToString("N0") + " ventas/cotizaciones pendientes";
                    ViewBag.ExperticiaEstado = serviciosAsignados.ToString("N0") + " servicios asignados";
                    ViewBag.AnalisisEstado = analisisPendientes.ToString("N0") + " análisis por resolver";
                    ViewBag.ContableEstado = Convert.ToInt32(reader["IngresosAuditados"]).ToString("N0") + " cobros auditados este mes";
                    ViewBag.AdministrativoEstado = tareasPendientes.ToString("N0") + " tareas activas";
                    ViewBag.LegalEstado = cotizacionesPendientes.ToString("N0") + " gestiones por aprobar";
                    ViewBag.CobranzaEstado = cobranzasPendientes.ToString("N0") + " cuentas con saldo";
                    ViewBag.EmpresaEstado = usuariosActivos.ToString("N0") + " usuarios activos / " + cobradoresActivos.ToString("N0") + " cobranza";
                }
            }

            ViewBag.FechaDashboard = hoy.ToString("dd 'de' MMMM 'de' yyyy", new System.Globalization.CultureInfo("es-ES"));
            return View();
        }

        [HttpGet]
        public ActionResult IngresosMes(string mes, int pagina = 1)
        {
            if (!AccesoAdministrador.Actual) return new HttpStatusCodeResult(403);
            Response.Cache.SetNoStore();

            DateTime hoy = Asistencia_DataAccess.ObtenerHoyEcuador();
            DateTime mesActual = new DateTime(hoy.Year, hoy.Month, 1);
            var historial = IngresosDashboardDataAccess.Consultar(ConnString, SeleccionarMesIngresos(mes, mesActual), pagina, false);
            historial.MesActual = mesActual;
            return View(historial);
        }

        [HttpGet]
        public ActionResult ExportarIngresosMes(string mes)
        {
            if (!AccesoAdministrador.Actual) return new HttpStatusCodeResult(403);
            Response.Cache.SetNoStore();

            DateTime hoy = Asistencia_DataAccess.ObtenerHoyEcuador();
            DateTime periodo = SeleccionarMesIngresos(mes, new DateTime(hoy.Year, hoy.Month, 1));
            var historial = IngresosDashboardDataAccess.Consultar(ConnString, periodo, 1, true);
            using (var paquete = new ExcelPackage())
            {
                var hoja = paquete.Workbook.Worksheets.Add("Ingresos");
                const string formatoMonto = "\"$\"#,##0.00";
                hoja.Cells["A1"].Value = "Mes";
                hoja.Cells["B1"].Value = periodo.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                hoja.Cells["A2"].Value = "Total de ingresos";
                hoja.Cells["B2"].Value = historial.Total;
                hoja.Cells["B2"].Style.Numberformat.Format = formatoMonto;
                string[] encabezados = { "Fecha de pago", "Fecha de registro", "N.º movimiento", "Origen", "Cliente", "Proceso",
                    "Servicio", "Responsable del registro", "Método", "Referencia", "Total del servicio", "Monto cobrado" };
                for (int i = 0; i < encabezados.Length; i++)
                    hoja.Cells[4, i + 1].Value = encabezados[i];
                hoja.Cells[4, 1, 4, encabezados.Length].Style.Font.Bold = true;
                if (historial.Cantidad > 0)
                {
                    hoja.Cells[5, 1].LoadFromDataTable(historial.Movimientos, false);
                    int ultimaFila = 4 + historial.Cantidad;
                    hoja.Cells[5, 1, ultimaFila, 1].Style.Numberformat.Format = "dd/mm/yyyy";
                    hoja.Cells[5, 2, ultimaFila, 2].Style.Numberformat.Format = "dd/mm/yyyy hh:mm";
                    hoja.Cells[5, encabezados.Length - 1, ultimaFila, encabezados.Length].Style.Numberformat.Format = formatoMonto;
                    hoja.Cells[4, 1, ultimaFila, encabezados.Length].AutoFilter = true;
                }
                hoja.View.FreezePanes(5, 1);
                hoja.Cells[hoja.Dimension.Address].AutoFitColumns(12, 42);
                return File(paquete.GetAsByteArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    "ingresos-" + periodo.ToString("yyyy-MM", CultureInfo.InvariantCulture) + ".xlsx");
            }
        }

        private static DateTime SeleccionarMesIngresos(string mes, DateTime mesActual)
        {
            DateTime periodo;
            return DateTime.TryParseExact(mes, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out periodo)
                && periodo.Year >= 1753 && periodo <= mesActual ? periodo : mesActual;
        }

        [HttpPost]
        public ActionResult GuardarModuloSesion(string modulo)
        {
            if (!string.IsNullOrEmpty(modulo))
            {
                Session["modulo"] = modulo;
                return Json(new { success = true });
            }

            // Devuelve un JSON indicando fallo
            return Json(new { success = false, message = "Módulo no proporcionado" });
        }
        // ==========================================================
        // LLAMADAS AJAX
        // ==========================================================

        // GET: /Home/GetMessageCount
        // Se llama al cargar la página. Obtiene el ID directamente de la Sesión.
        [HttpPost]
        public JsonResult GetMessageCount()
        {
            int currentUserId = 0;
            if (Session[SessionKey] == null || !int.TryParse(Session[SessionKey].ToString(), out currentUserId))
            {
                return Json(0); // Sesión no encontrada o inválida
            }

            try
            {
                NotificacionesAutomaticasService.ProcesarTransferenciasCobranza();
            }
            catch
            {
                // La bandeja sigue disponible aunque falle el proceso de vencimientos.
            }

            string sql = "SELECT COUNT(*) FROM dbo.Mensajes WHERE DestinatarioID = @UserId AND (Leido = 0 OR (origen IN ('AUTORIZACION_TARIFA', 'AUTORIZACION_SIN_ANTICIPO') AND estado = 'PENDIENTE'));";

            try
            {
                int count;
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@UserId", System.Data.SqlDbType.Int).Value = currentUserId;
                    conn.Open();
                    count = (int)cmd.ExecuteScalar();
                }

                try
                {
                    count += ObtenerSolicitudesPendientesNoNotificadas(currentUserId).Count;
                }
                catch { }

                return Json(count); // Retorna el conteo como un JSON simple
            }
            catch
            {
                return Json(0);
            }
        }

        // POST: /Home/SearchUsers
        public JsonResult SearchUsers(string term)
        {
            var users = new List<UsuarioBusqueda>();
            if (string.IsNullOrWhiteSpace(term))
                return Json(users, JsonRequestBehavior.AllowGet);

            const string sql = @"
                SELECT TOP (20) usu_secuencial, usu_nombre
                FROM dbo.Usuario WITH (NOLOCK)
                WHERE usu_nombre LIKE @searchTerm
                ORDER BY
                    CASE WHEN usu_nombre LIKE @startsWith THEN 0 ELSE 1 END,
                    usu_nombre;";

            using (var conn = new SqlConnection(ConnString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                string normalizedTerm = term.Trim();
                if (normalizedTerm.Length > 80)
                    normalizedTerm = normalizedTerm.Substring(0, 80);
                cmd.Parameters.Add("@searchTerm", System.Data.SqlDbType.VarChar, 82).Value = "%" + normalizedTerm + "%";
                cmd.Parameters.Add("@startsWith", System.Data.SqlDbType.VarChar, 81).Value = normalizedTerm + "%";
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        users.Add(new UsuarioBusqueda
                        {
                            label = reader["usu_nombre"].ToString(),
                            value = reader["usu_secuencial"].ToString()
                        });
                    }
                }
            }
            return Json(users, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult GetPendingMessages(int limit)
        {
            var response = new MensajesResponse { Messages = new List<MensajeData>(), TotalCount = 0 };

            int currentUserId;
            if (Session[SessionKey] == null || !int.TryParse(Convert.ToString(Session[SessionKey]), out currentUserId))
                return Json(response);

            const string sql = @"
                SELECT COUNT(1)
                FROM dbo.Mensajes WITH (NOLOCK)
                WHERE DestinatarioID = @UsuarioId
                  AND (Leido = 0 OR (origen IN ('AUTORIZACION_TARIFA', 'AUTORIZACION_SIN_ANTICIPO') AND estado = 'PENDIENTE'));

                SELECT TOP (@Limit)
                    M.MensajeID,
                    M.RemitenteID,
                    U.usu_nombre,
                    M.Mensaje,
                    M.FechaEnvio,
                    M.origen,
                    M.estado,
                    M.MensajePadreID,
                    M.Leido,
                    M.idServicio
                FROM dbo.Mensajes M
                INNER JOIN dbo.Usuario U ON U.usu_secuencial = M.RemitenteID
                WHERE M.DestinatarioID = @UsuarioId
                  AND (M.Leido = 0 OR (M.origen IN ('AUTORIZACION_TARIFA', 'AUTORIZACION_SIN_ANTICIPO') AND M.estado = 'PENDIENTE'))
                ORDER BY
                    CASE WHEN M.origen IN ('AUTORIZACION_TARIFA', 'AUTORIZACION_SIN_ANTICIPO') AND M.estado = 'PENDIENTE' THEN 0 ELSE 1 END,
                    M.MensajeID DESC;";

            int effectiveLimit = Math.Max(10, Math.Min(limit <= 0 ? 10 : limit, 50));

            using (var conn = new SqlConnection(ConnString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@UsuarioId", System.Data.SqlDbType.Int).Value = currentUserId;
                cmd.Parameters.Add("@Limit", System.Data.SqlDbType.Int).Value = effectiveLimit;
                conn.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                        response.TotalCount = reader.GetInt32(0);

                    if (reader.NextResult())
                    {
                        int mensajeIdOrdinal = reader.GetOrdinal("MensajeID");
                        int remitenteIdOrdinal = reader.GetOrdinal("RemitenteID");
                        int nombreOrdinal = reader.GetOrdinal("usu_nombre");
                        int mensajeOrdinal = reader.GetOrdinal("Mensaje");
                        int fechaOrdinal = reader.GetOrdinal("FechaEnvio");
                        int origenOrdinal = reader.GetOrdinal("origen");
                        int estadoOrdinal = reader.GetOrdinal("estado");
                        int padreOrdinal = reader.GetOrdinal("MensajePadreID");
                        int leidoOrdinal = reader.GetOrdinal("Leido");
                        int ventaOrdinal = reader.GetOrdinal("idServicio");

                        while (reader.Read())
                        {
                            string origen = reader.IsDBNull(origenOrdinal) ? string.Empty : reader.GetString(origenOrdinal).Trim();
                            string estado = reader.IsDBNull(estadoOrdinal) ? string.Empty : reader.GetString(estadoOrdinal).Trim();
                            int? padreId = reader.IsDBNull(padreOrdinal) ? (int?)null : reader.GetInt32(padreOrdinal);
                            string tipoElem = (string.Equals(origen, AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.OrigenMensajeSolicitud, StringComparison.OrdinalIgnoreCase)
                                    || string.Equals(origen, AspxMvc.GestionTributaria.VentaSinAnticipoAutorizacionService.OrigenMensajeSolicitud, StringComparison.OrdinalIgnoreCase))
                                ? "SOLICITUD_AUTORIZACION"
                                : ((string.Equals(origen, AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.OrigenMensajeNotificacion, StringComparison.OrdinalIgnoreCase)
                                        || string.Equals(origen, AspxMvc.GestionTributaria.VentaSinAnticipoAutorizacionService.OrigenMensajeNotificacion, StringComparison.OrdinalIgnoreCase))
                                    ? "NOTIFICACION"
                                    : "MENSAJE");

                            response.Messages.Add(new MensajeData
                            {
                                MessageId = reader.GetInt32(mensajeIdOrdinal),
                                SenderId = reader.GetInt32(remitenteIdOrdinal),
                                SenderName = reader.IsDBNull(nombreOrdinal) ? string.Empty : reader.GetString(nombreOrdinal),
                                Message = reader.IsDBNull(mensajeOrdinal) ? string.Empty : reader.GetString(mensajeOrdinal),
                                Date = reader.GetDateTime(fechaOrdinal).ToString("dd/MM/yyyy HH:mm"),
                                IsRead = !reader.IsDBNull(leidoOrdinal) && reader.GetBoolean(leidoOrdinal),
                                TipoElemento = tipoElem,
                                EstadoSolicitud = estado,
                                SolicitudAutorizacionId = string.Equals(tipoElem, "SOLICITUD_AUTORIZACION", StringComparison.Ordinal) ? padreId : null,
                                VentaBorradorId = NotificacionesAutomaticasService.EsAvisoBorradorParaVendedor(origen, estado)
                                    && !reader.IsDBNull(ventaOrdinal) ? (int?)reader.GetInt32(ventaOrdinal) : null,
                                VentaResolucionSriId = origen == AspxMvc.GestionTributaria.ComunicacionResolucionSriService.OrigenAviso
                                    && !reader.IsDBNull(ventaOrdinal) ? (int?)reader.GetInt32(ventaOrdinal) : null
                            });
                        }
                    }
                }
            }

            try
            {
                var faltantes = ObtenerSolicitudesPendientesNoNotificadas(currentUserId);
                if (faltantes.Count > 0)
                {
                    var culture = CultureInfo.GetCultureInfo("es-EC");
                    int insertIdx = 0;
                    foreach (var sol in faltantes)
                    {
                        if (response.Messages.Any(m => m.SolicitudAutorizacionId == sol.SolicitudId))
                            continue;

                        response.Messages.Insert(insertIdx++, new MensajeData
                        {
                            MessageId = 0,
                            SenderId = sol.UsuarioSolicitanteId,
                            SenderName = sol.UsuarioSolicitanteNombre ?? string.Empty,
                            Message = string.Format(culture,
                                "Solicitud #{0} · {1} · Recuperable: USD {2:N2} · Tarifa: {3:0.##}% → {4:0.##}% · Motivo: {5}",
                                sol.SolicitudId, sol.ClienteNombre, sol.ValorRecuperableBase, sol.TarifaOriginal, sol.TarifaSolicitada, sol.MotivoSolicitud),
                            Date = sol.FechaSolicitudTexto ?? string.Empty,
                            IsRead = false,
                            TipoElemento = "SOLICITUD_AUTORIZACION",
                            EstadoSolicitud = sol.Estado,
                            SolicitudAutorizacionId = sol.SolicitudId
                        });
                        response.TotalCount++;
                    }
                    if (response.Messages.Count > effectiveLimit)
                    {
                        response.Messages = response.Messages.Take(effectiveLimit).ToList();
                    }
                }
            }
            catch { }

            return Json(response);
        }

        private List<AspxMvc.GestionTributaria.SolicitudCambioTarifaDto> ObtenerSolicitudesPendientesNoNotificadas(int currentUserId)
        {
            if (currentUserId <= 0 || !AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.UsuarioPuedeResolver(currentUserId))
                return new List<AspxMvc.GestionTributaria.SolicitudCambioTarifaDto>();

            var pendientes = AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.ListarSolicitudesParaUsuario(
                currentUserId,
                AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.EstadoPendiente);

            if (pendientes.Count == 0)
                return pendientes;

            var yaNotificadas = new HashSet<int>();
            const string sqlExist = @"
                SELECT DISTINCT MensajePadreID
                FROM dbo.Mensajes WITH (NOLOCK)
                WHERE DestinatarioID = @UserId
                  AND origen = 'AUTORIZACION_TARIFA'
                  AND estado = 'PENDIENTE'
                  AND MensajePadreID IS NOT NULL;";

            using (var conn = new SqlConnection(ConnString))
            using (var cmd = new SqlCommand(sqlExist, conn))
            {
                cmd.Parameters.Add("@UserId", System.Data.SqlDbType.Int).Value = currentUserId;
                conn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        yaNotificadas.Add(rd.GetInt32(0));
                    }
                }
            }

            return pendientes.Where(s => !yaNotificadas.Contains(s.SolicitudId)).ToList();
        }
        // Asegúrate de que tienes un modelo para recibir los datos, por ejemplo:
        // public class EnvioMensajeModel
        // {
        //     public string RecipientIds { get; set; }
        //     public string MessageText { get; set; }
        //     public int? ParentMessageId { get; set; } // <--- NUEVA PROPIEDAD OPCIONAL
        // }

        // En tu HomeController.cs (o donde esté SaveMessage):
        [HttpPost]
        public JsonResult SaveMessage(string recipientIds, string messageText, int? parentMessageId)
        {
            // 1. Validación de Sesión
            if (Session[SessionKey] == null) return Json("Error: Sesión expirada.");
            int currentUserId = Convert.ToInt32(Session[SessionKey]);

            if (string.IsNullOrWhiteSpace(recipientIds) || string.IsNullOrWhiteSpace(messageText))
            {
                return Json("Error: Faltan datos obligatorios.");
            }

            // 2. Procesar Multi-Receptor (Convertir "1,2,3" en lista de int)
            var ids = recipientIds.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                 .Select(id =>
                                 {
                                     int recipientId;
                                     return int.TryParse(id.Trim(), out recipientId) && recipientId > 0
                                         ? (int?)recipientId
                                         : null;
                                 })
                                 .Where(id => id.HasValue)
                                 .Select(id => id.Value)
                                 .Distinct()
                                 .ToList();

            if (ids.Count == 0)
                return Json("Error: No hay destinatarios válidos.");

            try
            {
                using (var conn = new SqlConnection(ConnString))
                {
                    conn.Open();
                    // Usamos una transacción para asegurar que se envíe a TODOS o a NADIE
                    using (var trans = conn.BeginTransaction())
                    {
                        try
                        {
                            const string sql = @"
                                INSERT INTO Mensajes (RemitenteID, DestinatarioID, Mensaje, FechaEnvio, Leido, MensajePadreID)
                                VALUES (@SenderId, @RecipientId, @Msg, GETDATE(), 0, @ParentId)";

                            using (var cmd = new SqlCommand(sql, conn, trans))
                            {
                                cmd.Parameters.Add("@SenderId", System.Data.SqlDbType.Int).Value = currentUserId;
                                var recipientParameter = cmd.Parameters.Add("@RecipientId", System.Data.SqlDbType.Int);
                                cmd.Parameters.Add("@Msg", System.Data.SqlDbType.NVarChar, -1).Value = messageText;
                                cmd.Parameters.Add("@ParentId", System.Data.SqlDbType.Int).Value = (object)parentMessageId ?? DBNull.Value;

                                foreach (int recipientId in ids)
                                {
                                    recipientParameter.Value = recipientId;
                                    cmd.ExecuteNonQuery();
                                }
                            }
                            trans.Commit();
                            return Json("Mensaje enviado correctamente a " + ids.Count + " destinatario(s).");
                        }
                        catch
                        {
                            trans.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json("Error crítico: " + ex.Message);
            }
        }
        [HttpPost]
        public JsonResult GetAlertasInternasCount()
        {
            // 1. Obtener el ID del usuario actual de la sesión.
            // **Ajusta esto a la forma exacta en que obtienes el ID en tu sistema.**
            if (Session["userId"] == null)
            {
                // En un entorno de producción, esto debería redirigir al login o devolver 0.
                return Json(0);
            }
            int currentUserId = (int)Session["userId"];

            try
            {
                const string sql = @"
                    SELECT COALESCE(SUM(
                        CASE WHEN idEmisor = @UsuarioId AND EmisorLeido = 0 AND mensajeReceptor IS NOT NULL THEN 1 ELSE 0 END
                        + CASE WHEN idReceptor = @UsuarioId AND respuestaLeido = 0 THEN 1 ELSE 0 END
                    ), 0)
                    FROM dbo.GTFLUJOESTADO;";

                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@UsuarioId", System.Data.SqlDbType.Int).Value = currentUserId;
                    conn.Open();
                    return Json(Convert.ToInt32(cmd.ExecuteScalar()));
                }
            }
            catch (Exception ex)
            {
                // Loguea el error
                System.Diagnostics.Debug.WriteLine($"Error al contar alertas: {ex.Message}");
                return Json(0);
            }
        }

        // Método auxiliar para obtener el Usuario ID actual desde la sesión
        private int GetCurrentUserId()
        {
            if (Session["userId"] != null)
            {
                return Convert.ToInt32(Session["userId"]);
            }
            // Si ViewBag.CurrentUserId está en la vista, se puede usar como fallback 
            // Para propósitos de prueba de integración, si la sesión está vacía, usamos un ID simulado (ej. 1)
            return 1;
        }
        /// <summary>
        /// GET: /Home/ObtenerMarcacionesHoy
        /// Obtiene las horas marcadas para el día de hoy del colaborador actual.
        /// </summary>
        [HttpGet]
        public JsonResult ObtenerMarcacionesHoy()
        {
            try
            {
                int usuarioId = GetCurrentUserId();
                var marcaciones = Asistencia_DataAccess.ObtenerMarcacionesHoy(usuarioId);
                if (marcaciones.Count == 0)
                {
                    return Json(new
                    {
                        entrada = (string)null,
                        salidaAlmuerzo = (string)null,
                        entradaAlmuerzo = (string)null,
                        salida = (string)null,
                        message = "Sin marcaciones registradas hoy"
                    }, JsonRequestBehavior.AllowGet);
                }
                return Json(new
                {
                    entrada = marcaciones.ContainsKey("entrada") ? marcaciones["entrada"] : null,
                    salidaAlmuerzo = marcaciones.ContainsKey("salidaAlmuerzo") ? marcaciones["salidaAlmuerzo"] : null,
                    entradaAlmuerzo = marcaciones.ContainsKey("entradaAlmuerzo") ? marcaciones["entradaAlmuerzo"] : null,
                    salida = marcaciones.ContainsKey("salida") ? marcaciones["salida"] : null,
                    message = "Marcaciones obtenidas con éxito"
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { error = true, message = "Error al consultar asistencia: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }
        /// <summary>
        /// POST: /Home/RegistrarMarcacion
        /// Registra la marcación del colaborador (Entrada, SalidaAlmuerzo, EntradaAlmuerzo, Salida)
        /// </summary>
        [HttpPost]
        public JsonResult RegistrarMarcacion(string tipoMarcacion, string observacion)
        {
            try
            {
                if (string.IsNullOrEmpty(tipoMarcacion))
                {
                    return Json(new { success = false, message = "Tipo de marcación no especificado." });
                }
                int usuarioId = GetCurrentUserId();
                bool result = Asistencia_DataAccess.RegistrarMarcacion(usuarioId, tipoMarcacion, observacion);
                if (result)
                {
                    return Json(new { success = true, message = "Marcación de " + tipoMarcacion + " registrada correctamente." });
                }
                else
                {
                    return Json(new { success = false, message = "No se pudo registrar la marcación." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error en el servidor: " + ex.Message });
            }
        }
        /// <summary>
        /// POST: /Home/SolicitarPermiso
        /// Crea una solicitud de permiso temporal en la tabla de novedades
        /// </summary>
        [HttpPost]
        public JsonResult SolicitarPermiso(string tipoPermiso, string fecha, string horaInicio, int duracionMinutos, string motivo)
        {
            try
            {
                int usuarioId = GetCurrentUserId();

                DateTime fechaInicio = DateTime.Parse(fecha + " " + horaInicio);
                DateTime fechaFin = fechaInicio.AddMinutes(duracionMinutos);
                bool ok = Asistencia_DataAccess.SolicitarPermiso(usuarioId, "PERMISO_HORA", tipoPermiso, fechaInicio, fechaFin, motivo, duracionMinutos);
                if (ok)
                {
                    return Json(new { success = true, message = "Solicitud de permiso enviada para aprobación." });
                }
                return Json(new { success = false, message = "No se pudo procesar la solicitud de permiso." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }
        /// <summary>
        /// POST: /Home/ReportarAusencia
        /// Registra una ausencia laboral justificada por el empleado (visita a cliente, etc.)
        /// </summary>
        [HttpPost]
        public JsonResult ReportarAusencia(string tipoAusencia, string fecha, string horaSalida, string horaEstimadaRetorno, string motivo, string cliente, string evidenciaUrl)
        {
            try
            {
                int usuarioId = GetCurrentUserId();
                DateTime fechaInicio = DateTime.Parse(fecha + " " + horaSalida);
                DateTime fechaFin = DateTime.Parse(fecha + " " + horaEstimadaRetorno);
                bool ok = Asistencia_DataAccess.ReportarAusencia(usuarioId, tipoAusencia, fechaInicio, fechaFin, motivo, cliente, evidenciaUrl);
                if (ok)
                {
                    return Json(new { success = true, message = "Ausencia laboral registrada correctamente." });
                }
                return Json(new { success = false, message = "No se pudo registrar la ausencia." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }
        /// <summary>
        /// POST: /Home/RegistrarInactividad
        /// Registra la inactividad detectada (automática o justificada por el usuario)
        /// </summary>
        [HttpPost]
        public JsonResult RegistrarInactividad(string opcionSeleccionada, int minutosTotal)
        {
            try
            {
                int usuarioId = GetCurrentUserId();
                DateTime fechaFin = Asistencia_DataAccess.ObtenerAhoraEcuador();
                DateTime fechaInicio = fechaFin.AddMinutes(-minutosTotal);
                bool ok = Asistencia_DataAccess.RegistrarInactividad(usuarioId, fechaInicio, fechaFin, minutosTotal, opcionSeleccionada);
                if (ok)
                {
                    return Json(new { success = true, message = "Registro de inactividad completado." });
                }
                return Json(new { success = false, message = "No se pudo registrar la inactividad." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }
    }
}
