using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class gtToDo : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        private string connStr = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LlenarComboUsuarios(ddlNewUser);
                dtpNewInicio.SelectedDate = DateTime.Now;
                dtpNewFin.SelectedDate = DateTime.Now.AddMinutes(30);
                CargarDashboard();
            }
        }

        private void CargarDashboard()
        {
            var listaTareas = ObtenerTareasDesdeDB();
            RadScheduler1.DataSource = listaTareas;
            RadScheduler1.DataBind();

            rptTodoList.DataSource = listaTareas.Where(x => x.tar_estado != "Eliminado").OrderBy(x => x.tar_estado);
            rptTodoList.DataBind();

            var eventosFc = listaTareas
                .Where(x => x.tar_estado != "Eliminado")
                .Select(x => new
                {
                    id = x.tar_secuencial,
                    title = x.tar_asunto,
                    start = x.tar_inicio.ToString("yyyy-MM-ddTHH:mm:ss"),
                    end = x.tar_fin.ToString("yyyy-MM-ddTHH:mm:ss"),
                    estado = x.tar_estado,
                    responsable = x.usu_asignado_nombre,
                    cliente360Id = x.Cliente360Id
                })
                .ToList();
            hdnCalendarEventsJson.Value = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(eventosFc);
        }

        public List<Tarea> ObtenerTareasDesdeDB()
        {
            int idUserSession = (int)(Session["userId"] ?? 1);
            List<Tarea> lista = new List<Tarea>();
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                bool conCliente360 = false;
                using (var chk = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360InteraccionTarea', N'U') IS NOT NULL THEN 1 ELSE 0 END", conn))
                    conCliente360 = Convert.ToInt32(chk.ExecuteScalar()) == 1;

                // IMPORTANTE: Incluimos tar_usuario_asignado para el binding de combos
                string sql = @"SELECT tar_secuencial, tar_asunto, tar_inicio, tar_fin, tar_estado, usu_asignado,
                               (SELECT usu_nombre FROM Usuario WHERE usu_secuencial = t.usu_asignado) as usu_asignado_nombre"
                    + (conCliente360 ? @",
                               ISNULL(c360.ClienteId, 0) AS Cliente360Id, ISNULL(c360.AtencionId, 0) AS Atencion360Id
                               FROM Tarea t
                               OUTER APPLY (SELECT TOP 1 IT.ClienteId, IT.AtencionId FROM dbo.Xperticia360InteraccionTarea IT WHERE IT.TareaId = t.tar_secuencial ORDER BY IT.Id ASC) c360"
                                     : @",
                               0 AS Cliente360Id, 0 AS Atencion360Id
                               FROM Tarea t")
                    + @" WHERE tar_estado != 'Eliminado' and t.usu_asignado = @uid";

                SqlCommand cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@uid", idUserSession);
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        lista.Add(new Tarea
                        {
                            tar_secuencial = Convert.ToInt32(dr["tar_secuencial"]),
                            tar_asunto = dr["tar_asunto"].ToString(),
                            tar_inicio = Convert.ToDateTime(dr["tar_inicio"]),
                            tar_fin = Convert.ToDateTime(dr["tar_fin"]),
                            tar_estado = dr["tar_estado"].ToString(),
                            usu_asignado_id = dr["usu_asignado"] == DBNull.Value ? 0 : Convert.ToInt32(dr["usu_asignado"]),
                            usu_asignado_nombre = dr["usu_asignado_nombre"].ToString(),
                            Cliente360Id = Convert.ToInt32(dr["Cliente360Id"]),
                            Atencion360Id = Convert.ToInt32(dr["Atencion360Id"])
                        });
                    }
                }
            }
            return lista;
        }

        protected void RadScheduler1_FormCreated(object sender, SchedulerFormCreatedEventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                if (e.Container.Mode == SchedulerFormMode.AdvancedInsert || e.Container.Mode == SchedulerFormMode.AdvancedEdit)
                {
                    RadComboBox ddlUsu = (RadComboBox)e.Container.FindControl("ddlUsuarios");
                    if (ddlUsu != null) LlenarComboUsuarios(ddlUsu);

                    if (e.Container.Mode == SchedulerFormMode.AdvancedEdit)
                    {
                        // CORRECCIÓN: Usar la clase Tarea, no DataRowView
                        var tarea = e.Container.Appointment.DataItem as Tarea;
                        int id = Convert.ToInt32(e.Appointment.ID);
                        if (id != null)
                        {
                            try
                            {
                                if (ddlUsu != null) ddlUsu.SelectedValue = db.Tarea .Single (a=> a.tar_secuencial == id).usu_asignado.ToString();
                                RadComboBox ddlEst = (RadComboBox)e.Container.FindControl("ddlEstado");
                                if (ddlEst != null) ddlEst.SelectedValue = db.Tarea.Single(a => a.tar_secuencial == id).tar_estado;
                            }
                            catch 
                            {

                            }
                           
                        }
                    }
                }
            }
        }

        protected void RadScheduler1_AppointmentCommand(object sender, AppointmentCommandEventArgs e)
        {
            if (e.CommandName == "Insert" || e.CommandName == "Update")
            {
                RadDateTimePicker dtpIni = (RadDateTimePicker)e.Container.FindControl("dtpInicio");
                RadDateTimePicker dtpFin = (RadDateTimePicker)e.Container.FindControl("dtpFin");
                RadTextBox txtAsu = (RadTextBox)e.Container.FindControl("txtAsunto");
                RadComboBox ddlUsu = (RadComboBox)e.Container.FindControl("ddlUsuarios");
                RadComboBox ddlEst = (RadComboBox)e.Container.FindControl("ddlEstado");

                Session["InicioTemp"] = dtpIni?.SelectedDate;
                Session["FinTemp"] = dtpFin?.SelectedDate;
                Session["AsuntoTemp"] = txtAsu?.Text;
                Session["UsuarioTemp"] = ddlUsu?.SelectedValue;
                Session["EstadoTemp"] = ddlEst?.SelectedValue;
            }
        }

        protected void RadScheduler1_AppointmentInsert(object sender, AppointmentInsertEventArgs e)
        {
            string asunto = Session["AsuntoTemp"]?.ToString() ?? e.Appointment.Subject;
            DateTime inicio = (DateTime)(Session["InicioTemp"] ?? e.Appointment.Start);
            DateTime fin = (DateTime)(Session["FinTemp"] ?? e.Appointment.End);
            int usuario = v.validaNumInt(Session["UsuarioTemp"]?.ToString());
            string estado = Session["EstadoTemp"]?.ToString() ?? "Pendiente";

            EjecutarDmlTarea(asunto, inicio, fin, usuario, estado, 0);
            CargarDashboard();
        }

        protected void RadScheduler1_AppointmentUpdate(object sender, AppointmentUpdateEventArgs e)
        {
            int id = Convert.ToInt32(e.ModifiedAppointment.ID);
            string asunto = Session["AsuntoTemp"]?.ToString() ?? e.ModifiedAppointment.Subject;
            DateTime inicio = (DateTime)(Session["InicioTemp"] ?? e.ModifiedAppointment.Start);
            DateTime fin = (DateTime)(Session["FinTemp"] ?? e.ModifiedAppointment.End);
            int usuario = v.validaNumInt(Session["UsuarioTemp"]?.ToString());
            string estado = Session["EstadoTemp"]?.ToString() ?? "Pendiente";

            EjecutarDmlTarea(asunto, inicio, fin, usuario, estado, id);
            CargarDashboard();
        }

        private void EjecutarDmlTarea(string asunto, DateTime inicio, DateTime fin, int idUsu, string estado, int id)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idUserSession = (int)(Session["userId"] ?? 1);
                // CORRECCIÓN: FirstOrDefault para evitar errores si el ID es 0
                var t = db.Tarea.FirstOrDefault(a => a.tar_secuencial == id);
                bool esNuevo = false;
                string estadoAntes = null;
                int? respAntes = null;
                DateTime? finAntes = null;

                if (t == null) { t = new Datos.Tarea(); esNuevo = true; }
                else { estadoAntes = t.tar_estado; respAntes = t.usu_asignado; finAntes = t.tar_fin; }

                int respNuevo = idUsu == 0 ? idUserSession : idUsu;
                bool cambioRespFin = esNuevo || respAntes != respNuevo || finAntes != fin;

                t.tar_asunto = asunto;
                t.tar_inicio = inicio;
                t.tar_fin = fin;
                t.tar_estado = estado;
                t.usu_asignado = respNuevo;

                if (cambioRespFin)
                    t.tar_alerta_enviada = false;
                if(id > 0)
                {
                    if (cambioRespFin) t.tar_proxima_alerta = null;
                }
                else
                {
                    t.usu_secuencial = idUserSession;
                }
                if (esNuevo) db.Tarea.Add(t);
                db.SaveChanges();
                if (!esNuevo)
                    Cliente360TareasService.RegistrarCambioSiVinculada(t.tar_secuencial, idUserSession, estadoAntes, estado, respAntes, respNuevo, finAntes, fin);
            }
        }

        protected void rptTodoList_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType == ListItemType.Item || e.Item.ItemType == ListItemType.AlternatingItem)
            {
                RadComboBox ddl = (RadComboBox)e.Item.FindControl("ddlTodoUser");
                LlenarComboUsuarios(ddl);
                var tarea = (Tarea)e.Item.DataItem;
                if (tarea != null && ddl.Items.FindItemByValue(tarea.usu_asignado_id.ToString()) != null)
                    ddl.SelectedValue = tarea.usu_asignado_id.ToString();
            }
        }

        protected void btnUpdateTodo_Click(object sender, EventArgs e)
        {
            RadButton btn = (RadButton)sender;
            RepeaterItem item = (RepeaterItem)btn.NamingContainer;
            int id = int.Parse(btn.CommandArgument);

            string asunto = ((RadTextBox)item.FindControl("txtTodoAsunto")).Text;
            DateTime inicio = ((RadDateTimePicker)item.FindControl("dtpTodoInicio")).SelectedDate ?? DateTime.Now;
            DateTime fin = ((RadDateTimePicker)item.FindControl("dtpTodoFin")).SelectedDate ?? DateTime.Now;
            int usu = v.validaNumInt(((RadComboBox)item.FindControl("ddlTodoUser")).SelectedValue);
            string estado = ((CheckBox)item.FindControl("chkTask")).Checked ? "Completada" : "Pendiente";

            EjecutarDmlTarea(asunto, inicio, fin, usu, estado, id);
            CargarDashboard();
        }

        protected void chkTask_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox chk = (CheckBox)sender;
            int id = int.Parse(chk.ToolTip);
            int idUserSession = (int)(Session["userId"] ?? 1);
            string estadoNuevo = chk.Checked ? "Completada" : "Pendiente";
            string estadoAntes = null;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                using (SqlCommand q = new SqlCommand("SELECT tar_estado FROM Tarea WHERE tar_secuencial = @id", conn))
                {
                    q.Parameters.AddWithValue("@id", id);
                    estadoAntes = Convert.ToString(q.ExecuteScalar());
                }
                SqlCommand cmd = new SqlCommand("UPDATE Tarea SET tar_estado = @est WHERE tar_secuencial = @id", conn);
                cmd.Parameters.AddWithValue("@est", estadoNuevo);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            Cliente360TareasService.RegistrarCambioSiVinculada(id, idUserSession, estadoAntes, estadoNuevo, null, null, null, null);
            CargarDashboard();
        }

        private void LlenarComboUsuarios(RadComboBox ddl)
        {
            if (ddl == null) return;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                SqlDataAdapter da = new SqlDataAdapter("SELECT usu_secuencial, usu_nombre FROM Usuario WHERE usu_estado = 'A' ORDER BY usu_nombre", conn);
                DataTable dt = new DataTable();
                da.Fill(dt);
                ddl.DataSource = dt;
                ddl.DataTextField = "usu_nombre";
                ddl.DataValueField = "usu_secuencial";
                ddl.DataBind();
                ddl.Items.Insert(0, new RadComboBoxItem("Seleccionar...", "0"));
            }
        }

        protected void btnSaveQuick_Click(object sender, EventArgs e)
        {
            EjecutarDmlTarea(txtNewTaskAsunto.Text, dtpNewInicio.SelectedDate ?? DateTime.Now, dtpNewFin.SelectedDate ?? DateTime.Now, v.validaNumInt(ddlNewUser.SelectedValue), "Pendiente", 0);
            CargarDashboard();
        }

        protected void RadScheduler1_AppointmentDelete(object sender, AppointmentDeleteEventArgs e)
        {
            int id = Convert.ToInt32(e.Appointment.ID);
            int idUserSession = (int)(Session["userId"] ?? 1);
            string estadoAntes = null;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                using (SqlCommand q = new SqlCommand("SELECT tar_estado FROM Tarea WHERE tar_secuencial = @id", conn))
                {
                    q.Parameters.AddWithValue("@id", id);
                    estadoAntes = Convert.ToString(q.ExecuteScalar());
                }
                SqlCommand cmd = new SqlCommand("UPDATE Tarea SET tar_estado = 'Eliminado' WHERE tar_secuencial = @id", conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            Cliente360TareasService.RegistrarCambioSiVinculada(id, idUserSession, estadoAntes, "Eliminado", null, null, null, null);
            CargarDashboard();
        }

        public class Tarea
        {
            public int tar_secuencial { get; set; }
            public string tar_asunto { get; set; }
            public DateTime tar_inicio { get; set; }
            public DateTime tar_fin { get; set; }
            public string tar_estado { get; set; }
            public int usu_asignado_id { get; set; }
            public string usu_asignado_nombre { get; set; }
            public int Cliente360Id { get; set; }
            public int Atencion360Id { get; set; }
        }
    }
}