using System.Web.Mvc;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using AspxMvc.Models;
using System.Linq;
using System;

namespace AspxMvc.Controllers
{
    public class ComercialController : Controller
    {
        private const string SessionKey = "userId";
        private const int SearchResultLimit = 20;
        private const int PendingMessageLimit = 2;
        private readonly string ConnString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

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

            // 2. Obtener el nombre y los pendientes en un solo viaje a SQL.
            string usuario = Convert.ToString(Session["userName"]);
            int miEspacioPendientes = 0;
            const string sql = @"
                SET NOCOUNT ON;

                SELECT usu_nombre
                FROM Usuario
                WHERE usu_secuencial = @UsuarioId;

                IF OBJECT_ID('dbo.MiEspacio_Contenido', 'U') IS NULL
                   OR OBJECT_ID('dbo.MiEspacio_Progreso', 'U') IS NULL
                BEGIN
                    SELECT CAST(0 AS INT);
                    RETURN;
                END;

                SELECT COUNT(1)
                FROM MiEspacio_Contenido C
                LEFT JOIN Usuario U ON U.usu_secuencial = @UsuarioId
                LEFT JOIN Administrativo_FichaPersonal F ON F.UsuarioId = U.usu_secuencial
                LEFT JOIN MiEspacio_Progreso P
                    ON P.ContenidoId = C.IdContenido
                   AND P.UsuarioId = @UsuarioId
                WHERE C.Activo = 1
                  AND (C.FechaPublicacion IS NULL OR C.FechaPublicacion <= GETDATE())
                  AND ISNULL(C.TipoSeguimiento, 'NINGUNO') <> 'NINGUNO'
                  AND ISNULL(P.Estado, 'PENDIENTE') <> 'COMPLETADO'
                  AND
                  (
                      C.UsuarioId = @UsuarioId
                      OR
                      (
                          C.UsuarioId IS NULL
                          AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = U.tipoUsuario)
                          AND
                          (
                              NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                              OR LTRIM(RTRIM(C.Area)) = LTRIM(RTRIM(ISNULL(F.Area, '')))
                          )
                      )
                  );";

            try
            {
                using (var conexion = new SqlConnection(ConnString))
                using (var comando = new SqlCommand(sql, conexion))
                {
                    comando.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = currentUserId;
                    conexion.Open();

                    using (var reader = comando.ExecuteReader())
                    {
                        if (reader.Read() && !reader.IsDBNull(0))
                            usuario = reader.GetString(0);

                        if (reader.NextResult() && reader.Read() && !reader.IsDBNull(0))
                            miEspacioPendientes = reader.GetInt32(0);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("No fue posible cargar los datos iniciales de Comercial: " + ex);
            }

            if (string.IsNullOrWhiteSpace(usuario))
                usuario = "Usuario";

            ViewBag.CurrentUserId = currentUserId;
            ViewBag.Usuario = usuario;
            ViewBag.MiEspacioPendientes = miEspacioPendientes;
            return View("Index");
        }

        public ActionResult Legal()
        {
            Session["modulo"] = "LEGAL";
            return Index();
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
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = currentUserId;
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
            string normalizedTerm = (term ?? string.Empty).Trim();
            if (normalizedTerm.Length == 0)
                return Json(users, JsonRequestBehavior.AllowGet);
            if (normalizedTerm.Length > 80)
                normalizedTerm = normalizedTerm.Substring(0, 80);

            string sql = @"SELECT TOP (@ResultLimit) usu_secuencial, usu_nombre
                           FROM Usuario
                           WHERE usu_nombre LIKE @SearchTerm
                           ORDER BY usu_nombre";

            using (var conn = new SqlConnection(ConnString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@ResultLimit", SqlDbType.Int).Value = SearchResultLimit;
                cmd.Parameters.Add("@SearchTerm", SqlDbType.VarChar, 82).Value = "%" + normalizedTerm + "%";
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

        // POST: /Home/GetPendingMessages
        public JsonResult GetPendingMessages(int limit)
        {
            var response = new MensajesResponse { Messages = new List<MensajeData>(), TotalCount = 0 };
            int currentUserId = 0;

            if (Session[SessionKey] == null || !int.TryParse(Session[SessionKey].ToString(), out currentUserId))
            {
                return Json(response);
            }

            const string sql = @"
                SELECT TOP (@Limit)
                       M.MensajeID, M.RemitenteID, U.usu_nombre AS SenderName,
                       M.Mensaje, M.FechaEnvio, M.Leido,
                       COUNT(*) OVER() AS TotalRows
                FROM Mensajes M
                INNER JOIN Usuario U ON U.usu_secuencial = M.RemitenteID
                WHERE M.DestinatarioID = @UserId AND M.Leido = 0
                ORDER BY M.MensajeID DESC";

            using (var conn = new SqlConnection(ConnString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@Limit", SqlDbType.Int).Value = PendingMessageLimit;
                cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = currentUserId;
                conn.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        response.TotalCount = reader.GetInt32(6);
                        response.Messages.Add(new MensajeData
                        {
                            MessageId = reader.GetInt32(0),
                            SenderId = reader.GetInt32(1),
                            SenderName = reader.IsDBNull(2) ? null : reader.GetString(2),
                            Message = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                            Date = reader.GetDateTime(4).ToString("dd/MM/yyyy HH:mm"),
                            IsRead = reader.GetBoolean(5)
                        });
                    }
                }
            }

            return Json(response);
        }

        // POST: /Home/SaveMessage
        // Recibe los datos del modelo EnvioMensajeModel automáticamente
        [HttpPost]
        public JsonResult SaveMessage(EnvioMensajeModel model)
        {
            if (model.SenderId <= 0) return Json("Error: Remitente inválido.");

            var ids = model.RecipientIds.Split(',')
                                        .Select(idStr => int.TryParse(idStr.Trim(), out int id) ? (int?)id : null)
                                        .Where(id => id.HasValue)
                                        .Select(id => id.Value)
                                        .ToList();

            if (!ids.Any()) return Json("Error: No se encontraron destinatarios válidos.");

            string sql = "INSERT INTO Mensajes (RemitenteID, DestinatarioID, Mensaje, FechaEnvio, Leido) " +
                         "VALUES (@remitente, @destinatario, @mensaje, GETDATE(), 0)";

            try
            {
                using (var conn = new SqlConnection(ConnString))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@remitente", SqlDbType.Int).Value = model.SenderId;
                    var destinatario = cmd.Parameters.Add("@destinatario", SqlDbType.Int);
                    cmd.Parameters.Add("@mensaje", SqlDbType.NVarChar, -1).Value = model.MessageText;
                    conn.Open();

                    foreach (int recipientId in ids)
                    {
                        destinatario.Value = recipientId;
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json($"Mensaje enviado con éxito a {ids.Count} destinatario(s).");
            }
            catch (Exception ex)
            {
                return Json("Error al guardar el mensaje: " + ex.Message);
            }
        }
    }
}
