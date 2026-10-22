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
                // Validación de estado CONTESTACION y resolución validada
                DevolucionLiquidacionService.ValidarEstadoTramiteParaLiquidacion(idTramite);

                using (var cn = new SqlConnection(CadenaConexion))
                {
                    cn.Open();
                    using (var cmd = new SqlCommand(@"
SELECT g.sec AS TramiteId,
       'TRM-' + RIGHT('000000'+CONVERT(VARCHAR(12),g.sec),6) AS NroProceso,
       g.tramiteNum,
       g.nombreRazonSocial,
       COALESCE(c.ruc, c.cedula, '-') AS RucCliente,
       g.tipoTramite,
       g.nroContestacion,
       g.fechaContestacion,
       ISNULL(g.valorAprobado, 0.00) AS CapitalAprobado,
       ISNULL(g.valorAprobadoIntereses, ISNULL(g.valorAprobado, 0.00)) AS TotalConIntereses,
       ISNULL(g.valorDeudaCompensada, 0.00) AS DeudaCompensada,
       ISNULL(g.valorDevolucionCompensada, ISNULL(g.valorAprobadoIntereses, 0.00) - ISNULL(g.valorDeudaCompensada, 0.00)) AS NetoDevueltoSRI,
       ISNULL(g.formaPago, 'BANCO') AS FormaPago,
       ISNULL(g.numeroNotaCredito, '') AS NumeroNotaCredito,
       g.estadoCrm,
       g.estadoSri,
       ISNULL(g.resolucionValidada, 0) AS ResolucionValidada,
       g.tasa,
       o.Id AS OportunidadId,
       o.VentaId,
       (SELECT TOP 1 od.Id FROM dbo.GTORDENESDEVOLUCIONES od WHERE od.VentaId = o.VentaId ORDER BY od.Id DESC) AS OrdenId
FROM dbo.GTSEGUIMIENTOTRAMITES g
LEFT JOIN dbo.AnalisisOportunidadTramite o ON o.Id = g.idOportunidad
LEFT JOIN dbo.GTCLIENTESSERVICIOS v ON v.sec = o.VentaId
LEFT JOIN dbo.CLIENTES c ON c.codCliente = v.codCliente OR c.nombreRazonSocial = g.nombreRazonSocial
WHERE g.sec = @sec;", cn))
                    {
                        cmd.Parameters.AddWithValue("@sec", idTramite);
                        using (var dr = cmd.ExecuteReader())
                        {
                            if (!dr.Read())
                            {
                                MostrarMensaje("No se encontraron los datos del trámite indicado.", false);
                                btnEmitirLiquidacion.Enabled = false;
                                return;
                            }

                            lblNroProceso.Text = Convert.ToString(dr["NroProceso"]);
                            lblTramiteNum.Text = Convert.ToString(dr["tramiteNum"]);
                            lblCliente.Text = Convert.ToString(dr["nombreRazonSocial"]);
                            lblRuc.Text = Convert.ToString(dr["RucCliente"]);
                            lblNroResolucion.Text = dr["nroContestacion"] != DBNull.Value ? Convert.ToString(dr["nroContestacion"]) : "S/N";
                            lblFechaResolucion.Text = dr["fechaContestacion"] != DBNull.Value ? Convert.ToDateTime(dr["fechaContestacion"]).ToString("dd/MM/yyyy") : "-";

                            string formaPago = Convert.ToString(dr["FormaPago"]);
                            lblFormaPagoSRI.Text = formaPago;
                            lblNumeroNotaCreditoSRI.Text = Convert.ToString(dr["NumeroNotaCredito"]);

                            decimal capital = Convert.ToDecimal(dr["CapitalAprobado"]);
                            decimal totalConInt = Convert.ToDecimal(dr["TotalConIntereses"]);
                            decimal compensacion = Convert.ToDecimal(dr["DeudaCompensada"]);
                            decimal netoSri = Convert.ToDecimal(dr["NetoDevueltoSRI"]);
                            decimal intereses = Math.Max(0m, totalConInt - capital);

                            lblCapitalAprobado.Text = capital.ToString("F2", CultureInfo.InvariantCulture);
                            lblTotalConIntereses.Text = totalConInt.ToString("F2", CultureInfo.InvariantCulture);
                            lblInteresesAprobado.Text = intereses.ToString("F2", CultureInfo.InvariantCulture);
                            lblCompensacion.Text = compensacion.ToString("F2", CultureInfo.InvariantCulture);
                            lblNetoDevueltoSRI.Text = netoSri.ToString("F2", CultureInfo.InvariantCulture);

                            hfIdVenta.Value = dr["VentaId"] != DBNull.Value ? Convert.ToString(dr["VentaId"]) : "0";
                            hfIdOrden.Value = dr["OrdenId"] != DBNull.Value ? Convert.ToString(dr["OrdenId"]) : "0";

                            bool esNotaCredito = formaPago.ToUpperInvariant().Contains("NOTA") || formaPago.ToUpperInvariant().Contains("CREDITO");
                            pnlEndoso.Visible = esNotaCredito;
                            if (esNotaCredito)
                            {
                                txtNumeroNotaCredito.Text = Convert.ToString(dr["NumeroNotaCredito"]);
                            }
                        }
                    }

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
                                hfIdLiquidacion.Value = idLiq.ToString(CultureInfo.InvariantCulture);

                                string baseCalc = Convert.ToString(drLiq["BaseCalculoHonorarios"]);
                                if (ddlBaseCalculo.Items.FindByValue(baseCalc) != null)
                                    ddlBaseCalculo.SelectedValue = baseCalc;

                                txtPorcentajePactado.Text = Convert.ToDecimal(drLiq["PorcentajePactado"]).ToString("F2", CultureInfo.InvariantCulture);
                                txtDescuentoFinanciero.Text = Convert.ToDecimal(drLiq["ValorDescuentoFinanciero"]).ToString("F2", CultureInfo.InvariantCulture);
                                lblHonorariosCalculados.Text = Convert.ToDecimal(drLiq["ValorHonorariosCalculado"]).ToString("F2", CultureInfo.InvariantCulture);
                                txtHonorariosFinal.Text = Convert.ToDecimal(drLiq["ValorHonorariosFinal"]).ToString("F2", CultureInfo.InvariantCulture);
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

                                    int idCliente = 0;
                                    using (var cmdCli = new SqlCommand("SELECT idCliente FROM dbo.GTCLIENTESSERVICIOS WHERE sec = @ventaId;", cn))
                                    {
                                        cmdCli.Parameters.AddWithValue("@ventaId", drLiq["VentaId"]);
                                        object oCli = cmdCli.ExecuteScalar();
                                        if (oCli != null && oCli != DBNull.Value) idCliente = Convert.ToInt32(oCli);
                                    }

                                    decimal subtotalCli = Convert.ToDecimal(drLiq["SubtotalCliente"]);
                                    lblDisponibleCruce.Text = subtotalCli.ToString("C2", CultureInfo.InvariantCulture);

                                    var cobranzaDa = new AspxMvc.Clases.CobranzaDataAccess();
                                    var dtCartera = cobranzaDa.ObtenerDocumentosPendientesPago(idCliente);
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
                                    btnRegistrarAceptacion.Visible = true;
                                    btnEmitirLiquidacion.Text = "Guardar Cambios de Liquidación";
                                    lblAuditoria.Text = "Liquidación en estado PENDIENTE";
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
                                    else if (drLiq["ValorHonorariosFinal"] != DBNull.Value)
                                    {
                                        txtMontoFacturadoHonorarios.Text = Convert.ToDecimal(drLiq["ValorHonorariosFinal"]).ToString("F2", CultureInfo.InvariantCulture);
                                    }

                                    string montoTexto = montoReg.HasValue ? " · Monto Facturado: $" + montoReg.Value.ToString("N2", CultureInfo.InvariantCulture) : (drLiq["ValorHonorariosFinal"] != DBNull.Value ? " · Monto Facturado: $" + Convert.ToDecimal(drLiq["ValorHonorariosFinal"]).ToString("N2", CultureInfo.InvariantCulture) : "");
                                    lblFacturaRegistradaInfo.Text = "Factura registrada: " + nroFac + (string.IsNullOrEmpty(fechaStr) ? "" : " (" + fechaStr + ")") + montoTexto;
                                }
                                else if (drLiq["ValorHonorariosFinal"] != DBNull.Value)
                                {
                                    txtMontoFacturadoHonorarios.Text = Convert.ToDecimal(drLiq["ValorHonorariosFinal"]).ToString("F2", CultureInfo.InvariantCulture);
                                }
                            }
                            else
                            {
                                // Nueva liquidación: inicializar sugerencias
                                decimal porcentajeSugerido = DevolucionLiquidacionService.ObtenerPorcentajeSugerido(idTramite);
                                txtPorcentajePactado.Text = porcentajeSugerido.ToString("F2", CultureInfo.InvariantCulture);
                                RecalcularEnPantalla();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
                btnEmitirLiquidacion.Enabled = false;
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

        private void RecalcularEnPantalla()
        {
            decimal montoBase = ObtenerMontoBaseSegunSeleccion();
            lblMontoBase.Text = montoBase.ToString("F2", CultureInfo.InvariantCulture);

            decimal porcentaje = 0m;
            if (!decimal.TryParse(txtPorcentajePactado.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out porcentaje) &&
                !decimal.TryParse(txtPorcentajePactado.Text, out porcentaje))
            {
                porcentaje = 0m;
            }

            decimal descFinanciero = 0m;
            if (!decimal.TryParse(txtDescuentoFinanciero.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out descFinanciero) &&
                !decimal.TryParse(txtDescuentoFinanciero.Text, out descFinanciero))
            {
                descFinanciero = 0m;
            }

            decimal honorariosCalc = DevolucionLiquidacionService.CalcularHonorarios(montoBase, porcentaje, descFinanciero);
            lblHonorariosCalculados.Text = honorariosCalc.ToString("F2", CultureInfo.InvariantCulture);

            // Si es nuevo cálculo o no se ha modificado manualmente, sincronizar honorarios final
            txtHonorariosFinal.Text = honorariosCalc.ToString("F2", CultureInfo.InvariantCulture);

            decimal netoSri = 0m;
            decimal.TryParse(lblNetoDevueltoSRI.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out netoSri);

            decimal subtotal = Math.Max(0m, netoSri - honorariosCalc);
            lblSubtotalCliente.Text = subtotal.ToString("F2", CultureInfo.InvariantCulture);
        }

        protected void ddlBaseCalculo_SelectedIndexChanged(object sender, EventArgs e)
        {
            RecalcularEnPantalla();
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
                int idTramite = Convert.ToInt32(hfIdTramite.Value);
                int idOrden = Convert.ToInt32(hfIdOrden.Value);
                int idVenta = Convert.ToInt32(hfIdVenta.Value);

                decimal porcentaje = 0m;
                if (!decimal.TryParse(txtPorcentajePactado.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out porcentaje) &&
                    !decimal.TryParse(txtPorcentajePactado.Text, out porcentaje))
                {
                    throw new InvalidOperationException("Ingrese un porcentaje de honorarios válido.");
                }

                decimal descFinanciero = 0m;
                if (!decimal.TryParse(txtDescuentoFinanciero.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out descFinanciero) &&
                    !decimal.TryParse(txtDescuentoFinanciero.Text, out descFinanciero))
                {
                    descFinanciero = 0m;
                }

                decimal honorariosCalc = 0m;
                if (!decimal.TryParse(lblHonorariosCalculados.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out honorariosCalc) &&
                    !decimal.TryParse(lblHonorariosCalculados.Text, out honorariosCalc))
                {
                    honorariosCalc = 0m;
                }

                decimal honorariosFinal = 0m;
                if (!decimal.TryParse(txtHonorariosFinal.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out honorariosFinal) &&
                    !decimal.TryParse(txtHonorariosFinal.Text, out honorariosFinal))
                {
                    throw new InvalidOperationException("Ingrese un valor válido para los honorarios finales.");
                }

                decimal netoSri = 0m;
                decimal.TryParse(lblNetoDevueltoSRI.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out netoSri);

                string motivo = txtMotivoAjuste.Text;
                string baseCalculo = ddlBaseCalculo.SelectedValue;
                string formaPago = lblFormaPagoSRI.Text;
                string nroNC = txtNumeroNotaCredito.Text;
                string codEndoso = txtCodigoEndoso.Text;

                // Validación de liquidación comercial (T-6.3, T-6.5, T-6.6)
                DevolucionLiquidacionService.ValidarLiquidacion(honorariosCalc, honorariosFinal, netoSri, motivo);
                DevolucionLiquidacionService.ValidarEndosoNotaCredito(formaPago, codEndoso);

                int usuario = 0;
                int.TryParse(Convert.ToString(Session["userId"]), out usuario);

                int idLiqExistente = 0;
                int.TryParse(hfIdLiquidacion.Value, out idLiqExistente);

                if (idLiqExistente > 0)
                {
                    // Actualizar liquidación existente
                    using (var cn = new SqlConnection(CadenaConexion))
                    using (var cmd = new SqlCommand(@"
UPDATE dbo.GTLiquidacionDevolucion
SET BaseCalculoHonorarios = @base,
    PorcentajePactado = @porc,
    ValorDescuentoFinanciero = @descFin,
    ValorHonorariosCalculado = @honCalc,
    ValorHonorariosFinal = @honFin,
    DiferenciaHonorarios = @dif,
    MotivoAjusteHonorarios = @motivo,
    SubtotalCliente = @subtotal,
    ValorNetoTransferirCliente = @subtotal,
    NumeroNotaCredito = @nroNC,
    CodigoEndoso = @codEndoso,
    UsuarioModificacion = @usuario,
    FechaModificacion = GETDATE()
WHERE Id = @id AND Estado = 'PENDIENTE';", cn))
                    {
                        cmd.Parameters.AddWithValue("@id", idLiqExistente);
                        cmd.Parameters.AddWithValue("@base", baseCalculo);
                        cmd.Parameters.AddWithValue("@porc", porcentaje);
                        cmd.Parameters.AddWithValue("@descFin", descFinanciero);
                        cmd.Parameters.AddWithValue("@honCalc", honorariosCalc);
                        cmd.Parameters.AddWithValue("@honFin", honorariosFinal);
                        cmd.Parameters.AddWithValue("@dif", honorariosFinal - honorariosCalc);
                        cmd.Parameters.AddWithValue("@motivo", (object)(motivo ?? string.Empty).Trim());
                        cmd.Parameters.AddWithValue("@subtotal", Math.Max(0m, netoSri - honorariosFinal));
                        cmd.Parameters.AddWithValue("@nroNC", (object)(nroNC ?? string.Empty).Trim());
                        cmd.Parameters.AddWithValue("@codEndoso", (object)(codEndoso ?? string.Empty).Trim());
                        cmd.Parameters.AddWithValue("@usuario", usuario);
                        cn.Open();
                        cmd.ExecuteNonQuery();
                    }

                    MostrarMensaje("Liquidación actualizada correctamente en estado PENDIENTE.", true);
                }
                else
                {
                    // Nueva liquidación
                    int nuevoId = DevolucionLiquidacionService.RegistrarLiquidacion(
                        idTramite,
                        idOrden,
                        idVenta,
                        baseCalculo,
                        porcentaje,
                        descFinanciero,
                        honorariosCalc,
                        honorariosFinal,
                        motivo,
                        formaPago,
                        nroNC,
                        codEndoso,
                        usuario);

                    hfIdLiquidacion.Value = nuevoId.ToString(CultureInfo.InvariantCulture);
                    MostrarMensaje("Liquidación comercial emitida exitosamente en estado PENDIENTE. Lista para aceptación del cliente.", true);
                }

                CargarDatos(idTramite);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
        }

        protected void btnRegistrarAceptacion_Click(object sender, EventArgs e)
        {
            try
            {
                int idLiquidacion = 0;
                if (!int.TryParse(hfIdLiquidacion.Value, out idLiquidacion) || idLiquidacion <= 0)
                {
                    throw new InvalidOperationException("No hay una liquidación activa seleccionada para aceptar.");
                }

                int usuario = 0;
                int.TryParse(Convert.ToString(Session["userId"]), out usuario);

                DevolucionLiquidacionService.RegistrarAceptacionCliente(idLiquidacion, DateTime.Now, usuario);

                MostrarMensaje("Aceptación del cliente formalizada exitosamente. La liquidación ha cambiado a estado ACEPTADA.", true);

                int idTramite = Convert.ToInt32(hfIdTramite.Value);
                CargarDatos(idTramite);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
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

                        decimal montoApli = 0m;
                        if (txtApli != null)
                        {
                            decimal.TryParse(txtApli.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out montoApli);
                        }

                        decimal montoCond = 0m;
                        if (txtCond != null)
                        {
                            decimal.TryParse(txtCond.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out montoCond);
                        }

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
                    fechaFactura = DateTime.Now;
                }

                int usuario = 0;
                int.TryParse(Convert.ToString(Session["userId"]), out usuario);

                decimal montoFacturado = 0m;
                if (!string.IsNullOrWhiteSpace(txtMontoFacturadoHonorarios.Text))
                {
                    if (!decimal.TryParse(txtMontoFacturadoHonorarios.Text.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out montoFacturado) || montoFacturado < 0m)
                    {
                        MostrarMensaje("Debe ingresar un monto facturado válido mayor o igual a cero.", false);
                        return;
                    }
                }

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
