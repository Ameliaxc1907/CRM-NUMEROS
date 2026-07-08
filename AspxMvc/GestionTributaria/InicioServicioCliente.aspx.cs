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
    public partial class InicioServicioCliente : System.Web.UI.Page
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
                DataTable dtNovedades = sql.EjecutarConsulta("SELECT GTCLIENTESSERVICIOS.SEC AS COD, isnull((select descripcion from gtestadoproceso where idEstadoProc = ESTADOPROCESO),'') as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,OBSERVACIONANALISIS AS OBSERVACION, CONVERT(varchar,FECHAOBSANALISIS,103) AS FECHA"
                       + " FROM     GTCLIENTESSERVICIOS INNER JOIN"
                       + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                       + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente INNER JOIN "
                       + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec where ESTADOPROCESO = 2 and OBSERVACIONANALISIS <> ''", null).Tables[0];// WHERE idCliente = " + lblIdCliente.Text + "", null).Tables[0];
                RadGrid1.DataSource = dtNovedades;
                RadGrid1.DataBind();


                DataTable dtPeriodicas = sql.EjecutarConsulta("SELECT GTCLIENTESSERVICIOS.SEC AS COD,  VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,isnull((select descripcion from gtCONDICIONES where idCondicion = condicionesPago),'') AS CONDICIONESPAGO, acuerdoPago,observacionCoordinador as OBSERVACION,GTCLIENTESSERVICIOS.estadoEliminado as estado"
                     + " FROM     GTCLIENTESSERVICIOS INNER JOIN"
                     + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                     + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente INNER JOIN "
                     + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec where ESTADOAPROBADO = 'APROBADO' AND IDSERVICIOTIPO = 2", null).Tables[0];// WHERE idCliente = " + lblIdCliente.Text + "", null).Tables[0];
                RadGrid2.DataSource = dtPeriodicas;
                RadGrid2.DataBind();
                CargarDashboardServicio(dtNovedades, dtPeriodicas);
                //for (int i = 0; i < RadGrid2.Items.Count; i++)
                //{
                //    string estadoAprobado = RadGrid2.Items[i]["estado"].Text;
                //    DropDownList ddlEstadoServicio = (DropDownList)RadGrid2.Items[i].FindControl("ddlEstadoServicio");
                //    ddlEstadoServicio.SelectedValue = estadoAprobado;
                //}
            }
        }

        void CargarDashboardServicio(DataTable novedades, DataTable periodicas)
        {
            int totalNovedades = novedades == null ? 0 : novedades.Rows.Count;
            int totalPeriodicas = periodicas == null ? 0 : periodicas.Rows.Count;

            DataTable tipos = new DataTable();
            tipos.Columns.Add("Tipo", typeof(string));
            tipos.Columns.Add("Total", typeof(int));
            tipos.Rows.Add("Novedades", totalNovedades);
            tipos.Rows.Add("Ventas periódicas", totalPeriodicas);

            Dictionary<string, int> cargaVendedor = new Dictionary<string, int>();
            AgregarCargaDesdeTabla(cargaVendedor, novedades);
            AgregarCargaDesdeTabla(cargaVendedor, periodicas);

            DataTable vendedores = new DataTable();
            vendedores.Columns.Add("Vendedor", typeof(string));
            vendedores.Columns.Add("Total", typeof(int));

            string mayorResponsable = "-";
            int mayorTotal = 0;
            foreach (KeyValuePair<string, int> item in cargaVendedor.OrderByDescending(a => a.Value).Take(8))
            {
                if (mayorTotal == 0)
                {
                    mayorResponsable = item.Key;
                    mayorTotal = item.Value;
                }
                vendedores.Rows.Add(item.Key, item.Value);
            }

            chartSvcTipo.DataSource = tipos;
            chartSvcTipo.DataBind();
            chartSvcVendedor.DataSource = vendedores;
            chartSvcVendedor.DataBind();

            lblSvcNovedades.Text = totalNovedades.ToString();
            lblSvcPeriodicas.Text = totalPeriodicas.ToString();
            lblSvcTotal.Text = (totalNovedades + totalPeriodicas).ToString();
            lblSvcMayorResponsable.Text = mayorResponsable;
            lblSvcMayorDetalle.Text = mayorTotal + " casos";
        }

        void AgregarCargaDesdeTabla(Dictionary<string, int> cargaVendedor, DataTable tabla)
        {
            if (tabla == null || !tabla.Columns.Contains("VENDEDOR"))
            {
                return;
            }

            foreach (DataRow row in tabla.Rows)
            {
                string vendedor = row["VENDEDOR"].ToString();
                if (string.IsNullOrWhiteSpace(vendedor))
                {
                    vendedor = "Sin asignar";
                }

                if (!cargaVendedor.ContainsKey(vendedor))
                {
                    cargaVendedor[vendedor] = 0;
                }

                cargaVendedor[vendedor]++;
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
                    p.estadoAprobado = "ELIMINADO";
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
