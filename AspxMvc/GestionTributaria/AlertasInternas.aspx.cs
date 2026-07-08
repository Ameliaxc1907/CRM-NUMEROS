using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class AlertasInternas : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {

            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                cargaAlertas();
            }
        }
        void cargaAlertas()
        {
            int idUser = (int)Session["userId"];
            DataTable dt;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string consulta = "SELECT GTFLUJOESTADO.sec, CLIENTES.nombreRazonSocial as Cliente, GTSERVICIOS.descripcion as Servicio, GTFLUJOESTADO.fechaEmisor, GTFLUJOESTADO.mensajeEmisor, GTFLUJOESTADO.mensajeReceptor, (select usu_nombre from usuario where usu_secuencial = GTFLUJOESTADO.idEmisor) as EnviadoPor, respuestaLeido" +
                     " ,isnull((select usu_nombre from usuario where usu_secuencial = GTFLUJOESTADO.idReceptor),0) as RecibidoPor,emisorLeido,idEmisor,idReceptor FROM GTSERVICIOS INNER JOIN" +
                     " GTCLIENTESSERVICIOS ON GTSERVICIOS.idServicio = GTCLIENTESSERVICIOS.idServicio INNER JOIN" +
                            " GTFLUJOESTADO ON GTCLIENTESSERVICIOS.sec = GTFLUJOESTADO.idServicioFlujo INNER JOIN" +
                            " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente where idEmisor = " + idUser + " or idReceptor = " + idUser + " order by sec desc";

            dt = sql.EjecutarConsulta(consulta, null).Tables[0];
            RadGrid1.DataSource = dt;
            RadGrid1.DataBind();

            for (int i = 0; i < RadGrid1.Items.Count; i++)
            {

                int id = v.validaNumInt(RadGrid1.Items[i].Cells[2].Text);
                int idEmisor = v.validaNumInt(RadGrid1.Items[i].Cells[3].Text);
                int idReceptor = v.validaNumInt(RadGrid1.Items[i].Cells[4].Text);
                CheckBox chkLeido = (CheckBox)RadGrid1.Items[i].FindControl("chkLeido");
                CheckBox chkemisorLeido = (CheckBox)RadGrid1.Items[i].FindControl("chkemisorLeido");
                Label txtRespuesta = (Label)RadGrid1.Items[i].FindControl("txtRespuesta");
                if (txtRespuesta.Text != "")
                {
                    if (idReceptor == idUser)
                    {
                        chkLeido.Visible = true;
                        chkemisorLeido.Visible = false;
                    }
                    else
                    {
                        chkemisorLeido.Visible = true;
                        chkLeido.Visible = false;
                    }
                }
                else
                {
                    chkLeido.Visible = true;
                    chkemisorLeido.Visible = false;
                }
            }

        }

        protected void RadGrid1_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            GridDataItem item = e.Item as GridDataItem;
            int idUser = (int)Session["userId"];
            if (e.CommandName == "MensajeReceptor")
            {
                lblIdMensaje.Text = item["sec"].Text;
                int idEmisor = v.validaNumInt(item["idEmisor"].Text);
                string obs = (item.FindControl("txtRespuesta") as Label).Text;
                //if (idUser == idEmimsor)
                //{
                //    if (obs == "")
                //    {
                //        ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Mensaje no tiene respuesta');", true);
                //        return;
                //    }
                //}
                string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                //string obs = (item.FindControl("txtRespuesta") as TextBox).Text;
                //int sec = v.validaNumInt(item["sec"].Text);
                //if (obs.Trim() == "")
                //{
                //    ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Ingrese una observación o mensaje');", true);
                //    return;
                //}
                //DateTime fecha = DateTime.Today;
                //Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
                //p = db.GTFLUJOESTADO.Single(a => a.sec == sec);
                //p.mensajeReceptor = obs.Trim();
                //p.fechaReceptor = fecha;
                //p.estado = "PROCESADO";
                //db.SaveChanges();
            }
        }

        protected void Button1_Click(object sender, EventArgs e)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            int sec = v.validaNumInt(lblIdMensaje.Text);
            if (txtEnvio.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Ingrese una observación o mensaje');", true);
                return;
            }
            DateTime fecha = DateTime.Today;
            Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
            p = db.GTFLUJOESTADO.Single(a => a.sec == sec);
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            //if(p.respuestaLeido == true)
            //{

            //}
            //else
            //{
            int? idEmisor = p.idEmisor;
            int idUser = (int)Session["userId"];
            if (idUser == idEmisor)
            {
                sql.EjecutarComando("update GTFLUJOESTADO set emisorLeido = 'true' where sec = " + sec + "", null);
                p.estado = "PENDIENTE";
                p.fechaEmisor = DateTime.Today;
                p.idSecOriginal = p.sec;
                p.mensajeEmisor = txtEnvio.Text.Trim();
                p.respuestaLeido = false;
                p.idReceptor = p.idReceptor;
                p.idEmisor = idUser;
                p.mensajeReceptor = null;
                p.fechaReceptor = null;
                p.origen = p.origen;
                p.atendido = false;
                db.GTFLUJOESTADO.Add(p);
                db.SaveChanges();
                cargaAlertas();
                return;
            }
                if (p.mensajeEmisor != null && p.mensajeReceptor != null)
            {
                sql.EjecutarComando("update GTFLUJOESTADO set emisorLeido = 'true' where sec = " + sec + "", null);
                p.estado = "PENDIENTE";
                p.fechaEmisor = DateTime.Today;
                p.idSecOriginal = p.sec;
                p.mensajeEmisor = txtEnvio.Text.Trim();
                p.respuestaLeido = false;
                p.idReceptor = p.idReceptor;
                p.idEmisor = idUser;
                p.mensajeReceptor = null;
                p.fechaReceptor = null;
                p.origen = p.origen;
                p.atendido = false;
                db.GTFLUJOESTADO.Add(p);
            }
            else
            {
                p.respuestaLeido = true;
                p.estado = "PROCESADO";
                p.mensajeReceptor = txtEnvio.Text.Trim();
                p.fechaReceptor = DateTime.Today;
                p.idSecOriginal = p.sec;
                p.EmisorLeido = false;
            }
            //}
            db.SaveChanges();
            cargaAlertas();
        }

        protected void chkLeido_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox chk = (CheckBox)sender;
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            int sec = v.validaNumInt(chk.ToolTip);
            DateTime fecha = DateTime.Today;
            Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
            p = db.GTFLUJOESTADO.Single(a => a.sec == sec);
            p.respuestaLeido = chk.Checked;
            p.idSecOriginal = sec;
            db.SaveChanges();

        }
        protected void chkemisorLeido_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                CheckBox chk = (CheckBox)sender;
                Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
                int sec = v.validaNumInt(chk.ToolTip);
                DateTime fecha = DateTime.Today;
                Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
                p = db.GTFLUJOESTADO.Single(a => a.sec == sec);
                p.EmisorLeido = chk.Checked;
                p.idSecOriginal = sec;
                db.SaveChanges();
            }
            catch 
            {

            }
          

        }
    }
}
