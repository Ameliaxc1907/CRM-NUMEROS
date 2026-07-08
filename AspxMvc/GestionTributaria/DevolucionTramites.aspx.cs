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
    public partial class DevolucionTramites : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {

            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                CargaGrid(0);
            }
        }
        protected void txtNombreC_DataSourceSelect1(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            if (cbx_opcion.SelectedValue == "N")
            {
                string filtro = "%" + e.FilterString.Trim();
                filtro = filtro.Replace(" ", "%");
                filtro = filtro + "%";
                SqlDataSource1.SelectCommand = "SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES] where nombreRazonSocial like '" + filtro + "' and estado = 'A'";
            }
            else
            {
                SqlDataSource1.SelectCommand = "SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES] where numeroIdentificacion like '%" + e.FilterString + "%' and estado = 'A'";
            }
        }

        protected void txtNombreC_EntryAdded1(object sender, AutoCompleteEntryEventArgs e)
        {
            int idCli = v.validaNumInt(txtNombreC.Entries[0].Value);
            CargaGrid(idCli);
        }
        void CargaGrid(int idCli)
        {
            string cond = "";
            if (idCli > 0)
            {
                cond = " and idCliente = " + idCli + "";
            }
            DataTable dt = new DataTable();
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            dt = sql.EjecutarConsulta("SELECT  proceso as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.codCliente as IDCLIENTE, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,GTCLIENTESSERVICIOS.IdCliente as Id,estadoProceso,observacionAnalisis,fechaObsAnalisis,asignacionUsuario,asignacionNovedades,GTCLIENTESSERVICIOS.anio,GTCLIENTESSERVICIOS.mes,GTCLIENTESSERVICIOS.anioHasta,GTCLIENTESSERVICIOS.mesHasta,"
                   + " ISNULL((SELECT TOP(1) MENSAJEEMISOR FROM GTFLUJOESTADO WHERE IDSERVICIOFLUJO = GTCLIENTESSERVICIOS.SEC ORDER BY GTFLUJOESTADO.SEC DESC),'') AS MENSAJE,ISNULL((SELECT TOP(1) MENSAJERECEPTOR FROM GTFLUJOESTADO WHERE IDSERVICIOFLUJO = GTCLIENTESSERVICIOS.SEC ORDER BY GTFLUJOESTADO.SEC DESC),'') AS MENSAJERECEPTOR,ISNULL((SELECT Usuario.usu_nombre FROM GTEJECUTIVOCUENTA INNER JOIN Usuario ON GTEJECUTIVOCUENTA.idUsuario = Usuario.usu_secuencial where GTEJECUTIVOCUENTA.idEjecutivoCuenta = CLIENTES.idEjecutivoCuenta),'') AS ejecutivoCuenta FROM     GTCLIENTESSERVICIOS INNER JOIN"
                   + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                   + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente LEFT OUTER JOIN "
                   + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec where idServicioTipo = 3 and estadoAprobado = 'APROBADO' " + cond + "", null).Tables[0];// WHERE idCliente = " + lblIdCliente.Text + "", null).Tables[0];
            RadGrid1.DataSource = dt;
            RadGrid1.DataBind();
            for (int i = 0; i < RadGrid1.Items.Count; i++)
            {
                string COD = RadGrid1.Items[i]["COD"].Text;
                string idAsignacion = RadGrid1.Items[i]["asignacionUsuario"].Text;
                string idNovedades = RadGrid1.Items[i]["asignacionNovedades"].Text;
                string estadoProceso = RadGrid1.Items[i]["estadoProceso"].Text;
                string fechaObsAnalisisTexto = RadGrid1.Items[i]["fechaObsAnalisis"].Text;
                DropDownList ddlAsignacion = (DropDownList)RadGrid1.Items[i].FindControl("ddlAsignacion");
                DropDownList ddlNovedades = (DropDownList)RadGrid1.Items[i].FindControl("ddlNovedades");
                DropDownList ddlEstadoProc = (DropDownList)RadGrid1.Items[i].FindControl("ddlEstadoProc");
                RadDatePicker txtFechaObs = (RadDatePicker)RadGrid1.Items[i].FindControl("txtFechaObs");
                Label lblAnioDesde = (Label)RadGrid1.Items[i].FindControl("lblAnioDesde");
                Label lblAnio = (Label)RadGrid1.Items[i].FindControl("lblAnio");
                Label lblMes = (Label)RadGrid1.Items[i].FindControl("lblMes");
                Label lblAnioHasta = (Label)RadGrid1.Items[i].FindControl("lblAnioHasta");
                Label lblAnio2 = (Label)RadGrid1.Items[i].FindControl("lblAnio2");
                Label lblMes2 = (Label)RadGrid1.Items[i].FindControl("lblMes2");
                Label lblDocumentos = (Label)RadGrid1.Items[i].FindControl("lblDocumentos");
                if (lblAnio.Text != "" && lblAnio.Text != "0")
                {
                    lblAnio.Visible = true;
                    if (lblMes.Text != "" && lblMes.Text != "0")
                    {
                        lblMes.Text = "/" + sql.DevuelveMes(v.validaNumInt(lblMes.Text));
                        lblMes.Visible = true;
                    }
                }
                if (lblAnio2.Text != "" && lblAnio2.Text != "0")
                {
                    lblAnioDesde.Visible = true;
                    lblAnioHasta.Visible = true;
                    lblAnio2.Visible = true;
                    if (lblMes2.Text != "" && lblMes2.Text != "0")
                    {
                        lblMes2.Text = "/" + sql.DevuelveMes(v.validaNumInt(lblMes2.Text));
                        lblMes2.Visible = true;
                    }
                }

                ddlAsignacion.Items.Insert(0, "Seleccione");
                try
                {
                    ddlAsignacion.SelectedValue = idAsignacion;
                }
                catch
                {

                }
                ddlNovedades.Items.Insert(0, "Seleccione");
                try
                {
                    ddlNovedades.SelectedValue = idNovedades;
                }
                catch
                {

                }
                try
                {
                    ddlEstadoProc.SelectedValue = estadoProceso;
                }
                catch
                {

                }

                try
                {
                    txtFechaObs.SelectedDate = Convert.ToDateTime(fechaObsAnalisisTexto);
                }
                catch
                {

                }
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {

                    try
                    {
                        int idServicio = v.validaNumInt(COD);
                        var p = db.GTSERVICIODEVREQ.Where(a => a.idClientesServicios == idServicio);
                        foreach (var a in p)
                        {
                            lblDocumentos.Text += db.GTDEVOLUCIONREQPARAM.Single(b => b.idDevolucionRequisitos == a.idDevolucionRequisitos).descripcion + "<br>";
                        }
                    }
                    catch
                    {

                    }
                }
            }
        }

        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            if (e.CommandName == "Ingresar")
            {
                int idEstadoProc = v.validaNumInt((item.FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
                if (idEstadoProc == 2 || idEstadoProc == 6)
                {

                    Session["idCliente"] = item["Id"].Text;
                    Session["Cliente"] = item["CLIENTE"].Text;
                    string idCli = Session["idCliente"].ToString();
                    string idServicio = item["COD"].Text;
                    Session["IdServicio"] = item["COD"].Text;
                    int idS = v.validaNumInt(idServicio);
                    int idServParam = v.validaNumInt(db.GTCLIENTESSERVICIOS.Single(a => a.sec == idS).idServicio.ToString());
                    if (idServParam == 58)
                    {
                        Response.Redirect("../GestionTributaria/Renta1.aspx?idCli=" + idCli + "&idServicio=" + idServicio + "");
                    }
                    else
                    {
                        Response.Redirect("../GestionTributaria/Inicio.aspx?idCli=" + idCli + "&idServicio=" + idServicio + "");
                    }

                }
                else
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('El estado del proceso no tiene autorización para continuar con el proceso');", true);

                }
            }
            if (e.CommandName == "Editar")
            {

                int idEstadoProc = v.validaNumInt((item.FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
                DropDownList ddlAsignacion = (DropDownList)item.FindControl("ddlAsignacion");
                DropDownList ddlNovedades = (DropDownList)item.FindControl("ddlNovedades");
                Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.estadoProceso = idEstadoProc;
                p.asignacionUsuario = v.validaNumInt(ddlAsignacion.SelectedValue);
                p.asignacionNovedades = v.validaNumInt(ddlNovedades.SelectedValue);
                db.SaveChanges();
            }
            if (e.CommandName == "MensajeEmisor")
            {
                int idEstadoProc = v.validaNumInt((item.FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
                DropDownList ddlAsignacion = (DropDownList)item.FindControl("ddlAsignacion");
                DropDownList ddlNovedades = (DropDownList)item.FindControl("ddlNovedades");
                string obs = (item.FindControl("txtObsAnalisis") as TextBox).Text;

                string idServicio = item["COD"].Text;
                if (obs.Trim() == "")
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Ingrese una observación o mensaje');", true);
                    return;
                }
                grabaFlujoEstado(cod, idEstadoProc, obs, ddlAsignacion, idServicio);
                grabaFlujoEstado(cod, idEstadoProc, obs, ddlNovedades, idServicio);
            }
        }
        void grabaFlujoEstado(int cod, int idEstadoProc, string obs, DropDownList ddlAsignacion, string idServicio)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                DateTime fecha = DateTime.Today;//Convert.ToDateTime((item.FindControl("txtFechaObs") as RadDatePicker).SelectedDate);
                Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
                Boolean graba = false;
                int idUser = (int)Session["userId"];
                int idReceptor = v.validaNumInt(ddlAsignacion.SelectedValue);
                try
                {
                    p = db.GTFLUJOESTADO.Single(a => a.idServicioFlujo == cod && a.idEstadoProceso == idEstadoProc && a.idReceptor == idReceptor);

                }
                catch
                {
                    graba = true;
                }
                p.mensajeEmisor = obs.Trim();
                p.fechaEmisor = fecha;
                p.idEstadoProceso = idEstadoProc;
                p.idEmisor = idUser;
                p.idReceptor = v.validaNumInt(ddlAsignacion.SelectedValue);
                p.estado = "PENDIENTE";
                p.idServicioFlujo = v.validaNumInt(idServicio);
                p.origen = "TRAMITES";
                p.respuestaLeido = false;
                p.atendido = false;
                if (graba == true)
                    db.GTFLUJOESTADO.Add(p);
                db.SaveChanges();
            }
        }
        protected void imgInicio_Click(object sender, ImageClickEventArgs e)
        {
            cargaTipoUsuario();
        }

        protected void lnkInicio_Click(object sender, EventArgs e)
        {
            cargaTipoUsuario();
        }
        void cargaTipoUsuario()
        {
            int idUser = (int)Session["userId"];
            int idTipoUsuario = 0;
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    idTipoUsuario = int.Parse(db.Usuario.Single(a => a.usu_secuencial == idUser).tipoUsuario.ToString());
                }
                catch
                {

                }

            }
            //if (idTipoUsuario == 3)
            //    Response.Redirect("../Principal.aspx");
            //if (idTipoUsuario == 2)
            Response.Redirect("../Principal.aspx");
        }

        protected void txtNombreC_EntryRemoved(object sender, AutoCompleteEntryEventArgs e)
        {
            CargaGrid(0);
        }

        protected void RadTabStrip1_TabClick(object sender, RadTabStripEventArgs e)
        {

        }

        protected void ddlEstadoProc_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlcasillaGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int cod = v.validaNumInt(RadGrid1.Items[idIndex]["COD"].Text);
            int idEstadoProc = v.validaNumInt((RadGrid1.Items[idIndex].FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
            Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.estadoProceso = idEstadoProc;
                db.SaveChanges();
            }
        }

        protected void ddlAsignacion_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlcasillaGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int cod = v.validaNumInt(RadGrid1.Items[idIndex]["COD"].Text);
            DropDownList ddlAsignacion = (DropDownList)RadGrid1.Items[idIndex].FindControl("ddlAsignacion");
            Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.asignacionUsuario = v.validaNumInt(ddlAsignacion.SelectedValue);
                db.SaveChanges();
            }
        }
        protected void ddlNovedades_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlcasillaGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int cod = v.validaNumInt(RadGrid1.Items[idIndex]["COD"].Text);
            DropDownList ddlNovedades = (DropDownList)RadGrid1.Items[idIndex].FindControl("ddlNovedades");
            Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.asignacionNovedades = v.validaNumInt(ddlNovedades.SelectedValue);
                db.SaveChanges();
            }
        }
    }
}