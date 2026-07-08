using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using AspxMvc.Models;
using System.Configuration;
using System.Data.SqlClient;

namespace AspxMvc.Controllers
{
    public class MensajesController : Controller
    {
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
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            sql.EjecutarComando("update mensajes set leido = 'true' where mensajeID = "+ messageId ,null);
           return null ;
        }
        [HttpPost]
        public JsonResult GetInboxMessages(string folder, int page = 1)
        {
            int currentUserId = Convert.ToInt32(Session[SessionKey]);
            if (currentUserId == 0) return Json(new { data = new List<MensajeData>(), totalPages = 0 });

            int pageSize = 10; // Mensajes por página
            int offset = (page - 1) * pageSize;

            string filter = folder == "enviados" ? "M.RemitenteID = @UserId" : "M.DestinatarioID = @UserId";
            string partnerJoin = folder == "enviados" ? "M.DestinatarioID" : "M.RemitenteID";

            string sql = $@"
        SELECT M.MensajeID, M.RemitenteID, M.DestinatarioID, M.Mensaje, M.FechaEnvio, M.Leido, 
               U.usu_nombre AS PartnerName,
               COUNT(*) OVER() AS TotalRows
        FROM Mensajes M
        INNER JOIN Usuario U ON {partnerJoin} = U.usu_secuencial
        WHERE {filter}
        ORDER BY M.FechaEnvio DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            var messages = new List<MensajeData>();
            int totalRows = 0;

            using (var conn = new SqlConnection(ConnString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@UserId", currentUserId);
                cmd.Parameters.AddWithValue("@Offset", offset);
                cmd.Parameters.AddWithValue("@PageSize", pageSize);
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
                totalPages = (int)Math.Ceiling((double)totalRows / pageSize),
                currentPage = page
            });
        }

        [HttpPost]
        public JsonResult GetMessageThread(int messageId)
        {
            if (Session[SessionKey] == null) return Json(new { success = false });
            int currentUserId = Convert.ToInt32(Session[SessionKey]);

            var thread = new List<ThreadMessageViewModel>();

            try
            {
                using (var conn = new SqlConnection(ConnString))
                {
                    conn.Open();

                    // 1. Marcar como leído el mensaje que se está abriendo (si soy el destinatario)
                    string sqlUpdate = "UPDATE Mensajes SET Leido = 1 WHERE MensajeID = @MsgId AND DestinatarioID = @UserId";
                    using (var cmdUpd = new SqlCommand(sqlUpdate, conn))
                    {
                        cmdUpd.Parameters.AddWithValue("@MsgId", messageId);
                        cmdUpd.Parameters.AddWithValue("@UserId", currentUserId);
                        cmdUpd.ExecuteNonQuery();
                    }

                    // 2. Obtener el Hilo. 
                    // Buscamos el ParentID del mensaje actual para traer TODA la conversación relacionada.
                    string sqlThread = @"
                        DECLARE @RootID INT;
                        SELECT @RootID = ISNULL(MensajePadreID, MensajeID) FROM Mensajes WHERE MensajeID = @MsgId;

                        SELECT m.MensajeID, m.RemitenteID, m.DestinatarioID, u.usu_nombre as SenderName, 
                               m.Mensaje, m.FechaEnvio, m.MensajePadreID
                        FROM Mensajes m
                        JOIN Usuario u ON m.RemitenteID = u.usu_secuencial
                        WHERE m.MensajeID = @RootID OR m.MensajePadreID = @RootID
                        ORDER BY m.FechaEnvio ASC";

                    using (var cmd = new SqlCommand(sqlThread, conn))
                    {
                        cmd.Parameters.AddWithValue("@MsgId", messageId);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                int senderId = (int)r["RemitenteID"];
                                int destId = (int)r["DestinatarioID"];

                                // El 'Partner' es la persona con la que hablo (no yo)
                                int partnerId = (senderId == currentUserId) ? destId : senderId;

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

                // Obtener el nombre del Partner para el encabezado del modal (del último mensaje)
                var lastMsg = thread.LastOrDefault();
                string pName = "Usuario";
                if (lastMsg != null)
                {
                    pName = GetUserName(lastMsg.PartnerId);
                }

                // Inyectamos el nombre del partner en todos los objetos para que JS sepa a quién responder
                thread.ForEach(x => { x.PartnerName = pName; });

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

            // IMPORTANTE: Si estamos respondiendo a un hilo, el ParentID debe ser el "Abuelo" (el primero de todos)
            // para mantener a todos en la misma conversación.
            int? actualParentId = GetRootParentId(parentMessageId);

            string sql = @"INSERT INTO Mensajes (RemitenteID, DestinatarioID, Mensaje, FechaEnvio, Leido, MensajePadreID)
                           VALUES (@SenderId, @RecipientId, @Msg, GETDATE(), 0, @ParentId)";

            try
            {
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@SenderId", currentUserId);
                    cmd.Parameters.AddWithValue("@RecipientId", recipientId);
                    cmd.Parameters.AddWithValue("@Msg", messageText);
                    cmd.Parameters.AddWithValue("@ParentId", (object)actualParentId ?? DBNull.Value);
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
                return Json(new { success = true });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        // --- Helpers ---
        private string GetUserName(int id)
        {
            using (var conn = new SqlConnection(ConnString))
            {
                var cmd = new SqlCommand("SELECT usu_nombre FROM Usuario WHERE usu_secuencial = @id", conn);
                cmd.Parameters.AddWithValue("@id", id);
                conn.Open();
                return cmd.ExecuteScalar()?.ToString() ?? "Desconocido";
            }
        }

        private int? GetRootParentId(int? id)
        {
            if (!id.HasValue) return null;
            using (var conn = new SqlConnection(ConnString))
            {
                var cmd = new SqlCommand("SELECT ISNULL(MensajePadreID, MensajeID) FROM Mensajes WHERE MensajeID = @id", conn);
                cmd.Parameters.AddWithValue("@id", id.Value);
                conn.Open();
                return (int?)cmd.ExecuteScalar();
            }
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
            string sql = @"
                SELECT usu_secuencial, usu_nombre 
                FROM Usuario 
                WHERE usu_nombre LIKE @SearchTerm AND usu_secuencial <> @CurrentUserId
                ORDER BY usu_nombre";

            try
            {
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@SearchTerm", "%" + term + "%");
                    cmd.Parameters.AddWithValue("@CurrentUserId", currentUserId);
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
                {
                    conn.Open();
                    foreach (var idStr in idList)
                    {
                        if (int.TryParse(idStr, out int recipientId))
                        {
                            string sql = @"INSERT INTO Mensajes (RemitenteID, DestinatarioID, Mensaje, FechaEnvio, Leido, MensajePadreID)
                                   VALUES (@SenderId, @RecipientId, @MessageText, GETDATE(), 0, NULL)";

                            using (var cmd = new SqlCommand(sql, conn))
                            {
                                cmd.Parameters.AddWithValue("@SenderId", currentUserId);
                                cmd.Parameters.AddWithValue("@RecipientId", recipientId);
                                cmd.Parameters.AddWithValue("@MessageText", model.MessageText);
                                cmd.ExecuteNonQuery();
                            }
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