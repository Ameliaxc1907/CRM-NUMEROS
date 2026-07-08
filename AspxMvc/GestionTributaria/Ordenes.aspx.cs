using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class Ordenes : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Page.IsPostBack == false)
            {
                cargaAsesor();
                cargaPuntoVenta();
                cargaServicios();
                cargarGrid();
            }
        }
        void cargaServicios()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            ddlServicio.DataSource = sql.EjecutarConsulta("select idServicio, descripcion from gtServicios order by descripcion", null).Tables[0];
            ddlServicio.DataValueField = "idServicio";
            ddlServicio.DataTextField = "descripcion";
            ddlServicio.DataBind();
            ddlServicio.Items.Insert(0, "Seleccione Servicio");
        }
        void cargaAsesor()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            ddlAsesor.DataSource = sql.EjecutarConsulta("select sec, nombre from vendedor order by nombre", null).Tables[0];
            ddlAsesor.DataValueField = "sec";
            ddlAsesor.DataTextField = "nombre";
            ddlAsesor.DataBind();
            ddlAsesor.Items.Insert(0, "Seleccione Asesor");
        }
        void cargaPuntoVenta()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            ddlPuntoVenta.DataSource = sql.EjecutarConsulta("select idPuntoVenta, descripcion from GTPUNTOVENTAPARAM order by descripcion", null).Tables[0];
            ddlPuntoVenta.DataValueField = "idPuntoVenta";
            ddlPuntoVenta.DataTextField = "descripcion";
            ddlPuntoVenta.DataBind();
            ddlPuntoVenta.Items.Insert(0, "Seleccione Punto de Venta");
        }
        protected void Button1_Click(object sender, EventArgs e)
        {

        }

        protected void Button2_Click(object sender, EventArgs e)
        {
            if (txtNom1 .Text.Trim() == "" && txtAp1 .Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese apellidos y nombres del cliente');", true);
                return;
            }
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTORDENES o = new Datos.GTORDENES();
                o.fecha = txtFecha.SelectedDate;
                o.idAgencia = v.validaNumInt(ddlPuntoVenta.SelectedValue);
                o.idAsesor = v.validaNumInt(ddlAsesor.SelectedValue);
                o.idServicio = v.validaNumInt(ddlServicio.SelectedValue);
                o.periodos = txtPeriodos.Text;
                db.GTORDENES.Add(o);
                db.SaveChanges();
            }
            cargarGrid();
            txtCodigo.Text = "";
            txtFecha.SelectedDate = null;
            txtAp1 .Text = "";
            txtAp2.Text = "";
            txtNom1.Text = "";
            txtNom2.Text = "";
            txtOrigen.Text = "";
            txtPeriodos.Text = "";
        }

        protected void rdgPagos_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities DB = new Datos.DB_9AE444_facturacionAvEntities())
            {
                GridDataItem item = e.Item as GridDataItem;
                int id = v.validaNumInt(item["sec"].Text);
                Datos.GTORDENES o = new Datos.GTORDENES();
                decimal valor = v.validaNum (((TextBox)item.FindControl("txtValor")).Text);
                string estado = ((DropDownList)item.FindControl("ddlEstado")).Text;
                string obs = ((TextBox)item.FindControl("txtObs")).Text;
                DateTime? fechaObs = ((RadDatePicker)item.FindControl("txtfechaObs")).SelectedDate;
                DateTime? txtHoraObs = ((RadTimePicker)item.FindControl("txtHoraObs")).SelectedDate;
                string obs2 = ((TextBox)item.FindControl("Obs2")).Text;
                string ddlcargadoSRI = ((DropDownList)item.FindControl("ddlcargadoSRI")).Text;
                DateTime? fechaCarga = ((RadDatePicker)item.FindControl("txtfechaCarga")).SelectedDate;
                decimal txtpagoRealizado = v.validaNum(((TextBox)item.FindControl("txtpagoRealizado")).Text);
                string ddlAsignacion = ((DropDownList)item.FindControl("ddlAsignacion")).Text;
                o = DB.GTORDENES.Single(a => a.sec == id);
                o.cargadoSRI = ddlcargadoSRI;
                o.estado = estado;
                o.horaObs = txtHoraObs.ToString();
                if (txtAp2.Text.Trim() != "")
                o.apellidoMaterno = txtAp2.Text.Trim();
                if (txtAp1.Text.Trim() != "")
                    o.apellidoPaterno = txtAp1.Text.Trim();
                o.fechaCarga = fechaCarga;
                o.fechaObs = fechaObs;
                o.idAsignado = v.validaNumInt (ddlAsignacion);
                if (txtNom2 .Text.Trim() != "")
                    o.Nombre2  = txtNom2.Text.Trim();
                if (txtNom1.Text.Trim() != "")
                    o.Nombre1  = txtNom1.Text.Trim();
                o.obs = obs;
                o.Obs2 = obs2;
                o.pagoRealizado = txtpagoRealizado;
                o.valor = valor;
                DB.SaveChanges();
            }
        }
        void cargarGrid()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string consulta = "";
            consulta = "SELECT GTORDENES.sec, CONVERT(varchar, GTORDENES.fecha, 103) as fecha, "
         + "GTPUNTOVENTAPARAM.descripcion as agencia, VENDEDOR.nombre as asesor, "
         + "LTRIM(RTRIM(CONCAT_WS(' ', apellidoPaterno, apellidoMaterno, nombre1, nombre2))) AS Nombre, "
         + "GTSERVICIOS.descripcion AS tramite, GTORDENES.periodos, GTORDENES.valor, "
         + "GTORDENES.estado, GTORDENES.obs, GTORDENES.fechaObs, GTORDENES.horaObs, "
         + "GTORDENES.Obs2, GTORDENES.cargadoSRI, GTORDENES.fechaCarga, "
         + "GTORDENES.pagoRealizado, GTORDENES.idAsignado "
         + "FROM GTORDENES INNER JOIN "
         + "GTPUNTOVENTAPARAM ON GTORDENES.idAgencia = GTPUNTOVENTAPARAM.idPuntoVenta INNER JOIN "
         + "VENDEDOR ON GTORDENES.idAsesor = VENDEDOR.sec INNER JOIN "
         + "GTSERVICIOS ON GTORDENES.idServicio = GTSERVICIOS.idServicio";
            rdgPagos.DataSource = sql.EjecutarConsulta(consulta, null);
            rdgPagos.DataBind();
        }
    }
}