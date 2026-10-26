using System;
using System.Data;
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
        protected Label lblTitulo, lblMensaje, lblMensajeModal, lblCaso, lblImporteVenta, lblImporte, lblMensajeExpediente, lblAceptacionReclamo, lblPagoRegistrado, lblSaldoPendiente;
        protected TextBox txtFiltro, txtImporte, txtObservacion, txtNumero, txtMotivoRechazo;
        protected GridView gvOrdenes, gvHistorial, gvExpediente;
        protected Panel pnlContenido, pnlModal, pnlImporte, pnlPreanalisis, pnlDecision, pnlTramite, pnlDestino, pnlExpediente, pnlRechazoMotivo, pnlVisorModal, pnlResumenPago;
        protected HiddenField hfVenta, hfDocRechazoId;
        protected DropDownList ddlDecision, ddlDestino, ddlTipoDocumento;
        protected FileUpload archivo, fuDocumentoExpediente, fuComprobanteSri;
        protected HyperLink lnkEvidencia, lnkHistorial, lnkCartera, lnkLiquidacion;
        protected CheckBox chkEnLinea;
        protected Button btnGuardar, btnDevolver, btnEnviarDestino, btnCobranza, btnAnalisis, btnSeguimiento, btnSubirDocumento, btnConfirmarRechazo, btnCancelarRechazo, btnCerrarVisor;
        protected HtmlIframe ifrVisor;
        private int Usuario { get { int id; return int.TryParse(Convert.ToString(Session["userId"]), out id) ? id : 0; } }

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
            lblTitulo.Text = Bandeja == "ANALISIS" ? "Órdenes en Análisis — Preanálisis"
                : Bandeja == "ACEPTADAS" ? "Órdenes Aceptadas" : Bandeja == "COBRANZA" ? "Órdenes en Cobranza" : "Órdenes Devueltas";
            var manager = ScriptManager.GetCurrent(Page);
            if (manager != null)
            {
                foreach (var boton in new[] { btnGuardar, btnDevolver, btnEnviarDestino, btnCobranza, btnAnalisis, btnSeguimiento, btnSubirDocumento, btnConfirmarRechazo, btnCancelarRechazo, btnCerrarVisor })
                {
                    if (boton != null) manager.RegisterPostBackControl(boton);
                }
            }
            if (!Page.IsPostBack) Cargar();
        }

        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);
            if (Bandeja == "ANALISIS")
            {
                btnDevolver.Style["display"] = string.IsNullOrEmpty(ddlDestino.SelectedValue) ? "none" : "";
                ddlDestino.Attributes["onchange"] = "document.getElementById('" + btnDevolver.ClientID + "').style.display=this.value?'':'none';";
            }
            if (Page.IsPostBack)
                ScriptManager.RegisterStartupScript(this, GetType(), "ordenesGestionRespuesta",
                    "if(window.AppGlobalLoader){window.AppGlobalLoader.hide();}", true);
        }

        protected void Buscar(object sender, EventArgs e) { gvOrdenes.PageIndex = 0; Cargar(); }
        protected void Paginar(object sender, GridViewPageEventArgs e) { gvOrdenes.PageIndex = e.NewPageIndex; Cargar(); }
        protected void Cerrar(object sender, EventArgs e) { pnlModal.Visible = false; pnlVisorModal.Visible = false; Cargar(); }
        protected void Devolver(object sender, EventArgs e) { Ejecutar(sender, e); }
        protected void btnSeguimiento_Click(object sender, EventArgs e) { Ejecutar(btnSeguimiento, e); }

        private void Cargar()
        {
            try
            {
                if (!OrdenesDevolucionesGestionService.EstructuraDisponible())
                {
                    pnlContenido.Visible = false;
                    Mensaje("Ejecute manualmente " + OrdenesDevolucionesGestionService.Script + " para habilitar estas etapas.");
                    return;
                }
                gvOrdenes.DataSource = OrdenesDevolucionesGestionService.Consultar(Bandeja, Area, Usuario, txtFiltro.Text);
                gvOrdenes.DataBind();
            }
            catch (Exception ex) { pnlContenido.Visible = false; Mensaje(ex.Message); }
        }

        protected void Gestionar(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Gestionar") return;
            int venta;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out venta)) return;
            AbrirGestion(venta);
        }

        public void AbrirGestion(int venta)
        {
            try
            {
                DataTable datos = OrdenesDevolucionesGestionService.Consultar(Bandeja, Area, Usuario, "", venta);
                if (datos.Rows.Count != 1) throw new InvalidOperationException("La orden ya cambió de etapa o está asignada a otro usuario.");
                DataRow fila = datos.Rows[0];
                hfVenta.Value = venta.ToString();
                lblCaso.Text = Server.HtmlEncode(Convert.ToString(fila["Cliente"]) + " · " + fila["Proceso"] + " · " + fila["Servicio"] + " · " + fila["Periodo"]);
                if (Bandeja == "ANALISIS") lblCaso.Text += Server.HtmlEncode(" · Responsable: " + Convert.ToString(Session["userName"]) + " · " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                ConfigurarImportes(fila);
                txtObservacion.Text = Convert.ToString(fila["Observaciones"]);
                txtNumero.Text = "";
                chkEnLinea.Checked = false;
                ddlDecision.SelectedValue = fila["Aceptacion"] == DBNull.Value ? "" : Convert.ToString(fila["Aceptacion"]);
                ddlDestino.SelectedIndex = 0;
                ConfigurarAcciones(fila);
                lnkEvidencia.NavigateUrl = Convert.ToString(fila["Evidencia"]);
                lnkEvidencia.Visible = !string.IsNullOrWhiteSpace(lnkEvidencia.NavigateUrl);
                lnkHistorial.NavigateUrl = "~/GestionTributaria/HistorialDevueltas.aspx?venta=" + venta;
                gvHistorial.DataSource = OrdenesDevolucionesGestionService.Historial(venta, Area, Usuario, Bandeja);
                gvHistorial.DataBind();

                pnlRechazoMotivo.Visible = false;
                pnlVisorModal.Visible = false;
                if (Convert.ToString(fila["Etapa"]) != "EN_SEGUIMIENTO" && PuedeGestionarExpedienteRenta(Bandeja) && OrdenesDevolucionesService.EsServicioRentaPorDescripcion(Convert.ToString(fila["Servicio"])))
                    CargarExpediente(venta);

                Mensaje("");
                pnlModal.Visible = true;
            }
            catch (Exception ex) { Mensaje(ex.Message); Cargar(); }
        }

        private void ConfigurarImportes(DataRow fila)
        {
            bool preanalisis = Bandeja == "ANALISIS";
            lblImporte.Text = preanalisis ? "Valor recuperable estimado (USD)" : "Valor total del servicio propuesto (USD)";
            lblImporteVenta.Text = "Total de la venta: USD " + Convert.ToDecimal(fila["TotalVenta"]).ToString("N2")
                + (fila["ValorRecuperable"] == DBNull.Value ? "" : " · Recuperable estimado: USD " + Convert.ToDecimal(fila["ValorRecuperable"]).ToString("N2"));
            txtImporte.Text = preanalisis ? (fila["ValorRecuperable"] == DBNull.Value ? "" : Convert.ToDecimal(fila["ValorRecuperable"]).ToString("0.00"))
                : (fila["ValorServicioPropuesto"] == DBNull.Value ? Convert.ToDecimal(fila["TotalVenta"]).ToString("0.00") : Convert.ToDecimal(fila["ValorServicioPropuesto"]).ToString("0.00"));
            pnlResumenPago.Visible = !preanalisis;
            lblPagoRegistrado.Text = Convert.ToDecimal(fila["PagoRegistrado"]).ToString("N2");
            lblSaldoPendiente.Text = Convert.ToDecimal(fila["SaldoPendiente"]).ToString("N2");
        }

        private void ConfigurarAcciones(DataRow fila)
        {
            // Visible devuelve false cuando el popup padre sigue cerrado; usar la etapa directamente.
            bool editaImporte = Bandeja == "ANALISIS" || Bandeja == "DEVUELTAS";
            bool aceptada = Bandeja == "DEVUELTAS" && Convert.ToString(fila["Etapa"]) == "ACEPTADA";
            pnlImporte.Visible = editaImporte;
            pnlPreanalisis.Visible = Bandeja == "ANALISIS";
            pnlDecision.Visible = Bandeja == "DEVUELTAS";
            bool seguimiento = Convert.ToString(fila["Etapa"]) == "EN_SEGUIMIENTO";
            pnlTramite.Visible = Bandeja == "ACEPTADAS" && !seguimiento;
            pnlExpediente.Visible = !seguimiento && PuedeGestionarExpedienteRenta(Bandeja)
                && OrdenesDevolucionesService.EsServicioRentaPorDescripcion(Convert.ToString(fila["Servicio"]));
            pnlDestino.Visible = Bandeja == "ANALISIS";
            btnGuardar.Visible = Bandeja == "DEVUELTAS";
            btnDevolver.Visible = Bandeja == "ANALISIS";
            btnDevolver.Text = "Enviar preanálisis";
            btnCobranza.Visible = aceptada;
            btnAnalisis.Visible = Bandeja == "COBRANZA" || aceptada;
            bool pagoPrevio = OrdenesDevolucionesGestionService.RequierePagoPrevio(OrdenesDevolucionesService.EsTerceraEdad(Convert.ToString(fila["Servicio"])), Convert.ToInt32(fila["Grupo"]), Convert.ToString(fila["condicionesPago"]));
            bool creditoHabilitado = OrdenesDevolucionesGestionService.CumpleAnticipoCredito(
                OrdenesDevolucionesService.EsTerceraEdad(Convert.ToString(fila["Servicio"])), Convert.ToString(fila["condicionesPago"]),
                Convert.ToDecimal(fila["TotalVenta"]), Convert.ToDecimal(fila["PagoRegistrado"]));
            bool retornoSinPago = Bandeja == "ACEPTADAS" && Convert.ToString(fila["Etapa"]) == "ORDENES_ACEPTADAS"
                && (!creditoHabilitado || (OrdenesDevolucionesService.EsTerceraEdad(Convert.ToString(fila["Servicio"]))
                    && Convert.ToInt32(fila["Grupo"]) == 2 && Convert.ToDecimal(fila["PagoRegistrado"]) < Convert.ToDecimal(fila["TotalVenta"])));
            btnCobranza.Visible = aceptada || retornoSinPago;
            btnAnalisis.Enabled = creditoHabilitado && (!pagoPrevio || (Bandeja == "COBRANZA"
                && Convert.ToDecimal(fila["TotalVenta"]) > 0 && Convert.ToDecimal(fila["PagoRegistrado"]) >= Convert.ToDecimal(fila["TotalVenta"])
                && fila["ValorServicioPropuesto"] != DBNull.Value && Convert.ToDecimal(fila["ValorServicioPropuesto"]) == Convert.ToDecimal(fila["TotalVenta"])));
            string bloqueoCredito = "Crédito requiere anticipo o pago confirmado mínimo del 50 % del total.";
            btnAnalisis.ToolTip = btnAnalisis.Enabled ? "Envío manual a Órdenes Aceptadas"
                : !creditoHabilitado ? bloqueoCredito : "Requiere pago completo confirmado por Cobranza.";
            btnSeguimiento.Visible = Bandeja == "ACEPTADAS" && !seguimiento;
            btnSeguimiento.Enabled = true;
            btnSeguimiento.ToolTip = "";
            lnkCartera.Visible = Bandeja == "COBRANZA" && (pagoPrevio || !creditoHabilitado) && Convert.ToDecimal(fila["PagoRegistrado"]) < Convert.ToDecimal(fila["TotalVenta"]);
            lnkCartera.NavigateUrl = "~/GestionTributaria/Cobranza/RegistroPago.aspx?idCli=" + Convert.ToInt32(fila["ClienteId"])
                + "&proceso=" + System.Web.HttpUtility.UrlEncode(Convert.ToString(fila["Proceso"]));
            lnkLiquidacion.Visible = seguimiento && fila["TramiteLiquidacionId"] != DBNull.Value
                && OrdenesDevolucionesService.EsServicioRentaPorDescripcion(Convert.ToString(fila["Servicio"]));
            lnkLiquidacion.NavigateUrl = "~/GestionTributaria/LiquidacionDevoluciones.aspx?idTramite=" + Convert.ToString(fila["TramiteLiquidacionId"]);
        }

        #region Expediente Documental (Fase 2 / Fase 3)

        private void CargarExpediente(int ventaId)
        {
            try
            {
                DataTable documentos = DevolucionDocumentalService.ObtenerDocumentosPorVenta(ventaId);
                DataRow[] cartas = documentos.Select("TipoDocumento = 'CARTA_AUTORIZACION'");
                if (cartas.Length == 0)
                    lblAceptacionReclamo.Text = "Autorización del reclamo: pendiente de carta firmada y validada.";
                else
                {
                    DataRow carta = cartas[0];
                    string estado = Convert.ToString(carta["EstadoDocumento"]);
                    if (DevolucionDocumentalService.TieneAceptacionReclamoRegistrada(estado))
                    {
                        string fecha = carta["FechaValidacion"] == DBNull.Value ? "" : Convert.ToDateTime(carta["FechaValidacion"]).ToString("dd/MM/yyyy HH:mm");
                        string usuario = Convert.ToString(carta["UsuarioValidoNombre"]);
                        lblAceptacionReclamo.Text = "Autorización del reclamo registrada por carta validada"
                            + (fecha.Length > 0 ? " el " + fecha : "")
                            + (usuario.Length > 0 ? " por " + Server.HtmlEncode(usuario) : "") + ".";
                    }
                    else if (estado == "RECHAZADO")
                        lblAceptacionReclamo.Text = "Autorización del reclamo pendiente: la carta requiere corrección.";
                    else
                        lblAceptacionReclamo.Text = "Autorización del reclamo pendiente: carta cargada, aún no validada.";
                }
                gvExpediente.DataSource = documentos;
                gvExpediente.DataBind();
                lblMensajeExpediente.Text = "";
            }
            catch (Exception ex)
            {
                gvExpediente.DataSource = null;
                gvExpediente.DataBind();
                lblMensajeExpediente.Text = ex.Message;
            }
        }

        private static bool PuedeGestionarExpedienteRenta(string bandeja)
        {
            return bandeja == "ANALISIS" || bandeja == "ACEPTADAS";
        }

        private void ExigirExpedienteRentaGestionable(int ventaId)
        {
            if (ventaId <= 0 || !PuedeGestionarExpedienteRenta(Bandeja))
                throw new InvalidOperationException("El expediente documental solo est\u00e1 disponible para Reclamos de Renta en An\u00e1lisis u \u00d3rdenes Aceptadas.");

            DataTable datos = OrdenesDevolucionesGestionService.Consultar(Bandeja, Area, Usuario, "", ventaId);
            if (datos.Rows.Count != 1 || !OrdenesDevolucionesService.EsServicioRentaPorDescripcion(Convert.ToString(datos.Rows[0]["Servicio"])))
                throw new InvalidOperationException("La orden no corresponde a un Reclamo de Renta disponible en esta bandeja.");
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

        protected void Ejecutar(object sender, EventArgs e)
        {
            string rutaNueva = null;
            try
            {
                int venta;
                if (!int.TryParse(hfVenta.Value, out venta)) throw new InvalidOperationException("Seleccione una orden.");
                if (OrdenesDevolucionesGestionService.Consultar(Bandeja, Area, Usuario, "", venta).Rows.Count != 1)
                    throw new InvalidOperationException("La orden ya no está disponible en esta bandeja.");
                var boton = (Button)sender;
                string mensajeExito = "Gestión guardada correctamente. Consulte la bandeja de destino.";
                if (boton == btnGuardar || boton == btnEnviarDestino || boton == btnDevolver)
                {
                    string evidencia = SubirEvidencia(out rutaNueva);
                    decimal importe = OrdenesDevolucionesGestionService.Importe(txtImporte.Text, Bandeja == "ANALISIS");
                    if (Bandeja == "ANALISIS")
                    {
                        if (boton != btnGuardar && ddlDestino.SelectedValue == "") throw new InvalidOperationException("Seleccione el departamento manualmente.");
                        OrdenesDevolucionesGestionService.GuardarPreanalisis(venta, importe, txtObservacion.Text, evidencia, Usuario,
                            boton != btnGuardar ? ddlDestino.SelectedValue : null);
                        if (boton != btnGuardar)
                        {
                            string dpto = ddlDestino.SelectedValue == "COMERCIAL" ? "Comercial" : "Servicio al Cliente";
                            mensajeExito = "Preanálisis completado. La venta se dirigió al departamento de " + dpto + ".";
                        }
                        else
                        {
                            mensajeExito = "Preanálisis guardado correctamente en Análisis.";
                        }
                    }
                    else if (Bandeja == "DEVUELTAS")
                    {
                        string decision = ddlDecision.SelectedValue;
                        string destino = OrdenesDevolucionesGestionService.Decidir(venta, decision, importe, txtObservacion.Text, evidencia, Usuario, Area);
                        if (decision == "ACEPTADA")
                        {
                            if (destino == "COBRANZA")
                            {
                                mensajeExito = "Orden marcada como aceptada. La venta se dirigió al departamento de Cobranza para la gestión del cobro.";
                            }
                            else
                            {
                                string dpto = destino == "COMERCIAL" ? "Comercial" : "Servicio al Cliente";
                                mensajeExito = "Orden marcada como aceptada. La venta se encuentra en " + dpto + " (pendiente de envío a Análisis o Cobranza).";
                            }
                        }
                        else if (decision == "RECHAZADA")
                        {
                            string dpto = Area == "COMERCIAL" ? "Comercial" : "Servicio al Cliente";
                            mensajeExito = "Propuesta comercial registrada como rechazada en el departamento de " + dpto + ".";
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
                    mensajeExito = "Orden aceptada enviada correctamente al departamento de Análisis (Trámite SRI / Órdenes Aceptadas).";
                }
                else if (boton == btnSeguimiento)
                {
                    byte[] compBytes = (fuComprobanteSri != null && fuComprobanteSri.HasFile) ? fuComprobanteSri.FileBytes : null;
                    string compNombre = (fuComprobanteSri != null && fuComprobanteSri.HasFile) ? fuComprobanteSri.FileName : null;
                    OrdenesDevolucionesGestionService.EnviarASeguimientoConComprobante(venta, txtNumero.Text, chkEnLinea.Checked, compBytes, compNombre, Usuario);
                    mensajeExito = "Trámite registrado correctamente. La venta se dirigió al departamento de Seguimiento de Trámites SRI.";
                }
                else throw new InvalidOperationException("Acción no válida.");
                pnlModal.Visible = false;
                Mensaje(mensajeExito);
                Cargar();
            }
            catch (Exception ex)
            {
                if (rutaNueva != null && File.Exists(rutaNueva)) File.Delete(rutaNueva);
                Mensaje(ex.Message);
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
            string carpeta = Server.MapPath("~/Documentos/OrdenesDevoluciones");
            Directory.CreateDirectory(carpeta);
            string nombre = Guid.NewGuid().ToString("N") + extension;
            ruta = Path.Combine(carpeta, nombre);
            File.WriteAllBytes(ruta, bytes);
            return "~/Documentos/OrdenesDevoluciones/" + nombre;
        }

        private void Mensaje(string texto)
        {
            lblMensaje.Text = System.Web.HttpUtility.HtmlEncode(texto);
            lblMensajeModal.Text = lblMensaje.Text;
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
    }
}
