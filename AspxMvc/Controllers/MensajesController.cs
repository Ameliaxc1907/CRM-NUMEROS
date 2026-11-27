using System;
using System.Collections.Generic;
using System.Web.Mvc;
using AspxMvc.Models;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace AspxMvc.Controllers
{
    public class MensajesController : Controller
    {
        private const int InboxPageSize = 10;
        private const int SearchResultLimit = 20;
        private readonly string ConnString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        private const string SessionKey = "userId";

        public ActionResult Index(string tab = null, int? solicitudId = null)
        {
            if (Session[SessionKey] == null)
                return RedirectToAction("IngresoSistema", "PaginasUsuarios");

            int currentUserId;
            int.TryParse(Convert.ToString(Session[SessionKey]), out currentUserId);
            ViewBag.CurrentUserId = Session[SessionKey].ToString();
            ViewBag.ActiveTab = string.Equals(tab, "autorizaciones", StringComparison.OrdinalIgnoreCase)
                ? "autorizaciones"
                : (string.Equals(tab, "enviados", StringComparison.OrdinalIgnoreCase) ? "enviados" : "recibidos");
            ViewBag.InitialSolicitudId = solicitudId;
            ViewBag.PuedeAutorizarTarifa = currentUserId > 0
                && (AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.UsuarioPuedeResolver(currentUserId)
                    || AspxMvc.GestionTributaria.VentaSinAnticipoAutorizacionService.UsuarioPuedeResolver(currentUserId));
            return View();
        }
        [HttpPost]
        public ActionResult MarkAsRead(int messageId)
        {
            const string sql = "UPDATE Mensajes SET Leido = 1 WHERE MensajeID = @MessageId";

            try
            {
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@MessageId", SqlDbType.Int).Value = messageId;
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("SQL Error en MarkAsRead: " + ex.Message);
                return Json(new { success = false });
            }
        }
        [HttpPost]
        public JsonResult GetInboxMessages(string folder, int page = 1)
        {
            int currentUserId;
            if (Session[SessionKey] == null || !int.TryParse(Session[SessionKey].ToString(), out currentUserId) || currentUserId <= 0)
                return Json(new { data = new List<MensajeData>(), totalPages = 0 });

            page = Math.Max(page, 1);
            int offset = (page - 1) * InboxPageSize;

            string filter = folder == "enviados" ? "M.RemitenteID = @UserId" : "M.DestinatarioID = @UserId";
            string partnerJoin = folder == "enviados" ? "M.DestinatarioID" : "M.RemitenteID";

            string sql = $@"
        SELECT M.MensajeID, M.RemitenteID, M.DestinatarioID, M.Mensaje, M.FechaEnvio, M.Leido, 
               U.usu_nombre AS PartnerName,
               COUNT(*) OVER() AS TotalRows,
               M.origen, M.estado, M.MensajePadreID, M.idServicio
        FROM Mensajes M
        INNER JOIN Usuario U ON {partnerJoin} = U.usu_secuencial
        WHERE {filter}
        ORDER BY M.FechaEnvio DESC, M.MensajeID DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            var messages = new List<MensajeData>();
            int totalRows = 0;

            using (var conn = new SqlConnection(ConnString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = currentUserId;
                cmd.Parameters.Add("@Offset", SqlDbType.Int).Value = offset;
                cmd.Parameters.Add("@PageSize", SqlDbType.Int).Value = InboxPageSize;
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        totalRows = (int)r["TotalRows"];
                        string origen = r.IsDBNull(8) ? string.Empty : r.GetString(8).Trim();
                        string estadoSol = r.IsDBNull(9) ? string.Empty : r.GetString(9).Trim();
                        int? padreId = r.IsDBNull(10) ? (int?)null : r.GetInt32(10);
                        string tipoElem = (string.Equals(origen, AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.OrigenMensajeSolicitud, StringComparison.OrdinalIgnoreCase)
                                || string.Equals(origen, AspxMvc.GestionTributaria.VentaSinAnticipoAutorizacionService.OrigenMensajeSolicitud, StringComparison.OrdinalIgnoreCase))
                            ? "SOLICITUD_AUTORIZACION"
                            : ((string.Equals(origen, AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.OrigenMensajeNotificacion, StringComparison.OrdinalIgnoreCase)
                                    || string.Equals(origen, AspxMvc.GestionTributaria.VentaSinAnticipoAutorizacionService.OrigenMensajeNotificacion, StringComparison.OrdinalIgnoreCase))
                                ? "NOTIFICACION"
                                : "MENSAJE");

                        messages.Add(new MensajeData
                        {
                            MessageId = r.GetInt32(0),
                            SenderId = r.GetInt32(1),
                            PartnerId = r.GetInt32(2),
                            SenderName = r.GetString(6),
                            PartnerName = r.GetString(6),
                            Message = r.GetString(3),
                            Date = r.GetDateTime(4).ToString("dd/MM/yyyy HH:mm"),
                            IsRead = r.GetBoolean(5),
                            TipoElemento = tipoElem,
                            EstadoSolicitud = estadoSol,
                            SolicitudAutorizacionId = string.Equals(tipoElem, "SOLICITUD_AUTORIZACION", StringComparison.Ordinal) ? padreId : null,
                            VentaBorradorId = NotificacionesAutomaticasService.EsAvisoBorradorParaVendedor(origen, estadoSol)
                                && !r.IsDBNull(11) ? (int?)r.GetInt32(11) : null,
                            VentaResolucionSriId = origen == AspxMvc.GestionTributaria.ComunicacionResolucionSriService.OrigenAviso
                                && !r.IsDBNull(11) ? (int?)r.GetInt32(11) : null
                        });
                    }
                }
            }

            return Json(new
            {
                data = messages,
                totalPages = (int)Math.Ceiling((double)totalRows / InboxPageSize),
                currentPage = page
            });
        }

        [HttpPost]
        public JsonResult GetMessageThread(int messageId)
        {
            if (Session[SessionKey] == null) return Json(new { success = false });
            int currentUserId = Convert.ToInt32(Session[SessionKey]);

            var thread = new List<ThreadMessageViewModel>();
            string partnerName = "Usuario";

            try
            {
                using (var conn = new SqlConnection(ConnString))
                {
                    conn.Open();

                    // Marcar como leído y obtener el hilo en un solo viaje a SQL.
                    // Buscamos el ParentID del mensaje actual para traer TODA la conversación relacionada.
                    string sqlThread = @"
                        SET NOCOUNT ON;

                        UPDATE Mensajes
                        SET Leido = 1
                        WHERE MensajeID = @MsgId AND DestinatarioID = @UserId;

                        DECLARE @RootID INT;
                        SELECT @RootID = ISNULL(MensajePadreID, MensajeID) FROM Mensajes WHERE MensajeID = @MsgId;

                        SELECT m.MensajeID, m.RemitenteID, m.DestinatarioID, u.usu_nombre as SenderName,
                               m.Mensaje, m.FechaEnvio, m.MensajePadreID,
                               p.usu_nombre AS PartnerName
                        FROM Mensajes m
                        JOIN Usuario u ON m.RemitenteID = u.usu_secuencial
                        LEFT JOIN Usuario p ON p.usu_secuencial = CASE
                            WHEN m.RemitenteID = @UserId THEN m.DestinatarioID
                            ELSE m.RemitenteID
                        END
                        WHERE m.MensajeID = @RootID OR m.MensajePadreID = @RootID
                        ORDER BY m.FechaEnvio ASC";

                    using (var cmd = new SqlCommand(sqlThread, conn))
                    {
                        cmd.Parameters.Add("@MsgId", SqlDbType.Int).Value = messageId;
                        cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = currentUserId;
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                int senderId = (int)r["RemitenteID"];
                                int destId = (int)r["DestinatarioID"];

                                // El 'Partner' es la persona con la que hablo (no yo)
                                int partnerId = (senderId == currentUserId) ? destId : senderId;
                                partnerName = r.IsDBNull(7) ? "Desconocido" : r.GetString(7);

                                thread.Add(new ThreadMessageViewModel
                                {
                                    MessageId = (int)r["MensajeID"],
                                    SenderId = senderId,
                                    SenderName = r["SenderName"].ToString(),
                                    Message = r["Mensaje"].ToString(),
                                    Date = Convert.ToDateTime(r["FechaEnvio"]).ToString("dd/MM/yyyy HH:mm"),
                                    PartnerId = partnerId
                                });
                            }
                        }
                    }
                }

                // Inyectamos el nombre del partner en todos los objetos para que JS sepa a quién responder
                thread.ForEach(x => { x.PartnerName = partnerName; });

                return Json(new { success = true, thread = thread });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult SendMessage(int? parentMessageId, int recipientId, string messageText)
        {
            if (Session[SessionKey] == null) return Json(new { success = false, message = "Sesión expirada" });
            int currentUserId = Convert.ToInt32(Session[SessionKey]);

            string sql = @"
                DECLARE @RootParentId INT = NULL;
                IF @RequestedParentId IS NOT NULL
                BEGIN
                    SELECT @RootParentId = ISNULL(MensajePadreID, MensajeID)
                    FROM Mensajes
                    WHERE MensajeID = @RequestedParentId;
                END;

                INSERT INTO Mensajes (RemitenteID, DestinatarioID, Mensaje, FechaEnvio, Leido, MensajePadreID)
                VALUES (@SenderId, @RecipientId, @Msg, GETDATE(), 0, @RootParentId)";

            try
            {
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@SenderId", SqlDbType.Int).Value = currentUserId;
                    cmd.Parameters.Add("@RecipientId", SqlDbType.Int).Value = recipientId;
                    cmd.Parameters.Add("@Msg", SqlDbType.NVarChar, -1).Value = messageText;
                    cmd.Parameters.Add("@RequestedParentId", SqlDbType.Int).Value = (object)parentMessageId ?? DBNull.Value;
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
                return Json(new { success = true });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        // GET: /Mensajes/SearchUsers
        public JsonResult SearchUsers(string term)
        {
            int currentUserId = 0;
            if (Session["userId"] == null || !int.TryParse(Session["userId"].ToString(), out currentUserId))
            {
                return Json(new List<UsuarioBusqueda>(), JsonRequestBehavior.AllowGet);
            }

            var users = new List<UsuarioBusqueda>();
            string normalizedTerm = (term ?? string.Empty).Trim();
            if (normalizedTerm.Length == 0)
                return Json(users, JsonRequestBehavior.AllowGet);
            if (normalizedTerm.Length > 80)
                normalizedTerm = normalizedTerm.Substring(0, 80);

            string sql = @"
                SELECT TOP (@ResultLimit) usu_secuencial, usu_nombre
                FROM Usuario 
                WHERE usu_nombre LIKE @SearchTerm AND usu_secuencial <> @CurrentUserId
                ORDER BY usu_nombre";

            try
            {
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@ResultLimit", SqlDbType.Int).Value = SearchResultLimit;
                    cmd.Parameters.Add("@SearchTerm", SqlDbType.VarChar, 82).Value = "%" + normalizedTerm + "%";
                    cmd.Parameters.Add("@CurrentUserId", SqlDbType.Int).Value = currentUserId;
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            users.Add(new UsuarioBusqueda
                            {
                                // El label es lo que ve el usuario, el value es el ID que guardaremos
                                label = reader.GetString(1),
                                value = reader.GetInt32(0).ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Manejo de errores de SQL
                System.Diagnostics.Debug.WriteLine("SQL Error en SearchUsers: " + ex.Message);
            }

            return Json(users, JsonRequestBehavior.AllowGet);
        }
        // POST: /Mensajes/NewMessage
        [HttpPost]
        public JsonResult NewMessage(EnvioMensajeModel model)
        {
            // ... validaciones de sesión ...

            // 1. Separar los IDs recibidos ("1,2,3")
            int currentUserId = 0;
            if (Session["userId"] == null || !int.TryParse(Session["userId"].ToString(), out currentUserId))
            {
                return Json(new List<MensajeData>());
            }
            var idList = model.RecipientIds.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

            try
            {
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(@"INSERT INTO Mensajes (RemitenteID, DestinatarioID, Mensaje, FechaEnvio, Leido, MensajePadreID)
                                                  VALUES (@SenderId, @RecipientId, @MessageText, GETDATE(), 0, NULL)", conn))
                {
                    cmd.Parameters.Add("@SenderId", SqlDbType.Int).Value = currentUserId;
                    var recipientParameter = cmd.Parameters.Add("@RecipientId", SqlDbType.Int);
                    cmd.Parameters.Add("@MessageText", SqlDbType.NVarChar, -1).Value = model.MessageText;
                    conn.Open();

                    foreach (var idStr in idList)
                    {
                        if (int.TryParse(idStr, out int recipientId))
                        {
                            recipientParameter.Value = recipientId;
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                return Json(new { success = true, message = "Mensajes enviados." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult GetAuthorizationRequests(string estado = null)
        {
            int currentUserId;
            if (Session[SessionKey] == null || !int.TryParse(Convert.ToString(Session[SessionKey]), out currentUserId) || currentUserId <= 0)
                return Json(new { success = false, message = "Sesión no válida.", data = new object[0], puedeAutorizar = false });

            try
            {
                var listaTarifa = AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.ListarSolicitudesParaUsuario(currentUserId, estado);
                var listaSinAnticipo = AspxMvc.GestionTributaria.VentaSinAnticipoAutorizacionService.ListarSolicitudesParaUsuario(currentUserId, estado);
                var combinada = new List<object>();
                foreach (var item in listaTarifa) combinada.Add(item);
                foreach (var item in listaSinAnticipo) combinada.Add(item);
                combinada.Sort((a, b) =>
                {
                    dynamic da = a;
                    dynamic db = b;
                    string ea = Convert.ToString(da.Estado);
                    string eb = Convert.ToString(db.Estado);
                    int pa = string.Equals(ea, "PENDIENTE", StringComparison.OrdinalIgnoreCase) ? 0 : 1;
                    int pb = string.Equals(eb, "PENDIENTE", StringComparison.OrdinalIgnoreCase) ? 0 : 1;
                    if (pa != pb) return pa.CompareTo(pb);
                    return Convert.ToInt32(db.SolicitudId).CompareTo(Convert.ToInt32(da.SolicitudId));
                });
                bool puedeAutorizar = AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.UsuarioPuedeResolver(currentUserId)
                    || AspxMvc.GestionTributaria.VentaSinAnticipoAutorizacionService.UsuarioPuedeResolver(currentUserId);
                return Json(new { success = true, data = combinada, puedeAutorizar = puedeAutorizar });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message, data = new object[0], puedeAutorizar = false });
            }
        }

        [HttpPost]
        public JsonResult GetAuthorizationDetail(int solicitudId)
        {
            int currentUserId;
            if (Session[SessionKey] == null || !int.TryParse(Convert.ToString(Session[SessionKey]), out currentUserId) || currentUserId <= 0)
                return Json(new { success = false, message = "Sesión no válida." });

            try
            {
                var solicitud = AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.ObtenerSolicitudPorId(solicitudId, currentUserId);
                if (solicitud == null)
                {
                    var solSinAnticipo = AspxMvc.GestionTributaria.VentaSinAnticipoAutorizacionService.ObtenerSolicitudPorId(solicitudId, currentUserId);
                    if (solSinAnticipo == null)
                        return Json(new { success = false, message = "No se encontró la solicitud de autorización indicada." });

                    bool puedeAutorizarSinAnt = AspxMvc.GestionTributaria.VentaSinAnticipoAutorizacionService.UsuarioPuedeResolver(currentUserId);
                    if (!puedeAutorizarSinAnt && solSinAnticipo.UsuarioSolicitanteId != currentUserId)
                        return Json(new { success = false, message = "No tiene permisos para consultar esta solicitud." });

                    using (var conn = new SqlConnection(ConnString))
                    using (var cmd = new SqlCommand(@"UPDATE dbo.Mensajes SET Leido = 1 WHERE DestinatarioID = @UserId AND MensajePadreID = @SolId AND (origen = @OrgNotif OR (origen = @OrgSol AND ISNULL(estado, '') <> 'PENDIENTE'))", conn))
                    {
                        cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = currentUserId;
                        cmd.Parameters.Add("@SolId", SqlDbType.Int).Value = solicitudId;
                        cmd.Parameters.Add("@OrgSol", SqlDbType.VarChar, 50).Value = AspxMvc.GestionTributaria.VentaSinAnticipoAutorizacionService.OrigenMensajeSolicitud;
                        cmd.Parameters.Add("@OrgNotif", SqlDbType.VarChar, 50).Value = AspxMvc.GestionTributaria.VentaSinAnticipoAutorizacionService.OrigenMensajeNotificacion;
                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }

                    return Json(new { success = true, solicitud = solSinAnticipo, puedeAutorizar = puedeAutorizarSinAnt });
                }

                bool puedeAutorizar = AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.UsuarioPuedeResolver(currentUserId);
                if (!puedeAutorizar && solicitud.UsuarioSolicitanteId != currentUserId)
                    return Json(new { success = false, message = "No tiene permisos para consultar esta solicitud." });

                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(@"UPDATE dbo.Mensajes SET Leido = 1 WHERE DestinatarioID = @UserId AND MensajePadreID = @SolId AND (origen = @OrgNotif OR (origen = @OrgSol AND ISNULL(estado, '') <> 'PENDIENTE'))", conn))
                {
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = currentUserId;
                    cmd.Parameters.Add("@SolId", SqlDbType.Int).Value = solicitudId;
                    cmd.Parameters.Add("@OrgSol", SqlDbType.VarChar, 50).Value = AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.OrigenMensajeSolicitud;
                    cmd.Parameters.Add("@OrgNotif", SqlDbType.VarChar, 50).Value = AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.OrigenMensajeNotificacion;
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }

                return Json(new { success = true, solicitud = solicitud, historialRondas = solicitud.HistorialRondas, puedeAutorizar = puedeAutorizar });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult ResolveAuthorization(int solicitudId, bool? aprobar = null, string accion = null, string tarifaAlternativa = null, string motivo = null, string motivoRechazo = null)
        {
            int currentUserId;
            if (Session[SessionKey] == null || !int.TryParse(Convert.ToString(Session[SessionKey]), out currentUserId) || currentUserId <= 0)
                return Json(new { success = false, message = "Sesión no válida." });

            try
            {
                string accionEfectiva = !string.IsNullOrWhiteSpace(accion)
                    ? accion.Trim().ToUpperInvariant()
                    : (aprobar.HasValue
                        ? (aprobar.Value ? AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.AccionAprobar : AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.AccionRechazar)
                        : string.Empty);
                string motivoEfectivo = !string.IsNullOrWhiteSpace(motivo) ? motivo : motivoRechazo;

                var solTarifaCheck = AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.ObtenerSolicitudPorId(solicitudId, currentUserId);
                if (solTarifaCheck == null)
                {
                    var solSinAntCheck = AspxMvc.GestionTributaria.VentaSinAnticipoAutorizacionService.ObtenerSolicitudPorId(solicitudId, currentUserId);
                    if (solSinAntCheck != null)
                    {
                        bool esAprobar = string.Equals(accionEfectiva, AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.AccionAprobar, StringComparison.OrdinalIgnoreCase);
                        bool esRechazar = string.Equals(accionEfectiva, AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.AccionRechazar, StringComparison.OrdinalIgnoreCase);
                        if (!esAprobar && !esRechazar)
                            return Json(new { success = false, message = "Acción no válida para solicitud de venta sin anticipo." });

                        var resSinAnt = AspxMvc.GestionTributaria.VentaSinAnticipoAutorizacionService.ResolverSolicitud(
                            solicitudId, currentUserId, esAprobar, motivoEfectivo);
                        string msgSinAnt = esAprobar
                            ? string.Format("Solicitud #{0} aprobada. La venta #{1} quedó habilitada para registrarse SIN ANTICIPO.", resSinAnt.SolicitudId, resSinAnt.VentaId)
                            : string.Format("Solicitud #{0} rechazada. La venta #{1} debe continuar CON ANTICIPO.", resSinAnt.SolicitudId, resSinAnt.VentaId);
                        return Json(new { success = true, message = msgSinAnt, solicitud = resSinAnt });
                    }
                }

                decimal? tarifaAlternativaVal = null;
                if (!string.IsNullOrWhiteSpace(tarifaAlternativa))
                {
                    decimal parsedTarifa;
                    string normTarifa = tarifaAlternativa.Replace("%", string.Empty).Trim().Replace(",", ".");
                    if (!decimal.TryParse(normTarifa, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out parsedTarifa))
                        return Json(new { success = false, message = "La tarifa alternativa ingresada no tiene un formato numérico válido." });
                    tarifaAlternativaVal = parsedTarifa;
                }

                var res = AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.ResolverSolicitudConAccion(
                    solicitudId, currentUserId, accionEfectiva, tarifaAlternativaVal, motivoEfectivo);

                string msg;
                if (string.Equals(accionEfectiva, AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.AccionAprobar, StringComparison.OrdinalIgnoreCase))
                {
                    msg = string.Format("Solicitud #{0} autorizada correctamente. Nueva tarifa aplicada: {1:0.##}%.",
                        res.SolicitudId, res.TarifaAutorizada ?? res.TarifaSolicitada);
                }
                else if (string.Equals(accionEfectiva, AspxMvc.GestionTributaria.CambioTarifaAutorizacionService.AccionContrapropuesta, StringComparison.OrdinalIgnoreCase))
                {
                    msg = string.Format("Contrapropuesta de tarifa ({1:0.##}%) registrada para la solicitud #{0} y enviada a Comercial.",
                        res.SolicitudId, res.TarifaContrapropuesta ?? 0m);
                }
                else
                {
                    msg = string.Format("Solicitud #{0} rechazada definitivamente. Se mantiene la tarifa original ({1:0.##}%).",
                        res.SolicitudId, res.TarifaOriginal);
                }

                return Json(new
                {
                    success = true,
                    message = msg,
                    solicitud = res
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

    }

    // ViewModels necesarios
    public class MensajeDataViewModel
    {
        public int MessageId { get; set; }
        public string SenderName { get; set; }
        public string Message { get; set; }
        public string Date { get; set; }
        public bool IsRead { get; set; }
    }

    public class ThreadMessageViewModel
    {
        public int MessageId { get; set; }
        public int SenderId { get; set; }
        public string SenderName { get; set; }
        public string Message { get; set; }
        public string Date { get; set; }
        public int PartnerId { get; set; }
        public string PartnerName { get; set; }
    }
}
