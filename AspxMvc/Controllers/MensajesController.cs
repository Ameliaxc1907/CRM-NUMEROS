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

        public ActionResult Index()
        {
            if (Session[SessionKey] == null)
                return RedirectToAction("IngresoSistema", "PaginasUsuarios");

            ViewBag.CurrentUserId = Session[SessionKey].ToString();
            ViewBag.ActiveTab = "recibidos";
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
               COUNT(*) OVER() AS TotalRows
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
                        messages.Add(new MensajeData
                        {
                            MessageId = r.GetInt32(0),
                            SenderName = r.GetString(6),
                            Message = r.GetString(3),
                            Date = r.GetDateTime(4).ToString("dd/MM/yyyy HH:mm"),
                            IsRead = r.GetBoolean(5)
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
