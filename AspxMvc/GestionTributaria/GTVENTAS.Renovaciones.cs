using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;
using AspxMvc.GestionTributaria;
using Telerik.Web.UI;

namespace AspxMvc
{
    public partial class GTVENTAS
    {
        protected Panel pnlRenovacion;
        protected PlaceHolder phRenovacionPopupHead;
        protected HyperLink lnkVolverRenovaciones;
        protected Label lblRenovacion;
        protected Literal litLoteRenovaciones;
        protected CheckBox chkRenovacionAceptada;
        protected Button btnGuardarBorradorRenovacion, btnConfirmarLoteRenovaciones;
        protected DropDownList ddlAccionRenovacion;
        private RenovacionPendiente renovacionActual;
        private bool? modoDevolucionRenovacion;
        private bool ventaRenovacionCreada;
        private bool procesandoLoteRenovaciones;
        private string ultimoMensajeRenovacion;
        protected bool EsSolicitudRenovacion { get { return Request.QueryString["renovacion"] != null || Request.QueryString["renovacionesLote"] != null; } }
        private int UsuarioRenovacion { get { return Convert.ToInt32(Session["userId"]); } }
        private JavaScriptSerializer SerializadorRenovacion { get { return new JavaScriptSerializer { MaxJsonLength = 1024 * 1024 }; } }

        public sealed class BorradorRenovacion
        {
            public string Proceso { get; set; }
            public int? Periodicidad { get; set; }
            public Dictionary<string, string> Campos { get; set; }
        }

        private void InicializarProteccionRenovacion()
        {
            if (EsSolicitudRenovacion) ViewStateUserKey = Session.SessionID;
        }

