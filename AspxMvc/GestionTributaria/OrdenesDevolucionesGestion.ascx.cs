using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class OrdenesDevolucionesGestion : UserControl
    {
        public string Bandeja { get; set; }
        public string Area { get; set; }
        protected Label lblTitulo, lblMensaje, lblMensajeModal, lblCaso, lblContacto, lblImporteVenta, lblImporte, lblMensajeExpediente, lblAceptacionReclamo, lblPagoRegistrado, lblSaldoPendiente,
            lblDestinoCalculado, lblValorRecuperableCalcTitulo, lblEstadoOrigenValorCalc, lblErrorLectorDoc, lblResumenLectorDoc, lblAdvertenciasLectorDoc,
            lblPrecioCalc, lblValorIvaCalc, lblTotalCalc, lblSaldoCalc, lblEstadoTasaCalc,
            lblRoRecuperable, lblRoTasa, lblRoHonorariosBase, lblRoDetalleAjustes, lblRoTotalServicio, lblSaldoDisponiblePago,
            lblPropuestaEstado, lblPropuestaCliente360, lblPropuestaCliente, lblPropuestaServicio, lblPropuestaFecha, lblPropuestaVigencia, lblPropuestaFirma, lblPropuestaError,
            lblResumenOrdenes, lblPiePaginacion, lblResumenLiqIva, lblPiePaginacionLiqIva;
        protected TextBox txtFiltro, txtFiltroLiqIva, txtImporte, txtObservacion, txtNumero, txtMotivoRechazo, txtMotivoRecalculo,
            txtValorRecuperableCalc, txtValorConfirmarLectorDoc, txtTasaCalc, txtDescuentoCalc, txtCargoExtraCalc,
            txtMontoPago, txtFechaPago, txtReferenciaPago, txtObservacionPago;
        protected GridView gvOrdenes, gvHistorial, gvExpediente, gvComprobantesLectorDoc, gvLiqIvaComercial, gvHistorialLiqIva;
        protected Panel pnlContenido, pnlModal, pnlImporte, pnlPreanalisis, pnlPeriodoPreanalisis, pnlDecision, pnlObservaciones, pnlTramite, pnlDestino, pnlExpediente, pnlRechazoMotivo, pnlVisorModal, pnlResumenPago, pnlCargaDocumentoExpediente,
            pnlCuadroCalculo, pnlLectorDocIva, pnlResultadoLectorDoc, pnlTasa9ColaboradorCalc, pnlResumenCalculoReadOnly, pnlRegistroPagoCliente, pnlMotivoRecalculo, pnlPropuestaComercial,
            pnlLiquidacionesIvaComercial, pnlAlertaEsquemaLiqIva, pnlModalLiqIva, pnlAccionEnviarLiqCliente, pnlAccionDevolverCobranzas, pnlAccionAceptacionCruce,
            pnlFiltroEtapa, pnlFiltroPago;
        protected HiddenField hfVenta, hfDocRechazoId, hfPagoToken, hfFlujoLiqId;
        protected DropDownList ddlDecision, ddlTipoDocumento, ddlIvaCalc, ddlColaboradorTasa9Calc, ddlMetodoPago, ddlAnioDesdePre, ddlMesDesdePre, ddlAnioHastaPre, ddlMesHastaPre, ddlFiltroLiqIva,
            ddlFiltroServicio, ddlFiltroEtapa, ddlFiltroPago, ddlPageSizeOrdenes, ddlPageSizeLiqIva;
        protected FileUpload archivo, fuDocumentoExpediente, fuComprobanteSri, fuComprobantePago, fuLectorDocIva, fuRespaldoAceptacionLiq;
        protected HyperLink lnkEvidencia, lnkHistorial, lnkCartera, lnkLiquidacion, lnkDescargarPropuesta360, hlComercialPdfVer, hlComercialPdfDescargar;
        protected CheckBox chkEnLinea, chkSolicitarTasa9Calc;
        protected Button btnGuardar, btnDevolver, btnRecalculo, btnGuardarCalculo, btnAplicarTasa9Calc, btnAnalizarLectorDoc, btnConfirmarLectorDoc, btnCancelarLectorDoc, btnCobranza, btnAnalisis, btnSeguimiento, btnSubirDocumento, btnConfirmarRechazo, btnCancelarRechazo, btnCerrarVisor,
            btnGenerarPropuesta, btnConfirmarGuardarPropuesta, btnConfirmarGuardarVisor, btnVerPropuesta360, btnRegenerarPropuesta, btnReintentarPropuesta,
            btnRefrescarLiqIva, btnCerrarModalLiqIva, btnEnviarLiqCliente, btnDevolverLiqCobranzas, btnRegistrarAceptacionLiq, btnAutorizarCruceLiq,
            btnBuscarOrdenes, btnLimpiarFiltros, btnBuscarLiqIva, btnLimpiarLiqIva;
        protected Label lblLiqIvaTitulo, lblLiqIvaResumen, lblMsgModalLiqIva;
        protected TextBox txtCorreoLiqCliente, txtCorreoLiqCc, txtAsuntoLiqCliente, txtCuerpoLiqCliente, txtMotivoDevLiq, txtObsAceptacionLiq;
        protected HtmlIframe ifrVisor;
        protected Panel pnlAccesoAnalisisRentaOrden;
        protected Literal litResumenRentaOrden;
        protected Button btnDescargarInformeRentaOrden;
        protected Label lblSinInformeRentaOrden;
        private int Usuario { get { int id; return int.TryParse(Convert.ToString(Session["userId"]), out id) ? id : 0; } }

        protected string TituloGestion
        {
            get
            {
                switch (Bandeja)
                {
                    case "ANALISIS": return "Preparar preanálisis";
                    case "DEVUELTAS": return "Registrar respuesta del cliente";
                    case "ACEPTADAS": return "Trámite SRI";
                    case "COBRANZA": return "Revisar pagos de la orden";
                    default: return "Gestión de la orden";
                }
            }
        }

        protected string AyudaGestion
        {
            get
            {
                switch (Bandeja)
                {
                    case "ANALISIS": return "Ingresa el valor recuperable y revisa el destino antes de enviar el preanálisis.";
                    case "DEVUELTAS": return "Revisa los honorarios y guarda la respuesta del cliente a la propuesta.";
                    case "ACEPTADAS": return pnlTramite.Visible
                        ? "Registra el número de trámite y adjunta el comprobante del SRI para enviarlo a Seguimiento."
                        : "Consulta los datos de la orden y las acciones disponibles.";
                    case "COBRANZA": return "Revisa los pagos registrados y el saldo antes de enviar la orden a Análisis.";
                    default: return string.Empty;
                }
            }
        }

        public bool PuedeValidar
        {
            get
            {
                try
                {
                    return DevolucionDocumentalService.EsPerfilAutorizadoValidacion(PerfilUsuario);
                }
                catch
                {
                    return false;
                }
            }
        }

        private int PerfilUsuario
        {
            get
            {
                int perfil;
                if (int.TryParse(Convert.ToString(Session["userRole"]), out perfil)) return perfil;
                if (int.TryParse(Convert.ToString(Session["perfil"]), out perfil)) return perfil;
                if (int.TryParse(Convert.ToString(Session["tipouser"]), out perfil)) return perfil;
                return OrdenesDevolucionesGestionService.Perfil(Usuario);
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Usuario <= 0) { Visible = false; return; }
            if (string.IsNullOrEmpty(Bandeja)) Bandeja = "DEVUELTAS";
            if (string.IsNullOrEmpty(Area)) Area = "COMERCIAL";
            if (Bandeja == "ACEPTADAS"
                && (!OrdenesDevolucionesGestionService.EsModuloAnalisis(Convert.ToString(Session["modulo"]))
                    || !OrdenesDevolucionesGestionService.PerfilDelArea(PerfilUsuario, "ANALISIS")))
                throw new System.Web.HttpException(403, "Órdenes Aceptadas está disponible en el módulo de Análisis.");
            lblTitulo.Text = Bandeja == "ANALISIS" ? "Órdenes en Análisis — Preanálisis"
                : Bandeja == "ACEPTADAS" ? "Órdenes Aceptadas" : Bandeja == "COBRANZA" ? "Órdenes en Cobranza" : "Órdenes Devueltas";
            var manager = ScriptManager.GetCurrent(Page);
            if (manager != null)
            {
                foreach (var boton in new[] { btnGuardar, btnDevolver, btnRecalculo, btnGuardarCalculo, btnAplicarTasa9Calc, btnAnalizarLectorDoc, btnConfirmarLectorDoc, btnCancelarLectorDoc, btnCobranza, btnAnalisis, btnSeguimiento, btnSubirDocumento, btnConfirmarRechazo, btnCancelarRechazo, btnCerrarVisor, btnGenerarPropuesta, btnConfirmarGuardarPropuesta, btnConfirmarGuardarVisor, btnVerPropuesta360, btnRegenerarPropuesta, btnReintentarPropuesta,
                    btnRefrescarLiqIva, btnCerrarModalLiqIva, btnEnviarLiqCliente, btnDevolverLiqCobranzas, btnRegistrarAceptacionLiq, btnAutorizarCruceLiq, btnDescargarInformeRentaOrden })
                {
                    if (boton != null) manager.RegisterPostBackControl(boton);
                }
            }
            bool esDevueltas = Bandeja == "DEVUELTAS";
            if (gvOrdenes.Columns.Count > 6)
            {
                gvOrdenes.Columns[4].Visible = !esDevueltas;
                gvOrdenes.Columns[5].Visible = !esDevueltas;
                gvOrdenes.Columns[6].Visible = esDevueltas;
            }
            if (txtFiltro != null && btnBuscarOrdenes != null)
                txtFiltro.Attributes["data-filtro-boton"] = btnBuscarOrdenes.ClientID;
            if (txtFiltroLiqIva != null && btnBuscarLiqIva != null)
                txtFiltroLiqIva.Attributes["data-filtro-boton"] = btnBuscarLiqIva.ClientID;
            if (!Page.IsPostBack)
            {
                ConfigurarFiltrosBandeja();
                Cargar();
                string confirmacion = Convert.ToString(Session["od_mensaje"]);
                if (!string.IsNullOrWhiteSpace(confirmacion))
                {
                    Session.Remove("od_mensaje");
                    if (lblMensaje != null && string.IsNullOrWhiteSpace(lblMensaje.Text))
                        MostrarMensajePagina(confirmacion, true);
                }
            }
        }

        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);
            if (Page.IsPostBack)
                ScriptManager.RegisterStartupScript(this, GetType(), "ordenesGestionRespuesta",
                    "if(window.AppGlobalLoader){window.AppGlobalLoader.hide();}", true);
        }

        protected void Buscar(object sender, EventArgs e) { gvOrdenes.PageIndex = 0; Cargar(); }
        protected void LimpiarFiltros(object sender, EventArgs e)
        {
            if (txtFiltro != null) txtFiltro.Text = string.Empty;
            if (ddlFiltroServicio != null && ddlFiltroServicio.Items.Count > 0) ddlFiltroServicio.SelectedIndex = 0;
            if (ddlFiltroEtapa != null && ddlFiltroEtapa.Items.Count > 0) ddlFiltroEtapa.SelectedIndex = 0;
            if (ddlFiltroPago != null && ddlFiltroPago.Items.Count > 0) ddlFiltroPago.SelectedIndex = 0;
            gvOrdenes.PageIndex = 0;
            Cargar();
        }
        protected void CambiarTamanoPagina(object sender, EventArgs e)
        {
            int size;
            if (ddlPageSizeOrdenes != null && int.TryParse(ddlPageSizeOrdenes.SelectedValue, out size) && size > 0)
                gvOrdenes.PageSize = size;
            gvOrdenes.PageIndex = 0;
            Cargar();
        }
        protected void Paginar(object sender, GridViewPageEventArgs e) { gvOrdenes.PageIndex = e.NewPageIndex; Cargar(); }
        protected void Cerrar(object sender, EventArgs e) { pnlModal.Visible = false; pnlVisorModal.Visible = false; MostrarMensajeModal("", false); Cargar(); }
        protected void Devolver(object sender, EventArgs e) { Ejecutar(sender, e); }
        protected void btnSeguimiento_Click(object sender, EventArgs e) { Ejecutar(btnSeguimiento, e); }

        private void ConfigurarFiltrosBandeja()
        {
            if (ddlFiltroServicio != null && ddlFiltroServicio.Items.Count == 0)
                ddlFiltroServicio.Items.Add(new ListItem("Todos los servicios", string.Empty));

            if (ddlFiltroEtapa != null)
            {
                ddlFiltroEtapa.Items.Clear();
                ddlFiltroEtapa.Items.Add(new ListItem("Todos los estados", string.Empty));
                if (Bandeja == "DEVUELTAS")
                {
                    ddlFiltroEtapa.Items.Add(new ListItem("Pendiente de aceptación", "PENDIENTE_ACEPTACION"));
                    ddlFiltroEtapa.Items.Add(new ListItem("Aceptada", "ACEPTADA"));
                    ddlFiltroEtapa.Items.Add(new ListItem("Rechazada", "RECHAZADA"));
                }
                else if (Bandeja == "ACEPTADAS")
                {
                    ddlFiltroEtapa.Items.Add(new ListItem("En procesamiento", "ORDENES_ACEPTADAS"));
                    ddlFiltroEtapa.Items.Add(new ListItem("En seguimiento", "EN_SEGUIMIENTO"));
                }
            }

            if (pnlFiltroEtapa != null) pnlFiltroEtapa.Visible = Bandeja == "DEVUELTAS" || Bandeja == "ACEPTADAS";
            if (pnlFiltroPago != null) pnlFiltroPago.Visible = Bandeja == "DEVUELTAS" || Bandeja == "COBRANZA";
        }

        private void PoblarServiciosFiltro(DataTable datos)
        {
            if (ddlFiltroServicio == null || datos == null) return;
            string seleccionActual = ddlFiltroServicio.SelectedValue;
            var servicios = datos.AsEnumerable()
                .Select(r => new
                {
                    Id = Convert.ToString(r["ServicioId"]),
                    Nombre = Convert.ToString(r["Servicio"])
                })
                .Where(x => !string.IsNullOrWhiteSpace(x.Id) && !string.IsNullOrWhiteSpace(x.Nombre))
                .GroupBy(x => x.Id)
                .Select(g => g.First())
                .OrderBy(x => x.Nombre, StringComparer.OrdinalIgnoreCase)
                .ToList();

            ddlFiltroServicio.Items.Clear();
            ddlFiltroServicio.Items.Add(new ListItem("Todos los servicios", string.Empty));
            foreach (var item in servicios)
                ddlFiltroServicio.Items.Add(new ListItem(item.Nombre, item.Id));

            ListItem encontrado = ddlFiltroServicio.Items.FindByValue(seleccionActual);
            if (encontrado != null) encontrado.Selected = true;
        }

        private static string FormatearResumenConteo(int total, string singular, string plural)
        {
            return total.ToString(CultureInfo.InvariantCulture) + " " + (total == 1 ? singular : plural);
        }

        private static void EnlazarGridPaginado(GridView grid, DataTable datos, Label lblConteo, Label lblPie, string singular, string plural)
        {
            int total = datos != null ? datos.Rows.Count : 0;
            int pageSize = grid.PageSize > 0 ? grid.PageSize : 10;
            int maxPage = total > 0 ? (total - 1) / pageSize : 0;
            if (grid.PageIndex > maxPage) grid.PageIndex = maxPage;

            grid.DataSource = datos;
            grid.DataBind();

            if (lblConteo != null)
                lblConteo.Text = FormatearResumenConteo(total, singular, plural);

            if (lblPie != null)
            {
                if (total == 0)
                {
                    lblPie.Text = "Sin " + plural + " para los filtros aplicados.";
                }
                else
                {
                    int inicio = (grid.PageIndex * pageSize) + 1;
                    int fin = Math.Min(inicio + pageSize - 1, total);
                    int totalPaginas = (total + pageSize - 1) / pageSize;
                    lblPie.Text = string.Format(CultureInfo.InvariantCulture,
                        "Mostrando {0}–{1} de {2} {3} · Página {4} de {5}",
                        inicio, fin, total, total == 1 ? singular : plural, grid.PageIndex + 1, totalPaginas);
                }
            }
        }

        private void Cargar()
        {
            try
            {
                if (!OrdenesDevolucionesGestionService.EstructuraDisponible())
                {
                    pnlContenido.Visible = false;
                    MostrarMensajePagina("Ejecute manualmente " + OrdenesDevolucionesGestionService.Script + " para habilitar estas etapas.", false);
                    return;
                }
                int tamanoPagina;
                if (ddlPageSizeOrdenes != null && int.TryParse(ddlPageSizeOrdenes.SelectedValue, out tamanoPagina) && tamanoPagina > 0)
                    gvOrdenes.PageSize = tamanoPagina;

                string servicioSel = ddlFiltroServicio != null ? ddlFiltroServicio.SelectedValue : string.Empty;
                string etapaSel = ddlFiltroEtapa != null && pnlFiltroEtapa != null && pnlFiltroEtapa.Visible ? ddlFiltroEtapa.SelectedValue : string.Empty;
                string pagoSel = ddlFiltroPago != null && pnlFiltroPago != null && pnlFiltroPago.Visible ? ddlFiltroPago.SelectedValue : string.Empty;

                DataTable datos = OrdenesDevolucionesGestionService.Consultar(
                    Bandeja, Area, Usuario, txtFiltro.Text, 0, servicioSel, etapaSel, pagoSel);

                if (string.IsNullOrWhiteSpace(txtFiltro.Text) && string.IsNullOrEmpty(servicioSel)
                    && string.IsNullOrEmpty(etapaSel) && string.IsNullOrEmpty(pagoSel))
                {
                    PoblarServiciosFiltro(datos);
                }

                EnlazarGridPaginado(gvOrdenes, datos, lblResumenOrdenes, lblPiePaginacion, "orden", "órdenes");
                CargarBandejaLiquidacionesIvaComercial();
            }
            catch (Exception ex) { pnlContenido.Visible = false; MostrarMensajePagina(ex.Message, false); }
        }

        protected void Gestionar(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Gestionar") return;
            int venta;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out venta)) return;
            if (Bandeja == "DEVUELTAS")
            {
                try
                {
                    DataTable datos = OrdenesDevolucionesGestionService.Consultar(Bandeja, Area, Usuario, "", venta);
                    if (datos.Rows.Count == 1)
                    {
                        DataRow fila = datos.Rows[0];
                        int servicioId = fila.Table.Columns.Contains("ServicioId") && fila["ServicioId"] != DBNull.Value
                            ? Convert.ToInt32(fila["ServicioId"]) : 0;
                        string etapa = Convert.ToString(fila["Etapa"]);
                        string estadoOrden = fila.Table.Columns.Contains("EstadoOrden") ? Convert.ToString(fila["EstadoOrden"]) : string.Empty;
                        if (OrdenesDevolucionesService.EsServicioReclamoId(servicioId)
                            && etapa == "ACEPTADA"
                            && estadoOrden == OrdenesDevolucionesService.EstadoPreanalisis
                            && (!PropuestaComercialRetencionIvaService.EsServicioAplicable(servicioId)
                                || PropuestaComercialRetencionIvaService.TienePropuestaAlmacenadaEnCliente360(venta)))
                        {
                            Response.Redirect("~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES&ventaDefinitiva=" + venta, false);
                            Context.ApplicationInstance.CompleteRequest();
                            return;
                        }
                    }
                }
                catch { }
            }
            AbrirGestion(venta);
        }

        public void AbrirGestion(int venta)
        {
            try
            {
                DataTable datos = OrdenesDevolucionesGestionService.Consultar(Bandeja, Area, Usuario, "", venta);
                if (datos.Rows.Count != 1) throw new InvalidOperationException("La orden ya cambió de etapa o está asignada a otro usuario.");
                DataRow fila = datos.Rows[0];
                int servicioIdDirecto = fila.Table.Columns.Contains("ServicioId") && fila["ServicioId"] != DBNull.Value
                    ? Convert.ToInt32(fila["ServicioId"]) : 0;
                if (Bandeja == "ANALISIS" && OrdenesDevolucionesService.EsReclamoRentaId(servicioIdDirecto))
                {
                    int ordenIdDirecto = fila.Table.Columns.Contains("OrdenId") && fila["OrdenId"] != DBNull.Value
                        ? Convert.ToInt32(fila["OrdenId"])
                        : DevolucionDocumentalService.ObtenerOrdenIdPorVenta(venta);
                    pnlModal.Visible = false;
                    Response.Redirect(
                        "~/GestionTributaria/AnalisisDocumentalRenta.aspx?origen=" + AnalisisDocumentalRentaService.OrigenOrden
                        + "&id=" + ordenIdDirecto
                        + "&bandeja=" + Server.UrlEncode(Bandeja ?? string.Empty)
                        + "&area=" + Server.UrlEncode(Area ?? string.Empty), false);
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }
                hfVenta.Value = venta.ToString();
                lblCaso.Text = "<strong>" + Server.HtmlEncode(Convert.ToString(fila["Cliente"])) + "</strong><br />"
                    + Server.HtmlEncode("Proceso " + fila["Proceso"] + " · " + fila["Periodo"]) + "<br />"
                    + Server.HtmlEncode(Convert.ToString(fila["Servicio"]));
                if (Bandeja == "ANALISIS")
                    lblCaso.Text += "<br />" + Server.HtmlEncode("Responsable: " + Convert.ToString(Session["userName"]) + " · " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                string telefono = Convert.ToString(fila["Telefono"]);
                string correo = Convert.ToString(fila["Correo"]);
                lblContacto.Text = Server.HtmlEncode((string.IsNullOrWhiteSpace(telefono) ? "Sin teléfono" : telefono)
                    + (string.IsNullOrWhiteSpace(correo) ? "" : " · " + correo));
                pnlModal.Visible = true;
                ConfigurarImportes(fila);
                string obs = Convert.ToString(fila["Observaciones"]);
                if (!string.IsNullOrEmpty(obs))
                {
                    obs = obs.Replace("TrÃ¡mite", "Tr\u00e1mite")
                             .Replace("Trǭmite", "Tr\u00e1mite")
                             .Replace("nÃºmero", "n\u00famero")
                             .Replace("nǧmero", "n\u00famero")
                             .Replace("preanÃ¡lisis", "prean\u00e1lisis")
                             .Replace("Ã³rdenes", "\u00f3rdenes")
                             .Replace("Ã“rdenes", "\u00d3rdenes")
                             .Replace("AceptaciÃ³n", "Aceptaci\u00f3n")
                             .Replace("Aceptacin", "Aceptaci\u00f3n")
                             .Replace("\"rdenes", "\u00d3rdenes");
                }
                txtMotivoRecalculo.Text = "";
                txtNumero.Text = "";
                chkEnLinea.Checked = false;
                ddlDecision.SelectedValue = fila["Aceptacion"] == DBNull.Value ? "" : Convert.ToString(fila["Aceptacion"]);
                ConfigurarAcciones(fila);
                txtObservacion.Text = pnlObservaciones.Visible ? FormatearObservacionLegible(obs) : string.Empty;
                if (Bandeja == "ANALISIS" && lblDestinoCalculado != null)
                    lblDestinoCalculado.Text = OrdenesDevolucionesGestionService.ResolverDestinoPreanalisis(venta).EtiquetaDestino;
                ConfigurarCuadroCalculoYResumen(fila);
                ConfigurarRegistroPago(fila);
                ConfigurarPropuestaComercial(fila);
                if (Area == "COMERCIAL" || Area == "SERVICIO_CLIENTE")
                {
                    var itemPendiente = ddlDecision.Items.FindByValue("PENDIENTE");
                    if (itemPendiente != null) ddlDecision.Items.Remove(itemPendiente);
                }

                lnkEvidencia.NavigateUrl = Convert.ToString(fila["Evidencia"]);
                lnkEvidencia.Visible = !string.IsNullOrWhiteSpace(lnkEvidencia.NavigateUrl);
                lnkHistorial.NavigateUrl = "~/GestionTributaria/HistorialDevueltas.aspx?venta=" + venta;
                gvHistorial.DataSource = OrdenesDevolucionesGestionService.Historial(venta, Area, Usuario, Bandeja);
                gvHistorial.DataBind();

                pnlRechazoMotivo.Visible = false;
                pnlVisorModal.Visible = false;
                if (pnlExpediente.Visible)
                    CargarExpediente(venta);

                MostrarMensajeModal("", false);
                MostrarMensajePagina("", false);
            }
            catch (Exception ex) { pnlModal.Visible = false; MostrarMensajePagina(ex.Message, false); Cargar(); }
        }

        private static string FormatearObservacionLegible(string obs)
        {
            if (string.IsNullOrWhiteSpace(obs)) return string.Empty;
            // Reemplazar en vista únicamente la etiqueta legada [Recuperable: ... | Honorarios: ...] sin alterar BD histórica
            return System.Text.RegularExpressions.Regex.Replace(
                obs,
                @"\s*\[Recuperable:\s*[^|\]]*->\s*\$?([^|\]]+)\s*\|\s*Honorarios:\s*[^|\]]*->\s*\$?([^\]]+)\]",
                m => " Valor recuperable confirmado: USD " + m.Groups[1].Value.Trim()
                   + ". Honorarios del servicio: USD " + m.Groups[2].Value.Trim() + ".");
        }

        private static bool EsGrupo1SinPreanalisis(DataRow fila)
        {
            int servicioId = fila.Table.Columns.Contains("ServicioId") && fila["ServicioId"] != DBNull.Value
                ? Convert.ToInt32(fila["ServicioId"]) : 0;
            if (servicioId != OrdenesDevolucionesService.ServicioIvaTerceraEdadId)
                return false;
            int grupo = fila.Table.Columns.Contains("Grupo") && fila["Grupo"] != DBNull.Value
                ? Convert.ToInt32(fila["Grupo"]) : 2;
            string condPago = fila.Table.Columns.Contains("condicionesPago") && fila["condicionesPago"] != DBNull.Value
                ? Convert.ToString(fila["condicionesPago"]).Trim() : string.Empty;
            return grupo == 1 || condPago == "2";
        }

        private void ConfigurarImportes(DataRow fila)
        {
            bool preanalisis = Bandeja == "ANALISIS";
            int servicioId = fila.Table.Columns.Contains("ServicioId") && fila["ServicioId"] != DBNull.Value ? Convert.ToInt32(fila["ServicioId"]) : 0;
            bool esIvaEspecial = OrdenesDevolucionesService.EsServicioIvaEspecialSinPrecioVenta(servicioId);
            bool esGrupo1 = EsGrupo1SinPreanalisis(fila);
            decimal valSolicitado = fila["ValorSolicitado"] == DBNull.Value ? 0m : Convert.ToDecimal(fila["ValorSolicitado"]);
            decimal valRecuperable = fila["ValorRecuperable"] == DBNull.Value ? 0m : Convert.ToDecimal(fila["ValorRecuperable"]);
            decimal valPreanalisis = fila.Table.Columns.Contains("ValorSegunPreanalisis") && fila["ValorSegunPreanalisis"] != DBNull.Value
                ? Convert.ToDecimal(fila["ValorSegunPreanalisis"])
                : (valRecuperable > 0m ? valRecuperable : valSolicitado);

            lblImporte.Text = preanalisis ? "Valor recuperable estimado (USD)" : "Valor total del servicio propuesto (USD)";
            if (esGrupo1)
            {
                string recTexto = valRecuperable > 0m ? "USD " + valRecuperable.ToString("N2") : "Pendiente de ingreso";
                lblImporteVenta.Text = "Total del servicio: USD " + Convert.ToDecimal(fila["TotalVenta"]).ToString("N2")
                    + " · Valor a recuperar: " + recTexto;
            }
            else if (OrdenesDevolucionesService.EsServicioReclamoId(servicioId)
                && (preanalisis || (fila.Table.Columns.Contains("EstadoOrden") && Convert.ToString(fila["EstadoOrden"]) == OrdenesDevolucionesService.EstadoPreanalisis)))
            {
                bool tieneRec = fila["ValorRecuperable"] != DBNull.Value;
                string recTexto = tieneRec ? "USD " + valRecuperable.ToString("N2") : "Pendiente de ingreso";
                string difTexto = tieneRec ? " · Diferencia: USD " + (valSolicitado - valRecuperable).ToString("N2") : string.Empty;
                lblImporteVenta.Text = "Estimado por Comercial: USD " + valSolicitado.ToString("N2")
                    + " · Recuperable según Análisis: " + recTexto + difTexto;
            }
            else if (Bandeja == "DEVUELTAS" || esIvaEspecial)
            {
                lblImporteVenta.Text = "Total de la venta: USD " + Convert.ToDecimal(fila["TotalVenta"]).ToString("N2")
                    + " · Valor según preanálisis: USD " + valPreanalisis.ToString("N2");
            }
            else
            {
                lblImporteVenta.Text = "Total de la venta: USD " + Convert.ToDecimal(fila["TotalVenta"]).ToString("N2")
                    + " · Valor a solicitar: USD " + valSolicitado.ToString("N2")
                    + (fila["ValorRecuperable"] == DBNull.Value ? "" : " · Recuperable estimado: USD " + valRecuperable.ToString("N2"));
            }
            lblImporteVenta.Text = lblImporteVenta.Text.Replace(" · ", "<br />");
            txtImporte.Text = preanalisis ? (fila["ValorRecuperable"] == DBNull.Value ? "" : valRecuperable.ToString("0.00"))
                : (fila["ValorServicioPropuesto"] == DBNull.Value ? Convert.ToDecimal(fila["TotalVenta"]).ToString("0.00") : Convert.ToDecimal(fila["ValorServicioPropuesto"]).ToString("0.00"));
            bool esRenta = OrdenesDevolucionesService.EsServicioRentaPorDescripcion(Convert.ToString(fila["Servicio"]));
            txtImporte.ReadOnly = Bandeja == "DEVUELTAS" && OrdenesDevolucionesService.EsServicioReclamoId(servicioId)
                && fila.Table.Columns.Contains("EstadoOrden")
                && Convert.ToString(fila["EstadoOrden"]) == OrdenesDevolucionesService.EstadoPreanalisis;
            if (txtImporte.ReadOnly && fila.Field<decimal?>("ValorServicioPropuesto").GetValueOrDefault() <= 0m)
                txtImporte.Text = string.Empty;
            pnlResumenPago.Visible = !preanalisis && (!esRenta || Bandeja == "COBRANZA") && Bandeja != "ACEPTADAS";
            lblPagoRegistrado.Text = Convert.ToDecimal(fila["PagoRegistrado"]).ToString("N2");
            lblSaldoPendiente.Text = Convert.ToDecimal(fila["SaldoPendiente"]).ToString("N2");
        }

        private void ConfigurarAcciones(DataRow fila)
        {
            // Visible devuelve false cuando el popup padre sigue cerrado; usar la etapa directamente.
            int servicioId = fila.Table.Columns.Contains("ServicioId") && fila["ServicioId"] != DBNull.Value ? Convert.ToInt32(fila["ServicioId"]) : 0;
            bool esIvaEspecial = OrdenesDevolucionesService.EsServicioIvaEspecialSinPrecioVenta(servicioId);
            bool esGrupo1 = EsGrupo1SinPreanalisis(fila);
            string etapa = Convert.ToString(fila["Etapa"]);
            bool aceptada = Bandeja == "DEVUELTAS" && etapa == "ACEPTADA";
            bool seguimiento = etapa == "EN_SEGUIMIENTO";

            pnlImporte.Visible = (Bandeja == "ANALISIS" && !esIvaEspecial) || (Bandeja == "DEVUELTAS" && !esIvaEspecial);
            pnlCuadroCalculo.Visible = esIvaEspecial && ((Bandeja == "ANALISIS" && !esGrupo1) || (Bandeja == "ACEPTADAS" && esGrupo1 && !seguimiento));
            pnlLectorDocIva.Visible = pnlCuadroCalculo.Visible && servicioId == OrdenesDevolucionesService.ServicioIvaTerceraEdadId;
            pnlResultadoLectorDoc.Visible = false;
            lblErrorLectorDoc.Visible = false;
            lblEstadoOrigenValorCalc.Visible = false;
            ViewState["LectorDocIdCliente"] = fila.Table.Columns.Contains("ClienteIdentificacion") ? Convert.ToString(fila["ClienteIdentificacion"]) : string.Empty;
            ViewState["LectorDocPeriodo"] = Convert.ToString(fila["Periodo"]);
            ViewState.Remove("LectorDocTotalExtraido");
            ViewState.Remove("LectorDocBloqueado");
            if (lblValorRecuperableCalcTitulo != null)
                lblValorRecuperableCalcTitulo.Text = esGrupo1 ? "Valor a recuperar (USD)" : "Valor según preanálisis (USD)";
            pnlResumenCalculoReadOnly.Visible = esIvaEspecial && Bandeja == "DEVUELTAS";
            pnlPreanalisis.Visible = Bandeja == "ANALISIS";
            if (pnlPeriodoPreanalisis != null)
            {
                pnlPeriodoPreanalisis.Visible = Bandeja == "ANALISIS" && OrdenesDevolucionesService.EsServicioRetencionIvaId(servicioId);
                if (pnlPeriodoPreanalisis.Visible)
                    ConfigurarPeriodoPreanalisis(fila);
            }
            if (pnlAccesoAnalisisRentaOrden != null)
            {
                if (OrdenesDevolucionesService.EsReclamoRentaId(servicioId)
                    && (Bandeja == "DEVUELTAS" || Bandeja == "ACEPTADAS"))
                {
                    int ventaIdRenta = fila.Table.Columns.Contains("VentaId") && fila["VentaId"] != DBNull.Value
                        ? Convert.ToInt32(fila["VentaId"])
                        : (int.TryParse(hfVenta.Value, out int vId) ? vId : 0);
                    int ordenIdRenta = fila.Table.Columns.Contains("OrdenId") && fila["OrdenId"] != DBNull.Value
                        ? Convert.ToInt32(fila["OrdenId"])
                        : DevolucionDocumentalService.ObtenerOrdenIdPorVenta(ventaIdRenta);

                    var periodosRenta = ReclamoRentaPeriodosService.ObtenerPeriodosVenta(ventaIdRenta);
                    decimal? valorConfirmado = fila.Table.Columns.Contains("ValorRecuperable") && fila["ValorRecuperable"] != DBNull.Value
                        ? (decimal?)Convert.ToDecimal(fila["ValorRecuperable"])
                        : null;
                    string responsableAnalisis = fila.Table.Columns.Contains("Responsable") ? Convert.ToString(fila["Responsable"]) : string.Empty;
                    DateTime? fechaFin = fila.Table.Columns.Contains("FechaActualizacion") && fila["FechaActualizacion"] != DBNull.Value
                        ? (DateTime?)Convert.ToDateTime(fila["FechaActualizacion"])
                        : null;

                    var informeFinal = RentaInformeDiagnosticoWordService.ObtenerInformeFinalEnviado(
                        AnalisisDocumentalRentaService.OrigenOrden, ordenIdRenta);

                    if (informeFinal != null && informeFinal.ValorRecuperableFinal.HasValue && (!valorConfirmado.HasValue || valorConfirmado.Value <= 0m))
                        valorConfirmado = informeFinal.ValorRecuperableFinal;
                    if (informeFinal != null && string.IsNullOrWhiteSpace(responsableAnalisis))
                        responsableAnalisis = !string.IsNullOrWhiteSpace(informeFinal.UsuarioModificaNombre)
                            ? informeFinal.UsuarioModificaNombre
                            : informeFinal.UsuarioGeneraNombre;

                    string valorTxt = valorConfirmado.HasValue && valorConfirmado.Value > 0m
                        ? "USD " + valorConfirmado.Value.ToString("N2", CultureInfo.GetCultureInfo("es-EC"))
                        : "Pendiente de confirmación por Análisis";
                    string estadoTxt = informeFinal != null ? "Finalizado y enviado a Comercial" : (etapa == "PENDIENTE_ACEPTACION" ? "Finalizado por Análisis" : Server.HtmlEncode(etapa));
                    string fechaTxt = (informeFinal != null ? (informeFinal.FechaEnvioComercial ?? informeFinal.FechaModificacion ?? informeFinal.FechaGeneracion) : fechaFin)?.ToString("dd/MM/yyyy HH:mm") ?? "Pendiente";

                    pnlAccesoAnalisisRentaOrden.Visible = true;
                    string tituloRenta = servicioId == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId
                        ? "RESULTADO CONFIRMADO — RECLAMO DE RENTA NATURALES"
                        : "ANÁLISIS DE RENTA — RESULTADO CONFIRMADO";
                    litResumenRentaOrden.Text = string.Format(CultureInfo.InvariantCulture,
                        "<div style='font-weight:800;color:#0c4a6e;margin-bottom:4px;'>{0}</div>"
                        + "<strong>Valor recuperable confirmado:</strong> {1}<br />"
                        + "<strong>Ejercicios fiscales analizados:</strong> {2}<br />"
                        + "<strong>Estado del análisis:</strong> {3} · <strong>Fecha:</strong> {4}<br />"
                        + "<strong>Analista responsable:</strong> {5}",
                        tituloRenta,
                        Server.HtmlEncode(valorTxt),
                        Server.HtmlEncode(periodosRenta.Count > 0 ? string.Join(", ", periodosRenta) : "Sin definir"),
                        Server.HtmlEncode(estadoTxt),
                        Server.HtmlEncode(fechaTxt),
                        Server.HtmlEncode(string.IsNullOrWhiteSpace(responsableAnalisis) ? "No registrado" : responsableAnalisis));

                    bool hayInforme = informeFinal != null && informeFinal.Contenido != null && informeFinal.Contenido.Length > 0;
                    if (btnDescargarInformeRentaOrden != null)
                        btnDescargarInformeRentaOrden.Visible = hayInforme;
                    if (lblSinInformeRentaOrden != null)
                        lblSinInformeRentaOrden.Visible = !hayInforme;
                }
                else
                {
                    pnlAccesoAnalisisRentaOrden.Visible = false;
                }
            }
            pnlDecision.Visible = Bandeja == "DEVUELTAS";
            pnlObservaciones.Visible = !(Bandeja == "DEVUELTAS" && esIvaEspecial);
            pnlRegistroPagoCliente.Visible = Bandeja == "DEVUELTAS" && !esGrupo1
                && (servicioId == OrdenesDevolucionesService.ServicioIvaDiscapacitadosId || servicioId == OrdenesDevolucionesService.ServicioIvaTerceraEdadId)
                && (etapa == "PENDIENTE_ACEPTACION" || etapa == "RECHAZADA" || etapa == "ACEPTADA");
            pnlTramite.Visible = Bandeja == "ACEPTADAS" && !seguimiento;
            pnlExpediente.Visible = PuedeGestionarExpedienteRenta(fila);
            pnlDestino.Visible = Bandeja == "ANALISIS";
            btnGuardarCalculo.Visible = pnlCuadroCalculo.Visible;
            btnGuardarCalculo.Text = Bandeja == "ACEPTADAS" ? "Guardar valores de análisis" : "Guardar borrador";
            btnGuardar.Visible = Bandeja == "DEVUELTAS";
            bool grupo2 = servicioId == OrdenesDevolucionesService.ServicioIvaTerceraEdadId && !esGrupo1;
            bool valoresGrupo1 = Bandeja == "ACEPTADAS" && !seguimiento && esGrupo1;
            bool permiteRecalculo = Bandeja == "DEVUELTAS" && grupo2 && (etapa == "PENDIENTE_ACEPTACION" || etapa == "RECHAZADA");
            pnlMotivoRecalculo.Visible = btnRecalculo.Visible = permiteRecalculo;
            btnDevolver.Visible = Bandeja == "ANALISIS";
            btnDevolver.Text = esIvaEspecial ? "Confirmar y enviar preanálisis" : "Enviar preanálisis";
            btnCobranza.Visible = false;
            string estadoOrdenFila = fila.Table.Columns.Contains("EstadoOrden") ? Convert.ToString(fila["EstadoOrden"]) : string.Empty;
            bool esReclamoEnPreanalisis = OrdenesDevolucionesService.EsServicioReclamoId(servicioId)
                && estadoOrdenFila == OrdenesDevolucionesService.EstadoPreanalisis;
            btnAnalisis.Visible = (Bandeja == "COBRANZA" || aceptada) && !esReclamoEnPreanalisis;
            bool permiteAvance = !grupo2 || OrdenesDevolucionesGestionService.PagoOrdenCompleto(
                Convert.ToDecimal(fila["TotalVenta"]), Convert.ToDecimal(fila["PagoRegistrado"]),
                fila.Field<decimal?>("ValorServicioPropuesto"));
            const string cobroPendiente = "Cobranza debe confirmar el pago completo antes de continuar.";
            btnAnalisis.Enabled = permiteAvance;
            btnAnalisis.ToolTip = permiteAvance ? "" : cobroPendiente;
            btnSeguimiento.Visible = Bandeja == "ACEPTADAS" && !seguimiento;
            bool faltaGuardarValores = valoresGrupo1 && (fila.Field<decimal?>("ValorRecuperable").GetValueOrDefault() <= 0m
                || fila.Field<decimal?>("ValorServicioPropuesto").GetValueOrDefault() <= 0m);
            btnSeguimiento.Enabled = permiteAvance && !faltaGuardarValores;
            btnSeguimiento.ToolTip = !permiteAvance ? cobroPendiente
                : faltaGuardarValores ? "Guarde los importes de la orden antes de enviar a Seguimiento." : "";
            lnkCartera.Visible = Bandeja == "COBRANZA" && Convert.ToDecimal(fila["PagoRegistrado"]) < Convert.ToDecimal(fila["TotalVenta"]);
            lnkCartera.NavigateUrl = "~/GestionTributaria/Cobranza/RegistroPago.aspx?idCli=" + Convert.ToInt32(fila["ClienteId"])
                + "&proceso=" + System.Web.HttpUtility.UrlEncode(Convert.ToString(fila["Proceso"]));
            lnkLiquidacion.Visible = seguimiento && fila["TramiteLiquidacionId"] != DBNull.Value
                && OrdenesDevolucionesService.EsServicioRentaPorDescripcion(Convert.ToString(fila["Servicio"]));
            lnkLiquidacion.NavigateUrl = "~/GestionTributaria/LiquidacionDevoluciones.aspx?idTramite=" + Convert.ToString(fila["TramiteLiquidacionId"]);
        }

        private void ConfigurarPeriodoPreanalisis(DataRow fila)
        {
            if (ddlAnioDesdePre == null || ddlMesDesdePre == null || ddlAnioHastaPre == null || ddlMesHastaPre == null)
                return;

            ddlAnioDesdePre.Items.Clear();
            ddlAnioHastaPre.Items.Clear();
            ddlAnioDesdePre.Items.Add(new ListItem("Seleccione año", ""));
            ddlAnioHastaPre.Items.Add(new ListItem("Seleccione año", ""));
            int anioMax = DateTime.Today.Year + 2;
            for (int y = anioMax; y >= 2015; y--)
            {
                string ys = y.ToString(CultureInfo.InvariantCulture);
                ddlAnioDesdePre.Items.Add(new ListItem(ys, ys));
                ddlAnioHastaPre.Items.Add(new ListItem(ys, ys));
            }

            ddlMesDesdePre.Items.Clear();
            ddlMesHastaPre.Items.Clear();
            ddlMesDesdePre.Items.Add(new ListItem("Seleccione mes", ""));
            ddlMesHastaPre.Items.Add(new ListItem("Seleccione mes", ""));
            for (int m = 1; m <= 12; m++)
            {
                string val = m.ToString(CultureInfo.InvariantCulture);
                string txt = OrdenesDevolucionesGestionService.DescribirNombreMesFiscal(m);
                ddlMesDesdePre.Items.Add(new ListItem(txt, val));
                ddlMesHastaPre.Items.Add(new ListItem(txt, val));
            }

            // Cargar solo si el registro ya posee un período fiscal confirmado previamente (nunca autoseleccionar año actual)
            string a1 = fila.Table.Columns.Contains("AnioInicio") ? Convert.ToString(fila["AnioInicio"]).Trim() : string.Empty;
            string m1 = fila.Table.Columns.Contains("MesInicio") ? Convert.ToString(fila["MesInicio"]).Trim() : string.Empty;
            string a2 = fila.Table.Columns.Contains("AnioHasta") ? Convert.ToString(fila["AnioHasta"]).Trim() : string.Empty;
            string m2 = fila.Table.Columns.Contains("MesHasta") ? Convert.ToString(fila["MesHasta"]).Trim() : string.Empty;

            int m1Num = OrdenesDevolucionesService.NumeroMes(m1);
            int m2Num = OrdenesDevolucionesService.NumeroMes(m2);
            if (!string.IsNullOrEmpty(a1) && m1Num >= 1 && !string.IsNullOrEmpty(a2) && m2Num >= 1)
            {
                if (ddlAnioDesdePre.Items.FindByValue(a1) == null) ddlAnioDesdePre.Items.Add(new ListItem(a1, a1));
                ddlAnioDesdePre.SelectedValue = a1;
                ddlMesDesdePre.SelectedValue = m1Num.ToString(CultureInfo.InvariantCulture);
                if (ddlAnioHastaPre.Items.FindByValue(a2) == null) ddlAnioHastaPre.Items.Add(new ListItem(a2, a2));
                ddlAnioHastaPre.SelectedValue = a2;
                ddlMesHastaPre.SelectedValue = m2Num.ToString(CultureInfo.InvariantCulture);
            }
        }

        private void CargarCatalogosCalculo()
        {
            if (ddlIvaCalc.Items.Count == 0)
            {
                foreach (var iva in OrdenesDevolucionesGestionService.ObtenerPorcentajesIvaActivos())
                    ddlIvaCalc.Items.Add(new ListItem(iva.Value, iva.Key));
                if (ddlIvaCalc.Items.FindByValue("15") != null)
                    ddlIvaCalc.SelectedValue = "15";
            }
            if (ddlColaboradorTasa9Calc.Items.Count == 0)
            {
                ddlColaboradorTasa9Calc.Items.Add(new ListItem("Seleccione un colaborador", "0"));
                foreach (var col in OrdenesDevolucionesGestionService.ObtenerColaboradoresTasa9(Usuario))
                    ddlColaboradorTasa9Calc.Items.Add(new ListItem(col.Value, col.Key));
            }
        }

        private void ConfigurarCuadroCalculoYResumen(DataRow fila)
        {
            bool esGrupo1 = EsGrupo1SinPreanalisis(fila);
            decimal valSolicitado = fila["ValorSolicitado"] == DBNull.Value ? 0m : Convert.ToDecimal(fila["ValorSolicitado"]);
            decimal valRecuperable = fila["ValorRecuperable"] == DBNull.Value ? 0m : Convert.ToDecimal(fila["ValorRecuperable"]);
            decimal valPreanalisis = esGrupo1 ? valRecuperable : (valRecuperable > 0m ? valRecuperable : valSolicitado);
            decimal tasa = fila.Table.Columns.Contains("TasaDevolucion") && fila["TasaDevolucion"] != DBNull.Value ? Convert.ToDecimal(fila["TasaDevolucion"]) : 0m;
            if (tasa > 0m && tasa <= 1m) tasa *= 100m;
            if (tasa <= 0m && fila.Table.Columns.Contains("ServicioTasa") && fila["ServicioTasa"] != DBNull.Value)
            {
                tasa = Convert.ToDecimal(fila["ServicioTasa"]);
                if (tasa > 0m && tasa <= 1m) tasa *= 100m;
            }
            if (tasa <= 0m) tasa = 10m;
            decimal descuento = fila.Table.Columns.Contains("DescuentoPorcentaje") && fila["DescuentoPorcentaje"] != DBNull.Value ? Convert.ToDecimal(fila["DescuentoPorcentaje"]) : 0m;
            decimal cargoExtra = fila.Table.Columns.Contains("CargoExtra") && fila["CargoExtra"] != DBNull.Value ? Convert.ToDecimal(fila["CargoExtra"]) : 0m;
            decimal ivaPct = fila.Table.Columns.Contains("PorcentajeIva") && fila["PorcentajeIva"] != DBNull.Value ? Convert.ToDecimal(fila["PorcentajeIva"]) : 15m;
            if (ivaPct < 0m) ivaPct = 15m;

            if (pnlCuadroCalculo.Visible)
            {
                CargarCatalogosCalculo();
                txtValorRecuperableCalc.Text = valPreanalisis > 0m ? valPreanalisis.ToString("0.00") : "";
                txtTasaCalc.Text = decimal.Round(tasa, 2).ToString("0.##");
                txtDescuentoCalc.Text = descuento.ToString("0.##");
                txtCargoExtraCalc.Text = cargoExtra.ToString("0.00");
                string ivaStr = decimal.Round(ivaPct, 0).ToString(CultureInfo.InvariantCulture);
                if (ddlIvaCalc.Items.FindByValue(ivaStr) == null)
                    ddlIvaCalc.Items.Add(new ListItem(ivaStr + "%", ivaStr));
                ddlIvaCalc.SelectedValue = ivaStr;
                ViewState["TasaBaseVentaCalc"] = tasa != 9m ? decimal.Round(tasa, 2) : 10m;
                chkSolicitarTasa9Calc.Checked = tasa == 9m;
                pnlTasa9ColaboradorCalc.Visible = tasa == 9m;
                ViewState["Tasa9AplicadaCalc"] = tasa == 9m;
                lblEstadoTasaCalc.Text = tasa == 9m ? "Tasa del 9% aplicada." : "Tasa estándar del " + txtTasaCalc.Text + "%.";
                RecalcularCuadroUI();
            }

            if (pnlResumenCalculoReadOnly.Visible)
            {
                var resumen = OrdenesDevolucionesGestionService.CalcularResumenDevolucion(valPreanalisis, tasa, descuento, cargoExtra, ivaPct);
                decimal totalMostrar = fila["ValorServicioPropuesto"] != DBNull.Value && Convert.ToDecimal(fila["ValorServicioPropuesto"]) > 0m
                    ? Convert.ToDecimal(fila["ValorServicioPropuesto"])
                    : (Convert.ToDecimal(fila["TotalVenta"]) > 0m ? Convert.ToDecimal(fila["TotalVenta"]) : resumen.Total);
                lblRoRecuperable.Text = "USD " + valPreanalisis.ToString("N2");
                lblRoTasa.Text = decimal.Round(tasa, 2).ToString("0.##") + "%";
                lblRoHonorariosBase.Text = "USD " + resumen.PrecioBase.ToString("N2");
                lblRoDetalleAjustes.Text = "Desc " + descuento.ToString("0.##") + "% · Extra $" + cargoExtra.ToString("N2") + " · IVA " + ivaPct.ToString("0.##") + "% ($" + resumen.ValorIva.ToString("N2") + ")";
                lblRoTotalServicio.Text = "USD " + totalMostrar.ToString("N2");
            }
        }

        private void ConfigurarRegistroPago(DataRow fila)
        {
            if (!pnlRegistroPagoCliente.Visible) return;
            decimal saldoDisp = fila.Table.Columns.Contains("SaldoDisponiblePago") && fila["SaldoDisponiblePago"] != DBNull.Value
                ? Convert.ToDecimal(fila["SaldoDisponiblePago"])
                : Convert.ToDecimal(fila["SaldoPendiente"]);
            lblSaldoDisponiblePago.Text = saldoDisp.ToString("N2");
            txtMontoPago.Text = string.Empty;
            txtFechaPago.Text = DateTime.Today.ToString("yyyy-MM-dd");
            ddlMetodoPago.SelectedIndex = 0;
            txtReferenciaPago.Text = string.Empty;
            txtObservacionPago.Text = string.Empty;
            string token = Guid.NewGuid().ToString("N");
            hfPagoToken.Value = token;
            ViewState["PagoTokenActivo"] = token;
        }

        private void RecalcularCuadroUI()
        {
            decimal rec = OrdenesDevolucionesGestionService.Importe(string.IsNullOrWhiteSpace(txtValorRecuperableCalc.Text) ? "0" : txtValorRecuperableCalc.Text, true);
            decimal tasa = OrdenesDevolucionesGestionService.Importe(string.IsNullOrWhiteSpace(txtTasaCalc.Text) ? "10" : txtTasaCalc.Text, true);
            if (tasa <= 0m) tasa = 10m;
            decimal desc = OrdenesDevolucionesGestionService.Importe(string.IsNullOrWhiteSpace(txtDescuentoCalc.Text) ? "0" : txtDescuentoCalc.Text, true);
            decimal extra = OrdenesDevolucionesGestionService.Importe(string.IsNullOrWhiteSpace(txtCargoExtraCalc.Text) ? "0" : txtCargoExtraCalc.Text, true);
            decimal ivaPct = OrdenesDevolucionesGestionService.Importe(string.IsNullOrWhiteSpace(ddlIvaCalc.SelectedValue) ? "15" : ddlIvaCalc.SelectedValue, true);

            var resumen = OrdenesDevolucionesGestionService.CalcularResumenDevolucion(rec, tasa, desc, extra, ivaPct);
            lblPrecioCalc.Text = resumen.PrecioBase.ToString("N2");
            lblValorIvaCalc.Text = resumen.ValorIva.ToString("N2");
            lblTotalCalc.Text = resumen.Total.ToString("N2");
            lblSaldoCalc.Text = resumen.Total.ToString("N2");
        }

        protected void RecalcularCuadro_Changed(object sender, EventArgs e)
        {
            try
            {
                RecalcularCuadroUI();
                MostrarMensajeModal("", false);
            }
            catch (Exception ex)
            {
                MostrarMensajeModal(ex.Message, false);
            }
            pnlModal.Visible = true;
        }

        protected void chkSolicitarTasa9Calc_CheckedChanged(object sender, EventArgs e)
        {
            bool solicitar = chkSolicitarTasa9Calc.Checked;
            pnlTasa9ColaboradorCalc.Visible = solicitar;
            if (!solicitar)
            {
                decimal tasaBase = ViewState["TasaBaseVentaCalc"] != null ? Convert.ToDecimal(ViewState["TasaBaseVentaCalc"]) : 10m;
                if (tasaBase <= 0m) tasaBase = 10m;
                txtTasaCalc.Text = tasaBase.ToString("0.##");
                ViewState["Tasa9AplicadaCalc"] = false;
                lblEstadoTasaCalc.Text = "Tasa estándar del " + txtTasaCalc.Text + "%.";
            }
            else
            {
                lblEstadoTasaCalc.Text = "Seleccione un colaborador y pulse Aplicar tasa 9%.";
            }
            RecalcularCuadro_Changed(sender, e);
        }

        protected void btnAplicarTasa9Calc_Click(object sender, EventArgs e)
        {
            try
            {
                int colId;
                if (!chkSolicitarTasa9Calc.Checked || !int.TryParse(ddlColaboradorTasa9Calc.SelectedValue, out colId) || colId <= 0)
                    throw new InvalidOperationException("Seleccione el colaborador que autoriza aplicar la tasa del 9%.");
                txtTasaCalc.Text = "9";
                ViewState["Tasa9AplicadaCalc"] = true;
                lblEstadoTasaCalc.Text = "Tasa del 9% aplicada (se notificará la solicitud al guardar).";
                RecalcularCuadroUI();
                MostrarMensajeModal("", false);
            }
            catch (Exception ex)
            {
                MostrarMensajeModal(ex.Message, false);
            }
            pnlModal.Visible = true;
        }

        protected void btnAnalizarLectorDoc_Click(object sender, EventArgs e)
        {
            pnlModal.Visible = true;
            lblErrorLectorDoc.Visible = false;
            pnlResultadoLectorDoc.Visible = false;
            try
            {
                if (fuLectorDocIva == null || !fuLectorDocIva.HasFile)
                    throw new InvalidOperationException("Seleccione un archivo Excel (.xlsx) o PDF (.pdf) antes de analizar.");

                string idCliente = Convert.ToString(ViewState["LectorDocIdCliente"]);
                string periodoOrden = Convert.ToString(ViewState["LectorDocPeriodo"]);
                var res = LectorDocumentalIvaService.Analizar(
                    fuLectorDocIva.PostedFile.InputStream,
                    fuLectorDocIva.FileName,
                    idCliente,
                    periodoOrden,
                    Server != null ? Server.MapPath("~/App_Data/tessdata") : null);

                if (!res.LecturaExitosa)
                    throw new InvalidOperationException(string.Join(" ", res.Errores));

                gvComprobantesLectorDoc.DataSource = res.Comprobantes;
                gvComprobantesLectorDoc.DataBind();

                lblResumenLectorDoc.Text = Server.HtmlEncode(
                    res.ArchivoOriginal + " · " + res.EtiquetaFormato
                    + " (" + res.NumeroHojasOPaginas + (res.FormatoDetectado == FormatoDocumentoIva.ExcelXlsx ? " hoja(s)" : " pág(s)") + ")"
                    + " · Comprobantes: " + res.Comprobantes.Count
                    + (res.TotalIvaFacturado.HasValue ? " · IVA Facturado: USD " + res.TotalIvaFacturado.Value.ToString("N2") : "")
                    + " · IVA Solicitado: USD " + res.TotalIvaSolicitado.ToString("N2")
                    + (res.TotalDeclarado.HasValue ? " · Total Declarado: USD " + res.TotalDeclarado.Value.ToString("N2") : ""));

                lblAdvertenciasLectorDoc.Visible = res.Advertencias.Count > 0;
                if (res.Advertencias.Count > 0)
                    lblAdvertenciasLectorDoc.Text = Server.HtmlEncode(string.Join(" · ", res.Advertencias));

                bool bloqueado = res.TieneDiscrepanciaBloqueante || res.Comprobantes.Count == 0;
                ViewState["LectorDocBloqueado"] = bloqueado;
                btnConfirmarLectorDoc.Enabled = !bloqueado;
                txtValorConfirmarLectorDoc.Enabled = !bloqueado;

                txtValorConfirmarLectorDoc.Text = res.TotalIvaSolicitado.ToString("0.00", CultureInfo.InvariantCulture);
                ViewState["LectorDocTotalExtraido"] = res.TotalIvaSolicitado;
                pnlResultadoLectorDoc.Visible = true;
                MostrarMensajeModal(
                    bloqueado
                        ? "El documento presenta discrepancias o no tiene comprobantes válidos. Confirmar valor está bloqueado para proteger el valor actual."
                        : "Documento leído. Revise los comprobantes y pulse Confirmar valor para aplicarlo.",
                    !bloqueado);
            }
            catch (Exception ex)
            {
                lblErrorLectorDoc.Text = Server.HtmlEncode(ex.Message);
                lblErrorLectorDoc.Visible = true;
            }
        }

        protected void btnConfirmarLectorDoc_Click(object sender, EventArgs e)
        {
            pnlModal.Visible = true;
            try
            {
                if (Convert.ToBoolean(ViewState["LectorDocBloqueado"]))
                    throw new InvalidOperationException("No se puede confirmar un documento con discrepancias bloqueantes o sin comprobantes válidos.");
                decimal confirmado = OrdenesDevolucionesGestionService.Importe(txtValorConfirmarLectorDoc.Text, false);
                decimal? extraido = ViewState["LectorDocTotalExtraido"] as decimal?;
                txtValorRecuperableCalc.Text = confirmado.ToString("0.00", CultureInfo.InvariantCulture);
                lblEstadoOrigenValorCalc.Visible = true;
                lblEstadoOrigenValorCalc.Text = extraido.HasValue && extraido.Value != confirmado
                    ? "Origen: lector documental (corregido manualmente de USD " + extraido.Value.ToString("N2") + " a USD " + confirmado.ToString("N2") + ")."
                    : "Origen: extraído del documento (confirmado por el analista).";
                pnlResultadoLectorDoc.Visible = false;
                RecalcularCuadroUI();
                MostrarMensajeModal("Valor confirmado en el cuadro económico. Guarde para persistir en la orden.", true);
            }
            catch (Exception ex)
            {
                MostrarMensajeModal(ex.Message, false);
            }
        }

        protected void btnCancelarLectorDoc_Click(object sender, EventArgs e)
        {
            pnlModal.Visible = true;
            pnlResultadoLectorDoc.Visible = false;
            lblErrorLectorDoc.Visible = false;
            ViewState.Remove("LectorDocTotalExtraido");
            ViewState.Remove("LectorDocBloqueado");
            MostrarMensajeModal("Lectura documental cancelada. Se conservó el valor anterior.", true);
        }

        #region Expediente Documental (Fase 2 / Fase 3)

        private void CargarExpediente(int ventaId)
        {
            try
            {
                DataTable documentos = DevolucionDocumentalService.ObtenerDocumentosPorVenta(ventaId);
                lblAceptacionReclamo.Text = "Expediente documental registrado desde la venta.";
                gvExpediente.DataSource = documentos;
                gvExpediente.DataBind();
                lblMensajeExpediente.Text = "";
                if (pnlCargaDocumentoExpediente != null)
                    pnlCargaDocumentoExpediente.Visible = (Area != "ANALISIS");
            }
            catch (Exception ex)
            {
                gvExpediente.DataSource = null;
                gvExpediente.DataBind();
                lblMensajeExpediente.Text = ex.Message;
            }
        }

        private bool PuedeGestionarExpedienteRenta(DataRow fila)
        {
            return (Bandeja == "ANALISIS" || Bandeja == "DEVUELTAS" || Bandeja == "ACEPTADAS")
                && Convert.ToString(fila["Etapa"]) != "EN_SEGUIMIENTO"
                && Convert.ToString(fila["EstadoOrden"]) != OrdenesDevolucionesService.EstadoPreanalisis
                && OrdenesDevolucionesService.EsServicioRentaPorDescripcion(Convert.ToString(fila["Servicio"]));
        }

        private void ExigirExpedienteRentaGestionable(int ventaId)
        {
            if (ventaId <= 0)
                throw new InvalidOperationException("Seleccione una orden de devolución válida.");

            DataTable datos = OrdenesDevolucionesGestionService.Consultar(Bandeja, Area, Usuario, "", ventaId);
            if (datos.Rows.Count != 1 || !PuedeGestionarExpedienteRenta(datos.Rows[0]))
                throw new InvalidOperationException("El expediente documental no está disponible en esta etapa.");
        }

        protected void SubirDocumento_Click(object sender, EventArgs e)
        {
            try
            {
                int venta;
                if (!int.TryParse(hfVenta.Value, out venta)) throw new InvalidOperationException("Orden no seleccionada.");
                ExigirExpedienteRentaGestionable(venta);
                if (!fuDocumentoExpediente.HasFile) throw new InvalidOperationException("Debe seleccionar un archivo PDF.");

                int ordenId = DevolucionDocumentalService.ObtenerOrdenIdPorVenta(venta);
                if (ordenId <= 0) throw new InvalidOperationException("Orden de devolución no encontrada.");

                DevolucionDocumentalService.SubirDocumento(ordenId, ddlTipoDocumento.SelectedValue, fuDocumentoExpediente.FileName, fuDocumentoExpediente.FileBytes, Usuario);
                lblMensajeExpediente.Text = "Documento subido correctamente.";
                CargarExpediente(venta);
            }
            catch (Exception ex)
            {
                lblMensajeExpediente.Text = ex.Message;
            }
            pnlModal.Visible = true;
        }

        protected void gvExpediente_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int venta;
            int.TryParse(hfVenta.Value, out venta);

            try
            {
                ExigirExpedienteRentaGestionable(venta);
                int ordenId = DevolucionDocumentalService.ObtenerOrdenIdPorVenta(venta);
                if (ordenId <= 0) throw new InvalidOperationException("Orden de devolución no encontrada.");
                if (e.CommandName == "VerDoc")
                {
                    string ruta = Convert.ToString(e.CommandArgument);
                    if (!string.IsNullOrEmpty(ruta))
                    {
                        ifrVisor.Attributes["src"] = ResolveUrl(ruta);
                        pnlVisorModal.Visible = true;
                    }
                }
                else if (e.CommandName == "FirmarDoc")
                {
                    int docId = Convert.ToInt32(e.CommandArgument);
                    DevolucionDocumentalService.MarcarFirmado(docId, ordenId, Usuario);
                    lblMensajeExpediente.Text = "Documento marcado como FIRMADO.";
                    if (venta > 0) CargarExpediente(venta);
                }
                else if (e.CommandName == "ValidarDoc")
                {
                    int docId = Convert.ToInt32(e.CommandArgument);
                    DevolucionDocumentalService.ValidarDocumento(docId, ordenId, Usuario, Area);
                    lblMensajeExpediente.Text = "Documento validado exitosamente.";
                    if (venta > 0) CargarExpediente(venta);
                }
                else if (e.CommandName == "RechazarDoc")
                {
                    int docId = Convert.ToInt32(e.CommandArgument);
                    hfDocRechazoId.Value = docId.ToString();
                    txtMotivoRechazo.Text = "";
                    pnlRechazoMotivo.Visible = true;
                }
            }
            catch (Exception ex)
            {
                lblMensajeExpediente.Text = ex.Message;
            }
            pnlModal.Visible = true;
        }

        protected void ConfirmarRechazo_Click(object sender, EventArgs e)
        {
            int venta;
            int.TryParse(hfVenta.Value, out venta);

            try
            {
                ExigirExpedienteRentaGestionable(venta);
                int docId;
                if (!int.TryParse(hfDocRechazoId.Value, out docId) || docId <= 0)
                    throw new InvalidOperationException("Documento no seleccionado para rechazo.");

                int ordenId = DevolucionDocumentalService.ObtenerOrdenIdPorVenta(venta);
                if (ordenId <= 0) throw new InvalidOperationException("Orden de devolución no encontrada.");
                DevolucionDocumentalService.RechazarDocumento(docId, ordenId, Usuario, Area, txtMotivoRechazo.Text);
                pnlRechazoMotivo.Visible = false;
                lblMensajeExpediente.Text = "Documento RECHAZADO.";
                if (venta > 0) CargarExpediente(venta);
            }
            catch (Exception ex)
            {
                lblMensajeExpediente.Text = ex.Message;
            }
            pnlModal.Visible = true;
        }

        protected void CancelarRechazo_Click(object sender, EventArgs e)
        {
            pnlRechazoMotivo.Visible = false;
            txtMotivoRechazo.Text = "";
            pnlModal.Visible = true;
        }

        protected void CerrarVisor_Click(object sender, EventArgs e)
        {
            pnlVisorModal.Visible = false;
            ifrVisor.Attributes["src"] = "";
            pnlModal.Visible = true;
        }

        #endregion

        private void LeerCamposCalculo(out decimal valorSolicitado, out decimal valorRecuperable, out decimal tasa,
            out decimal descuentoPct, out decimal cargoExtra, out decimal ivaPct, out int colaboradorTasa9Id)
        {
            valorRecuperable = OrdenesDevolucionesGestionService.Importe(string.IsNullOrWhiteSpace(txtValorRecuperableCalc.Text) ? "0" : txtValorRecuperableCalc.Text, true);
            valorSolicitado = valorRecuperable;
            tasa = OrdenesDevolucionesGestionService.Importe(string.IsNullOrWhiteSpace(txtTasaCalc.Text) ? "10" : txtTasaCalc.Text, true);
            descuentoPct = OrdenesDevolucionesGestionService.Importe(string.IsNullOrWhiteSpace(txtDescuentoCalc.Text) ? "0" : txtDescuentoCalc.Text, true);
            cargoExtra = OrdenesDevolucionesGestionService.Importe(string.IsNullOrWhiteSpace(txtCargoExtraCalc.Text) ? "0" : txtCargoExtraCalc.Text, true);
            ivaPct = OrdenesDevolucionesGestionService.Importe(string.IsNullOrWhiteSpace(ddlIvaCalc.SelectedValue) ? "15" : ddlIvaCalc.SelectedValue, true);
            int colId;
            colaboradorTasa9Id = (chkSolicitarTasa9Calc.Checked && int.TryParse(ddlColaboradorTasa9Calc.SelectedValue, out colId) && colId > 0) ? colId : 0;
        }

        private OrdenesDevolucionesGestionService.DatosPagoClienteOrden LeerPagoClienteOpcional(out string rutaPagoFisica)
        {
            rutaPagoFisica = null;
            if (!pnlRegistroPagoCliente.Visible) return null;

            string montoTexto = (txtMontoPago.Text ?? string.Empty).Trim();
            string metodo = (ddlMetodoPago.SelectedValue ?? string.Empty).Trim();
            string referencia = (txtReferenciaPago.Text ?? string.Empty).Trim();
            string obsPago = (txtObservacionPago.Text ?? string.Empty).Trim();
            bool tieneArchivo = fuComprobantePago != null && fuComprobantePago.HasFile;

            bool intentoRegistrarPago = !string.IsNullOrEmpty(montoTexto) || !string.IsNullOrEmpty(metodo)
                || !string.IsNullOrEmpty(referencia) || !string.IsNullOrEmpty(obsPago) || tieneArchivo;
            if (!intentoRegistrarPago) return null;

            string tokenFormulario = hfPagoToken != null ? hfPagoToken.Value : string.Empty;
            string tokenSesion = Convert.ToString(ViewState["PagoTokenActivo"]);
            if (string.IsNullOrEmpty(tokenFormulario) || !string.Equals(tokenFormulario, tokenSesion, StringComparison.Ordinal))
                throw new InvalidOperationException("Este registro de pago ya fue enviado o la ventana expiró. Recargue la bandeja antes de reintentar.");

            decimal monto = OrdenesDevolucionesGestionService.Importe(montoTexto, false);
            DateTime fechaPago;
            if (!DateTime.TryParse((txtFechaPago.Text ?? string.Empty).Trim(), out fechaPago))
                throw new InvalidOperationException("Ingrese una fecha de pago válida.");
            if (string.IsNullOrEmpty(metodo))
                throw new InvalidOperationException("Seleccione el método de pago del cliente.");

            var datos = new OrdenesDevolucionesGestionService.DatosPagoClienteOrden
            {
                MontoPagado = monto,
                FechaPago = fechaPago.Date,
                MetodoPago = metodo,
                Referencia = referencia,
                Observacion = obsPago
            };

            if (tieneArchivo)
            {
                var cobranzaInput = new Clases.CobranzaPagoInput();
                Clases.CobranzaDataAccess.PrepararComprobanteImagen(fuComprobantePago.PostedFile, Server, "cob_dev_", cobranzaInput, out rutaPagoFisica);
                rutaPagoFisica = null;
                int cliPagoDev = 0;
                if (ViewState["OrdenId"] is int oidPago && oidPago > 0) cliPagoDev = Clases.OneDriveStorageService.ResolverClientePorOrden(oidPago);
                else if (ViewState["VentaId"] is int vidPago && vidPago > 0) cliPagoDev = Clases.OneDriveStorageService.ResolverClientePorVenta(vidPago);
                string nomPagoDev = Path.GetFileName(cobranzaInput.RutaArchivo ?? fuComprobantePago.FileName);
                datos.RutaArchivo = cliPagoDev > 0
                    ? Clases.OneDriveStorageService.SubirStreamCliente(cliPagoDev, "COBRANZA", nomPagoDev, fuComprobantePago.PostedFile.InputStream, fuComprobantePago.PostedFile.ContentLength)
                    : Clases.OneDriveStorageService.SubirStreamSinCliente("COBRANZA", "DEVOLUCIONES", nomPagoDev, fuComprobantePago.PostedFile.InputStream, fuComprobantePago.PostedFile.ContentLength);
                datos.NombreArchivo = cobranzaInput.NombreArchivo;
                datos.TipoArchivo = cobranzaInput.TipoArchivo;
                datos.TamanoBytes = cobranzaInput.TamanoBytes;
            }
            else if (string.Equals(metodo, "TRANSFERENCIA", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Adjunte la imagen del comprobante de transferencia antes de guardar.");
            }

            return datos;
        }

        protected void Ejecutar(object sender, EventArgs e)
        {
            string rutaNueva = null;
            string rutaPagoFisica = null;
            try
            {
                int venta;
                if (!int.TryParse(hfVenta.Value, out venta)) throw new InvalidOperationException("Seleccione una orden.");
                DataTable ordenActualTabla = OrdenesDevolucionesGestionService.Consultar(Bandeja, Area, Usuario, "", venta);
                if (ordenActualTabla.Rows.Count != 1)
                    throw new InvalidOperationException("La orden ya no está disponible en esta bandeja.");
                DataRow filaActual = ordenActualTabla.Rows[0];
                int servicioId = filaActual.Table.Columns.Contains("ServicioId") && filaActual["ServicioId"] != DBNull.Value
                    ? Convert.ToInt32(filaActual["ServicioId"]) : 0;
                bool esIvaEspecial = OrdenesDevolucionesService.EsServicioIvaEspecialSinPrecioVenta(servicioId);

                var boton = (Button)sender;
                string mensajeExito = "Gestión guardada correctamente. Consulte la bandeja de destino.";
                if (boton == btnRecalculo)
                {
                    OrdenesDevolucionesGestionService.SolicitarRecalculoPreanalisis(venta, txtMotivoRecalculo.Text, Usuario, Area);
                    mensajeExito = "Orden devuelta a Preanálisis para recalcular.";
                }
                else if (boton == btnGuardar || boton == btnGuardarCalculo || boton == btnDevolver)
                {
                    string evidencia = SubirEvidencia(out rutaNueva);
                    if (Bandeja == "ANALISIS")
                    {
                        bool enviar = boton == btnDevolver;
                        if (esIvaEspecial)
                        {
                            decimal vSol, vRec, tasa, desc, extra, ivaPct;
                            int colTasa9;
                            LeerCamposCalculo(out vSol, out vRec, out tasa, out desc, out extra, out ivaPct, out colTasa9);
                            OrdenesDevolucionesGestionService.GuardarPreanalisisConCalculo(
                                venta, vSol, vRec, tasa, desc, extra, ivaPct, colTasa9,
                                txtObservacion.Text, evidencia, Usuario, enviar);
                        }
                        else
                        {
                            decimal importe = OrdenesDevolucionesGestionService.Importe(txtImporte.Text, true);
                            bool usaPeriodoPre = pnlPeriodoPreanalisis != null && pnlPeriodoPreanalisis.Visible;
                            string aIniPre = usaPeriodoPre && ddlAnioDesdePre != null ? ddlAnioDesdePre.SelectedValue : null;
                            string mIniPre = usaPeriodoPre && ddlMesDesdePre != null ? ddlMesDesdePre.SelectedValue : null;
                            string aFinPre = usaPeriodoPre && ddlAnioHastaPre != null ? ddlAnioHastaPre.SelectedValue : null;
                            string mFinPre = usaPeriodoPre && ddlMesHastaPre != null ? ddlMesHastaPre.SelectedValue : null;
                            OrdenesDevolucionesGestionService.GuardarPreanalisis(venta, importe, txtObservacion.Text, evidencia, Usuario,
                                enviar ? "AUTO" : null, aIniPre, mIniPre, aFinPre, mFinPre);
                        }
                        if (enviar)
                        {
                            var destinoInfo = OrdenesDevolucionesGestionService.ResolverDestinoPreanalisis(venta);
                            mensajeExito = "Preanálisis completado. La venta se dirigió a " + destinoInfo.EtiquetaDestino + ".";
                        }
                        else
                        {
                            mensajeExito = "Preanálisis guardado correctamente en Análisis.";
                            AbrirGestion(venta);
                            MostrarMensajeModal(mensajeExito, true);
                            return;
                        }
                    }
                    else if (Bandeja == "ACEPTADAS" && boton == btnGuardarCalculo)
                    {
                        decimal vSol, vRec, tasa, desc, extra, ivaPct;
                        int colTasa9;
                        LeerCamposCalculo(out vSol, out vRec, out tasa, out desc, out extra, out ivaPct, out colTasa9);
                        OrdenesDevolucionesGestionService.GuardarCalculoAnalisis(
                            venta, vSol, vRec, tasa, desc, extra, ivaPct, colTasa9,
                            txtObservacion.Text, evidencia, Usuario);
                        AbrirGestion(venta);
                        MostrarMensajeModal("Valores de análisis y honorarios guardados correctamente.", true);
                        return;
                    }
                    else if (Bandeja == "DEVUELTAS")
                    {
                        string decision = ddlDecision.SelectedValue;
                        DataTable datosActuales = OrdenesDevolucionesGestionService.Consultar(Bandeja, Area, Usuario, "", venta);
                        int srvIdActual = datosActuales.Rows.Count == 1 && datosActuales.Rows[0]["ServicioId"] != DBNull.Value
                            ? Convert.ToInt32(datosActuales.Rows[0]["ServicioId"]) : 0;
                        string estOrdenActual = datosActuales.Rows.Count == 1 && datosActuales.Columns.Contains("EstadoOrden")
                            ? Convert.ToString(datosActuales.Rows[0]["EstadoOrden"]) : string.Empty;
                        bool esReclamoEnPreanalisis = OrdenesDevolucionesService.EsServicioReclamoId(srvIdActual)
                            && estOrdenActual == OrdenesDevolucionesService.EstadoPreanalisis;
                        decimal importe = esIvaEspecial ? 0m
                            : esReclamoEnPreanalisis
                                ? datosActuales.Rows[0].Field<decimal?>("ValorServicioPropuesto").GetValueOrDefault()
                                : OrdenesDevolucionesGestionService.Importe(txtImporte.Text, false);
                        var datosPago = LeerPagoClienteOpcional(out rutaPagoFisica);
                        string obsGuardar = pnlObservaciones.Visible
                            ? txtObservacion.Text
                            : (datosPago != null && !string.IsNullOrWhiteSpace(datosPago.Observacion) ? datosPago.Observacion : string.Empty);
                        string destino = OrdenesDevolucionesGestionService.DecidirConPago(
                            venta, decision, importe, obsGuardar, evidencia, Usuario, Area, datosPago);
                        if (datosPago != null)
                            ViewState["PagoTokenActivo"] = null;

                        if (decision == "ACEPTADA")
                        {
                            if (destino == "COMERCIAL" || destino == "SERVICIO_CLIENTE")
                            {
                                if (esReclamoEnPreanalisis)
                                {
                                    Response.Redirect("~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES&ventaDefinitiva=" + venta, false);
                                    Context.ApplicationInstance.CompleteRequest();
                                    return;
                                }
                                string dpto = destino == "COMERCIAL" ? "Comercial" : "Servicio al Cliente";
                                mensajeExito = "Orden marcada como aceptada. La venta se encuentra en " + dpto + " (pendiente de envío a Análisis o Cobranza).";
                            }
                            else if (destino == "FLUJO")
                            {
                                mensajeExito = "Orden aceptada. La venta se dirigió a Flujo para completar el análisis de arrastre (pasos 1 al 9).";
                            }
                            else if (destino == "ANALISIS")
                            {
                                mensajeExito = "Orden marcada como aceptada. La venta se dirigió a Análisis (Aceptadas / Trámite SRI).";
                            }
                            else if (destino == "COBRANZA")
                            {
                                mensajeExito = datosPago != null
                                    ? "Orden aceptada y pago de USD " + datosPago.MontoPagado.ToString("N2") + " enviado automáticamente a Cobranza (STAND_BY) para validación."
                                    : "Orden marcada como aceptada. La venta se dirigió al departamento de Cobranza para la gestión del cobro.";
                            }
                        }
                        else if (decision == "RECHAZADA")
                        {
                            string dpto = Area == "COMERCIAL" ? "Comercial" : "Servicio al Cliente";
                            mensajeExito = "Propuesta comercial registrada como rechazada en el departamento de " + dpto + ".";
                        }
                        else if (decision == "PENDIENTE" || decision == "PENDIENTE_CONTACTO")
                        {
                            string dpto = Area == "COMERCIAL" ? "Comercial" : "Servicio al Cliente";
                            mensajeExito = "Gestión registrada como Pendiente de contacto. La orden permanece en " + dpto + " para seguimiento.";
                        }
                    }
                    else throw new InvalidOperationException("Acción no disponible en esta etapa.");
                }
                else if (boton == btnCobranza)
                {
                    OrdenesDevolucionesGestionService.EnviarACobranza(venta, Usuario, Area);
                    mensajeExito = "Orden aceptada enviada correctamente al departamento de Cobranza.";
                }
                else if (boton == btnAnalisis)
                {
                    OrdenesDevolucionesGestionService.EnviarAAnalisisConValidacion(venta, Usuario, Area);
                    mensajeExito = "Orden aceptada enviada a Análisis para continuar el proceso del servicio.";
                }
                else if (boton == btnSeguimiento)
                {
                    string num = (txtNumero.Text ?? "").Trim();
                    if (string.IsNullOrEmpty(num))
                        throw new InvalidOperationException("Ingrese el n\u00famero de tr\u00e1mite SRI (entre 3 y 100 caracteres).");
                    if (fuComprobanteSri == null || !fuComprobanteSri.HasFile)
                        throw new InvalidOperationException("Debe seleccionar y adjuntar el comprobante de presentaci\u00f3n al SRI en formato PDF (.pdf, m\u00e1x. 5 MB).");

                    byte[] compBytes = fuComprobanteSri.FileBytes;
                    string compNombre = fuComprobanteSri.FileName;
                    OrdenesDevolucionesGestionService.EnviarASeguimientoConComprobante(venta, num, chkEnLinea.Checked, compBytes, compNombre, Usuario);
                    mensajeExito = "Trámite registrado correctamente. La venta se dirigió al departamento de Seguimiento de Trámites SRI.";
                }
                else throw new InvalidOperationException("Acción no válida.");
                pnlModal.Visible = false;
                pnlVisorModal.Visible = false;
                MostrarMensajePagina(mensajeExito, true);
                Cargar();
            }
            catch (Exception ex)
            {
                if (rutaNueva != null && File.Exists(rutaNueva)) File.Delete(rutaNueva);
                if (rutaPagoFisica != null && File.Exists(rutaPagoFisica))
                {
                    try { File.Delete(rutaPagoFisica); } catch { }
                }
                MostrarMensajeModal(ex.Message, false);
                pnlModal.Visible = true;
            }
        }

        private string SubirEvidencia(out string ruta)
        {
            ruta = null;
            if (!archivo.HasFile) return null;
            if (archivo.PostedFile.ContentLength > 4 * 1024 * 1024) throw new InvalidOperationException("La evidencia admite hasta 4 MB.");
            string extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            byte[] bytes = archivo.FileBytes;
            bool valido = extension == ".pdf" ? bytes.Length >= 5 && System.Text.Encoding.ASCII.GetString(bytes, 0, 5) == "%PDF-"
                : extension == ".png" ? bytes.Length >= 8 && bytes.Take(8).SequenceEqual(new byte[] { 137,80,78,71,13,10,26,10 })
                : (extension == ".jpg" || extension == ".jpeg") && bytes.Length >= 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255;
            if (!valido) throw new InvalidOperationException("Adjunte un PDF, PNG o JPG válido.");
            string nombre = Guid.NewGuid().ToString("N") + extension;
            int cliEvDev = 0;
            if (ViewState["OrdenId"] is int oidDev && oidDev > 0) cliEvDev = Clases.OneDriveStorageService.ResolverClientePorOrden(oidDev);
            else if (ViewState["VentaId"] is int vidDev && vidDev > 0) cliEvDev = Clases.OneDriveStorageService.ResolverClientePorVenta(vidDev);
            ruta = null;
            return cliEvDev > 0
                ? Clases.OneDriveStorageService.SubirBytesCliente(cliEvDev, "DEVOLUCIONES", nombre, bytes)
                : Clases.OneDriveStorageService.SubirBytesSinCliente("DEVOLUCIONES", "EVIDENCIAS", nombre, bytes);
        }

        private void Mensaje(string texto)
        {
            if (pnlModal != null && pnlModal.Visible)
                MostrarMensajeModal(texto, false);
            else
                MostrarMensajePagina(texto, false);
        }

        private void MostrarMensajePagina(string texto, bool exito)
        {
            if (lblMensajeModal != null) { lblMensajeModal.Text = ""; lblMensajeModal.Visible = false; }
            if (lblMensaje == null) return;
            if (string.IsNullOrEmpty(texto))
            {
                lblMensaje.Text = "";
                lblMensaje.Visible = false;
                return;
            }
            lblMensaje.Visible = true;
            lblMensaje.CssClass = "odg-message " + (exito ? "odg-msg-ok" : "odg-msg-err");
            lblMensaje.Text = System.Web.HttpUtility.HtmlEncode(texto);
        }

        private void MostrarMensajeModal(string texto, bool exito)
        {
            if (lblMensaje != null)
            {
                lblMensaje.Text = "";
                lblMensaje.Visible = false;
            }
            if (string.IsNullOrEmpty(texto))
            {
                if (lblMensajeModal != null) { lblMensajeModal.Text = ""; lblMensajeModal.Visible = false; }
                return;
            }
            string css = "odg-message " + (exito ? "odg-msg-ok" : "odg-msg-err");
            string encoded = System.Web.HttpUtility.HtmlEncode(texto);
            if (lblMensajeModal != null)
            {
                lblMensajeModal.Visible = true;
                lblMensajeModal.CssClass = css;
                lblMensajeModal.Text = encoded;
            }
        }

        protected string EtapaVisible(object etapa)
        {
            switch (Convert.ToString(etapa))
            {
                case "EN_ANALISIS": return "En preanálisis";
                case "PENDIENTE_ACEPTACION": return "Pendiente de aceptación";
                case "RECHAZADA": return "Rechazada";
                case "ACEPTADA": return "Aceptada";
                case "EN_COBRANZA": return "En Cobranza";
                case "ORDENES_ACEPTADAS": return "En procesamiento";
                case "EN_SEGUIMIENTO": return "En seguimiento";
                case "FINALIZADA": return "Finalizada";
                default: return Convert.ToString(etapa);
            }
        }

        protected void btnContacto_Click(object sender, EventArgs e)
        {
            var pnl = FindControl("pnlContacto") as Panel;
            if (pnl != null) pnl.Visible = !pnl.Visible;
        }

        private void ConfigurarPropuestaComercial(DataRow fila)
        {
            if (pnlPropuestaComercial == null) return;
            int servicioId = fila.Table.Columns.Contains("ServicioId") && fila["ServicioId"] != DBNull.Value
                ? Convert.ToInt32(fila["ServicioId"]) : 0;
            string estadoOrden = fila.Table.Columns.Contains("EstadoOrden") ? Convert.ToString(fila["EstadoOrden"]) : string.Empty;
            bool mostrar = Bandeja == "DEVUELTAS"
                && PropuestaComercialRetencionIvaService.EsServicioAplicable(servicioId)
                && string.Equals(estadoOrden, OrdenesDevolucionesService.EstadoPreanalisis, StringComparison.OrdinalIgnoreCase);

            pnlPropuestaComercial.Visible = mostrar;
            if (btnConfirmarGuardarVisor != null) btnConfirmarGuardarVisor.Visible = false;
            if (!mostrar) return;

            int ventaId = Convert.ToInt32(fila["VentaId"]);
            lblPropuestaError.Visible = false;
            lblPropuestaError.Text = string.Empty;
            btnReintentarPropuesta.Visible = false;
            btnConfirmarGuardarPropuesta.Visible = false;
            ViewState["PropuestaRegenerar"] = false;

            string clienteNombre = Convert.ToString(fila["Cliente"]);
            string servicioNombre = Convert.ToString(fila["Servicio"]);
            lblPropuestaCliente.Text = Server.HtmlEncode(clienteNombre);
            lblPropuestaServicio.Text = Server.HtmlEncode(servicioNombre + " (Código " + servicioId + ")");

            var almacenada = PropuestaComercialRetencionIvaService.ObtenerUltimaPropuestaAlmacenada(ventaId);
            if (almacenada != null && almacenada.ArchivoConfirmadoEnDisco)
            {
                lblPropuestaEstado.Text = "Generada (v" + almacenada.Version + ")";
                lblPropuestaCliente360.Text = "Almacenada en Cliente 360 (Registro #" + almacenada.AtencionId + ")";
                lblPropuestaFecha.Text = almacenada.FechaGeneracion.ToString("dd/MM/yyyy HH:mm");
                lblPropuestaVigencia.Text = "Hasta " + almacenada.FechaVigencia.ToString("dd/MM/yyyy") + " (30 días calendario)";
                lblPropuestaFirma.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(almacenada.EstadoFirmaInstitucional)
                    ? "Suscripción institucional (" + PropuestaComercialRetencionIvaService.ResponsableInstitucionalNombre + ")"
                    : almacenada.EstadoFirmaInstitucional);
                btnGenerarPropuesta.Visible = false;
                btnVerPropuesta360.Visible = true;
                lnkDescargarPropuesta360.Visible = true;
                btnRegenerarPropuesta.Visible = true;
                lnkDescargarPropuesta360.NavigateUrl = ResolveUrl(PropuestaComercialPdf.ConstruirUrlAlmacenada(ventaId, almacenada.AtencionId, Usuario, true));
            }
            else
            {
                lblPropuestaEstado.Text = "Pendiente de generar (requisito obligatorio antes de aceptar)";
                lblPropuestaCliente360.Text = "No almacenada aún";
                lblPropuestaFecha.Text = "—";
                lblPropuestaVigencia.Text = "30 días calendario desde su emisión";
                bool tieneFirmaImg = !string.IsNullOrEmpty(PropuestaComercialRetencionIvaService.ResolverRutaFirmaAutorizada());
                lblPropuestaFirma.Text = tieneFirmaImg
                    ? "Firma institucional gráfica autorizada (" + PropuestaComercialRetencionIvaService.ResponsableInstitucionalNombre + ")"
                    : "Suscripción institucional en texto (" + PropuestaComercialRetencionIvaService.ResponsableInstitucionalNombre + " — pendiente carga de imagen/certificado autorizado)";
                btnGenerarPropuesta.Visible = true;
                btnVerPropuesta360.Visible = false;
                lnkDescargarPropuesta360.Visible = false;
                btnRegenerarPropuesta.Visible = false;
            }
        }

        protected void PrevisualizarPropuesta_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfVenta.Value, out ventaId) || ventaId <= 0) return;
            try
            {
                PropuestaComercialRetencionIvaService.ObtenerDatosPropuesta(ventaId, Usuario);
                ViewState["PropuestaRegenerar"] = false;
                string tkPrev1 = PropuestaComercialPdf.CrearTokenAcceso(Usuario, ventaId, 0);
                ifrVisor.Src = ResolveUrl("~/GestionTributaria/PropuestaComercialPdf.ashx?modo=preview&ventaId=" + ventaId + "&t=" + DateTime.UtcNow.Ticks
                    + (string.IsNullOrEmpty(tkPrev1) ? string.Empty : "&tk=" + Uri.EscapeDataString(tkPrev1)));
                pnlVisorModal.Visible = true;
                btnConfirmarGuardarPropuesta.Visible = true;
                if (btnConfirmarGuardarVisor != null) btnConfirmarGuardarVisor.Visible = true;
                lblPropuestaError.Visible = false;
                MostrarMensajeModal("Revise la vista previa de la propuesta y pulse «Confirmar y guardar en Cliente 360» para completar el requisito documental.", true);
            }
            catch (Exception ex)
            {
                lblPropuestaError.Text = Server.HtmlEncode(ex.Message);
                lblPropuestaError.Visible = true;
                btnReintentarPropuesta.Visible = true;
                MostrarMensajeModal(ex.Message, false);
            }
        }

        protected void RegenerarPropuesta_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfVenta.Value, out ventaId) || ventaId <= 0) return;
            try
            {
                PropuestaComercialRetencionIvaService.ObtenerDatosPropuesta(ventaId, Usuario);
                ViewState["PropuestaRegenerar"] = true;
                string tkPrev1 = PropuestaComercialPdf.CrearTokenAcceso(Usuario, ventaId, 0);
                ifrVisor.Src = ResolveUrl("~/GestionTributaria/PropuestaComercialPdf.ashx?modo=preview&ventaId=" + ventaId + "&t=" + DateTime.UtcNow.Ticks
                    + (string.IsNullOrEmpty(tkPrev1) ? string.Empty : "&tk=" + Uri.EscapeDataString(tkPrev1)));
                pnlVisorModal.Visible = true;
                btnConfirmarGuardarPropuesta.Visible = true;
                if (btnConfirmarGuardarVisor != null) btnConfirmarGuardarVisor.Visible = true;
                lblPropuestaError.Visible = false;
                MostrarMensajeModal("Vista previa de nueva versión lista. Pulse «Confirmar y guardar en Cliente 360» para registrarla conservando la versión anterior.", true);
            }
            catch (Exception ex)
            {
                lblPropuestaError.Text = Server.HtmlEncode(ex.Message);
                lblPropuestaError.Visible = true;
                MostrarMensajeModal(ex.Message, false);
            }
        }

        protected void ConfirmarGuardarPropuesta_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfVenta.Value, out ventaId) || ventaId <= 0) return;
            try
            {
                bool forzarNuevaVersion = ViewState["PropuestaRegenerar"] is bool && (bool)ViewState["PropuestaRegenerar"];
                var almacenada = PropuestaComercialRetencionIvaService.GenerarYAlmacenarEnCliente360(ventaId, Usuario, forzarNuevaVersion);
                ViewState["PropuestaRegenerar"] = false;
                DataTable datos = OrdenesDevolucionesGestionService.Consultar(Bandeja, Area, Usuario, "", ventaId);
                if (datos.Rows.Count == 1)
                {
                    ConfigurarPropuestaComercial(datos.Rows[0]);
                    gvHistorial.DataSource = OrdenesDevolucionesGestionService.Historial(ventaId, Area, Usuario, Bandeja);
                    gvHistorial.DataBind();
                }
                if (btnConfirmarGuardarVisor != null) btnConfirmarGuardarVisor.Visible = false;
                ifrVisor.Src = ResolveUrl(PropuestaComercialPdf.ConstruirUrlAlmacenada(ventaId, almacenada.AtencionId, Usuario) + "&t=" + DateTime.UtcNow.Ticks);
                pnlVisorModal.Visible = true;
                MostrarMensajeModal(
                    almacenada.YaExistiaSinDuplicar
                        ? "La propuesta comercial ya existía y permanece almacenada en Cliente 360 (Registro #" + almacenada.AtencionId + "). No se creó duplicado."
                        : "Propuesta comercial v" + almacenada.Version + " confirmada y almacenada en Cliente 360 (Registro #" + almacenada.AtencionId + ").",
                    true);
            }
            catch (Exception ex)
            {
                lblPropuestaError.Text = Server.HtmlEncode("Error al almacenar la propuesta en Cliente 360: " + ex.Message);
                lblPropuestaError.Visible = true;
                btnReintentarPropuesta.Visible = true;
                MostrarMensajeModal(ex.Message, false);
            }
        }

        protected void VerPropuestaAlmacenada_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfVenta.Value, out ventaId) || ventaId <= 0) return;
            try
            {
                var almacenada = PropuestaComercialRetencionIvaService.ObtenerUltimaPropuestaAlmacenada(ventaId);
                if (almacenada == null || !almacenada.ArchivoConfirmadoEnDisco)
                    throw new InvalidOperationException("No se encontró una propuesta almacenada válida en Cliente 360.");
                if (btnConfirmarGuardarVisor != null) btnConfirmarGuardarVisor.Visible = false;
                ifrVisor.Src = ResolveUrl(PropuestaComercialPdf.ConstruirUrlAlmacenada(ventaId, almacenada.AtencionId, Usuario) + "&t=" + DateTime.UtcNow.Ticks);
                pnlVisorModal.Visible = true;
            }
            catch (Exception ex)
            {
                lblPropuestaError.Text = Server.HtmlEncode(ex.Message);
                lblPropuestaError.Visible = true;
                btnReintentarPropuesta.Visible = true;
                MostrarMensajeModal(ex.Message, false);
            }
        }

        // ====================================================================
        // BANDEJA COMERCIAL DE LIQUIDACIONES REMITIDAS (SERVICIOS 66 Y 67)
        // ====================================================================
        private bool EsBandejaComercialLiquidacionesIva()
        {
            return string.Equals(Bandeja, "DEVUELTAS", StringComparison.OrdinalIgnoreCase)
                && string.Equals(Area, "COMERCIAL", StringComparison.OrdinalIgnoreCase);
        }

        private void CargarBandejaLiquidacionesIvaComercial()
        {
            if (pnlLiquidacionesIvaComercial == null) return;
            bool mostrar = EsBandejaComercialLiquidacionesIva() && PostLiquidacionIvaService.EsRolComercial(PerfilUsuario);
            pnlLiquidacionesIvaComercial.Visible = mostrar;
            if (!mostrar) return;

            bool esquema = PostLiquidacionIvaService.EsquemaDisponible();
            pnlAlertaEsquemaLiqIva.Visible = !esquema;
            if (!esquema)
            {
                EnlazarGridPaginado(gvLiqIvaComercial, null, lblResumenLiqIva, lblPiePaginacionLiqIva, "liquidación", "liquidaciones");
                return;
            }

            int tamanoPagina;
            if (ddlPageSizeLiqIva != null && int.TryParse(ddlPageSizeLiqIva.SelectedValue, out tamanoPagina) && tamanoPagina > 0)
                gvLiqIvaComercial.PageSize = tamanoPagina;

            string filtroTexto = txtFiltroLiqIva != null ? txtFiltroLiqIva.Text : string.Empty;
            DataTable datosLiq = PostLiquidacionIvaService.ListarParaComercial(Usuario, ddlFiltroLiqIva.SelectedValue, false, filtroTexto);
            EnlazarGridPaginado(gvLiqIvaComercial, datosLiq, lblResumenLiqIva, lblPiePaginacionLiqIva, "liquidación", "liquidaciones");
        }

        protected void FiltroLiqIva_Changed(object sender, EventArgs e) { gvLiqIvaComercial.PageIndex = 0; CargarBandejaLiquidacionesIvaComercial(); }
        protected void BuscarLiqIva_Click(object sender, EventArgs e) { gvLiqIvaComercial.PageIndex = 0; CargarBandejaLiquidacionesIvaComercial(); }
        protected void LimpiarLiqIva_Click(object sender, EventArgs e)
        {
            if (txtFiltroLiqIva != null) txtFiltroLiqIva.Text = string.Empty;
            if (ddlFiltroLiqIva != null && ddlFiltroLiqIva.Items.Count > 0) ddlFiltroLiqIva.SelectedIndex = 0;
            gvLiqIvaComercial.PageIndex = 0;
            CargarBandejaLiquidacionesIvaComercial();
        }
        protected void CambiarTamanoPaginaLiqIva(object sender, EventArgs e)
        {
            int size;
            if (ddlPageSizeLiqIva != null && int.TryParse(ddlPageSizeLiqIva.SelectedValue, out size) && size > 0)
                gvLiqIvaComercial.PageSize = size;
            gvLiqIvaComercial.PageIndex = 0;
            CargarBandejaLiquidacionesIvaComercial();
        }
        protected void PaginarLiqIva(object sender, GridViewPageEventArgs e)
        {
            gvLiqIvaComercial.PageIndex = e.NewPageIndex;
            CargarBandejaLiquidacionesIvaComercial();
        }
        protected void RefrescarLiqIva_Click(object sender, EventArgs e) { CargarBandejaLiquidacionesIvaComercial(); }

        protected void CerrarModalLiqIva_Click(object sender, EventArgs e)
        {
            pnlModalLiqIva.Visible = false;
            CargarBandejaLiquidacionesIvaComercial();
        }

        protected void LiqIvaComercial_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "GestionarLiqIva") return;
            int flujoId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out flujoId) || flujoId <= 0) return;
            AbrirModalLiqIva(flujoId, null, true);
        }

        private void AbrirModalLiqIva(int flujoId, string mensaje, bool ok)
        {
            var dt = PostLiquidacionIvaService.ListarParaComercial(Usuario);
            DataRow row = dt.AsEnumerable().FirstOrDefault(r => Convert.ToInt32(r["FlujoId"]) == flujoId);
            if (row == null)
            {
                pnlModalLiqIva.Visible = false;
                return;
            }

            hfFlujoLiqId.Value = flujoId.ToString(CultureInfo.InvariantCulture);
            string estado = Convert.ToString(row["EstadoLiquidacion"]);
            string estadoComp = Convert.ToString(row["EstadoCompensacion"]);
            int tramiteId = Convert.ToInt32(row["TramiteId"]);
            int version = Convert.ToInt32(row["VersionActual"]);
            int atPdf = Convert.ToInt32(row["AtencionPdfId"]);
            decimal neto = Convert.ToDecimal(row["ValorNetoTransferir"]);

            lblLiqIvaTitulo.Text = string.Format(CultureInfo.GetCultureInfo("es-EC"),
                "{0} (RUC {1}) — Servicio {2} | v{3}",
                row["ClienteNombre"], row["Identificacion"], row["ServicioId"], version);
            lblLiqIvaResumen.Text = string.Format(CultureInfo.GetCultureInfo("es-EC"),
                "Estado: {0} | Compensación: {1} | Neto a transferir: USD {2:N2} | Cuenta: {3} ({4} {5})",
                estado, estadoComp, neto, row["BancoBeneficiario"], row["TipoCuentaBeneficiario"], row["NumeroCuentaBeneficiario"]);

            if (atPdf > 0)
            {
                hlComercialPdfVer.Visible = hlComercialPdfDescargar.Visible = true;
                hlComercialPdfVer.NavigateUrl = ResolveUrl(LiquidacionIvaPdf.ConstruirUrlAlmacenada(atPdf, tramiteId, Usuario, false));
                hlComercialPdfDescargar.NavigateUrl = ResolveUrl(LiquidacionIvaPdf.ConstruirUrlAlmacenada(atPdf, tramiteId, Usuario, true));
            }
            else
            {
                hlComercialPdfVer.Visible = hlComercialPdfDescargar.Visible = false;
            }

            txtCorreoLiqCliente.Text = Convert.ToString(row["CorreoCliente"]);
            if (string.IsNullOrWhiteSpace(txtAsuntoLiqCliente.Text))
                txtAsuntoLiqCliente.Text = "Liquidación de Devolución de IVA v" + version + " — Números Asesoría Legal y Tributaria";
            if (string.IsNullOrWhiteSpace(txtCuerpoLiqCliente.Text))
                txtCuerpoLiqCliente.Text = "Estimado/a cliente,\r\n\r\nAdjuntamos el detalle formal de liquidación correspondiente a su trámite de devolución de IVA para su revisión y aceptación.\r\n\r\nQuedamos atentos a su confirmación.";

            bool esVigenteEditable = estado == PostLiquidacionIvaEstados.PendienteComercial
                || estado == PostLiquidacionIvaEstados.PendienteEnvioCliente
                || estado == PostLiquidacionIvaEstados.EnviadaCliente
                || estado == PostLiquidacionIvaEstados.LiquidacionCorregida;

            pnlAccionEnviarLiqCliente.Visible = esVigenteEditable;
            pnlAccionDevolverCobranzas.Visible = esVigenteEditable;
            pnlAccionAceptacionCruce.Visible = esVigenteEditable || estado == PostLiquidacionIvaEstados.AceptadaCliente;

            btnRegistrarAceptacionLiq.Visible = esVigenteEditable;
            fuRespaldoAceptacionLiq.Visible = esVigenteEditable;
            txtObsAceptacionLiq.Visible = esVigenteEditable;
            btnAutorizarCruceLiq.Visible = estado == PostLiquidacionIvaEstados.AceptadaCliente && estadoComp != PostLiquidacionIvaEstados.CompAplicada;

            gvHistorialLiqIva.DataSource = PostLiquidacionIvaService.ListarHistorial(flujoId);
            gvHistorialLiqIva.DataBind();

            lblMsgModalLiqIva.Visible = !string.IsNullOrWhiteSpace(mensaje);
            if (lblMsgModalLiqIva.Visible)
            {
                lblMsgModalLiqIva.Text = Server.HtmlEncode(mensaje);
                lblMsgModalLiqIva.CssClass = ok ? "odg-message odg-msg-ok" : "odg-message odg-msg-err";
            }

            pnlModalLiqIva.Visible = true;
        }

        protected void EnviarLiqCliente_Click(object sender, EventArgs e)
        {
            int flujoId;
            if (!int.TryParse(hfFlujoLiqId.Value, out flujoId) || flujoId <= 0) return;
            try
            {
                PostLiquidacionIvaService.EnviarLiquidacionACliente(
                    flujoId, Usuario, txtCorreoLiqCliente.Text, txtAsuntoLiqCliente.Text, txtCuerpoLiqCliente.Text, txtCorreoLiqCc.Text);
                AbrirModalLiqIva(flujoId, "Liquidación enviada al cliente por correo. Estado actualizado a ENVIADA_CLIENTE (pendiente aceptación expresa).", true);
                CargarBandejaLiquidacionesIvaComercial();
            }
            catch (Exception ex) { AbrirModalLiqIva(flujoId, ex.Message, false); }
        }

        protected void DevolverLiqCobranzas_Click(object sender, EventArgs e)
        {
            int flujoId;
            if (!int.TryParse(hfFlujoLiqId.Value, out flujoId) || flujoId <= 0) return;
            try
            {
                PostLiquidacionIvaService.DevolverACobranzasParaCorreccion(flujoId, Usuario, txtMotivoDevLiq.Text);
                txtMotivoDevLiq.Text = string.Empty;
                AbrirModalLiqIva(flujoId, "Liquidación devuelta a Cobranzas para corrección (CORRECCION_SOLICITADA).", true);
                CargarBandejaLiquidacionesIvaComercial();
            }
            catch (Exception ex) { AbrirModalLiqIva(flujoId, ex.Message, false); }
        }

        protected void RegistrarAceptacionLiq_Click(object sender, EventArgs e)
        {
            int flujoId;
            if (!int.TryParse(hfFlujoLiqId.Value, out flujoId) || flujoId <= 0) return;
            try
            {
                if (!fuRespaldoAceptacionLiq.HasFile)
                    throw new InvalidOperationException("Seleccione el archivo de respaldo de aceptación del cliente.");
                int respaldoid = PostLiquidacionIvaService.RegistrarAceptacionCliente(
                    flujoId, Usuario, fuRespaldoAceptacionLiq.FileName, fuRespaldoAceptacionLiq.FileBytes, txtObsAceptacionLiq.Text);
                txtObsAceptacionLiq.Text = string.Empty;
                AbrirModalLiqIva(flujoId, "Aceptación del cliente registrada (Respaldo #" + respaldoid + "). Ya puede autorizar el cruce de saldos.", true);
                CargarBandejaLiquidacionesIvaComercial();
            }
            catch (Exception ex) { AbrirModalLiqIva(flujoId, ex.Message, false); }
        }

        protected void AutorizarCruceLiq_Click(object sender, EventArgs e)
        {
            int flujoId;
            if (!int.TryParse(hfFlujoLiqId.Value, out flujoId) || flujoId <= 0) return;
            try
            {
                int instId = PostLiquidacionIvaService.AutorizarCruceYAplicarCompensacion(flujoId, Usuario);
                AbrirModalLiqIva(flujoId, "Cruce de saldos aplicado en cartera e instrucción de pago #" + instId + " generada para Contabilidad.", true);
                CargarBandejaLiquidacionesIvaComercial();
            }
            catch (Exception ex) { AbrirModalLiqIva(flujoId, ex.Message, false); }
        }

        protected void btnDescargarInformeRentaOrden_Click(object sender, EventArgs e)
        {
            try
            {
                if (Usuario <= 0) throw new UnauthorizedAccessException("Inicie sesión para descargar el informe.");
                int ventaId;
                if (!int.TryParse(hfVenta.Value, out ventaId) || ventaId <= 0)
                    throw new InvalidOperationException("No se identificó la orden seleccionada.");

                DataTable datos = OrdenesDevolucionesGestionService.Consultar(Bandeja, Area, Usuario, "", ventaId);
                if (datos.Rows.Count != 1)
                    throw new InvalidOperationException("No tiene permisos para descargar el informe de esta orden.");

                DataRow fila = datos.Rows[0];
                int servicioId = fila.Table.Columns.Contains("ServicioId") && fila["ServicioId"] != DBNull.Value
                    ? Convert.ToInt32(fila["ServicioId"]) : 0;
                if (!OrdenesDevolucionesService.EsReclamoRentaId(servicioId))
                    throw new InvalidOperationException("El informe de diagnóstico aplica únicamente a Reclamo de Renta (68 / 69).");

                int ordenId = fila.Table.Columns.Contains("OrdenId") && fila["OrdenId"] != DBNull.Value
                    ? Convert.ToInt32(fila["OrdenId"])
                    : DevolucionDocumentalService.ObtenerOrdenIdPorVenta(ventaId);

                var informeFinal = RentaInformeDiagnosticoWordService.ObtenerInformeFinalEnviado(
                    AnalisisDocumentalRentaService.OrigenOrden, ordenId);
                if (informeFinal == null || informeFinal.Contenido == null || informeFinal.Contenido.Length == 0)
                    throw new InvalidOperationException("El informe de diagnóstico todavía no está disponible.");

                string nombreArchivo = Path.GetFileName((informeFinal.NombreArchivo ?? ("Informe_Diagnostico_Orden_" + ordenId + ".docx")).Replace("\"", ""));
                Response.Clear();
                Response.ClearHeaders();
                Response.ClearContent();
                Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
                Response.Cache.SetNoStore();
                Response.ContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                Response.AddHeader("Content-Disposition", "attachment; filename=\"" + nombreArchivo + "\"");
                Response.BinaryWrite(informeFinal.Contenido);
                Response.Flush();
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                MostrarMensajeModal(ex.Message, false);
            }
        }
    }
}
