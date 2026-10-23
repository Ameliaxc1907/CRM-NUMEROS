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
    public partial class PagosDistribucion : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        decimal sumaPagos = 0;
        decimal sumaSaldo = 0;
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                try
                {
                    //int idCLi = v.validaNumInt(Request.QueryString["idCLi"]);
                    //using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                    //{
                    //    var a = db.CLIENTES.Single(b => b.codCliente == idCLi);
                    //    txtNombreC.Entries.Insert(0, new Telerik.Web.UI.AutoCompleteBoxEntry(a.nombreRazonSocial, idCLi.ToString()));
                    //}
                    cargaGrid();
                }
                catch
                {

                }

            }
        }
        void cargaGrid()
        {

            string consulta = "";
            DataTable dt;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string cond = "";
            if (txtNombrePago.Entries.Count > 0)
            {
                string nombre = txtNombrePago.Entries[0].Text.Replace("'", "''");
                cond = " and nombre = '" + nombre + "'";
            }
            consulta = "select sec, idCliente, valor, codigo, nombre, origen, numComprobante, tipo, CONVERT(varchar,fecha,103) as fecha, ";
            consulta += "isnull((SELECT   SUM(pago) AS Expr1 ";
            consulta += "FROM GTPAGOSERVICIOS ";
            consulta += "WHERE (idMovimiento = GTPAGOS.sec and isnull(GTPAGOSERVICIOS.estado,'') <> 'ELIMINADO') ";
            consulta += "),0) AS Pagos_realizados, isnull(valor,0) - ";
            consulta += "isnull((SELECT    SUM(pago) AS Expr1 ";
            consulta += "FROM GTPAGOSERVICIOS AS gtpagosServicios_1 ";
            consulta += "WHERE        (idMovimiento=GTPAGOS.sec and isnull(gtpagosServicios_1.estado,'') <> 'ELIMINADO') ),0) AS Valor_disponible ";
            consulta += "from gtpagos WHERE isnull(GTPAGOS.estado,'') <> 'ELIMINADO' and isnull(valor,0) - ";
            consulta += "isnull((SELECT    SUM(pago) AS Expr1 ";
            consulta += "FROM GTPAGOSERVICIOS AS gtpagosServicios_1 ";
            consulta += "WHERE        (idMovimiento=GTPAGOS.sec and isnull(gtpagosServicios_1.estado,'') <> 'ELIMINADO') ),0) > 0 " + cond + " order by fecha desc";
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

        protected void rdgPagos_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {

        }

        protected void RadGrid1_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {

        }

        protected void Button1_Click(object sender, EventArgs e)
        {
            if (validaValoresServicios() == false)
            {
                return;
            }

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            int idPago = obtenerIdPagoSeleccionado();
            if (idPago <= 0)
                return;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                decimal pagoDisponible = obtenerSaldoPago(db, idPago);
                if (pagoDisponible <= 0)
                    return;

                decimal totalAplicado = 0m;

                if (pagoDisponible < sumaSaldo)
                {
                    sumaSaldo = pagoDisponible;
                }

                for (int j = 0; j < RadGrid1.Items.Count; j++)
                {
                    GridDataItem item = RadGrid1.Items[j] as GridDataItem;
                    if (item == null)
                        continue;

                    CheckBox chkServicio = item.FindControl("chkServicio") as CheckBox;
                    if (chkServicio == null || chkServicio.Checked == false)
                        continue;

                    int idServCli = v.validaNumInt(item["COD"].Text);
                    int codcliente = v.validaNumInt(item["codcliente"].Text);
                    string proceso = item["proceso"].Text;
                    decimal pagoSerIngresado = v.validaNum(((TextBox)item.FindControl("txtPagoGrd")).Text);
                    int idUSer = v.validaNumInt(Session["userId"].ToString());

                    if (pagoSerIngresado > 0)
                    {
                        try
                        {
                            DevolucionLiquidacionService.ExigirVentaSinRetencion((System.Data.SqlClient.SqlConnection)db.Database.Connection,
                                (System.Data.SqlClient.SqlTransaction)tx.UnderlyingTransaction, idServCli);
                        }
                        catch (InvalidOperationException ex)
                        {
                            ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox",
                                "alert('" + HttpUtility.JavaScriptStringEncode(ex.Message) + "');", true);
                            return;
                        }
                        decimal saldoServicio = obtenerSaldoServicio(db, idServCli);
                        decimal restantePago = pagoDisponible - totalAplicado;
                        decimal pagoSer = Math.Min(pagoSerIngresado, saldoServicio);
                        pagoSer = Math.Min(pagoSer, restantePago);
                        if (pagoSer <= 0)
                            continue;

                        Datos.GTPAGOSERVICIOS ps = new Datos.GTPAGOSERVICIOS();
                        ps.detalle = "Asignacion cobranza";
                        ps.fecha = DateTime.Today;
                        ps.idCliente = codcliente;
                        ps.idMovimiento = idPago;
                        ps.idServicio = idServCli;
                        ps.pago = pagoSer;
                        ps.proceso = proceso;
                        ps.idUser = idUSer;
                        ps.estado = "ASIGNADO";
                        db.GTPAGOSERVICIOS.Add(ps);
                        db.SaveChanges();
                        totalAplicado += pagoSer;

                        var ser = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idServCli);
                        actualizarEstadoServicio(db, ser, sql, idServCli, pagoSer, idUSer);
                        db.SaveChanges();
                    }
                }
                try { tx.Commit(); }
                catch (Exception)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox",
                        "alert('Confirmación incierta. Revise los pagos y la venta antes de reintentar. No se restauran movimientos automáticamente.');", true);
                    return;
                }
            }
            cargaGrid();
            cargaGridPagados();
        }        //Boolean validaValoresPagos()
        //{
        //    int contValores = 0;
        //    for (int i = 0; i < rdgPagos.Items.Count; i++)
        //    {
        //        decimal valor = 0;
        //        decimal pago = 0;
        //        valor = v.validaNum(rdgPagos.Items[i]["Valor"].Text);
        //        pago = v.validaNum(((TextBox)rdgPagos.Items[i].FindControl("txtPagoGrd")).Text);
        //        if (pago > 0)
        //        {
        //            contValores += 1;
        //            if (contValores > 1)
        //            {
        //                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Solo puede registrar un pago a la vez');", true);
        //                return false;
        //            }

        //        }
        //        if (pago > valor)
        //        {
        //            ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Revise los pagos, no pueden ser superiores al valor');", true);
        //            return false;
        //        }
        //        sumaPagos += pago;

        //    }
        //    return true;
        //}
        Boolean validaValoresServicios()
        {
            sumaSaldo = 0;
            int pagosSeleccionados = contarPagosSeleccionados();
            int serviciosSeleccionados = 0;

            if (pagosSeleccionados == 1)
            {
                for (int i = 0; i < RadGrid1.Items.Count; i++)
                {
                    GridDataItem item = RadGrid1.Items[i] as GridDataItem;
                    if (item == null)
                        continue;

                    CheckBox chkServicio = item.FindControl("chkServicio") as CheckBox;
                    if (chkServicio == null || chkServicio.Checked == false)
                        continue;

                    serviciosSeleccionados += 1;
                    decimal valor = 0;
                    decimal pago = 0;
                    valor = v.validaNum(item["saldo"].Text);
                    pago = v.validaNum(((TextBox)item.FindControl("txtPagoGrd")).Text);
                    if (pago <= 0)
                    {
                        ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Cada servicio seleccionado debe tener un valor asignado mayor a cero.');", true);
                        return false;
                    }
                    sumaSaldo += Math.Min(pago, valor);
                }

                if (serviciosSeleccionados == 0)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione al menos un servicio del cliente.');", true);
                    return false;
                }

                if (sumaSaldo <= 0)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese un valor asignado en los servicios del cliente.');", true);
                    return false;
                }
            }
            else
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione un solo valor en pagos realizados.');", true);
                return false;
            }
            return true;
        }

        protected void txtNombreC_EntryAdded(object sender, Telerik.Web.UI.AutoCompleteEntryEventArgs e)
        {
            cargaGrid();
            cargaGridPagados();
        }
        protected void txtNombrePago_DataSourceSelect(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            string filtro = "%" + e.FilterString.Trim();
            filtro = filtro.Replace(" ", "%");
            filtro = filtro + "%";
            SqlDataSourcePagos.SelectCommand = "SELECT DISTINCT nombre FROM GTPAGOS WHERE isnull(estado,'') <> 'ELIMINADO' and isnull(nombre,'') <> '' and nombre like '" + filtro + "' ORDER BY nombre";
        }
        protected void txtNombrePago_EntryAdded(object sender, AutoCompleteEntryEventArgs e)
        {
            cargaGrid();
        }
        protected void txtNombrePago_EntryRemoved(object sender, AutoCompleteEntryEventArgs e)
        {
            cargaGrid();
        }
        void cargaGridPagados()
        {
            DataTable dt;
            //string cond = "";
            string cond2 = "";
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            if (txtNombreC.Entries.Count > 0)
            {
                //    cond = " where idCLiente = " + txtNombreC.Entries[0].Value + "";
                cond2 = " and idCLiente = " + txtNombreC.Entries[0].Value + "";
            }
            dt = sql.EjecutarConsulta("SELECT  proceso as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, codcliente, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
             + ",isnull((select descripcion from gtcondiciones where idCondicion = condicionesPago),'Sin tipo pago') as Metodo ,GTCLIENTESSERVICIOS.anio + '  ' + isnull(GTCLIENTESSERVICIOS.mes,'') + '  ' + isnull(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + isnull(GTCLIENTESSERVICIOS.mesHasta,'') as tiempo,"
             + " isnull(total,0) - isnull(anticipo,0) as Valor,isnull((SELECT   SUM(pago) AS Expr1 "
             + "FROM GTPAGOSERVICIOS "
             + "WHERE (idServicio = gtclientesServicios.sec and isnull(GTPAGOSERVICIOS.estado,'') <> 'ELIMINADO') "
             + "),0) AS Pagos_realizados, "
             + "isnull(total,0) - isnull(anticipo,0) - isnull((SELECT   SUM(pago) AS Expr1 "
             + "FROM GTPAGOSERVICIOS "
             + "WHERE (idServicio = gtclientesServicios.sec and isnull(GTPAGOSERVICIOS.estado,'') <> 'ELIMINADO') "
             + "),0) AS Saldo FROM     GTCLIENTESSERVICIOS left outer JOIN"
             + " GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad left outer JOIN "
             + " GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio left outer JOIN "
             + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio left outer JOIN "
             + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente left outer JOIN "
             + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec WHERE GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND isnull(total,0) - isnull(anticipo,0) - isnull((SELECT   SUM(pago) AS Expr1 "
             + "FROM GTPAGOSERVICIOS "
             + "WHERE (idServicio = gtclientesServicios.sec and isnull(GTPAGOSERVICIOS.estado,'') <> 'ELIMINADO') "
             + "),0) > 0 " + cond2 + " order by proceso", null).Tables[0];
            RadGrid1.DataSource = dt;
            RadGrid1.DataBind();
        }

        int contarPagosSeleccionados()
        {
            int total = 0;
            for (int i = 0; i < rdgPagos.Items.Count; i++)
            {
                GridDataItem item = rdgPagos.Items[i] as GridDataItem;
                if (item == null)
                    continue;

                CheckBox chkPago = item.FindControl("chkPago") as CheckBox;
                if (chkPago != null && chkPago.Checked)
                    total += 1;
            }
            return total;
        }

        int obtenerIdPagoSeleccionado()
        {
            for (int i = 0; i < rdgPagos.Items.Count; i++)
            {
                GridDataItem item = rdgPagos.Items[i] as GridDataItem;
                if (item == null)
                    continue;

                CheckBox chkPago = item.FindControl("chkPago") as CheckBox;
                if (chkPago != null && chkPago.Checked)
                    return v.validaNumInt(item["sec"].Text);
            }
            return 0;
        }

        decimal obtenerSaldoPago(Datos.DB_9AE444_facturacionAvEntities db, int idPago)
        {
            decimal valorPago = db.GTPAGOS.Where(a => a.sec == idPago).Select(a => (decimal?)a.valor).FirstOrDefault() ?? 0m;
            decimal asignado = db.GTPAGOSERVICIOS
                .Where(a => a.idMovimiento == idPago && (a.estado == null || a.estado != "ELIMINADO"))
                .Select(a => (decimal?)a.pago)
                .Sum() ?? 0m;
            return valorPago - asignado;
        }

        decimal obtenerSaldoServicio(Datos.DB_9AE444_facturacionAvEntities db, int idServicio)
        {
            var servicio = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idServicio);
            decimal valorServicio = (servicio.total ?? 0m) - (servicio.anticipo ?? 0m);
            decimal asignado = db.GTPAGOSERVICIOS
                .Where(a => a.idServicio == idServicio && (a.estado == null || a.estado != "ELIMINADO"))
                .Select(a => (decimal?)a.pago)
                .Sum() ?? 0m;
            return valorServicio - asignado;
        }

        void actualizarEstadoServicio(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS servicio, Clases.sqlMetodos sql, int idServicio, decimal pago, int idUser)
        {
            VentasFlujoService.ActualizarEstadoPago(db, idServicio);
        }
        protected void Button2_Click(object sender, EventArgs e)
        {
            RadGrid1.DataSource = new string[] { };
            RadGrid1.DataBind();
            txtNombreC.Entries.Clear();
            txtNombrePago.Entries.Clear();
            cargaGrid();
        }
    }
}