        private void InicializarRenovacion()
        {
            if (!EsSolicitudRenovacion) return;
            phRenovacionPopupHead.Visible = Request.QueryString["renovacionPopup"] == "1";
            if (phRenovacionPopupHead.Visible)
            {
                lnkVolverRenovaciones.Text = "Cerrar gestión";
                lnkVolverRenovaciones.Attributes["onclick"] = "return crmCerrarEditorRenovacion();";
            }
            pnlRenovacion.Visible = true;
            try
            {
                if (!RenovacionesService.ModuloPermitido(Context)) throw new InvalidOperationException("Acceso exclusivo desde Servicio al Cliente.");
                RenovacionesService.ExigirGestion(UsuarioRenovacion);
                if (EsModoCotizacion() || Request.QueryString["cotizacionId"] != null || Request.QueryString["oportunidadId"] != null)
                    throw new InvalidOperationException("La renovación debe abrirse desde su bandeja.");
                string lote = Request.QueryString["renovacionesLote"];
                if (lote != null)
                {
                    int[] ids = Session["RenovacionesLote|" + lote] as int[];
                    if (ids == null || ids.Length == 0) throw new InvalidOperationException("El lote venció. Vuelva a la bandeja.");
                    if (!IsPostBack)
                    {
                        var seleccion = RenovacionesService.Seleccionados(UsuarioRenovacion);
                        var versiones = new Dictionary<int, int>();
                        foreach (int id in ids)
                        {
                            try
                            {
                                var fila = RenovacionesService.Obtener(id, UsuarioRenovacion);
                                versiones.Add(id, fila.Version);
                                string motivo = !seleccion.Contains(id) ? "Ya no está seleccionada." : fila.MotivoNoProcesable;
                                litLoteRenovaciones.Text += ResultadoGestionRenovacion(fila, id, motivo ?? "Preparada para gestionar: " + fila.AccionVenta);
                            }
                            catch (InvalidOperationException ex) { litLoteRenovaciones.Text += ResultadoGestionRenovacion(null, id, ex.Message); }
                        }
                        ViewState["VersionesLoteRenovaciones"] = versiones;
                    }
                    lblRenovacion.Text = "Revise las renovaciones seleccionadas antes de confirmar. Solo se generarán las ventas preparadas y aceptadas; las demás conservarán su borrador y mostrarán el motivo.";
                    UpdatePanel1.Visible = false;
                    btnConfirmarLoteRenovaciones.Visible = true;
                    chkRenovacionAceptada.Visible = btnGuardarBorradorRenovacion.Visible = ddlAccionRenovacion.Visible = false;
                    if (Request.QueryString["auto"] == "1")
                    {
                        ConfirmarLoteRenovaciones_Click(this, EventArgs.Empty);
                    }
                    return;
                }
                int renovacion;
                if (!int.TryParse(Request.QueryString["renovacion"], out renovacion)) throw new InvalidOperationException("Renovación inválida.");
                renovacionActual = RenovacionesService.Obtener(renovacion, UsuarioRenovacion);
                if (renovacionActual.Devolucion != EsModoDevoluciones()) throw new InvalidOperationException("Abra el formulario correspondiente desde la bandeja de renovaciones.");
                if (!renovacionActual.Activa || (renovacionActual.Estado != "PENDIENTE" && renovacionActual.Estado != "CONFIRMADA")) throw new InvalidOperationException("La renovación está inactiva o ya fue gestionada.");
                if (!IsPostBack)
                {
                    CargarFormularioRenovacion(renovacionActual);
                    ViewState["VersionRenovacion"] = renovacionActual.Version;
                    chkRenovacionAceptada.Checked = renovacionActual.Aceptada;
                    bool esTerceraEdad = renovacionActual.ServicioId == 61;
                    bool esTerceraEdadNuevo = esTerceraEdad && !renovacionActual.EsClienteAntiguoTerceraEdad;
                    ddlAccionRenovacion.SelectedValue = renovacionActual.Devolucion
                        ? ((esTerceraEdad && renovacionActual.EsClienteAntiguoTerceraEdad) || (!esTerceraEdadNuevo && renovacionActual.AccionVenta == "PROCESAR") ? "PROCESAR" : "PREANALISIS")
                        : "NORMAL";
                }
                renovacionActual.Version = Convert.ToInt32(ViewState["VersionRenovacion"]);
                string notaGrupo61 = renovacionActual.ServicioId == 61
                    ? (renovacionActual.EsClienteAntiguoTerceraEdad
                        ? " · Cliente antiguo Tercera Edad (venta a crédito / PROCESAR directo hacia Análisis y cobro posterior a resolución/acreditación)."
                        : " · Cliente nuevo Tercera Edad (requiere preanálisis, aceptación y cobro en Cobranza previo al paso 3).")
                    : string.Empty;
                lblRenovacion.Text = HttpUtility.HtmlEncode("Renovación " + renovacionActual.Periodo.ToString("MM/yyyy") + " · Proceso original " + renovacionActual.Proceso + notaGrupo61 + " Guarde el borrador para conservar los cambios. La venta se generará desde Gestionar, después de seleccionarla y confirmar la aceptación del cliente.");
                ddlAccionRenovacion.Visible = renovacionActual.Devolucion;
                ddlAccionRenovacion.Items.FindByValue("NORMAL").Enabled = !renovacionActual.Devolucion;
                if (ddlAccionRenovacion.Items.FindByValue("PROCESAR") != null)
                    ddlAccionRenovacion.Items.FindByValue("PROCESAR").Enabled = !(renovacionActual.ServicioId == 61 && !renovacionActual.EsClienteAntiguoTerceraEdad);
                var preanalisisRenovacion = ddlAccionRenovacion.Items.FindByValue("PREANALISIS");
                if (preanalisisRenovacion != null)
                    preanalisisRenovacion.Enabled = renovacionActual.ServicioId != 61 || !renovacionActual.EsClienteAntiguoTerceraEdad;
                Button1.Visible = Button2.Visible = Button3.Visible = Button4.Visible = nuevo.Visible = btnAgregarOtroServicio.Visible = false;
                btnPreanalisisDevolucion.Visible = btnProcesarDevolucion.Visible = false;
                txtNombreC.Enabled = ddlServicios.Enabled = ddlServicioLinea.Enabled = false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Borrador de renovación: {0}", ex);
                lblRenovacion.Text = HttpUtility.HtmlEncode(ex is InvalidOperationException ? ex.Message : "No se pudo cargar la renovación. Revise los scripts y la conexión.");
                UpdatePanel1.Visible = false;
                chkRenovacionAceptada.Visible = btnGuardarBorradorRenovacion.Visible = btnConfirmarLoteRenovaciones.Visible = false;
            }
        }

