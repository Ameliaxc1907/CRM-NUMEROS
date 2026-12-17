using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public partial class Liquidaciones : Page
    {
        protected Panel pnlFlujoIvaPost, pnlDocumentoLiquidacion, pnlAvisoCambiosSinGuardar, pnlDocBanco,
            pnlServicioPrincipalResumen, pnlBloqueoEdicionDeudas, pnlModalDeuda, pnlErrorModalDeuda,
            pnlModoOrigenDeuda, pnlModalCartera, pnlModalManual, pnlModalRetiroDeuda,
            pnlResumenSeleccionado, pnlTabEmision, pnlTabControlPlaceholder,
            pnlModalSeguimientoControl, pnlSegFlujoIva, pnlSegDetalleNovedad,
            pnlSeccionDeudasWrapper, pnlModoEdicionInfoGeneral, pnlSinDocsCartera, pnlModalMontoInput, pnlModalConsultaCartera;
        protected HtmlTableRow trDocCompensacionSri, trDocNetoSri, trDocSubtotalLegacy, trDocSinServicios;
        protected Repeater rptDocumentoServicios;
        protected DropDownList ddlModoOrigenDeuda, ddlDocumentoCarteraModal, ddlSelectorRapido, ddlCtrlEstado;
        protected TextBox txtCtrlBuscar;
        protected GridView gvControlOperativo;
        protected HiddenField hfModalIdDocOriginal, hfModalSaldoSnapshot, hfIndiceRetiroDeuda, hfTabActiva, hfAjustesAbierto, hfSegTramiteId, hfModoEdicionLiquidacion;
        protected LinkButton btnAbrirModalAgregarDeuda, btnCerrarSegX,
            btnKpiTotal, btnKpiPendientes, btnKpiRealizadas, btnKpiConNovedad,
            btnChipEnCobranzas, btnChipPorPreparar, btnChipListasRemitir, btnChipEnviadasComercial, btnChipDevueltas,
            btnChipEnPost, btnChipFinalizados, btnChipTodos;
        protected Label lblEstadoFlujoIva, lblMotivoFlujoIva,
            lblUltimaActualizacion, lblKpiTotal, lblKpiPendientes, lblKpiRealizadas, lblKpiConNovedad, lblKpiNovedadNota,
            lblResumenFiltroBandeja,
            lblSelCliente, lblSelCodigoCliente, lblSelNumeroLiq, lblSelEstadoBadge, lblBadgeAjustesPendientes,
            lblTabControlBadge, lblCtrlUltimaActualizacion, lblCtrlTotalPorTransferir, lblCtrlTotalPorTransferirSub,
            lblCtrlCantListasTransferir, lblCtrlMontoEnPreparacion, lblCtrlTotalServicios, lblCtrlTotalServiciosSub,
            lblCtrlServicioPrincipal, lblCtrlOtrasDeudas, lblCtrlMontoSriPrincipal, lblCtrlMontoSriSub,
            lblCtrlSriValidadasPend, lblCtrlSriSinValidarSol, lblCtrlConteoFiltrado,
            lblSegCliente, lblSegNumeroLiq, lblSegEstadoGeneral, lblSegEstadoOperativo,
            lblSegEstadoLiqIva, lblSegEstadoComp, lblSegEstadoConta, lblSegDetalleNovedad, lblSegNotaArea,
            lblDocEstado, lblDocClienteNombre, lblDocClienteRuc, lblDocResolucion,
            lblDocNumeroLiquidacion, lblDocCodigoCliente, lblDocTramiteSri,
            lblDocValorFavorSri, lblDocInteresAFavor, lblDocValorNotaCredito,
            lblDocCompensacionEtiqueta, lblDocCompensacionSri, lblDocNetoSri,
            lblDocDescuentoBolsaEtiqueta, lblDocDescuentoBolsa, lblDocSubtotalReembolso, lblDocSubtotalLegacy,
            lblDocSubtotalServicioPrincipal, lblDocSubtotalOtrasDeudas, lblDocTotalServicios,
            lblDocLiquidoSubtitulo, lblDocLiquidoATransferir, lblDocDatosBancarios, lblDocTextoAceptacion,
            lblDocSolicitadoInfo,
            lblPrincipalNombre, lblPrincipalCodigo, lblPrincipalPeriodo, lblPrincipalDetallePagos, lblPrincipalValor,
            lblMensajeBloqueoDeudas, lblErrorModalDeuda,
            lblModalCarteraServicio, lblModalCarteraDocumento, lblModalCarteraPeriodo, lblModalCarteraFecha,
            lblModalCarteraOriginal, lblModalCarteraPagado, lblModalCarteraSaldoMax,
            lblHintMontoModal, lblRetiroServicio, lblRetiroDocumento, lblRetiroPeriodo, lblRetiroMonto,
            lblEditCliente, lblEditIdentificacion, lblEditNumeroLiq, lblEditServicioPrincipal, lblEditResolucion, lblEditPeriodo, lblEditEstado,
            lblConDocId, lblConNumero, lblConServicio, lblConFecha, lblConOriginal, lblConPagado, lblConSaldo, lblConIncorporado;
        protected Button btnRemitirAComercial, btnEditarLiquidacion, btnCancelarEdicionLiquidacion,
            btnCancelarModalDeuda, btnCerrarRetiroX, btnCancelarRetiroDeuda, btnConfirmarRetiroDeuda,
            btnCerrarConsultaCarteraX, btnCerrarConsultaCartera, btnActualizarVista,
            btnCtrlActualizar, btnCtrlFiltrar, btnCtrlLimpiar, btnSegCerrar, btnSegAbrirLiquidacion;
        protected HyperLink hlVerPdfLiquidacion, hlVerPdfDocumento, hlDescargarPdfDocumento;
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx", true);
                return;
            }

            if (!AccesoAdministrador.Actual && !CobranzaAuthorization.PuedeGestionar(Session))
            {
                Response.Redirect("~/Principal.aspx", true);
                return;
            }

            txtBanco.Attributes["list"] = "dlBancosEcuador";

            if (!IsPostBack)
            {
                CargarGrillas();

                int idTramite;
                if (int.TryParse(Request.QueryString["idTramite"], out idTramite) && idTramite > 0)
                {
                    CargarDetalleLiquidacion(idTramite);
                }
            }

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

        private void CargarGrillas()
        {
            try
            {
                string filtro = (txtFiltroTexto.Text ?? string.Empty).Trim();
                string servicio = ddlFiltroServicio.SelectedValue ?? string.Empty;
                string estado = ddlFiltroEstado.SelectedValue ?? "EN_COBRANZAS";

                DataTable dtTodos = NotasNegociacionesService.ListarTramitesLiquidaciones(filtro, "TODOS", servicio);
                var kpi = NotasNegociacionesService.ObtenerIndicadoresBandeja(dtTodos);

                if (lblKpiTotal != null) lblKpiTotal.Text = kpi.Total.ToString(CultureInfo.InvariantCulture);
                if (lblKpiPendientes != null) lblKpiPendientes.Text = kpi.Pendientes.ToString(CultureInfo.InvariantCulture);
                if (lblKpiRealizadas != null) lblKpiRealizadas.Text = kpi.Realizadas.ToString(CultureInfo.InvariantCulture);
                if (lblKpiConNovedad != null) lblKpiConNovedad.Text = kpi.ConNovedad.ToString(CultureInfo.InvariantCulture);
                if (lblKpiNovedadNota != null)
                {
                    lblKpiNovedadNota.Text = kpi.EsquemaFlujoIvaDisponible
                        ? "Devoluciones u observaciones reales (atrasos sin SLA definido)"
                        : "Requiere esquema flujo IVA para novedades (atrasos sin SLA)";
                }
                if (lblUltimaActualizacion != null)
                    lblUltimaActualizacion.Text = "Actualizado: " + kpi.FechaConsulta.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

                DataTable dtEnCobranzas = dtTodos.Clone();
                DataTable dtPendientes = dtTodos.Clone();
                DataTable dtFinalizados = dtTodos.Clone();
                DataTable dtSituacion = dtTodos.Clone();
                int cntPorPreparar = 0, cntListasRemitir = 0, cntEnviadasComercial = 0, cntDevueltas = 0, cntEnPost = 0;

                foreach (DataRow r in dtTodos.Rows)
                {
                    string sit = dtTodos.Columns.Contains("SituacionBandeja") ? Convert.ToString(r["SituacionBandeja"]) : string.Empty;
                    bool esFinalizado = string.Equals(Convert.ToString(r["EstadoCalculado"]), "F", StringComparison.OrdinalIgnoreCase);

                    if (sit == "PENDIENTE_PREPARAR") cntPorPreparar++;
                    else if (sit == "LISTA_REMITIR") cntListasRemitir++;
                    else if (sit == "ENVIADA_COMERCIAL") cntEnviadasComercial++;
                    else if (sit == "DEVUELTA_COBRANZAS") cntDevueltas++;
                    else if (sit == "EN_PROCESO_POST") cntEnPost++;

                    if (esFinalizado)
                    {
                        dtFinalizados.ImportRow(r);
                    }
                    else
                    {
                        dtPendientes.ImportRow(r);
                        if (sit != "ENVIADA_COMERCIAL" && sit != "EN_PROCESO_POST")
                            dtEnCobranzas.ImportRow(r);
                    }

                    if (string.Equals(sit, estado, StringComparison.OrdinalIgnoreCase))
                        dtSituacion.ImportRow(r);
                }

                if (btnChipEnCobranzas != null) btnChipEnCobranzas.Text = "Activas: <strong>" + dtEnCobranzas.Rows.Count.ToString(CultureInfo.InvariantCulture) + "</strong>";
                if (btnChipPorPreparar != null) btnChipPorPreparar.Text = "Por preparar: <strong>" + cntPorPreparar.ToString(CultureInfo.InvariantCulture) + "</strong>";
                if (btnChipListasRemitir != null) btnChipListasRemitir.Text = "Listas p/ remitir: <strong>" + cntListasRemitir.ToString(CultureInfo.InvariantCulture) + "</strong>";
                if (btnChipEnviadasComercial != null) btnChipEnviadasComercial.Text = "Enviadas a Comercial: <strong>" + cntEnviadasComercial.ToString(CultureInfo.InvariantCulture) + "</strong>";
                if (btnChipDevueltas != null) btnChipDevueltas.Text = "Devueltas p/ corrección: <strong>" + cntDevueltas.ToString(CultureInfo.InvariantCulture) + "</strong>";
                if (btnChipEnPost != null) btnChipEnPost.Text = "En Contabilidad / Aceptadas: <strong>" + cntEnPost.ToString(CultureInfo.InvariantCulture) + "</strong>";
                if (btnChipFinalizados != null) btnChipFinalizados.Text = "Finalizadas: <strong>" + dtFinalizados.Rows.Count.ToString(CultureInfo.InvariantCulture) + "</strong>";

                DataTable dtPrincipal;
                if (string.Equals(estado, "TODOS", StringComparison.OrdinalIgnoreCase))
                    dtPrincipal = dtTodos;
                else if (string.Equals(estado, "FINALIZADOS", StringComparison.OrdinalIgnoreCase))
                    dtPrincipal = dtFinalizados;
                else if (string.Equals(estado, "PENDIENTES", StringComparison.OrdinalIgnoreCase))
                    dtPrincipal = dtPendientes;
                else if (string.Equals(estado, "EN_COBRANZAS", StringComparison.OrdinalIgnoreCase))
                    dtPrincipal = dtEnCobranzas;
                else
                    dtPrincipal = dtSituacion;

                if (lblResumenFiltroBandeja != null)
                {
                    int fueraCobranza = cntEnviadasComercial + cntEnPost;
                    lblResumenFiltroBandeja.Text = string.Format(
                        CultureInfo.InvariantCulture,
                        "Mostrando {0} registro(s){1}",
                        dtPrincipal.Rows.Count,
                        fueraCobranza > 0 && string.Equals(estado, "EN_COBRANZAS", StringComparison.OrdinalIgnoreCase)
                            ? string.Format(CultureInfo.InvariantCulture, " • {0} fuera de Cobranzas (Comercial / Contabilidad)", fueraCobranza)
                            : string.Empty);
                }
                ActualizarEstiloChipsFiltro(estado);

                if (gvLiquidaciones != null)
                {
                    gvLiquidaciones.DataSource = dtPrincipal;
                    gvLiquidaciones.DataBind();
                    gvLiquidaciones.Visible = true;
                }

                if (gvHistoricoFinalizados != null)
                {
                    gvHistoricoFinalizados.DataSource = dtFinalizados;
                    gvHistoricoFinalizados.DataBind();
                }
                if (litCountFinalizados != null)
                    litCountFinalizados.Text = dtFinalizados.Rows.Count.ToString(CultureInfo.InvariantCulture);

                PoblarSelectorRapido(dtTodos);
                CargarControlOperativo();
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al listar liquidaciones: " + ex.Message, false);
            }
        }

        private void PoblarSelectorRapido(DataTable dtTodos)
        {
            if (ddlSelectorRapido == null) return;
            string seleccionadoActual = hfTramiteId.Value;
            ddlSelectorRapido.Items.Clear();
            ddlSelectorRapido.Items.Add(new ListItem("-- Seleccione directamente una liquidación del listado --", "0"));

            if (dtTodos != null)
            {
                foreach (DataRow r in dtTodos.Rows)
                {
                    string tramiteId = Convert.ToString(r["TramiteId"]);
                    string codCli = Convert.ToString(r["CodigoCliente"]).Trim();
                    string cliente = Convert.ToString(r["Cliente"]).Trim();
                    string liqId = Convert.ToString(r["LiquidacionId"]).Trim();
                    string tramSri = Convert.ToString(r["TramiteSri"]).Trim();
                    string estadoTxt = dtTodos.Columns.Contains("EstadoEtiquetaBandeja") && !string.IsNullOrWhiteSpace(Convert.ToString(r["EstadoEtiquetaBandeja"]))
                        ? Convert.ToString(r["EstadoEtiquetaBandeja"]).Trim()
                        : (string.Equals(Convert.ToString(r["EstadoCalculado"]), "F", StringComparison.OrdinalIgnoreCase) ? "FINALIZADA" : "PENDIENTE");
                    string refNum = !string.IsNullOrWhiteSpace(liqId) ? ("Liq #" + liqId) : (!string.IsNullOrWhiteSpace(tramSri) ? ("Trámite " + tramSri) : ("TRM-" + tramiteId));
                    string label = string.Format(CultureInfo.InvariantCulture, "[Cód. {0}] {1} — {2} ({3})", codCli, cliente, refNum, estadoTxt);
                    ddlSelectorRapido.Items.Add(new ListItem(label, tramiteId));
                }
            }

            if (!string.IsNullOrWhiteSpace(seleccionadoActual))
            {
                var item = ddlSelectorRapido.Items.FindByValue(seleccionadoActual);
                if (item != null) ddlSelectorRapido.SelectedValue = item.Value;
            }
        }

        protected void ddlSelectorRapido_SelectedIndexChanged(object sender, EventArgs e)
        {
            int tramiteId;
            if (int.TryParse(ddlSelectorRapido.SelectedValue, out tramiteId) && tramiteId > 0)
            {
                CargarDetalleLiquidacion(tramiteId);
            }
            else
            {
                pnlDetalleLiquidacion.Visible = false;
                pnlResumenSeleccionado.Visible = false;
                upLiquidaciones.Update();
            }
        }

        protected void ddlFiltroEstado_SelectedIndexChanged(object sender, EventArgs e)
        {
            hfTabActiva.Value = "emision";
            LimpiarMensaje();
            CargarGrillas();
            upLiquidaciones.Update();
        }

        protected void FiltrarPorAccesoRapido_Command(object sender, CommandEventArgs e)
        {
            string estado = Convert.ToString(e.CommandArgument).Trim();
            if (ddlFiltroEstado != null && !string.IsNullOrWhiteSpace(estado))
            {
                var item = ddlFiltroEstado.Items.FindByValue(estado);
                if (item != null)
                {
                    ddlFiltroEstado.ClearSelection();
                    item.Selected = true;
                }
            }
            hfTabActiva.Value = "emision";
            LimpiarMensaje();
            CargarGrillas();
            upLiquidaciones.Update();
        }

        protected void btnBuscar_Click(object sender, EventArgs e)
        {
            LimpiarMensaje();
            CargarGrillas();
            upLiquidaciones.Update();
        }

        private void ActualizarEstiloChipsFiltro(string estadoActivo)
        {
            var mapa = new[]
            {
                new { Btn = btnChipEnCobranzas, Valor = "EN_COBRANZAS" },
                new { Btn = btnChipPorPreparar, Valor = "PENDIENTE_PREPARAR" },
                new { Btn = btnChipListasRemitir, Valor = "LISTA_REMITIR" },
                new { Btn = btnChipDevueltas, Valor = "DEVUELTA_COBRANZAS" },
                new { Btn = btnChipEnviadasComercial, Valor = "ENVIADA_COMERCIAL" },
                new { Btn = btnChipEnPost, Valor = "EN_PROCESO_POST" },
                new { Btn = btnChipFinalizados, Valor = "FINALIZADOS" },
                new { Btn = btnChipTodos, Valor = "TODOS" }
            };
            foreach (var par in mapa)
            {
                if (par.Btn == null) continue;
                string css = (par.Btn.CssClass ?? string.Empty).Replace(" nn-chip-active", string.Empty).Replace("nn-chip-active", string.Empty).Trim();
                if (string.Equals(par.Valor, estadoActivo, StringComparison.OrdinalIgnoreCase))
                    css = (css + " nn-chip-active").Trim();
                par.Btn.CssClass = css;
            }
        }

        protected void btnLimpiar_Click(object sender, EventArgs e)
        {
            txtFiltroTexto.Text = string.Empty;
            if (ddlFiltroEstado.Items.FindByValue("EN_COBRANZAS") != null)
                ddlFiltroEstado.SelectedValue = "EN_COBRANZAS";
            else
                ddlFiltroEstado.SelectedIndex = 0;
            ddlFiltroServicio.SelectedIndex = 0;
            LimpiarMensaje();
            CargarGrillas();
            upLiquidaciones.Update();
        }

        protected void gvLiquidaciones_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Seleccionar" || e.CommandName == "SeleccionarLiquidacion")
            {
                int tramiteId;
                if (int.TryParse(Convert.ToString(e.CommandArgument), out tramiteId) && tramiteId > 0)
                {
                    CargarDetalleLiquidacion(tramiteId);
                }
            }
        }

        private void CargarDetalleLiquidacion(int tramiteId)
        {
            try
            {
                LimpiarMensaje();
                var dto = NotasNegociacionesService.ObtenerDetalle(tramiteId);
                if (dto == null)
                {
                    MostrarMensaje("No se encontró el trámite seleccionado.", false);
                    pnlDetalleLiquidacion.Visible = false;
                    pnlResumenSeleccionado.Visible = false;
                    upLiquidaciones.Update();
                    return;
                }

                hfTramiteId.Value = dto.TramiteId.ToString(CultureInfo.InvariantCulture);
                lblDetalleTitulo.Text = string.Format("{0} - {1} (RUC: {2})", dto.TramiteSri, dto.Cliente, dto.Identificacion);
                if (ddlSelectorRapido != null)
                {
                    var itemSel = ddlSelectorRapido.Items.FindByValue(hfTramiteId.Value);
                    if (itemSel != null) ddlSelectorRapido.SelectedValue = itemSel.Value;
                }
                hfAjustesAbierto.Value = (string.IsNullOrWhiteSpace(dto.Banco) || string.IsNullOrWhiteSpace(dto.NumeroCuenta)) ? "1" : "0";

                // Únicamente los 7 campos de gestión solicitados, autocompletados y editables:
                txtBanco.Text = dto.Banco;
                ListItem itemTipo = ddlTipoCuenta.Items.FindByValue(dto.TipoCuenta ?? string.Empty);
                if (itemTipo != null) ddlTipoCuenta.SelectedValue = itemTipo.Value;
                else if (ddlTipoCuenta.Items.FindByText(dto.TipoCuenta ?? string.Empty) != null)
                    ddlTipoCuenta.Items.FindByText(dto.TipoCuenta).Selected = true;
                else ddlTipoCuenta.SelectedIndex = 0;

                txtNumeroCuenta.Text = dto.NumeroCuenta;
                txtNombreCliente.Text = dto.Cliente;
                txtIdentificacion.Text = dto.Identificacion;
                txtCorreo.Text = dto.Correo;
                txtCelular.Text = dto.Telefono;

                // Valores de liquidación
                txtFechaAcreditacionReferencia.Text = dto.FechaAcreditacionFinal.HasValue ? dto.FechaAcreditacionFinal.Value.ToString("yyyy-MM-dd") : string.Empty;
                txtSubtotalRef.Text = dto.Subtotal.ToString("N2", CultureInfo.InvariantCulture);
                txtValorPendienteNumeros.Text = dto.ValorPendienteNumeros.ToString("N2", CultureInfo.InvariantCulture);
                txtLiquidoTransferir.Text = dto.LiquidoATransferir.ToString("N2", CultureInfo.InvariantCulture);
                CargarResumenLiquidacion(dto);

                // Cargar catálogo de servicios para agregar deudas si no se ha cargado
                if (ddlServiciosDeuda.Items.Count == 0)
                {
                    ddlServiciosDeuda.DataSource = NotasNegociacionesService.ListarServiciosCatalogo();
                    ddlServiciosDeuda.DataTextField = "descripcion";
                    ddlServiciosDeuda.DataValueField = "descripcion";
                    ddlServiciosDeuda.DataBind();
                    ddlServiciosDeuda.Items.Insert(0, new ListItem("-- Seleccione un servicio adeudado --", ""));
                }

                // Cargar desglose de deudas del cliente y servicio principal
                hfIndiceDeudaEditar.Value = "-1";
                hfModalIdDocOriginal.Value = "0";
                hfIndiceRetiroDeuda.Value = "-1";
                pnlModalDeuda.Visible = false;
                pnlModalRetiroDeuda.Visible = false;
                pnlErrorModalDeuda.Visible = false;
                txtMontoNuevaDeuda.Text = string.Empty;
                txtDetalleNuevaDeuda.Text = string.Empty;

                PoblarServicioPrincipal(dto);
                ViewState["DeudasCartera"] = dto.DeudasCartera ?? new List<DeudaCarteraItem>();
                AplicarModoEdicion(dto, false);
                CargarGrillaDeudas(dto);

                lblDetalleMensaje.Text = string.Empty;

                pnlDetalleLiquidacion.Visible = true;
                upLiquidaciones.Update();

                ScriptManager.RegisterStartupScript(upLiquidaciones, upLiquidaciones.GetType(), "ScrollToDetalle", "setTimeout(function(){ var el = document.getElementById('" + pnlDetalleLiquidacion.ClientID + "'); if(el) el.scrollIntoView({ behavior: 'smooth', block: 'start' }); if(typeof initLiquidacionesEvents==='function') initLiquidacionesEvents(); }, 100);", true);
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al cargar detalle de liquidación: " + ex.Message, false);
                pnlDetalleLiquidacion.Visible = false;
                upLiquidaciones.Update();
            }
        }

        private sealed class DeudaGrillaFila
        {
            public int IdDocumentoCartera { get; set; }
            public string Servicio { get; set; }
            public string NumeroDocumento { get; set; }
            public string Periodo { get; set; }
            public decimal SaldoOriginal { get; set; }
            public decimal Monto { get; set; }
        }

        private bool EstaAutorizadoEdicion()
        {
            return Session["userName"] != null
                && (AccesoAdministrador.Actual || CobranzaAuthorization.PuedeGestionar(Session));
        }

        private void AplicarModoEdicion(NotasNegociacionesService.NotaNegociacionDto dto, bool enEdicion)
        {
            bool bloqueada = EstaLiquidacionBloqueada(dto) || !EstaAutorizadoEdicion();
            bool activo = enEdicion && !bloqueada;

            if (hfModoEdicionLiquidacion != null)
                hfModoEdicionLiquidacion.Value = activo ? "1" : "0";

            if (pnlModoEdicionInfoGeneral != null)
                pnlModoEdicionInfoGeneral.Visible = activo;

            if (activo && dto != null)
            {
                if (lblEditCliente != null) lblEditCliente.Text = Server.HtmlEncode(dto.Cliente ?? "—");
                if (lblEditIdentificacion != null) lblEditIdentificacion.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(dto.Identificacion) ? "—" : dto.Identificacion);
                if (lblEditNumeroLiq != null) lblEditNumeroLiq.Text = Server.HtmlEncode(LiquidacionClientePdfService.ResolverNumeroLiquidacion(dto));
                if (lblEditServicioPrincipal != null) lblEditServicioPrincipal.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(dto.ServicioDescripcion) ? dto.TipoTramite : dto.ServicioDescripcion);
                if (lblEditResolucion != null) lblEditResolucion.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(dto.NumeroResolucion) ? "—" : dto.NumeroResolucion);
                if (lblEditPeriodo != null) lblEditPeriodo.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(dto.PeriodoFiscal) ? "—" : dto.PeriodoFiscal);
                if (lblEditEstado != null) lblEditEstado.Text = Server.HtmlEncode(dto.Estado == "F" ? "FINALIZADA" : (dto.LiquidacionPreparada ? "PREPARADA" : "BORRADOR / PENDIENTE"));
            }

            if (btnEditarLiquidacion != null)
                btnEditarLiquidacion.Visible = !activo && !bloqueada;
            if (btnCancelarEdicionLiquidacion != null)
                btnCancelarEdicionLiquidacion.Visible = activo;
            if (btnGuardarBorrador != null)
                btnGuardarBorrador.Visible = activo;
            if (btnGuardarLiquidacion != null)
                btnGuardarLiquidacion.Visible = activo;
            if (btnAbrirModalAgregarDeuda != null)
                btnAbrirModalAgregarDeuda.Visible = activo;

            if (txtBanco != null) txtBanco.Enabled = activo;
            if (ddlTipoCuenta != null) ddlTipoCuenta.Enabled = activo;
            if (txtNumeroCuenta != null) txtNumeroCuenta.Enabled = activo;
            if (txtNombreCliente != null) txtNombreCliente.Enabled = activo;
            if (txtIdentificacion != null) txtIdentificacion.Enabled = activo;
            if (txtCorreo != null) txtCorreo.Enabled = activo;
            if (txtCelular != null) txtCelular.Enabled = activo;
            if (hfAjustesAbierto != null && activo) hfAjustesAbierto.Value = "1";
        }

        protected void btnEditarLiquidacion_Click(object sender, EventArgs e)
        {
            try
            {
                if (!EstaAutorizadoEdicion())
                    throw new UnauthorizedAccessException("No tiene autorización para editar liquidaciones.");

                var dto = ObtenerTramiteActualDesdeVista();
                if (EstaLiquidacionBloqueada(dto))
                    throw new InvalidOperationException("La liquidación está enviada a Comercial, aceptada, compensada o finalizada y no puede editarse.");

                AplicarModoEdicion(dto, true);
                CargarGrillaDeudas(dto);
                upLiquidaciones.Update();
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
                upLiquidaciones.Update();
            }
        }

        protected void btnCancelarEdicionLiquidacion_Click(object sender, EventArgs e)
        {
            int tramiteId;
            if (int.TryParse(hfTramiteId.Value, out tramiteId) && tramiteId > 0)
            {
                CargarDetalleLiquidacion(tramiteId);
            }
            else
            {
                AplicarModoEdicion(null, false);
                upLiquidaciones.Update();
            }
        }

        private bool EstaLiquidacionBloqueada(NotasNegociacionesService.NotaNegociacionDto dto)
        {
            if (dto == null) return true;
            FlujoPostLiquidacionResumenDto flujo = null;
            if (dto.AplicaFlujoPostLiquidacion && PostLiquidacionIvaService.EsquemaDisponible())
            {
                flujo = PostLiquidacionIvaService.ObtenerEstadoFlujoPorTramite(dto.TramiteId);
            }
            return NotasNegociacionesService.EstaBloqueadaParaEdicion(dto, flujo);
        }

        private void PoblarServicioPrincipal(NotasNegociacionesService.NotaNegociacionDto dto)
        {
            if (dto == null)
            {
                pnlServicioPrincipalResumen.Visible = false;
                return;
            }

            string nombreSrv = !string.IsNullOrWhiteSpace(dto.ServicioDescripcion)
                ? dto.ServicioDescripcion.Trim()
                : (!string.IsNullOrWhiteSpace(dto.TipoTramite) ? dto.TipoTramite.Trim() : "Servicio del trámite");
            string codigoSrv = !string.IsNullOrWhiteSpace(dto.ProcesoVenta)
                ? dto.ProcesoVenta.Trim()
                : (!string.IsNullOrWhiteSpace(dto.CodigoProceso) ? dto.CodigoProceso.Trim() : "—");
            string periodoSrv = string.IsNullOrWhiteSpace(dto.PeriodoFiscal) ? "—" : dto.PeriodoFiscal.Trim();

            lblPrincipalNombre.Text = Server.HtmlEncode(nombreSrv);
            lblPrincipalCodigo.Text = Server.HtmlEncode(codigoSrv);
            lblPrincipalPeriodo.Text = Server.HtmlEncode(periodoSrv);
            lblPrincipalValor.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(dto.ValorComision));

            if (dto.EsLiquidacionIva)
            {
                lblPrincipalDetallePagos.Text = Server.HtmlEncode(string.Format(CultureInfo.InvariantCulture,
                    "  |  Total servicio: {0}  |  Pagos previos: {1}",
                    LiquidacionClientePdfService.FormatearMoneda(dto.ValorServicio),
                    LiquidacionClientePdfService.FormatearMoneda(dto.PagosServicio)));
            }
            else if (dto.PorcentajeComision > 0m)
            {
                lblPrincipalDetallePagos.Text = Server.HtmlEncode(string.Format(CultureInfo.InvariantCulture,
                    "  |  Tarifa pactada: {0:N2}%",
                    dto.PorcentajeComision));
            }
            else
            {
                lblPrincipalDetallePagos.Text = string.Empty;
            }

            pnlServicioPrincipalResumen.Visible = true;
        }

        private void CargarGrillaDeudas(NotasNegociacionesService.NotaNegociacionDto dto = null)
        {
            var deudas = ObtenerListaDeudas();
            if (dto == null)
            {
                int tramiteId;
                if (int.TryParse(hfTramiteId.Value, out tramiteId) && tramiteId > 0)
                    dto = NotasNegociacionesService.ObtenerDetalle(tramiteId);
            }

            bool bloqueada = EstaLiquidacionBloqueada(dto);
            bool enEdicion = hfModoEdicionLiquidacion != null && hfModoEdicionLiquidacion.Value == "1" && !bloqueada && EstaAutorizadoEdicion();
            ViewState["LiquidacionBloqueada"] = bloqueada || !enEdicion;
            pnlBloqueoEdicionDeudas.Visible = bloqueada;
            btnAbrirModalAgregarDeuda.Visible = enEdicion;

            var disponibles = dto != null && dto.ClienteId > 0
                ? NotasNegociacionesService.ObtenerDocumentosCarteraDisponibles(dto.ClienteId, dto.VentaId)
                : new List<DocumentoCarteraDisponibleDto>();
            var mapa = disponibles.ToDictionary(d => d.IdDocumentoCartera);

            var filas = new List<DeudaGrillaFila>();
            foreach (var d in deudas)
            {
                if (d == null) continue;
                DocumentoCarteraDisponibleDto docInfo;
                mapa.TryGetValue(d.IdDocumentoCartera, out docInfo);
                filas.Add(new DeudaGrillaFila
                {
                    IdDocumentoCartera = d.IdDocumentoCartera,
                    Servicio = docInfo != null && !string.IsNullOrWhiteSpace(docInfo.Servicio) ? docInfo.Servicio : d.Servicio,
                    NumeroDocumento = docInfo != null && !string.IsNullOrWhiteSpace(docInfo.NumeroDocumento) ? docInfo.NumeroDocumento : d.NumeroDocumento,
                    Periodo = docInfo != null ? docInfo.Periodo : string.Empty,
                    SaldoOriginal = docInfo != null ? docInfo.MontoOriginal : d.Monto,
                    Monto = d.Monto
                });
            }

            gvDeudasCliente.DataSource = filas;
            gvDeudasCliente.DataBind();
        }

        protected void gvDeudasCliente_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;
            bool bloqueada = ViewState["LiquidacionBloqueada"] is bool && (bool)ViewState["LiquidacionBloqueada"];
            var btnEd = e.Row.FindControl("btnEditarDeuda") as LinkButton;
            var btnDel = e.Row.FindControl("btnEliminarDeuda") as LinkButton;
            if (btnEd != null) btnEd.Visible = !bloqueada;
            if (btnDel != null) btnDel.Visible = !bloqueada;
        }

        private void CargarDocumentoLiquidacion(
            NotasNegociacionesService.NotaNegociacionDto dto,
            IList<DeudaCarteraItem> deudasOverride = null,
            bool hayCambiosSinGuardar = false)
        {
            if (dto == null)
            {
                pnlDocumentoLiquidacion.Visible = false;
                return;
            }

            var doc = LiquidacionClientePdfService.ConstruirDocumentoDesdeDto(dto, true, deudasOverride);
            pnlDocumentoLiquidacion.Visible = true;
            pnlAvisoCambiosSinGuardar.Visible = hayCambiosSinGuardar;
            if (lblBadgeAjustesPendientes != null) lblBadgeAjustesPendientes.Visible = hayCambiosSinGuardar;

            pnlResumenSeleccionado.Visible = true;
            lblSelCliente.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(doc.ClienteNombreCompleto) ? "—" : doc.ClienteNombreCompleto);
            lblSelCodigoCliente.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(doc.CodigoCliente) ? "—" : doc.CodigoCliente);
            lblSelNumeroLiq.Text = Server.HtmlEncode(doc.NumeroLiquidacion);
            string estadoTexto = doc.EstadoCalculado == "F" ? "FINALIZADA" : (doc.LiquidacionPreparada ? "PREPARADA" : "PENDIENTE");
            lblSelEstadoBadge.Text = Server.HtmlEncode(estadoTexto);
            lblSelEstadoBadge.CssClass = doc.EstadoCalculado == "F" ? "nn-badge nn-badge-ok" : "nn-badge nn-badge-pending";

            lblDocEstado.Text = Server.HtmlEncode(estadoTexto);

            lblDocClienteNombre.Text = Server.HtmlEncode(
                string.IsNullOrWhiteSpace(doc.ClienteNombreCompleto) ? "—" : doc.ClienteNombreCompleto);
            lblDocClienteRuc.Text = Server.HtmlEncode(
                string.IsNullOrWhiteSpace(doc.ClienteIdentificacion) ? "—" : doc.ClienteIdentificacion);
            lblDocResolucion.Text = Server.HtmlEncode(
                string.IsNullOrWhiteSpace(doc.NumeroResolucion) ? "—" : doc.NumeroResolucion);
            lblDocNumeroLiquidacion.Text = Server.HtmlEncode(doc.NumeroLiquidacion);
            lblDocCodigoCliente.Text = Server.HtmlEncode(
                string.IsNullOrWhiteSpace(doc.CodigoCliente) ? "—" : doc.CodigoCliente);
            lblDocTramiteSri.Text = Server.HtmlEncode(
                string.IsNullOrWhiteSpace(doc.TramiteSri) ? "—" : doc.TramiteSri);

            lblDocValorFavorSri.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(doc.ValorFavorSri));
            lblDocInteresAFavor.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(doc.InteresAFavor));
            lblDocValorNotaCredito.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(doc.ValorNotaCredito));

            trDocCompensacionSri.Visible = doc.CompensacionOficialSri > 0m;
            trDocNetoSri.Visible = doc.EsLiquidacionIva && doc.CompensacionOficialSri > 0m;
            if (doc.CompensacionOficialSri > 0m)
            {
                lblDocCompensacionEtiqueta.Text = doc.EsLiquidacionIva
                    ? "(-) Compensaciones oficiales aplicadas por el SRI"
                    : "Compensación oficial informada en resolución SRI (referencia)";
                lblDocCompensacionSri.Text = Server.HtmlEncode(
                    (doc.EsLiquidacionIva ? "- " : string.Empty) + LiquidacionClientePdfService.FormatearMoneda(doc.CompensacionOficialSri));
                lblDocNetoSri.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(doc.NetoSri));
            }

            lblDocDescuentoBolsaEtiqueta.Text = doc.TasaDescuento > 0m
                ? string.Format(CultureInfo.InvariantCulture, "(-) Descuento por el endoso Bolsa de Valores ({0:N2}%)", doc.TasaDescuento)
                : "(-) Descuento por el endoso Bolsa de Valores";
            lblDocDescuentoBolsa.Text = Server.HtmlEncode("- " + LiquidacionClientePdfService.FormatearMoneda(doc.DescuentoEndosoBolsa));
            lblDocSubtotalReembolso.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(doc.SubtotalParaReembolso));

            trDocSubtotalLegacy.Visible = doc.AplicaAjusteLegacySubtotal;
            if (doc.AplicaAjusteLegacySubtotal)
                lblDocSubtotalLegacy.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(doc.SubtotalFinal));

            bool tieneServicios = doc.Servicios != null && doc.Servicios.Count > 0;
            rptDocumentoServicios.DataSource = doc.Servicios;
            rptDocumentoServicios.DataBind();
            trDocSinServicios.Visible = !tieneServicios;

            lblDocSubtotalServicioPrincipal.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(doc.TotalServicioPrincipal));
            lblDocSubtotalOtrasDeudas.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(doc.TotalOtrasDeudas));
            lblDocTotalServicios.Text = Server.HtmlEncode("- " + LiquidacionClientePdfService.FormatearMoneda(doc.TotalServiciosDescontar));

            lblDocLiquidoATransferir.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(doc.LiquidoATransferir));
            lblDocLiquidoSubtitulo.Text = doc.AplicaAjusteLegacySubtotal
                ? "Ajustado según regla mínima vigente del CRM"
                : "Subtotal para reembolso menos detalle de servicios NÚMEROS";

            bool tieneBanco = !string.IsNullOrWhiteSpace(doc.BancoBeneficiario) || !string.IsNullOrWhiteSpace(doc.NumeroCuentaBeneficiario);
            pnlDocBanco.Visible = tieneBanco;
            if (tieneBanco)
            {
                lblDocDatosBancarios.Text = Server.HtmlEncode(string.Format(CultureInfo.InvariantCulture,
                    "{0} | {1} | Nro. {2}",
                    string.IsNullOrWhiteSpace(doc.BancoBeneficiario) ? "—" : doc.BancoBeneficiario,
                    string.IsNullOrWhiteSpace(doc.TipoCuentaBeneficiario) ? "—" : doc.TipoCuentaBeneficiario,
                    string.IsNullOrWhiteSpace(doc.NumeroCuentaBeneficiario) ? "—" : doc.NumeroCuentaBeneficiario));
            }

            lblDocTextoAceptacion.Text = Server.HtmlEncode(doc.TextoAceptacion);
            lblDocSolicitadoInfo.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(doc.ValorSolicitadoSri));

            int usuarioActual = Session["userId"] != null ? Convert.ToInt32(Session["userId"]) : 0;
            hlVerPdfDocumento.Visible = doc.TramiteId > 0;
            hlDescargarPdfDocumento.Visible = doc.TramiteId > 0;
            if (doc.TramiteId > 0)
            {
                hlVerPdfDocumento.NavigateUrl = ResolveUrl(LiquidacionClientePdf.ConstruirUrlDescarga(doc.TramiteId, usuarioActual, false));
                hlDescargarPdfDocumento.NavigateUrl = ResolveUrl(LiquidacionClientePdf.ConstruirUrlDescarga(doc.TramiteId, usuarioActual, true));
                string unsavedFlag = hayCambiosSinGuardar ? "1" : "0";
                hlVerPdfDocumento.Attributes["data-unsaved"] = unsavedFlag;
                hlDescargarPdfDocumento.Attributes["data-unsaved"] = unsavedFlag;
            }
        }

        protected string FormatearSubtituloServicioHtml(object dataItem)
        {
            var item = dataItem as LiquidacionDocumentoServicioItem;
            if (item == null) return string.Empty;

            if (item.EsServicioPrincipal && item.PagosPrevios > 0m)
            {
                return "<div class='nn-doc-srv-tag'>"
                    + Server.HtmlEncode(string.Format(CultureInfo.InvariantCulture,
                        "Total servicio: {0} | Pagos previos reconocidos: {1}",
                        LiquidacionClientePdfService.FormatearMoneda(item.ValorTotal),
                        LiquidacionClientePdfService.FormatearMoneda(item.PagosPrevios)))
                    + "</div>";
            }

            if (!item.EsServicioPrincipal && item.IdDocumentoCartera <= 0)
            {
                return "<div class='nn-doc-srv-tag'>Registro manual en liquidación</div>";
            }

            return string.Empty;
        }

        private void RefrescarDocumentoDesdeVista(List<DeudaCarteraItem> deudas, bool hayCambiosSinGuardar)
        {
            int tramiteId;
            if (!int.TryParse(hfTramiteId.Value, out tramiteId) || tramiteId <= 0) return;

            var dto = NotasNegociacionesService.ObtenerDetalle(tramiteId);
            if (dto == null) return;

            CargarDocumentoLiquidacion(dto, deudas, hayCambiosSinGuardar);
            txtSubtotalRef.Text = dto.Subtotal.ToString("N2", CultureInfo.InvariantCulture);
            txtValorPendienteNumeros.Text = dto.ValorPendienteNumeros.ToString("N2", CultureInfo.InvariantCulture);
            txtLiquidoTransferir.Text = dto.LiquidoATransferir.ToString("N2", CultureInfo.InvariantCulture);
        }

        private void CargarResumenLiquidacion(NotasNegociacionesService.NotaNegociacionDto dto)
        {
            CargarDocumentoLiquidacion(dto, null, false);
            btnGuardarLiquidacion.Enabled=btnGuardarBorrador.Enabled=dto.EstadoCrm!="FINALIZADO";

            bool aplicaFlujoPost = dto.AplicaFlujoPostLiquidacion;
            pnlFlujoIvaPost.Visible = aplicaFlujoPost;
            btnRemitirAComercial.Visible = false;
            hlVerPdfLiquidacion.Visible = false;
            lblMotivoFlujoIva.Visible = false;

            if (!aplicaFlujoPost) return;

            int usuarioActual = Session["userId"] != null ? Convert.ToInt32(Session["userId"]) : 0;
            bool esquemaOk = PostLiquidacionIvaService.EsquemaDisponible();
            var flujo = esquemaOk ? PostLiquidacionIvaService.ObtenerEstadoFlujoPorTramite(dto.TramiteId) : null;

            if (flujo == null)
            {
                lblEstadoFlujoIva.Text = esquemaOk
                    ? (dto.LiquidacionPreparada ? "Listo para remitir a Comercial" : "Pendiente de preparar en Cobranzas")
                    : "Pendiente de activar tablas SQL (20261126_004_flujo_post_liquidacion_iva.sql)";
                hlVerPdfLiquidacion.Visible = dto.LiquidacionPreparada;
                if (dto.LiquidacionPreparada)
                    hlVerPdfLiquidacion.NavigateUrl = ResolveUrl(LiquidacionIvaPdf.ConstruirUrlPreview(dto.TramiteId, usuarioActual));
                btnRemitirAComercial.Visible = esquemaOk && dto.LiquidacionPreparada && dto.EstadoCrm != "FINALIZADO";
                return;
            }

            lblEstadoFlujoIva.Text = string.Format(CultureInfo.InvariantCulture,
                "v{0} — {1} | Compensación: {2}{3}",
                flujo.VersionActual,
                flujo.EstadoLiquidacion,
                flujo.EstadoCompensacion,
                string.IsNullOrEmpty(flujo.EstadoContabilidad) ? "" : " | Contabilidad: " + flujo.EstadoContabilidad);

            bool enEdicionCobranza = flujo.EstadoLiquidacion == PostLiquidacionIvaEstados.CorreccionSolicitada
                || flujo.EstadoLiquidacion == PostLiquidacionIvaEstados.EnCorreccionCobranzas
                || flujo.EstadoLiquidacion == PostLiquidacionIvaEstados.LiqPreparada;

            if (enEdicionCobranza || flujo.AtencionPdfId <= 0)
            {
                hlVerPdfLiquidacion.Visible = true;
                hlVerPdfLiquidacion.NavigateUrl = ResolveUrl(LiquidacionIvaPdf.ConstruirUrlPreview(dto.TramiteId, usuarioActual));
            }
            else
            {
                hlVerPdfLiquidacion.Visible = true;
                hlVerPdfLiquidacion.NavigateUrl = ResolveUrl(LiquidacionIvaPdf.ConstruirUrlAlmacenada(flujo.AtencionPdfId, dto.TramiteId, usuarioActual));
            }

            if (!string.IsNullOrWhiteSpace(flujo.MotivoCorreccion))
            {
                lblMotivoFlujoIva.Text = "Motivo de devolución Comercial: " + flujo.MotivoCorreccion;
                lblMotivoFlujoIva.Visible = true;
            }
            else if (!string.IsNullOrWhiteSpace(flujo.ObservacionContabilidad))
            {
                lblMotivoFlujoIva.Text = "Observación Contabilidad: " + flujo.ObservacionContabilidad;
                lblMotivoFlujoIva.Visible = true;
            }

            bool bloqueadaEdicion = flujo.EstadoLiquidacion == PostLiquidacionIvaEstados.AceptadaCliente
                || flujo.EstadoLiquidacion == PostLiquidacionIvaEstados.CruceAutorizado
                || flujo.EstadoLiquidacion == PostLiquidacionIvaEstados.Finalizado
                || dto.EstadoCrm == "FINALIZADO";
            btnGuardarLiquidacion.Enabled = btnGuardarBorrador.Enabled = !bloqueadaEdicion;

            bool puedeReemitir = flujo.EstadoLiquidacion == PostLiquidacionIvaEstados.CorreccionSolicitada
                || flujo.EstadoLiquidacion == PostLiquidacionIvaEstados.EnCorreccionCobranzas
                || flujo.EstadoLiquidacion == PostLiquidacionIvaEstados.LiqPreparada;
            btnRemitirAComercial.Visible = dto.LiquidacionPreparada && puedeReemitir;
            btnRemitirAComercial.Text = flujo.VersionActual >= 1 && (flujo.EstadoLiquidacion == PostLiquidacionIvaEstados.CorreccionSolicitada || flujo.EstadoLiquidacion == PostLiquidacionIvaEstados.EnCorreccionCobranzas)
                ? "Remitir nueva versión (v" + (flujo.VersionActual + 1) + ") a Comercial"
                : "Remitir a Comercial";
        }

        private List<DeudaCarteraItem> ObtenerListaDeudas()
        {
            return ViewState["DeudasCartera"] as List<DeudaCarteraItem> ?? new List<DeudaCarteraItem>();
        }

        private NotasNegociacionesService.NotaNegociacionDto ObtenerTramiteActualDesdeVista()
        {
            int tramiteId;
            if (!int.TryParse(hfTramiteId.Value, out tramiteId) || tramiteId <= 0)
                throw new InvalidOperationException("Seleccione una liquidación válida.");
            var dto = NotasNegociacionesService.ObtenerDetalle(tramiteId);
            if (dto == null)
                throw new InvalidOperationException("No se encontró el trámite seleccionado.");
            return dto;
        }

        private void MostrarErrorEnModalDeuda(string mensaje)
        {
            pnlErrorModalDeuda.Visible = true;
            lblErrorModalDeuda.Text = Server.HtmlEncode(mensaje);
            upLiquidaciones.Update();
        }

        private void PoblarSelectorDocumentosCartera(NotasNegociacionesService.NotaNegociacionDto dto, int idDocActualEdicion, int indiceEditar)
        {
            var disponibles = NotasNegociacionesService.ObtenerDocumentosCarteraDisponibles(dto.ClienteId, dto.VentaId);
            var deudas = ObtenerListaDeudas();
            var yaIncluidos = new HashSet<int>();
            for (int i = 0; i < deudas.Count; i++)
            {
                if (i == indiceEditar) continue;
                if (deudas[i] != null && deudas[i].IdDocumentoCartera > 0)
                    yaIncluidos.Add(deudas[i].IdDocumentoCartera);
            }

            ddlDocumentoCarteraModal.Items.Clear();
            foreach (var doc in disponibles)
            {
                if (yaIncluidos.Contains(doc.IdDocumentoCartera) && doc.IdDocumentoCartera != idDocActualEdicion)
                    continue;

                string texto = string.Format(
                    CultureInfo.InvariantCulture,
                    "#{0} | {1} | Doc: {2}{3} | Saldo: $ {4:N2}",
                    doc.IdDocumentoCartera,
                    doc.Servicio,
                    string.IsNullOrWhiteSpace(doc.NumeroDocumento) ? "—" : doc.NumeroDocumento,
                    string.IsNullOrWhiteSpace(doc.Periodo) ? string.Empty : " (" + doc.Periodo + ")",
                    doc.SaldoPendiente);
                ddlDocumentoCarteraModal.Items.Add(new ListItem(texto, doc.IdDocumentoCartera.ToString(CultureInfo.InvariantCulture)));
            }

            if (ddlDocumentoCarteraModal.Items.Count == 0)
            {
                ddlDocumentoCarteraModal.Items.Insert(0, new ListItem("-- No existen documentos de cartera disponibles --", "0"));
                if (pnlSinDocsCartera != null) pnlSinDocsCartera.Visible = true;
                if (pnlModalCartera != null) pnlModalCartera.Visible = false;
                if (pnlModalMontoInput != null) pnlModalMontoInput.Visible = false;
                if (btnAgregarDeuda != null) btnAgregarDeuda.Visible = false;
            }
            else
            {
                if (pnlSinDocsCartera != null) pnlSinDocsCartera.Visible = false;
                if (pnlModalCartera != null) pnlModalCartera.Visible = true;
                if (pnlModalMontoInput != null) pnlModalMontoInput.Visible = true;
                if (btnAgregarDeuda != null) btnAgregarDeuda.Visible = true;
                if (idDocActualEdicion > 0)
                {
                    var item = ddlDocumentoCarteraModal.Items.FindByValue(idDocActualEdicion.ToString(CultureInfo.InvariantCulture));
                    if (item != null) ddlDocumentoCarteraModal.SelectedValue = item.Value;
                }
            }

            ActualizarResumenCarteraModal(dto, indiceEditar < 0);
        }

        private void ActualizarResumenCarteraModal(NotasNegociacionesService.NotaNegociacionDto dto, bool prellenarMonto)
        {
            int idDocSel;
            int.TryParse(ddlDocumentoCarteraModal.SelectedValue, out idDocSel);
            if (idDocSel <= 0 || dto == null)
            {
                lblModalCarteraServicio.Text = "—";
                lblModalCarteraDocumento.Text = "—";
                lblModalCarteraPeriodo.Text = "—";
                if (lblModalCarteraFecha != null) lblModalCarteraFecha.Text = "—";
                if (lblModalCarteraOriginal != null) lblModalCarteraOriginal.Text = "$ 0.00";
                if (lblModalCarteraPagado != null) lblModalCarteraPagado.Text = "$ 0.00";
                lblModalCarteraSaldoMax.Text = "$ 0.00";
                if (hfModalSaldoSnapshot != null) hfModalSaldoSnapshot.Value = "0";
                lblHintMontoModal.Text = "No hay documento de cartera seleccionado.";
                return;
            }

            var disponibles = NotasNegociacionesService.ObtenerDocumentosCarteraDisponibles(dto.ClienteId, dto.VentaId);
            var doc = disponibles.FirstOrDefault(d => d.IdDocumentoCartera == idDocSel);
            if (doc == null)
            {
                lblModalCarteraServicio.Text = "—";
                lblModalCarteraDocumento.Text = "—";
                lblModalCarteraPeriodo.Text = "—";
                if (lblModalCarteraFecha != null) lblModalCarteraFecha.Text = "—";
                if (lblModalCarteraOriginal != null) lblModalCarteraOriginal.Text = "$ 0.00";
                if (lblModalCarteraPagado != null) lblModalCarteraPagado.Text = "$ 0.00";
                lblModalCarteraSaldoMax.Text = "$ 0.00";
                if (hfModalSaldoSnapshot != null) hfModalSaldoSnapshot.Value = "0";
                lblHintMontoModal.Text = "El documento seleccionado ya no está disponible en cartera.";
                return;
            }

            lblModalCarteraServicio.Text = Server.HtmlEncode(doc.Servicio);
            lblModalCarteraDocumento.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(doc.NumeroDocumento) ? "—" : doc.NumeroDocumento);
            lblModalCarteraPeriodo.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(doc.Periodo) ? "—" : doc.Periodo);
            if (lblModalCarteraFecha != null)
                lblModalCarteraFecha.Text = doc.FechaEmision.HasValue ? doc.FechaEmision.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "—";
            if (lblModalCarteraOriginal != null)
                lblModalCarteraOriginal.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(doc.MontoOriginal));
            if (lblModalCarteraPagado != null)
                lblModalCarteraPagado.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(doc.MontoPagado));
            lblModalCarteraSaldoMax.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(doc.SaldoPendiente));
            if (hfModalSaldoSnapshot != null)
                hfModalSaldoSnapshot.Value = doc.SaldoPendiente.ToString("0.00", CultureInfo.InvariantCulture);
            lblHintMontoModal.Text = string.Format(CultureInfo.InvariantCulture,
                "Ingrese un monto mayor a $ 0.00 y hasta $ {0:N2} (saldo pendiente en cartera).", doc.SaldoPendiente);
            if (prellenarMonto)
                txtMontoNuevaDeuda.Text = doc.SaldoPendiente.ToString("0.00", CultureInfo.InvariantCulture);
        }

        protected void btnAbrirModalAgregarDeuda_Click(object sender, EventArgs e)
        {
            try
            {
                if (!EstaAutorizadoEdicion())
                    throw new UnauthorizedAccessException("No tiene autorización para agregar deudas.");
                var dto = ObtenerTramiteActualDesdeVista();
                if (EstaLiquidacionBloqueada(dto))
                    throw new InvalidOperationException("La liquidación está enviada a Comercial, bloqueada o finalizada y no permite agregar deudas.");

                hfIndiceDeudaEditar.Value = "-1";
                hfModalIdDocOriginal.Value = "0";
                pnlErrorModalDeuda.Visible = false;
                lblTituloSeccionDeuda.Text = "Agregar deuda de cartera a la liquidación";
                btnAgregarDeuda.Text = "Incorporar a liquidación";
                txtMontoNuevaDeuda.Text = string.Empty;
                txtDetalleNuevaDeuda.Text = string.Empty;

                pnlModoOrigenDeuda.Visible = false;
                pnlModalManual.Visible = false;
                ddlDocumentoCarteraModal.Enabled = true;

                PoblarSelectorDocumentosCartera(dto, 0, -1);
                pnlModalDeuda.Visible = true;
                upLiquidaciones.Update();
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
                upLiquidaciones.Update();
            }
        }

        protected void ddlModoOrigenDeuda_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                var dto = ObtenerTramiteActualDesdeVista();
                if (dto.AplicaFlujoPostLiquidacion)
                {
                    ddlModoOrigenDeuda.SelectedValue = "CARTERA";
                    pnlModalCartera.Visible = true;
                    pnlModalManual.Visible = false;
                    MostrarErrorEnModalDeuda("En liquidaciones con flujo post-liquidación (66/67/68/69) solo se permiten documentos reales de cartera (CobranzaDocumento).");
                    return;
                }

                pnlErrorModalDeuda.Visible = false;
                bool esManual = string.Equals(ddlModoOrigenDeuda.SelectedValue, "MANUAL", StringComparison.OrdinalIgnoreCase);
                pnlModalCartera.Visible = !esManual;
                pnlModalManual.Visible = esManual;
                if (esManual)
                {
                    lblHintMontoModal.Text = "Ingrese el importe positivo de la deuda manual (máximo 2 decimales).";
                    txtMontoNuevaDeuda.Text = string.Empty;
                }
                else
                {
                    PoblarSelectorDocumentosCartera(dto, 0, -1);
                }
                upLiquidaciones.Update();
            }
            catch (Exception ex)
            {
                MostrarErrorEnModalDeuda(ex.Message);
            }
        }

        protected void ddlDocumentoCarteraModal_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                var dto = ObtenerTramiteActualDesdeVista();
                pnlErrorModalDeuda.Visible = false;
                ActualizarResumenCarteraModal(dto, true);
                upLiquidaciones.Update();
            }
            catch (Exception ex)
            {
                MostrarErrorEnModalDeuda(ex.Message);
            }
        }

        protected void btnAgregarDeuda_Click(object sender, EventArgs e)
        {
            try
            {
                if (!EstaAutorizadoEdicion())
                    throw new UnauthorizedAccessException("No tiene autorización para modificar deudas de esta liquidación.");

                var dto = ObtenerTramiteActualDesdeVista();
                bool bloqueada = EstaLiquidacionBloqueada(dto);
                if (bloqueada)
                    throw new InvalidOperationException("La liquidación está enviada a Comercial, bloqueada, aceptada, compensada o finalizada y no admite modificaciones.");

                var deudas = ObtenerListaDeudas();
                int editIndex;
                bool esEdicion = int.TryParse(hfIndiceDeudaEditar.Value, out editIndex) && editIndex >= 0 && editIndex < deudas.Count;
                if (!esEdicion) editIndex = -1;

                int idDocOriginal = 0;
                if (esEdicion) idDocOriginal = deudas[editIndex].IdDocumentoCartera;

                decimal monto = ParseDecimal(txtMontoNuevaDeuda.Text);

                int idDocSel;
                if (!int.TryParse(ddlDocumentoCarteraModal.SelectedValue, out idDocSel) || idDocSel <= 0)
                    throw new InvalidOperationException("Seleccione un documento real de cartera (CobranzaDocumento) válido.");

                if (esEdicion && idDocOriginal > 0 && idDocSel != idDocOriginal)
                    throw new InvalidOperationException("No está permitido cambiar la identidad del documento de cartera en edición.");

                var disponibles = NotasNegociacionesService.ObtenerDocumentosCarteraDisponibles(dto.ClienteId, dto.VentaId);
                var docReal = disponibles.FirstOrDefault(d => d.IdDocumentoCartera == idDocSel);
                if (docReal == null)
                    throw new InvalidOperationException("El documento seleccionado no pertenece al cliente, está saldado o corresponde al servicio principal del trámite.");

                decimal saldoSnap = ParseDecimal(hfModalSaldoSnapshot != null ? hfModalSaldoSnapshot.Value : "0");
                if (saldoSnap > 0m && docReal.SaldoPendiente != saldoSnap)
                    throw new InvalidOperationException("El saldo del documento en Cartera cambió desde que lo seleccionó ($ " + saldoSnap.ToString("N2", CultureInfo.InvariantCulture) + " -> $ " + docReal.SaldoPendiente.ToString("N2", CultureInfo.InvariantCulture) + "). Actualice la información antes de continuar.");

                var candidato = new DeudaCarteraItem
                {
                    IdDocumentoCartera = docReal.IdDocumentoCartera,
                    Servicio = docReal.Servicio,
                    NumeroDocumento = docReal.NumeroDocumento,
                    Monto = monto
                };

                NotasNegociacionesService.ValidarOperacionDeudaLiquidacion(dto, deudas, candidato, editIndex, docReal.SaldoPendiente, bloqueada);

                if (esEdicion)
                {
                    deudas[editIndex] = candidato;
                    lblDetalleMensaje.Text = "✓ Deuda actualizada correctamente en la liquidación (recuerde guardar los cambios).";
                }
                else
                {
                    deudas.Add(candidato);
                    lblDetalleMensaje.Text = "✓ Deuda agregada correctamente a la liquidación (recuerde guardar los cambios).";
                }
                lblDetalleMensaje.Style["color"] = "#059669";

                ViewState["DeudasCartera"] = deudas;
                hfIndiceDeudaEditar.Value = "-1";
                hfModalIdDocOriginal.Value = "0";
                pnlErrorModalDeuda.Visible = false;
                pnlModalDeuda.Visible = false;
                txtMontoNuevaDeuda.Text = string.Empty;
                txtDetalleNuevaDeuda.Text = string.Empty;

                CargarGrillaDeudas(dto);
                RefrescarDocumentoDesdeVista(deudas, true);
                upLiquidaciones.Update();
            }
            catch (Exception ex)
            {
                MostrarErrorEnModalDeuda(ex.Message);
            }
        }

        protected void btnCancelarEdicionDeuda_Click(object sender, EventArgs e)
        {
            hfIndiceDeudaEditar.Value = "-1";
            hfModalIdDocOriginal.Value = "0";
            pnlErrorModalDeuda.Visible = false;
            pnlModalDeuda.Visible = false;
            txtMontoNuevaDeuda.Text = string.Empty;
            txtDetalleNuevaDeuda.Text = string.Empty;
            if (ddlServiciosDeuda.Items.Count > 0) ddlServiciosDeuda.SelectedIndex = 0;
            upLiquidaciones.Update();
        }

        protected void gvDeudasCliente_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            try
            {
                var dto = ObtenerTramiteActualDesdeVista();
                int index;
                if (!int.TryParse(Convert.ToString(e.CommandArgument), out index)) return;

                var deudas = ObtenerListaDeudas();
                if (index < 0 || index >= deudas.Count) return;
                var item = deudas[index];

                if (e.CommandName == "ConsultarDeuda")
                {
                    var disponibles = NotasNegociacionesService.ObtenerDocumentosCarteraDisponibles(dto.ClienteId, dto.VentaId);
                    var docInfo = item.IdDocumentoCartera > 0
                        ? disponibles.FirstOrDefault(d => d.IdDocumentoCartera == item.IdDocumentoCartera)
                        : null;

                    if (lblConDocId != null) lblConDocId.Text = item.IdDocumentoCartera > 0 ? ("Cartera #" + item.IdDocumentoCartera) : "Histórico";
                    if (lblConNumero != null) lblConNumero.Text = Server.HtmlEncode(docInfo != null && !string.IsNullOrWhiteSpace(docInfo.NumeroDocumento) ? docInfo.NumeroDocumento : (string.IsNullOrWhiteSpace(item.NumeroDocumento) ? "—" : item.NumeroDocumento));
                    if (lblConServicio != null) lblConServicio.Text = Server.HtmlEncode(docInfo != null ? docInfo.Servicio : item.Servicio);
                    if (lblConFecha != null) lblConFecha.Text = docInfo != null && docInfo.FechaEmision.HasValue ? docInfo.FechaEmision.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "—";
                    if (lblConOriginal != null) lblConOriginal.Text = Server.HtmlEncode(docInfo != null ? LiquidacionClientePdfService.FormatearMoneda(docInfo.MontoOriginal) : "—");
                    if (lblConPagado != null) lblConPagado.Text = Server.HtmlEncode(docInfo != null ? LiquidacionClientePdfService.FormatearMoneda(docInfo.MontoPagado) : "—");
                    if (lblConSaldo != null) lblConSaldo.Text = Server.HtmlEncode(docInfo != null ? LiquidacionClientePdfService.FormatearMoneda(docInfo.SaldoPendiente) : "—");
                    if (lblConIncorporado != null) lblConIncorporado.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(item.Monto));
                    if (pnlModalConsultaCartera != null) pnlModalConsultaCartera.Visible = true;
                    upLiquidaciones.Update();
                    return;
                }

                if (!EstaAutorizadoEdicion() || EstaLiquidacionBloqueada(dto))
                    throw new InvalidOperationException("La liquidación está enviada a Comercial, bloqueada o finalizada y no permite modificar sus deudas.");

                if (e.CommandName == "EditarDeuda")
                {
                    hfIndiceDeudaEditar.Value = index.ToString(CultureInfo.InvariantCulture);
                    hfModalIdDocOriginal.Value = item.IdDocumentoCartera.ToString(CultureInfo.InvariantCulture);
                    pnlErrorModalDeuda.Visible = false;
                    pnlModoOrigenDeuda.Visible = false;
                    pnlModalManual.Visible = false;
                    lblTituloSeccionDeuda.Text = string.Format(CultureInfo.InvariantCulture, "Editar deuda de cartera (Fila {0})", index + 1);
                    btnAgregarDeuda.Text = "Guardar cambios";

                    ddlDocumentoCarteraModal.Enabled = item.IdDocumentoCartera <= 0;
                    PoblarSelectorDocumentosCartera(dto, item.IdDocumentoCartera, index);
                    txtMontoNuevaDeuda.Text = item.Monto.ToString("0.00", CultureInfo.InvariantCulture);
                    if (item.IdDocumentoCartera <= 0)
                    {
                        MostrarErrorEnModalDeuda("Este registro histórico no posee un documento real de Cartera; seleccione un documento vigente de CobranzaDocumento para regularizarlo o retírelo.");
                    }

                    pnlModalDeuda.Visible = true;
                    upLiquidaciones.Update();
                }
                else if (e.CommandName == "SolicitarRetiroDeuda")
                {
                    hfIndiceRetiroDeuda.Value = index.ToString(CultureInfo.InvariantCulture);
                    var disponibles = NotasNegociacionesService.ObtenerDocumentosCarteraDisponibles(dto.ClienteId, dto.VentaId);
                    var docInfo = item.IdDocumentoCartera > 0
                        ? disponibles.FirstOrDefault(d => d.IdDocumentoCartera == item.IdDocumentoCartera)
                        : null;

                    lblRetiroServicio.Text = Server.HtmlEncode(docInfo != null ? docInfo.Servicio : item.Servicio);
                    lblRetiroDocumento.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(item.NumeroDocumento) ? "—" : item.NumeroDocumento);
                    lblRetiroPeriodo.Text = Server.HtmlEncode(docInfo != null && !string.IsNullOrWhiteSpace(docInfo.Periodo) ? docInfo.Periodo : "—");
                    lblRetiroMonto.Text = Server.HtmlEncode(LiquidacionClientePdfService.FormatearMoneda(item.Monto));

                    pnlModalRetiroDeuda.Visible = true;
                    upLiquidaciones.Update();
                }
            }
            catch (Exception ex)
            {
                lblDetalleMensaje.Text = "⚠ " + ex.Message;
                lblDetalleMensaje.Style["color"] = "#dc2626";
                MostrarMensaje(ex.Message, false);
                upLiquidaciones.Update();
            }
        }

        protected void btnCerrarConsultaCartera_Click(object sender, EventArgs e)
        {
            if (pnlModalConsultaCartera != null) pnlModalConsultaCartera.Visible = false;
            upLiquidaciones.Update();
        }

        protected void btnCancelarRetiroDeuda_Click(object sender, EventArgs e)
        {
            hfIndiceRetiroDeuda.Value = "-1";
            pnlModalRetiroDeuda.Visible = false;
            upLiquidaciones.Update();
        }

        protected void btnConfirmarRetiroDeuda_Click(object sender, EventArgs e)
        {
            try
            {
                var dto = ObtenerTramiteActualDesdeVista();
                if (EstaLiquidacionBloqueada(dto))
                    throw new InvalidOperationException("La liquidación está bloqueada o finalizada y no permite retirar deudas.");

                int index;
                if (!int.TryParse(hfIndiceRetiroDeuda.Value, out index))
                {
                    pnlModalRetiroDeuda.Visible = false;
                    return;
                }

                var deudas = ObtenerListaDeudas();
                if (index >= 0 && index < deudas.Count)
                {
                    string servicioRetirado = deudas[index].Servicio;
                    deudas.RemoveAt(index);
                    ViewState["DeudasCartera"] = deudas;

                    int editIndex;
                    if (int.TryParse(hfIndiceDeudaEditar.Value, out editIndex) && editIndex == index)
                        btnCancelarEdicionDeuda_Click(this, EventArgs.Empty);

                    lblDetalleMensaje.Text = "✓ Se retiró '" + servicioRetirado + "' de esta liquidación (recuerde guardar los cambios).";
                    lblDetalleMensaje.Style["color"] = "#059669";

                    CargarGrillaDeudas(dto);
                    RefrescarDocumentoDesdeVista(deudas, true);
                }

                hfIndiceRetiroDeuda.Value = "-1";
                pnlModalRetiroDeuda.Visible = false;
                upLiquidaciones.Update();
            }
            catch (Exception ex)
            {
                pnlModalRetiroDeuda.Visible = false;
                MostrarMensaje(ex.Message, false);
                upLiquidaciones.Update();
            }
        }

        protected void btnGuardarBorrador_Click(object sender, EventArgs e)
        {
            GuardarLiquidacion(preparada: false);
        }

        protected void btnGuardarLiquidacion_Click(object sender, EventArgs e)
        {
            GuardarLiquidacion(preparada: true);
        }

        private void GuardarLiquidacion(bool preparada)
        {
            int tramiteId;
            if (!int.TryParse(hfTramiteId.Value, out tramiteId) || tramiteId <= 0)
            {
                MostrarMensaje("Seleccione una liquidación válida.", false);
                return;
            }

            try
            {
                int u;
                int usuario = int.TryParse(Convert.ToString(Session["userId"]), out u) ? u : 0;
                var dto = NotasNegociacionesService.ObtenerDetalle(tramiteId);
                if (dto == null)
                {
                    MostrarMensaje("No se encontró el trámite.", false);
                    return;
                }

                // Guardar los campos editables
                dto.Banco = (txtBanco.Text ?? string.Empty).Trim().ToUpperInvariant();
                dto.TipoCuenta = (ddlTipoCuenta.SelectedValue ?? string.Empty).Trim();
                dto.NumeroCuenta = (txtNumeroCuenta.Text ?? string.Empty).Trim();
                dto.Cliente = (txtNombreCliente.Text ?? string.Empty).Trim();
                dto.Identificacion = (txtIdentificacion.Text ?? string.Empty).Trim();
                dto.Correo = (txtCorreo.Text ?? string.Empty).Trim();
                dto.Telefono = (txtCelular.Text ?? string.Empty).Trim();
                dto.DeudasCartera = ObtenerListaDeudas();
                dto.LiquidacionPreparada = preparada;
                NotasNegociacionesService.GuardarLiquidacionYPagos(dto, usuario, false);
                CargarDetalleLiquidacion(tramiteId);
                MostrarMensaje(preparada ? "Liquidación preparada. La revisión del ingreso del SRI y el pago al cliente por Contable quedan pendientes."
                    : "Borrador de liquidación guardado correctamente.",true);

                CargarGrillas();
                upLiquidaciones.Update();
            }
            catch (Exception ex)
            {
                lblDetalleMensaje.Text = "⚠ Error al guardar: " + ex.Message;
                lblDetalleMensaje.Style["color"] = "#dc2626";
                MostrarMensaje("Error al guardar liquidación: " + ex.Message, false);
                upLiquidaciones.Update();
            }
        }

        protected void btnRemitirAComercial_Click(object sender, EventArgs e)
        {
            try
            {
                int tramiteId;
                if (!int.TryParse(hfTramiteId.Value, out tramiteId) || tramiteId <= 0)
                {
                    MostrarMensaje("Seleccione una liquidación válida.", false);
                    return;
                }

                int usuario = Session["userId"] != null ? Convert.ToInt32(Session["userId"]) : 0;
                var resumen = PostLiquidacionIvaService.RemitirAComercial(tramiteId, usuario);
                CargarDetalleLiquidacion(tramiteId);
                MostrarMensaje("Liquidación v" + resumen.VersionActual + " remitida correctamente a Comercial (PDF formal generado en Cliente 360).", true);
                CargarGrillas();
                upLiquidaciones.Update();
            }
            catch (Exception ex)
            {
                lblDetalleMensaje.Text = "⚠ " + ex.Message;
                lblDetalleMensaje.Style["color"] = "#dc2626";
                MostrarMensaje(ex.Message, false);
                upLiquidaciones.Update();
            }
        }

        protected void btnCancelar_Click(object sender, EventArgs e)
        {
            pnlDetalleLiquidacion.Visible = false;
            pnlResumenSeleccionado.Visible = false;
            hfTramiteId.Value = string.Empty;
            if (ddlSelectorRapido != null && ddlSelectorRapido.Items.Count > 0)
            {
                ddlSelectorRapido.SelectedIndex = 0;
            }
            LimpiarMensaje();
            upLiquidaciones.Update();
        }

        private static decimal ParseDecimal(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return 0m;
            decimal valor;
            texto = texto.Trim().Replace("$", string.Empty).Replace(" ", string.Empty);
            if (decimal.TryParse(texto, NumberStyles.Any, CultureInfo.InvariantCulture, out valor))
                return valor;
            if (decimal.TryParse(texto, NumberStyles.Any, new CultureInfo("es-EC"), out valor))
                return valor;
            return 0m;
        }

        private void CargarControlOperativo()
        {
            var resumen = NotasNegociacionesService.ObtenerResumenControlOperativo();
            ViewState["CtrlOperativoFilas"] = resumen.Filas ?? new List<ControlOperativoFilaDto>();

            if (lblCtrlUltimaActualizacion != null)
                lblCtrlUltimaActualizacion.Text = "Actualizado: " + resumen.FechaConsulta.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

            if (lblTabControlBadge != null)
                lblTabControlBadge.Text = Math.Max(0, resumen.TotalUniverso - resumen.CantidadFinalizadas).ToString(CultureInfo.InvariantCulture);

            if (lblCtrlTotalPorTransferir != null)
                lblCtrlTotalPorTransferir.Text = "$" + resumen.TotalPorTransferirPendientes.ToString("N2", CultureInfo.InvariantCulture);

            if (lblCtrlCantListasTransferir != null)
                lblCtrlCantListasTransferir.Text = resumen.CantidadPendientesTransferencia.ToString(CultureInfo.InvariantCulture) + " liquidaciones";

            if (lblCtrlMontoEnPreparacion != null)
                lblCtrlMontoEnPreparacion.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} (${1:N2})",
                    resumen.CantidadEnPreparacionOPrevio,
                    resumen.MontoEnPreparacionOPrevio);

            if (lblCtrlTotalPorTransferirSub != null)
                lblCtrlTotalPorTransferirSub.Text = "Solo liquidaciones con saldo > 0 en etapa de pago Contabilidad (IVA) o preparadas (Renta). Excluye finalizadas.";

            if (lblCtrlTotalServicios != null)
                lblCtrlTotalServicios.Text = "$" + resumen.TotalServiciosADescontar.ToString("N2", CultureInfo.InvariantCulture);

            if (lblCtrlTotalServiciosSub != null)
                lblCtrlTotalServiciosSub.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} liquidaciones no finalizadas (sin duplicar servicio principal)",
                    resumen.CantidadUniversoServicios);

            if (lblCtrlServicioPrincipal != null)
                lblCtrlServicioPrincipal.Text = "$" + resumen.TotalServicioPrincipal.ToString("N2", CultureInfo.InvariantCulture);

            if (lblCtrlOtrasDeudas != null)
                lblCtrlOtrasDeudas.Text = "$" + resumen.TotalOtrasDeudasCartera.ToString("N2", CultureInfo.InvariantCulture);

            if (lblCtrlMontoSriPrincipal != null)
                lblCtrlMontoSriPrincipal.Text = "N/D — Ver desglose real";

            if (lblCtrlMontoSriSub != null)
                lblCtrlMontoSriSub.Text = "El CRM separa resoluciones validadas de reclamos sin validar; no se mezclan universos.";

            if (lblCtrlSriValidadasPend != null)
                lblCtrlSriValidadasPend.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} (${1:N2})",
                    resumen.CantidadResolucionesValidadasPendientes,
                    resumen.MontoSriResolucionesValidadasPendientes);

            if (lblCtrlSriSinValidarSol != null)
                lblCtrlSriSinValidarSol.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} (${1:N2})",
                    resumen.CantidadTramitesSinResolucionValidada,
                    resumen.MontoSolicitadoSinResolucionValidada);

            EnlazarGrillaControlOperativo(false);
        }

        private void EnlazarGrillaControlOperativo(bool reiniciarPagina)
        {
            if (gvControlOperativo == null) return;

            var filas = ViewState["CtrlOperativoFilas"] as List<ControlOperativoFilaDto>;
            if (filas == null)
            {
                var resumen = NotasNegociacionesService.ObtenerResumenControlOperativo();
                filas = resumen.Filas ?? new List<ControlOperativoFilaDto>();
                ViewState["CtrlOperativoFilas"] = filas;
            }

            string sortExpr = Convert.ToString(ViewState["CtrlSortExpr"]);
            bool sortDesc = ViewState["CtrlSortDesc"] is bool && (bool)ViewState["CtrlSortDesc"];
            string texto = txtCtrlBuscar != null ? txtCtrlBuscar.Text : string.Empty;
            string estado = ddlCtrlEstado != null ? ddlCtrlEstado.SelectedValue : "TODOS";

            var filtradas = NotasNegociacionesService.FiltrarYOrdenarControlOperativo(filas, texto, estado, sortExpr, sortDesc);

            if (reiniciarPagina)
                gvControlOperativo.PageIndex = 0;

            int totalPages = filtradas.Count == 0 ? 1 : ((filtradas.Count - 1) / gvControlOperativo.PageSize) + 1;
            if (gvControlOperativo.PageIndex >= totalPages)
                gvControlOperativo.PageIndex = Math.Max(0, totalPages - 1);

            gvControlOperativo.DataSource = filtradas;
            gvControlOperativo.DataBind();

            if (lblCtrlConteoFiltrado != null)
                lblCtrlConteoFiltrado.Text = filtradas.Count.ToString(CultureInfo.InvariantCulture);
        }

        protected string ObtenerCssSituacionBandeja(object situacionObj)
        {
            string sit = Convert.ToString(situacionObj).Trim().ToUpperInvariant();
            switch (sit)
            {
                case "FINALIZADA": return "nn-badge nn-badge-ok";
                case "DEVUELTA_COBRANZAS": return "nn-badge nn-badge-danger";
                case "ENVIADA_COMERCIAL":
                case "EN_PROCESO_POST":
                case "LISTA_REMITIR": return "nn-badge nn-badge-info";
                default: return "nn-badge nn-badge-pending";
            }
        }

        protected string ObtenerCssBadgeControlOperativo(ControlOperativoFilaDto fila)
        {
            if (fila == null) return "nn-badge nn-badge-pending";
            if (string.Equals(fila.EstadoGeneral, "FINALIZADA", StringComparison.OrdinalIgnoreCase))
                return "nn-badge nn-badge-ok";
            if (fila.TieneNovedadReal)
                return "nn-badge nn-badge-danger";
            if (fila.ListaParaTransferencia
                || (!string.IsNullOrWhiteSpace(fila.EstadoLiquidacionIva)
                    && !string.Equals(fila.EstadoLiquidacionIva, PostLiquidacionIvaEstados.LiqPreparada, StringComparison.OrdinalIgnoreCase)))
                return "nn-badge nn-badge-info";
            return "nn-badge nn-badge-pending";
        }

        protected void btnCtrlActualizar_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "control";
            CargarControlOperativo();
            upLiquidaciones.Update();
        }

        protected void btnCtrlFiltrar_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "control";
            EnlazarGrillaControlOperativo(true);
            upLiquidaciones.Update();
        }

        protected void btnCtrlLimpiar_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "control";
            if (txtCtrlBuscar != null) txtCtrlBuscar.Text = string.Empty;
            if (ddlCtrlEstado != null && ddlCtrlEstado.Items.Count > 0) ddlCtrlEstado.SelectedIndex = 0;
            EnlazarGrillaControlOperativo(true);
            upLiquidaciones.Update();
        }

        protected void gvControlOperativo_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            hfTabActiva.Value = "control";
            gvControlOperativo.PageIndex = e.NewPageIndex;
            EnlazarGrillaControlOperativo(false);
            upLiquidaciones.Update();
        }

        protected void gvControlOperativo_Sorting(object sender, GridViewSortEventArgs e)
        {
            hfTabActiva.Value = "control";
            string exprActual = Convert.ToString(ViewState["CtrlSortExpr"]);
            bool descActual = ViewState["CtrlSortDesc"] is bool && (bool)ViewState["CtrlSortDesc"];
            if (string.Equals(exprActual, e.SortExpression, StringComparison.OrdinalIgnoreCase))
                descActual = !descActual;
            else
                descActual = false;

            ViewState["CtrlSortExpr"] = e.SortExpression;
            ViewState["CtrlSortDesc"] = descActual;
            EnlazarGrillaControlOperativo(true);
            upLiquidaciones.Update();
        }

        protected void gvControlOperativo_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int tramiteId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out tramiteId) || tramiteId <= 0)
                return;

            if (e.CommandName == "IrALiquidacion")
            {
                hfTabActiva.Value = "emision";
                pnlModalSeguimientoControl.Visible = false;
                CargarDetalleLiquidacion(tramiteId);
                return;
            }

            if (e.CommandName == "VerSeguimiento")
            {
                hfTabActiva.Value = "control";
                var filas = ViewState["CtrlOperativoFilas"] as List<ControlOperativoFilaDto>;
                var fila = filas == null ? null : filas.FirstOrDefault(x => x != null && x.TramiteId == tramiteId);
                if (fila == null)
                {
                    var resumen = NotasNegociacionesService.ObtenerResumenControlOperativo();
                    ViewState["CtrlOperativoFilas"] = resumen.Filas ?? new List<ControlOperativoFilaDto>();
                    fila = (resumen.Filas ?? new List<ControlOperativoFilaDto>()).FirstOrDefault(x => x != null && x.TramiteId == tramiteId);
                }

                if (fila == null)
                {
                    MostrarMensaje("No se encontró información de seguimiento para el trámite seleccionado.", false);
                    upLiquidaciones.Update();
                    return;
                }

                hfSegTramiteId.Value = fila.TramiteId.ToString(CultureInfo.InvariantCulture);
                lblSegCliente.Text = Server.HtmlEncode(string.Format(CultureInfo.InvariantCulture, "[{0}] {1}", fila.CodigoCliente, fila.Cliente));
                lblSegNumeroLiq.Text = Server.HtmlEncode(string.Format(CultureInfo.InvariantCulture, "{0} ({1})", fila.NumeroLiquidacion, fila.TipoTramite));
                lblSegEstadoGeneral.Text = Server.HtmlEncode(fila.EstadoGeneral);
                lblSegEstadoOperativo.Text = Server.HtmlEncode(fila.EstadoOperativoEtiqueta);

                bool tieneFlujoIva = !string.IsNullOrWhiteSpace(fila.EstadoLiquidacionIva)
                    || !string.IsNullOrWhiteSpace(fila.EstadoCompensacion)
                    || !string.IsNullOrWhiteSpace(fila.EstadoContabilidad);
                pnlSegFlujoIva.Visible = tieneFlujoIva;
                if (tieneFlujoIva)
                {
                    lblSegEstadoLiqIva.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(fila.EstadoLiquidacionIva) ? "—" : fila.EstadoLiquidacionIva);
                    lblSegEstadoComp.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(fila.EstadoCompensacion) ? "—" : fila.EstadoCompensacion);
                    lblSegEstadoConta.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(fila.EstadoContabilidad) ? "Pendiente de pase a Contabilidad" : fila.EstadoContabilidad);
                }

                pnlSegDetalleNovedad.Visible = !string.IsNullOrWhiteSpace(fila.DetalleNovedad);
                lblSegDetalleNovedad.Text = Server.HtmlEncode(fila.DetalleNovedad ?? string.Empty);

                lblSegNotaArea.Text = fila.EsLiquidacionIva
                    ? "Consulta informativa: el avance comercial, autorización de cruce y cierre por transferencia en IVA 66/67 corresponde únicamente a los módulos autorizados de Comercial y Contabilidad."
                    : "Consulta informativa: los cambios o preparación de esta liquidación se gestionan desde la pestaña de Emisión según permisos vigentes.";

                pnlModalSeguimientoControl.Visible = true;
                upLiquidaciones.Update();
            }
        }

        protected void btnCerrarSeguimientoControl_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "control";
            pnlModalSeguimientoControl.Visible = false;
            upLiquidaciones.Update();
        }

        protected void btnSegAbrirLiquidacion_Click(object sender, EventArgs e)
        {
            pnlModalSeguimientoControl.Visible = false;
            int tramiteId;
            if (int.TryParse(hfSegTramiteId.Value, out tramiteId) && tramiteId > 0)
            {
                hfTabActiva.Value = "emision";
                CargarDetalleLiquidacion(tramiteId);
            }
            else
            {
                upLiquidaciones.Update();
            }
        }
    }
}
