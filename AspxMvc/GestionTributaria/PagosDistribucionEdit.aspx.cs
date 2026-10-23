using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class PagosDistribucionEdit : System.Web.UI.Page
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
                    //cargaGrid();
                }
                catch
                {

                }

            }
        }
        void cargaGrid()
        {
            if (txtNombreC.Entries.Count == 0)
            {
                rdgPagos.DataSource = new DataTable();
                rdgPagos.DataBind();
                return;
            }

            string consulta = "";
            DataTable dt;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            consulta = "SELECT GTPAGOSERVICIOS.sec, GTPAGOSERVICIOS.idMovimiento, GTPAGOSERVICIOS.idServicio, "
                + "CONVERT(varchar,GTPAGOS.fecha,103) as Fecha, GTPAGOS.nombre as Nombre, GTPAGOS.valor as ValorPago, "
                + "isnull(GTPAGOS.valor,0) - isnull((SELECT SUM(pago) FROM GTPAGOSERVICIOS psPago WHERE psPago.idMovimiento = GTPAGOS.sec and isnull(psPago.estado,'') <> 'ELIMINADO'),0) as SaldoPago, "
                + "GTPAGOS.numComprobante, GTCLIENTESSERVICIOS.proceso, GTSERVICIOS.descripcion AS SERVICIO, GTCLIENTESSERVICIOS.Detalle AS DetalleServicio, "
                + "isnull(GTCLIENTESSERVICIOS.total,0) - isnull(GTCLIENTESSERVICIOS.anticipo,0) - isnull((SELECT SUM(pago) FROM GTPAGOSERVICIOS psServ WHERE psServ.idServicio = GTCLIENTESSERVICIOS.sec and isnull(psServ.estado,'') <> 'ELIMINADO'),0) as SaldoServicio, "
                + "GTPAGOSERVICIOS.pago AS PagoAsignado "
                + "FROM GTPAGOSERVICIOS INNER JOIN GTPAGOS ON GTPAGOSERVICIOS.idMovimiento = GTPAGOS.sec "
                + "LEFT OUTER JOIN GTCLIENTESSERVICIOS ON GTPAGOSERVICIOS.idServicio = GTCLIENTESSERVICIOS.sec "
                + "LEFT OUTER JOIN GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio "
                + "WHERE GTPAGOSERVICIOS.idCliente = @IdCliente and isnull(GTPAGOSERVICIOS.estado,'') <> 'ELIMINADO' "
                + "ORDER BY GTPAGOS.fecha DESC, GTPAGOSERVICIOS.sec DESC";
            dt = ejecutarConsultaTabla(sql, consulta, new[] { new SqlParameter("@IdCliente", v.validaNumInt(txtNombreC.Entries[0].Value)) });
            rdgPagos.DataSource = dt;
            rdgPagos.DataBind();
        }

        protected void rdgPagos_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {
            if (e.CommandName != "Eliminar" && e.CommandName != "Actualizar")
                return;

            Telerik.Web.UI.GridDataItem item = e.Item as Telerik.Web.UI.GridDataItem;
            if (item == null)
                return;

            int idUser = v.validaNumInt(Session["userId"].ToString());
            int id = v.validaNumInt(item.GetDataKeyValue("sec").ToString());
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var asignacion = db.GTPAGOSERVICIOS.SingleOrDefault(a => a.sec == id && (a.estado == null || a.estado != "ELIMINADO"));
                if (asignacion == null)
                {
                    cargaGrid();
                    return;
                }

                int? idServicio = asignacion.idServicio;

                if (e.CommandName == "Eliminar")
                {
                    asignacion.estado = "ELIMINADO";
                    asignacion.idUser = idUser;
                }
                else
                {
                    TextBox txtPagoAsignado = item.FindControl("txtPagoAsignado") as TextBox;
                    decimal nuevoPago = txtPagoAsignado == null ? 0m : v.validaNum(txtPagoAsignado.Text);
                    decimal pagoActual = asignacion.pago ?? 0m;

                    if (nuevoPago <= 0)
                    {
                        ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese un valor asignado mayor a cero.');", true);
                        return;
                    }

                    decimal maxPago = pagoActual + obtenerSaldoPago(db, asignacion.idMovimiento ?? 0);
                    decimal maxServicio = pagoActual + obtenerSaldoServicio(db, asignacion.idServicio ?? 0);

                    if (nuevoPago > maxPago)
                    {
                        ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('El valor asignado supera el saldo disponible del pago.');", true);
                        return;
                    }

                    if (nuevoPago > maxServicio)
                    {
                        ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('El valor asignado supera el saldo disponible del servicio.');", true);
                        return;
                    }

                    asignacion.pago = nuevoPago;
                    asignacion.idUser = idUser;
                }

                db.SaveChanges();

                if (idServicio.HasValue)
                {
                    var servicio = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idServicio.Value);
                    actualizarEstadoServicio(db, servicio, idServicio.Value);
                }

                db.SaveChanges();
            }
            cargaGrid();
        }

        protected void RadGrid1_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {

        }

        protected void Button1_Click(object sender, EventArgs e)
        {
            //if (validaValoresPagos() == false)
            //{
            //    return;
            //}
            if (validaValoresServicios() == false)
            {
                return;
            }
            //if (sumaSaldo != sumaPagos)
            //{
            //    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('El total a pagar no concuerda con el valor pagado, la diferencia de valores es: " + (sumaPagos - sumaSaldo) + "');", true);
            //    return;

            //}

            for (int i = 0; i < rdgPagos.Items.Count; i++)
            {
                if (rdgPagos.Items[i].Selected == true)
                {
                    //decimal valor = 0;
                    decimal pago = 0;
                    int idPago = v.validaNumInt(rdgPagos.Items[i]["sec"].Text);
                    //string codigo = rdgPagos.Items[i]["codigo"].Text;
                    //valor = v.validaNum(rdgPagos.Items[i]["Valor"].Text);
                    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                    using (var tx = db.Database.BeginTransaction())
                    {
                        pago = obtenerSaldoPago(db, idPago);
                        if (pago <= 0)
                            continue;

                        if (pago < sumaSaldo)
                        {
                            ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Revise los Servicios, los pagos no pueden superar el valor del saldo');", true);
                            return;
                        }
                        for (int j = 0; j < RadGrid1.Items.Count; j++)
                        {
                            decimal valorSer = 0;
                            decimal pagoSer = 0;
                            int idServCli = v.validaNumInt(RadGrid1.Items[j]["COD"].Text);
                            int codcliente = v.validaNumInt(RadGrid1.Items[j]["codcliente"].Text);
                            string proceso = RadGrid1.Items[j]["proceso"].Text;
                            valorSer = v.validaNum(RadGrid1.Items[j]["saldo"].Text);
                            pagoSer = v.validaNum(((TextBox)RadGrid1.Items[j].FindControl("txtPagoGrd")).Text);
                            string detalle = "Asignacion cobranza";
                            int idUSer = v.validaNumInt(Session["userId"].ToString());
                            if (pagoSer > 0)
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
                                if (pagoSer > saldoServicio)
                                {
                                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Revise los Servicios, no puede haber un pago mayor al saldo actual del servicio');", true);
                                    return;
                                }

                                Datos.GTPAGOSERVICIOS ps = new Datos.GTPAGOSERVICIOS();
                                ps.detalle = detalle;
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

                                var ser = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idServCli);
                                actualizarEstadoServicio(db, ser, idServCli);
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
                        cargaGrid();
                        cargaGridPagados();
                    }
                }
            }
        }
        //Boolean validaValoresPagos()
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
            if (rdgPagos.SelectedItems.Count == 1)
            {
                for (int i = 0; i < RadGrid1.Items.Count; i++)
                {
                    decimal valor = 0;
                    decimal pago = 0;
                    valor = v.validaNum(RadGrid1.Items[i]["saldo"].Text);
                    pago = v.validaNum(((TextBox)RadGrid1.Items[i].FindControl("txtPagoGrd")).Text);
                    if (pago > valor)
                    {
                        ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Revise los Servicios, no puede haber un pago mayor a su saldo');", true);
                        return false;
                    }
                    sumaSaldo += pago;
                }

                if (sumaSaldo <= 0)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese un valor en Asignar ahora para al menos un servicio.');", true);
                    return false;
                }
            }
            else
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione un solo pago realizado.');", true);
                return false;
            }
            return true;
        }

        protected void txtNombreC_EntryAdded(object sender, Telerik.Web.UI.AutoCompleteEntryEventArgs e)
        {
            cargaGrid();
        }
        void cargaGridPagados()
        {
            DataTable dt;
            string cond2 = "";
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            if (txtNombreC.Entries.Count > 0)
            {                    
                cond2 = " and GTCLIENTESSERVICIOS.idCLiente = @IdCliente";
            }

            dt = ejecutarConsultaTabla(sql, "SELECT  proceso as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, codcliente, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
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
             + "),0) > 0 " + cond2 + " order by GTCLIENTESSERVICIOS.anio,GTCLIENTESSERVICIOS.mes",
             txtNombreC.Entries.Count > 0 ? new[] { new SqlParameter("@IdCliente", v.validaNumInt(txtNombreC.Entries[0].Value)) } : null);
            RadGrid1.DataSource = dt;
            RadGrid1.DataBind();
            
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

        void actualizarEstadoServicio(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS servicio, int idServicio)
        {
            VentasFlujoService.ActualizarEstadoPago(db, idServicio);
        }

        DataTable ejecutarConsultaTabla(Clases.sqlMetodos sql, string consulta, SqlParameter[] parametros)
        {
            DataSet ds = sql.EjecutarConsulta(consulta, parametros);
            if (ds == null || ds.Tables.Count == 0)
                return new DataTable();

            return ds.Tables[0];
        }

        protected void Button2_Click(object sender, EventArgs e)
        {
            rdgPagos.DataSource = new DataTable();
            rdgPagos.DataBind();
            txtNombreC.Entries.Clear();
        }
    }
}