        private void CargarFormularioRenovacion(RenovacionPendiente fila)
        {
            LimpiarServiciosPendientes();
            limpiar();
            var cliente = db.CLIENTES.Single(a => a.codCliente == fila.ClienteId && a.estado == "A");
            txtNombreC.Entries.Clear();
            txtNombreC.Entries.Add(new AutoCompleteBoxEntry(cliente.nombreRazonSocial, cliente.codCliente.ToString(CultureInfo.InvariantCulture)));
            lblIdCliente.Text = cliente.codCliente.ToString(CultureInfo.InvariantCulture);
            cagarParametrosCliente(cliente.codCliente);
            cargaFechaDeclaracionSRI();
            cargaServicio(fila.VentaPlantillaId);
            var original = db.GTCLIENTESSERVICIOS.Single(a => a.sec == fila.VentaPlantillaId);
            int meses = (fila.Periodo.Year - fila.MesPlantilla.Year) * 12 + fila.Periodo.Month - fila.MesPlantilla.Month;
            AjustarPeriodoRenovacion(txtAnioInicio, ddlMesInicio, original.anio, original.mes, meses);
            AjustarPeriodoRenovacion(txtAnioFinal, ddlMesFinal, original.anioHasta, original.mesHasta, meses);
            int anio;
            if (int.TryParse(txtAnioInicio.Text, out anio) && anio >= 2000 && anio <= 2100 && fila.ServicioId == 97)
                txtProyeccionAnioFiscal.SelectedDate = new DateTime(anio, 1, 1);
            txtFechaVenta.SelectedDate = DateTime.Today;
            txtFechaEntrega.SelectedDate = original.FechaEntrega.HasValue && original.FechaVenta.HasValue
                ? (DateTime?)DateTime.Today.AddDays(Math.Max(0, (original.FechaEntrega.Value.Date - original.FechaVenta.Value.Date).Days)) : null;
            lblIdVenta.Text = lblPago.Text = txtCotizacion.Text = lblNumProceso.Text = string.Empty;
            txtAnticipo.Text = "0";
            txtNumeroComprobante.Text = string.Empty;
            ddlBancoPago.ClearSelection();
            hfPatrimonialData.Value = "[]";
            foreach (GridDataItem item in rdgRequisitos.Items)
            {
                var si = item.FindControl("rdgSI") as RadioButton;
                var na = item.FindControl("rdgNA") as RadioButton;
                if (si != null) si.Checked = false;
                if (na != null) na.Checked = false;
            }
            int periodicidad = fila.PeriodicidadId;
            if (!string.IsNullOrEmpty(fila.Borrador))
            {
                var borrador = SerializadorRenovacion.Deserialize<BorradorRenovacion>(fila.Borrador);
                RestaurarCamposRenovacion(UpdatePanel1, borrador.Campos);
                lblNumProceso.Text = borrador.Proceso;
                string guardada;
                if (borrador.Periodicidad.HasValue) periodicidad = borrador.Periodicidad.Value;
                else if (borrador.Campos != null && borrador.Campos.TryGetValue(ddlPeriodicidad.UniqueID, out guardada))
                    int.TryParse(guardada, out periodicidad);
            }
            NormalizarVendedorCompartidoRenovacion();
            if (string.IsNullOrWhiteSpace(lblNumProceso.Text)) numProceso();
            AplicarPeriodicidadRenovacion(fila, periodicidad);
            // Nunca se restaura un ID de venta ni un pago desde el borrador.
            lblIdVenta.Text = lblPago.Text = txtCotizacion.Text = string.Empty;
            ConfigurarContratoServicio(false, 0);
            ActualizarResumenCliente();
        }

        private void NormalizarVendedorCompartidoRenovacion()
        {
            // Las plantillas antiguas pueden repetir al principal como compartido.
            // Se corrige solo la precarga de la nueva renovación, incluida la de sus borradores.
            int? principal = ObtenerIdVendedorPrincipal();
            if (principal.HasValue && v.validaNumInt(cbxVendedor2.SelectedValue) == principal.Value)
                cbxVendedor2.SelectedIndex = 0;
        }

