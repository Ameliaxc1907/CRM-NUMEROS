using System.Web.Mvc;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using AspxMvc.Models;
using System.Linq;
using System;

namespace AspxMvc.Controllers
{
    public class ComercialController : Controller
    {
        private const string SessionKey = "userId";
        private readonly string ConnString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        // ==========================================================
        // VISTA PRINCIPAL (GET: /Home/Index)
        // ==========================================================
        public ActionResult Index()
        {
            // 1. Manejo de Sesión y Redirección (Middleware en MVC)
            if (Session[SessionKey] == null || string.IsNullOrEmpty(Session[SessionKey].ToString()))
            {
                // Redirige al login si la sesión no existe
                return RedirectToAction("IngresoSistema", "PaginasUsuarios");
            }
            // 2. Pasar el ID de Usuario a la vista a través del ViewBag
            ViewBag.CurrentUserId = Session[SessionKey].ToString();
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            ViewBag.Usuario = sql.EjecutarConsulta("select usu_nombre from usuario where usu_secuencial = "+Session[SessionKey].ToString(),null).Tables [0].Rows[0][0].ToString ();
            return View();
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

        // POST: /Home/GetPendingMessages
        public JsonResult GetPendingMessages(int limit)
        {
            var response = new MensajesResponse { Messages = new List<MensajeData>(), TotalCount = 0 };
            int currentUserId = 0;

            if (Session[SessionKey] == null || !int.TryParse(Session[SessionKey].ToString(), out currentUserId))
            {
                return Json(response);
            }

            // [Lógica de Base de Datos para conteo total y mensajes, similar a tu Code-Behind original]
            // ... (Implementa la lógica SQL aquí, usando currentUserId y limit) ...

            // Ejemplo simplificado de la lógica SQL para esta respuesta:
            //response.TotalCount = 5; // Placeholder
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var mensajes = (from m in db.Mensajes
                                join u in db.Usuario on m.DestinatarioID equals u.usu_secuencial
                                where u.usu_secuencial == currentUserId && m.Leido == false
                                select new { m, u }).OrderByDescending(a => a.m.MensajeID).Take(2);
                var mensajesCuont = (from m in db.Mensajes
                                     where m.DestinatarioID == currentUserId && m.Leido == false
                                     select new { m }).Count();
                foreach (var a in mensajes)
                {

                    response.Messages.Add(new MensajeData { MessageId = a.m.MensajeID, SenderId = a.m.RemitenteID, SenderName = db.Usuario.Single(b => b.usu_secuencial == a.m.RemitenteID).usu_nombre, Message = a.m.Mensaje, Date = a.m.FechaEnvio.ToString("dd/MM/yyyy HH:mm") });
                }
                response.TotalCount = mensajesCuont;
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
                {
                    conn.Open();
                    foreach (int recipientId in ids)
                    {
                        using (var cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@remitente", model.SenderId);
                            cmd.Parameters.AddWithValue("@destinatario", recipientId);
                            cmd.Parameters.AddWithValue("@mensaje", model.MessageText);
                            cmd.ExecuteNonQuery();
                        }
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