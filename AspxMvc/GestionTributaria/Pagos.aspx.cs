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
    public partial class Pagos : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                cargaGrid();
            }
        }

   
        void cargaGrid()
        {
            string consulta = "";
            DataTable dt;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            consulta = "select sec, idCliente, valor, codigo, nombre, origen, numComprobante, tipo, fecha, idUser, estado, idClienteServicio from gtpagos";
            consulta += " WHERE GTPAGOS.estado <> 'ELIMINADO' order by fecha desc";
            try
            {

                dt = sql.EjecutarConsulta(consulta, null).Tables[0];
                rdgPagos.DataSource = dt;
                rdgPagos.DataBind();
            }
            catch 
            {

            }

        }
        protected void txtNombreC_DataSourceSelect1(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {

            string filtro = "%" + e.FilterString.Trim();
            filtro = filtro.Replace(" ", "%");
            filtro = filtro + "%";
            SqlDataSource1.SelectCommand = "SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES] where nombreRazonSocial like '" + filtro + "' and estado = 'A'";

        }

     
        protected void rdgPagos_ItemCommand(object sender, GridCommandEventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int id = 0;
                try
                {
                    id = v.validaNumInt(e.Item.Cells[2].Text);                   
                    lblPago.Text = e.Item.Cells[2].Text;
                }
                catch 
                {

                }
                
                if (e.CommandName == "Editar")
                {
                    Datos.GTPAGOS p = new Datos.GTPAGOS();
                    p = db.GTPAGOS.Single(a => a.sec == id);
                    Clases.sqlMetodos sql = new Clases.sqlMetodos();
                    DataTable dt = sql.EjecutarConsulta("select idMovimiento from gtPagoServicios where idMovimiento = " + id + " and GTPAGOSERVICIOS.estado <> 'ELIMINADO'", null).Tables[0];
                    if (dt.Rows.Count > 0)
                    {
                        ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('No se puede editar, primero revise los pagos realizados')", true);
                        return;
                    }
                    txtCodigo.Text = p.codigo;
                    try
                    {
                        txtFecha.SelectedDate = p.fecha;
                    }
                    catch
                    {

                    }

                    try
                    {
                        txtNombreC.Entries.Insert(0, new AutoCompleteBoxEntry(p.nombre, p.idCliente.ToString()));
                    }
                    catch
                    {

                    }
                    txtOrigen.Text = p.origen;
                    txtNumComp.Text = p.numComprobante;
                    txtTipo.Text = p.tipo;
                    txtValor.Text = p.valor.ToString();

                }

                if (e.CommandName == "Eliminar")
                {
                    Datos.GTPAGOS p = new Datos.GTPAGOS();
                    p = db.GTPAGOS.Single(a => a.sec == id);
                    Clases.sqlMetodos sql = new Clases.sqlMetodos();
                    int idUser = v.validaNumInt(Session["userId"].ToString());
                    DataTable dt = sql.EjecutarConsulta("select idMovimiento from gtPagoServicios where idMovimiento = " + id + " and GTPAGOSERVICIOS.estado <> 'ELIMINADO'", null).Tables[0];
                    if (dt.Rows.Count > 0)
                    {
                        ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('No se puede eliminar, primero revise los pagos realizados')", true);
                        return;
                    }
                    sql.EjecutarConsulta("update GTPAGOS set estado = 'ELIMINADO', idUSer = "+ idUser +" where sec = " + id + "", null);
                    cargaGrid();
                }
                if (e.CommandName == "Pagar")
                {
                    Datos.GTPAGOS p = new Datos.GTPAGOS();
                    p = db.GTPAGOS.Single(a => a.sec == id);
                    if (p.nombre == "DESCONOCIDO")
                    {
                        ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Pago sin identificar, por favor, identifique el cliente que lo realizó')", true);
                    }
                    else
                    {
                        Response.Redirect("PagosDistribucion.aspx?idCli=" + p.idCliente +"");
                    }
                }
            }
        }

        protected void Button1_Click(object sender, EventArgs e)
        {
            limpiar();
        }
        void limpiar()
        {
            lblPago.Text = "";
            txtCodigo.Text = "";
            txtFecha.SelectedDate = null;
            txtNombreC.Entries.Clear();
            txtOrigen.Text = "";
            txtNumComp.Text = "";
            txtTipo.Text = "";
            txtValor.Text = "";
        }
        protected void Button2_Click(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idUSer = v.validaNumInt(Session["userId"].ToString());
                int id = v.validaNumInt(lblPago.Text);
                Datos.GTPAGOS p = new Datos.GTPAGOS();
                Boolean graba = false;
                try
                {
                    p = db.GTPAGOS.Single(a => a.sec == id);
                }
                catch
                {
                    graba = true;
                }


                p.codigo = txtCodigo.Text;
                p.fecha = txtFecha.SelectedDate;
                try
                {
                    p.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                }
                catch
                {
                    p.idCliente = 0;
                }
                if (txtNombreC.Entries.Count == 0)
                {
                    p.nombre = "DESCONOCIDO";
                }
                else
                {
                    p.nombre = txtNombreC.Entries[0].Text;
                }
                if (txtOrigen.Text.Trim() == "")
                {
                    p.origen = "DESCONOCIDO";
                }
                else
                {
                    p.origen = txtOrigen.Text;
                }
                p.numComprobante = txtNumComp.Text;
                p.idUser = idUSer;
                p.estado = "CREADO";
                p.tipo = txtTipo.Text;
                p.valor = v.validaNum(txtValor.Text);
                if (graba == true)
                    db.GTPAGOS.Add(p);
                db.SaveChanges();
                cargaGrid();
                limpiar();
            }
        }

        protected void rdgPagos_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            cargaGrid();
        }
    }
}