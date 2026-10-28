using System;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public partial class NotasNegociaciones : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // Protección estricta de Backend: Solo Administrador autorizado
            if (!AccesoAdministrador.Actual)
            {
                Response.Redirect("~/Principal.aspx", true);
                return;
            }

            if (!IsPostBack)
            {
                CargarComboLotesBolsa();
                CargarGrillaNotas();
                CargarGrillaBolsa();

                // Si viene un trámite especificado por URL
                int idTramite;
                if (int.TryParse(Request.QueryString["idTramite"], out idTramite) && idTramite > 0)
                {
                    CargarDetalleTramite(idTramite);
                }
            }

            pnlTabNotas.Style["display"] = hfTabActiva.Value == "bolsa" ? "none" : "block";
            pnlTabBolsa.Style["display"] = hfTabActiva.Value == "bolsa" ? "block" : "none";
            ScriptManager.RegisterStartupScript(this, GetType(), "HideLoaderLoad", "if(typeof ocultarLoaderGlobal==='function') ocultarLoaderGlobal();", true);
        }

        private void MostrarMensaje(string mensaje, bool esExito)
        {
            pnlMensaje.Visible = true;
            divAlert.Attributes["class"] = esExito ? "nn-alert nn-alert-success" : "nn-alert nn-alert-error";
            litMensaje.Text = Server.HtmlEncode(mensaje);
        }

        private void LimpiarMensaje()
        {
            pnlMensaje.Visible = false;
            litMensaje.Text = string.Empty;
        }

        protected void btnTabNotas_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "notas";
            pnlTabNotas.Style["display"] = "block";
            pnlTabBolsa.Style["display"] = "none";
        }

        protected void btnTabBolsa_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "bolsa";
            pnlTabNotas.Style["display"] = "none";
            pnlTabBolsa.Style["display"] = "block";
        }

        private void CargarGrillaNotas()
        {
            try
            {
                var dt = NotasNegociacionesService.ListarTramitesNotasCredito(txtFiltroTexto.Text, ddlFiltroEstado.SelectedValue);
                gvNotas.DataSource = dt;
                gvNotas.DataBind();

                var dtFin = NotasNegociacionesService.ListarTramitesNotasCredito(txtFiltroTexto.Text, "F");
                if (gvHistoricoFinalizados != null)
                {
                    gvHistoricoFinalizados.DataSource = dtFin;
                    gvHistoricoFinalizados.DataBind();
                }
                if (litCountFinalizados != null)
                {
                    litCountFinalizados.Text = dtFin.Rows.Count.ToString();
                }

                if (gvHistoricoForm != null)
                {
                    gvHistoricoForm.DataSource = dtFin;
                    gvHistoricoForm.DataBind();
                }
                if (litCountFinalizadosForm != null)
                {
                    litCountFinalizadosForm.Text = dtFin.Rows.Count.ToString();
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al consultar trámites con notas de crédito: " + ex.Message, false);
            }
        }

        private void CargarGrillaBolsa()
        {
            try
            {
                var lista = NotasNegociacionesService.ObtenerBolsaNegociaciones();
                gvBolsa.DataSource = lista;
                gvBolsa.DataBind();
                if (litCountBolsa != null)
                {
                    litCountBolsa.Text = lista.Count.ToString();
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al consultar bolsa de negociación: " + ex.Message, false);
            }
        }

        private void CargarComboLotesBolsa()
        {
            ddlBolsaLote.Items.Clear();
            ddlBolsaLote.Items.Add(new ListItem("— Seleccionar lote de liquidación Bolsa —", ""));
            var lista = NotasNegociacionesService.ObtenerBolsaNegociaciones();
            foreach (var b in lista)
            {
                string text = string.Format(CultureInfo.InvariantCulture, "Liq {0} - Tasa {1:P2} ({2:dd/MM/yyyy})", b.LiquidacionId, b.TasaAplicable, b.FechaNegociacion);
                ddlBolsaLote.Items.Add(new ListItem(text, b.LiquidacionId));
            }
        }

        protected void btnBuscar_Click(object sender, EventArgs e)
        {
            LimpiarMensaje();
            CargarGrillaNotas();
            upGeneral.Update();
        }

        protected void btnLimpiar_Click(object sender, EventArgs e)
        {
            txtFiltroTexto.Text = string.Empty;
            ddlFiltroEstado.SelectedValue = "TODOS";
            LimpiarMensaje();
            CargarGrillaNotas();
            upGeneral.Update();
        }

        protected void gvNotas_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "SeleccionarTramite")
            {
                int tramiteId;
                if (int.TryParse(Convert.ToString(e.CommandArgument), out tramiteId))
                {
                    CargarDetalleTramite(tramiteId);
                }
            }
        }

        private void CargarDetalleTramite(int tramiteId)
        {
            try
            {
                LimpiarMensaje();
                var dto = NotasNegociacionesService.ObtenerDetalle(tramiteId);
                if (dto == null)
                {
                    MostrarMensaje("No se encontró el trámite seleccionado.", false);
                    pnlDetalleEdicion.Visible = false;
                    upGeneral.Update();
                    return;
                }

                hfTramiteId.Value = dto.TramiteId.ToString(CultureInfo.InvariantCulture);
                lblDetalleTitulo.Text = string.Format("{0} - {1} (RUC: {2})", dto.TramiteSri, dto.Cliente, dto.Identificacion);

                // Bloque 1: Resolución SRI
                txtResNumero.Text = dto.NumeroResolucion;
                txtResFecha.Text = dto.FechaResolucion.HasValue ? dto.FechaResolucion.Value.ToString("yyyy-MM-dd") : string.Empty;
                txtResCapital.Text = dto.ValorResolucion.ToString("F2", CultureInfo.InvariantCulture);
                txtResTotal.Text = dto.TotalConIntereses.ToString("F2", CultureInfo.InvariantCulture);
                txtResInteres.Text = dto.Interes.ToString("F2", CultureInfo.InvariantCulture);
                txtResCompensada.Text = dto.DeudaCompensada.ToString("F2", CultureInfo.InvariantCulture);
                txtResNeto.Text = dto.NetoSri.ToString("F2", CultureInfo.InvariantCulture);
                if (ddlResFormaPago.Items.FindByValue(dto.FormaPago) != null)
                    ddlResFormaPago.SelectedValue = dto.FormaPago;
                txtResNotaCredito.Text = dto.NumeroNotaCredito;
                txtCodigoEndoso.Text = dto.CodigoEndoso;

                // Bloque 2: Negociación y Descuento
                txtBuscarLoteBolsa.Text = dto.LiquidacionId ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(dto.LiquidacionId))
                {
                    if (ddlBolsaLote.Items.FindByValue(dto.LiquidacionId) != null)
                        ddlBolsaLote.SelectedValue = dto.LiquidacionId;
                    lblMensajeLoteBolsa.Text = "✓ Liquidación Bolsa " + dto.LiquidacionId + " asignada.";
                    lblMensajeLoteBolsa.Style["color"] = "#16a34a";
                }
                else
                {
                    ddlBolsaLote.SelectedIndex = 0;
                    lblMensajeLoteBolsa.Text = "Digite el ID para autocompletar";
                    lblMensajeLoteBolsa.Style["color"] = "#64748b";
                }

                txtTasaDescuento.Text = dto.TasaDescuento.ToString("F2", CultureInfo.InvariantCulture);
                txtValorDescuento.Text = dto.ValorDescuento.ToString("F2", CultureInfo.InvariantCulture);
                txtFechaLiquidacion.Text = dto.FechaLiquidacion.HasValue ? dto.FechaLiquidacion.Value.ToString("yyyy-MM-dd") : string.Empty;
                txtDiasHastaNeg.Text = dto.DiasHastaNegociacion.ToString(CultureInfo.InvariantCulture);
                txtDiasDesdeNeg.Text = dto.DiasNegociacionHastaHoy.ToString(CultureInfo.InvariantCulture);
                txtSubtotalALiquidar.Text = dto.SubtotalALiquidar.ToString("F2", CultureInfo.InvariantCulture);
                txtPorcentajeComision.Text = dto.PorcentajeComision.ToString("F2", CultureInfo.InvariantCulture);
                txtValorComision.Text = dto.ValorComision.ToString("F2", CultureInfo.InvariantCulture);
                txtSubtotal.Text = dto.Subtotal.ToString("F2", CultureInfo.InvariantCulture);
                txtSaldoSistema.Text = dto.SaldoSegunSistema.ToString("F2", CultureInfo.InvariantCulture);
                txtValorPendienteNumeros.Text = dto.ValorPendienteNumeros.ToString("F2", CultureInfo.InvariantCulture);
                txtLiquidoTransferir.Text = dto.LiquidoATransferir.ToString("F2", CultureInfo.InvariantCulture);

                // Bloque 3: Datos de pago al cliente
                txtBanco.Text = dto.Banco;
                if (!string.IsNullOrWhiteSpace(dto.TipoCuenta) && ddlTipoCuenta.Items.FindByValue(dto.TipoCuenta) != null)
                    ddlTipoCuenta.SelectedValue = dto.TipoCuenta;
                txtNumeroCuenta.Text = dto.NumeroCuenta;
                txtCorreo.Text = dto.Correo;
                txtPago1.Text = dto.Pago1Realizado.ToString("F2", CultureInfo.InvariantCulture);
                txtFechaPago1.Text = dto.FechaPago1.HasValue ? dto.FechaPago1.Value.ToString("yyyy-MM-dd") : string.Empty;
                txtPago2.Text = dto.Pago2Realizado.ToString("F2", CultureInfo.InvariantCulture);
                txtFechaPago2.Text = dto.FechaPago2.HasValue ? dto.FechaPago2.Value.ToString("yyyy-MM-dd") : string.Empty;
                txtSaldo.Text = dto.Saldo.ToString("F2", CultureInfo.InvariantCulture);
                txtIndicadorPendiente.Text = dto.IndicadorPendiente.ToString("F2", CultureInfo.InvariantCulture);
                txtObservaciones.Text = dto.Observaciones;

                // Bloque 4: Cierre
                txtFechaAcreditacionFinal.Text = dto.FechaAcreditacionFinal.HasValue ? dto.FechaAcreditacionFinal.Value.ToString("yyyy-MM-dd") : string.Empty;

                // Histórico de trámites guardados y finalizados
                try
                {
                    var dtFin = NotasNegociacionesService.ListarTramitesNotasCredito(string.Empty, "F");
                    if (gvHistoricoForm != null)
                    {
                        gvHistoricoForm.DataSource = dtFin;
                        gvHistoricoForm.DataBind();
                    }
                    if (litCountFinalizadosForm != null)
                        litCountFinalizadosForm.Text = dtFin.Rows.Count.ToString();
                }
                catch
                {
                    if (litCountFinalizadosForm != null)
                        litCountFinalizadosForm.Text = "0";
                }

                lnkIrALiquidacionComercial.Visible = dto.ResolucionValidada;
                lnkIrALiquidacionComercial.NavigateUrl = "LiquidacionDevoluciones.aspx?idTramite=" + dto.TramiteId.ToString(CultureInfo.InvariantCulture);

                pnlDetalleEdicion.Visible = true;
                upGeneral.Update();
                ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "ScrollToDetalle", 
                    "setTimeout(function(){ var el = document.getElementById('" + pnlDetalleEdicion.ClientID + "'); if(el) el.scrollIntoView({ behavior: 'smooth', block: 'start' }); if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas(); }, 100);", true);
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al cargar detalle del trámite: " + ex.Message, false);
                upGeneral.Update();
                ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "HideLoaderErr", "if(typeof ocultarLoaderGlobal==='function') ocultarLoaderGlobal();", true);
            }
        }

        private static decimal ParseDecimal(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0m;
            text = text.Trim().Replace("$", "").Replace("%", "").Replace(" ", "");

            bool hasDot = text.Contains(".");
            bool hasComma = text.Contains(",");

            if (hasDot && hasComma)
            {
                if (text.LastIndexOf(',') > text.LastIndexOf('.'))
                {
                    // Formato español: 25.000,00 -> 25000.00
                    text = text.Replace(".", "").Replace(",", ".");
                }
                else
                {
                    // Formato US: 25,000.00 -> 25000.00
                    text = text.Replace(",", "");
                }
            }
            else if (hasComma)
            {
                if (text.IndexOf(',') != text.LastIndexOf(','))
                {
                    text = text.Replace(",", "");
                }
                else
                {
                    text = text.Replace(",", ".");
                }
            }
            else if (hasDot)
            {
                if (text.IndexOf('.') != text.LastIndexOf('.'))
                {
                    text = text.Replace(".", "");
                }
            }

            decimal val;
            if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out val))
                return val;
            if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.CurrentCulture, out val))
                return val;
            return 0m;
        }

        private NotasNegociacionesService.NotaNegociacionDto ObtenerDtoDesdeFormulario(int tramiteId)
        {
            DateTime fRes;
            DateTime? fechaRes = DateTime.TryParse(txtResFecha.Text, out fRes) ? (DateTime?)fRes : null;

            DateTime fLiq;
            DateTime? fechaLiq = DateTime.TryParse(txtFechaLiquidacion.Text, out fLiq) ? (DateTime?)fLiq : null;

            DateTime fp1;
            DateTime? fechaP1 = DateTime.TryParse(txtFechaPago1.Text, out fp1) ? (DateTime?)fp1 : null;

            DateTime fp2;
            DateTime? fechaP2 = DateTime.TryParse(txtFechaPago2.Text, out fp2) ? (DateTime?)fp2 : null;

            DateTime fa;
            DateTime? fechaAcred = DateTime.TryParse(txtFechaAcreditacionFinal.Text, out fa) ? (DateTime?)fa : null;

            return new NotasNegociacionesService.NotaNegociacionDto
            {
                TramiteId = tramiteId,
                NumeroResolucion = (txtResNumero.Text ?? string.Empty).Trim(),
                FechaResolucion = fechaRes,
                ValorResolucion = ParseDecimal(txtResCapital.Text),
                TotalConIntereses = ParseDecimal(txtResTotal.Text),
                DeudaCompensada = ParseDecimal(txtResCompensada.Text),
                FormaPago = ddlResFormaPago.SelectedValue,
                NumeroNotaCredito = (txtResNotaCredito.Text ?? string.Empty).Trim(),
                CodigoEndoso = (txtCodigoEndoso.Text ?? string.Empty).Trim(),

                LiquidacionId = !string.IsNullOrWhiteSpace(txtBuscarLoteBolsa.Text) ? txtBuscarLoteBolsa.Text.Trim() : ddlBolsaLote.SelectedValue,
                TasaDescuento = ParseDecimal(txtTasaDescuento.Text),
                FechaLiquidacion = fechaLiq,
                PorcentajeComision = ParseDecimal(txtPorcentajeComision.Text),
                SaldoSegunSistema = ParseDecimal(txtSaldoSistema.Text),
                ValorPendienteNumeros = ParseDecimal(txtValorPendienteNumeros.Text),

                Banco = (txtBanco.Text ?? string.Empty).Trim(),
                TipoCuenta = ddlTipoCuenta.SelectedValue,
                NumeroCuenta = (txtNumeroCuenta.Text ?? string.Empty).Trim(),
                Correo = (txtCorreo.Text ?? string.Empty).Trim(),
                Pago1Realizado = ParseDecimal(txtPago1.Text),
                FechaPago1 = fechaP1,
                Pago2Realizado = ParseDecimal(txtPago2.Text),
                FechaPago2 = fechaP2,
                Observaciones = (txtObservaciones.Text ?? string.Empty).Trim(),
                FechaAcreditacionFinal = fechaAcred
            };
        }

        protected void txtBuscarLoteBolsa_TextChanged(object sender, EventArgs e)
        {
            string idBuscado = (txtBuscarLoteBolsa.Text ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(idBuscado))
            {
                var bolsas = NotasNegociacionesService.ObtenerBolsaNegociaciones();
                var b = bolsas.Find(x => string.Equals(x.LiquidacionId, idBuscado, StringComparison.OrdinalIgnoreCase));
                if (b != null)
                {
                    if (ddlBolsaLote.Items.FindByValue(b.LiquidacionId) != null)
                        ddlBolsaLote.SelectedValue = b.LiquidacionId;
                    txtTasaDescuento.Text = (b.TasaAplicable * 100m).ToString("F2", CultureInfo.InvariantCulture);
                    if (string.IsNullOrWhiteSpace(txtFechaLiquidacion.Text))
                        txtFechaLiquidacion.Text = b.FechaNegociacion.ToString("yyyy-MM-dd");
                    lblMensajeLoteBolsa.Text = "✓ Liquidación Bolsa " + b.LiquidacionId + " vinculada (Tasa: " + (b.TasaAplicable * 100m).ToString("F2") + "%).";
                    lblMensajeLoteBolsa.Style["color"] = "#16a34a";
                }
                else
                {
                    lblMensajeLoteBolsa.Text = "⚠ Lote '" + idBuscado + "' no encontrado en Bolsa. Puede seleccionarlo de la lista o crearlo.";
                    lblMensajeLoteBolsa.Style["color"] = "#d97706";
                }
            }
            else
            {
                lblMensajeLoteBolsa.Text = "Digite el ID para autocompletar";
                lblMensajeLoteBolsa.Style["color"] = "#64748b";
            }
            upGeneral.Update();
            ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "SyncBolsaSearch", 
                "if(typeof recalcularNotas==='function') recalcularNotas(); if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
        }

        protected void ddlBolsaLote_SelectedIndexChanged(object sender, EventArgs e)
        {
            string lote = ddlBolsaLote.SelectedValue;
            if (!string.IsNullOrWhiteSpace(lote))
            {
                txtBuscarLoteBolsa.Text = lote;
                var bolsas = NotasNegociacionesService.ObtenerBolsaNegociaciones();
                var b = bolsas.Find(x => string.Equals(x.LiquidacionId, lote, StringComparison.OrdinalIgnoreCase));
                if (b != null)
                {
                    txtTasaDescuento.Text = (b.TasaAplicable * 100m).ToString("F2", CultureInfo.InvariantCulture);
                    if (string.IsNullOrWhiteSpace(txtFechaLiquidacion.Text))
                        txtFechaLiquidacion.Text = b.FechaNegociacion.ToString("yyyy-MM-dd");
                    lblMensajeLoteBolsa.Text = "✓ Lote " + b.LiquidacionId + " seleccionado de la lista.";
                    lblMensajeLoteBolsa.Style["color"] = "#16a34a";
                }
            }
            else
            {
                txtBuscarLoteBolsa.Text = string.Empty;
                lblMensajeLoteBolsa.Text = "Digite el ID para autocompletar";
                lblMensajeLoteBolsa.Style["color"] = "#64748b";
            }
            upGeneral.Update();
            ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "HideLoaderBolsaChange", 
                "if(typeof recalcularNotas==='function') recalcularNotas(); if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
        }

        protected void btnGuardarBorrador_Click(object sender, EventArgs e)
        {
            int tramiteId;
            if (!int.TryParse(hfTramiteId.Value, out tramiteId) || tramiteId <= 0)
            {
                MostrarMensaje("Seleccione un trámite válido.", false);
                return;
            }

            try
            {
                int u;
                int usuario = int.TryParse(Convert.ToString(Session["userId"]), out u) ? u : 0;
                var dto = ObtenerDtoDesdeFormulario(tramiteId);

                NotasNegociacionesService.GuardarResolucionYNegociacion(dto, usuario);
                if (dto.FechaAcreditacionFinal.HasValue)
                {
                    NotasNegociacionesService.GuardarCierre(tramiteId, dto.FechaAcreditacionFinal, usuario);
                }

                MostrarMensaje("Borrador guardado exitosamente.", true);

                CargarGrillaNotas();
                CargarDetalleTramite(tramiteId);
                upGeneral.Update();
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al guardar borrador: " + ex.Message, false);
                upGeneral.Update();
                ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "HideLoaderBorradorErr", "if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
            }
        }

        protected void btnGuardarYCerrar_Click(object sender, EventArgs e)
        {
            int tramiteId;
            if (!int.TryParse(hfTramiteId.Value, out tramiteId) || tramiteId <= 0)
            {
                MostrarMensaje("Seleccione un trámite válido.", false);
                return;
            }

            try
            {
                int u;
                int usuario = int.TryParse(Convert.ToString(Session["userId"]), out u) ? u : 0;
                var dto = ObtenerDtoDesdeFormulario(tramiteId);

                NotasNegociacionesService.GuardarResolucionYNegociacion(dto, usuario);
                if (dto.FechaAcreditacionFinal.HasValue)
                {
                    NotasNegociacionesService.GuardarCierre(tramiteId, dto.FechaAcreditacionFinal, usuario);
                }

                pnlDetalleEdicion.Visible = false;
                CargarGrillaNotas();
                MostrarMensaje("Trámite guardado y cerrado exitosamente.", true);
                upGeneral.Update();
                ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "ScrollTopAfterClose", "window.scrollTo({ top: 0, behavior: 'smooth' }); if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al guardar y cerrar: " + ex.Message, false);
                upGeneral.Update();
                ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "HideLoaderCloseErr", "if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
            }
        }

        protected void btnCancelar_Click(object sender, EventArgs e)
        {
            pnlDetalleEdicion.Visible = false;
            LimpiarMensaje();
            upGeneral.Update();
            ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "HideLoaderCancel", "if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
        }

        protected void btnGuardarBolsa_Click(object sender, EventArgs e)
        {
            try
            {
                int u;
                int usuario = int.TryParse(Convert.ToString(Session["userId"]), out u) ? u : 0;
                DateTime fechaNeg;
                if (!DateTime.TryParse(txtBolsaFecha.Text, out fechaNeg))
                {
                    MostrarMensaje("Ingrese una fecha de negociación válida.", false);
                    return;
                }

                string liqId = (txtBolsaLiquidacionId.Text ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(liqId))
                {
                    MostrarMensaje("Ingrese el identificador de liquidación para la bolsa.", false);
                    return;
                }

                decimal valNeg = ParseDecimal(txtBolsaValorNegociado.Text);
                if (valNeg <= 0)
                {
                    MostrarMensaje("Ingrese un valor negociado válido y mayor a cero.", false);
                    return;
                }

                decimal valAcr = ParseDecimal(txtBolsaValorAcreditado.Text);
                if (valAcr <= 0)
                {
                    MostrarMensaje("Ingrese un valor acreditado válido y mayor a cero.", false);
                    return;
                }

                var item = new NotasNegociacionesService.BolsaNegociacionDto
                {
                    FechaNegociacion = fechaNeg,
                    LiquidacionId = liqId,
                    ValorNegociado = valNeg,
                    ValorAcreditado = valAcr
                };

                NotasNegociacionesService.GuardarBolsaNegociacion(item, usuario);
                hfTabActiva.Value = "bolsa";
                pnlTabNotas.Style["display"] = "none";
                pnlTabBolsa.Style["display"] = "block";
                MostrarMensaje("Negociación de bolsa registrada exitosamente.", true);

                txtBolsaFecha.Text = string.Empty;
                txtBolsaLiquidacionId.Text = string.Empty;
                txtBolsaValorNegociado.Text = string.Empty;
                txtBolsaValorAcreditado.Text = string.Empty;
                txtBolsaTasaNegociada.Text = string.Empty;
                txtBolsaComision.Text = string.Empty;
                txtBolsaTasaAplicable.Text = string.Empty;

                CargarGrillaBolsa();
                CargarComboLotesBolsa();
                upGeneral.Update();
                ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "HideLoaderBolsaSave", "if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al registrar negociación en bolsa: " + ex.Message, false);
                upGeneral.Update();
                ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "HideLoaderBolsaSaveErr", "if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
            }
        }
    }
}
