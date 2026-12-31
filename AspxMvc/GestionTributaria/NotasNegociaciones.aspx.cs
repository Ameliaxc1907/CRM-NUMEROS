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
            // Protección estricta de Backend: Administrador y Gerencia General autorizados
            if (!AccesoAdministrador.PuedeGestionarNegociaciones)
            {
                Response.Redirect("~/Principal.aspx", true);
                return;
            }

            if (!IsPostBack)
            {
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
                string servFiltro = ddlFiltroServicio != null ? ddlFiltroServicio.SelectedValue : string.Empty;
                var dt = NotasNegociacionesService.ListarTramitesNotasCredito(txtFiltroTexto.Text, ddlFiltroEstado.SelectedValue, servFiltro);
                gvNotas.DataSource = dt;
                gvNotas.DataBind();

                var dtLiq = NotasNegociacionesService.ListarTramitesNotasCredito(txtFiltroTexto.Text, "EN_LIQUIDACIONES", servFiltro);
                if (gvHistoricoFinalizados != null)
                {
                    gvHistoricoFinalizados.DataSource = dtLiq;
                    gvHistoricoFinalizados.DataBind();
                }
                if (litCountFinalizados != null)
                {
                    litCountFinalizados.Text = dtLiq.Rows.Count.ToString();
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
                var lista = NotasNegociacionesService.ObtenerBolsaNegociaciones()
                    .FindAll(b => b != null && b.FechaNegociacion.Year >= 2026);
                gvBolsa.DataSource = lista;
                gvBolsa.DataBind();
                if (litCountBolsa != null)
                {
                    litCountBolsa.Text = lista.Count.ToString();
                }

                if (gvBolsa.FooterRow != null && lista != null && lista.Count > 0)
                {
                    decimal totalNeg = 0m;
                    decimal totalAcr = 0m;
                    decimal totalCom = 0m;

                    foreach (var item in lista)
                    {
                        if (item == null || string.IsNullOrWhiteSpace(item.LiquidacionId))
                            continue;

                        totalNeg += item.ValorNegociado;
                        totalAcr += item.ValorAcreditado;
                        totalCom += item.Comision;
                    }

                    gvBolsa.FooterRow.TableSection = TableRowSection.TableFooter;
                    gvBolsa.FooterRow.Cells[0].Text = "TOTAL";
                    gvBolsa.FooterRow.Cells[0].Font.Bold = true;
                    gvBolsa.FooterRow.Cells[1].Text = string.Empty;
                    gvBolsa.FooterRow.Cells[2].Text = totalNeg.ToString("N2");
                    gvBolsa.FooterRow.Cells[2].Font.Bold = true;
                    gvBolsa.FooterRow.Cells[3].Text = totalAcr.ToString("N2");
                    gvBolsa.FooterRow.Cells[3].Font.Bold = true;
                    gvBolsa.FooterRow.Cells[4].Text = string.Empty;
                    gvBolsa.FooterRow.Cells[5].Text = totalCom.ToString("N2");
                    gvBolsa.FooterRow.Cells[5].Font.Bold = true;
                    gvBolsa.FooterRow.Cells[6].Text = string.Empty;
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al consultar bolsa de negociación: " + ex.Message, false);
            }
        }

        protected void gvBolsa_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.Header)
            {
                e.Row.TableSection = TableRowSection.TableHeader;
            }
            else if (e.Row.RowType == DataControlRowType.Footer)
            {
                e.Row.TableSection = TableRowSection.TableFooter;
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
            if (ddlFiltroServicio != null) ddlFiltroServicio.SelectedIndex = 0;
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
                txtResolucionEmision.Text = string.Empty;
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
                    lblMensajeLoteBolsa.Text = "✓ Liquidación Bolsa " + dto.LiquidacionId + " asignada.";
                    lblMensajeLoteBolsa.Style["color"] = "#16a34a";
                }
                else
                {
                    lblMensajeLoteBolsa.Text = "Digite el ID para autocompletar";
                    lblMensajeLoteBolsa.Style["color"] = "#64748b";
                }

                txtTasaDescuento.Text = dto.TasaDescuento.ToString("F2", CultureInfo.InvariantCulture);
                txtValorDescuento.Text = dto.ValorDescuento.ToString("F2", CultureInfo.InvariantCulture);
                txtFechaLiquidacion.Text = dto.FechaAcreditacionFinal.HasValue ? dto.FechaAcreditacionFinal.Value.ToString("yyyy-MM-dd") : string.Empty;
                txtSubtotalALiquidar.Text = dto.SubtotalALiquidar.ToString("F2", CultureInfo.InvariantCulture);
                txtPorcentajeComision.Text = dto.PorcentajeComision.ToString("F2", CultureInfo.InvariantCulture);
                txtValorComision.Text = dto.ValorComision.ToString("F2", CultureInfo.InvariantCulture);
                txtSubtotal.Text = dto.Subtotal.ToString("F2", CultureInfo.InvariantCulture);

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

        private static decimal ParseTasaBolsa(string texto)
        {
            decimal tasa = ParseDecimal(texto);
            bool esPorcentaje = (texto ?? string.Empty).TrimEnd().EndsWith("%", StringComparison.Ordinal);
            return esPorcentaje || tasa > 1m ? tasa / 100m : tasa;
        }

        private NotasNegociacionesService.NotaNegociacionDto ObtenerDtoDesdeFormulario(int tramiteId)
        {
            string numRes = (txtResNumero.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(numRes) && Request.Form[txtResNumero.UniqueID] != null)
                numRes = Request.Form[txtResNumero.UniqueID].Trim();

            DateTime fRes;
            DateTime? fechaRes = DateTime.TryParse(txtResFecha.Text, out fRes) ? (DateTime?)fRes : null;
            if (!fechaRes.HasValue && Request.Form[txtResFecha.UniqueID] != null)
            {
                DateTime fReq;
                if (DateTime.TryParse(Request.Form[txtResFecha.UniqueID], out fReq))
                    fechaRes = fReq;
            }

            var dtoOrig = NotasNegociacionesService.ObtenerDetalle(tramiteId);
            if (dtoOrig != null)
            {
                if (string.IsNullOrWhiteSpace(numRes)) numRes = dtoOrig.NumeroResolucion;
                if (!fechaRes.HasValue) fechaRes = dtoOrig.FechaResolucion;
            }

            return new NotasNegociacionesService.NotaNegociacionDto
            {
                TramiteId = tramiteId,
                NumeroResolucion = numRes,
                FechaResolucion = fechaRes,
                FechaEmisionResolucion = ComunicacionResolucionSriService.LeerFechaEmision(txtResolucionEmision.Text),
                ValorResolucion = ParseDecimal(txtResCapital.Text),
                TotalConIntereses = ParseDecimal(txtResTotal.Text),
                DeudaCompensada = ParseDecimal(txtResCompensada.Text),
                FormaPago = ddlResFormaPago.SelectedValue,
                NumeroNotaCredito = (txtResNotaCredito.Text ?? string.Empty).Trim(),
                CodigoEndoso = (txtCodigoEndoso.Text ?? string.Empty).Trim(),

                LiquidacionId = (txtBuscarLoteBolsa.Text ?? string.Empty).Trim(),
                TasaDescuento = ParseDecimal(txtTasaDescuento.Text),
                // La fecha de Bolsa se conserva para los cálculos; la acreditación procede de Seguimiento.
                FechaLiquidacion = dtoOrig != null ? dtoOrig.FechaLiquidacion : null,
                PorcentajeComision = ParseDecimal(txtPorcentajeComision.Text),

                // Preservamos los valores existentes de liquidación y pagos
                SaldoSegunSistema = dtoOrig != null ? dtoOrig.SaldoSegunSistema : 0m,
                ValorPendienteNumeros = dtoOrig != null ? dtoOrig.ValorPendienteNumeros : 0m,
                Banco = dtoOrig != null ? dtoOrig.Banco : string.Empty,
                TipoCuenta = dtoOrig != null ? dtoOrig.TipoCuenta : string.Empty,
                NumeroCuenta = dtoOrig != null ? dtoOrig.NumeroCuenta : string.Empty,
                Correo = dtoOrig != null ? dtoOrig.Correo : string.Empty,
                Pago1Realizado = dtoOrig != null ? dtoOrig.Pago1Realizado : 0m,
                FechaPago1 = dtoOrig != null ? dtoOrig.FechaPago1 : null,
                Pago2Realizado = dtoOrig != null ? dtoOrig.Pago2Realizado : 0m,
                FechaPago2 = dtoOrig != null ? dtoOrig.FechaPago2 : null,
                Observaciones = dtoOrig != null ? dtoOrig.Observaciones : string.Empty,
                FechaAcreditacionFinal = dtoOrig != null ? dtoOrig.FechaAcreditacionFinal : null,
                EstadoCrm = dtoOrig != null ? dtoOrig.EstadoCrm : null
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
                    txtTasaDescuento.Text = (b.TasaAplicable * 100m).ToString("F2", CultureInfo.InvariantCulture);
                    lblMensajeLoteBolsa.Text = "✓ Liquidación Bolsa " + b.LiquidacionId + " vinculada (Tasa: " + (b.TasaAplicable * 100m).ToString("F2") + "%).";
                    lblMensajeLoteBolsa.Style["color"] = "#16a34a";
                }
                else
                {
                    lblMensajeLoteBolsa.Text = "✓ ID '" + idBuscado + "' asignado. Al guardar quedará listo para vincular en Bolsa.";
                    lblMensajeLoteBolsa.Style["color"] = "#2563eb";
                }
            }
            else
            {
                lblMensajeLoteBolsa.Text = "Digite el ID para asociar o autocompletar";
                lblMensajeLoteBolsa.Style["color"] = "#64748b";
            }
            upGeneral.Update();
            ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "SyncBolsaSearch", 
                "if(typeof recalcularNotas==='function') recalcularNotas(); if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
        }

        protected void btnGuardarBorrador_Click(object sender, EventArgs e)
        {
            int tramiteId;
            if (!int.TryParse(hfTramiteId.Value, out tramiteId) || tramiteId <= 0)
            {
                MostrarMensaje("Seleccione un trámite válido.", false);
                if (lblDetalleMensaje != null)
                {
                    lblDetalleMensaje.Text = "Seleccione un trámite válido.";
                    lblDetalleMensaje.Style["color"] = "#dc2626";
                }
                return;
            }

            try
            {
                int u;
                int usuario = int.TryParse(Convert.ToString(Session["userId"]), out u) && u > 0 ? u : 54;
                var dto = ObtenerDtoDesdeFormulario(tramiteId);

                NotasNegociacionesService.GuardarResolucionYNegociacion(dto, usuario);

                MostrarMensaje("Borrador guardado exitosamente.", true);
                if (lblDetalleMensaje != null)
                {
                    lblDetalleMensaje.Text = "✓ Borrador guardado exitosamente.";
                    lblDetalleMensaje.Style["color"] = "#16a34a";
                }

                CargarGrillaNotas();
                CargarDetalleTramite(tramiteId);
                upGeneral.Update();
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al guardar borrador: " + ex.Message, false);
                if (lblDetalleMensaje != null)
                {
                    lblDetalleMensaje.Text = "⚠ Error al guardar: " + ex.Message;
                    lblDetalleMensaje.Style["color"] = "#dc2626";
                }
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
                if (lblDetalleMensaje != null)
                {
                    lblDetalleMensaje.Text = "Seleccione un trámite válido.";
                    lblDetalleMensaje.Style["color"] = "#dc2626";
                }
                return;
            }

            try
            {
                int u;
                int usuario = int.TryParse(Convert.ToString(Session["userId"]), out u) && u > 0 ? u : 54;
                var dto = ObtenerDtoDesdeFormulario(tramiteId);

                NotasNegociacionesService.GuardarResolucionYNegociacion(dto, usuario);

                pnlDetalleEdicion.Visible = false;
                hfTramiteId.Value = string.Empty;
                CargarGrillaNotas();
                MostrarMensaje("Trámite y negociación guardados exitosamente. Ahora disponible en Liquidaciones.", true);
                upGeneral.Update();
                ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "ScrollTopAfterClose", "window.scrollTo({ top: 0, behavior: 'smooth' }); if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al guardar y cerrar: " + ex.Message, false);
                if (lblDetalleMensaje != null)
                {
                    lblDetalleMensaje.Text = "⚠ Error: " + ex.Message;
                    lblDetalleMensaje.Style["color"] = "#dc2626";
                }
                upGeneral.Update();
                ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "HideLoaderCloseErr", "if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
            }
        }

        protected void btnCancelar_Click(object sender, EventArgs e)
        {
            pnlDetalleEdicion.Visible = false;
            hfTramiteId.Value = string.Empty;
            LimpiarMensaje();
            if (lblDetalleMensaje != null) lblDetalleMensaje.Text = string.Empty;
            upGeneral.Update();
            ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "ScrollTopAfterCancel", "window.scrollTo({ top: 0, behavior: 'smooth' }); if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
        }

                private void LimpiarCamposAutocompletadosBolsa()
        {
            txtBolsaFecha.Text = string.Empty;
            txtBolsaValorNegociado.Text = string.Empty;
            txtBolsaTasaNegociada.Text = string.Empty;
            txtBolsaComision.Text = string.Empty;
            txtBolsaTasaAplicable.Text = string.Empty;
        }

        protected void txtBolsaLiquidacionId_TextChanged(object sender, EventArgs e)
        {
            hfTabActiva.Value = "bolsa";
            pnlTabNotas.Style["display"] = "none";
            pnlTabBolsa.Style["display"] = "block";

            string liqId = (txtBolsaLiquidacionId.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(liqId))
            {
                LimpiarCamposAutocompletadosBolsa();
                lblMensajeBolsaId.Text = "Digite el ID para autocompletar";
                lblMensajeBolsaId.ForeColor = System.Drawing.Color.Gray;
                upGeneral.Update();
                ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "SincTabLiqBolsa", "if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
                return;
            }

            var match = NotasNegociacionesService.BuscarCoincidenciaBolsa(liqId);
            if (match.EsDuplicado)
            {
                LimpiarCamposAutocompletadosBolsa();
                lblMensajeBolsaId.Text = match.Mensaje;
                lblMensajeBolsaId.ForeColor = System.Drawing.Color.Red;
                upGeneral.Update();
                ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "SincTabLiqBolsa", "if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas();", true);
                return;
            }

            if (match.Encontrado)
            {
                if (match.FechaNegociacion.HasValue)
                    txtBolsaFecha.Text = match.FechaNegociacion.Value.ToString("yyyy-MM-dd");

                if (match.ValorNegociado > 0)
                    txtBolsaValorNegociado.Text = match.ValorNegociado.ToString("N2", CultureInfo.InvariantCulture);

                // REGLA: El valor acreditado siempre lo ingresa manualmente el usuario; no sobrescribirlo con datos de la búsqueda.
                decimal valAcreditadoActual = ParseDecimal(txtBolsaValorAcreditado.Text);
                if (valAcreditadoActual <= 0 && match.Origen == "BOLSA" && match.ValorAcreditado > 0)
                {
                    txtBolsaValorAcreditado.Text = match.ValorAcreditado.ToString("N2", CultureInfo.InvariantCulture);
                    valAcreditadoActual = match.ValorAcreditado;
                }

                if (valAcreditadoActual > 0 && match.ValorNegociado > 0)
                {
                    decimal tasaNeg = Math.Round(valAcreditadoActual / match.ValorNegociado, 6, MidpointRounding.AwayFromZero);
                    decimal comision = Math.Round(match.ValorNegociado - valAcreditadoActual, 2, MidpointRounding.AwayFromZero);
                    decimal tasaApli = Math.Round(1m - tasaNeg, 6, MidpointRounding.AwayFromZero);

                    txtBolsaTasaNegociada.Text = (tasaNeg * 100m).ToString("F4", CultureInfo.InvariantCulture) + "%";
                    txtBolsaComision.Text = comision.ToString("N2", CultureInfo.InvariantCulture);
                    txtBolsaTasaAplicable.Text = (tasaApli * 100m).ToString("F2", CultureInfo.InvariantCulture) + "%";
                }
                else
                {
                    if (match.TasaNegociada > 0)
                        txtBolsaTasaNegociada.Text = (match.TasaNegociada * 100m).ToString("F4", CultureInfo.InvariantCulture) + "%";
                    else
                        txtBolsaTasaNegociada.Text = string.Empty;

                    if (match.Comision > 0)
                        txtBolsaComision.Text = match.Comision.ToString("N2", CultureInfo.InvariantCulture);
                    else
                        txtBolsaComision.Text = string.Empty;

                    if (match.TasaAplicable > 0)
                        txtBolsaTasaAplicable.Text = (match.TasaAplicable * 100m).ToString("F2", CultureInfo.InvariantCulture) + "%";
                    else
                        txtBolsaTasaAplicable.Text = string.Empty;
                }

                lblMensajeBolsaId.Text = match.Mensaje;
                lblMensajeBolsaId.ForeColor = System.Drawing.Color.FromArgb(22, 101, 52);
            }
            else
            {
                LimpiarCamposAutocompletadosBolsa();
                lblMensajeBolsaId.Text = "⚠ " + match.Mensaje;
                lblMensajeBolsaId.ForeColor = System.Drawing.Color.FromArgb(180, 83, 9);
            }

            upGeneral.Update();
            ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "SincTabLiqBolsa", "if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas(); if(typeof recalcularBolsa==='function') recalcularBolsa();", true);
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

                decimal tasaNegManual = ParseTasaBolsa(txtBolsaTasaNegociada.Text);
                decimal comisionManual = ParseDecimal(txtBolsaComision.Text);
                decimal tasaApliManual = ParseTasaBolsa(txtBolsaTasaAplicable.Text);

                var item = new NotasNegociacionesService.BolsaNegociacionDto
                {
                    FechaNegociacion = fechaNeg,
                    LiquidacionId = liqId,
                    ValorNegociado = valNeg,
                    ValorAcreditado = valAcr,
                    TasaNegociada = tasaNegManual,
                    Comision = comisionManual,
                    TasaAplicable = tasaApliManual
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
                lblMensajeBolsaId.Text = "Digite el ID para autocompletar";
                lblMensajeBolsaId.ForeColor = System.Drawing.Color.Gray;

                CargarGrillaBolsa();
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

        protected void gvBolsa_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "AbrirReembolso")
            {
                if (!AccesoAdministrador.PuedeGestionarNegociaciones) { MostrarMensaje("Acceso exclusivo para Administración o Gerencia General.", false); return; }
                int idBolsaReemb;
                if (!int.TryParse(Convert.ToString(e.CommandArgument), out idBolsaReemb) || idBolsaReemb <= 0) return;
                var bolsa = NotasNegociacionesService.ObtenerBolsaNegociaciones().Find(b => b.Id == idBolsaReemb);
                if (bolsa == null) { MostrarMensaje("Negociación no encontrada.", false); return; }
                hfReembBolsaId.Value = bolsa.Id.ToString();
                txtReembLiqId.Text = bolsa.LiquidacionId;
                txtReembFecha.Text = DateTime.Today.ToString("yyyy-MM-dd");
                txtReembBase.Text = string.Empty;
                txtReembIva.Text = "0.00";
                txtReembTarifa.Text = "0";
                txtReembRuc.Text = string.Empty;
                txtReembSerie.Text = string.Empty;
                txtReembNumFac.Text = string.Empty;
                pnlModalReembolso.Visible = true;
                pnlModalPagoNeg.Visible = false;
                MantenerTabBolsa();
                return;
            }
            if (e.CommandName == "AbrirPagoNeg")
            {
                if (!AccesoAdministrador.PuedeGestionarNegociaciones) { MostrarMensaje("Acceso exclusivo para Administración o Gerencia General.", false); return; }
                int idBolsaPago;
                if (!int.TryParse(Convert.ToString(e.CommandArgument), out idBolsaPago) || idBolsaPago <= 0) return;
                var bolsa = NotasNegociacionesService.ObtenerBolsaNegociaciones().Find(b => b.Id == idBolsaPago);
                if (bolsa == null) { MostrarMensaje("Negociación no encontrada.", false); return; }
                hfPagoNegBolsaId.Value = bolsa.Id.ToString();
                txtPagoNegLiqId.Text = bolsa.LiquidacionId;
                txtPagoNegFecha.Text = DateTime.Today.ToString("yyyy-MM-dd");
                txtPagoNegMonto.Text = string.Empty;
                txtPagoNegCompraSec.Text = string.Empty;
                txtPagoNegObs.Text = string.Empty;
                ddlPagoNegNcSri.Items.Clear();
                ddlPagoNegNcSri.Items.Add(new ListItem("-- Sin NC individual (control por lote histórico) --", "0"));
                try
                {
                    foreach (var nc in NotasNegociacionesService.ListarNotasCreditoSriDisponibles(bolsa.Id))
                    {
                        ddlPagoNegNcSri.Items.Add(new ListItem(
                            string.Format("#{0} | {1} | {2} | Saldo: USD {3:N2} ({4})", nc.Id, nc.RucEmisor, nc.NumeroComprobante, nc.SaldoDisponible, nc.Estado),
                            nc.Id.ToString()));
                    }
                }
                catch { }
                txtNcFecha.Text = DateTime.Today.ToString("yyyy-MM-dd");
                txtNcRucEmisor.Text = string.Empty;
                txtNcRucBenef.Text = string.Empty;
                txtNcNumero.Text = string.Empty;
                txtNcClaveAcceso.Text = string.Empty;
                txtNcValor.Text = string.Empty;
                CargarAbonosBolsaModal(bolsa.Id);
                pnlModalPagoNeg.Visible = true;
                pnlModalReembolso.Visible = false;
                MantenerTabBolsa();
                return;
            }
            if (e.CommandName != "ConfirmarBolsa") return;
            try
            {
                if (!AccesoAdministrador.PuedeGestionarNegociaciones)
                    throw new UnauthorizedAccessException("Acceso exclusivo para Administración o Gerencia General.");

                int idBolsa;
                if (!int.TryParse(Convert.ToString(e.CommandArgument), out idBolsa) || idBolsa <= 0)
                    throw new InvalidOperationException("Identificador de negociación de Bolsa no válido.");

                int u;
                int usuario = int.TryParse(Convert.ToString(Session["userId"]), out u) ? u : 0;
                if (usuario <= 0)
                    throw new UnauthorizedAccessException("Usuario no autenticado.");

                var res = NotasNegociacionesService.ConfirmarBolsaNegociacion(idBolsa, usuario);

                hfTabActiva.Value = "bolsa";
                pnlTabNotas.Style["display"] = "none";
                pnlTabBolsa.Style["display"] = "block";
                CargarGrillaBolsa();
                MostrarMensaje(
                    res != null && res.Exito
                        ? string.Format("Acreditación confirmada. Asiento contable LIQ_TRANSF_BOLSA #{0} generado correctamente.", res.NumAsiento)
                        : (res != null ? res.Mensaje : "Negociación confirmada."),
                    true);
                upGeneral.Update();
                ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "ShowHistBolsaAfterConf",
                    "if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas(); _confirmandoBolsaEnCurso=false; var h=document.getElementById('pnlHistoricoBolsa'); if(h) h.style.display='block';", true);
            }
            catch (Exception ex)
            {
                hfTabActiva.Value = "bolsa";
                pnlTabNotas.Style["display"] = "none";
                pnlTabBolsa.Style["display"] = "block";
                MostrarMensaje("Error al confirmar acreditación de Bolsa: " + ex.Message, false);
                upGeneral.Update();
                ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "ShowHistBolsaAfterConfErr",
                    "if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas(); _confirmandoBolsaEnCurso=false; var h=document.getElementById('pnlHistoricoBolsa'); if(h) h.style.display='block';", true);
            }
        }

        private void MantenerTabBolsa()
        {
            hfTabActiva.Value = "bolsa";
            pnlTabNotas.Style["display"] = "none";
            pnlTabBolsa.Style["display"] = "block";
            upGeneral.Update();
            ScriptManager.RegisterStartupScript(upGeneral, upGeneral.GetType(), "KeepBolsaHist",
                "if(typeof sincronizarVistaPestanas==='function') sincronizarVistaPestanas(); var h=document.getElementById('pnlHistoricoBolsa'); if(h) h.style.display='block';", true);
        }

        protected void btnCancelarModalesBolsa_Click(object sender, EventArgs e)
        {
            pnlModalReembolso.Visible = false;
            pnlModalPagoNeg.Visible = false;
            MantenerTabBolsa();
        }

        protected void btnEmitirReembolso_Click(object sender, EventArgs e)
        {
            try
            {
                if (!AccesoAdministrador.PuedeGestionarNegociaciones)
                    throw new UnauthorizedAccessException("Acceso exclusivo para Administración o Gerencia General.");

                int u;
                int usuario = int.TryParse(Convert.ToString(Session["userId"]), out u) ? u : 0;
                int idBolsa;
                if (!int.TryParse(hfReembBolsaId.Value, out idBolsa) || idBolsa <= 0)
                    throw new InvalidOperationException("Negociación de Bolsa no válida.");
                DateTime fecha;
                if (!DateTime.TryParse(txtReembFecha.Text, out fecha))
                    throw new InvalidOperationException("Fecha de emisión inválida.");
                string ruc = (txtReembRuc.Text ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(ruc))
                    throw new InvalidOperationException("Ingrese el RUC o cédula del cliente.");
                string serie = (txtReembSerie.Text ?? string.Empty).Trim();
                string numFac = (txtReembNumFac.Text ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(serie) || string.IsNullOrWhiteSpace(numFac))
                    throw new InvalidOperationException("Ingrese la serie y el número de factura.");
                decimal baseVal = ParseDecimal(txtReembBase.Text);
                decimal ivaVal = ParseDecimal(txtReembIva.Text);
                int tarifa;
                int.TryParse((txtReembTarifa.Text ?? "0").Trim(), out tarifa);

                int idCli = 0;
                string razon = "";
                string cs = System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                using (var cn = new System.Data.SqlClient.SqlConnection(cs))
                using (var cmd = new System.Data.SqlClient.SqlCommand("SELECT TOP 1 codCliente, ISNULL(nombreRazonSocial,'') FROM dbo.CLIENTES WHERE numeroIdentificacion = @ruc;", cn))
                {
                    cmd.Parameters.AddWithValue("@ruc", ruc);
                    cn.Open();
                    using (var dr = cmd.ExecuteReader())
                    {
                        if (!dr.Read()) throw new InvalidOperationException("No existe un cliente registrado con la identificación " + ruc + ".");
                        idCli = Convert.ToInt32(dr[0]);
                        razon = Convert.ToString(dr[1]).Trim();
                    }
                }

                int idIngreso;
                var res = NotasNegociacionesService.EmitirFacturaReembolsoBolsa(
                    idBolsa, idCli, 0, serie, numFac, fecha, ruc, razon,
                    "Reembolso negociación Bolsa lote " + txtReembLiqId.Text.Trim(),
                    baseVal, ivaVal, tarifa, usuario, out idIngreso);

                pnlModalReembolso.Visible = false;
                CargarGrillaBolsa();
                MostrarMensaje(string.Format("Factura de reembolso #{0} emitida y contabilizada (LIQ_FACTURA_REEMBOLSO #{1}).", idIngreso, res.NumAsiento), true);
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al emitir factura de reembolso: " + ex.Message, false);
            }
            MantenerTabBolsa();
        }

        protected void btnGuardarPagoNeg_Click(object sender, EventArgs e)
        {
            try
            {
                if (!AccesoAdministrador.PuedeGestionarNegociaciones)
                    throw new UnauthorizedAccessException("Acceso exclusivo para Administración o Gerencia General.");

                int u;
                int usuario = int.TryParse(Convert.ToString(Session["userId"]), out u) ? u : 0;
                int idBolsa;
                if (!int.TryParse(hfPagoNegBolsaId.Value, out idBolsa) || idBolsa <= 0)
                    throw new InvalidOperationException("Negociación de Bolsa no válida.");
                int idCompra;
                if (!int.TryParse((txtPagoNegCompraSec.Text ?? "").Trim(), out idCompra) || idCompra <= 0)
                    throw new InvalidOperationException("Ingrese un ID válido de factura de compra (GTCOMPRAS.sec).");
                DateTime fecha;
                if (!DateTime.TryParse(txtPagoNegFecha.Text, out fecha))
                    throw new InvalidOperationException("Fecha de pago inválida.");
                decimal monto = ParseDecimal(txtPagoNegMonto.Text);
                if (monto <= 0m)
                    throw new InvalidOperationException("El monto aplicado debe ser mayor a cero.");

                int ncSriId;
                int.TryParse(ddlPagoNegNcSri.SelectedValue, out ncSriId);
                var res = NotasNegociacionesService.RegistrarPagoFacturaNegociacionConNc(
                    idBolsa, idCompra, fecha, monto, txtPagoNegObs.Text, usuario,
                    ncSriId > 0 ? (int?)ncSriId : null);

                pnlModalPagoNeg.Visible = false;
                CargarGrillaBolsa();
                MostrarMensaje(
                    res != null && res.Exito
                        ? string.Format("Pago de factura de negociación con NC registrado (LIQ_PAGO_FACT_NEGOCIACION #{0}).", res.NumAsiento)
                        : (res != null ? res.Mensaje : "Operación completada."),
                    res != null && res.Exito);
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al registrar pago con NC: " + ex.Message, false);
            }
            MantenerTabBolsa();
        }

        private void CargarAbonosBolsaModal(int idBolsa)
        {
            try
            {
                gvAbonosBolsa.DataSource = NotasNegociacionesService.ListarAbonosBolsa(idBolsa);
                gvAbonosBolsa.DataBind();
            }
            catch { }
        }

        protected void btnRegistrarNcSri_Click(object sender, EventArgs e)
        {
            try
            {
                if (!AccesoAdministrador.PuedeGestionarNegociaciones)
                    throw new UnauthorizedAccessException("Acceso exclusivo para Administración o Gerencia General.");

                int u;
                int usuario = int.TryParse(Convert.ToString(Session["userId"]), out u) ? u : 0;
                int idBolsa;
                if (!int.TryParse(hfPagoNegBolsaId.Value, out idBolsa) || idBolsa <= 0)
                    throw new InvalidOperationException("Negociación de Bolsa no válida.");
                DateTime fecha;
                if (!DateTime.TryParse(txtNcFecha.Text, out fecha))
                    throw new InvalidOperationException("Fecha de emisión inválida.");
                decimal valor = ParseDecimal(txtNcValor.Text);
                if (valor <= 0m)
                    throw new InvalidOperationException("El valor original de la NC SRI debe ser mayor a cero.");

                int idNc = NotasNegociacionesService.RegistrarNotaCreditoSri(
                    idBolsa, txtNcRucEmisor.Text, txtNcRucBenef.Text, txtNcNumero.Text,
                    null, txtNcClaveAcceso.Text, fecha, valor, null, usuario);

                ddlPagoNegNcSri.Items.Clear();
                ddlPagoNegNcSri.Items.Add(new ListItem("-- Sin NC individual (control por lote histórico) --", "0"));
                foreach (var nc in NotasNegociacionesService.ListarNotasCreditoSriDisponibles(idBolsa))
                {
                    ddlPagoNegNcSri.Items.Add(new ListItem(
                        string.Format("#{0} | {1} | {2} | Saldo: USD {3:N2} ({4})", nc.Id, nc.RucEmisor, nc.NumeroComprobante, nc.SaldoDisponible, nc.Estado),
                        nc.Id.ToString()));
                }
                if (ddlPagoNegNcSri.Items.FindByValue(idNc.ToString()) != null)
                    ddlPagoNegNcSri.SelectedValue = idNc.ToString();

                MostrarMensaje("Nota de Crédito SRI #" + idNc + " registrada correctamente.", true);
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al registrar NC SRI: " + ex.Message, false);
            }
            MantenerTabBolsa();
        }

        protected void gvAbonosBolsa_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "AnularAbonoBolsa") return;
            try
            {
                if (!AccesoAdministrador.PuedeGestionarNegociaciones)
                    throw new UnauthorizedAccessException("Acceso exclusivo para Administración o Gerencia General.");

                int u;
                int usuario = int.TryParse(Convert.ToString(Session["userId"]), out u) ? u : 0;
                int secAbono;
                if (!int.TryParse(Convert.ToString(e.CommandArgument), out secAbono) || secAbono <= 0)
                    throw new InvalidOperationException("Abono no válido.");

                int idReverso = NotasNegociacionesService.AnularAbonoPagoFacturaNegociacionConNc(
                    secAbono, "Anulación desde NotasNegociaciones", usuario);

                int idBolsa;
                if (int.TryParse(hfPagoNegBolsaId.Value, out idBolsa) && idBolsa > 0)
                {
                    CargarAbonosBolsaModal(idBolsa);
                    ddlPagoNegNcSri.Items.Clear();
                    ddlPagoNegNcSri.Items.Add(new ListItem("-- Sin NC individual (control por lote histórico) --", "0"));
                    foreach (var nc in NotasNegociacionesService.ListarNotasCreditoSriDisponibles(idBolsa))
                    {
                        ddlPagoNegNcSri.Items.Add(new ListItem(
                            string.Format("#{0} | {1} | {2} | Saldo: USD {3:N2} ({4})", nc.Id, nc.RucEmisor, nc.NumeroComprobante, nc.SaldoDisponible, nc.Estado),
                            nc.Id.ToString()));
                    }
                }
                CargarGrillaBolsa();
                MostrarMensaje(
                    idReverso > 0
                        ? string.Format("Abono BOLSA #{0} anulado y consumo NC SRI revertido (#{1}).", secAbono, idReverso)
                        : string.Format("Abono BOLSA #{0} anulado correctamente.", secAbono),
                    true);
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al anular abono BOLSA: " + ex.Message, false);
            }
            MantenerTabBolsa();
        }
    }
}
