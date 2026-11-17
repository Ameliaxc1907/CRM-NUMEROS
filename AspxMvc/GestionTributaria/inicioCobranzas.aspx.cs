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
    public partial class inicioCobranzas : System.Web.UI.Page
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
                DataTable dtNovedades = ObtenerNovedades(sql);
                RadGrid1.DataSource = dtNovedades;
                RadGrid1.DataBind();


                DataTable dtPeriodicas = ObtenerPeriodicas(sql);
                RadGrid2.DataSource = dtPeriodicas;
                RadGrid2.DataBind();
                CargarDashboardCobranzas(dtNovedades, dtPeriodicas);

            }
        }

        DataTable ObtenerNovedades(Clases.sqlMetodos sql)
        {
            return sql.EjecutarConsulta("SELECT  GTCLIENTESSERVICIOS.SEC AS COD, isnull((select descripcion from gtestadoproceso where idEstadoProc = ESTADOPROCESO),'') as PROCESO,COALESCE(VENDEDOR.nombre, UsuarioVendedor.usu_nombre, '') AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,OBSERVACIONANALISIS AS OBSERVACION, CONVERT(varchar,FECHAOBSANALISIS,103) AS FECHA"
                   + " FROM     GTCLIENTESSERVICIOS INNER JOIN"
                   + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                   + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente LEFT OUTER JOIN "
                   + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec OR GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.idUsuario LEFT OUTER JOIN Usuario UsuarioVendedor ON GTCLIENTESSERVICIOS.idVendedor1 = UsuarioVendedor.usu_secuencial where ESTADOAPROBADO IN ('PENDIENTE','Pendiente Aprobación')", null).Tables[0];
        }

        DataTable ObtenerPeriodicas(Clases.sqlMetodos sql)
        {
            return sql.EjecutarConsulta("SELECT GTCLIENTESSERVICIOS.SEC AS COD,  COALESCE(VENDEDOR.nombre, UsuarioVendedor.usu_nombre, '') AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,isnull((select descripcion from gtCONDICIONES where idCondicion = condicionesPago),'') AS CONDICIONESPAGO, acuerdoPago,observacionCoordinador as OBSERVACION,GTCLIENTESSERVICIOS.estadoEliminado as estado"
                 + " FROM     GTCLIENTESSERVICIOS INNER JOIN"
                 + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                 + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente LEFT OUTER JOIN "
                 + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec OR GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.idUsuario LEFT OUTER JOIN Usuario UsuarioVendedor ON GTCLIENTESSERVICIOS.idVendedor1 = UsuarioVendedor.usu_secuencial where ESTADOAPROBADO = 'APROBADO' AND IDSERVICIOTIPO = 2", null).Tables[0];
        }

        void CargarDashboardCobranzas(DataTable novedades, DataTable periodicas)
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

            chartCobranzaTipo.DataSource = tipos;
            chartCobranzaTipo.DataBind();
            chartCobranzaVendedor.DataSource = vendedores;
            chartCobranzaVendedor.DataBind();

            lblCobNovedades.Text = totalNovedades.ToString();
            lblCobPeriodicas.Text = totalPeriodicas.ToString();
            lblCobTotal.Text = (totalNovedades + totalPeriodicas).ToString();
            lblCobMayorResponsable.Text = mayorResponsable;
            lblCobMayorDetalle.Text = mayorTotal + " casos";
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

        protected void RadGrid1_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            RadGrid1.DataSource = ObtenerNovedades(sql);
        }

        protected void RadGrid2_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            RadGrid2.DataSource = ObtenerPeriodicas(sql);
        }

        protected void RadGrid1_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {
            if (e.CommandName != "Editar")
            {
                return;
            }

            GridDataItem item = e.Item as GridDataItem;
            if (item == null)
            {
                return;
            }

            int cod = v.validaNumInt(item["COD"].Text);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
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
            if (e.CommandName != "Editar")
            {
                return;
            }

            GridDataItem item = e.Item as GridDataItem;
            if (item == null)
            {
                return;
            }

            int cod = v.validaNumInt(item["COD"].Text);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string txtRespuesta = (item.FindControl("txtRespuesta") as TextBox).Text;
                DropDownList ddlReenviar = (DropDownList)item.FindControl("ddlEstadoAnalisis");
                DropDownList ddlEstadoServicio = (DropDownList)item.FindControl("ddlEstadoServicio");
                Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                if (ddlEstadoServicio.SelectedValue == "SI")
                {
                    int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"] ?? string.Empty));
                    string mensajeBloqueo;
                    if (!BajaServicioAutorizacionService.ValidarBajaDirectaEnRuta(cod, usuarioId, "inicioCobranzas", out mensajeBloqueo))
                    {
                        ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgBajaBloqueada",
                            "alert('" + HttpUtility.JavaScriptStringEncode(mensajeBloqueo) + "');", true);
                        return;
                    }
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
