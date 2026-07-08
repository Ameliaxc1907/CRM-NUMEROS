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
    public partial class InicioCoordinadorGestion : System.Web.UI.Page
    {
        private const string EstadoPendienteAprobacion = "Pendiente Aprobación";
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack== false)
            {
                CargaGrid();
            }
        }
        void CargaGrid()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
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
                DataTable dt = new DataTable();
                DataTable dtEfectivo = sql.EjecutarConsulta("SELECT GTCLIENTESSERVICIOS.SEC AS COD,  VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,isnull((select descripcion from gtCONDICIONES where idCondicion = condicionesPago),'') AS CONDICIONESPAGO, acuerdoPago,observacionCoordinador,estadoAprobado,"
                       + " isnull((select descripcion from gtestadoProceso where idEstadoProc = estadoProceso),'') AS estadoProceso FROM     GTCLIENTESSERVICIOS INNER JOIN"
                       + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                       + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente INNER JOIN "
                       + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec where condicionesPago = '1'", null).Tables[0];// WHERE idCliente = " + lblIdCliente.Text + "", null).Tables[0];
                rdgEfectivo.DataSource = dtEfectivo;
                rdgEfectivo.DataBind();
                for (int i = 0; i < rdgEfectivo.Items.Count; i++)
                {
                    string estadoAprobado = rdgEfectivo.Items[i]["estadoAprobado"].Text;

                    DropDownList ddlEstadoServicio = (DropDownList)rdgEfectivo.Items[i].FindControl("ddlEstadoServicio");
                    SeleccionaEstadoAprobacion(ddlEstadoServicio, estadoAprobado);
                }
               
                DataTable dtNovedades = sql.EjecutarConsulta("SELECT  isnull((select descripcion from gtestadoproceso where idEstadoProc = ESTADOPROCESO),'') as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,OBSERVACIONANALISIS AS OBSERVACION, CONVERT(varchar,FECHAOBSANALISIS,103) AS FECHA"
                       + " FROM     GTCLIENTESSERVICIOS INNER JOIN"
                       + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                       + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente INNER JOIN "
                       + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec where ESTADOPROCESO = 2 and OBSERVACIONANALISIS <> ''", null).Tables[0];// WHERE idCliente = " + lblIdCliente.Text + "", null).Tables[0];
                RadGrid1.DataSource = dtNovedades;
                RadGrid1.DataBind();



                DataTable dtAprobaciones = sql.EjecutarConsulta("SELECT GTCLIENTESSERVICIOS.SEC AS COD,  VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,isnull((select descripcion from gtCONDICIONES where idCondicion = condicionesPago),'') AS CONDICIONESPAGO, acuerdoPago,observacionCoordinador,estadoAprobado"
                       + " FROM     GTCLIENTESSERVICIOS INNER JOIN"
                       + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                       + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente INNER JOIN "
                       + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec where ESTADOAPROBADO IN ('PENDIENTE','Pendiente Aprobación')", null).Tables[0];// WHERE idCliente = " + lblIdCliente.Text + "", null).Tables[0];
                RadGrid2.DataSource = dtAprobaciones;
                RadGrid2.DataBind();
                for (int i = 0; i < RadGrid2.Items.Count; i++)
                {
                    string estadoAprobado = RadGrid2.Items[i]["estadoAprobado"].Text;

                    DropDownList ddlEstadoServicio = (DropDownList)RadGrid2.Items[i].FindControl("ddlEstadoServicio");
                    SeleccionaEstadoAprobacion(ddlEstadoServicio, estadoAprobado);
                }
                CargarDashboardGestion(dtEfectivo, dtNovedades, dtAprobaciones);

            }
        }
        void CargarDashboardGestion(DataTable efectivo, DataTable novedades, DataTable aprobaciones)
        {
            int totalEfectivo = efectivo == null ? 0 : efectivo.Rows.Count;
            int totalNovedades = novedades == null ? 0 : novedades.Rows.Count;
            int totalAprobaciones = aprobaciones == null ? 0 : aprobaciones.Rows.Count;

            DataTable tipos = new DataTable();
            tipos.Columns.Add("Tipo", typeof(string));
            tipos.Columns.Add("Total", typeof(int));
            tipos.Rows.Add("Efectivo", totalEfectivo);
            tipos.Rows.Add("Novedades", totalNovedades);
            tipos.Rows.Add("Aprobaciones", totalAprobaciones);

            Dictionary<string, int> cargaVendedor = new Dictionary<string, int>();
            AgregarCargaDesdeTabla(cargaVendedor, efectivo);
            AgregarCargaDesdeTabla(cargaVendedor, novedades);
            AgregarCargaDesdeTabla(cargaVendedor, aprobaciones);

            DataTable vendedores = new DataTable();
            vendedores.Columns.Add("Vendedor", typeof(string));
            vendedores.Columns.Add("Total", typeof(int));
            foreach (KeyValuePair<string, int> item in cargaVendedor.OrderByDescending(a => a.Value).Take(8))
            {
                vendedores.Rows.Add(item.Key, item.Value);
            }

            chartGestionTipo.DataSource = tipos;
            chartGestionTipo.DataBind();
            chartGestionVendedor.DataSource = vendedores;
            chartGestionVendedor.DataBind();

            lblGestionEfectivo.Text = totalEfectivo.ToString();
            lblGestionNovedades.Text = totalNovedades.ToString();
            lblGestionAprobaciones.Text = totalAprobaciones.ToString();
            lblGestionTotal.Text = (totalEfectivo + totalNovedades + totalAprobaciones).ToString();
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
        protected void RadGrid2_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            if (e.CommandName == "Editar")
            {
                string txtMotivoNegado = (item.FindControl("txtMotivoNegado") as TextBox).Text;
                DropDownList ddlEstadoServicio = (DropDownList)item.FindControl("ddlEstadoServicio");
                Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.estadoAprobado = ddlEstadoServicio.SelectedValue;
                p.observacionCoordinador = txtMotivoNegado;
                if (p.estadoAprobado == "APROBADO")
                {
                    enrutarVentaAprobada(db, p);
                }
                db.SaveChanges();
                CargaGrid();
            }
        }
        void enrutarVentaAprobada(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS venta)
        {
            int idServicio = v.validaNumInt(venta.idServicio.ToString());
            Datos.GTSERVICIOS servicio = db.GTSERVICIOS.FirstOrDefault(a => a.idServicio == idServicio);
            if (servicio != null && servicio.devolucion == true)
            {
                venta.estadoProceso = 1;
            }
            else if (venta.estadoProceso.GetValueOrDefault() == 0 || venta.estadoProceso.GetValueOrDefault() == 1)
            {
                venta.estadoProceso = 2;
            }
            if (venta.vendido == null)
            {
                venta.vendido = false;
            }
        }

        string NormalizaEstadoAprobacion(string estadoAprobado)
        {
            if (estadoAprobado == "PENDIENTE")
            {
                return EstadoPendienteAprobacion;
            }
            return estadoAprobado;
        }

        void SeleccionaEstadoAprobacion(DropDownList ddlEstadoServicio, string estadoAprobado)
        {
            string estado = NormalizaEstadoAprobacion(estadoAprobado);
            if (ddlEstadoServicio.Items.FindByValue(estado) != null)
            {
                ddlEstadoServicio.SelectedValue = estado;
            }
        }

    }
}
