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
    public partial class InicioVendedor : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                CargaGrid();
            }
        }

        void CargaGrid()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idVendedor = 0;
                int idUser = (int)Session["userId"];
                try
                {
                    idVendedor = int.Parse(db.Usuario.Single(a => a.usu_secuencial == idUser).idVendedor.ToString());
                }
                catch
                {

                }

                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                DataTable dtNovedades = sql.EjecutarConsulta("SELECT GTCLIENTESSERVICIOS.SEC AS COD, isnull((select descripcion from gtestadoproceso where idEstadoProc = ESTADOPROCESO),'') as PROCESO,COALESCE(VENDEDOR.nombre, UsuarioVendedor.usu_nombre, '') AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,OBSERVACIONANALISIS AS OBSERVACION, CONVERT(varchar,FECHAOBSANALISIS,103) AS FECHA"
                       + " FROM     GTCLIENTESSERVICIOS INNER JOIN"
                       + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                       + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente LEFT OUTER JOIN "
                       + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec OR GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.idUsuario LEFT OUTER JOIN Usuario UsuarioVendedor ON GTCLIENTESSERVICIOS.idVendedor1 = UsuarioVendedor.usu_secuencial where GTCLIENTESSERVICIOS.idUser = " + idUser + " AND ESTADOPROCESO = 2 and OBSERVACIONANALISIS <> ''", null).Tables[0];// WHERE idCliente = " + lblIdCliente.Text + "", null).Tables[0];
                RadGrid1.DataSource = dtNovedades;
                RadGrid1.DataBind();


                DataTable dtPendientes = sql.EjecutarConsulta("SELECT GTCLIENTESSERVICIOS.SEC AS COD,  COALESCE(VENDEDOR.nombre, UsuarioVendedor.usu_nombre, '') AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,isnull((select descripcion from gtCONDICIONES where idCondicion = condicionesPago),'') AS CONDICIONESPAGO, acuerdoPago,observacionCoordinador as OBSERVACION,GTCLIENTESSERVICIOS.estadoEliminado as estado"
                     + " FROM     GTCLIENTESSERVICIOS INNER JOIN"
                     + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                     + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente LEFT OUTER JOIN "
                     + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec OR GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.idUsuario LEFT OUTER JOIN Usuario UsuarioVendedor ON GTCLIENTESSERVICIOS.idVendedor1 = UsuarioVendedor.usu_secuencial where ESTADOAPROBADO = 'NEGADO' and GTCLIENTESSERVICIOS.idUser = " + idUser + "", null).Tables[0];// WHERE idCliente = " + lblIdCliente.Text + "", null).Tables[0];
                RadGrid2.DataSource = dtPendientes;
                RadGrid2.DataBind();
                for (int i = 0; i < RadGrid2.Items.Count; i++)
                {
                    string estadoAprobado = RadGrid2.Items[i]["estado"].Text;
                    DropDownList ddlEstadoServicio = (DropDownList)RadGrid2.Items[i].FindControl("ddlEstadoServicio");
                    ddlEstadoServicio.SelectedValue = estadoAprobado;
                }
                CargarDashboardVendedor(dtNovedades, dtPendientes);
            }
        }

        void CargarDashboardVendedor(DataTable novedades, DataTable pendientes)
        {
            int totalNovedades = novedades == null ? 0 : novedades.Rows.Count;
            int totalPendientes = pendientes == null ? 0 : pendientes.Rows.Count;

            DataTable tipos = new DataTable();
            tipos.Columns.Add("Tipo", typeof(string));
            tipos.Columns.Add("Total", typeof(int));
            tipos.Rows.Add("Novedades", totalNovedades);
            tipos.Rows.Add("Pendientes", totalPendientes);

            Dictionary<string, int> cargaCliente = new Dictionary<string, int>();
            AgregarCargaCliente(cargaCliente, novedades);
            AgregarCargaCliente(cargaCliente, pendientes);

            DataTable clientes = new DataTable();
            clientes.Columns.Add("Cliente", typeof(string));
            clientes.Columns.Add("Total", typeof(int));

            string clienteCritico = "-";
            int mayorTotal = 0;
            foreach (KeyValuePair<string, int> item in cargaCliente.OrderByDescending(a => a.Value).Take(8))
            {
                if (mayorTotal == 0)
                {
                    clienteCritico = item.Key;
                    mayorTotal = item.Value;
                }
                clientes.Rows.Add(item.Key, item.Value);
            }

            chartVenTipo.DataSource = tipos;
            chartVenTipo.DataBind();
            chartVenCliente.DataSource = clientes;
            chartVenCliente.DataBind();

            lblVenNovedades.Text = totalNovedades.ToString();
            lblVenPendientes.Text = totalPendientes.ToString();
            lblVenTotal.Text = (totalNovedades + totalPendientes).ToString();
            lblVenClienteCritico.Text = clienteCritico;
            lblVenClienteDetalle.Text = mayorTotal + " casos";
        }

        void AgregarCargaCliente(Dictionary<string, int> cargaCliente, DataTable tabla)
        {
            if (tabla == null || !tabla.Columns.Contains("CLIENTE"))
            {
                return;
            }

            foreach (DataRow row in tabla.Rows)
            {
                string cliente = row["CLIENTE"].ToString();
                if (string.IsNullOrWhiteSpace(cliente))
                {
                    cliente = "Sin cliente";
                }

                if (!cargaCliente.ContainsKey(cliente))
                {
                    cargaCliente[cliente] = 0;
                }

                cargaCliente[cliente]++;
            }
        }

        protected void RadGrid1_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            if (e.CommandName == "Editar")
            {
                string txtRespuesta = (item.FindControl("txtRespuesta") as TextBox).Text;
              
                DropDownList ddlEstadoAnalisis = (DropDownList)item.FindControl("ddlEstadoAnalisis");
                Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                if (ddlEstadoAnalisis.SelectedValue == "SI")
                {
                    if (txtRespuesta.Trim() == "")
                    {
                        ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Registre respuesta');", true);
                        ddlEstadoAnalisis.SelectedValue = "NO";
                        return;
                    }
                    p.estadoAprobado = "APROBADO";
                    p.estadoProceso = 6;
                }
                else
                {
                    p.estadoAprobado = "Pendiente Aprobación";
                    p.estadoProceso = 7;
                }
                p.observacionCoordinador = txtRespuesta;

                db.SaveChanges();
            }
        }

        protected void RadGrid2_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            if (e.CommandName == "Editar")
            {
                string txtRespuesta = (item.FindControl("txtRespuesta") as TextBox).Text;
                DropDownList ddlReenviar = (DropDownList)item.FindControl("ddlEstadoAnalisis");
                DropDownList ddlEstadoServicio = (DropDownList)item.FindControl("ddlEstadoServicio");
                Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                if (ddlEstadoServicio.SelectedValue == "SI")
                {
                    p.estadoAprobado = "NEGADO";
                    p.estadoEliminado = "SI";

                }
                else
                {
                    if (ddlReenviar.SelectedValue == "SI")
                    {
                        p.estadoAprobado = "Pendiente Aprobación";
                        p.estadoEliminado = "NO";
                    }
                }
                db.SaveChanges();
            }
        }
    }
}
