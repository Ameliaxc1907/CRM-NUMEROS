using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public partial class ConfiguracionAsientos : System.Web.UI.Page
    {
        public string MensajeCssClass = "alert-info";
        private List<CuentaListItem> _listaCuentas = null;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                txtFechaDesde.Text = new DateTime(DateTime.Today.Year, 1, 1).ToString("yyyy-MM-dd");
                txtFechaHasta.Text = DateTime.Today.ToString("yyyy-MM-dd");
                CargarConfiguracion();
            }
        }

        private void CargarListaCuentas()
        {
            if (_listaCuentas != null) return;
            _listaCuentas = new List<CuentaListItem>();
            using (var cn = new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion()))
            {
                cn.Open();
                string sql = "SELECT codigo, cuenta FROM CONTPLANCUENTAS WHERE estado = 1 AND fuente = 'PLAN_NUMEROS' ORDER BY codigo";
                using (var cmd = new SqlCommand(sql, cn))
                using (var dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        string c = dr["codigo"].ToString().Trim();
                        string n = dr["cuenta"].ToString().Trim();
                        _listaCuentas.Add(new CuentaListItem { Codigo = c, Descripcion = c + " - " + n });
                    }
                }
            }
        }

        private void CargarConfiguracion()
        {
            CargarListaCuentas();
            using (var cn = new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion()))
            {
                cn.Open();
                string sql = @"SELECT id, transaccion, rol, descripcion, codigoCuenta, naturaleza,
                               CASE transaccion 
                                   WHEN 'VENTAS_FACTURA' THEN '1. Facturas de Venta'
                                   WHEN 'VENTAS_NC' THEN '2. Notas de Crédito de Venta'
                                   WHEN 'VENTAS_RETENCION' THEN '3. Retenciones en Venta'
                                   WHEN 'COMPRAS_FACTURA' THEN '4. Facturas de Compra'
                                   WHEN 'COMPRAS_NC' THEN '5. Notas de Crédito de Compra'
                                   WHEN 'LIQ_ENDOSO_NC' THEN '6. Liquidaciones — Endoso de Nota de Crédito'
                                   WHEN 'LIQ_PAGO_FACT_NEGOCIACION' THEN '7. Liquidaciones — Pago Factura Negociación Bolsa con NC'
                                   WHEN 'LIQ_TRANSF_BOLSA' THEN '8. Liquidaciones — Transferencia Bolsa de Valores'
                                   WHEN 'LIQ_FACTURA_REEMBOLSO' THEN '9. Liquidaciones — Factura de Reembolso Bolsa'
                                   WHEN 'LIQ_PAGO_FACT_NC' THEN '10. Liquidaciones — Pago Factura con Nota de Crédito'
                                   WHEN 'DEVOLUCION_IVA_PAGO_CLIENTE' THEN '11. Liquidaciones — Pago Bancario Devolución al Cliente'
                                   ELSE transaccion
                               END as transaccionTexto
                               FROM CONTCONFIGASIENTOS 
                               WHERE activo = 1 
                               ORDER BY transaccion, id";

                DataTable dt = new DataTable();
                using (var da = new SqlDataAdapter(sql, cn)) da.Fill(dt);
                rptConfig.DataSource = dt;
                rptConfig.DataBind();
            }
        }

        protected void rptConfig_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType == ListItemType.Item || e.Item.ItemType == ListItemType.AlternatingItem)
            {
                DataRowView drv = e.Item.DataItem as DataRowView;
                if (drv == null) return;

                DropDownList ddlCuenta = e.Item.FindControl("ddlCuenta") as DropDownList;
                if (ddlCuenta != null)
                {
                    ddlCuenta.DataSource = _listaCuentas;
                    ddlCuenta.DataTextField = "Descripcion";
                    ddlCuenta.DataValueField = "Codigo";
                    ddlCuenta.DataBind();

                    string codActual = drv["codigoCuenta"].ToString().Trim();
                    if (ddlCuenta.Items.FindByValue(codActual) != null)
                    {
                        ddlCuenta.SelectedValue = codActual;
                    }
                    else
                    {
                        ddlCuenta.Items.Insert(0, new ListItem(codActual + " (Personalizada)", codActual));
                        ddlCuenta.SelectedIndex = 0;
                    }
                }
            }
        }

        protected void btnGuardarConfig_Click(object sender, EventArgs e)
        {
            try
            {
                using (var cn = new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion()))
                {
                    cn.Open();
                    foreach (RepeaterItem item in rptConfig.Items)
                    {
                        HiddenField hfId = item.FindControl("hfId") as HiddenField;
                        DropDownList ddlCuenta = item.FindControl("ddlCuenta") as DropDownList;

                        if (hfId != null && ddlCuenta != null && int.TryParse(hfId.Value, out int idConfig))
                        {
                            string sqlUpd = "UPDATE CONTCONFIGASIENTOS SET codigoCuenta = @cta, fechaModificacion = GETDATE() WHERE id = @id";
                            using (var cmd = new SqlCommand(sqlUpd, cn))
                            {
                                cmd.Parameters.AddWithValue("@cta", ddlCuenta.SelectedValue.Trim());
                                cmd.Parameters.AddWithValue("@id", idConfig);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }
                }
                MostrarMensaje("Configuración de cuentas automáticas actualizada correctamente.", true);
                CargarConfiguracion();
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al guardar la configuración: " + ex.Message, false);
            }
        }

        protected void btnProcesarPeriodo_Click(object sender, EventArgs e)
        {
            try
            {
                DateTime? desde = null;
                DateTime? hasta = null;
                if (DateTime.TryParse(txtFechaDesde.Text, out DateTime dVal)) desde = dVal;
                if (DateTime.TryParse(txtFechaHasta.Text, out DateTime hVal)) hasta = hVal;

                int? idMov = null;
                if (int.TryParse(txtIdMovimiento.Text, out int mVal) && mVal > 0) idMov = mVal;

                string modulo = ddlModuloProceso.SelectedValue;
                int? idUser = null;
                if (Session["userId"] != null && int.TryParse(Session["userId"].ToString(), out int uVal)) idUser = uVal;

                int procesados = ContabilidadTributariaService.ProcesarAsientosAutomaticosPeriodo(idMov, desde, hasta, modulo, idUser);

                MostrarMensaje(string.Format("Proceso completado con éxito. Se generaron/actualizaron {0} transacciones en el libro contable.", procesados), true);
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al procesar asientos automáticos: " + ex.Message, false);
            }
        }

        private void MostrarMensaje(string texto, bool exito)
        {
            pnlMensaje.Visible = true;
            lblMensaje.Text = texto;
            MensajeCssClass = exito ? "alert-success" : "alert-error";
        }

        private class CuentaListItem
        {
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
        }
    }
}
