using AspxMvc.Clases;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class Archivo : System.Web.UI.Page
    {
        string connStr = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        Clases.valida v = new valida();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) {
                CargarTareas();
            }

                
        }

        private void CargarTareas()
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT tar_secuencial, tar_asunto, tar_inicio, tar_fin, tar_estado, usu_asignado FROM Tarea";
                SqlDataAdapter da = new SqlDataAdapter(query, conn);
                DataTable dt = new DataTable();
                da.Fill(dt);
                RadScheduler1.DataSource = dt;
                RadScheduler1.DataBind();
            }
        }

        private void LlenarComboUsuarios(RadComboBox combo)
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string sql = "SELECT usu_secuencial, usu_nombre FROM usuario ORDER BY usu_nombre ASC";
                SqlDataAdapter da = new SqlDataAdapter(sql, conn);
                DataTable dt = new DataTable();
                da.Fill(dt);
                combo.DataSource = dt;
                combo.DataTextField = "usu_nombre";
                combo.DataValueField = "usu_secuencial";
                combo.DataBind();
                combo.Items.Insert(0, new RadComboBoxItem("-- Seleccione Usuario --", "0"));
            }
        }

        protected void RadScheduler1_FormCreated(object sender, SchedulerFormCreatedEventArgs e)
        {
            if (e.Container.Mode == SchedulerFormMode.AdvancedInsert || e.Container.Mode == SchedulerFormMode.AdvancedEdit)
            {
                RadComboBox ddlUsu = (RadComboBox)e.Container.FindControl("ddlUsuarios");
                RadComboBox ddlEst = (RadComboBox)e.Container.FindControl("ddlEstado");

                if (ddlUsu != null) LlenarComboUsuarios(ddlUsu);

                if (e.Container.Mode == SchedulerFormMode.AdvancedEdit)
                {
                    DataRowView drv = (DataRowView)e.Container.Appointment.DataItem;
                    if (drv != null)
                    {
                        if (ddlUsu != null) ddlUsu.SelectedValue = drv["usu_asignado"].ToString();
                        if (ddlEst != null) ddlEst.SelectedValue = drv["tar_estado"].ToString();
                    }
                }
            }
        }

        protected void RadScheduler1_AppointmentCommand(object sender, AppointmentCommandEventArgs e)
        {
            if (e.CommandName == "Insert" || e.CommandName == "Update")
            {
                // Buscamos dentro del contenedor activo del formulario
                RadDateTimePicker dtpIni = (RadDateTimePicker)e.Container.FindControl("dtpInicio");
                RadDateTimePicker dtpFin = (RadDateTimePicker)e.Container.FindControl("dtpFin");
                RadTextBox txtAsunto = (RadTextBox)e.Container.FindControl("txtAsunto");
                RadComboBox ddlUsu = (RadComboBox)e.Container.FindControl("ddlUsuarios");
                RadComboBox ddlEst = (RadComboBox)e.Container.FindControl("ddlEstado");

                // Guardamos temporalmente en Session para usarlos en el evento Insert/Update
                if (dtpIni != null) Session["InicioTemp"] = dtpIni.SelectedDate;
                if (dtpFin != null) Session["FinTemp"] = dtpFin.SelectedDate;
                if (txtAsunto != null) Session["AsuntoTemp"] = txtAsunto.Text;
                if (ddlUsu != null) Session["UsuarioTemp"] = ddlUsu.SelectedValue;
                if (ddlEst != null) Session["EstadoTemp"] = ddlEst.SelectedValue;
            }
        }

        protected void RadScheduler1_AppointmentInsert(object sender, AppointmentInsertEventArgs e)
        {
            // Recuperamos los valores de la sesión
            DateTime inicio = (DateTime)(Session["InicioTemp"] ?? e.Appointment.Start);
            DateTime fin = (DateTime)(Session["FinTemp"] ?? e.Appointment.End);
            string asunto = Session["AsuntoTemp"]?.ToString() ?? e.Appointment.Subject;
            string usuario = Session["UsuarioTemp"]?.ToString() ?? "0";
            string estado = Session["EstadoTemp"]?.ToString() ?? "Pendiente";

            // Llamada a tu base de datos
            EjecutarDmlTarea(asunto, inicio, fin, v.validaNumInt (usuario), estado, "INSERT", 0);

            CargarTareas();
        }

        protected void RadScheduler1_AppointmentUpdate(object sender, AppointmentUpdateEventArgs e)
        {
            DateTime inicio = (DateTime)(Session["InicioTemp"] ?? e.ModifiedAppointment.Start);
            DateTime fin = (DateTime)(Session["FinTemp"] ?? e.ModifiedAppointment.End);
            string asunto = Session["AsuntoTemp"]?.ToString() ?? e.ModifiedAppointment.Subject;
            string usuario = Session["UsuarioTemp"]?.ToString() ?? "0";
            string estado = Session["EstadoTemp"]?.ToString() ?? "Pendiente";

            // El ID se saca de e.ModifiedAppointment.ID
            int idTarea = Convert.ToInt32(e.ModifiedAppointment.ID);

            EjecutarDmlTarea(asunto, inicio, fin, v.validaNumInt(usuario), estado, "UPDATE", idTarea);

            CargarTareas();
        }
     
       

        private void EjecutarDmlTarea(string asunto,DateTime inicio,DateTime fin, int idUsu,string estado, string operacion,int id)
        {
            using(Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idUser = (int)Session["userId"];
                Datos.Tarea t = new Datos.Tarea();
                Boolean grabar = false;
                try
                {
                    t = db.Tarea.Single(a => a.tar_secuencial == id);
                }
                catch 
                {
                    grabar = true;
                }
                t.tar_alerta_enviada = false;
                t.tar_asunto = asunto;
                t.tar_estado = estado;
                t.tar_fin = fin;
                t.tar_inicio = inicio;
                if(idUsu == 0) t.usu_asignado = idUser;
                else t.usu_asignado = idUsu;
                t.usu_secuencial = idUser;
                if (grabar == true) db.Tarea.Add(t);
                db.SaveChanges();

            }
            //string asunto = Session["AsuntoTemp"]?.ToString() ?? app.Subject;
            //string asignado = Session["AsignadoTemp"]?.ToString() ?? "0";
            //string estado = Session["EstadoTemp"]?.ToString() ?? "Pendiente";

            //using (SqlConnection conn = new SqlConnection(connStr))
            //{
            //    string sql = operacion == "INSERT" ?
            //        @"INSERT INTO Tarea (tar_asunto, tar_inicio, tar_fin, usu_secuencial, usu_asignado, tar_estado) 
            //          VALUES (@asunto, @inicio, @fin, 1, @asignado, @estado)" :
            //        @"UPDATE Tarea SET tar_asunto = @asunto, tar_inicio = @inicio, tar_fin = @fin, 
            //          usu_asignado = @asignado, tar_estado = @estado WHERE tar_secuencial = @id";

            //    SqlCommand cmd = new SqlCommand(sql, conn);
            //    cmd.Parameters.AddWithValue("@asunto", asunto);
            //    cmd.Parameters.AddWithValue("@inicio", app.Start);
            //    cmd.Parameters.AddWithValue("@fin", app.End);
            //    cmd.Parameters.AddWithValue("@asignado", asignado);
            //    cmd.Parameters.AddWithValue("@estado", estado);
            //    if (operacion == "UPDATE") cmd.Parameters.AddWithValue("@id", app.ID);

            //    conn.Open();
            //    cmd.ExecuteNonQuery();
            //}
        }

        protected void RadScheduler1_AppointmentDelete(object sender, AppointmentDeleteEventArgs e)
        {
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                SqlCommand cmd = new SqlCommand("DELETE FROM Tarea WHERE tar_secuencial = @id", conn);
                cmd.Parameters.AddWithValue("@id", e.Appointment.ID);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
            CargarTareas();
        }

        protected void RadScheduler1_AppointmentDataBound(object sender, SchedulerEventArgs e)
        {
            DataRowView row = (DataRowView)e.Appointment.DataItem;
            if (row != null)
            {
                string estado = row["tar_estado"].ToString();
                if (estado == "Pendiente") e.Appointment.BackColor = System.Drawing.Color.LightCoral;
                else if (estado == "En Proceso") e.Appointment.BackColor = System.Drawing.Color.LightSkyBlue;
                else if (estado == "Completada") e.Appointment.BackColor = System.Drawing.Color.LightGreen;
            }
        }

        protected void TimerAlertas_Tick(object sender, EventArgs e)
        {
            // Lógica de alertas (opcional)
        }
    }
}