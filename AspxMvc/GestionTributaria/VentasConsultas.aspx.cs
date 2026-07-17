using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class VentasConsultas : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();

        bool esAdministrador()
        {
            return Session["tipouser"] != null && Session["tipouser"].ToString() == "1";
        }

        void configurarAccionesGrid()
        {
            if (RadGrid1.MasterTableView.GetColumn("DesactivarVenta") != null)
                RadGrid1.MasterTableView.GetColumn("DesactivarVenta").Visible = esAdministrador();
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Page.IsPostBack == false)
            {
                if (Session["userName"] == null)
                    Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                cargaServicios();
                cargaAsesor();
                cargaPuntoVenta();
            }
            configurarAccionesGrid();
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
            cargaGrid();
        }
        string obtenerOrdenConsulta()
        {
            List<string> ordenes = new List<string>();

            if (!string.IsNullOrWhiteSpace(ddlOrdenClienteVentas.SelectedValue))
                ordenes.Add("CLIENTES.nombreRazonSocial " + ddlOrdenClienteVentas.SelectedValue);

            if (!string.IsNullOrWhiteSpace(ddlOrdenRegistroVentas.SelectedValue))
                ordenes.Add("GTCLIENTESSERVICIOS.fechaRegistro " + ddlOrdenRegistroVentas.SelectedValue);

            if (!string.IsNullOrWhiteSpace(ddlOrdenTotalVentas.SelectedValue))
                ordenes.Add("total " + ddlOrdenTotalVentas.SelectedValue);

            if (ordenes.Count == 0)
                ordenes.Add("GTCLIENTESSERVICIOS.fechaRegistro desc");

            return string.Join(", ", ordenes);
        }
        void cargaGrid()
        {
            string cond = "";
            List<SqlParameter> parametros = new List<SqlParameter>();
            if (txtNombreC.Entries.Count > 0)
            {
                AutoCompleteBoxEntry clienteSeleccionado = txtNombreC.Entries[txtNombreC.Entries.Count - 1];
                string valorCliente = (clienteSeleccionado.Value ?? string.Empty).Trim();
                string nombreCliente = (clienteSeleccionado.Text ?? string.Empty).Trim();
                int idCliente = v.validaNumInt(valorCliente);

                if (idCliente > 0)
                {
                    cond += " and CLIENTES.codCliente = @codCliente";
                    parametros.Add(new SqlParameter("@codCliente", idCliente));
                }
                else if (!string.IsNullOrWhiteSpace(nombreCliente))
                {
                    cond += " and CLIENTES.nombreRazonSocial like @clienteNombre";
                    parametros.Add(new SqlParameter("@clienteNombre", "%" + nombreCliente + "%"));
                }
            }
            if (txtDesde.SelectedDate != null)
            {
                cond += " and GTCLIENTESSERVICIOS.fechaRegistro >= @fechaDesde";
                parametros.Add(new SqlParameter("@fechaDesde", Convert.ToDateTime(txtDesde.SelectedDate).Date));
            }
            if (txtHasta.SelectedDate != null)
            {
                cond += " and GTCLIENTESSERVICIOS.fechaRegistro < @fechaHasta";
                parametros.Add(new SqlParameter("@fechaHasta", Convert.ToDateTime(txtHasta.SelectedDate).Date.AddDays(1)));
            }

            if (ddlServicio.SelectedIndex > 0)
            {
                cond += " and GTCLIENTESSERVICIOS.idServicio = @idServicio";
                parametros.Add(new SqlParameter("@idServicio", v.validaNumInt(ddlServicio.SelectedValue)));
            }
            if (ddlPuntoVenta.SelectedIndex > 0)
            {
                cond += " and CLIENTES.origen = @idPuntoVenta";
                parametros.Add(new SqlParameter("@idPuntoVenta", v.validaNumInt(ddlPuntoVenta.SelectedValue)));
            }

            if (ddlAsesor.SelectedIndex > 0)
            {
                cond += " and GTCLIENTESSERVICIOS.idVendedor1 = @idAsesor";
                parametros.Add(new SqlParameter("@idAsesor", v.validaNumInt(ddlAsesor.SelectedValue)));
            }
            if (chkkNoContabilizadas.Checked == true)
            {
                cond += " and vendido = @vendido";
                parametros.Add(new SqlParameter("@vendido", chkkNoContabilizadas.Checked));
            }
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataSet ds = sql.EjecutarConsulta("SELECT  proceso as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, CLIENTES.codCliente as codcliente, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
                 + " ,GTCLIENTESSERVICIOS.anio + '  ' + isnull(GTCLIENTESSERVICIOS.mes,'') + '  ' + isnull(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + isnull(GTCLIENTESSERVICIOS.mesHasta,'') as tiempo,"
                 + " isnull(total,0) - isnull(anticipo,0) as Valor,isnull((SELECT   SUM(pago) AS Expr1 "
                 + "FROM GTPAGOSERVICIOS "
                 + "WHERE (idServicio = gtclientesServicios.sec) "
                 + "),0) AS Pagos_realizados, "
                 + "isnull(total,0) - isnull(anticipo,0) - isnull((SELECT   SUM(pago) AS Expr1 "
                 + "FROM GTPAGOSERVICIOS "
                 + "WHERE (idServicio = gtclientesServicios.sec) "
                 + "),0) AS Saldo ,valor as valorServicio, iva, total, 1 as cantidad,GTCLIENTESSERVICIOS.fechaRegistro as fechaIngreso,GTPUNTOVENTAPARAM.descripcion as origen FROM GTCLIENTESSERVICIOS left outer JOIN"
                 + " GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad left outer JOIN "
                 + " GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio left outer JOIN "
                 + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio left outer JOIN "
                 + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente left outer JOIN "
                 + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec LEFT OUTER JOIN"
                        + " GTPUNTOVENTAPARAM ON GTPUNTOVENTAPARAM.idPuntoVenta = CLIENTES.origen WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' " + cond 
                        + " order by " + obtenerOrdenConsulta(), parametros.Count == 0 ? null : parametros.ToArray());

            DataTable dt = (ds != null && ds.Tables.Count > 0) ? ds.Tables[0] : new DataTable();
            RadGrid1.DataSource = dt;
            RadGrid1.DataBind();
            configurarAccionesGrid();

            if (ds == null)
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('No fue posible consultar las ventas con los filtros seleccionados.');", true);
        }

        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (e.CommandName != "DesactivarVenta" || !esAdministrador() || !(e.Item is GridDataItem))
                return;

            int cod = 0;
            int.TryParse(((GridDataItem)e.Item)["COD"].Text, out cod);
            if (cod <= 0)
                return;

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            sql.EjecutarComando("update GTCLIENTESSERVICIOS set estado = 'ELIMINADO' where sec = " + cod, null);
            cargaGrid();
            ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('VENTA DESACTIVADA');", true);
        }
    }
}
