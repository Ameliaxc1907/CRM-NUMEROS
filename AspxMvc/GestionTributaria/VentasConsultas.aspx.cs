using System;
using System.Data;
using System.Web.UI;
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
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            configurarAccionesGrid();
            if (!IsPostBack)
                cargaGrid();
        }

        private DataTable consultarVentas()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataSet resultado = sql.EjecutarConsulta(
                "SELECT proceso AS PROCESO, VENDEDOR.nombre AS VENDEDOR, " +
                "CONVERT(varchar, fechaVenta, 103) AS fechaVenta, " +
                "CONVERT(varchar, fechaEntrega, 103) AS fechaEntrega, " +
                "DATEDIFF(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS, " +
                "GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial AS CLIENTE, " +
                "CLIENTES.codCliente AS codcliente, GTSERVICIOS.descripcion AS SERVICIO, " +
                "DETALLE, ESPECIFICACIONES, OBSERVACION, gtserviciotipo.descripcion AS serviciotipo, " +
                "gtivaperiodicidad.descripcion AS periodicidad, ESTADOAPROBADO, " +
                "GTCLIENTESSERVICIOS.anio + '  ' + ISNULL(GTCLIENTESSERVICIOS.mes,'') + '  ' + " +
                "ISNULL(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + ISNULL(GTCLIENTESSERVICIOS.mesHasta,'') AS tiempo, " +
                "ISNULL(total,0) - ISNULL(anticipo,0) AS Valor, " +
                "ISNULL((SELECT SUM(pago) FROM GTPAGOSERVICIOS WHERE idServicio = GTCLIENTESSERVICIOS.sec),0) AS Pagos_realizados, " +
                "ISNULL(total,0) - ISNULL(anticipo,0) - " +
                "ISNULL((SELECT SUM(pago) FROM GTPAGOSERVICIOS WHERE idServicio = GTCLIENTESSERVICIOS.sec),0) AS Saldo, " +
                "valor AS valorServicio, iva, total, 1 AS cantidad, " +
                "GTCLIENTESSERVICIOS.fechaRegistro AS fechaIngreso, GTPUNTOVENTAPARAM.descripcion AS origen " +
                "FROM GTCLIENTESSERVICIOS " +
                "LEFT JOIN GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad " +
                "LEFT JOIN GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio " +
                "LEFT JOIN GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio " +
                "LEFT JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente " +
                "LEFT JOIN VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec " +
                "LEFT JOIN GTPUNTOVENTAPARAM ON GTPUNTOVENTAPARAM.idPuntoVenta = CLIENTES.origen " +
                "WHERE ISNULL(GTCLIENTESSERVICIOS.ESTADO,'') <> 'ELIMINADO' " +
                "AND ISNULL(GTCLIENTESSERVICIOS.ESTADO,'') <> 'COTIZACION' " +
                "ORDER BY GTCLIENTESSERVICIOS.fechaRegistro DESC, GTCLIENTESSERVICIOS.sec DESC",
                null);

            return resultado != null && resultado.Tables.Count > 0
                ? resultado.Tables[0]
                : new DataTable();
        }

        void cargaGrid()
        {
            RadGrid1.DataSource = consultarVentas();
            RadGrid1.DataBind();
            configurarAccionesGrid();
        }

        protected void RadGrid1_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            RadGrid1.DataSource = consultarVentas();
        }

        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (e.CommandName != "DesactivarVenta" || !esAdministrador() || !(e.Item is GridDataItem))
                return;

            int cod = v.validaNumInt(((GridDataItem)e.Item)["COD"].Text);
            if (cod <= 0)
                return;

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            sql.EjecutarComando(
                "UPDATE GTCLIENTESSERVICIOS SET estado = 'ELIMINADO' WHERE sec = " + cod,
                null);

            RadGrid1.Rebind();
            ScriptManager.RegisterClientScriptBlock(
                this,
                GetType(),
                "msgbox",
                "alert('VENTA DESACTIVADA');",
                true);
        }
    }
}