        private void AplicarPeriodicidadRenovacion(RenovacionPendiente fila, int periodicidad)
        {
            string valor = periodicidad.ToString(CultureInfo.InvariantCulture);
            if (ddlPeriodicidad.Items.FindByValue(valor) == null)
                throw new InvalidOperationException("La periodicidad de esta renovación no está disponible en el catálogo.");
            ddlPeriodicidad.SelectedValue = valor;
            ddlPeriodicidad.Enabled = true;
            ViewState["PeriodicidadServicioOriginal"] = fila.ServicioId;
            ViewState["PeriodicidadOriginal"] = fila.PeriodicidadId;
            ViewState["PeriodicidadOriginalNula"] = false;
            if (rblDeclaracionIvaPeriodicidad != null)
            {
                string nombre = NormalizarTextoCotizacion(ddlPeriodicidad.SelectedItem.Text);
                if (rblDeclaracionIvaPeriodicidad.Items.FindByValue(nombre) != null)
                    rblDeclaracionIvaPeriodicidad.SelectedValue = nombre;
                rblDeclaracionIvaPeriodicidad.Enabled = true;
            }
            if (infoPeriodicidadComercial != null)
            {
                infoPeriodicidadComercial.Configurar(fila.ServicioId, periodicidad, ddlPeriodicidad.SelectedItem.Text);
                var opciones = infoPeriodicidadComercial.FindControl("opciones") as ListControl;
                if (opciones != null) opciones.Enabled = true;
            }
        }

        private static void AjustarPeriodoRenovacion(ListControl anios, ListControl meses, string anio, string mes, int incremento)
        {
            int y, m;
            if (!int.TryParse(anio, out y) || y < 1 || y > 9900) return;
            bool tieneMes = int.TryParse(mes, out m) && m >= 1 && m <= 12;
            DateTime fecha = new DateTime(y, tieneMes ? m : 1, 1).AddMonths(incremento);
            string valor = fecha.Year.ToString(CultureInfo.InvariantCulture);
            if (anios.Items.FindByValue(valor) == null) anios.Items.Add(new ListItem(valor, valor));
            anios.SelectedValue = valor;
            if (tieneMes && meses.Items.FindByValue(fecha.Month.ToString()) != null) meses.SelectedValue = fecha.Month.ToString();
        }

        private static void CapturarCamposRenovacion(Control raiz, Dictionary<string, string> campos)
        {
            foreach (Control control in raiz.Controls)
            {
                if (control is RadDatePicker) campos[control.UniqueID] = ((RadDatePicker)control).SelectedDate.HasValue ? ((RadDatePicker)control).SelectedDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";
                else if (control is TextBox && ((TextBox)control).TextMode != TextBoxMode.Password) campos[control.UniqueID] = ((TextBox)control).Text;
                else if (control is CheckBoxList) campos[control.UniqueID] = new JavaScriptSerializer().Serialize(((CheckBoxList)control).Items.Cast<ListItem>().Where(i => i.Selected).Select(i => i.Value).ToArray());
                else if (control is ListControl) campos[control.UniqueID] = ((ListControl)control).SelectedValue;
                else if (control is CheckBox) campos[control.UniqueID] = ((CheckBox)control).Checked ? "1" : "0";
                else if (control.ID == "hfPatrimonialData" || control.ID == "hfFacturacionElectronicaPlan") campos[control.UniqueID] = ((HiddenField)control).Value;
                else CapturarCamposRenovacion(control, campos);
            }
        }

