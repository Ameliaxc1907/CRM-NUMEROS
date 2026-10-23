using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class LiquidacionDevoluciones : Page
    {
        private string CadenaConexion
        {
            get
            {
                return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Page.Form.Enctype = "multipart/form-data";
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!IsPostBack)
            {
                int idTramite = 0;
                if (!int.TryParse(Request.QueryString["idTramite"], out idTramite) || idTramite <= 0)
                {
                    MostrarMensaje("Debe especificar un identificador de trámite válido.", false);
                    btnEmitirLiquidacion.Enabled = false;
                    return;
                }

                hfIdTramite.Value = idTramite.ToString(CultureInfo.InvariantCulture);
                CargarDatos(idTramite);
            }
        }

        private void CargarDatos(int idTramite)
        {
            try
            {
                int usuario;
                int.TryParse(Convert.ToString(Session["userId"]), out usuario);
                var financiera = ResolucionDefinitivaService.ObtenerResolucionFinanciera(idTramite, usuario);

                DevolucionLiquidacionService.ValidarIdentificadores(idTramite, financiera.OrdenId, financiera.VentaId, financiera);
                lblNroProceso.Text = "TRM-" + idTramite.ToString("D6", CultureInfo.InvariantCulture);
                lblTramiteNum.Text = Server.HtmlEncode(financiera.NumeroTramite);
                lblCliente.Text = Server.HtmlEncode(financiera.Cliente);
                lblRuc.Text = Server.HtmlEncode(financiera.Identificacion);
                lblNroResolucion.Text = Server.HtmlEncode(financiera.NumeroResolucion);
                lblFechaResolucion.Text = financiera.FechaResolucion.ToString("dd/MM/yyyy",CultureInfo.InvariantCulture);
                lblFormaPagoSRI.Text = financiera.FormaPago;
                lblNumeroNotaCreditoSRI.Text = Server.HtmlEncode(financiera.NumeroNotaCredito);
                lblCapitalAprobado.Text = financiera.Capital.ToString("F2",CultureInfo.InvariantCulture);
                lblTotalConIntereses.Text = financiera.TotalConIntereses.ToString("F2",CultureInfo.InvariantCulture);
                lblInteresesAprobado.Text = (financiera.TotalConIntereses-financiera.Capital).ToString("F2",CultureInfo.InvariantCulture);
                lblCompensacion.Text = financiera.CompensacionSri.ToString("F2",CultureInfo.InvariantCulture);
                lblNetoDevueltoSRI.Text = financiera.NetoSri.ToString("F2",CultureInfo.InvariantCulture);
                hfIdVenta.Value = financiera.VentaId.ToString(CultureInfo.InvariantCulture);
                hfIdOrden.Value = financiera.OrdenId.ToString(CultureInfo.InvariantCulture);
                lnkVolver.NavigateUrl = "ordenesdevoluciones.aspx?tab=aceptadas&venta=" + financiera.VentaId;
                lnkVolver.Text = "← Volver a Órdenes Aceptadas";
                txtNumeroNotaCredito.Text = financiera.NumeroNotaCredito;
                pnlEndoso.Visible = financiera.FormaPago == "NOTA DE CREDITO";
                using (var cn = new SqlConnection(CadenaConexion))
                {
                    cn.Open();
                    // Verificar si ya existe liquidación registrada para este trámite
                    using (var cmdLiq = new SqlCommand(@"
SELECT TOP 1 *
FROM dbo.GTLiquidacionDevolucion
WHERE TramiteId = @sec
ORDER BY Id DESC;", cn))
                    {
                        cmdLiq.Parameters.AddWithValue("@sec", idTramite);
                        using (var drLiq = cmdLiq.ExecuteReader())
                        {
                            if (drLiq.Read())
                            {
                                int idLiq = Convert.ToInt32(drLiq["Id"]);
                                DevolucionLiquidacionService.ValidarLiquidacionExistente(idLiq, idTramite, usuario);
                                hfIdLiquidacion.Value = idLiq.ToString(CultureInfo.InvariantCulture);
                                pnlDocumentosLiquidacion.Visible = true;
                                bool pendiente = Convert.ToString(drLiq["Estado"]) == "PENDIENTE";
                                btnEmitirLiquidacion.Enabled = pendiente;
                                btnCalcularHonorarios.Enabled = pendiente;
                                txtHonorariosFinal.Enabled = pendiente;
                                txtPorcentajePactado.Enabled = pendiente;
                                txtDescuentoFinanciero.Enabled = pendiente;
                                ddlBaseCalculo.Enabled = pendiente;
                                txtMotivoAjuste.Enabled = pendiente;
                                txtCodigoEndoso.Enabled = pendiente;
                                btnGenerarHoja.Visible = pendiente;
                                btnVerificarEndoso.Visible = pendiente;
                                fuFirma.Enabled = pendiente;
                                fuEndoso.Enabled = pendiente;
                                chkFirmaRevisada.Enabled = pendiente;
                                chkEndosoRevisado.Enabled = pendiente;
                                hfHojaLiquidacionId.Value = drLiq["HojaLiquidacionDocumentoId"] == DBNull.Value ? "0" : Convert.ToString(drLiq["HojaLiquidacionDocumentoId"]);
                                btnRegistrarAceptacion.Enabled = pendiente && hfHojaLiquidacionId.Value != "0";
                                PrepararDocumento(lnkHojaLiquidacion, drLiq["HojaLiquidacionDocumentoId"], idLiq);
                                PrepararDocumento(lnkFirmaLiquidacion, drLiq["AceptacionFirmadaDocumentoId"], idLiq);
                                PrepararDocumento(lnkEndosoLiquidacion, drLiq["EvidenciaEndosoDocumentoId"], idLiq);
                                lblReferenciaHoja.Text = "Liquidación " + idLiq + ", hoja vigente " + hfHojaLiquidacionId.Value + ". Revise que el PDF firmado corresponda a esta hoja.";

                                string baseCalc = Convert.ToString(drLiq["BaseCalculoHonorarios"]);
                                if (ddlBaseCalculo.Items.FindByValue(baseCalc) != null)
                                    ddlBaseCalculo.SelectedValue = baseCalc;

                                txtPorcentajePactado.Text = Convert.ToDecimal(drLiq["PorcentajePactado"]).ToString("F2", CultureInfo.InvariantCulture);
                                txtDescuentoFinanciero.Text = Convert.ToDecimal(drLiq["ValorDescuentoFinanciero"]).ToString("F2", CultureInfo.InvariantCulture);
                                lblHonorariosCalculados.Text = Convert.ToDecimal(drLiq["ValorHonorariosCalculado"]).ToString("F2", CultureInfo.InvariantCulture);
                                txtHonorariosFinal.Text = Convert.ToDecimal(drLiq["ValorHonorariosFinal"]).ToString("F2", CultureInfo.InvariantCulture);
                                lblPorcentajeIva.Text = Convert.ToDecimal(drLiq["PorcentajeIvaHonorarios"]).ToString("F2",CultureInfo.InvariantCulture);
                                lblIvaHonorarios.Text = Convert.ToDecimal(drLiq["ValorIvaHonorarios"]).ToString("F2",CultureInfo.InvariantCulture);
                                lblTotalHonorarios.Text = Convert.ToDecimal(drLiq["TotalHonorarios"]).ToString("F2",CultureInfo.InvariantCulture);
                                lblRetencionProvisional.Text = lblTotalHonorarios.Text;
                                lblMontoBase.Text = ObtenerMontoBaseSegunSeleccion().ToString("F2",CultureInfo.InvariantCulture);
                                txtMotivoAjuste.Text = drLiq["MotivoAjusteHonorarios"] != DBNull.Value ? Convert.ToString(drLiq["MotivoAjusteHonorarios"]) : string.Empty;
                                lblSubtotalCliente.Text = Convert.ToDecimal(drLiq["SubtotalCliente"]).ToString("F2", CultureInfo.InvariantCulture);

                                if (pnlEndoso.Visible)
                                {
                                    txtCodigoEndoso.Text = drLiq["CodigoEndoso"] != DBNull.Value ? Convert.ToString(drLiq["CodigoEndoso"]) : string.Empty;
                                }

                                string estado = Convert.ToString(drLiq["Estado"]);
                                bool aceptada = Convert.ToBoolean(drLiq["AceptadaPorCliente"]);

                                lblEstadoBadge.Text = estado;
                                if (estado == "ACEPTADA")
                                {
                                    lblEstadoBadge.CssClass = "liq-badge badge-accepted";
                                    btnRegistrarAceptacion.Visible = false;
                                    btnEmitirLiquidacion.Enabled = false;
                                    btnCalcularHonorarios.Enabled = false;
                                    DateTime fechaAcep = drLiq["FechaAceptacionCliente"] != DBNull.Value ? Convert.ToDateTime(drLiq["FechaAceptacionCliente"]) : DateTime.Now;
                                    lblAuditoria.Text = "Aceptada formalmente el " + fechaAcep.ToString("dd/MM/yyyy HH:mm");

                                    // Fase 7: Mostrar Cruce de Cartera y Facturación
                                    pnlCruceCartera.Visible = true;
                                    pnlFacturaHonorarios.Visible = true;
                                    divAccionCartera.Visible = true;
                                    gvCarteraCliente.Visible = true;
                                    pnlDeudasYaCompensadas.Visible = false;

                                    lblDisponibleCruce.Text = Convert.ToDecimal(drLiq["SubtotalCliente"]).ToString("C2",CultureInfo.InvariantCulture);
                                    var dtCartera = DevolucionLiquidacionService.ObtenerCarteraLiquidacion(idLiq, idTramite, usuario);
                                    gvCarteraCliente.DataSource = dtCartera;
                                    gvCarteraCliente.DataBind();
                                    if (dtCartera == null || dtCartera.Rows.Count == 0)
                                    {
                                        btnAplicarCartera.Visible = false;
                                        btnCerrarSinCartera.Visible = true;
                                        divAccionCartera.Visible = true;
                                    }
                                    else
                                    {
                                        btnAplicarCartera.Visible = true;
                                        btnCerrarSinCartera.Visible = false;
                                        divAccionCartera.Visible = true;
                                    }
                                }
                                else if (estado == "PAGADA")
                                {
                                    lblEstadoBadge.CssClass = "liq-badge badge-accepted";
                                    btnRegistrarAceptacion.Visible = false;
                                    btnEmitirLiquidacion.Enabled = false;
                                    btnCalcularHonorarios.Enabled = false;
                                    lblAuditoria.Text = "Liquidación PAGADA.";

                                    pnlCruceCartera.Visible = true;
                                    pnlFacturaHonorarios.Visible = true;
                                    divAccionCartera.Visible = false;
                                    gvCarteraCliente.Visible = false;
                                    pnlDeudasYaCompensadas.Visible = true;

                                    gvDeudasCompensadas.DataSource = DevolucionLiquidacionService.ObtenerDetalleDeudaLiquidacion(idLiq);
                                    gvDeudasCompensadas.DataBind();
                                }
                                else
                                {
                                    lblEstadoBadge.CssClass = "liq-badge badge-pending";
                                    btnRegistrarAceptacion.Visible = pendiente;
                                    btnEmitirLiquidacion.Text = "Guardar cambios del borrador";
                                    lblAuditoria.Text = "Liquidación en estado " + Server.HtmlEncode(estado);
                                    pnlCruceCartera.Visible = false;
                                    pnlFacturaHonorarios.Visible = false;
                                }

                                // Leer factura de honorarios si ya fue registrada
                                int colNroFac = -1;
                                try { colNroFac = drLiq.GetOrdinal("NumeroFacturaHonorarios"); } catch { }
                                if (colNroFac >= 0 && !drLiq.IsDBNull(colNroFac))
                                {
                                    string nroFac = Convert.ToString(drLiq[colNroFac]);
                                    txtNumeroFactura.Text = nroFac;
                                    int colFechaFac = -1;
                                    try { colFechaFac = drLiq.GetOrdinal("FechaFacturaHonorarios"); } catch { }
                                    string fechaStr = (colFechaFac >= 0 && !drLiq.IsDBNull(colFechaFac)) ? Convert.ToDateTime(drLiq[colFechaFac]).ToString("yyyy-MM-dd") : string.Empty;
                                    txtFechaFactura.Text = fechaStr;

                                    int colMontoFac = -1;
                                    try { colMontoFac = drLiq.GetOrdinal("MontoFacturaHonorarios"); } catch { }
                                    decimal? montoReg = (colMontoFac >= 0 && !drLiq.IsDBNull(colMontoFac)) ? Convert.ToDecimal(drLiq[colMontoFac]) : (decimal?)null;
                                    if (montoReg.HasValue)
                                    {
                                        txtMontoFacturadoHonorarios.Text = montoReg.Value.ToString("F2", CultureInfo.InvariantCulture);
                                    }
                                    else if (drLiq["TotalHonorarios"] != DBNull.Value)
                                    {
                                        txtMontoFacturadoHonorarios.Text = Convert.ToDecimal(drLiq["TotalHonorarios"]).ToString("F2", CultureInfo.InvariantCulture);
                                    }

                                    string montoTexto = montoReg.HasValue ? " · Monto Facturado: $" + montoReg.Value.ToString("N2", CultureInfo.InvariantCulture) : (drLiq["TotalHonorarios"] != DBNull.Value ? " · Monto Facturado: $" + Convert.ToDecimal(drLiq["TotalHonorarios"]).ToString("N2", CultureInfo.InvariantCulture) : "");
                                    btnRegistrarFactura.Enabled = false;
                                    txtNumeroFactura.Enabled = txtFechaFactura.Enabled = txtMontoFacturadoHonorarios.Enabled = false;
                                    lblFacturaRegistradaInfo.Text = "Factura registrada: " + Server.HtmlEncode(nroFac) + (string.IsNullOrEmpty(fechaStr) ? "" : " (" + fechaStr + ")") + montoTexto;
                                }
                                else if (drLiq["TotalHonorarios"] != DBNull.Value)
                                {
                                    txtMontoFacturadoHonorarios.Text = Convert.ToDecimal(drLiq["TotalHonorarios"]).ToString("F2", CultureInfo.InvariantCulture);
                                }
                            }
                            else
                            {
                                // Nueva liquidación: inicializar sugerencias
                                decimal porcentajeSugerido = DevolucionLiquidacionService.ObtenerPorcentajeSugerido(idTramite);
                                txtPorcentajePactado.Text = porcentajeSugerido.ToString("F2", CultureInfo.InvariantCulture);
                                lblPorcentajeIva.Text = DevolucionLiquidacionService.ObtenerPorcentajeIvaHonorarios(idTramite, usuario).ToString("F2",CultureInfo.InvariantCulture);
                                RecalcularEnPantalla(true);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
                btnEmitirLiquidacion.Enabled = false;
                btnRegistrarAceptacion.Visible = false;
                btnGenerarHoja.Visible = false;
                btnVerificarEndoso.Visible = false;
                pnlCruceCartera.Visible = false;
                pnlFacturaHonorarios.Visible = false;
            }
        }

        private decimal ObtenerMontoBaseSegunSeleccion()
        {
            decimal monto = 0m;
            string seleccion = ddlBaseCalculo.SelectedValue;
            if (seleccion == "CAPITAL_APROBADO")
            {
                decimal.TryParse(lblCapitalAprobado.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out monto);
            }
            else if (seleccion == "NETO_DEVUELTO")
            {
                decimal.TryParse(lblNetoDevueltoSRI.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out monto);
            }
            else if (seleccion == "TOTAL_CON_INTERESES")
            {
                decimal.TryParse(lblTotalConIntereses.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out monto);
            }
            return monto;
        }

        private void RecalcularEnPantalla(bool inicializarBase = false)
        {
            decimal montoBase = ObtenerMontoBaseSegunSeleccion();
            lblMontoBase.Text = montoBase.ToString("F2", CultureInfo.InvariantCulture);

            decimal porcentaje = ResolucionDefinitivaService.LeerMontoResolucion(txtPorcentajePactado.Text);
            decimal descFinanciero = ResolucionDefinitivaService.LeerMontoResolucion(txtDescuentoFinanciero.Text);

            decimal honorariosCalc = DevolucionLiquidacionService.CalcularHonorarios(montoBase, porcentaje, descFinanciero);
            lblHonorariosCalculados.Text = honorariosCalc.ToString("F2", CultureInfo.InvariantCulture);

            // Inicializa la base sugerida solo al crear; recalcular conserva la edición manual.
            if (inicializarBase) txtHonorariosFinal.Text = honorariosCalc.ToString("F2", CultureInfo.InvariantCulture);

            decimal baseFinal = ResolucionDefinitivaService.LeerMontoResolucion(txtHonorariosFinal.Text);
            decimal tasa = ResolucionDefinitivaService.LeerMontoResolucion(lblPorcentajeIva.Text);
            decimal iva = DevolucionLiquidacionService.CalcularIvaHonorarios(baseFinal, tasa);
            decimal total = baseFinal + iva;
            lblIvaHonorarios.Text = iva.ToString("F2",CultureInfo.InvariantCulture);
            lblTotalHonorarios.Text = total.ToString("F2",CultureInfo.InvariantCulture);
            decimal netoSri = ResolucionDefinitivaService.LeerMontoResolucion(lblNetoDevueltoSRI.Text);
            if (total > netoSri) throw new InvalidOperationException("Los honorarios con IVA superan el neto SRI.");
            lblSubtotalCliente.Text = (netoSri-total).ToString("F2",CultureInfo.InvariantCulture);
        }

        protected void txtHonorariosFinal_TextChanged(object sender, EventArgs e)
        {
            try { RecalcularEnPantalla(); }
            catch (Exception ex) { MostrarMensaje(ex.Message, false); }
        }
        protected void ddlBaseCalculo_SelectedIndexChanged(object sender, EventArgs e)
        {
            txtHonorariosFinal_TextChanged(sender, e);
        }

        protected void btnCalcularHonorarios_Click(object sender, EventArgs e)
        {
            try
            {
                RecalcularEnPantalla();
                MostrarMensaje("Honorarios calculados correctamente según base seleccionada.", true);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
        }

        protected void btnEmitirLiquidacion_Click(object sender, EventArgs e)
        {
            try
            {
                int usuario = Convert.ToInt32(Session["userId"]);
                int idTramite = Convert.ToInt32(hfIdTramite.Value);
                int idLiquidacion;
                int.TryParse(hfIdLiquidacion.Value, out idLiquidacion);
                int id = DevolucionLiquidacionService.GuardarLiquidacion(idLiquidacion, idTramite,
                    Convert.ToInt32(hfIdOrden.Value), Convert.ToInt32(hfIdVenta.Value), ddlBaseCalculo.SelectedValue,
                    ResolucionDefinitivaService.LeerMontoResolucion(txtPorcentajePactado.Text),
                    ResolucionDefinitivaService.LeerMontoResolucion(txtDescuentoFinanciero.Text),
                    ResolucionDefinitivaService.LeerMontoResolucion(txtHonorariosFinal.Text), txtMotivoAjuste.Text,
                    lblFormaPagoSRI.Text, txtNumeroNotaCredito.Text, txtCodigoEndoso.Text, usuario);
                hfIdLiquidacion.Value = id.ToString(CultureInfo.InvariantCulture);
                MostrarMensaje("Borrador guardado. Los honorarios se recalcularon en el servicio.", true);
                CargarDatos(idTramite);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, false); }
        }

        private static void PrepararDocumento(System.Web.UI.WebControls.HyperLink enlace, object documento, int liquidacion)
        {
            enlace.Visible = documento != DBNull.Value && Convert.ToInt32(documento) > 0;
            if (enlace.Visible)
                enlace.NavigateUrl = "LiquidacionDocumento.ashx?liquidacion=" + liquidacion + "&documento=" + Convert.ToInt32(documento);
        }

        protected void btnGenerarHoja_Click(object sender, EventArgs e)
        {
            try
            {
                LiquidacionDocumentoService.EmitirHoja(Convert.ToInt32(hfIdLiquidacion.Value), Convert.ToInt32(hfIdTramite.Value), Convert.ToInt32(Session["userId"]));
                MostrarMensaje("Hoja emitida y archivada. Abra la hoja vigente para imprimirla y obtener la firma del cliente.", true);
                CargarDatos(Convert.ToInt32(hfIdTramite.Value));
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, false); }
        }

        protected void btnVerificarEndoso_Click(object sender, EventArgs e)
        {
            try
            {
                if (!fuEndoso.HasFile) throw new InvalidOperationException("Adjunte la evidencia del endoso en PDF.");
                LiquidacionDocumentoService.RegistrarEndoso(Convert.ToInt32(hfIdLiquidacion.Value), Convert.ToInt32(hfIdTramite.Value),
                    Convert.ToInt32(Session["userId"]), fuEndoso.FileBytes, fuEndoso.FileName, chkEndosoRevisado.Checked, txtCodigoEndoso.Text);
                chkEndosoRevisado.Checked = false;
                MostrarMensaje("Endoso verificado con evidencia. Emita la hoja vigente de liquidación.", true);
                CargarDatos(Convert.ToInt32(hfIdTramite.Value));
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, false); }
        }

        protected void btnRegistrarAceptacion_Click(object sender, EventArgs e)
        {
            try
            {
                if (!fuFirma.HasFile) throw new InvalidOperationException("Adjunte la aceptación firmada en PDF.");
                LiquidacionDocumentoService.RegistrarAceptacionFirmada(Convert.ToInt32(hfIdLiquidacion.Value), Convert.ToInt32(hfIdTramite.Value),
                    Convert.ToInt32(Session["userId"]), fuFirma.FileBytes, fuFirma.FileName, chkFirmaRevisada.Checked, Convert.ToInt32(hfHojaLiquidacionId.Value));
                chkFirmaRevisada.Checked = false;
                MostrarMensaje("Aceptación firmada vinculada a la hoja vigente. Liquidación ACEPTADA.", true);
                CargarDatos(Convert.ToInt32(hfIdTramite.Value));
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, false); }
        }

        protected void btnAplicarCartera_Click(object sender, EventArgs e)
        {
            try
            {
                int idLiq = 0;
                if (!int.TryParse(hfIdLiquidacion.Value, out idLiq) || idLiq <= 0)
                    throw new InvalidOperationException("No se ha seleccionado una liquidación válida.");

                var deudas = new System.Collections.Generic.List<CompensacionCarteraDto>();

                foreach (System.Web.UI.WebControls.GridViewRow row in gvCarteraCliente.Rows)
                {
                    var chk = row.FindControl("chkSeleccionar") as System.Web.UI.WebControls.CheckBox;
                    if (chk != null && chk.Checked)
                    {
                        int idDoc = Convert.ToInt32(gvCarteraCliente.DataKeys[row.RowIndex].Value);
                        var txtApli = row.FindControl("txtMontoAplicar") as System.Web.UI.WebControls.TextBox;
                        var txtCond = row.FindControl("txtMontoCondonar") as System.Web.UI.WebControls.TextBox;
                        var txtMotivo = row.FindControl("txtMotivoCondonacion") as System.Web.UI.WebControls.TextBox;

                        decimal montoApli = ResolucionDefinitivaService.LeerMontoResolucion(txtApli == null ? "" : txtApli.Text);
                        decimal montoCond = ResolucionDefinitivaService.LeerMontoResolucion(txtCond == null ? "" : txtCond.Text);
                        string motivo = txtMotivo != null ? txtMotivo.Text : string.Empty;

                        deudas.Add(new CompensacionCarteraDto
                        {
                            IdDocumentoCartera = idDoc,
                            MontoAplicado = montoApli,
                            MontoCondonado = montoCond,
                            MotivoCondonacion = motivo
                        });
                    }
                }

                if (deudas.Count == 0)
                    throw new InvalidOperationException("Debe seleccionar al menos una deuda con monto a compensar.");

                int usuario = 0;
                int.TryParse(Convert.ToString(Session["userId"]), out usuario);

                DevolucionLiquidacionService.AplicarCompensacionCartera(idLiq, deudas, usuario);

                MostrarMensaje("Compensación de cartera aplicada exitosamente. La liquidación ha cambiado a estado PAGADA.", true);

                int idTramite = Convert.ToInt32(hfIdTramite.Value);
                CargarDatos(idTramite);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
        }

        protected void btnRegistrarFactura_Click(object sender, EventArgs e)
        {
            try
            {
                int idLiq = 0;
                if (!int.TryParse(hfIdLiquidacion.Value, out idLiq) || idLiq <= 0)
                    throw new InvalidOperationException("No se ha seleccionado una liquidación válida.");

                string nroFactura = txtNumeroFactura.Text;
                DateTime fechaFactura;
                if (!DateTime.TryParse(txtFechaFactura.Text, out fechaFactura))
                {
                    throw new InvalidOperationException("Ingrese una fecha de factura válida.");
                }

                int usuario = 0;
                int.TryParse(Convert.ToString(Session["userId"]), out usuario);

                decimal montoFacturado = ResolucionDefinitivaService.LeerMontoResolucion(txtMontoFacturadoHonorarios.Text);

                DevolucionLiquidacionService.RegistrarFacturaHonorarios(idLiq, nroFactura, fechaFactura, montoFacturado, usuario);

                MostrarMensaje("Factura de honorarios registrada correctamente.", true);

                int idTramite = Convert.ToInt32(hfIdTramite.Value);
                CargarDatos(idTramite);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
        }

        protected void btnCerrarSinCartera_Click(object sender, EventArgs e)
        {
            try
            {
                int idLiq = 0;
                if (!int.TryParse(hfIdLiquidacion.Value, out idLiq) || idLiq <= 0)
                    throw new InvalidOperationException("No se ha seleccionado una liquidación válida.");

                int usuario = 0;
                int.TryParse(Convert.ToString(Session["userId"]), out usuario);

                DevolucionLiquidacionService.CerrarLiquidacionSinCartera(idLiq, usuario);

                MostrarMensaje("Liquidación cerrada y marcada como PAGADA con éxito (sin deudas de cartera por compensar).", true);

                int idTramite = Convert.ToInt32(hfIdTramite.Value);
                CargarDatos(idTramite);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
        }

        private void MostrarMensaje(string texto, bool esExito)
        {
            lblMensaje.Text = Server.HtmlEncode(texto);
            lblMensaje.CssClass = esExito ? "alert-box alert-success" : "alert-box alert-error";
            lblMensaje.Visible = true;
        }
    }
}
