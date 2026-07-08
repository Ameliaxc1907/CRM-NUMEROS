using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Shared;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;
namespace AspxMvc.GestionTributaria
{
    public partial class CompraAbonos : System.Web.UI.Page
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        private CrystalDecisions.CrystalReports.Engine.ReportDocument rptDoc = new CrystalDecisions.CrystalReports.Engine.ReportDocument();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack == false)
            {
                //int userId = int.Parse(Session["userId"].ToString());

                cargaBancos();
                cargaVendedores();
                cargaUsuarios();
                pnlRetencion.Visible = false;
            }
        }
        private void cargaBancos()
        {

            CbxBancos.DataTextField = "descripcion";
            CbxBancos.DataValueField = "codigo";
            CbxBancos.DataSource = db.ENTIDADESBANCARIAS.ToList();
            CbxBancos.DataBind();
            CbxBancos.Items.Insert(0, "Seleccione Banco");

        }
        private void cargaVendedores()
        {

            ddlVendedor.DataTextField = "nombre";
            ddlVendedor.DataValueField = "sec";
            ddlVendedor.DataSource = db.VENDEDOR.Where(a => a.estado == "S").ToList();
            ddlVendedor.DataBind();
            ddlVendedor.Items.Insert(0, "Seleccione Vendedor");
            ddlCobrador.DataTextField = "nombre";
            ddlCobrador.DataValueField = "sec";
            ddlCobrador.DataSource = db.VENDEDOR.Where(a => a.estado == "S").ToList();
            ddlCobrador.DataBind();
            ddlCobrador.Items.Insert(0, "Seleccione Cobrador");

        }
        private void cargaUsuarios()
        {

            ddlUsuario.DataTextField = "usu_nombre";
            ddlUsuario.DataValueField = "usu_secuencial";
            ddlUsuario.DataSource = db.Usuario.ToList();
            ddlUsuario.DataBind();
            ddlUsuario.Items.Insert(0, "Seleccione Usuario");

        }

        protected void Button1_Click(object sender, EventArgs e)
        {

            encerar();
            string consulta;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataSet ds = null;
            string condicion = "";
            string desde = "";
            string queryFiltro = "";
            string numFac = txtNumFactura.Text;
            int cont = numFac.Length;
            condicion = " where COMPRASFACTURA.estado = 'E'";// and tipopago = 'CREDITO'";
            if (ddlUsuario.SelectedIndex != 0)
            {
                condicion = " and idUsuario = " + ddlUsuario.SelectedValue + "";
            }
            if (txtDesde.SelectedDate.ToString().Trim() != "")
                try
                {
                    desde = Convert.ToDateTime(txtDesde.SelectedDate).ToString("yyyyMMdd 00:00:00");
                    condicion += " and fchautorizacion >= '" + desde + "'";
                    queryFiltro = "Registros obtenidos desde " + Convert.ToDateTime(txtDesde.SelectedDate).ToString("dd/MM/yyyy") + "";
                }
                catch
                {

                }

            if (txtHasta.SelectedDate.ToString().Trim() != "")
            {
                try
                {
                    string has = Convert.ToDateTime(txtHasta.SelectedDate).ToString("yyyyMMdd 23:59:59");
                    condicion += " and fchautorizacion <= '" + has + "'";
                    queryFiltro += " hasta " + Convert.ToDateTime(txtHasta.SelectedDate).ToString("dd/MM/yyyy") + "";
                }
                catch
                {

                }

            }

            if (txtNumFactura.Text.Trim() != "")
            {
                if (numFac.Length < 9)
                {
                    for (int i = 0; i < 9 - cont; i++)
                    {
                        numFac = "0" + numFac;
                    }
                }
                condicion += " and numFactura = '" + numFac + "'";
            }
            if (txtCliente.Text.Trim() != "")
                condicion += " and PROVEEDORES.nombre like '%" + txtCliente.Text + "%'";

            if (ddlEstado.SelectedValue != "0")
                condicion += " and autorizado = '" + ddlEstado.SelectedValue + "'";
            if (ddlVendedor.SelectedIndex != 0)
                condicion += " and COMPRASFACTURA.idVendedor = " + ddlVendedor.SelectedValue + "";
            if (ddlTipoDocumento.SelectedValue != "0")
                condicion += " and tipoDocumento = " + ddlTipoDocumento.SelectedValue + "";

            if (ddlPagados.SelectedValue == "1")
            {
                condicion += " and ISNULL(FACTURA.valorTotal - ISNULL";
                condicion += " ((SELECT SUM(valorTotal) AS Expr1";
                condicion += " FROM      comprasnotascredito AS comprasnotascredito_2";
                condicion += " WHERE(idDocModificado = FACTURA.codFactura)), 0) -";
                condicion += " (SELECT SUM(abono) AS Expr1";
                condicion += " FROM ABONOS AS ABONOS_1";
                condicion += " WHERE(codFactura = FACTURA.codFactura)), FACTURA.valorTotal - ISNULL";
                condicion += " ((SELECT SUM(valorTotal) AS Expr1";
                condicion += " FROM      comprasnotascredito AS comprasnotascredito_1";
                condicion += " WHERE(idDocModificado = FACTURA.codFactura)), 0))- isnull((SELECT SUM(valor) FROM COMPRASRETVALOR WHERE idCompra=COMPRASFACTURA.codFactura and estado is null),0) > 0";
            }
            if (ddlPagados.SelectedValue == "2")
            {
                condicion += " and ISNULL(FACTURA.valorTotal - ISNULL";
                condicion += " ((SELECT SUM(valorTotal) AS Expr1";
                condicion += " FROM      comprasnotascredito AS comprasnotascredito_2";
                condicion += " WHERE(idDocModificado = FACTURA.codFactura)), 0) -";
                condicion += " (SELECT SUM(abono) AS Expr1";
                condicion += " FROM ABONOS AS ABONOS_1";
                condicion += " WHERE(codFactura = FACTURA.codFactura)), FACTURA.valorTotal - ISNULL";
                condicion += " ((SELECT SUM(valorTotal) AS Expr1";
                condicion += " FROM      comprasnotascredito AS comprasnotascredito_1";
                condicion += " WHERE(idDocModificado = FACTURA.codFactura)), 0))- isnull((SELECT SUM(valor) FROM COMPRASRETVALOR WHERE idCompra=COMPRASFACTURA.codFactura and estado is null),0) = 0";
            }

            Session["filtro"] = queryFiltro;
            if (CheckBox1.Checked == false)
            {
                consulta = "SELECT COMPRASFACTURA.codFactura, PROVEEDORES.nombre as nombreRazonSocial,ruc,PROVEEDORES.direccion,telefono, COMPRASFACTURA.numFactura, COMPRASFACTURA.fchAutorizacion AS Fecha, COMPRASFACTURA.subtotal12 - ISNULL((select sum(subtotal12) from comprasnotascredito where codfactura = COMPRASFACTURA.codfactura),0) as subtotal12, COMPRASFACTURA.subtotal0 - ISNULL((select sum(subtotal0) from comprasnotascredito where idDocModificado  = COMPRASFACTURA.codfactura),0) as subtotal0, COMPRASFACTURA.descuentos, COMPRASFACTURA.iva - ISNULL((select sum(iva) from comprasnotascredito where idDocModificado  = COMPRASFACTURA.codfactura),0) as iva, ";
                consulta += " COMPRASFACTURA.subtotal- ISNULL((select sum(subtotal) from comprasnotascredito where idDocModificado  = COMPRASFACTURA.codfactura),0) as subtotal, COMPRASFACTURA.valorTotal - ISNULL((select sum(valorTotal) from comprasnotascredito where idDocModificado  = COMPRASFACTURA.codfactura),0) as valorTotal, COMPRASFACTURA.autorizado, COMPRASFACTURA.mensaje, COMPRASFACTURA.numAutorización, COMPRASFACTURA.fechaAutoSRI, ISNULL ";
                consulta += " ((SELECT SUM(abono) AS Expr1 ";
                consulta += " FROM COMPRASABONOS ";
                consulta += " WHERE(codFactura = COMPRASFACTURA.codFactura)), 0) AS abonos,isnull((SELECT SUM(valor) FROM COMPRASRETVALOR WHERE idCompra=COMPRASFACTURA.codFactura and estado is null),0) as Retencion, ISNULL(COMPRASFACTURA.valorTotal - ISNULL((select sum(valorTotal) from comprasnotascredito where idDocModificado  = COMPRASFACTURA.codfactura),0) - ";
                consulta += " (SELECT SUM(abono) AS Expr1 ";
                consulta += " FROM COMPRASABONOS AS ABONOS_1 ";
                consulta += " WHERE(codFactura = COMPRASFACTURA.codFactura)), COMPRASFACTURA.valorTotal - ISNULL((select sum(valorTotal) from comprasnotascredito where idDocModificado  = COMPRASFACTURA.codfactura),0)) - isnull((SELECT SUM(valor) FROM COMPRASRETVALOR WHERE idCompra=COMPRASFACTURA.codFactura and estado is null),0) AS saldo";
                consulta += " FROM COMPRASFACTURA INNER JOIN ";
                consulta += " PROVEEDORES ON COMPRASFACTURA.codClientes = PROVEEDORES.idProveedor";// LEFT OUTER JOIN ";
                consulta += condicion + " order by codFactura desc";
                Session["tipo"] = "total";
            }
            else
            {
                consulta = "SELECT COMPRASFACTURA.codFactura, PROVEEDORES.nombre as nombreRazonSocial,ruc,PROVEEDORES.direccion,telefono, COMPRASFACTURA.numFactura, COMPRASFACTURA.fchAutorizacion AS Fecha, COMPRASFACTURA.subtotal12 - ISNULL((select sum(subtotal12) from comprasnotascredito where idDocModificado = COMPRASFACTURA.codfactura),0) as subtotal12, COMPRASFACTURA.subtotal0 - ISNULL((select sum(subtotal0) from comprasnotascredito where idDocModificado  = COMPRASFACTURA.codfactura),0) as subtotal0, COMPRASFACTURA.descuentos, COMPRASFACTURA.iva - ISNULL((select sum(iva) from comprasnotascredito where idDocModificado  = COMPRASFACTURA.codfactura),0) as iva, ";
                consulta += " COMPRASFACTURA.subtotal- ISNULL((select sum(subtotal) from comprasnotascredito where idDocModificado  = COMPRASFACTURA.codfactura),0) as subtotal, COMPRASFACTURA.valorTotal - ISNULL((select sum(valorTotal) from comprasnotascredito where idDocModificado  = COMPRASFACTURA.codfactura),0) as valorTotal, COMPRASFACTURA.autorizado, COMPRASFACTURA.mensaje, COMPRASFACTURA.numAutorización, COMPRASFACTURA.fechaAutoSRI, ";
                consulta += " COMPRASABONOS_2.abono AS abonos,isnull((SELECT SUM(valor) FROM COMPRASRETVALOR WHERE idCompra=COMPRASFACTURA.codFactura and estado is null),0) as Retencion, ISNULL(COMPRASFACTURA.valorTotal - ISNULL((select sum(valorTotal) from comprasnotascredito where idDocModificado  = COMPRASFACTURA.codfactura),0) - ";
                consulta += " (SELECT SUM(abono) AS Expr1 ";
                consulta += " FROM COMPRASABONOS AS ABONOS_1 ";
                consulta += " WHERE(codFactura = COMPRASFACTURA.codFactura) and sec <= COMPRASABONOS_2.sec), COMPRASFACTURA.valorTotal - ISNULL((select sum(valorTotal) from comprasnotascredito where idDocModificado  = COMPRASFACTURA.codfactura),0))- isnull((SELECT SUM(valor) FROM COMPRASRETVALOR WHERE idCompra=COMPRASFACTURA.codFactura and estado is null),0)  AS saldo, VENDEDOR.sec, VENDEDOR.nombre,ciudad.descripcion as ciudad, ";
                consulta += " (select descripcion from formasDePago where codigo = formaPago) as FormaPago, COMPRASABONOS_2.idBanco, COMPRASABONOS_2.fechaPago as FechaPago, ";
                consulta += " COMPRASABONOS_2.fechaTrs, COMPRASABONOS_2.numDeposito, COMPRASABONOS_2.numTransferencia, COMPRASABONOS_2.numDocumento, COMPRASABONOS_2.numAutorizacion, COMPRASABONOS_2.serie, COMPRASABONOS_2.base, COMPRASABONOS_2.porcentaje, COMPRASABONOS_2.observacion,ENTIDADESBANCARIAS.descripcion as banco,COMPRASFACTURA.serie as serieFactura ";
                consulta += " ,NumDocumento,fechaCheque";
                consulta += " FROM COMPRASFACTURA INNER JOIN ";
                consulta += " PROVEEDORES ON COMPRASFACTURA.codClientes = PROVEEDORES.idProveedor LEFT OUTER JOIN ";
                consulta += " COMPRASABONOS AS COMPRASABONOS_2 ON COMPRASFACTURA.codFactura = COMPRASABONOS_2.codFactura LEFT OUTER JOIN";
                consulta += " ENTIDADESBANCARIAS ON COMPRASABONOS_2.idBanco = ENTIDADESBANCARIAS.codigo LEFT OUTER JOIN";
                consulta += " VENDEDOR ON COMPRASFACTURA.idVendedor = VENDEDOR.sec LEFT OUTER JOIN ";
                consulta += " CIUDAD ON COMPRASFACTURA.Ciudad = ciudad.idCiudad";
                consulta += condicion + " order by COMPRASABONOS_2.codFactura desc";

                Session["tipo"] = "desglose";
            }


            ds = sql.EjecutarConsulta(consulta, null);
            GridView1.DataSource = ds;
            GridView1.DataBind();
            if (RadTabStrip1.SelectedIndex == 0)
                GridView1.Visible = true;
            try
            {
                Session["reportsource"] = ds.Tables[0];
            }
            catch
            {


            }

            ltrImprimir.Text = @"<iframe width =""100%"" height =""800px"" src=""../PaginasReportes/AbonosReporte.aspx""></iframe>";
            ltrImprimirInd.Text = @"<iframe width =""100%"" height =""800px"" src=""../PaginasReportes/AbonosReporteProv.aspx""></iframe>";

        }
        protected void RadTabStrip1_TabClick(object sender, RadTabStripEventArgs e)
        {
            Clases.valida v = new Clases.valida();
            if (RadTabStrip1.SelectedIndex == 1)
            {
                GridView1.Visible = false;
            }
            else
            {
                GridView1.Visible = true;
            }

        }
        protected void GridView1_SelectedIndexChanging(object sender, GridViewSelectEventArgs e)
        {
            encerar();
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            Clases.valida v = new Clases.valida();
            Clases.sumas s = new Clases.sumas();
            Session["dt"] = null;
            Datos.COMPRASFACTURA f = new Datos.COMPRASFACTURA();
            Datos.COMPRASNOTASCREDITO n = new Datos.COMPRASNOTASCREDITO();
            Label codFactura = (Label)GridView1.Rows[e.NewSelectedIndex].FindControl("lblGrdIdFactura");
            int codFac = Convert.ToInt32(codFactura.Text);
            decimal valorNota = 0;
            f = db.COMPRASFACTURA.Single(a => a.codFactura == codFac);
            try
            {
                n = db.COMPRASNOTASCREDITO.Single(a => a.idDocModificado == codFac);
                valorNota = v.validaNum(n.valorTotal.ToString());
            }
            catch
            {


            }
            lblNc.Text = valorNota.ToString();
            try
            {
                lblRetencion.Text = sql.EjecutarConsulta("SELECT SUM(valor) FROM COMPRASRETVALOR WHERE idCompra= " + codFac + " and estado is null", null).Tables[0].Rows[0][0].ToString();
            }
            catch
            {

            }
            lblTotal.Text = f.valorTotal.ToString();
            lblNumFactura.Text = f.serie + f.numFactura;
            lblIdFactura.Text = f.codFactura.ToString();
            lblValorFactura.Text = f.valorTotal.ToString();
            lblValorAbonos.Text = s.cargaValorAbonosCompras(f.codFactura);

            lblSaldo.Text = (f.valorTotal - valorNota - v.validaNum(lblRetencion.Text) - v.validaNum(lblValorAbonos.Text)).ToString();


            CbxBancos.SelectedIndex = 0;
            RadGrid1.Rebind();

        }
        protected void GridView1_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            //encerar();
            GridView1.PageIndex = e.NewPageIndex;
            Button1_Click(null, null);
        }

        protected void BtnAbono_Click(object sender, EventArgs e)
        {
            Clases.valida v = new Clases.valida();

            if (CbxFormaPago.SelectedValue == "25" || CbxFormaPago.SelectedValue == "26" || CbxFormaPago.SelectedValue == "22")
            {
                if (txtNumDocumento.Text.Trim() == "")
                {
                    ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Ingrese Número de Documento');", true);
                    return;
                }
                if (CbxBancos.SelectedIndex == 0)
                {
                    ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Ingrese Banco');", true);
                    return;
                }
                try
                {
                    int idBanco = v.validaNumInt(CbxBancos.SelectedValue);
                    string FormaPago = CbxFormaPago.SelectedItem.Text;
                    string numDoc = txtNumDocumento.Text;
                    var abo = db.COMPRASABONOS.Where(a => a.idBanco == idBanco && a.formaPago == FormaPago && a.numDocumento == numDoc);
                    if (abo.Count() > 0)
                    {
                        ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Número de documento ya fue ingresado');", true);
                        return;
                    }
                }
                catch
                {
                }
            }
            if (CbxFormaPago.SelectedValue == "101" || CbxFormaPago.SelectedValue == "102")
            {
                if (txtNumDocumento.Text.Trim() == "")
                {
                    ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Ingrese Número de Documento');", true);
                    return;
                }
            }
            if (txtFechaPago.SelectedDate == null)
            {
                ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Ingrese fecha de pago');", true);
                return;
            }
            if (lblIdFactura.Text.Trim() == "")
            {
                ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('seleccione factura');", true);
                return;
            }
            if (v.validaNum(txtValorAbono.Text) == 0)
            {
                ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Ingrese valor a abonar');", true);
                return;
            }
            if ((v.validaNum(txtValorAbono.Text)) > v.validaNum(lblSaldo.Text))
            {
                ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Abono sobrepasa el valor de la factura');", true);
                return;
            }
            int idFac = v.validaNumInt(lblIdFactura.Text);
            Datos.COMPRASFACTURA f = new Datos.COMPRASFACTURA();
            Datos.COMPRASABONOS ab = new Datos.COMPRASABONOS();

            ab.abono = v.validaNum(txtValorAbono.Text);
            ab.codFactura = v.validaNumInt(lblIdFactura.Text);
            ab.@base = v.validaNum(txtBase.Text);
            ab.fechaPago = txtFechaPago.SelectedDate;
            ab.fechaTrs = DateTime.Now;
            ab.idBanco = v.validaNumInt(CbxBancos.SelectedValue);
            ab.numAutorizacion = txtNumAut.Text.Trim();
            ab.numDocumento = txtNumDocumento.Text.Trim();
            if (ddlCobrador.SelectedIndex > 0)
                ab.idCobrador = v.validaNumInt(ddlCobrador.SelectedValue);
            //if (chkTrans.Checked == true)
            //{
            //    ab.numTransferencia = txtNumDocumento.Text.Trim();
            //    ab.numDeposito = "";
            //}
            //else
            //{
            //    ab.numDeposito = txtNumDocumento.Text.Trim();
            //    ab.numTransferencia = "";
            //}
            ab.porcentaje = v.validaNum(txtPorc.Text);
            ab.serie = txtSerie.Text.Trim();
            ab.formaPago = CbxFormaPago.SelectedValue;
            try
            {
                ab.fechaCheque = txtFechaCheque.SelectedDate;
            }
            catch
            {


            }
            ab.observacion = txtObservacion.Text.Trim();
            db.COMPRASABONOS.Add(ab);

            lblSaldo.Text = (v.validaNum(lblSaldo.Text) - v.validaNum(txtValorAbono.Text)).ToString();
            if (v.validaNum(lblSaldo.Text) == 0)
            {
                f = db.COMPRASFACTURA.Single(a => a.codFactura == idFac);
                f.estadoPago = "CANCELADO";
            }
            else
            {
                f = db.COMPRASFACTURA.Single(a => a.codFactura == idFac);
                f.estadoPago = "PENDIENTE";
            }
            db.SaveChanges();
            lblIdAbono.Text = ab.sec.ToString();
            //Asiento/////////////////////////////////////////
            Clases.AsientoObj asi = new Clases.AsientoObj();
            int idTrs = 0;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                idTrs = v.validaNumInt(sql.EjecutarConsulta("select max(idTrs) from contAsientos", null).Tables[0].Rows[0][0].ToString()) + 1;

            }
            catch
            {
                idTrs = idTrs + 1;
            }
            string resultado = generaAsientoAbonoCompras(idFac, asi.numAsiento(), idTrs, v.validaNumInt(lblIdAbono.Text));
            if (resultado == "ok")
                sql.EjecutarComando("update COMPRASABONOS set contabilizado = 'true' where sec = " + v.validaNumInt(lblIdAbono.Text) + "", null);

            ///////fin asientos/////////////////////////////////
            RadGrid1.Rebind();
            CbxBancos.SelectedIndex = 0;
            txtValorAbono.Text = "0";
            Button1_Click(null, null);
            Panel1.Visible = false;
        }

        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {
            Clases.valida v = new Clases.valida();
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            GridDataItem item = e.Item as GridDataItem;
            lblIdAbono.Text = item["sec"].Text;
            if (e.CommandName == "Eliminar")
            {
                int idUser = (int)Session["userId"];
                if (idUser == 27)
                {
                    ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Usuario no puede realizar esta acción');", true);
                    return;
                }
                int Id = v.validaNumInt(item["sec"].Text);
                string tipoDoc = item["formaPago"].Text;
                if (tipoDoc == "NOTA DE CREDITO")
                {
                    ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Usuario no puede eliminar este tipo de documento');", true);
                    return;
                }
                try
                {
                    sql.EjecutarComando("delete from comprasAbonos where sec = " + Id + "", null);

                    Clases.sumas s = new Clases.sumas();
                    Session["dt"] = null;
                    Datos.COMPRASFACTURA f = new Datos.COMPRASFACTURA();
                    int codFac = Convert.ToInt32(lblIdFactura.Text);
                    f = db.COMPRASFACTURA.Single(a => a.codFactura == codFac);
                    lblNumFactura.Text = f.serie + f.numFactura;
                    lblIdFactura.Text = f.codFactura.ToString();
                    lblValorFactura.Text = f.valorTotal.ToString();
                    lblValorAbonos.Text = s.cargaValorAbonosCompras(f.codFactura);
                    lblSaldo.Text = (f.valorTotal - v.validaNum(lblNc.Text) - v.validaNum(lblRetencion.Text) - v.validaNum(lblValorAbonos.Text)).ToString();
                    CbxBancos.SelectedIndex = 0;
                    RadGrid1.Rebind();
                    Button1_Click(null, null);
                }
                catch
                {

                }

            }
            else
            {
                string cond = "";

                cond = "where COMPRASABONOS.sec = " + v.validaNumInt(lblIdAbono.Text) + "";
                ltrEgreso.Text = @"<iframe width =""100%"" height =""800px"" src=""../PaginasReportes/AbonosReporteEgreso.aspx""></iframe>";

                imprimirEgreso(cond, v.validaNumInt(lblIdFactura.Text));
            }
        }
        public void imprimirEgreso(string cond, int idFac)
        {

            try
            {

                var sql = new Clases.sqlMetodos();
                string consulta = "";
                var dsDatos = new DataSet();
                string numAsiento = "";
                CrystalReportSource1.Report.FileName = @"Reportes\abonoEgreso";
                rptDoc.Load(Context.Server.MapPath("~/Reportes/abonoEgreso.rpt"), CrystalDecisions.Shared.OpenReportMethod.OpenReportByDefault);
                string minSec = sql.EjecutarConsulta("select min(sec) from COMPRASABONOS as a where a.codFactura = " + idFac, null).Tables[0].Rows[0][0].ToString();
                try
                {
                     numAsiento = sql.EjecutarConsulta("select numasiento from contasientos as a where idMovimiento = " + lblIdAbono.Text + " and tipo = 'abono'", null).Tables[0].Rows[0][0].ToString();
                }
                catch 
                {

                }
                
                consulta = " SELECT PROVEEDORES.nombre, PROVEEDORES.direccion, PROVEEDORES.telefono, COMPRASABONOS.fechaPago, CONTASIENTOS.fecha, CONTASIENTOS.cuenta, CONTASIENTOS.movimientoTexto, ";
                consulta += " CONTASIENTOS.descripcion, CONTASIENTOS.debe, CONTASIENTOS.haber, CONTASIENTOS.tipo,numFactura ,COMPRASFACTURA.serie, COMPRASFACTURA.codFactura ";
                consulta += " FROM     COMPRASFACTURA INNER JOIN ";
                consulta += " PROVEEDORES ON COMPRASFACTURA.codClientes = PROVEEDORES.idProveedor INNER JOIN ";
                consulta += " COMPRASABONOS INNER JOIN ";
                consulta += " CONTASIENTOS ON COMPRASABONOS.sec = CONTASIENTOS.idMovimiento ON COMPRASFACTURA.codFactura = COMPRASABONOS.codFactura ";
                consulta += " " + cond + " and tipo = 'abono' ";
                if (lblIdAbono.Text == minSec)
                {
                    consulta += " union ";
                    consulta += " SELECT PROVEEDORES.nombre, PROVEEDORES.direccion, PROVEEDORES.telefono, RETENCIONINFO.fecha, CONTASIENTOS.fecha AS Expr1, CONTASIENTOS.cuenta, CONTASIENTOS.movimientoTexto, CONTASIENTOS.descripcion, ";
                    consulta += " CONTASIENTOS.debe, CONTASIENTOS.haber, CONTASIENTOS.tipo, COMPRASFACTURA.numFactura, COMPRASFACTURA.serie, COMPRASFACTURA.codFactura ";
                    consulta += " FROM     RETENCIONINFO INNER JOIN ";
                    consulta += " CONTASIENTOS ON RETENCIONINFO.icCompra = CONTASIENTOS.idMovimiento INNER JOIN ";
                    consulta += " COMPRASFACTURA INNER JOIN ";
                    consulta += " PROVEEDORES ON COMPRASFACTURA.codClientes = PROVEEDORES.idProveedor ON RETENCIONINFO.icCompra = COMPRASFACTURA.codFactura INNER JOIN ";
                    consulta += " COMPRASABONOS ON RETENCIONINFO.icCompra = COMPRASABONOS.codFactura ";
                    consulta += " " + cond + " and (CONTASIENTOS.tipo IN('RET. RENTA', 'RET. TOTAL', 'RET. IVA'))";
                }
                
                dsDatos = sql.EjecutarConsulta(consulta, null);

                DataTable dt = dsDatos.Tables[0];

                rptDoc.SetDataSource(dt);
                rptDoc.SetParameterValue("filtro", numAsiento );
                dt = sql.EjecutarConsulta("SELECT ruc,razonsocial,dirEstablecimiento,telefono from emisor", null).Tables[0];
                rptDoc.SetParameterValue("ruc", dt.Rows[0][0].ToString());
                rptDoc.SetParameterValue("empresa", dt.Rows[0][1].ToString());
                rptDoc.SetParameterValue("direccion", dt.Rows[0][2].ToString());
                rptDoc.SetParameterValue("telefono", dt.Rows[0][3].ToString());

                ExportOptions crExportOptions;
                DiskFileDestinationOptions crDiskFileDestinationOptions;
                string Fname;
                string nombreFile = GetSimpleUserPassword();
                Fname = Server.MapPath(@"tmpCompras\" + nombreFile + ".pdf");
                crDiskFileDestinationOptions = new DiskFileDestinationOptions();
                crDiskFileDestinationOptions.DiskFileName = Fname;
                crExportOptions = rptDoc.ExportOptions;
                crExportOptions.DestinationOptions = crDiskFileDestinationOptions;
                crExportOptions.ExportDestinationType = ExportDestinationType.DiskFile;
                crExportOptions.ExportFormatType = ExportFormatType.PortableDocFormat;
                try
                {
                    rptDoc.Export();
                    rptDoc.Close();
                    rptDoc.Dispose();

                    ltrEgreso.Text = "<iframe src=\"tmpCompras/" + nombreFile + ".pdf\" width=\"100%\" height=\"100%\"></iframe>";
                    var Script = "function f(){$find(\"" + RadWinDoc.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                    ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", Script, true);
                }

                catch (Exception e)
                {

                    var e1 = e;
                    rptDoc.Close();
                    rptDoc.Dispose();


                }
            }

            catch
            {

                rptDoc.Close();
                rptDoc.Dispose();

            }

        }

        public static string GetSimpleUserPassword(short length = 8)
        {
            // Get the GUID
            string guidResult = Guid.NewGuid().ToString();
            // Remove the hyphens
            guidResult = guidResult.Replace("-", string.Empty);
            // Make sure length is valid
            if (length <= 0 || length > guidResult.Length)
            {
                return guidResult;
            }
            else
            {
                // Return the first length bytes
                return guidResult.Substring(0, length);
            }
        }
        protected void Button2_Click(object sender, EventArgs e)
        {
            if (txtBanco.Text.Trim() == "")
            {
                ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Ingrese una descripción');", true);
                return;
            }
            int idEmpresa = (int)Session["idEmpresa"];
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                List<Datos.ENTIDADESBANCARIAS> ls = db.ENTIDADESBANCARIAS.Where(a => a.descripcion == txtBanco.Text).ToList();
                if (ls.Count > 0)
                {
                    ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Error, banco ya fue ingresado');", true);
                    return;
                }
                Datos.ENTIDADESBANCARIAS b = new Datos.ENTIDADESBANCARIAS();
                b.descripcion = txtBanco.Text;
                b.estado = true;

                try
                {
                    b.numCuenta = txtCuenta.Entries[0].Value;

                }
                catch
                {

                }

                b.empresa = idEmpresa;
                db.ENTIDADESBANCARIAS.Add(b);
                db.SaveChanges();
                cargaBancos();
                CbxBancos.SelectedValue = b.codigo.ToString();
            }
            Panel1.Visible = false;
        }

        protected void Button3_Click(object sender, EventArgs e)
        {
            Panel1.Visible = true;
        }



        protected void CbxFormaPago_SelectedIndexChanged(object sender, RadComboBoxSelectedIndexChangedEventArgs e)
        {
            if (CbxFormaPago.SelectedValue == "01")
            {
                pnlRetencion.Visible = false;
                lblCheque.Visible = false;
                txtFechaCheque.Visible = false;
                return;
            }

            if (CbxFormaPago.SelectedValue == "101" || CbxFormaPago.SelectedValue == "102")
            {
                pnlRetencion.Visible = true;
            }
            else
            {
                pnlRetencion.Visible = false;
            }
            if (CbxFormaPago.SelectedValue == "22")
            {
                lblCheque.Visible = true;
                txtFechaCheque.Visible = true;
            }
            else
            {
                lblCheque.Visible = false;
                txtFechaCheque.Visible = false;
            }
        }
        protected string generaAsientoAbonoCompras(int numDoc, int numAsiento, int idTrs, int idAbono)
        {

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.COMPRASFACTURA f = db.COMPRASFACTURA.Single(b => b.codFactura == numDoc);
                Clases.AsientoObj a = new Clases.AsientoObj();
                string consulta;
                string cuentaDebe = "";
                string scriptext = "";
                string cuentaHaber = "";
                decimal valorDebe = 0;
                decimal valorHaber = 0;
                string concepto;
                string tipopago = "0";
                decimal? iva;
                Clases.valida v = new Clases.valida();
                DataTable dt;
                int? idEmpresa = f.idEmpresa;
                int? numCaja = 1;
                try
                {
                    numCaja = db.CAJA.First(b => b.serie == f.serie).numCaja;
                }
                catch
                {

                }

                int numFac = numDoc;
                Clases.sqlMetodos sql = new Clases.sqlMetodos();

                iva = f.iva;
                tipopago = f.tipoPago;
                string numIdent = db.PROVEEDORES.Single(b => b.idProveedor == f.codClientes).ruc;
                concepto = "Cliente: " + db.PROVEEDORES.Single(b => b.idProveedor == f.codClientes).nombre + ",TipoDoc: ABONO";

                consulta = "select abono as total,fechaPago,idBanco FROM comprasabonos where sec = " + idAbono + "";

                dt = sql.EjecutarConsulta(consulta, null).Tables[0];
                decimal TotalAbono = 0;
                DateTime fecha = Convert.ToDateTime(f.fchAutorizacion);
                int idBanco = 0;
                for (int j = 0; j < dt.Rows.Count; j++)
                {
                    idBanco = v.validaNumInt(dt.Rows[j]["idBanco"].ToString());
                    try
                    {
                        cuentaHaber = db.ENTIDADESBANCARIAS.Single(b => b.codigo == idBanco).cuentaContable;
                    }
                    catch
                    {
                        cuentaHaber = db.FORMASDEPAGO.Single(b => b.codigo == "01").cuentaContable;
                    }

                    fecha = Convert.ToDateTime(dt.Rows[j]["fechaPago"].ToString());
                    decimal valor = v.validaNum(dt.Rows[j]["total"].ToString());
                    valorHaber = valor;
                    valorDebe = 0;
                    if (a.GrabaAsientoTransaccional(idAbono, fecha, cuentaHaber, concepto, numIdent, "Abono", "Compras", "", db, valorDebe, valorHaber, v.validaNumInt(f.codClientes.ToString()), "", numAsiento, 0, 0, v.validaNumInt(idEmpresa.ToString()), idTrs,0,"") == "Error")
                    {
                        //scriptext = "alert('Error, la transacción no se realizó. Inténtelo nuevamente o comuníquese con sistemas..!!!');";
                        //ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                        return "ERROR";
                    }
                    TotalAbono = valor;
                }

                cuentaDebe = db.CONTACUENTASASOCIACION.Single(b => b.sec == 5).cuenta;
                valorDebe = TotalAbono;
                valorHaber = 0;
                if (a.GrabaAsientoTransaccional(idAbono, fecha, cuentaDebe, concepto, numIdent, "Abono", "Compras", "", db, valorDebe, valorHaber, v.validaNumInt(f.codClientes.ToString()), "", numAsiento, 0, 0, v.validaNumInt(idEmpresa.ToString()), idTrs, 0, "") == "Error")
                {
                    //scriptext = "alert('Error, la transacción no se realizó. Inténtelo nuevamente o comuníquese con sistemas..!!!');";
                    //ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                    return "ERROR";
                }
                db.SaveChanges();
                return "ok";
            }

        }
        protected void Button4_Click(object sender, EventArgs e)
        {
            Panel1.Visible = false;
        }
        private void encerar()
        {
            lblTotal.Text = "0";
            lblNc.Text = "0";
            lblRetencion.Text = "0";
            lblSaldo.Text = "0";
        }


    }
}