        private static void RestaurarCamposRenovacion(Control raiz, Dictionary<string, string> campos)
        {
            foreach (Control control in raiz.Controls)
            {
                string valor;
                if (campos != null && campos.TryGetValue(control.UniqueID, out valor))
                {
                    if (control is RadDatePicker) ((RadDatePicker)control).SelectedDate = string.IsNullOrEmpty(valor) ? (DateTime?)null : DateTime.ParseExact(valor, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                    else if (control is TextBox && ((TextBox)control).TextMode != TextBoxMode.Password) ((TextBox)control).Text = valor;
                    else if (control is CheckBoxList)
                    {
                        var valores = new JavaScriptSerializer().Deserialize<string[]>(valor);
                        foreach (ListItem opcion in ((CheckBoxList)control).Items) opcion.Selected = valores.Contains(opcion.Value);
                    }
                    else if (control is ListControl && ((ListControl)control).Items.FindByValue(valor) != null) ((ListControl)control).SelectedValue = valor;
                    else if (control is CheckBox) ((CheckBox)control).Checked = valor == "1";
                    else if (control.ID == "hfPatrimonialData" || control.ID == "hfFacturacionElectronicaPlan") ((HiddenField)control).Value = valor;
                }
                else RestaurarCamposRenovacion(control, campos);
            }
        }

        protected void GuardarBorradorRenovacion_Click(object sender, EventArgs e)
        {
            try
            {
                if (renovacionActual == null || !RenovacionesService.ModuloPermitido(Context)) throw new InvalidOperationException("Renovación no disponible.");
                var revisado = new VentaServicioPendiente {
                    IdCliente = txtNombreC.Entries.Count == 1 ? v.validaNumInt(txtNombreC.Entries[0].Value) : 0,
                    IdServicio = v.validaNumInt(ddlServicios.SelectedValue), Periodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue), Proceso = lblNumProceso.Text
                };
                ValidarIdentidadRenovacion(new List<VentaServicioPendiente> { revisado });
                bool preanalisis = renovacionActual.Devolucion && ddlAccionRenovacion.SelectedValue == "PREANALISIS";
                if (chkRenovacionAceptada.Checked && !CapturarServicioActual(out revisado, true, preanalisis)) return;
                var campos = new Dictionary<string, string>();
                CapturarCamposRenovacion(UpdatePanel1, campos);
                var borrador = new BorradorRenovacion { Proceso = lblNumProceso.Text, Periodicidad = revisado.Periodicidad, Campos = campos };
                RenovacionesService.GuardarBorrador(renovacionActual, UsuarioRenovacion, SerializadorRenovacion.Serialize(borrador), chkRenovacionAceptada.Checked,
                    renovacionActual.Devolucion ? ddlAccionRenovacion.SelectedValue : "NORMAL");
                ViewState["VersionRenovacion"] = ++renovacionActual.Version;
                if (phRenovacionPopupHead.Visible)
                    ScriptManager.RegisterStartupScript(this, GetType(), "renovacionGestionada", "crmCerrarEditorRenovacion();", true);
                else
                {
                    Response.Redirect("~/GestionTributaria/Renovaciones.aspx?vista=GESTIONAR", false);
                    Context.ApplicationInstance.CompleteRequest();
                }
            }
            catch (Exception ex) { ErrorRenovacion(ex); }
        }

        private void ValidarIdentidadRenovacion(List<VentaServicioPendiente> servicios)
        {
            if (renovacionActual == null || servicios.Count != 1) throw new InvalidOperationException("La renovación debe contener únicamente su servicio original.");
            if (servicios[0].IdCliente != renovacionActual.ClienteId) throw new InvalidOperationException("El cliente no corresponde a esta renovación. Vuelva a abrirla desde la bandeja.");
            if (servicios[0].IdServicio != renovacionActual.ServicioId) throw new InvalidOperationException("El servicio no corresponde a esta renovación. Vuelva a abrirla desde la bandeja.");
            if ((servicios[0].Periodicidad != 4 && RenovacionesReglas.Meses(servicios[0].Periodicidad) == 0)
                || !Clases.PeriodicidadComercialServicio.Valida(servicios[0].IdServicio, servicios[0].Periodicidad, 0, 0))
                throw new InvalidOperationException("Seleccione una periodicidad permitida para el servicio de esta renovación.");
            if (string.IsNullOrWhiteSpace(servicios[0].Proceso) || servicios[0].Proceso == renovacionActual.Proceso)
                throw new InvalidOperationException("La renovación necesita un número de proceso nuevo. Vuelva a abrirla desde la bandeja.");
        }

        private void ValidarGuardadoRenovacion(List<VentaServicioPendiente> servicios, string estado)
        {
            if (!EsSolicitudRenovacion) return;
            if (Request.QueryString["renovacionesLote"] == null)
                throw new InvalidOperationException("Guarde el borrador y genere la venta desde Gestionar, seleccionando la renovación en su bandeja.");
            if (!RenovacionesService.ModuloPermitido(Context) || !chkRenovacionAceptada.Checked)
                throw new InvalidOperationException("Revise los datos y registre la aceptación del cliente antes de generar la venta.");
            if (estado == VentasFlujoService.EstadoIncompleta) throw new InvalidOperationException("Guarde el borrador de renovación antes de confirmar; no se creará una venta incompleta.");
            ValidarIdentidadRenovacion(servicios);
        }

