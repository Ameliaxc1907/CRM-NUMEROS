using System.Web.Mvc;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using AspxMvc.Models;
using System.Linq;
using System;
using AspxMvc.Datos;
using AspxMvc.Clases;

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
            string usuario;
            using (var conexion = new SqlConnection(ConnString))
            using (var comando = new SqlCommand("SELECT usu_nombre FROM Usuario WHERE usu_secuencial = @UsuarioId", conexion))
            {
                comando.Parameters.Add("@UsuarioId", System.Data.SqlDbType.Int).Value = currentUserId;
                conexion.Open();
                usuario = Convert.ToString(comando.ExecuteScalar());
            }

            if (string.IsNullOrWhiteSpace(usuario))
                usuario = Convert.ToString(Session["userName"]);

            if (string.IsNullOrWhiteSpace(usuario))
                usuario = "Usuario";

            ViewBag.CurrentUserId = currentUserId;
            ViewBag.Usuario = usuario;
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

            using (var db = new DB_9AE444_facturacionAvEntities())
            {
                decimal ingresosMes = db.GTINGRESOS
                    .Where(a => a.estado == true && a.fechaEmision >= inicioMes && a.fechaEmision < inicioProximoMes)
                    .Select(a => a.@base ?? 0m)
                    .DefaultIfEmpty(0m)
                    .Sum();

                decimal ingresosMesAnterior = db.GTINGRESOS
                    .Where(a => a.estado == true && a.fechaEmision >= inicioMesAnterior && a.fechaEmision < inicioMes)
                    .Select(a => a.@base ?? 0m)
                    .DefaultIfEmpty(0m)
                    .Sum();

                decimal gastosMes = db.GTCOMPRAS
                    .Where(a => a.estado == true && a.fechaEmision >= inicioMes && a.fechaEmision < inicioProximoMes)
                    .Select(a => a.@base ?? 0m)
                    .DefaultIfEmpty(0m)
                    .Sum();

                decimal gastosMesAnterior = db.GTCOMPRAS
                    .Where(a => a.estado == true && a.fechaEmision >= inicioMesAnterior && a.fechaEmision < inicioMes)
                    .Select(a => a.@base ?? 0m)
                    .DefaultIfEmpty(0m)
                    .Sum();

                int clientesActivos = db.CLIENTES.Count(a => a.estado == "A");
                int clientesMesAnterior = db.CLIENTES.Count(a => a.estado == "A" && a.fechaIngreso < inicioMes);

                var serviciosActivos = db.GTCLIENTESSERVICIOS
                    .Where(a => a.estado != "ELIMINADO" && a.estadoEliminado != "SI")
                    .Select(a => new { a.sec, Total = a.total ?? 0m, a.estadoAprobado, a.asignacionUsuario, a.fechaAnalisis, a.vendido })
                    .ToList();

                var pagosActivos = db.GTPAGOS
                    .Where(a => a.estado == "true" && a.idClienteServicio != null)
                    .GroupBy(a => a.idClienteServicio.Value)
                    .ToDictionary(a => a.Key, a => a.Sum(x => x.valor ?? 0m));

                decimal cuentasPorCobrar = serviciosActivos.Sum(servicio =>
                {
                    decimal pagado = pagosActivos.ContainsKey(servicio.sec) ? pagosActivos[servicio.sec] : 0m;
                    decimal saldo = servicio.Total - pagado;
                    return saldo > 0 ? saldo : 0m;
                });

                int tareasPendientes = db.Tarea.Count(a => a.usu_asignado == currentUserId && a.tar_estado != "Finalizado" && a.tar_estado != "Completada");
                int tareasHoy = db.Tarea.Count(a => a.usu_asignado == currentUserId && a.tar_inicio >= inicioMes && a.tar_estado != "Finalizado" && a.tar_estado != "Completada");
                int cotizacionesPendientes = serviciosActivos.Count(a => (a.estadoAprobado ?? "") != "APROBADO");
                int analisisPendientes = serviciosActivos.Count(a => a.estadoAprobado == "APROBADO" && a.fechaAnalisis == null);
                int serviciosAsignados = serviciosActivos.Count(a => a.asignacionUsuario == currentUserId);
                int cobranzasPendientes = serviciosActivos.Count(a =>
                {
                    decimal pagado = pagosActivos.ContainsKey(a.sec) ? pagosActivos[a.sec] : 0m;
                    return (a.Total - pagado) > 0;
                });
                int usuariosActivos = db.Usuario.Count(a => a.usu_estado == "A");
                int cobradoresActivos = db.Usuario.Count(a => a.usu_estado == "A" && a.cobranza == true);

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
                ViewBag.ContableEstado = db.GTINGRESOS.Count(a => a.estado == true && a.fechaEmision >= inicioMes && a.fechaEmision < inicioProximoMes).ToString("N0") + " ingresos emitidos";
                ViewBag.AdministrativoEstado = tareasPendientes.ToString("N0") + " tareas activas";
                ViewBag.LegalEstado = cotizacionesPendientes.ToString("N0") + " gestiones por aprobar";
                ViewBag.CobranzaEstado = cobranzasPendientes.ToString("N0") + " cuentas con saldo";
                ViewBag.EmpresaEstado = usuariosActivos.ToString("N0") + " usuarios activos / " + cobradoresActivos.ToString("N0") + " cobranza";
                ViewBag.FechaDashboard = hoy.ToString("dd 'de' MMMM 'de' yyyy", new System.Globalization.CultureInfo("es-ES"));
            }
            return View();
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

            string sql = "SELECT COUNT(*) FROM Mensajes WHERE DestinatarioID = @UserId AND Leido = 0";

            try
            {
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@UserId", currentUserId);
                    conn.Open();
                    int count = (int)cmd.ExecuteScalar();
                    return Json(count); // Retorna el conteo como un JSON simple
                }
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
            string sql = "SELECT usu_secuencial, usu_nombre FROM Usuario WHERE usu_nombre LIKE @searchTerm";

            using (var conn = new SqlConnection(ConnString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@searchTerm", "%" + term + "%");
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

            if (Session[SessionKey] == null) return Json(response);
            int currentUserId = Convert.ToInt32(Session[SessionKey]);

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                // Obtenemos el conteo total de no leídos
                response.TotalCount = db.Mensajes.Count(m => m.DestinatarioID == currentUserId && m.Leido == false);

                // Obtenemos los últimos mensajes incluyendo el nombre del remitente
                // Optimizamos la consulta para evitar el Single() dentro del loop (N+1 problem)
                var query = (from m in db.Mensajes
                             join u in db.Usuario on m.RemitenteID equals u.usu_secuencial
                             where m.DestinatarioID == currentUserId && m.Leido == false
                             orderby m.MensajeID descending
                             select new
                             {
                                 m.MensajeID,
                                 m.RemitenteID,
                                 u.usu_nombre,
                                 m.Mensaje,
                                 m.FechaEnvio
                             }).Take(limit).ToList();

                foreach (var item in query)
                {
                    response.Messages.Add(new MensajeData
                    {
                        MessageId = item.MensajeID,
                        SenderId = item.RemitenteID,
                        SenderName = item.usu_nombre,
                        Message = item.Mensaje,
                        Date = item.FechaEnvio.ToString("dd/MM/yyyy HH:mm")
                    });
                }
            }
            return Json(response);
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
                                 .Select(id => int.Parse(id.Trim()))
                                 .Distinct()
                                 .ToList();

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
                            string sql = @"
                                INSERT INTO Mensajes (RemitenteID, DestinatarioID, Mensaje, FechaEnvio, Leido, MensajePadreID)
                                VALUES (@SenderId, @RecipientId, @Msg, GETDATE(), 0, @ParentId)";

                            foreach (int rId in ids)
                            {
                                using (var cmd = new SqlCommand(sql, conn, trans))
                                {
                                    cmd.Parameters.AddWithValue("@SenderId", currentUserId);
                                    cmd.Parameters.AddWithValue("@RecipientId", rId);
                                    cmd.Parameters.AddWithValue("@Msg", messageText);
                                    cmd.Parameters.AddWithValue("@ParentId", (object)parentMessageId ?? DBNull.Value);
                                    cmd.ExecuteNonQuery();
                                }
                            }
                            trans.Commit();
                            return Json("Mensaje enviado correctamente a " + ids.Count + " destinatario(s).");
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            throw ex;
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

            // 2. Lógica de conteo (usando Entity Framework o similar).
            // Asumimos que "TuTablaDeAlertas" mapea tu estructura de datos.
            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities()) // Reemplaza por tu DbContext
                {

                    //int pendingAlertsCount = db.GTFLUJOESTADO
                    //                           .Count(a => a.idReceptor == currentUserId && a.estado == "PENDIENTE");
                    var fe = db.GTFLUJOESTADO.Count(a => a.idEmisor == currentUserId && a.EmisorLeido == false && a.mensajeReceptor != null);

                    int pendingAlertRespuesta = db.GTFLUJOESTADO
                                               .Count(a => a.idReceptor == currentUserId && a.respuestaLeido == false);//&& a.estado == "PROCESADO"

                    //pendingAlertsCount
                    return Json(fe + pendingAlertRespuesta);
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
