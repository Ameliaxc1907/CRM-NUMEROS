using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Shared;
using dllSriIntegracionEC;
using AspxMvc.Clases;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Xml;
using System.Xml.Linq;
using Telerik.Web.UI;

namespace AspxMvc.Compras
{
    public partial class ComprasAdministracion : System.Web.UI.Page
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        private DataTable miTabla = new DataTable("miTabla");
        private DataColumn miColumna = new DataColumn();
        private Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Page.IsPostBack == false)
            {
                fechaDesde.SelectedDate = null;
                fechaHasta.SelectedDate = null;
                txtFechaIngreso.SelectedDate = null;
                porIva();
                codImp();
                Session["dtIva"] = null;
                Session["dtRete"] = null;
                Session["dtCuotas"] = null;
                Session["dt"] = null;
                cargarFormasPago();
                cargaBodegas();
                cargaClasificacionPrincipal();
                cargaBancos();

            }
        }

        public void cargarFormasPago()
        {
            ddlTipoPago.DataTextField = "descripcion";
            ddlTipoPago.DataValueField = "codigo";
            ddlTipoPago.DataSource = db.FORMASDEPAGO.Where(a => a.tipoVenta == true && a.estado == true).ToList();
            ddlTipoPago.DataBind();
            ddlTipoPago.Items.Insert(0, "Seleccione forma de pago");
        }
        public void cargaBodegas()
        {

            ddlBodega.DataTextField = "descripcion";
            ddlBodega.DataValueField = "idBodega";
            ddlBodega.DataSource = db.PRODUCTOBODEGAS.Where(a => a.estado == "S").OrderByDescending(a => a.principal).ToList();
            ddlBodega.DataBind();
        }

        public void porIva()
        {
            txtVIva.DataTextField = "Valor";
            txtVIva.DataValueField = "codigo";
            txtVIva.DataSource = db.PORCENTAJEIVA.ToList();
            txtVIva.DataBind();
            ddlPorImp.DataTextField = "descripcion";
            ddlPorImp.DataValueField = "codigo";
            ddlPorImp.DataSource = db.PORCENTAJEIVA.ToList().Where(a => a.estado == "A");
            ddlPorImp.DataBind();
        }
        protected void txtNCliente_DataSourceSelect1(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            if (cbx_opcion.SelectedValue == "N")
            {
                string filtro = "%" + e.FilterString.Trim();
                filtro = filtro.Replace(" ", "%");
                filtro = filtro + "%";
                SqlDataSource1.SelectCommand = "SELECT [idProveedor], [NOMBRE] FROM [PROVEEDORES] where NOMBRE like @filtro and estado = 'S'";
                SqlDataSource1.SelectParameters.Clear();
                SqlDataSource1.SelectParameters.Add("filtro", filtro);
            }
            else
            {
                SqlDataSource1.SelectCommand = "SELECT [idProveedor], [NOMBRE] FROM [PROVEEDORES] where RUC like @filtro and estado = 'S'";
                SqlDataSource1.SelectParameters.Clear();
                SqlDataSource1.SelectParameters.Add("filtro", "%" + e.FilterString + "%");
            }
        }

        protected void txtNCliente_EntryAdded1(object sender, AutoCompleteEntryEventArgs e)
        {

            try
            {
                cargaProveedor(txtNCliente.Entries[0].Value, "");
            }
            catch
            {


            }
        }
        public void cargaProveedor(string idPaciente, string tipo)
        {
            try
            {
                Datos.PROVEEDORES cl = new Datos.PROVEEDORES();
                int idCli = int.Parse(idPaciente);
                cl = db.PROVEEDORES.Single(a => a.idProveedor == idCli && a.estado == "S");
                lblIdCliente.Text = Convert.ToString(idCli);
                txtTIdentificacion.Text = cl.ruc;
                txtTConvencional.Text = cl.telefono;
                txtCorreo.Text = cl.email;
                txtNombre.Text = cl.nombre;
                txtDireccion.Text = cl.direccion;
                //try
                //{
                //int max = db.COMPRASFACTURA .Where(a => a.codClientes == idCli).Max(a => a.codFactura );
                //string cuenta = db.COMPRASFACTURA.Single(a => a.codFactura == max).cuentaContable;
                //string descripcionCuenta = db.CONTPLANCUENTAS.Single(a => a.codigo == cuenta).cuenta;
                //txtCuentaHaber .Entries.Insert(0, new AutoCompleteBoxEntry(descripcionCuenta, cuenta));

                //}
                //catch
                //{

                //}
            }
            catch
            {
                lblIdCliente.Text = "";
            }

        }
        public void codImp()
        {
            ddlCodImp.DataTextField = "descripcion";
            ddlCodImp.DataValueField = "codigo";
            ddlCodImp.DataSource = db.CODIGOSIMPUESTOS.ToList();
            ddlCodImp.DataBind();
            ddlCodImp.Enabled = false;
            ddlCodImpProd.DataTextField = "descripcion";
            ddlCodImpProd.DataValueField = "codigo";
            ddlCodImpProd.DataSource = db.CODIGOSIMPUESTOS.ToList();
            ddlCodImpProd.DataBind();
        }
        protected void txtTIdentificacion_TextChanged(object sender, EventArgs e)
        {

            if (txtTIdentificacion.Text == "")
            {
                txtTIdentificacion.Focus();
                return;
            };
            try
            {

                Datos.PROVEEDORES cl = new Datos.PROVEEDORES();

                cl = db.PROVEEDORES.Single(a => a.ruc == txtTIdentificacion.Text && a.estado == "S");
                lblIdCliente.Text = Convert.ToString(cl.idProveedor);
                txtTIdentificacion.Text = cl.ruc;
                txtDireccion.Text = cl.direccion;
                txtTConvencional.Text = cl.telefono;
                txtCorreo.Text = cl.email;
                txtNombre.Text = cl.nombre;
                return;

            }
            catch
            {
                if (txtTIdentificacion.Text.Length == 13)
                {
                    Clases.CConsultaSri r = new Clases.CConsultaSri();
                    Clases.DatosPersonaSri d = new DatosPersonaSri();
                    Clases.sqlMetodos sql = new sqlMetodos();
                    d = r.GetRucSri(txtTIdentificacion.Text);
                    if (d.numeroRuc.Trim() != "")
                    {

                        sql.grabarProveedor(d.numeroRuc, d.razonSocial, (string)d.nombreComercial, d.estadoPersonaNatural, (string)d.estadoSociedad, d.claseContribuyente
                        , d.obligado, d.actividadContribuyente, d.Persona_MiPyme.clasificacionMiPyme, d.personaEstablecimientos[0].direccionCompleta);
                        txtTIdentificacion.Text = d.numeroRuc;
                        Datos.PROVEEDORES cl = new Datos.PROVEEDORES();
                        string ruc = txtTIdentificacion.Text;
                        cl = db.PROVEEDORES.Single(a => a.ruc == ruc && a.estado == "S");
                        lblIdCliente.Text = Convert.ToString(cl.idProveedor);
                        txtDireccion.Text = d.personaEstablecimientos[0].direccionCompleta;
                        txtNombre.Text = d.razonSocial;
                        return;
                    }
                }
                lblIdCliente.Text = "";
                txtNombre.Focus();
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Proveedor no existe, por favor crearlo.');", true);
            }

        }
        protected void RadButton1_Click(object sender, EventArgs e)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            Clases.DetalleCompras det = new Clases.DetalleCompras();
            Clases.valida v = new Clases.valida();

            int idBodega = 0;
            try
            {
                idBodega = v.validaNumInt(ddlBodega.SelectedValue);
            }
            catch
            {

            }
            //if (v.validaNumInt(txtCantidad.Text) <= 0)
            //{
            //    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Debe ingresar Cantidad, un valor entero');", true);
            //    return;
            //}
            if (v.validaNum(txtPrecio.Text) <= 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Producto no tiene costo');", true);
                txtBarras.Focus();
                return;
            }
            int idSucursal = (int)Session["idSucursal"];
            int prod = v.validaNumInt(txtCProducto.Text.Trim());
            try
            {
                Datos.PRODUCTO p = new Datos.PRODUCTO();
                p = db.PRODUCTO.Single(a => a.CODIGO == prod);
                Datos.PRODUCTOTIPO cl = new Datos.PRODUCTOTIPO();
                cl = db.PRODUCTOTIPO.Single(a => a.idTipoProducto == p.idClasificacion);
                if (cl.perecible == true)
                {
                    if (txtLote.Text == "" || txtFechaCaduca.SelectedDate is null)
                    {
                        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Debe ingresar lote y fecha de caducidad del producto');", true);
                        return;
                    }
                }
            }
            catch
            {

            }

            string cant = v.validaNum(txtCantidad.Text).ToString();
            string det1 = "";
            try
            {
                det1 = txtDescripcion.Entries[0].Text;
            }
            catch
            {
                return;
            }
            if (v.validaNumInt(txtDescripcion.Entries[0].Value) == 0)
            {
                return;
            }
            string det2 = txtDescripcion0.Text.Trim();
            string precio = txtPrecio.Text.Replace(",", ".");
            string dscto = txtDescuento.Text.Replace(",", ".");
            string total = txtTotal.Text.Replace(",", ".");
            string codImp = ddlCodImp.SelectedValue;
            string porImp = txtVIva.SelectedValue;
            string tipoCalculoIva = "";
            string tipoDescuento = "";
            string tipoMedComi = "";
            string tipoEmpComi = "";
            int idMedComi = 0;
            int idEmpComi = 0;

            if (rdbPorcentaje.Checked)
                tipoDescuento = "Porcentaje";
            if (rdbValor.Checked)
                tipoDescuento = "Valor";
            if (rdbSiIva.Checked)
                tipoCalculoIva = "incluido";
            if (rdbNoIva.Checked)
                tipoCalculoIva = "noIncluido";
            obtieneValorIva(porImp);
            string costo = sql.devuelveCostoPromedio(prod, idSucursal, 1, idBodega).ToString();
            if (prod == 0 || cant == "0")
            {
                return;
            }
            string comiVen = "0";
            string fecCaduca;
            if (!(txtFechaCaduca.SelectedDate is null))
                fecCaduca = Convert.ToDateTime(txtFechaCaduca.SelectedDate).ToString("dd/MM/yyyy");
            else
                fecCaduca = "";

            if (Session["dt"] == null)
            {

                Session["dt"] = det.agregar(prod.ToString(), cant, det1, det2, precio, dscto, total, codImp, porImp, true, lblValorIVA.Text, null, costo, tipoCalculoIva, tipoDescuento, txtBarras.Text, comiVen, "", tipoMedComi, tipoEmpComi, idMedComi, idEmpComi, txtLote.Text, fecCaduca, txtIva.Text);
            }
            else
            {
                DataTable dt = (Session["dt"]) as DataTable;
                Session["dt"] = det.agregar(prod.ToString(), cant, det1, det2, precio, dscto, total, codImp, porImp, false, lblValorIVA.Text, dt, costo, tipoCalculoIva, tipoDescuento, txtBarras.Text, comiVen, "", tipoMedComi, tipoEmpComi, idMedComi, idEmpComi, txtLote.Text, fecCaduca, txtIva.Text);
            }
            gvDetalle.DataSource = Session["dt"];
            gvDetalle.DataBind();
            calcular();
            limpiaDetalle();

            columnasInvisibles();
            txtBarras.Focus();
        }
        public void limpiaDetalle()
        {
            txtCantidad.Text = "1";
            txtPrecio.Text = "";
            txtCProducto.Text = "";
            txtTotal.Text = "";
            txtDescuento.Text = "";
            txtDescripcion.Entries.Clear();
            txtDescripcion0.Text = "";
            txtBarras.Text = "";
            txtStock.Text = "0";
            lblObsProd.Text = "";
            txtFechaCaduca.SelectedDate = null;
            txtLote.Text = "";
            txtIva.Text = "";
            txtValorTotal.Text = "";
        }
        private void columnasInvisibles()
        {
            lblObsProd.Text = "";
            sqlMetodos sql = new sqlMetodos();
            int idSucursal = (int)Session["idSucursal"];
            int idBodega = v.validaNumInt(ddlBodega.SelectedValue);
            try
            {
                gvDetalle.HeaderRow.Cells[21].Visible = false;
                gvDetalle.HeaderRow.Cells[20].Visible = false;
                gvDetalle.HeaderRow.Cells[18].Visible = false;
                gvDetalle.HeaderRow.Cells[19].Visible = false;
                gvDetalle.HeaderRow.Cells[9].Visible = false;
                gvDetalle.HeaderRow.Cells[10].Visible = false;
                gvDetalle.HeaderRow.Cells[11].Visible = false;
                gvDetalle.HeaderRow.Cells[12].Visible = false;
                //gvDetalle.HeaderRow.Cells[13].Visible = false;
                gvDetalle.HeaderRow.Cells[14].Visible = false;
                gvDetalle.HeaderRow.Cells[15].Visible = false;
                gvDetalle.HeaderRow.Cells[16].Visible = false;
                gvDetalle.HeaderRow.Cells[17].Visible = false;

                //gvDetalle.Columns[12].ShowHeader = false;

                for (int i = 0; i < gvDetalle.Rows.Count; i++)
                {
                    gvDetalle.Rows[i].Cells[21].Visible = false;
                    gvDetalle.Rows[i].Cells[20].Visible = false;
                    gvDetalle.Rows[i].Cells[18].Visible = false;
                    gvDetalle.Rows[i].Cells[19].Visible = false;
                    gvDetalle.Rows[i].Cells[9].Visible = false;
                    gvDetalle.Rows[i].Cells[10].Visible = false;
                    gvDetalle.Rows[i].Cells[11].Visible = false;
                    gvDetalle.Rows[i].Cells[12].Visible = false;
                    //gvDetalle.Rows[i].Cells[13].Visible = false;
                    gvDetalle.Rows[i].Cells[14].Visible = false;
                    gvDetalle.Rows[i].Cells[15].Visible = false;
                    gvDetalle.Rows[i].Cells[16].Visible = false;
                    gvDetalle.Rows[i].Cells[17].Visible = false;
                    try
                    {
                        int idProd = 0;
                        idProd = int.Parse(gvDetalle.Rows[i].Cells[3].Text);
                        int max = db.COMPRASDETALLEFAC.Where(a => a.codProducto == idProd).Max(a => a.codLinea);
                        string cuenta = db.COMPRASDETALLEFAC.Single(a => a.codLinea == max).cuentaContable;
                        string descripcionCuenta = db.CONTPLANCUENTAS.Single(a => a.codigo == cuenta).cuenta;
                        RadAutoCompleteBox txtCuentaDebe = (RadAutoCompleteBox)gvDetalle.Rows[i].FindControl("txtCuentaDebe");
                        txtCuentaDebe.Entries.Insert(0, new AutoCompleteBoxEntry(descripcionCuenta, cuenta));

                    }
                    catch
                    {

                    }
                    //using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                    //{
                    //    int idProd = 0;
                    //    int? idClasificacion = 0;
                    //    Boolean? perecible = false;
                    //    int stockMaximo = 0;
                    //    int? stockActual = sql.devuelveTotalProd(v.validaNumInt(gvDetalle.Rows[i].Cells[3].Text), idSucursal, idBodega);
                    //    int cantidad = v.validaNumInt(gvDetalle.Rows[i].Cells[5].Text);
                    //    Datos.PRODUCTOTIPO p = new Datos.PRODUCTOTIPO();
                    //    idProd = int.Parse(gvDetalle.Rows[i].Cells[3].Text);
                    //    idClasificacion = db.PRODUCTO.Single(a => a.CODIGO == idProd).idClasificacion;
                    //    p = db.PRODUCTOTIPO.Single(a => a.idTipoProducto == idClasificacion);
                    //    perecible = p.perecible;
                    //    stockMaximo = v.validaNumInt(p.stockMaximo.ToString());
                    //    if (stockActual + cantidad > stockMaximo)
                    //    {
                    //        if (stockActual > 0)
                    //        {
                    //            if (lblObsProd.Text == "")
                    //            {
                    //                lblObsProd.Text += "Producto " + gvDetalle.Rows[i].Cells[4].Text + " sobrepasa el m�ximo permitido. Stock actual: " + stockActual + " Stock m�ximo: " + stockMaximo;
                    //            }
                    //            else
                    //            {
                    //                lblObsProd.Text += "<br>" + "Producto " + gvDetalle.Rows[i].Cells[4].Text + " sobrepasa el m�ximo permitido. Stock actual: " + stockActual + " Stock m�ximo: " + stockMaximo;
                    //            }
                    //        }
                    //    }
                    //    //if (lblTipoProd.Text == "Homologar")
                    //    //{
                    //    if (
                    //    perecible == true)
                    //    {
                    //        gvDetalle.Rows[i].FindControl("txtLoteGrd").Visible = true;
                    //        gvDetalle.Rows[i].FindControl("txtFechaCaducaGrd").Visible = true;
                    //    }
                    //    else
                    //    {
                    //        gvDetalle.Rows[i].FindControl("txtLoteGrd").Visible = false;
                    //        gvDetalle.Rows[i].FindControl("txtFechaCaducaGrd").Visible = false;
                    //    }
                    //}
                    ////}
                }
            }

            catch
            {


            }
            //if (lblTipoProd.Text == "Homologar")
            //{
            //    gvDetalle.Columns[1].Visible = true;
            //    gvDetalle.Columns[2].Visible = true;
            //}
            //else
            //{
            //    gvDetalle.Columns[1].Visible = false;
            //    gvDetalle.Columns[2].Visible = false;
            //}
        }
        protected void btnLimpiar_Click(object sender, EventArgs e)
        {

            lblMensaje.Text = "";
            lblSubtotal.Text = "";
            lblValorIvaR.Text = "";
            lblDesglose.Text = "";
            RadGridRetenciones.DataSource = new string[] { };
            grdIVA.DataSource = new string[] { };
            lblNumAsiento.Text = "";
            radAutoComplete1.Entries.Clear();
            txtValor.Text = "";
            lblNumSri.Text = "";
            txtNCliente.Entries.Clear();
            txtNombre.Text = "";
            txtCantidad.Text = "1";
            txtDireccion.Text = "";
            txtStock.Text = "0";
            lblObsProd.Text = "";
            txtCorreo.Text = "";
            txtCProducto.Text = "";
            txtDescripcion.Entries.Clear();
            txtDescripcion0.Text = "";
            txtDescuento.Text = "";
            txtPrecio.Text = "";
            txtST0.Text = "";
            txtST12.Text = "";
            txtSTSImpuesto.Text = "";
            txtTConvencional.Text = "";
            txtTDescuento.Text = "";
            txtTIdentificacion.Text = "";
            txtTIVA.Text = "";
            txtTotal.Text = "";
            txtVTotal.Text = "";
            lblIdCliente.Text = "";
            Session["dt"] = null;
            Session["dtIva"] = null;
            Session["dtRete"] = null;
            Session["dtCuotas"] = null;
            gvDetalle.DataBind();
            lblidFactura.Text = "";
            lblEstadoFactura.Text = "";
            ddlTipoPago.SelectedIndex = 0;
            grdCuotas.DataSource = new string[] { };
            lblValorIVA.Text = "";
            txtCuotas.Text = "";
            txtNumCuotas.Text = "1";
            lblSaldoCuotas.Text = "";
            lblCuotasRete.Text = "";
            txtSerie.Text = "";
            lblSerie.Text = "";
            txtNroComprob.Text = "";
            txtNumDocumento.Text = "";
            txtAutorizacion.Text = "";
            txtFechaFactura.SelectedDate = null;
            txtFechaCuotas.SelectedDate = null;
            txtFechaCaducidad.SelectedDate = null;
            txtFechaVencimiento.SelectedDate = null;
            txtDiasPlazo.Text = "";
            txtFechaCaduca.SelectedDate = null;
            txtLote.Text = "";
            lblUrl.Text = "";
            lblIdReteInfo.Text = "";
            rdbSustNO.Checked = false;
            lblEstadoSRI.Text = "";
        }
        public string obtieneValorIva(string codigo)
        {

            Datos.PORCENTAJEIVA p = new Datos.PORCENTAJEIVA();
            p = db.PORCENTAJEIVA.Single(a => a.codigo == codigo);
            lblValorIVA.Text = p.Valor;
            return p.Valor;
        }

        private void calculaDescuento()
        {
            int idBodega = 0;
            try
            {
                idBodega = idBodega = v.validaNumInt(ddlBodega.SelectedValue);
            }
            catch
            {

            }
            for (int X = 0; X < gvDetalle.Rows.Count; X++)
            {
                int idSucursal = (int)Session["idSucursal"];
                int prod = v.validaNumInt(gvDetalle.Rows[X].Cells[3].Text);
                int cant = v.validaNumInt(gvDetalle.Rows[X].Cells[5].Text);
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                decimal totalIvaCalculo = 0;
                decimal valorIvaCalculo = 0;
                decimal precio = Convert.ToDecimal(db.PRODUCTO.Single(a => a.CODIGO == prod).VALOR_UNITARIO);
                decimal dscto = 0;
                if (rdbDsctPorcTotal.Checked == false)
                    dscto = decimal.Round(v.validaNum(txtTDescuento.Text) * v.validaNum(gvDetalle.Rows[X].Cells[5].Text) * v.validaNum(gvDetalle.Rows[X].Cells[6].Text) / v.validaNum(txtSTSImpuesto.Text), 2);
                else
                    dscto = decimal.Round(v.validaNum(gvDetalle.Rows[X].Cells[5].Text) * v.validaNum(gvDetalle.Rows[X].Cells[6].Text) * v.validaNum(txtTDescuento.Text) / 100, 2);
                decimal total = cant * precio - dscto;
                string codImp = gvDetalle.Rows[X].Cells[9].Text;
                string porImp = gvDetalle.Rows[X].Cells[10].Text;
                string tipoCalculoIva = "";

                if (gvDetalle.Rows[X].Cells[19].Text == "incluido")
                    tipoCalculoIva = "incluido";
                if (gvDetalle.Rows[X].Cells[19].Text == "noIncluido")
                    tipoCalculoIva = "noIncluido";

                string costo = sql.devuelveCostoPromedio(v.validaNumInt(txtCProducto.Text.Trim()), idSucursal, 1, idBodega).ToString();

                decimal valorIva = v.validaNum(gvDetalle.Rows[X].Cells[11].Text);
                if (valorIva > 0)
                {
                    if (tipoCalculoIva == "incluido")
                    {
                        totalIvaCalculo = total;
                        total = decimal.Round(total / ((valorIva / 100) + 1), 2);
                        valorIvaCalculo = totalIvaCalculo - total;
                        precio = decimal.Round(precio - valorIvaCalculo / cant, 2);
                        total = decimal.Round((precio * cant) - dscto, 2);
                        valorIvaCalculo = decimal.Round(total * valorIva / 100, 2);
                    }
                    else
                    {
                        valorIvaCalculo = decimal.Round(total * valorIva / 100, 2);
                    }
                }
                gvDetalle.Rows[X].Cells[6].Text = precio.ToString();
                gvDetalle.Rows[X].Cells[7].Text = dscto.ToString();
                gvDetalle.Rows[X].Cells[8].Text = total.ToString();
                gvDetalle.Rows[X].Cells[13].Text = valorIvaCalculo.ToString();


            }
            calcular();
        }
        public void calcular()
        {
            decimal valTotal12 = 0;
            decimal valTotal0 = 0;
            decimal valNoIva = 0;
            decimal valExIva = 0;
            decimal descuento = 0;
            decimal comiVen = 0;
            decimal comiEmp = 0;

            decimal valorIva = 0;

            try
            {
                for (int X = 0; X < gvDetalle.Rows.Count; X++)
                {
                    comiVen = comiVen + v.validaNum(gvDetalle.Rows[X].Cells[15].Text);
                    comiEmp = comiEmp + v.validaNum(gvDetalle.Rows[X].Cells[16].Text);

                    descuento = descuento + v.validaNum(gvDetalle.Rows[X].Cells[7].Text);
                    if (gvDetalle.Rows[X].Cells[10].Text == "2" || gvDetalle.Rows[X].Cells[10].Text == "3" || gvDetalle.Rows[X].Cells[10].Text == "4" || gvDetalle.Rows[X].Cells[10].Text == "10" || gvDetalle.Rows[X].Cells[10].Text == "5" || gvDetalle.Rows[X].Cells[10].Text == "8")
                    {
                        valTotal12 = valTotal12 + decimal.Parse(gvDetalle.Rows[X].Cells[8].Text);
                        valorIva = valorIva + decimal.Parse(gvDetalle.Rows[X].Cells[13].Text);
                    }
                    if (gvDetalle.Rows[X].Cells[10].Text == "0")
                        try
                        {
                            valTotal0 = valTotal0 + decimal.Parse(gvDetalle.Rows[X].Cells[8].Text);
                        }
                        catch (Exception)
                        {
                            valTotal0 = 0;
                        }
                    if (gvDetalle.Rows[X].Cells[10].Text == "6")
                        try
                        {
                            valNoIva = valNoIva + decimal.Parse(gvDetalle.Rows[X].Cells[8].Text);
                        }
                        catch (Exception)
                        {
                            valNoIva = 0;
                        }
                    if (gvDetalle.Rows[X].Cells[10].Text == "7")
                        try
                        {
                            valExIva = valExIva + decimal.Parse(gvDetalle.Rows[X].Cells[8].Text);
                        }
                        catch (Exception)
                        {
                            valExIva = 0;
                        }



                }
                txtST12.Text = Convert.ToString(valTotal12);
                txtST0.Text = Convert.ToString(valTotal0);
                txtTIVA.Text = valorIva.ToString();
                txtSTSImpuesto.Text = Convert.ToString(decimal.Round(valTotal12 + valTotal0 + valNoIva + valExIva + descuento, 2));
                txtTDescuento.Text = Convert.ToString(decimal.Round(descuento, 2));
                txtVTotal.Text = Convert.ToString(decimal.Round(v.validaNum(txtTIVA.Text) + v.validaNum(txtSTSImpuesto.Text) - descuento, 2));// - Convert.ToDecimal(txtTDescuento.Text), 2));

            }
            catch (Exception)
            {


            }

        }
        protected void txtBarras_TextChanged(object sender, EventArgs e)
        {
            int idBodega = 0;
            try
            {
                idBodega = idBodega = v.validaNumInt(ddlBodega.SelectedValue);
            }
            catch
            {

            }
            int idSucursal = (int)Session["idSucursal"];
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            var lista = db.PRODUCTOKARDEX.Where(a => a.codBarras == txtBarras.Text).OrderByDescending(a => a.sec).Take(1).ToList();
            if (lista.Count > 0)
            {
                foreach (var i in lista)
                {
                    try
                    {
                        cargaProductos(i.idProducto.ToString(), "grid");
                        txtStock.Text = sql.devuelveTotalProd(v.validaNumInt(i.idProducto.ToString()), idSucursal, idBodega).ToString();


                    }
                    catch
                    {
                        limpiaDetalle();

                    }
                }
            }
            else
            {
                limpiaDetalle();
            }
            txtCantidad.Focus();
        }
        public void cargaProductos(string idProd, string tipo)
        {

            try
            {
                Datos.PRODUCTO p = new Datos.PRODUCTO();
                int codigo = v.validaNumInt(idProd);
                p = db.PRODUCTO.Single(a => a.CODIGO == codigo && a.estado == "A");
                txtCProducto.Text = Convert.ToString(p.CODIGO);
                if (tipo == "grid")
                    txtDescripcion.Entries.Insert(0, new AutoCompleteBoxEntry(p.NOMBRE, idProd));


                cargaPrecioPonderado();


                lblBienServicio.Text = p.TIPO_PRODUCTO;
                ddlCodImp.SelectedValue = p.CODIGOIMPUESTO;
                txtVIva.SelectedValue = p.PORCENTAJEIMPUESTO;
                lblObsProd.Text = p.observacion;
            }
            catch
            {


            }

        }
        private void cargaPrecioPonderado()
        {
            try
            {

                int idSucursal = (int)Session["idSucursal"];
                int idProd = v.validaNumInt(txtCProducto.Text);
                Datos.PRODUCTOTIPOPRECIO p = new Datos.PRODUCTOTIPOPRECIO();

                Datos.PRODSTOCK c = new Datos.PRODSTOCK();
                c = db.PRODSTOCK.Single(a => a.idProd == idProd && a.idSucursal == idSucursal);
                txtPrecio.Text = c.costoPromedio.ToString();
                txtTotal.Text = decimal.Round(Convert.ToDecimal(txtPrecio.Text) * v.validaNum(txtCantidad.Text), 2).ToString();

            }
            catch
            {
                txtPrecio.Text = "";
                txtTotal.Text = "";
            }

        }
        protected void txtDescripcion_DataSourceSelect(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            string filtro = "%" + e.FilterString.Trim();
            filtro = filtro.Replace(" ", "%");
            filtro = filtro + "%";
            bool? clasificacion = db.PARAMETROSGLOBALES.Single().clasificacionProdFac;
            if (clasificacion == true)
            {
                SqlDataSource2.SelectCommand = "SELECT PRODUCTO.CODIGO, PRODUCTO.nombre + ' ' + PRODUCTOTIPO.descripción AS caracteristicas FROM PRODUCTO INNER JOIN PRODUCTOTIPO ON PRODUCTO.idClasificacion = PRODUCTOTIPO.idTipoProducto WHERE (PRODUCTO.nombre LIKE @filtro) AND (PRODUCTO.estado = 'A')";
                SqlDataSource2.SelectParameters.Clear();
                SqlDataSource2.SelectParameters.Add("filtro", filtro);
            }
            else
            {
                SqlDataSource2.SelectCommand = "SELECT PRODUCTO.CODIGO, PRODUCTO.nombre as caracteristicas FROM PRODUCTO where cod_Auxiliar + PRODUCTO.nombre like @filtro and estado = 'A'";
                SqlDataSource2.SelectParameters.Clear();
                SqlDataSource2.SelectParameters.Add("filtro", filtro);
            }


            //string filtro = "%" + e.FilterString.Trim();
            //filtro = filtro.Replace(" ", "%");
            //filtro = filtro + "%";
            //bool? clasificacion = db.PARAMETROSGLOBALES.Single().clasificacionProdFac;
            //if (clasificacion == true)
            //    SqlDataSource2.SelectCommand = "SELECT PRODUCTO.CODIGO, PRODUCTO.nombre + ' ' + PRODUCTOTIPO.descripción AS caracteristicas FROM PRODUCTO INNER JOIN PRODUCTOTIPO ON PRODUCTO.idClasificacion = PRODUCTOTIPO.idTipoProducto WHERE(PRODUCTO.nombre LIKE '" + filtro + "') AND (PRODUCTO.estado = 'A')";
            //else
            //    SqlDataSource2.SelectCommand = "SELECT PRODUCTO.CODIGO, PRODUCTO.nombre as caracteristicas FROM producto where PRODUCTO.nombre like '" + filtro + "' and estado = 'A'";

        }
        protected void txtDescripcion_EntryAdded(object sender, AutoCompleteEntryEventArgs e)
        {
            int idBodega = 0;
            try
            {
                idBodega = v.validaNumInt(ddlBodega.SelectedValue);
            }
            catch
            {

            }
            int idSucursal = (int)Session["idSucursal"];
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                cargaProductos(txtDescripcion.Entries[0].Value, "");
                txtStock.Text = sql.devuelveTotalProd(v.validaNumInt(txtDescripcion.Entries[0].Value), idSucursal, idBodega).ToString();
                txtPrecio.Text = sql.devuelveCostoPromedio(v.validaNumInt(txtDescripcion.Entries[0].Value), idSucursal, 0, v.validaNumInt(ddlBodega.SelectedValue)).ToString();
                txtPrecio.Focus();


            }
            catch
            {
                limpiaDetalle();

            }

        }
        protected void txtDescripcion_EntryRemoved(object sender, AutoCompleteEntryEventArgs e)
        {
            limpiaDetalle();
        }
        protected void gvDetalle_RowDeleting(object sender, GridViewDeleteEventArgs e)
        {
            int index = Convert.ToInt32(e.RowIndex);
            DataTable dt = Session["dt"] as DataTable;
            dt.Rows[index].Delete();

            gvDetalle.DataSource = dt;
            gvDetalle.DataBind();
            Session["dt"] = dt;
            calcular();
            columnasInvisibles();
        }



        protected void txtTDescuento_TextChanged(object sender, EventArgs e)
        {
            try
            {
                calculaDescuento();
            }
            catch
            {

            }
        }
        public int validaSerieFactura()
        {
            Datos.COMPRASFACTURA f = new Datos.COMPRASFACTURA();
            int tipoDoc = v.validaNumInt(ddlTipoDocumento.SelectedValue);
            int idCli = db.PROVEEDORES.Single(a => a.ruc == txtTIdentificacion.Text).idProveedor;
            try
            {
                f = db.COMPRASFACTURA.Single(a => a.numFactura == txtNumDocumento.Text && a.serie == txtSerie.Text && a.tipoDocumento == ddlTipoDocumento.SelectedValue && a.codClientes == idCli && a.estado == "E");

                return 1;
            }
            catch (Exception)
            {
                return 0;
                throw;
            }

        }
        protected void btnGrabar_Click(object sender, EventArgs e)
        {
            //foreach (GridViewRow row in gvDetalle.Rows)
            //{
            //    RadDatePicker fecCadu = (RadDatePicker)row.FindControl("txtFechaCaducaGrd");
            //    if (fecCadu.Visible == true)
            //    {
            //        if (fecCadu.SelectedDate is null)
            //        {
            //            ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Existen productos sin fecha de caducidad, por favor ingrese la fecha requerida');", true);
            //            return;
            //        }
            //    }
            //}
            int idCli = 0;
            int idUser = (int)Session["userId"];
            int idEmpresa = (int)Session["idEmpresa"];
            int idSucursal = (int)Session["idSucursal"];
            if (ddlTipoPago.SelectedIndex == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese tipo de pago');", true);
                return;
            }
            if (validaSerieFactura() == 1)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Documento ya fue ingresado.');", true);
                return;
            }
            try
            {
                idCli = db.PROVEEDORES.Single(a => a.ruc == txtTIdentificacion.Text).idProveedor;
            }
            catch
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Proveedor no existe, por favor crearlo.');", true);
                return;
            }

            if (ddlTipoDocumento.SelectedValue != "03")
            {
                if (!(txtAutorizacion.Text.Length == 10 || txtAutorizacion.Text.Length == 49))
                {
                    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Autorizaci�n debe tener 10 o 49 d�gitos');", true);
                    return;
                }
            }

            int codFac = 0;
            if (txtTIdentificacion.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Identificaci�n del proveedor')", true);
                return;
            }


            if (txtFechaIngreso.SelectedDate == null)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese fecha de registro')", true);
                return;
            }
            if (txtFechaFactura.SelectedDate == null)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese fecha de la factura')", true);
                return;
            }

            try
            {

                decimal subtotal = v.validaNum(txtSTSImpuesto.Text);
                decimal subtotal0 = v.validaNum(txtST0.Text);
                decimal subtotal12 = v.validaNum(txtST12.Text);
                decimal valorTotal = v.validaNum(txtVTotal.Text);
                decimal iva = v.validaNum(txtTIVA.Text);


                Datos.COMPRASFACTURA f = new Datos.COMPRASFACTURA();
                f.codClientes = idCli;
                
                
                 
                if (ddlTipoDocumento.SelectedValue == "03")
                {
                    lblCAcceso.Text = claveAccesoLiq();
                    f.numAutorización = "0";
                }
                else
                {
                    f.numAutorización = txtAutorizacion.Text;
                }
                f.codClave = lblCAcceso.Text;
                f.tiempoCredito = v.validaNumInt(txtDiasPlazo.Text);
                try
                {
                    f.fechaVence = txtFechaVencimiento.SelectedDate;
                }
                catch
                {

                    f.fechaVence = null;
                }
                try
                {
                    f.fechaCaducidad = txtFechaCaducidad.SelectedDate;
                }
                catch
                {
                    f.fechaCaducidad = null;
                }

                f.numFactura = txtNumDocumento.Text;

                try
                {
                    f.descuentos = Convert.ToDecimal(txtTDescuento.Text);
                }
                catch
                {

                    f.descuentos = 0;
                }
                f.codEmisor = idEmpresa;
                f.subtotal = subtotal;
                f.subtotal0 = subtotal0;
                f.subtotal12 = subtotal12;
                f.valorTotal = valorTotal;
                f.iva = iva;
                try
                {
                    f.fechaRegistro = txtFechaIngreso.SelectedDate;
                }
                catch (Exception)
                {

                    f.fechaRegistro = null;
                }

                try
                {
                    f.fchAutorizacion = txtFechaFactura.SelectedDate;
                }
                catch
                {
                    f.fchAutorizacion = null;


                }

                f.usuario = idUser;
                f.idSucursal = idSucursal;
                f.serie = txtSerie.Text;
                f.tipoPago = ddlTipoPago.SelectedValue;
                if (ddlTipoPago.SelectedItem.Text == "CREDITO")
                    f.estadoPago = "PENDIENTE";
                else
                    f.estadoPago = "CANCELADO";

                f.estado = "E";

                f.tipoDocumento = ddlTipoDocumento.SelectedValue;
                f.txtNumCuotas = v.validaNumInt(txtNumCuotas.Text);

                if (rdbSustSI.Checked == true)
                {
                    f.tieneSustentoTributario = true;
                }
                else
                {
                    f.tieneSustentoTributario = false;
                }
                f.idEmpresa = idEmpresa;
                f.mensaje = tdtDetalle.Text;
                f.fechaRegistro = txtFechaIngreso.SelectedDate;
                try
                {
                    f.cuentaContable = "";
                }
                catch
                {

                }

                db.COMPRASFACTURA.Add(f);
                db.SaveChanges();
                codFac = f.codFactura;
                lblidFactura.Text = codFac.ToString();
            }
            catch (Exception ex)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Error al generar la factura " + ex.Message + "');", true);
                return;
            }


            //Ingreso de datos desdeel griview a la base de datos
            try
            {


                foreach (GridViewRow row in gvDetalle.Rows)
                {
                    Datos.COMPRASDETALLEFAC d = new Datos.COMPRASDETALLEFAC();
                    d.codFactura = codFac;
                    d.cantProducto = Convert.ToDecimal(row.Cells[5].Text);
                    d.codAuxiliar = "0";
                    d.codPrincipal = "0";
                    d.codProducto = Convert.ToInt32(row.Cells[3].Text);
                    d.descripProducto = Server.HtmlDecode(row.Cells[4].Text);
                    try
                    {
                        d.descuento = Convert.ToDecimal(row.Cells[7].Text);
                    }
                    catch (Exception)
                    {
                        d.descuento = 0;
                    }

                    d.precioProducto = v.validaNum(row.Cells[6].Text);
                    d.valorTProducto = v.validaNum(row.Cells[8].Text);
                    d.codImp = Convert.ToInt32(row.Cells[9].Text);
                    d.porImp = Convert.ToInt32(row.Cells[10].Text);
                    d.tarifa = Convert.ToInt32(row.Cells[11].Text);
                    d.costo = v.validaNum(row.Cells[12].Text);
                    d.valorIVA = Convert.ToDecimal(row.Cells[13].Text);
                    d.comision = v.validaNum(row.Cells[15].Text);
                    d.valorEmpPagar = v.validaNum(row.Cells[16].Text);
                    d.idvendedor = v.validaNumInt(row.Cells[17].Text);
                    d.idEmpPagar = v.validaNumInt(row.Cells[18].Text);
                    d.estadoAtendido = "pendiente";
                    try
                    {
                        RadAutoCompleteBox txtCuentaDebe = (RadAutoCompleteBox)row.FindControl("txtCuentaDebe");
                        d.cuentaContable = txtCuentaDebe.Entries[0].Value;
                    }
                    catch
                    {


                    }

                    //try
                    //{
                    //    TextBox lote = (TextBox)row.FindControl("txtLoteGrd");
                    //    RadDatePicker fecCadu = (RadDatePicker)row.FindControl("txtFechaCaducaGrd");
                    //    d.lote = lote.Text;//HttpUtility.HtmlDecode(row.Cells[20].Text);
                    //    if (lote.Text != "")
                    //    {
                    //        DateTime fecha = Convert.ToDateTime(fecCadu.SelectedDate);//Convert.ToDateTime(row.Cells[21].Text);
                    //        d.fechaCaduca = fecha;
                    //    }
                    //}
                    //catch (Exception ex)
                    //{
                    //    string ver = ex.Message;
                    //}

                    db.COMPRASDETALLEFAC.Add(d);
                    db.SaveChanges();

                }
                try
                {
                    Datos.PROVEEDORES p = new Datos.PROVEEDORES();
                    string ruc = txtTIdentificacion.Text;
                    p = db.PROVEEDORES.Single(a => a.ruc == ruc);
                    if (txtCorreo.Text.Trim() != "")
                        p.email = txtCorreo.Text;
                    if (txtTConvencional.Text.Trim() != "")
                        p.telefono = txtTConvencional.Text;
                    db.SaveChanges();
                }
                catch
                {

                }

                //grabaStock();
                grabaCuotas(codFac);
                //generaAsiento();
            }
            catch
            {
                sqlMetodos sql = new sqlMetodos();
                Datos.COMPRASFACTURA fa = new Datos.COMPRASFACTURA();
                fa = db.COMPRASFACTURA.Single(a => a.codFactura == codFac);
                sql.EjecutarComando("delete from COMPRASDETALLEFAC where codFactura = codFac", null);
                sql.EjecutarComando("delete from PRODUCTOKARDEX where numDocumento = codFac and tipoMovimiento = 'CP'", null);
                db.COMPRASFACTURA.Remove(fa);
                db.SaveChanges();
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Error al cargar los detalles de la factura');", true);
                lblEstadoFactura.Text = "N";
                return;

            }
            if (ddlTipoDocumento.SelectedValue == "03")
            {
                string mensaje = "";
                creaXmlLiquidacion();
                Datos.EMISOR emp = new Datos.EMISOR();
                int idEmp = (int)Session["idEmpresa"];
                emp = db.EMISOR.Single(a => a.idEmpresa == idEmp);

                Clases.mensajeSRI m = new Clases.mensajeSRI();
                Clases.SriInterface valida = new Clases.SriInterface();

                try
                {
                    var pathCert = new DirectoryInfo(string.Format("{0}Certificado", Server.MapPath(@"\")));
                    string _pathCert = System.IO.Path.Combine(pathCert.ToString(), "");

                    var pathXmlFirmados = new DirectoryInfo(string.Format("{0}archivosFirmados", Server.MapPath(@"\")));
                    string _pathXmlFirmados = System.IO.Path.Combine(pathXmlFirmados.ToString(), "");

                    m = valida.firma(nombreArchivoLiq(), Server.MapPath(@"\archivosXml"), _pathCert, _pathXmlFirmados, emp.TIPO_AMBIENTE);
                    if (m.estado == "errorFirma")
                    {
                        actualizaEstadoFac("errorFirma", codFac, "I", m.mensaje, "", "");
                        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Error al firmar archivo XML: " + m.mensaje + ", porfavor porfavor verifique el inconveniente y vuela a enviar la factura desde consulta facturas.');", true);
                        lblEstadoFactura.Text = "N";
                        return;
                    }
                    if (m.estado == "I")
                    {
                        actualizaEstadoFac(m.estado, codFac, "I", m.mensaje, "", "");
                        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Error al enviar archivo XML: " + m.mensaje + ", porfavor verifique el inconveniente y vuela a enviar la factura desde consulta facturas.');", true);
                        lblEstadoFactura.Text = "N";
                        return;
                    }


                    if (m.estado == "N")
                    {
                        //System.Threading.Thread.Sleep(3000);
                        EnlaceRespuestaSRI respuesta = new EnlaceRespuestaSRI();
                        EnlaceXML xmlH = new EnlaceXML();
                        EnlaceWS autorizaComprobante = new EnlaceWS();
                        XmlDocument xmlDoc = xmlH.ConvertFileToDocument(Server.MapPath(@"\archivosXml\" + nombreArchivoLiq()));
                        XmlDocument xmlAut;

                        string ambiente = emp.TIPO_AMBIENTE;
                        respuesta = autorizaComprobante.AutorizacionComprobante(out xmlAut, ambiente, lblCAcceso.Text, xmlDoc);
                        if (respuesta.Estado != "AUTORIZADO")
                        {
                            actualizaEstadoFac(m.estado, codFac, "N", m.mensaje, "", m.fecha);
                            ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Error al autorizar archivo XML: " + m.mensaje + ", porfavor verifique el inconveniente y vuela a enviar la factura desde consulta facturas.');", true);
                            return;
                        }
                        else
                        {
                            mensaje = "Estimado(a) cliente,</br>";
                            mensaje += txtNombre.Text + "</br>";
                            mensaje += "Gracias por preferirnos, adjunto encontrar� su factura electr�nica generado exitosamente (archivo .XML y .PDF)</br>";
                            mensaje += "No. " + txtSerie.Text + "-" + txtNumDocumento.Text + " No. autorizaci�n: " + respuesta.NumeroAutorizacion + " Fecha autorizaci�n: " + respuesta.FechaAutorizacion + "</br>";
                            mensaje += "Recuerde que este documento digital tiene validez tributaria, por lo que le sugerimos conservarlo para los fines fiscales pertinentes.</br>";
                            mensaje += "Saludos Cordiales.";
                            lblEstadoFactura.Text = "S";
                            actualizaEstadoFac("ok", codFac, "S", respuesta.Estado, respuesta.NumeroAutorizacion, respuesta.FechaAutorizacion);

                        }
                    }
                    else
                    {
                        mensaje = "Estimado(a) cliente,</br>";
                        mensaje += txtNombre.Text + "</br>";
                        mensaje += "Gracias por preferirnos, adjunto encontrar� su factura electr�nica generado exitosamente (archivo .XML y .PDF)</br>";
                        mensaje += "No. " + txtSerie.Text + "-" + txtNumDocumento.Text + " No. autorizaci�n: " + m.autorizacion + " Fecha autorizaci�n: " + m.fecha + "</br>";
                        mensaje += "Recuerde que este documento digital tiene validez tributaria, por lo que le sugerimos conservarlo para los fines fiscales pertinentes.</br>";
                        mensaje += "Saludos Cordiales.";
                        lblEstadoFactura.Text = "S";
                        actualizaEstadoFac("ok", codFac, "S", m.estado, m.autorizacion, m.fecha);

                    }


                }
                catch (Exception ex)
                {
                    string mens = ex.Message;
                    actualizaEstadoFac("errorFirma", codFac, "I", m.mensaje, "", "");
                    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Sri no devolvi� respuesta, la liquidaci�n se gener� localmente, porfavor verifique el inconveniente y vuela a enviarla desde consulta liquidaciones, si el inconveniente contin�a, comun�quese con el administrador del sistema');", true);
                    lblEstadoFactura.Text = "N";
                    return;
                }
                //HABILITAR CUANDO SE TENGA CONFIGURADO EL EMAIL
                try
                {
                    rideLiquidacion(codFac);
                }
                catch (Exception ex)
                {
                    //Console.Write(ex.Message);
                }
                try
                {
                    Clases.EnvioEmail email = new Clases.EnvioEmail();
                    email.EnviarMail(txtCorreo.Text, "", "Liquidaci�n Electr�nica N�meros Asesores", mensaje, Server.MapPath(@"\archivosFirmados\" + nombreArchivoLiq()), Server.MapPath(@"\rideDoc\" + nombreArchivoRidePdf()), codFac, "factura", Server.MapPath(@"\archivosAutorizados\" + nombreArchivoLiq()));

                }
                catch (Exception ex)
                {

                }
            }
            ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Documento ingresado');", true);

        }
        public int actualizaEstadoFac(string estadoEnvAut, int codFactura, string estado, string mensaje, string numAtorizacion, string fechaAutorizacionSRI)
        {
            Datos.COMPRASFACTURA f = new Datos.COMPRASFACTURA();
            f = db.COMPRASFACTURA.Single(a => a.codFactura == codFactura);
            f.autorizado = estado;
            f.mensaje = mensaje;
            f.numAutorización = numAtorizacion;
            f.fechaAutoSRI = fechaAutorizacionSRI;
            f.estadoEnvioSRI = estadoEnvAut;
            db.SaveChanges();
            return 1;
        }
        public void creaXmlLiquidacion()
        {

            Datos.EMISOR e = new Datos.EMISOR();
            int idEmpresa = (int)Session["idEmpresa"];
            e = db.EMISOR.Single(a => a.idEmpresa == idEmpresa);


            StringBuilder sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\r\n");

            sb.Append("<liquidacionCompra version=\"1.0.0\" id=\"comprobante\">");
            sb.Append("<infoTributaria>");

            sb.Append("<ambiente>" + e.TIPO_AMBIENTE + "</ambiente>\r\n");


            sb.Append("<tipoEmision>" + e.tipoEmision + "</tipoEmision>\r\n");
            //sb.Append("<razonSocial>" + e.razonSocial + "</razonSocial>\r\n");

            if (e.nomComercial != "")
                sb.Append("<razonSocial>" + e.nomComercial + "</razonSocial>\r\n");

            sb.Append("<ruc>" + e.RUC + "</ruc>\r\n");
            sb.Append("<claveAcceso>" + lblCAcceso.Text + "</claveAcceso>\r\n");
            sb.Append("<codDoc>03</codDoc>\r\n");
            sb.Append("<estab>" + txtSerie.Text.Substring(0, 3) + "</estab>\r\n");
            sb.Append("<ptoEmi>" + txtSerie.Text.Substring(3, 3) + "</ptoEmi>\r\n");
            string numFac = txtNumDocumento.Text;
            int cont = numFac.Length;
            if (numFac.Length < 9)
            {
                for (int i = 0; i < 9 - cont; i++)
                {
                    numFac = "0" + numFac;
                }
            }
            sb.Append("<secuencial>" + numFac + "</secuencial>\r\n");
            sb.Append("<dirMatriz>" + e.DIRECCION_MATRIZ + "</dirMatriz>\r\n");
            sb.Append("<agenteRetencion>1</agenteRetencion>\r\n");
            sb.Append("</infoTributaria>\r\n");
            sb.Append("<infoLiquidacionCompra>");
            sb.Append("<fechaEmision>" + Convert.ToDateTime(txtFechaFactura.SelectedDate).ToString("dd/MM/yyyy") + "</fechaEmision>\r\n");
            string dirSuc = dirSucursal();
            if (dirSuc != "")
                sb.Append("<dirEstablecimiento>" + dirSuc + "</dirEstablecimiento>\r\n");
            if (txtNumCont.Text.Trim() != "")
                sb.Append("<contribuyenteEspecial>" + txtNumCont.Text + "</contribuyenteEspecial>\r\n");
            sb.Append("<obligadoContabilidad>" + e.llevaContabilidad + "</obligadoContabilidad>\r\n");
            string Ident = txtTIdentificacion.Text;
            string identSRI = "";//db.CLIENTES .First (a=> a.facCedula == Ident).tipoIdentificacion ;

            if (Ident.Length == 10)
            {
                identSRI = "05";
            }
            else
            {
                //if (Ident.Length == 13)
                //{
                //    identSRI = "04";
                //}
                //else
                //{
                identSRI = "06";
                // }
            }

            sb.Append("<tipoIdentificacionProveedor>" + identSRI + "</tipoIdentificacionProveedor>\r\n");


            sb.Append("<razonSocialProveedor>" + txtNombre.Text + "</razonSocialProveedor>\r\n");
            sb.Append("<identificacionProveedor>" + txtTIdentificacion.Text + "</identificacionProveedor>\r\n");
            try
            {
                sb.Append("<direccionProveedor>" + txtDireccion.Text + "</direccionProveedor>\r\n");
            }
            catch
            {
                sb.Append("<direccionProveedor>Quito</direccionProveedor>\r\n");
            }
            if (txtTDescuento.Text.Trim() == "")
                txtTDescuento.Text = "0";
            decimal total = v.validaNum(txtSTSImpuesto.Text) - v.validaNum(txtTDescuento.Text);
            sb.Append("<totalSinImpuestos>" + dosDecimales(Convert.ToString(total)) + "</totalSinImpuestos>\r\n");

            sb.Append("<totalDescuento>" + dosDecimales(txtTDescuento.Text) + "</totalDescuento>\r\n");
            sb.Append("<totalConImpuestos>");
            try
            {

                if (decimal.Parse(txtST12.Text) > 0)
                {
                    sb.Append("<totalImpuesto>");
                    sb.Append("<codigo>2</codigo>\r\n");
                    sb.Append("<codigoPorcentaje>" + Clases.sqlMetodos.porcentajeIva + "</codigoPorcentaje>\r\n");
                    sb.Append("<baseImponible>" + dosDecimales(txtST12.Text) + "</baseImponible>\r\n");
                    //sb.Append("<tarifa>12</tarifa>\r\n");
                    sb.Append("<valor>" + dosDecimales(txtTIVA.Text) + "</valor>\r\n");
                    sb.Append("</totalImpuesto>\r\n");
                }
            }
            catch
            {


            }

            try
            {
                if (decimal.Parse(txtST0.Text) > 0)
                {
                    sb.Append("<totalImpuesto>");
                    sb.Append("<codigo>2</codigo>\r\n");
                    sb.Append("<codigoPorcentaje>0</codigoPorcentaje>\r\n");
                    sb.Append("<baseImponible>" + dosDecimales(txtST0.Text) + "</baseImponible>\r\n");
                    sb.Append("<tarifa>0</tarifa>\r\n");
                    //sb.Append("<valor>0.00</valor>\r\n");
                    sb.Append("</totalImpuesto>\r\n");
                }

            }
            catch
            {


            }

            string formaPago = ddlTipoPago.SelectedValue;
            //string formaPago = db.FORMASDEPAGO.Single(b => b.codigo == cod).codigo;
            if (formaPago == "15")
            {
                formaPago = "20";
            }
            sb.Append("</totalConImpuestos>\r\n");
            //sb.Append("<propina>0.00</propina>\r\n");
            sb.Append("<importeTotal>" + dosDecimales(txtVTotal.Text) + "</importeTotal>\r\n");
            sb.Append("<moneda>DOLAR</moneda>\r\n");
            sb.Append("<pagos>");
            sb.Append("<pago>");
            sb.Append("<formaPago>" + formaPago + "</formaPago>\r\n");
            sb.Append("<total>" + dosDecimales(txtVTotal.Text) + "</total>\r\n");
            sb.Append("<plazo>30</plazo>\r\n");
            sb.Append("<unidadTiempo>Dias</unidadTiempo>\r\n");
            sb.Append("</pago>\r\n");
            sb.Append("</pagos>\r\n");
            sb.Append("</infoLiquidacionCompra>\r\n");
            sb.Append("<detalles>");

            foreach (GridViewRow row in gvDetalle.Rows)
            {
                sb.Append("<detalle>");
                sb.Append("<codigoPrincipal>" + row.Cells[3].Text + "</codigoPrincipal>\r\n");
                sb.Append("<descripcion>" + row.Cells[4].Text + "</descripcion>\r\n");
                sb.Append("<cantidad>" + dosDecimales(row.Cells[5].Text) + "</cantidad>\r\n");
                sb.Append("<precioUnitario>" + dosDecimales(row.Cells[6].Text) + "</precioUnitario>\r\n");
                //decimal mult;
                //mult = Convert.ToDecimal(row.Cells[4].Text) * Convert.ToDecimal(row.Cells[3].Text) * Convert.ToDecimal(row.Cells[5].Text) / 100;
                try
                {
                    sb.Append("<descuento>" + dosDecimales(row.Cells[7].Text) + "</descuento>\r\n");
                }
                catch
                {
                    sb.Append("<descuento>0.00</descuento>\r\n");
                }
                sb.Append("<precioTotalSinImpuesto>" + dosDecimales(row.Cells[8].Text) + "</precioTotalSinImpuesto>\r\n");
                sb.Append("<impuestos>");
                sb.Append("<impuesto>");
                sb.Append("<codigo>" + row.Cells[9].Text + "</codigo>\r\n");
                sb.Append("<codigoPorcentaje>" + row.Cells[9].Text + "</codigoPorcentaje>\r\n");
                sb.Append("<tarifa>" + dosDecimales(row.Cells[11].Text) + "</tarifa>\r\n");
                sb.Append("<baseImponible>" + dosDecimales(row.Cells[8].Text) + "</baseImponible>\r\n");
                sb.Append("<valor>" + dosDecimales((Convert.ToDecimal(row.Cells[13].Text) * Convert.ToDecimal(row.Cells[6].Text) / 100).ToString()) + "</valor>\r\n");
                sb.Append("</impuesto>\r\n");
                sb.Append("</impuestos>\r\n");
                sb.Append("</detalle>\r\n");
            }
            sb.Append("</detalles>\r\n");
            sb.Append("<infoAdicional>");
            if (txtDireccion.Text != "")
                sb.Append("<campoAdicional nombre=\"direccion\">" + txtDireccion.Text.Trim() + "</campoAdicional>");
            if (txtTConvencional.Text.Trim() != "")
                sb.Append("<campoAdicional nombre=\"telefono\">" + txtTConvencional.Text.Trim() + "</campoAdicional>");
            if (txtCorreo.Text.Trim() != "")
                sb.Append("<campoAdicional nombre=\"email\">" + txtCorreo.Text.Trim() + "</campoAdicional>");
            sb.Append("</infoAdicional>\r\n");
            sb.Append("</liquidacionCompra>\r\n");
            sb = sb.Replace("&", "&amp;");
            try
            {
                System.IO.StreamWriter file = new System.IO.StreamWriter(Server.MapPath(@"\archivosXml\" + nombreArchivoLiq()));
                file.WriteLine(sb.ToString());
                file.Close();
            }
            catch (Exception ex)
            {

                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('xml error:" + ex.Message + "');", true);

            }
        }
        public string devuelveNumFact()
        {
            string num = "";
            string serie = (string)Session["serie"];
            try
            {

                var listNum = db.COMPRASFACTURA.Where(a => a.serie == serie && a.tipoDocumento == "03").Max(a => a.numFactura);
                num = listNum.ToString();
                num = Convert.ToString(Convert.ToInt32(num) + 1);

            }
            catch
            {

                num = "000000001";
            }
            int cont = num.Length;
            if (num.Length < 9)
            {
                for (int i = 0; i < 9 - cont; i++)
                {
                    num = "0" + num;
                }
            }
            return num;
        }
        protected void generaAsiento()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Clases.AsientoObj a = new Clases.AsientoObj();
                string consulta;
                string cuentaDebe = "";
                string scriptext = "";
                string cuentaHaber = "";
                decimal valorDebe = 0;
                decimal valorHaber = 0;
                string concepto;
                decimal iva;
                DataTable dt;
                int idEmpresa = (int)Session["idEmpresa"];
                int numCaja = (int)Session["caja"];
                int numFac = v.validaNumInt(lblidFactura.Text);
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                int numAsiento = a.numAsiento();
                lblNumAsiento.Text = numAsiento.ToString();
                Datos.COMPRASFACTURA c = new Datos.COMPRASFACTURA();
                c = db.COMPRASFACTURA.Single(b => b.codFactura == numFac);
                Datos.PROVEEDORES p = new Datos.PROVEEDORES();
                p = db.PROVEEDORES.Single(b => b.idProveedor == c.codClientes);
                iva = v.validaNum(txtTIVA.Text);
                concepto = "NumDoc: " + c.numFactura + ", Serie: " + c.serie + ", Cliente: " + p.nombre + "";
                if (c.fchAutorizacion == null)
                {
                    scriptext = "alert('Ingrese fecha de la factura para generar el asiento');";
                    ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                    return;
                }
                DateTime fechaAsiento = c.fchAutorizacion.Value;
                if (iva > 0)
                {
                    cuentaHaber = "";
                    cuentaDebe = db.CONTACUENTASASOCIACION.Single(b => b.sec == 2).cuenta;
                    valorDebe = iva;
                    valorHaber = 0;
                    if (a.GrabaAsientoTransaccional(numFac, fechaAsiento, cuentaDebe, concepto, p.ruc, "Factura", "Compras", "", db, valorDebe, valorHaber, v.validaNumInt(c.codClientes.ToString()), 0, numAsiento, 0, 0, idEmpresa, 0, 0, "") == "Error")
                    {
                        scriptext = "alert('Error, la transacci�n no se realiz�. Int�ntelo nuevamente o comun�quese con sistemas..!!!');";
                        ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                        return;
                    }
                    iva = 0;
                }

                consulta = "select sum(precioProducto) as precio, sum(valorTProducto) as total, productotipo.cuentaHaber, sum(valoriva) as valoriva, sum(descuento) as descuento FROM comprasdetallefac inner join producto on codigo = codProducto inner join productotipo on idClasificacion = idTipoProducto where codFactura = " + numFac + " GROUP BY productotipo.cuentaHaber";

                dt = sql.EjecutarConsulta(consulta, null).Tables[0];
                for (int j = 0; j < dt.Rows.Count; j++)
                {
                    cuentaDebe = dt.Rows[j]["cuentaHaber"].ToString();
                    decimal valor = v.validaNum(dt.Rows[j]["total"].ToString());
                    decimal descuento = v.validaNum(dt.Rows[j]["descuento"].ToString());

                    iva = v.validaNum(dt.Rows[j]["valoriva"].ToString());
                    var fecha = fechaAsiento;


                    valorDebe = valor - iva;
                    valorHaber = 0;
                    if (a.GrabaAsientoTransaccional(numFac, fechaAsiento, cuentaDebe, concepto, p.ruc, "Factura", "Compras", "", db, valorDebe, valorHaber, v.validaNumInt(c.codClientes.ToString()), 0, numAsiento, 0, 0, idEmpresa, 0, 0, "") == "Error")
                    {
                        scriptext = "alert('Error, la transacci�n no se realiz�. Int�ntelo nuevamente o comun�quese con sistemas..!!!');";
                        ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                        return;
                    }
                    if (descuento > 0m)
                    {

                        cuentaDebe = db.CONTACUENTASASOCIACION.Single(b => b.sec == 6).cuenta;

                        valorDebe = descuento;
                        valorHaber = 0;
                        if (a.GrabaAsientoTransaccional(numFac, fechaAsiento, cuentaDebe, concepto, txtTIdentificacion.Text, "Factura", "Compras", "", db, valorDebe, valorHaber, v.validaNumInt(c.codClientes.ToString()), 0, numAsiento, 0, 0, idEmpresa, 0, 0, "") == "Error")
                        {
                            scriptext = "alert('Error, la transacci�n no se realiz�. Int�ntelo nuevamente o comun�quese con sistemas..!!!');";
                            ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                            return;
                        }
                    }
                }

                try
                {
                    cuentaHaber = db.CONTACUENTASASOCIACION.Single(b => b.sec == 3).cuenta;
                }

                catch
                {

                }
                valorDebe = 0;
                valorHaber = v.validaNum(txtSTSImpuesto.Text);
                if (a.GrabaAsientoTransaccional(numFac, fechaAsiento, cuentaHaber, concepto, p.ruc, "Factura", "Compras", "", db, valorDebe, valorHaber, v.validaNumInt(c.codClientes.ToString()), 0, numAsiento, 0, 0, idEmpresa, 0, 0, "") == "Error")
                {
                    scriptext = "alert('Error, la transacci�n no se realiz�. Int�ntelo nuevamente o comun�quese con sistemas..!!!');";
                    ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                    return;
                }
                db.SaveChanges();
            }
        }
        protected void txtDiasPlazo_TextChanged(object sender, EventArgs e)
        {
            if (txtFechaFactura.SelectedDate == null)
            {
                ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Ingrese fecha de la factura');", true);
                return;
            }
            Clases.valida v = new Clases.valida();
            DateTime fecha;
            int numDias = v.validaNumInt(txtDiasPlazo.Text);
            DateTime fechaFactura = Convert.ToDateTime(txtFechaFactura.SelectedDate);
            fecha = fechaFactura.AddDays(numDias);

            if (fecha.DayOfWeek.ToString().Equals("Sunday") || fecha.DayOfWeek.ToString().Equals("Domingo"))
            {
                fecha = fecha.AddDays(1);
            }
            if (fecha.DayOfWeek.ToString().Equals("Saturday") || fecha.DayOfWeek.ToString().Equals("Sabado"))
            {
                fecha = fecha.AddDays(2);
            }
            txtFechaVencimiento.SelectedDate = fecha;
        }
        public DataTable TablaIvaDesglose()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("C�digo", typeof(string));
            dt.Columns.Add("Concepto", typeof(string));
            dt.Columns.Add("Valor", typeof(string));
            return dt;
        }
        public DataTable TablaRet()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("C�digo", typeof(string));
            dt.Columns.Add("Base Parcial", typeof(string));
            dt.Columns.Add("Porcentaje", typeof(string));
            dt.Columns.Add("Detalle", typeof(string));
            dt.Columns.Add("Valor Retenido", typeof(string));
            return dt;
        }
        public DataTable TablaCuotas()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("N� Cuota", typeof(string));
            dt.Columns.Add("Fecha Pago", typeof(string));
            dt.Columns.Add("Valor", typeof(string));
            return dt;
        }
        public DataTable agregarCuotas(string numCuota, string fecha, string valor, bool nuevo, DataTable dt)
        {

            if (nuevo == true)
            {
                dt = TablaCuotas();
                DataRow Row1;
                Row1 = dt.NewRow();
                Row1["N� Cuota"] = numCuota;
                Row1["Fecha Pago"] = fecha;
                Row1["Valor"] = valor;
                dt.Rows.Add(Row1);
                return dt;

            }
            else
            {
                DataRow Row1;
                Row1 = dt.NewRow();
                Row1["N� Cuota"] = numCuota;
                Row1["Fecha Pago"] = fecha;
                Row1["Valor"] = valor;
                dt.Rows.Add(Row1);
                return dt;
            }
        }
        public DataTable agregarRete(string codigo, string baseP, string porcentaje, string detalle, bool nuevo, DataTable dt)
        {

            if (nuevo == true)
            {
                dt = TablaRet();
                DataRow Row1;
                Row1 = dt.NewRow();
                Row1["C�digo"] = codigo;
                Row1["Base Parcial"] = baseP;
                Row1["Porcentaje"] = porcentaje;
                Row1["Detalle"] = detalle;
                Row1["Valor Retenido"] = (v.validaNum(baseP) * v.validaNum(porcentaje) / 100).ToString();
                dt.Rows.Add(Row1);
                return dt;

            }
            else
            {
                DataRow Row1;
                Row1 = dt.NewRow();
                Row1["C�digo"] = codigo;
                Row1["Base Parcial"] = baseP;
                Row1["Porcentaje"] = porcentaje;
                Row1["Detalle"] = detalle;
                Row1["Valor Retenido"] = (v.validaNum(baseP) * v.validaNum(porcentaje) / 100).ToString();
                dt.Rows.Add(Row1);
                return dt;
            }
        }
        public DataTable agregarIvaDesglose(string codigo, string concepto, string valor, bool nuevo, DataTable dt)
        {

            if (nuevo == true)
            {
                dt = TablaIvaDesglose();
                DataRow Row1;
                Row1 = dt.NewRow();
                Row1["C�digo"] = codigo;
                Row1["Concepto"] = concepto;
                Row1["Valor"] = valor;
                dt.Rows.Add(Row1);
                return dt;

            }
            else
            {
                DataRow Row1;
                Row1 = dt.NewRow();
                Row1["C�digo"] = codigo;
                Row1["Concepto"] = concepto;
                Row1["Valor"] = valor;
                dt.Rows.Add(Row1);
                return dt;
            }
        }




        private void grabaCuotas(int idCompra)
        {
            if (grdCuotas.Items.Count > 0)
            {
                Datos.COMPRASCUOTAS d = new Datos.COMPRASCUOTAS();
                for (int i = 0; i < grdCuotas.Items.Count; i++)
                {
                    try
                    {
                        decimal valor = v.validaNum(grdCuotas.Items[i].Cells[5].Text);
                        int numCuota = v.validaNumInt(grdCuotas.Items[i].Cells[3].Text);
                        DateTime fecha = Convert.ToDateTime(grdCuotas.Items[i].Cells[4].Text);
                        d.idCompra = idCompra;
                        d.numCuota = numCuota;
                        d.valor = valor;
                        d.fecha = fecha;
                        db.COMPRASCUOTAS.Add(d);
                        db.SaveChanges();
                    }
                    catch
                    {

                    }

                }

            }
        }
        private void calculoSaldoCuotas()
        {
            decimal res = 0;
            decimal rete = 0;
            for (int i = 0; i < grdCuotas.Items.Count; i++)
            {
                res += v.validaNum(grdCuotas.Items[i].Cells[5].Text);
            }
            //sumar el valor de la retenci�n nueva para el c�lculo de las cuotas
            //for (int i = 0; i < grdRete.Items.Count; i++)
            //{
            //    rete += v.validaNum(grdRete.Items[i].Cells[7].Text);
            //}
            try
            {
                lblCuotasRete.Text = rete.ToString();
                lblCuotasNum.Text = txtNumCuotas.Text;
                lblSaldoCuotas.Text = (v.validaNum(txtVTotal.Text) - rete - res).ToString();
            }
            catch
            {

            }

        }



        protected void txtNumCuotas_TextChanged(object sender, EventArgs e)
        {
            if (v.validaNumInt(txtNumCuotas.Text) > 1)
            {
                pnlRete.Visible = false;
                pnlCuotas.Visible = true;
                string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                try
                {
                    calculoSaldoCuotas();
                }
                catch
                {

                }
            }
        }

        protected void Button1_Click(object sender, EventArgs e)
        {
            Boolean estado = false;
            if (v.validaNum(txtCuotas.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese valor');", true);

                return;
            }
            if (Session["dtCuotas"] == null)
            {
                estado = true;
                Session["dtCuotas"] = agregarCuotas("1", txtFechaCuotas.SelectedDate.ToString(), txtCuotas.Text, estado, null);
            }
            else
            {
                DataTable dt = (DataTable)(Session["dtCuotas"]);
                Session["dtCuotas"] = agregarCuotas(dt.Rows.Count.ToString(), txtFechaCuotas.SelectedDate.ToString(), txtCuotas.Text, estado, dt);
            }


            grdCuotas.DataSource = Session["dtCuotas"];
            grdCuotas.DataBind();
            calculoSaldoCuotas();
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }

        protected void grdCuotas_DeleteCommand(object sender, GridCommandEventArgs e)
        {
            int index = Convert.ToInt32(e.Item.ItemIndex);
            DataTable dt = Session["dtCuotas"] as DataTable;
            dt.Rows[index].Delete();

            grdCuotas.DataSource = dt;
            grdCuotas.DataBind();
            Session["dtCuotas"] = dt;
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            try
            {
                calculoSaldoCuotas();
            }
            catch
            {

            }
        }
        protected int grabaStock()
        {
            int idProd = v.validaNumInt(txtCProducto.Text);
            int idUser = (int)Session["userId"];
            int idSucursal = (int)Session["idSucursal"];
            int idEmpresa = (int)Session["idEmpresa"];
            sqlMetodos sql = new sqlMetodos();
            string tipo = "";
            int idBodega = 0;
            try
            {
                idBodega = int.Parse(ddlBodega.SelectedValue);
            }
            catch
            {

            }

            tipo = "ENTRADA";
            foreach (GridViewRow row in gvDetalle.Rows)
            {
                int cantidad = v.validaNumInt(row.Cells[5].Text.Split('.')[0]);
                idProd = v.validaNumInt(row.Cells[3].Text);
                string estado = "update";
                Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
                Datos.PRODSTOCK k = new Datos.PRODSTOCK();
                //TextBox lote = (TextBox)row.FindControl("txtLoteGrd");
                //RadDatePicker fecCadu = (RadDatePicker)row.FindControl("txtFechaCaducaGrd");
                try
                {
                    k = db.PRODSTOCK.Single(a => a.idProd == idProd && a.idSucursal == idSucursal && a.idBodega == idBodega);
                }
                catch
                {
                    estado = "insert";
                }
                //Convert.ToDecimal(sql.devuelveCostoPromedio(idProd, idSucursal, 1, idBodega))
                string tipoProd = db.PRODUCTO.Single(a => a.CODIGO == idProd).TIPO_PRODUCTO;
                if (tipoProd == "S")
                    continue;
                decimal pvp = 0;
                try
                {
                    pvp = v.validaNum(db.PRODUCTO.Single(a => a.CODIGO == idProd).VALOR_UNITARIO.ToString());
                }
                catch
                {


                }
                //DateTime? fechaCaduca = null;
                //try
                //{
                //    if (fecCadu.SelectedDate != null)
                //        fechaCaduca = Convert.ToDateTime(fecCadu.SelectedDate);
                //}
                //catch
                //{
                //    //fechaCaduca = DateTime.Today;
                //}
                sql.grabaProdStock(idProd, pvp, idSucursal, v.validaNumInt(ddlBodega.SelectedValue), idUser,
                              0, 0, v.validaNum(row.Cells[6].Text), cantidad, estado, tipo, idEmpresa);
                grabaKardex(idProd, cantidad, pvp, HttpUtility.HtmlDecode(row.Cells[14].Text), v.validaNum(row.Cells[6].Text), "", null);
            }
            return 1;

        }
        private int grabaKardex(int idProd, int cantidad, decimal precio, string barras, decimal costo, string lote, DateTime? fechaCaduca)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            int idUser = (int)Session["userId"];
            int idSucursal = (int)Session["idSucursal"];
            int idEmpresa = (int)Session["idEmpresa"];
            int saldo = Clases.DatosPonderados.cantidad;
            decimal costoPromedio = Clases.DatosPonderados.costoPonderado;
            decimal costoTotal = Clases.DatosPonderados.totalPonderado;
            int proveedor = 0;
            int idBodega = 0;
            try
            {
                idBodega = int.Parse(ddlBodega.SelectedValue);
            }
            catch
            {

            }
            try
            {
                proveedor = v.validaNumInt(lblIdCliente.Text);//ponderado no va proveedor solo en fifo o con codigo de barras
            }
            catch
            {

            }

            DateTime fechaMovimiento = txtFechaFactura.SelectedDate.Value;
            int idKardex = sql.grabaKardex("CP", v.validaNumInt(lblidFactura.Text), idProd, cantidad, fechaMovimiento, precio,
               costo, saldo, idSucursal, idBodega, idUser, barras, fechaCaduca, "", "ENTRADA", false, costoPromedio, proveedor, 0, 0,
               costo * cantidad, 0, costoTotal, 0, "insert", txtSerie.Text.Trim(), lote, idEmpresa, 0);
            sql.EjecutarComando("update PRODUCTOKARDEX set idKardex = " + idKardex + " where sec = " + idKardex + "", null);

            return 1;
        }

        protected void btnAceptarXml_Click(object sender, EventArgs e)
        {
            try
            {
                lblTipoProd.Text = "Homologar";
                if (fluSinOrdenXml.HasFile)
                {
                    btnLimpiar_Click(null, null);
                    Session["dt"] = null;
                    var listaProd = new List<DetalleFacturaCompraObj>();
                    string nombreArchivo = Path.GetFileName(fluSinOrdenXml.FileName);
                    string rutaXml = AspxMvc.Clases.OneDriveStorageService.SubirStreamSinCliente("COMPRAS", "XML", nombreArchivo, fluSinOrdenXml.PostedFile.InputStream, fluSinOrdenXml.PostedFile.ContentLength);
                    lblUrl.Text = rutaXml;
                    cargaProv(rutaXml);
                    return;
                }
            }

            catch (Exception ex)
            {

                var e1 = ex;

            }
            if (txtClaveAcceso.Text.Length == 10 || txtClaveAcceso.Text.Length == 49 || txtClaveAcceso.Text.Length == 37)
            {
                try
                {
                    CRespuestaAutorizacionSRI archivo = new CRespuestaAutorizacionSRI();
                    CRespuestaAutorizacion resultado = new CRespuestaAutorizacion();
                    resultado = archivo.AutorizacionComprobanteoffline(txtClaveAcceso.Text.Trim());
                    XmlDocument xmlDoc = new XmlDocument();
                    xmlDoc.LoadXml(resultado.Comprobantes[0].Comprobante);
                    btnLimpiar_Click(null, null);
                    cargaProvClave(xmlDoc);
                }
                catch
                {

                }
            }
            else
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese una clave v�lida');", true);

            }
        }
        public void cargaProv(string nombreArchivo)
        {
            string scriptext;
            var sql = new sqlMetodos();
            var listaDetalle = new List<DetalleFacturaCompraObj>();
            var listaProd = new List<DetalleFacturaCompraObj>();
            var doc = new XmlDocument();
            if (AspxMvc.Clases.OneDriveStorageService.EsReferencia(nombreArchivo))
            {
                try
                {
                    byte[] xmlBytes = AspxMvc.Clases.OneDriveStorageService.DescargarBytes(nombreArchivo);
                    using (var msXml = new MemoryStream(xmlBytes))
                        doc.Load(msXml);
                }
                catch
                {
                }
            }
            else
            {
                string fullNameLocal = Server.MapPath(@"archivosXmlCompras\" + nombreArchivo);
                try
                {
                    doc.Load(fullNameLocal);
                }
                catch
                {
                }
            }
            string fullName = AspxMvc.Clases.OneDriveStorageService.EsReferencia(nombreArchivo)
                ? nombreArchivo
                : Server.MapPath(@"archivosXmlCompras\" + nombreArchivo);

            try
            {

                listaDetalle = cargarObjeto(doc, fullName);

                string idFactura = txtNumDocumento.Text;
                string serie = txtSerie.Text;
                string ruc = txtTIdentificacion.Text;

                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {

                    var query = from c in db.COMPRASFACTURA
                                join
                                p in db.PROVEEDORES on c.codClientes equals p.idProveedor
                                where c.numFactura == idFactura & c.serie == serie & p.ruc == ruc
                                select c;

                    if (query.Count() > 0)
                    {

                        scriptext = "alert('Factura ya se encuentra registrada');";
                        ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                        btnLimpiar_Click(null, null);
                        return;

                    }

                }

                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {

                    var query = from p in db.PROVEEDORES
                                where p.ruc == ruc
                                select p;

                    if (query.Count() == 0)
                    {
                        lblIdCliente.Text = "";
                        scriptext = "alert('Proveedor no registrado');";
                        ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                        //btnLimpiar_Click(null, null);
                        //return;

                    }
                    else
                    {
                        foreach (var a in query)
                        {
                            lblIdCliente.Text = a.idProveedor.ToString();
                        }
                    }

                }

                string consulta = "";
                DataTable dt;
                string tipo = "";



                Session["lista"] = listaDetalle;

                foreach (var p in listaDetalle)
                {
                    consulta = "select ruc from productoHomologado where codigo = '" + p.Codigoprincipal + "' and ruc = '" + txtTIdentificacion.Text + "'";
                    dt = sql.EjecutarConsulta(consulta, null).Tables[0];
                    if (dt.Rows.Count == 0)
                    {
                        var prodObj = new DetalleFacturaCompraObj();
                        prodObj.BaseImponible = p.BaseImponible;
                        prodObj.Cantidad = p.Cantidad;
                        prodObj.Codigoprincipal = p.Codigoprincipal;
                        prodObj.Descripcion = p.Descripcion;
                        prodObj.Descuento = p.Descuento;
                        prodObj.PrecioTotalSinImpuesto = p.PrecioTotalSinImpuesto;
                        prodObj.PrecioUnitario = p.PrecioUnitario;
                        prodObj.Tarifa = p.Tarifa;
                        prodObj.Valor = p.Valor;
                        listaProd.Add(prodObj);
                    }
                }



                if (listaProd.Count > 0)
                {

                    scriptext = "alert('Existen productos no homologados..!!!');";
                    ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);

                    rdgNoHomologados.DataSource = listaProd;
                    rdgNoHomologados.DataBind();

                    pnlTabla.Visible = true;
                    pnlProd.Visible = false;
                    scriptext = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                    ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", scriptext, true);
                }

                else
                {
                    cargarGridXml(listaDetalle);
                }
            }

            catch (Exception ex)
            {
                string err = ex.Message;
            }
            return;
        }
        public void cargaProvClave(XmlDocument xml)
        {
            string scriptext;
            var sql = new sqlMetodos();
            var listaDetalle = new List<DetalleFacturaCompraObj>();
            var listaProd = new List<DetalleFacturaCompraObj>();
            var doc = new XmlDocument();

            try
            {
                listaDetalle = cargarObjetoClave(xml, "");
                string idFactura = txtNumDocumento.Text;
                string serie = txtSerie.Text;
                string ruc = txtTIdentificacion.Text;

                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {

                    var query = from c in db.COMPRASFACTURA
                                join
                                p in db.PROVEEDORES on c.codClientes equals p.idProveedor
                                where c.numFactura == idFactura & c.serie == serie & p.ruc == ruc
                                select c;

                    if (query.Count() > 0)
                    {

                        scriptext = "alert('Factura ya se encuentra registrada');";
                        ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                        btnLimpiar_Click(null, null);
                        return;

                    }

                }

                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {

                    var query = from p in db.PROVEEDORES
                                where p.ruc == ruc
                                select p;

                    if (query.Count() == 0)
                    {
                        lblIdCliente.Text = "";
                        scriptext = "alert('Proveedor no registrado');";
                        ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                        //btnLimpiar_Click(null, null);
                        //return;

                    }
                    else
                    {
                        foreach (var a in query)
                        {
                            lblIdCliente.Text = a.idProveedor.ToString();
                        }
                    }

                }

                string consulta = "";
                DataTable dt;
                string tipo = "";



                Session["lista"] = listaDetalle;

                foreach (var p in listaDetalle)
                {
                    consulta = "select ruc from productoHomologado where codigo = '" + p.Codigoprincipal + "' and ruc = '" + txtTIdentificacion.Text + "'";
                    dt = sql.EjecutarConsulta(consulta, null).Tables[0];
                    if (dt.Rows.Count == 0)
                    {
                        var prodObj = new DetalleFacturaCompraObj();
                        prodObj.BaseImponible = p.BaseImponible;
                        prodObj.Cantidad = p.Cantidad;
                        prodObj.Codigoprincipal = p.Codigoprincipal;
                        prodObj.Descripcion = p.Descripcion;
                        prodObj.Descuento = p.Descuento;
                        prodObj.PrecioTotalSinImpuesto = p.PrecioTotalSinImpuesto;
                        prodObj.PrecioUnitario = p.PrecioUnitario;
                        prodObj.Tarifa = p.Tarifa;
                        prodObj.Valor = p.Valor;
                        listaProd.Add(prodObj);
                    }
                }



                if (listaProd.Count > 0)
                {

                    scriptext = "alert('Existen productos no homologados..!!!');";
                    ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);

                    rdgNoHomologados.DataSource = listaProd;
                    rdgNoHomologados.DataBind();

                    pnlTabla.Visible = true;
                    pnlProd.Visible = false;
                    scriptext = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                    ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", scriptext, true);
                }

                else
                {
                    cargarGridXml(listaDetalle);
                }
            }

            catch (Exception ex)
            {
                string err = ex.Message;
            }
            return;
        }
        public List<DetalleFacturaCompraObj> cargarObjetoClave(XmlDocument d, string nombreArchivo)
        {
            string codDoc = "";
            sqlMetodos sql = new sqlMetodos();
            XDocument FacturaXML = ConvertXmlDocXdoc.ToXDocument(d);
            string razonSocial, nombreComercial, ruc, claveAccesoXML, estab, ptoEmi, secuencial;

            razonSocial = (from item in FacturaXML.Descendants("razonSocial")
                           select item.Value).FirstOrDefault();
            nombreComercial = (from item in FacturaXML.Descendants("nombreComercial")
                               select item.Value).FirstOrDefault();
            codDoc = (from item in FacturaXML.Descendants("codDoc")
                      select item.Value).FirstOrDefault();
            txtNombre.Text = nombreComercial;
            txtRazon.Text = razonSocial;
            ruc = (from item in FacturaXML.Descendants("ruc")
                   select item.Value).FirstOrDefault();
            txtTIdentificacion.Text = ruc;
            try
            {
                Datos.PROVEEDORES p = new Datos.PROVEEDORES();
                try
                {

                    p = db.PROVEEDORES.Single(a => a.ruc == ruc);
                    lblIdCliente.Text = p.idProveedor.ToString();
                    txtTIdentificacion.Text = p.ruc;
                    txtTConvencional.Text = p.telefono;
                    txtCorreo.Text = p.email;
                    txtNombre.Text = p.nombre;
                    txtDireccion.Text = p.direccion;
                }
                catch
                {
                    Clases.CConsultaSri r = new Clases.CConsultaSri();
                    Clases.DatosPersonaSri rucDto = new DatosPersonaSri();
                    rucDto = r.GetRucSri(txtTIdentificacion.Text);
                    if (rucDto.numeroRuc.Trim() != "")
                    {

                        sql.grabarProveedor(rucDto.numeroRuc, rucDto.razonSocial, (string)rucDto.nombreComercial, rucDto.estadoPersonaNatural, (string)rucDto.estadoSociedad, rucDto.claseContribuyente
                        , rucDto.obligado, rucDto.actividadContribuyente, rucDto.Persona_MiPyme.clasificacionMiPyme, rucDto.personaEstablecimientos[0].direccionCompleta);
                        Datos.PROVEEDORES cl = new Datos.PROVEEDORES();
                        string rucDt = rucDto.numeroRuc;
                        cl = db.PROVEEDORES.Single(a => a.ruc == rucDt && a.estado == "S");
                        lblIdCliente.Text = Convert.ToString(cl.idProveedor);
                        txtTIdentificacion.Text = rucDto.numeroRuc;
                        txtDireccion.Text = rucDto.personaEstablecimientos[0].direccionCompleta;
                        txtNombre.Text = rucDto.razonSocial;
                    }
                }

            }
            catch
            {

            }
            txtRuc.Text = ruc;
            estab = (from item in FacturaXML.Descendants("estab")
                     select item.Value).FirstOrDefault();
            ptoEmi = (from item in FacturaXML.Descendants("ptoEmi")
                      select item.Value).FirstOrDefault();
            txtSerie.Text = estab + ptoEmi;
            claveAccesoXML = (from item in FacturaXML.Descendants("claveAcceso")
                              select item.Value).FirstOrDefault();
            txtAutorizacion.Text = claveAccesoXML;
            secuencial = (from item in FacturaXML.Descendants("secuencial")
                          select item.Value).FirstOrDefault();
            txtNumDocumento.Text = secuencial;
            string fechaEmision, totalSinImpuestos, totalDescuento, propina, importeTotal, moneda, formaPago, total;
            try
            {
                fechaEmision = (from item in FacturaXML.Descendants("fechaEmision")
                                select item.Value).FirstOrDefault();
                var fechaArr = fechaEmision.Split('/');
                var fechaEmision1 = new DateTime(v.validaNumInt(fechaArr[2]), v.validaNumInt(fechaArr[1]), v.validaNumInt(fechaArr[0]));
                txtFechaFactura.SelectedDate = Convert.ToDateTime(fechaEmision1);
            }
            catch
            {

            }

            totalSinImpuestos = (from item in FacturaXML.Descendants("totalSinImpuestos")
                                 select item.Value).FirstOrDefault();
            txtSTSImpuesto.Text = totalSinImpuestos;
            totalDescuento = (from item in FacturaXML.Descendants("totalDescuento")
                              select item.Value).FirstOrDefault();
            txtTDescuento.Text = totalDescuento;

            string codigoPorcentajexml, baseImponiblexml, valorxml;

            decimal sumaIVA = 0m;
            foreach (XElement xmltotalImpuesto in FacturaXML.Descendants("totalImpuesto"))
            {
                codigoPorcentajexml = xmltotalImpuesto.Element("codigoPorcentaje").Value;
                baseImponiblexml = xmltotalImpuesto.Element("baseImponible").Value;
                valorxml = xmltotalImpuesto.Element("valor").Value;
                if (codigoPorcentajexml == "2" || codigoPorcentajexml == "4" || codigoPorcentajexml == "5" || codigoPorcentajexml == "8")
                {
                    sumaIVA = v.validaNum(valorxml);
                    txtST12.Text = baseImponiblexml;
                }
                if (codigoPorcentajexml == "0")
                {
                    txtST0.Text = baseImponiblexml;
                }
            }
            txtTIVA.Text = sumaIVA.ToString();
            propina = (from item in FacturaXML.Descendants("propina")
                       select item.Value).FirstOrDefault();
            importeTotal = (from item in FacturaXML.Descendants("importeTotal")
                            select item.Value).FirstOrDefault();
            txtVTotal.Text = importeTotal;
            moneda = (from item in FacturaXML.Descendants("moneda")
                      select item.Value).FirstOrDefault();
            formaPago = (from item in FacturaXML.Descendants("formaPago")
                         select item.Value).FirstOrDefault();
            total = (from item in FacturaXML.Descendants("total")
                     select item.Value).FirstOrDefault();
            var listaDetalle = new List<DetalleFacturaCompraObj>();
            XmlNode nodeInfoDetalles = d.SelectSingleNode("//detalles");

            foreach (XmlNode n in nodeInfoDetalles.ChildNodes)
            {
                var det = new DetalleFacturaCompraObj();
                det.Codigoprincipal = n["codigoPrincipal"].InnerText;
                det.Descripcion = n["descripcion"].InnerText;
                det.Cantidad = n["cantidad"].InnerText;
                det.PrecioUnitario = n["precioUnitario"].InnerText;
                det.Descuento = n["descuento"].InnerText;
                det.PrecioTotalSinImpuesto = n["precioTotalSinImpuesto"].InnerText;
                det.BaseImponible = n["impuestos"]["impuesto"]["baseImponible"].InnerText;
                det.Valor = n["impuestos"]["impuesto"]["valor"].InnerText;
                det.Tarifa = n["impuestos"]["impuesto"]["tarifa"].InnerText;
                listaDetalle.Add(det);
            }
            var myCI = new CultureInfo("en-US", false);
            DataSet dsdatos;

            string consulta = "";
            try
            {
                txtTIVA.Text = sumaIVA.ToString();
                DataTable dt;
                //string scriptext;
                consulta = "Select ruc from proveedores WHERE RUC = '" + txtTIdentificacion.Text + "' and estado = 'S'";
                dsdatos = sql.EjecutarConsulta(consulta, null);
                dt = dsdatos.Tables[0];
                if (dt.Rows.Count == 0)
                {
                    //scriptext = "alert(' Ruc: " + txtTIdentificacion.Text + " no se encuentra registrado en el sistema, cliente no encontrado');";
                    //ScriptManager.RegisterStartupScript(this.Page, typeof(string), "Mensaje", scriptext, true);
                    string script = "function f(){$find(\"" + rdwProv.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                    ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                    //return null;

                }
            }

            catch (Exception ex)
            {
                var e = ex;
            }
            return listaDetalle;
        }
        public List<DetalleFacturaCompraObj> cargarObjeto(XmlDocument d, string nombreArchivo)
        {

            var myCI = new CultureInfo("en-US", false);
            DataSet dsdatos;
            sqlMetodos sql = new sqlMetodos();
            string consulta = "";
            var listaDetalle = new List<DetalleFacturaCompraObj>();
            try
            {
                var xdoc = new XmlDocument();
                XmlNodeList xmlRootNode = d.GetElementsByTagName("comprobante");
                string Sxml = xmlRootNode.Item(0).InnerText;
                xdoc.LoadXml(Sxml);
                XmlNodeList NodeAut = d.GetElementsByTagName("numeroAutorizacion");
                txtAutorizacion.Text = NodeAut[0].InnerXml;
                XmlNode rucNode = xdoc.SelectSingleNode("//ruc");
                txtTIdentificacion.Text = rucNode.InnerText;
                txtRuc.Text = rucNode.InnerText;
                XmlNode razonSocial = xdoc.SelectSingleNode("//razonSocial");
                txtNombre.Text = razonSocial.InnerXml;
                txtRazon.Text = razonSocial.InnerXml;
                XmlNode nombreComercial = xdoc.SelectSingleNode("//nombreComercial");
                txtNomComercial.Text = nombreComercial.InnerText;
                XmlNode fechaEmision = xdoc.SelectSingleNode("//fechaEmision");
                string codDocumento = "";
                try
                {
                    XmlNode codDoc = xdoc.SelectSingleNode("//fechaEmision");
                    codDocumento = razonSocial.InnerXml;

                }
                catch
                {

                }
                try
                {
                    //txtFechaFactura.SelectedDate = Convert.ToDateTime(Convert.ToDateTime(fechaEmision.InnerXml).ToString("dd/MM/yyyy"));
                    var fechaArr = fechaEmision.InnerText.Split('/');
                    var fechaEmision1 = new DateTime(v.validaNumInt(fechaArr[2]), v.validaNumInt(fechaArr[1]), v.validaNumInt(fechaArr[0]));
                    txtFechaFactura.SelectedDate = Convert.ToDateTime(fechaEmision1);
                }
                catch
                {

                }

                XmlNode establecimiento = xdoc.SelectSingleNode("//estab");
                XmlNode puntoEmision = xdoc.SelectSingleNode("//ptoEmi");
                txtSerie.Text = establecimiento.InnerXml + puntoEmision.InnerXml;
                XmlNode dirMatriz = xdoc.SelectSingleNode("//dirMatriz");
                txtDireccion.Text = dirMatriz.InnerXml;
                txtDir.Text = dirMatriz.InnerText;
                XmlNode nodeSec = xdoc.SelectSingleNode("//secuencial");
                txtNumDocumento.Text = nodeSec.InnerText;
                XmlNode totalSinImpuestos = xdoc.SelectSingleNode("//totalSinImpuestos");
                txtSTSImpuesto.Text = totalSinImpuestos.InnerText;
                XmlNode totalDescuento = xdoc.SelectSingleNode("//totalDescuento");
                txtTDescuento.Text = totalDescuento.InnerText;
                XmlNode iva = xdoc.SelectSingleNode("//valor");
                txtTIVA.Text = iva.InnerText;
                XmlNode importeTotal = xdoc.SelectSingleNode("//importeTotal");
                txtVTotal.Text = importeTotal.InnerText;
                XmlNode nodeInfoDetalles = xdoc.SelectSingleNode("//detalles");
                decimal sumaIVA = 0m;

                XmlNode nodeImpuestos = xdoc.SelectSingleNode("//totalConImpuestos");

                foreach (XmlNode n in nodeImpuestos.ChildNodes)
                {

                    if (n["codigoPorcentaje"].InnerText.ToString() == "2" || n["codigoPorcentaje"].InnerText.ToString() == "4" || n["codigoPorcentaje"].InnerText.ToString() == "5" || n["codigoPorcentaje"].InnerText.ToString() == "8")
                    {

                        sumaIVA = v.validaNum(n["valor"].InnerText.ToString());
                        txtST12.Text = n["baseImponible"].InnerText.ToString();

                    }

                    if (n["codigoPorcentaje"].InnerText.ToString() == "0")
                    {

                        txtST0.Text = n["baseImponible"].InnerText.ToString();

                    }

                }


                foreach (XmlNode n in nodeInfoDetalles.ChildNodes)
                {
                    var det = new DetalleFacturaCompraObj();
                    det.Codigoprincipal = n["codigoPrincipal"].InnerText;
                    det.Descripcion = n["descripcion"].InnerText;
                    det.Cantidad = n["cantidad"].InnerText;
                    det.PrecioUnitario = n["precioUnitario"].InnerText;
                    det.Descuento = n["descuento"].InnerText;
                    det.PrecioTotalSinImpuesto = n["precioTotalSinImpuesto"].InnerText;
                    det.BaseImponible = n["impuestos"]["impuesto"]["baseImponible"].InnerText;
                    det.Valor = n["impuestos"]["impuesto"]["valor"].InnerText;
                    det.Tarifa = n["impuestos"]["impuesto"]["tarifa"].InnerText;
                    listaDetalle.Add(det);
                }

                txtTIVA.Text = sumaIVA.ToString();
                DataTable dt;
                //string scriptext;
                consulta = "Select ruc from proveedores WHERE RUC = '" + txtTIdentificacion.Text + "' and estado = 'S'";
                dsdatos = sql.EjecutarConsulta(consulta, null);
                dt = dsdatos.Tables[0];
                if (dt.Rows.Count == 0)
                {
                    //scriptext = "alert(' Ruc: " + txtTIdentificacion.Text + " no se encuentra registrado en el sistema, cliente no encontrado');";
                    //ScriptManager.RegisterStartupScript(this.Page, typeof(string), "Mensaje", scriptext, true);
                    string script = "function f(){$find(\"" + rdwProv.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                    ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                    //return null;

                }
            }

            catch (Exception ex)
            {
                var e = ex;
            }
            return listaDetalle;
        }
        protected void CreaTabla()
        {
            miColumna = new System.Data.DataColumn();
            miColumna.DataType = Type.GetType("System.String");
            miColumna.ColumnName = "codigo";
            miColumna.Caption = "codigo";
            miTabla.Columns.Add(miColumna);

            miColumna = new System.Data.DataColumn();
            miColumna.DataType = Type.GetType("System.String");
            miColumna.ColumnName = "auxiliar";
            miColumna.Caption = "auxiliar";
            miTabla.Columns.Add(miColumna);

            miColumna = new System.Data.DataColumn();
            miColumna.DataType = Type.GetType("System.String");
            miColumna.ColumnName = "cantidad";
            miColumna.Caption = "cantidad";
            miTabla.Columns.Add(miColumna);

            miColumna = new System.Data.DataColumn();
            miColumna.DataType = Type.GetType("System.String");
            miColumna.ColumnName = "descripcion";
            miColumna.Caption = "descripcion";
            miTabla.Columns.Add(miColumna);

            miColumna = new System.Data.DataColumn();
            miColumna.DataType = Type.GetType("System.String");
            miColumna.ColumnName = "valor";
            miColumna.Caption = "valor";
            miTabla.Columns.Add(miColumna);

            miColumna = new System.Data.DataColumn();
            miColumna.DataType = Type.GetType("System.String");
            miColumna.ColumnName = "descuento";
            miColumna.Caption = "descuento";
            miTabla.Columns.Add(miColumna);

            miColumna = new System.Data.DataColumn();
            miColumna.DataType = Type.GetType("System.String");
            miColumna.ColumnName = "iva";
            miColumna.Caption = "iva";
            miTabla.Columns.Add(miColumna);

            miColumna = new System.Data.DataColumn();
            miColumna.DataType = Type.GetType("System.String");
            miColumna.ColumnName = "ivaValor";
            miColumna.Caption = "ivaValor";
            miTabla.Columns.Add(miColumna);

            miColumna = new System.Data.DataColumn();
            miColumna.DataType = Type.GetType("System.String");
            miColumna.ColumnName = "total";
            miColumna.Caption = "total";
            miTabla.Columns.Add(miColumna);
        }
        public int cuantosIVAS(List<DetalleFacturaCompraObj> prods)
        {
            int ret = 0;
            try
            {

                foreach (var p in prods)
                {

                    if (!(p.Tarifa == "0"))
                    {

                        ret = ret + 1;

                    }


                }

                return ret;
            }

            catch
            {



            }

            return default;



        }

        public void cargarGridXml(List<DetalleFacturaCompraObj> prods)
        {
            int idEmpresa = (int)Session["idEmpresa"];
            try
            {
                Clases.DetallesDocumentos det = new Clases.DetallesDocumentos();
                foreach (var p in prods)
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        string codProv = p.Codigoprincipal;
                        string ruc = txtTIdentificacion.Text;
                        Datos.PRODUCTOHOMOLOGADO prod = new Datos.PRODUCTOHOMOLOGADO();
                        Datos.PRODUCTO produc = new Datos.PRODUCTO();
                        prod = db.PRODUCTOHOMOLOGADO.First(x => x.ruc == ruc && x.codigo == codProv);
                        produc = db.PRODUCTO.Single(a => a.CODIGO == prod.codigoSime);
                        string Tarifa = obtieneValorIva(produc.PORCENTAJEIMPUESTO.ToString());
                        if (Session["dt"] == null)
                        {

                            Session["dt"] = det.agregar(produc.CODIGO.ToString(), p.Cantidad, p.Descripcion, "", p.PrecioUnitario, p.Descuento, p.PrecioTotalSinImpuesto, produc.CODIGOIMPUESTO, produc.PORCENTAJEIMPUESTO, true, Tarifa, null, p.PrecioUnitario, "noincluido", "Valor", txtBarras.Text, "", "", "", "", 0, 0, "", "");
                        }
                        else
                        {
                            DataTable dt = (Session["dt"]) as DataTable;
                            Session["dt"] = det.agregar(produc.CODIGO.ToString(), p.Cantidad, p.Descripcion, "", p.PrecioUnitario, p.Descuento, p.PrecioTotalSinImpuesto, produc.CODIGOIMPUESTO, produc.PORCENTAJEIMPUESTO, false, Tarifa, dt, p.PrecioUnitario, "noincluido", "Valor", txtBarras.Text, "", "", "", "", 0, 0, "", "");
                        }

                    }

                }
                this.gvDetalle.DataSource = Session["dt"];
                this.gvDetalle.DataBind();

                columnasInvisibles();

            }

            catch
            {

            }


        }

        protected void RadButton2_Click(object sender, EventArgs e)
        {
            var db = new Datos.DB_9AE444_facturacionAvEntities();

            for (int i = 0, loopTo = rdgNoHomologados.Items.Count - 1; i <= loopTo; i++)
            {

                RadAutoCompleteBox radAutoComplete = rdgNoHomologados.Items[i].FindControl("txtProductosBuscar") as RadAutoCompleteBox;
                if (radAutoComplete.Entries.Count == 0)
                {
                    continue;
                }
                string codigo = rdgNoHomologados.Items[i].Cells[5].Text.Trim();

                int idProducto = v.validaNumInt(radAutoComplete.Entries[0].Value);


                var productoHomologado = new Datos.PRODUCTOHOMOLOGADO();
                productoHomologado.ruc = txtTIdentificacion.Text;
                productoHomologado.idProveedor = v.validaNumInt(lblIdCliente.Text);
                productoHomologado.codigoSime = v.validaNumInt(radAutoComplete.Entries[0].Value);
                productoHomologado.costo = v.validaNum((rdgNoHomologados.Items[i].Cells[11].Text));
                productoHomologado.nombreProducto = rdgNoHomologados.Items[i].Cells[6].Text.Trim();
                productoHomologado.prod_nombreCompra = radAutoComplete.Entries[0].Text;
                productoHomologado.codigo = codigo;
                db.PRODUCTOHOMOLOGADO.Add(productoHomologado);
                db.SaveChanges();



            }

            List<DetalleFacturaCompraObj> lista = (List<DetalleFacturaCompraObj>)Session["lista"];
            cargarGridXml(lista);
        }

        protected void btnGrabProd_Click(object sender, EventArgs e)
        {
            if (ddlClasificacion.SelectedIndex == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese clasificaci�n');", true);
                string script = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                return;
            }
            Datos.PRODUCTO ps = new Datos.PRODUCTO();

            if (txtNProducto.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese nombre del producto');", true);
                string script = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                return;

            }

            txtVUnitario.Text = txtVUnitario.Text.Replace(",", ".");

            try
            {
                string nombre = txtNProducto.Text;
                ps = db.PRODUCTO.Single(ap => ap.NOMBRE == nombre && ap.estado == "A");
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Producto ya existe');", true);
                string script = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                return;
            }
            catch
            {


            }
            GrabarProducto();
            pnlProd.Visible = false;
            pnlTabla.Visible = true;
            if (lblTipoProd.Text == "Homologar")
            {
                string script = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            }
        }

        public int GrabarProducto()
        {
            try
            {
                int idUser = (int)Session["userId"];
                int idEmpresa = (int)Session["idEmpresa"];
                int idSucursal = (int)Session["idSucursal"];
                Datos.PRODUCTO ps = new Datos.PRODUCTO();
                ps.COD_AUXILIAR = txtCAuxiliar.Text;
                ps.CODIGO_PRINCIPAL = txtBarrasProd.Text.Trim();
                ps.NOMBRE = txtNProducto.Text;
                ps.VALOR_UNITARIO = v.validaNum(txtVUnitario.Text);
                ps.CODIGOIMPUESTO = ddlCodImpProd.SelectedValue;
                ps.PORCENTAJEIMPUESTO = ddlPorImp.SelectedValue;
                ps.usuario = idUser;
                ps.idEmpresa = idEmpresa;
                ps.idSucursal = idSucursal;
                ps.estado = "A";
                ps.grupo = v.validaNumInt(ddlClasificacion.SelectedValue);
                ps.idClasificacion = v.validaNumInt(ddlClasificacion.SelectedValue);
                ps.idMarca = v.validaNumInt(ddlMarca.SelectedValue);
                ps.idSubclasificacion = v.validaNumInt(ddlSubClasificacion.SelectedValue);
                ps.facturable = "S";
                ps.TIPO_PRODUCTO = DllBienServicio.SelectedValue;
                ps.observacion = txtObs.Text;
                db.PRODUCTO.Add(ps);
                db.SaveChanges();
                if (lblTipoProd.Text == "Agregar")
                {
                    txtDescripcion.Entries.Insert(0, new AutoCompleteBoxEntry(ps.NOMBRE, ps.CODIGO.ToString()));
                    txtDescripcion_EntryAdded(null, null);
                }
                else
                {
                    RadAutoCompleteBox a = (RadAutoCompleteBox)rdgNoHomologados.Items[v.validaNumInt(lblIndexHomo.Text)].FindControl("txtProductosBuscar");
                    a.Entries.Clear();
                    a.Entries.Insert(0, new AutoCompleteBoxEntry(ps.NOMBRE, ps.CODIGO.ToString()));
                }
                return ps.CODIGO;
            }
            catch
            {
                return -1;
            }
        }

        protected void Button6_Click(object sender, EventArgs e)
        {
            string script = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            pnlTabla.Visible = false;
            pnlProd.Visible = true;
            lblTipoProd.Text = "Agregar";
        }

        protected void ddlClasificacion_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargaSubclasificacion();
            cargaMarca();
            ddlSubClasificacion.Focus();
            string script = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        public void cargaClasificacionPrincipal()
        {
            try
            {
                var t = db.PRODUCTOTIPO.Where(a => a.estado == "S").OrderBy(a => a.descripción).ToList();
                ddlClasificacion.DataTextField = "descripción";
                ddlClasificacion.DataValueField = "idtipoProducto";
                ddlClasificacion.DataSource = t;
                ddlClasificacion.DataBind();
                ddlClasificacion.Items.Insert(0, "Seleccione Clasificaci�n");
                if (ddlClasificacion.Items.Count == 1)
                {
                    ddlClasificacion.Enabled = false;

                }
                else
                {
                    ddlClasificacion.Enabled = true;
                }
            }
            catch
            {

            }

        }
        public void cargaMarca()
        {

            ddlMarca.DataTextField = "descripcion";
            ddlMarca.DataValueField = "idmarca";
            ddlMarca.DataSource = db.PRODUCTOMARCA.Where(a => a.estado == "S").OrderBy(a => a.descripcion).ToList();
            ddlMarca.DataBind();
            ddlMarca.Items.Insert(0, "Seleccione Marca");
            if (ddlMarca.Items.Count == 1)
            {
                ddlMarca.Enabled = false;

            }
            else
            {
                ddlMarca.Enabled = true;
            }
        }
        public void cargaSubclasificacion()
        {
            int idClasificacion = v.validaNumInt(ddlClasificacion.SelectedValue);
            this.ddlSubClasificacion.DataTextField = "descripcion";
            ddlSubClasificacion.DataValueField = "idsubTipo";
            ddlSubClasificacion.DataSource = db.PRODUCTOSUBTIPO.Where(a => a.estado == "S" && a.idTipoProducto == idClasificacion).OrderBy(a => a.descripcion).ToList();
            ddlSubClasificacion.DataBind();
            ddlSubClasificacion.Items.Insert(0, "Seleccione Subclasificaci�n");
            if (ddlSubClasificacion.Items.Count == 1)
            {
                ddlSubClasificacion.Enabled = false;

            }
            else
            {
                ddlSubClasificacion.Enabled = true;
            }


        }

        protected void Button5_Click(object sender, EventArgs e)
        {
            if (txtRazon.Text.Trim() == "")
            {
                ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Ingrese Raz�n Social');", true);
                return;
            }
            if (v.validaNumInt(lblIdCliente.Text) == 0)
            {
                try
                {
                    var p = db.PROVEEDORES.Where(a => a.ruc == txtRuc.Text);
                    if (p.ToList().Count > 0)
                    {
                        ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Ruc ya fue ingresado');", true);
                        return;
                    }
                }
                catch
                {

                }
                List<Datos.PROVEEDORES> ls = db.PROVEEDORES.Where(a => a.nombre == txtRazon.Text).ToList();
                if (ls.Count > 0)
                {
                    ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Error, Proveedor ya fue ingresado');", true);
                    return;
                }
            }
            if (grabaProv())
            {
                if (lblUrl.Text != "")
                {
                    cargaProv(lblUrl.Text);
                }
                if (txtClaveAcceso.Text != "")
                {
                    try
                    {
                        CRespuestaAutorizacionSRI archivo = new CRespuestaAutorizacionSRI();
                        CRespuestaAutorizacion resultado = new CRespuestaAutorizacion();
                        resultado = archivo.AutorizacionComprobanteoffline(txtClaveAcceso.Text.Trim());
                        XmlDocument xmlDoc = new XmlDocument();
                        xmlDoc.LoadXml(resultado.Comprobantes[0].Comprobante);
                        btnLimpiar_Click(null, null);
                        cargaProvClave(xmlDoc);
                    }
                    catch
                    {

                    }
                }
                cargaProveedor(lblIdCliente.Text, "");
            }
            else
            {
                ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Error de conexi�n. int�ntelo mas tarde. Si el problema continua comun�quese con Enlace Central - www.enlacecentral.net');", true);
            }
        }
        protected Boolean grabaProv()
        {
            int idProv = v.validaNumInt(lblIdCliente.Text);
            string estado = "S";
            try
            {
                Datos.PROVEEDORES p = new Datos.PROVEEDORES();
                if (idProv > 0)
                    p = db.PROVEEDORES.Single(a => a.idProveedor == idProv);
                p.contribuyenteEspecial = ddlCont.SelectedValue;
                p.direccion = txtDir.Text;
                p.email = txtEmail.Text;
                p.estado = estado;
                p.nombre = txtRazon.Text.Trim();
                p.nombreComercial = txtNomComercial.Text;
                p.personaNatural = ddlTipoP.SelectedValue;
                p.ruc = txtRuc.Text;
                p.telefono = txtTelf.Text;
                p.telefonoMovil = txtMovil.Text;
                p.aNombreDe = txtNombreDe.Text;
                p.institucionFin = v.validaNumInt(CbxBancos.SelectedValue);
                p.numeroCuenta = txtNumCuenta.Text;
                p.tipoCuenta = ddlTipoCuenta.SelectedValue;
                if (idProv == 0)
                {
                    db.PROVEEDORES.Add(p);

                }
                db.SaveChanges();
                lblIdCliente.Text = p.idProveedor.ToString();

                return true;
            }
            catch
            {
                return false;
            }
        }

        protected void Button3_Click(object sender, EventArgs e)
        {
            Panel1.Visible = true;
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

        protected void Button4_Click(object sender, EventArgs e)
        {
            Panel1.Visible = false;
        }
        private void cargaBancos()
        {

            CbxBancos.DataTextField = "descripcion";
            CbxBancos.DataValueField = "codigo";
            CbxBancos.DataSource = db.ENTIDADESBANCARIAS.ToList();
            CbxBancos.DataBind();
            CbxBancos.Items.Insert(0, "Seleccione Banco");

        }

        protected void btnNuevoProv_Click(object sender, EventArgs e)
        {
            lblIdCliente.Text = "";
            string script = "function f(){$find(\"" + rdwProv.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }

        protected void rdgNoHomologados_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (e.CommandName == "nuevoProd")
            {
                pnlTabla.Visible = false;
                pnlProd.Visible = true;
                lblCodProv.Text = rdgNoHomologados.Items[e.Item.ItemIndex]["Codigoprincipal"].Text;
                txtNProducto.Text = rdgNoHomologados.Items[e.Item.ItemIndex]["Descripcion"].Text;
                //txtVUnitario.Text = rdgNoHomologados.Items[e.Item.ItemIndex]["PrecioUnitario"].Text;
                decimal iva = v.validaNum(rdgNoHomologados.Items[e.Item.ItemIndex]["Valor"].Text);
                int tarifa = v.validaNumInt(rdgNoHomologados.Items[e.Item.ItemIndex]["Tarifa"].Text);
                lblIndexHomo.Text = e.Item.ItemIndex.ToString();
                try
                {
                    if (iva > 0)
                    {
                        ddlPorImp.SelectedValue = "2";
                    }
                    else
                    {
                        ddlPorImp.SelectedValue = "0";
                    }
                }
                catch
                {

                }

                string script = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);

            }
        }

        protected void gvDetalle_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            try
            {
                if (e.Row.RowType == DataControlRowType.DataRow)
                {
                    LinkButton ctrlEliminar = (LinkButton)e.Row.Cells[0].Controls[0];
                    ctrlEliminar.OnClientClick = "return confirm('�Esta seguro de eliminar este registro?');";
                }
            }
            catch
            {

            }

        }

        protected void lnkRetenciones_Click(object sender, EventArgs e)
        {
            if (v.validaNumInt(lblidFactura.Text) == 0)
            {
                ScriptManager.RegisterStartupScript(Page, GetType(), "mensaje", "alert('Error, por favor primero registre la compra.');", true);
                return;
            }
            lblSubtotal.Text = (v.validaNum(txtSTSImpuesto.Text) - v.validaNum(txtTDescuento.Text)).ToString();

            if (v.validaNum(txtTIVA.Text) > 0)
            {
                pnlIVA.Visible = true;
                lblValorIvaR.Text = txtTIVA.Text;
            }
            else
            {
                pnlIVA.Visible = false;
            }
            pnlRete.Visible = true;
            pnlCuotas.Visible = false;
            cargarIVAGrid();
            lblSerie.Text = (string)Session["serieCompras"];
            txtNroComprob.Text = devuelveNum();
            devuelveAnioFiscal();
            txtFecha.SelectedDate = null;
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }

        public void cargarIVAGrid()
        {
            string consulta = "";
            sqlMetodos sql = new sqlMetodos();
            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    consulta = "SELECT iv1_id as id, iv1_des as descripcion, '' as valor FROM  COMPRASDESGLOSEIVA ";
                    grdIVA.DataSource = sql.EjecutarConsulta(consulta, null);
                    grdIVA.DataBind();
                }
            }
            catch (Exception ex)
            {
                string error = ex.Message;
            }
        }

        protected void btnAgregarRetencion_Click(object sender, EventArgs e)
        {
            //if (v.validaNumInt(lblNumSri.Text) == 0)
            //{
            //    sqlMetodos sql = new sqlMetodos();
            //    lblNumSri.Text = sql.numSri().ToString();
            //}
            if (radAutoComplete1.Entries.Count == 0)
            {
                string scriptext = "alert('por favor a�adir retenci�n');";
                ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                return;
            }

            if (decimal.Parse(txtValor.Text) == 0)
            {
                string scriptext = "alert('por favor a�adir valor');";
                ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                return;
            }
            if (txtFecha.SelectedDate == null)
            {
                string scriptext = "alert('por favor ingrese fecha de retenci�n');";
                ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                return;
            }
            if (v.validaNumInt(lblIdReteInfo.Text) == 0)
            {
                grabaRetMaster();
            }
            mostrarRetenciones();
            radAutoComplete1.Entries.Clear();
            txtValor.Text = "";

            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }

        protected void valor_TextChanged(object sender, EventArgs e)
        {
            validaDesglose();
        }

        public bool agregarRetencion()
        {
            validarRetencion();
            if (lblMensaje.Text != "")
                return false;
            var ret = new Datos.COMPRASRETVALOR();
            var db = new Datos.DB_9AE444_facturacionAvEntities();
            if (radAutoComplete1.Entries.Count == 0)
            {
                string scriptext = "alert('por favor a�adir cuenta contable');";
                ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                return false;
            }

            if (decimal.Parse(txtValor.Text) == 0)
            {
                string scriptext = "alert('por favor a�adir valor');";
                ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                return false;
            }

            ret.@base = decimal.Parse(txtValor.Text);
            ret.idRet = v.validaNumInt(radAutoComplete1.Entries[0].Value);
            ret.idCompra = int.Parse(lblidFactura.Text);
            var relacionERP = new Datos.COMPRASRETPARAMETROS();
            int? idCuenta = ret.idRet;
            relacionERP = db.COMPRASRETPARAMETROS.First(x => x.rt1_id == idCuenta);
            ret.tipo = relacionERP.rt1_tipo;
            ret.valor = decimal.Round(Convert.ToDecimal(relacionERP.rt1_por) / 100 * Convert.ToDecimal(ret.@base), 2);
            ret.serie = lblSerie.Text;
            ret.numSri = v.validaNumInt(lblNumSri.Text);
            ret.idRetencionInfo = v.validaNumInt(lblIdReteInfo.Text);
            db.COMPRASRETVALOR.Add(ret);
            db.SaveChanges();
            //generaAsientoRet(ret.sec);
            return true;
        }
        protected void generaAsientoRet(int idRet)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    int idEmpresa = (int)Session["idEmpresa"];
                    string scriptext = "";
                    string cuentaHaber = "";
                    decimal valorDebe = 0;
                    decimal valorHaber = 0;
                    string concepto;
                    decimal iva;
                    Clases.AsientoObj a = new Clases.AsientoObj();
                    int numFac = v.validaNumInt(lblidFactura.Text);
                    Clases.sqlMetodos sql = new Clases.sqlMetodos();
                    int numAsiento = v.validaNumInt(lblNumAsiento.Text);
                    Datos.COMPRASFACTURA c = new Datos.COMPRASFACTURA();
                    c = db.COMPRASFACTURA.Single(b => b.codFactura == numFac);
                    Datos.PROVEEDORES p = new Datos.PROVEEDORES();
                    p = db.PROVEEDORES.Single(b => b.idProveedor == c.codClientes);
                    iva = v.validaNum(lblValorIVA.Text);
                    int retId = v.validaNumInt(radAutoComplete1.Entries[0].Value);
                    concepto = "NumDoc:" + c.numFactura + ",Serie:" + c.serie + ",CLiente:" + p.nombre + "";
                    var relacionERP = new Datos.COMPRASRETPARAMETROS();
                    relacionERP = db.COMPRASRETPARAMETROS.Single(b => b.rt1_id == retId);
                    DateTime fechaAsiento = txtFecha.SelectedDate.Value;

                    cuentaHaber = relacionERP.rt1_cuenta;
                    valorDebe = 0;
                    valorHaber = decimal.Round(Convert.ToDecimal(relacionERP.rt1_por) / 100 * Convert.ToDecimal(txtValor.Text), 2);
                    if (a.GrabaAsientoTransaccional(numFac, fechaAsiento, cuentaHaber, concepto, p.ruc, "Retencion", "Compras", "", db, valorDebe, valorHaber, v.validaNumInt(c.codClientes.ToString()), 0, numAsiento, v.validaNum(txtValor.Text), idRet, idEmpresa, 0, 0, "") == "Error")
                    {
                        scriptext = "alert('Error, la transacci�n no se realiz�. Int�ntelo nuevamente o comun�quese con sistemas..!!!');";
                        ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                        return;
                    }
                    string cuenta = db.CONTACUENTASASOCIACION.Single(b => b.sec == 3).cuenta;
                    db.SaveChanges();
                    sql.EjecutarComando("update contasientos set haber = haber - " + valorHaber + " where idMovimiento = " + lblidFactura.Text + " and cuenta = '" + cuenta + "' and origen = 'Compras'", null);

                }
                catch
                {

                }

            }
        }
        public void validarRetencion()
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string consulta = "";
                sqlMetodos sql = new sqlMetodos();
                int id = v.validaNumInt(radAutoComplete1.Entries[0].Value);
                string tipo = db.COMPRASRETPARAMETROS.Single(a => a.rt1_id == id).rt1_tipo;
                lblMensaje.Text = "";
                decimal iva = v.validaNum(txtTIVA.Text);
                decimal subtotal = v.validaNum(lblSubtotal.Text);
                if (tipo == "IVA")
                {
                    if (iva > 0m)
                    {
                        consulta = "SELECT SUM(BASE) FROM COMPRASRETVALOR WHERE idcompra = @idcompra and tipo = 'IVA' ";
                        DataSet dsDatos = sql.EjecutarConsulta(consulta, new SqlParameter[] { new SqlParameter("@idcompra", lblidFactura.Text) });
                        if (dsDatos.Tables[0].Rows.Count > 0)
                        {
                            var dt = dsDatos.Tables[0];
                            decimal suma = v.validaNum(dt.Rows[0][0].ToString()) + v.validaNum(txtValor.Text);
                            if (suma > iva)
                            {
                                lblMensaje.Text = "Valor base de retenciones de iva no debe ser mayor al valor del IVA";
                            }
                        }
                    }
                }
                if (tipo == "RENTA")
                {
                    consulta = "SELECT SUM(BASE) FROM COMPRASRETVALOR WHERE idcompra = @idcompra and tipo = 'RENTA' ";
                    DataSet dsDatos1 = sql.EjecutarConsulta(consulta, new SqlParameter[] { new SqlParameter("@idcompra", lblidFactura.Text) });
                    if (dsDatos1.Tables[0].Rows.Count > 0)
                    {
                        var dt = dsDatos1.Tables[0];
                        decimal suma = v.validaNum(dt.Rows[0][0].ToString()) + v.validaNum(txtValor.Text);
                        if (suma > subtotal)
                        {
                            lblMensaje.Text = "Valor base de retenciones de renta no debe ser mayor al valor del subtotal";
                        }
                    }
                }
            }
        }
        public void mostrarRetenciones()
        {
            sqlMetodos sql = new sqlMetodos();
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int codigoTransaccion = v.validaNumInt(lblidFactura.Text);
                var query = from r in db.COMPRASRETVALOR
                            join c in db.COMPRASRETPARAMETROS on r.idRet equals c.rt1_id
                            where r.idCompra == codigoTransaccion
                            select new { id = r.sec, nombre_cuenta = c.rt1_des, valor = r.valor, @base = r.@base, numSri = r.numSri, Tipo = r.tipo, idRetePar = r.idRet };
                if (query.Count() > 0)
                {
                    RadGridRetenciones.DataSource = query.ToList();
                    RadGridRetenciones.DataBind();
                }
                else
                {
                    RadGridRetenciones.DataSource = new string[] { };
                    RadGridRetenciones.DataBind();
                }
            }
        }
        protected void btnGrabaIva_Click(object sender, EventArgs e)
        {
            validaDesglose();
            if (lblDesglose.Text == "")
            {
                grabaIVa();
            }
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        private void validaDesglose()
        {
            string consulta = "";
            sqlMetodos sql = new sqlMetodos();
            lblDesglose.Text = "";
            decimal suma = 0;
            decimal iva = v.validaNum(lblValorIVA.Text);
            consulta = "SELECT SUM(BASE) FROM COMPRASDESGLOSEIVAVALOR WHERE idcompra = @idcompra";
            DataSet dsDatos1 = sql.EjecutarConsulta(consulta, new SqlParameter[] { new SqlParameter("@idcompra", lblidFactura.Text) });
            if (dsDatos1.Tables[0].Rows.Count > 0)
            {
                var dt = dsDatos1.Tables[0];
                suma = v.validaNum(dt.Rows[0][0].ToString());
            }
            for (int i = 0, loopTo = grdIVA.Items.Count - 1; i <= loopTo; i++)
            {
                RadTextBox val = (RadTextBox)grdIVA.Items[i].FindControl("valorgrdIva");
                decimal valor = v.validaNum(val.Text);
                suma = suma + valor;
            }
            if (suma > iva)
            {
                lblDesglose.Text = "Valor base del desglose de iva no debe ser mayor al valor del IVA";
            }
        }
        public void grabaIVa()
        {
            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    for (int i = 0, loopTo = grdIVA.Items.Count - 1; i <= loopTo; i++)
                    {
                        var iva = new Datos.COMPRASDESGLOSEIVAVALOR();
                        decimal total = v.validaNum(((RadTextBox)grdIVA.Items[i].FindControl("valorgrdIva")).Text);
                        if (total > 0m)
                        {
                            iva.@base = total;
                            iva.idCompra = v.validaNumInt(lblidFactura.Text);
                            iva.idDesgloseIva = int.Parse(((RadLabel)grdIVA.Items[i].FindControl("IDgrdIva")).Text);
                            db.COMPRASDESGLOSEIVAVALOR.Add(iva);
                        }
                    }

                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                string error = ex.Message;
            }
        }

        protected void RadGridRetenciones_ItemCommand(object sender, GridCommandEventArgs e)
        {
            sqlMetodos sql = new sqlMetodos();
            int idRet = int.Parse(e.Item.Cells[3].Text);
            var db = new Datos.DB_9AE444_facturacionAvEntities();
            Datos.COMPRASRETVALOR ret = db.COMPRASRETVALOR.Find(idRet);
            int idMov = v.validaNumInt(lblidFactura.Text);
            string cuenta = db.CONTACUENTASASOCIACION.Single(b => b.sec == 3).cuenta;
            sql.EjecutarComando("update contasientos set haber = haber + " + ret.valor + " where idMovimiento = " + lblidFactura.Text + " and cuenta = '" + cuenta + "' and origen = 'Compras'", null);
            sql.EjecutarComando("delete from contasientos where idRet = " + ret.sec + "", null);
            db.COMPRASRETVALOR.Remove(ret);
            db.SaveChanges();
            mostrarRetenciones();
        }

        protected void btnConsultar_Click(object sender, EventArgs e)
        {
            try
            {
                string scriptext = "";
                DataSet dsDatos = new DataSet();
                DataTable dt = new DataTable();
                string condicion = "";
                sqlMetodos sql = new sqlMetodos();
                if (txtNCliente.Entries.Count != 0)
                {
                    condicion = " AND  PROVEEDORES.idProveedor = '" + txtNCliente.Entries[0].Value + "'";
                }
                if (fechaDesde.SelectedDate is null)
                {
                    scriptext = "alert('Ingrese desde que fecha se realizar� la consulta..!!!');";
                    ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                    return;
                }
                if (fechaHasta.SelectedDate is null)
                {
                    scriptext = "alert('Ingrese hasta que fecha se realizar� la consulta..!!!');";
                    ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                    return;
                }
                else
                {
                    condicion = condicion + " and ord_fecha >= '" + Convert.ToDateTime(fechaDesde.DbSelectedDate).ToString("yyyyMMdd 00:00:00") + "' and ord_fecha <= '" + Convert.ToDateTime(fechaHasta.DbSelectedDate).ToString("yyyyMMdd 23:59:59") + "'";
                }
                string consulta = "SELECT ORD_IDORDEN AS id, ORD_RUC AS ruc,nombre AS proveedor,ord_total AS total,ord_fecha AS fecha FROM comprasorden ";
                consulta += " INNER JOIN PROVEEDORES ON comprasorden.idProveedor = PROVEEDORES.idProveedor WHERE ORD_TERMINADA = 'true' AND ORD_IDFACTCOMP IS NULL " + condicion;

                dsDatos = sql.EjecutarConsulta(consulta, null);
                dt = dsDatos.Tables[0];
                if (dt.Rows.Count > 0)
                {
                    dt = dsDatos.Tables[0];
                    GrProductosConsensados.DataSource = dt;
                    GrProductosConsensados.DataBind();
                }
                else
                {
                    GrProductosConsensados.DataSource = new string[] { };

                }
            }
            catch
            {


            }

        }


        protected void GrProductosConsensados_ItemCommand(object sender, GridCommandEventArgs e)
        {
            try
            {
                btnLimpiar_Click(null, null);
                Clases.DetallesDocumentos det = new Clases.DetallesDocumentos();
                sqlMetodos sql = new sqlMetodos();
                RadLabel idOrden = (RadLabel)e.Item.FindControl("ID");
                int idOrdenComp = v.validaNumInt(idOrden.Text);
                lblidOrdCompra.Text = idOrdenComp.ToString();
                List<DetalleFacturaCompraObj> listaDetalle = new List<DetalleFacturaCompraObj>();
                FileUpload fluXml = (FileUpload)e.Item.FindControl("fluXml");
                if (fluXml.HasFile)
                {
                    Session["dt"] = null;
                    List<DetalleFacturaCompraObj> listaProd = new List<DetalleFacturaCompraObj>();
                    string nombreArchivo = Path.GetFileName(fluXml.FileName);
                    string rutaXml = AspxMvc.Clases.OneDriveStorageService.SubirStreamSinCliente("COMPRAS", "XML", nombreArchivo, fluXml.PostedFile.InputStream, fluXml.PostedFile.ContentLength);
                    lblUrl.Text = rutaXml;
                    cargaProv(rutaXml);
                }
                else
                {
                    var ordenDet = db.COMPRASORDENDET.Where(a => a.det_idCompra == idOrdenComp);
                    var orden = db.COMPRASORDEN.Single(a => a.ord_idOrden == idOrdenComp);
                    var prov = db.PROVEEDORES.Single(a => a.idProveedor == orden.idProveedor);
                    cargaProveedor(prov.idProveedor.ToString(), "");
                    foreach (var p in ordenDet)
                    {
                        string codProv = prov.idProveedor.ToString();
                        string ruc = prov.ruc;
                        Datos.PRODUCTO produc = new Datos.PRODUCTO();
                        produc = db.PRODUCTO.Single(a => a.CODIGO == p.det_codigoProducto);
                        string Tarifa = obtieneValorIva(produc.PORCENTAJEIMPUESTO.ToString());
                        if (Session["dt"] == null)
                        {

                            Session["dt"] = det.agregar(produc.CODIGO.ToString(), p.det_cantidad.ToString(), produc.NOMBRE, "", p.det_precio.ToString(), p.det_dscto.ToString(), p.det_dsctoTotal.ToString(), produc.CODIGOIMPUESTO, produc.PORCENTAJEIMPUESTO, true, Tarifa, null, p.det_precio.ToString(), "noincluido", "Valor", produc.CODIGO_PRINCIPAL, "", "", "", "", 0, 0, "", "");
                        }
                        else
                        {
                            DataTable dt = (Session["dt"]) as DataTable;
                            Session["dt"] = det.agregar(produc.CODIGO.ToString(), p.det_cantidad.ToString(), produc.NOMBRE, "", p.det_precio.ToString(), p.det_dscto.ToString(), p.det_dsctoTotal.ToString(), produc.CODIGOIMPUESTO, produc.PORCENTAJEIMPUESTO, false, Tarifa, null, p.det_precio.ToString(), "noincluido", "Valor", produc.CODIGO_PRINCIPAL, "", "", "", "", 0, 0, "", "");
                        }

                    }
                    int idEmpresa = (int)Session["idEmpresa"];



                    this.gvDetalle.DataSource = Session["dt"];
                    this.gvDetalle.DataBind();
                    calcular();
                    columnasInvisibles();


                }
            }
            catch
            {

            }
        }



        protected void radAutoComplete1_DataSourceSelect(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            if (chkRenta.Checked == true && chkIva.Checked == false)
            {
                SqlDataSource4.SelectCommand = "SELECT COMPRASRETPARAMETROS.RT1_ID, RT1_DES FROM COMPRASRETPARAMETROS WHERE rt1_condt + ' ' + rt1_des like @filtro and RT1_EST = 'S' and rt1_tipo = 'RENTA'";
                SqlDataSource4.SelectParameters.Clear();
                SqlDataSource4.SelectParameters.Add("filtro", "%" + e.FilterString + "%");
                return;
            }
            if (chkIva.Checked == true && chkRenta.Checked == false)
            {
                SqlDataSource4.SelectCommand = "SELECT COMPRASRETPARAMETROS.RT1_ID, RT1_DES FROM COMPRASRETPARAMETROS WHERE rt1_condt + ' ' + rt1_des like @filtro and RT1_EST = 'S' and rt1_tipo = 'IVA'";
                SqlDataSource4.SelectParameters.Clear();
                SqlDataSource4.SelectParameters.Add("filtro", "%" + e.FilterString + "%");
                return;
            }
            SqlDataSource4.SelectCommand = "SELECT COMPRASRETPARAMETROS.RT1_ID, RT1_DES FROM COMPRASRETPARAMETROS WHERE rt1_condt + ' ' + rt1_des like @filtro and RT1_EST = 'S'";
            SqlDataSource4.SelectParameters.Clear();
            SqlDataSource4.SelectParameters.Add("filtro", "%" + e.FilterString + "%");

        }

        protected void chkRenta_CheckedChanged(object sender, EventArgs e)
        {
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }

        protected void chkIva_CheckedChanged(object sender, EventArgs e)
        {
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }

        protected void radAutoComplete1_EntryAdded(object sender, AutoCompleteEntryEventArgs e)
        {

            decimal sumaRenta = 0;
            decimal sumaIva = 0;
            decimal diferencia = 0;
            string tipo = "";
            int idRet = v.validaNumInt(radAutoComplete1.Entries[0].Value);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                tipo = db.COMPRASRETPARAMETROS.Single(a => a.rt1_id == idRet).rt1_tipo;

            }
            for (int i = 0; i < RadGridRetenciones.Items.Count; i++)
            {
                string tipoGrd = RadGridRetenciones.Items[i].Cells[8].Text;

                if (tipo == "RENTA" && tipoGrd == "RENTA")
                {
                    sumaRenta += v.validaNum(RadGridRetenciones.Items[i].Cells[6].Text);
                }
                if (tipo == "IVA" && tipoGrd == "IVA")
                {
                    sumaIva += v.validaNum(RadGridRetenciones.Items[i].Cells[6].Text);
                }
            }

            if (tipo == "RENTA")
            {
                diferencia = v.validaNum(lblSubtotal.Text) - sumaRenta;
                txtValor.Text = diferencia.ToString();
            }
            if (tipo == "IVA")
            {
                diferencia = v.validaNum(lblValorIvaR.Text) - sumaIva;
                txtValor.Text = diferencia.ToString();
            }
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);

        }

        protected void btnEnviarSri_Click(object sender, EventArgs e)
        {
            if (RadGridRetenciones.Items.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese retenci�n');", true);
                return;
            }
            if (lblEstadoSRI.Text != "S")
            {
                string mensaje = "";
                int idRete = v.validaNumInt(lblIdReteInfo.Text);
                int idCompra = v.validaNumInt(lblidFactura.Text);
                Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
                creaXml();
                Datos.EMISOR emp = new Datos.EMISOR();
                emp = db.EMISOR.Single();
                Clases.mensajeSRI m = new Clases.mensajeSRI();
                Clases.SriInterface valida = new Clases.SriInterface();
                Datos.PROVEEDORES cli = new Datos.PROVEEDORES();
                int? idCli = db.COMPRASFACTURA.Single(a => a.codFactura == idCompra).codClientes;
                cli = db.PROVEEDORES.Single(a => a.idProveedor == idCli);
                try
                {
                    var pathCert = new DirectoryInfo(string.Format("{0}Certificado", Server.MapPath(@"\")));
                    string _pathCert = System.IO.Path.Combine(pathCert.ToString(), "");

                    var pathXmlFirmados = new DirectoryInfo(string.Format("{0}archivosFirmados", Server.MapPath(@"\")));
                    string _pathXmlFirmados = System.IO.Path.Combine(pathXmlFirmados.ToString(), "");

                    m = valida.firma(nombreArchivo(), Server.MapPath(@"\archivosXml"), _pathCert, _pathXmlFirmados, (string)Session["ambiente"]);
                    if (m.estado == "errorFirma")
                    {
                        actualizaEstadoRet("errorFirma", idRete, "I", m.mensaje, "", "");
                        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Error al firmar archivo XML: " + m.mensaje + ", porfavor porfavor verifique el inconveniente y vuela a enviar la Retenci�n desde consulta Retenci�n.');", true);
                        txtNroComprob.Text = devuelveNum();
                        return;
                    }
                    if (m.estado == "I")
                    {
                        actualizaEstadoRet(m.estado, idRete, "I", m.mensaje, "", "");
                        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Error al enviar archivo XML: " + m.mensaje + ", porfavor verifique el inconveniente y vuela a enviar la Retenci�n desde consulta Retenci�n.');", true);
                        txtNroComprob.Text = devuelveNum();
                        return;
                    }
                    if (m.estado == "N")
                    {
                        EnlaceXML xmlH = new EnlaceXML();
                        EnlaceWS autorizaComprobante = new EnlaceWS();
                        EnlaceRespuestaSRI respuesta = new EnlaceRespuestaSRI();
                        XmlDocument xmlDoc = xmlH.ConvertFileToDocument(Server.MapPath(@"\archivosXml\" + nombreArchivo()));
                        XmlDocument xmlAut;

                        respuesta = autorizaComprobante.AutorizacionComprobante(out xmlAut, (string)Session["ambiente"], lblClave.Text, xmlDoc);
                        if (respuesta.Estado != "AUTORIZADO")
                        {
                            actualizaEstadoRet(m.estado, idRete, "N", m.mensaje, "", m.fecha);
                            ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Error al autorizar archivo XML: " + m.mensaje + ", porfavor verifique el inconveniente y vuela a enviar la Retenci�n desde consulta Retenci�n.');", true);
                            txtNroComprob.Text = devuelveNum();
                            return;
                        }
                        else
                        {
                            mensaje = "Estimado(a) cliente,</br>";
                            mensaje += cli.nombre + "</br>";
                            mensaje += "Gracias por preferirnos, adjunto encontrar� su retenci�n electr�nica generada exitosamente (archivo .XML y .PDF)</br>";
                            mensaje += "No. " + lblSerie.Text + "-" + txtNroComprob.Text + " No. autorizaci�n: " + respuesta.NumeroAutorizacion + " Fecha autorizaci�n: " + respuesta.FechaAutorizacion + "</br>";
                            mensaje += "Recuerde que este documento digital tiene validez tributaria, por lo que le sugerimos conservarlo para los fines fiscales pertinentes.</br>";
                            //mensaje += "Si requiere actualizar su correo electr�nico para recepci�n de este documento por favor actualice sus datos al siguiente numero +593 2 3350355 o correo contabilidad@bsd.com.ec</br>";
                            mensaje += "Saludos Cordiales.";
                            actualizaEstadoRet("ok", idRete, "S", respuesta.Estado, respuesta.NumeroAutorizacion, respuesta.FechaAutorizacion);
                        }
                    }
                    else
                    {
                        mensaje = "Estimado(a) cliente,</br>";
                        mensaje += cli.nombre + "</br>";
                        mensaje += "Gracias por preferirnos, adjunto encontrar� su retenci�n electr�nica generada exitosamente (archivo .XML y .PDF)</br>";
                        mensaje += "No. " + lblSerie.Text + "-" + txtNroComprob.Text + " No. autorizaci�n: " + m.autorizacion + " Fecha autorizaci�n: " + m.fecha + "</br>";
                        mensaje += "Recuerde que este documento digital tiene validez tributaria, por lo que le sugerimos conservarlo para los fines fiscales pertinentes.</br>";
                        //mensaje += "Si requiere actualizar su correo electr�nico para recepci�n de este documento por favor actualice sus datos al siguiente numero +593 2 3350355 o correo contabilidad@bsd.com.ec</br>";
                        mensaje += "Saludos Cordiales.";
                        actualizaEstadoRet("ok", idRete, "S", m.estado, m.autorizacion, m.fecha);
                    }

                }
                catch
                {
                    actualizaEstadoRet("errorFirma", idRete, "I", m.mensaje, "", "");
                    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Sri no devolvi� respuesta, la Retenci�n se gener� localmente, porfavor verifique el inconveniente y vuela a enviarla desde consulta Retenci�n, si el inconveniente contin�a, comun�quese con el administrador del sistema');", true);

                    txtNroComprob.Text = devuelveNum();
                    return;
                }
                //ride(idRete);
                //try
                //{
                //    Clases.EnvioEmail email = new Clases.EnvioEmail();
                //    email.EnviarMail(cli.email, "", "Retenci�n Electr�nica WodyPallets", "Muchas gracias por confiar en nosotros", Server.MapPath(@"\archivosFirmados\" + nombreArchivo()), Server.MapPath(@"\rideDoc\" + nombreArchivoRide()), idRete, "retencion", Server.MapPath(@"\archivosAutorizados\" + nombreArchivo()));

                //}
                //catch
                //{


                //}
                txtNroComprob.Text = devuelveNum();
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Retenci�n generada');", true);


            }
            else
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Retenci�n ya fue registrada en el SRI');", true);
            }
        }
        public void rideLiquidacion(int codFac)
        {
            ReportDocument rep = new ReportDocument();
            string consulta;
            DataSet ds;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();

            //using (Datasets.DsFacturas ds = new Datasets.DsFacturas())
            //{
            consulta = " SELECT     COMPRASFACTURA.codFactura, PROVEEDORES.nombre, COMPRASFACTURA.numFactura, COMPRASFACTURA.subtotal12, COMPRASFACTURA.subtotal0, COMPRASFACTURA.descuentos, COMPRASFACTURA.iva,";
            consulta += " COMPRASFACTURA.subtotal, COMPRASFACTURA.valorTotal, COMPRASFACTURA.autorizado, COMPRASFACTURA.fchAutorizacion, COMPRASFACTURA.numAutorización, COMPRASFACTURA.noImp,";
            consulta += " COMPRASFACTURA.exIva, COMPRASFACTURA.valorICE, PROVEEDORES.RUC, PROVEEDORES.direccion, PROVEEDORES.telefono, PROVEEDORES.EMAIL, PRODUCTO.CODIGO, ";
            consulta += " PRODUCTO.CODIGO_PRINCIPAL, PRODUCTO.NOMBRE, PRODUCTO.VALOR_UNITARIO, EMISOR.razonSocial, EMISOR.RUC, EMISOR.nomComercial, COMPRASFACTURA.serie,";
            consulta += " EMISOR.codPuntoEmision, EMISOR.TIPO_AMBIENTE, EMISOR.tipoEmision, EMISOR.codEstablecimiento, EMISOR.DIRECCION_MATRIZ,";
            consulta += " COMPRASDETALLEFAC.cantProducto, COMPRASDETALLEFAC.descripProducto, COMPRASDETALLEFAC.precioProducto, COMPRASDETALLEFAC.descuento,";
            consulta += " COMPRASDETALLEFAC.valorTProducto, COMPRASFACTURA.fechaAutoSRI, COMPRASFACTURA.codClave, EMISOR.dirEstablecimiento, EMISOR.contribuyenteEspecial,";
            consulta += " EMISOR.llevaContabilidad, COMPRASFACTURA.guiaRemision, SUCURSAL.Direccion AS DIreccionSucursal, TIPOPAGO";
            consulta += " FROM         COMPRASFACTURA INNER JOIN";
            consulta += " PROVEEDORES ON COMPRASFACTURA.codClientes = PROVEEDORES.IDPROVEEDOR INNER JOIN";
            consulta += " EMISOR ON COMPRASFACTURA.codEmisor = EMISOR.codigo INNER JOIN";
            consulta += " COMPRASDETALLEFAC ON COMPRASFACTURA.codFactura = COMPRASDETALLEFAC.codFactura INNER JOIN";
            consulta += " PRODUCTO ON COMPRASDETALLEFAC.codProducto = PRODUCTO.CODIGO   INNER JOIN";
            consulta += "  SUCURSAL ON SUCURSAL.idSucursal = COMPRASFACTURA.idSucursal";
            consulta += " WHERE     (COMPRASFACTURA.codFactura = " + codFac + ")";
            ds = sql.EjecutarConsulta(consulta, null);

            //ds.DataTable1.Load(new DataTable1TableAdapter().GetData(codFac).CreateDataReader());
            Clases.codigoBarra barras = new Clases.codigoBarra();
            ds.Tables[0].Columns.Add("imgBarra", System.Type.GetType("System.Byte[]"));
            ds.Tables[0].Rows[0]["imgBarra"] = barras.graficaBarra(Server.MapPath("../imagenes/barra.jpg"), lblCAcceso.Text);
            ds.Tables[0].Columns.Add("imgLogo", System.Type.GetType("System.Byte[]"));
            ds.Tables[0].Rows[0]["imgLogo"] = barras.ConversionImagen(Server.MapPath("../imagenes/logoPallets.jpg"));
            rep = new ReportDocument();
            rep.Load(Server.MapPath(@"..\Reportes\rideLiquidacion.rpt"));
            rep.SetDataSource(ds.Tables[0]);
            ExportOptions crExportOptions;
            DiskFileDestinationOptions crDestination = new DiskFileDestinationOptions();
            PdfRtfWordFormatOptions tipo = new PdfRtfWordFormatOptions();
            crDestination.DiskFileName = Server.MapPath("..\\RideDoc\\" + nombreArchivoRidePdf());

            crExportOptions = rep.ExportOptions;
            {
                crExportOptions.ExportDestinationType = ExportDestinationType.DiskFile;
                crExportOptions.ExportFormatType = ExportFormatType.PortableDocFormat;
                crExportOptions.ExportDestinationOptions = crDestination;
                crExportOptions.ExportFormatOptions = tipo;
            }
            try
            {
                rep.Export();
                rep.Dispose();
                rep.Close();
            }
            catch (Exception ex)
            {
                rep.Dispose();
                rep.Close();
            }

            //rep.PrintOptions.PrinterName = "HP LaserJet 1200 Series PCL 5";
            //rep.PrintToPrinter(1, false, 0, 0);
            //}
        }
        public void ride(int codRet)
        {
            ReportDocument rep = new ReportDocument();
            string consulta;
            DataSet ds;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            //using (Datasets.DsFacturas ds = new Datasets.DsFacturas())
            //{
            consulta = " SELECT     RETENCIONINFO.numRetencion, RETENCIONINFO.tipoDocumento, RETENCIONINFO.fecha, RETENCIONINFO.periodoFiscal, RETENCIONINFO.tipoIdentificacion,";
            consulta += " CLIENTES.nombreRazonSocial, CLIENTES.numeroIdentificacion, EMISOR.razonSocial, EMISOR.nomComercial, EMISOR.RUC, EMISOR.dirEstablecimiento,";
            consulta += " EMISOR.codEstablecimiento, EMISOR.resolusion, EMISOR.contribuyenteEspecial, EMISOR.codPuntoEmision, EMISOR.llevaContabilidad, EMISOR.logoImagen,";
            consulta += " EMISOR.tipoEmision, EMISOR.TIPO_AMBIENTE, EMISOR.DIRECCION_MATRIZ, RETENCION.descripcion, DETALLERETENCION.tipoRetencion,";
            consulta += " DETALLERETENCION.codRetencion, DETALLERETENCION.baseImponible, DETALLERETENCION.descuento, DETALLERETENCION.porcentajeRet,";
            consulta += " DETALLERETENCION.valorRet, DETALLERETENCION.codDocSustento, DETALLERETENCION.numDocSustento, DETALLERETENCION.fechaEmiDocSustento,";
            consulta += " RETENCIONINFO.numAutorizacion, RETENCIONINFO.fechaAutorizaSri, RETENCIONINFO.clave, RETENCIONINFO.serie, TIPODOCUMENTO.descripcion AS Expr1,";
            consulta += " CLIENTES.telefonoConvencional, CLIENTES.direccion, CLIENTES.correo, SUCURSAL.Direccion AS Expr2";
            consulta += " FROM    DETALLERETENCION INNER JOIN";
            consulta += " RETENCIONINFO ON DETALLERETENCION.idRetencion = RETENCIONINFO.sec INNER JOIN";
            consulta += " RETENCION ON DETALLERETENCION.tipoRetencion = RETENCION.codigo INNER JOIN";
            consulta += " CLIENTES ON RETENCIONINFO.idCliente = CLIENTES.codCliente INNER JOIN";
            consulta += " EMISOR ON RETENCIONINFO.idEmpresa = EMISOR.codigo INNER JOIN";
            consulta += " TIPODOCUMENTO ON DETALLERETENCION.codDocSustento = TIPODOCUMENTO.codigo INNER JOIN";
            consulta += " SUCURSAL ON RETENCIONINFO.idSucursal = SUCURSAL.idSucursal";
            consulta += " WHERE     (RETENCIONINFO.sec = " + codRet + ")";
            ds = sql.EjecutarConsulta(consulta, null);


            //ds.DataTable1.Load(new DataTable1TableAdapter().GetData(codFac).CreateDataReader());
            rep = new ReportDocument();
            rep.Load(Server.MapPath(@"..\Reportes\RideRetencion.rpt"));
            rep.SetDataSource(ds.Tables[0]);
            ExportOptions crExportOptions;
            DiskFileDestinationOptions crDestination = new DiskFileDestinationOptions();
            PdfRtfWordFormatOptions tipo = new PdfRtfWordFormatOptions();
            crDestination.DiskFileName = Server.MapPath("..\\RideDoc\\" + nombreArchivoRide());
            crExportOptions = rep.ExportOptions;
            {
                crExportOptions.ExportDestinationType = ExportDestinationType.DiskFile;
                crExportOptions.ExportFormatType = ExportFormatType.PortableDocFormat;
                crExportOptions.ExportDestinationOptions = crDestination;
                crExportOptions.ExportFormatOptions = tipo;

            }

            rep.Export();
            //}
        }
        public string nombreArchivoRide()
        {
            string nombreArchivo;
            string numFac = txtNroComprob.Text;
            int cont = numFac.Length;
            if (numFac.Length < 9)
            {
                for (int i = 0; i < 9 - cont; i++)
                {
                    numFac = "0" + numFac;
                }
            }
            nombreArchivo = "R" + lblSerie.Text + "" + numFac + ".pdf";
            return nombreArchivo;
        }
        public int actualizaEstadoRet(string resultado, int codRet, string estado, string mensaje, string numAtorizacion, string fechaAutorizacionSRI)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            Datos.RETENCIONINFO f = new Datos.RETENCIONINFO();
            f = db.RETENCIONINFO.Single(a => a.sec == codRet);
            f.autorizado = estado;
            f.mensaje = mensaje;
            f.numAutorizacion = numAtorizacion;
            f.fechaAutorizaSri = fechaAutorizacionSRI;
            lblEstadoSRI.Text = estado;
            db.SaveChanges();
            return 1;
        }
        public string claveAcceso()
        {
            validaXmlSri.Class1 valida = new validaXmlSri.Class1();
            string clave = "";
            string digVerificador;
            StringBuilder sb = new StringBuilder();
            Datos.EMISOR e = new Datos.EMISOR();
            e = db.EMISOR.Single();
            sb.Append(Convert.ToDateTime(txtFecha.SelectedDate).ToString("ddMMyyyy"));//fecha
            sb.Append("07");//tipo comprobante
            sb.Append(e.RUC);
            sb.Append(e.TIPO_AMBIENTE);
            sb.Append(txtSerie.Text);
            string numFac = txtNumDocumento.Text;
            int cont = numFac.Length;
            if (numFac.Length < 9)
            {
                for (int i = 0; i < 9 - cont; i++)
                {
                    numFac = "0" + numFac;
                }
            }
            sb.Append(numFac);
            sb.Append("12345678"); // cualquier numero de 8 digitos
            sb.Append(e.tipoEmision);
            digVerificador = sb.ToString();
            string dig = valida.GFun_St_GeneraModulo11(digVerificador);
            if (dig == "11")
                dig = "0";
            if (dig == "10")
                dig = "1";
            sb.Append(dig);
            clave = sb.ToString();
            return clave;
        }
        public string claveAccesoLiq()
        {
            validaXmlSri.Class1 valida = new validaXmlSri.Class1();
            string clave = "";
            string digVerificador;
            StringBuilder sb = new StringBuilder();
            Datos.EMISOR e = new Datos.EMISOR();
            e = db.EMISOR.Single();
            sb.Append(Convert.ToDateTime(txtFechaFactura.SelectedDate).ToString("ddMMyyyy"));//fecha
            sb.Append("03");//tipo comprobante
            sb.Append(e.RUC);
            sb.Append(e.TIPO_AMBIENTE);
            sb.Append(txtSerie.Text);
            string numFac = txtNumDocumento.Text;
            int cont = numFac.Length;
            if (numFac.Length < 9)
            {
                for (int i = 0; i < 9 - cont; i++)
                {
                    numFac = "0" + numFac;
                }
            }
            sb.Append(numFac);
            sb.Append("12345678"); // cualquier numero de 8 digitos
            sb.Append(e.tipoEmision);
            digVerificador = sb.ToString();
            string dig = valida.GFun_St_GeneraModulo11(digVerificador);
            if (dig == "11")
                dig = "0";
            if (dig == "10")
                dig = "1";
            sb.Append(dig);
            clave = sb.ToString();
            return clave;
        }
        public string dirSucursal()
        {
            try
            {
                int idSucursal = (int)Session["idSucursal"]; ;
                Datos.SUCURSAL e = new Datos.SUCURSAL();
                e = db.SUCURSAL.Single(a => a.idSucursal == idSucursal);
                return e.Direccion;
            }
            catch
            {
                return "";
            }

        }
        public void creaXml()
        {
            int idCompra = v.validaNumInt(lblidFactura.Text);
            int idRet = v.validaNumInt(lblIdReteInfo.Text);
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            Datos.EMISOR e = new Datos.EMISOR();
            e = db.EMISOR.Single();
            Datos.PROVEEDORES cli = new Datos.PROVEEDORES();
            Datos.RETENCIONINFO ret = new Datos.RETENCIONINFO();
            Datos.COMPRASFACTURA comp = new Datos.COMPRASFACTURA();
            comp = db.COMPRASFACTURA.Single(a => a.codFactura == idCompra);
            int? idCli = comp.codClientes;
            cli = db.PROVEEDORES.Single(a => a.idProveedor == idCli);
            ret = db.RETENCIONINFO.Single(a => a.sec == idRet);
            StringBuilder sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\r\n");
            sb.Append("<comprobanteRetencion id=\"comprobante\" version=\"1.0.0\">");
            sb.Append("<infoTributaria>");
            sb.Append("<ambiente>" + e.TIPO_AMBIENTE + "</ambiente>\r\n");
            sb.Append("<tipoEmision>" + e.tipoEmision + "</tipoEmision>\r\n");
            sb.Append("<razonSocial>" + e.razonSocial + "</razonSocial>\r\n");

            if (e.nomComercial != "")
                sb.Append("<nombreComercial>" + e.nomComercial + "</nombreComercial>\r\n");

            sb.Append("<ruc>" + e.RUC + "</ruc>\r\n");
            sb.Append("<claveAcceso>" + claveAcceso() + "</claveAcceso>\r\n");
            sb.Append("<codDoc>07</codDoc>\r\n");
            sb.Append("<estab>" + lblSerie.Text.Substring(0, 3) + "</estab>\r\n");
            sb.Append("<ptoEmi>" + lblSerie.Text.Substring(3, 3) + "</ptoEmi>\r\n");
            string numFac = txtNroComprob.Text;
            int cont = numFac.Length;
            if (numFac.Length < 9)
            {
                for (int i = 0; i < 9 - cont; i++)
                {
                    numFac = "0" + numFac;
                }
            }
            sb.Append("<secuencial>" + numFac + "</secuencial>\r\n");
            sb.Append("<dirMatriz>" + e.DIRECCION_MATRIZ + "</dirMatriz>\r\n");
            sb.Append("</infoTributaria>\r\n");
            sb.Append("<infoCompRetencion>");
            sb.Append("<fechaEmision>" + Convert.ToDateTime(txtFecha.SelectedDate).ToString("dd/MM/yyyy") + "</fechaEmision>\r\n");
            string dirSuc = dirSucursal();
            if (dirSuc != "")
                sb.Append("<dirEstablecimiento>" + dirSuc + "</dirEstablecimiento>\r\n");
            if (txtNumCont.Text.Trim() != "")
                sb.Append("<contribuyenteEspecial>" + txtNumCont.Text + "</contribuyenteEspecial>\r\n");

            sb.Append("<obligadoContabilidad>" + e.llevaContabilidad + "</obligadoContabilidad>\r\n");
            sb.Append("<tipoIdentificacionSujetoRetenido>" + ret.tipoIdentificacion + "</tipoIdentificacionSujetoRetenido>\r\n");


            sb.Append("<razonSocialSujetoRetenido>" + cli.nombre + "</razonSocialSujetoRetenido>\r\n");
            sb.Append("<identificacionSujetoRetenido>" + cli.ruc + "</identificacionSujetoRetenido>\r\n");
            sb.Append("<periodoFiscal>" + txtmes.Text + "/" + txtanio.Text + "</periodoFiscal>\r\n");
            sb.Append("</infoCompRetencion>");
            sb.Append("<impuestos>");
            foreach (GridDataItem row in RadGridRetenciones.Items)
            {
                int codigo = 0;
                int idRetPar = v.validaNumInt(row.Cells[9].Text);
                string tipoRet = row.Cells[8].Text;
                codigo = db.RETENCION.Single(a => a.descripcion == tipoRet).codigo;
                Datos.COMPRASRETPARAMETROS retParam = new Datos.COMPRASRETPARAMETROS();
                retParam = db.COMPRASRETPARAMETROS.Single(a => a.rt1_id == idRetPar);
                sb.Append("<impuesto>");
                sb.Append("<codigo>" + codigo + "</codigo>\r\n");
                sb.Append("<codigoRetencion>" + retParam.rt1_condt + "</codigoRetencion>\r\n");
                sb.Append("<baseImponible>" + dosDecimales(row.Cells[6].Text) + "</baseImponible>\r\n");
                sb.Append("<porcentajeRetener>" + retParam.rt1_por + "</porcentajeRetener>\r\n");
                sb.Append("<valorRetenido>" + dosDecimales(row.Cells[5].Text) + "</valorRetenido>\r\n");
                sb.Append("<codDocSustento>" + comp.tipoDocumento + "</codDocSustento>\r\n");
                string numDocSust = "";


                numDocSust = comp.numFactura;
                int cont1 = numDocSust.Length;

                if (numDocSust.Length < 9)
                {
                    for (int i = 0; i < 9 - cont1; i++)
                    {
                        numDocSust = "0" + numDocSust;
                    }
                }
                sb.Append("<numDocSustento>" + comp.serie + numDocSust + "</numDocSustento>\r\n");

                try
                {
                    sb.Append("<fechaEmisionDocSustento>" + Convert.ToDateTime(comp.fchAutorizacion).ToString("dd/MM/yyyy") + "</fechaEmisionDocSustento>\r\n");

                }
                catch
                {


                }

                sb.Append("</impuesto>\r\n");


            }
            sb.Append("</impuestos>\r\n");
            sb.Append("<infoAdicional>");
            if (cli.direccion != "")
                sb.Append("<campoAdicional nombre=\"direccion\">" + cli.direccion + "</campoAdicional>");
            if (cli.telefono != "")
                sb.Append("<campoAdicional nombre=\"telefono\">" + cli.telefono + "</campoAdicional>");
            if (cli.email != "")
                sb.Append("<campoAdicional nombre=\"email\">" + cli.email + "</campoAdicional>");
            sb.Append("</infoAdicional>\r\n");
            sb.Append("</comprobanteRetencion>\r\n");
            sb = sb.Replace("&", "&amp;");
            System.IO.StreamWriter file = new System.IO.StreamWriter(Server.MapPath(@"\archivosXml\" + nombreArchivo()));
            file.WriteLine(sb.ToString());
            file.Close();
        }
        public string nombreArchivo()
        {
            string nombreArchivo;
            string numFac = txtNroComprob.Text;
            int cont = numFac.Length;
            if (numFac.Length < 9)
            {
                for (int i = 0; i < 9 - cont; i++)
                {
                    numFac = "0" + numFac;
                }
            }
            nombreArchivo = "R" + lblSerie.Text + "" + numFac + ".xml";
            return nombreArchivo;
        }
        public string nombreArchivoLiq()
        {
            string nombreArchivo;
            string numFac = txtNumDocumento.Text;
            int cont = numFac.Length;
            if (numFac.Length < 9)
            {
                for (int i = 0; i < 9 - cont; i++)
                {
                    numFac = "0" + numFac;
                }
            }
            nombreArchivo = "LC" + txtSerie.Text + "" + numFac + ".xml";
            return nombreArchivo;
        }
        public string dosDecimales(string num)
        {
            string[] arreglo;
            arreglo = num.Split('.');
            switch (arreglo.Length)
            {
                case 1:
                    num = num + ".00";
                    break;
                case 2:
                    if (arreglo[1].Length == 1)
                        num = num + "0";
                    break;
            }
            num = Convert.ToString(decimal.Round(Convert.ToDecimal(num), 2));
            return num;
        }
        public string devuelveNum()
        {
            string num = "";
            string serie = (string)Session["serieCompras"];
            try
            {
                var listNum = db.COMPRASRETVALOR.Where(a => a.serie == serie).Max(a => a.numSri);
                num = listNum.ToString();
                num = Convert.ToString(Convert.ToInt32(num) + 1);

            }
            catch
            {

                num = "000000001";
            }
            int cont = num.Length;
            if (num.Length < 9)
            {
                for (int i = 0; i < 9 - cont; i++)
                {
                    num = "0" + num;
                }
            }
            return num;
        }
        void devuelveAnioFiscal()
        {
            try
            {
                txtmes.Text = "";
                txtanio.Text = "";
            }
            catch
            {

            }
        }
        int grabaRetMaster()
        {
            int idUser = (int)Session["userId"];
            int idEmpresa = (int)Session["idEmpresa"];
            int idSucursal = (int)Session["idSucursal"];

            int idRete = 0;
            Datos.RETENCIONINFO r = new Datos.RETENCIONINFO();
            r.numRetencion = txtNroComprob.Text;
            r.periodoFiscal = txtmes.Text + "/" + txtanio.Text;
            r.tipoDocumento = "07";
            string identSRI = "";
            if (txtTIdentificacion.Text.Length == 10)
            {
                identSRI = "05";
            }
            else
            {
                if (txtTIdentificacion.Text.Length == 13)
                {
                    identSRI = "04";
                }
                else
                {
                    identSRI = "06";
                }
            }
            r.tipoIdentificacion = identSRI;
            r.fecha = txtFecha.SelectedDate;
            r.idCliente = lblIdCliente.Text;
            r.idEmpresa = idEmpresa;
            r.idSucursal = idSucursal;
            r.usuario = idUser;
            r.autorizado = "I";
            lblClave.Text = claveAcceso();
            r.clave = lblClave.Text;
            r.serie = lblSerie.Text;
            Clases.sqlMetodos am = new Clases.sqlMetodos();
            r.ambiente = Convert.ToInt32(am.retornaAmbiente(1));
            r.icCompra = v.validaNumInt(lblidFactura.Text);
            db.RETENCIONINFO.Add(r);
            db.SaveChanges();
            idRete = r.sec;
            lblIdReteInfo.Text = r.sec.ToString();
            return idRete;
        }

        protected void imgAgregarReem_Click(object sender, ImageClickEventArgs e)
        {
            if (txtProvReem.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese un proveedor');", true);
            }
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.REEMBOLSOS r = new Datos.REEMBOLSOS();
                r.base0 = v.validaNum(txtBase0Reem.Text);
                r.base12 = v.validaNum(txtBase12Reem.Text);
                r.codDoc = ddlTipoDocReem.SelectedValue;
                r.codigoPais = txtCodPaisReem.Text;
                r.emision = txtPtoReem.Text;
                r.establecimiento = txtEstReem.Text;
                r.fecha = txtFechaReem.SelectedDate;
                r.idCompra = v.validaNumInt(lblidFactura.Text);
                r.idProveedor = v.validaNumInt(txtProvReem.Entries[0].Value);
                r.iva = v.validaNum(txtIvaReem.Text);
                r.nombre = txtProvReem.Entries[0].Text;
                r.numDoc = txtSecReem.Text;
                r.ruc = db.PROVEEDORES.Single(a => a.idProveedor == r.idProveedor).ruc;
                if (r.ruc.Length == 10)
                {
                    r.tipoIdent = "05";
                }
                else
                {
                    if (r.ruc.Length == 13)
                    {
                        r.tipoIdent = "04";
                    }
                    else
                    {
                        r.tipoIdent = "06";
                    }
                }
                r.tipoProv = ddlTipoProveedorReem.SelectedValue;
                r.total = v.validaNum(txtTotalReem.Text);
                db.REEMBOLSOS.Add(r);
                db.SaveChanges();
            }
        }

        protected void ddlTipoDocumento_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ddlTipoDocumento.SelectedValue == "03")
            {
                txtNumDocumento.Text = devuelveNumFact();
                txtSerie.Text = (string)Session["serie"];
                txtFechaFactura.SelectedDate = null;
            }
            else
            {
                txtNumDocumento.Text = "";
                txtSerie.Text = "";
            }
        }

        protected void btnImpresion_Click(object sender, EventArgs e)
        {
            try
            {
                imprime();
                string script = "function f(){$find(\"" + RadWindow2.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            }
            catch (Exception ex)
            {

            }
        }
        public void imprime()
        {
            try
            {
                if (txtTIdentificacion.Text.Trim() == "")
                    return;
                Literal1.Text = "<iframe src=../rideDoc/" + nombreArchivoRidePdf() + " width=100% height=100%> </iframe>";
            }
            catch
            {


            }
        }
        public string nombreArchivoRidePdf()
        {
            string nombreArchivo;
            string numFac = txtNumDocumento.Text;
            int cont = numFac.Length;
            if (numFac.Length < 9)
            {
                for (int i = 0; i < 9 - cont; i++)
                {
                    numFac = "0" + numFac;
                }
            }
            nombreArchivo = "LC" + txtSerie.Text + "" + numFac + ".pdf";
            return nombreArchivo;
        }

        protected void BtnAceptar_Click(object sender, EventArgs e)
        {
            try
            {
                lblTipoProd.Text = "Homologar";
                if (fluSinOrdenXml.HasFile)
                {
                    btnLimpiar_Click(null, null);
                    Session["dt"] = null;
                    var listaProd = new List<DetalleFacturaCompraObj>();
                    string nombreArchivo = Path.GetFileName(fluSinOrdenXml.FileName);
                    string rutaXml = AspxMvc.Clases.OneDriveStorageService.SubirStreamSinCliente("COMPRAS", "XML", nombreArchivo, fluSinOrdenXml.PostedFile.InputStream, fluSinOrdenXml.PostedFile.ContentLength);
                    lblUrl.Text = rutaXml;
                    cargaProv(rutaXml);
                    return;
                }
            }

            catch (Exception ex)
            {

                var e1 = ex;

            }
        }
    }

}

[Serializable]
public partial class DetalleFacturaCompraObj
{

    private string _codigoprincipal;
    private string _descripcion;
    private string _cantidad;
    private string _precioUnitario;
    private string _descuento;
    private string _precioTotalSinImpuesto;
    private string _tarifa;
    private string _baseImponible;
    private string _valor;

    public string Codigoprincipal
    {
        get
        {
            return _codigoprincipal;
        }
        set
        {
            _codigoprincipal = value;
        }
    }

    public string Descripcion
    {
        get
        {
            return _descripcion;
        }
        set
        {
            _descripcion = value;
        }
    }

    public string Cantidad
    {
        get
        {
            return _cantidad;
        }
        set
        {
            _cantidad = value;
        }
    }

    public string PrecioUnitario
    {
        get
        {
            return _precioUnitario;
        }
        set
        {
            _precioUnitario = value;
        }
    }

    public string Descuento
    {
        get
        {
            return _descuento;
        }
        set
        {
            _descuento = value;
        }
    }

    public string PrecioTotalSinImpuesto
    {
        get
        {
            return _precioTotalSinImpuesto;
        }
        set
        {
            _precioTotalSinImpuesto = value;
        }
    }

    public string Tarifa
    {
        get
        {
            return _tarifa;
        }
        set
        {
            _tarifa = value;
        }
    }

    public string BaseImponible
    {
        get
        {
            return _baseImponible;
        }
        set
        {
            _baseImponible = value;
        }
    }

    public string Valor
    {
        get
        {
            return _valor;
        }
        set
        {
            _valor = value;
        }
    }
}