        protected void ConfirmarLoteRenovaciones_Click(object sender, EventArgs e)
        {
            int creadas = 0, pendientes = 0;
            try
            {
                if (!RenovacionesService.ModuloPermitido(Context)) throw new InvalidOperationException("Sin permiso para renovar.");
                RenovacionesService.ExigirGestion(UsuarioRenovacion);
                var versiones = ViewState["VersionesLoteRenovaciones"] as Dictionary<int, int>;
                var ids = Session["RenovacionesLote|" + Request.QueryString["renovacionesLote"]] as int[];
                if (versiones == null || ids == null) throw new InvalidOperationException("Vuelva a revisar el lote desde Renovaciones.");
                var seleccion = RenovacionesService.Seleccionados(UsuarioRenovacion);
                litLoteRenovaciones.Text = string.Empty;
                foreach (int id in ids)
                {
                    RenovacionPendiente fila = null;
                    ventaRenovacionCreada = false;
                    try
                    {
                        fila = RenovacionesService.Obtener(id, UsuarioRenovacion);
                        string motivo = !seleccion.Contains(id) ? "Ya no está seleccionada." : fila.MotivoNoProcesable;
                        if (motivo == null && (!versiones.ContainsKey(id) || fila.Version != versiones[id])) motivo = "Los datos cambiaron después de la revisión; vuelva a revisarlos.";
                        if (motivo != null) throw new InvalidOperationException(motivo);
                        renovacionActual = fila;
                        modoDevolucionRenovacion = fila.Devolucion;
                        UpdatePanel1.Visible = true;
                        CargarFormularioRenovacion(fila);
                        chkRenovacionAceptada.Checked = true;
                        ultimoMensajeRenovacion = null;
                        procesandoLoteRenovaciones = true;
                        GuardarLoteServicios(EstadoPendienteAprobacion, fila.Devolucion
                            ? ((fila.ServicioId == 61 ? fila.EsClienteAntiguoTerceraEdad : fila.AccionVenta == "PROCESAR")
                                ? OrdenesDevolucionesService.EstadoProcesar : OrdenesDevolucionesService.EstadoPreanalisis)
                            : null);
                        if (!ventaRenovacionCreada) throw new InvalidOperationException(ultimoMensajeRenovacion ?? "No se generó la venta; revise los datos del formulario.");
                        creadas++;
                        litLoteRenovaciones.Text += ResultadoGestionRenovacion(fila, id, "Venta generada. " + ultimoMensajeRenovacion);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Trace.TraceWarning("Renovación del lote {0}: {1}", id, ex);
                        if (ventaRenovacionCreada)
                        {
                            creadas++;
                            litLoteRenovaciones.Text += ResultadoGestionRenovacion(fila, id, "Venta generada. Revise las acciones posteriores en el historial; se registró un aviso después del guardado.");
                        }
                        else
                        {
                            pendientes++;
                            litLoteRenovaciones.Text += ResultadoGestionRenovacion(fila, id, "Pendiente: " + (ex is InvalidOperationException ? ex.Message : "No se pudo generar la venta. Se conserva el borrador; revise el registro de errores."));
                        }
                    }
                    finally { procesandoLoteRenovaciones = false; }
                }
                Session.Remove("RenovacionesLote|" + Request.QueryString["renovacionesLote"]);
                string resumen = creadas + " venta(s) generada(s). " + pendientes + " renovación(es) pendiente(s). Revise el resultado de cada registro:";
                if (Session["AlertaRenovacionesPendientes"] != null)
                {
                    resumen = "<div class='ren-message' style='margin-bottom:12px;font-weight:700;'>" + HttpUtility.HtmlEncode(Convert.ToString(Session["AlertaRenovacionesPendientes"])) + "</div>" + resumen;
                    Session.Remove("AlertaRenovacionesPendientes");
                }
                lblRenovacion.Text = resumen;
            }
            catch (Exception ex) { ErrorRenovacion(ex); }
            finally { UpdatePanel1.Visible = false; btnConfirmarLoteRenovaciones.Enabled = false; }
        }

        private static string ResultadoGestionRenovacion(RenovacionPendiente fila, int id, string resultado)
        {
            string referencia = fila == null ? "Renovación #" + id : fila.Cliente + " · Proceso " + fila.Proceso + " · " + fila.Servicio + " · " + fila.Periodo.ToString("MM/yyyy");
            return "<li>" + HttpUtility.HtmlEncode(referencia + ": " + resultado) + "</li>";
        }

        private void ErrorRenovacion(Exception ex)
        {
            System.Diagnostics.Trace.TraceWarning("Gestión de renovación: {0}", ex);
            mostrarMensaje(ex is InvalidOperationException ? ex.Message : "No se pudo guardar la renovación. No se confirmó una nueva venta.");
        }
    }
}
