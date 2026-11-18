using AspxMvc.Clases;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class GestionCartera : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();
        protected VentasBaja bandejaBajas;
        protected Panel pnlCarteraActiva;
        private bool? permisoBajas;
        private bool PuedeConsultarBajas()
        {
            if (!permisoBajas.HasValue)
                permisoBajas = BajaServicioAutorizacionService.PuedeGestionarVentasBaja(LeerEntero(Session["userId"]));
            return permisoBajas.Value;
        }

        protected override void OnPreRender(EventArgs e)
        {
            bool bajas = PuedeConsultarBajas() && ddlEstado.SelectedValue == "BAJAS";
            bandejaBajas.Visible = bajas;
            pnlCarteraActiva.Visible = !bajas;
            if (bajas) pnlActionModal.Visible = false;
            bandejaBajas.Cliente = string.IsNullOrWhiteSpace(txtCliente.Text) ? txtIdentificacion.Text : txtCliente.Text;
            base.OnPreRender(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!PuedeConsultarBajas() && !CobranzaAuthorization.PuedeVer(Session, "~/GestionTributaria/Cobranza/GestionCartera.aspx"))
            {
                Response.Redirect("~/Principal.aspx");
                return;
            }

            if (PuedeConsultarBajas() && ddlEstado.Items.FindByValue("BAJAS") == null)
                ddlEstado.Items.Add(new ListItem("Servicios dados de baja", "BAJAS"));
            if (!PuedeConsultarBajas())
                ddlEstado.Items.Remove(ddlEstado.Items.FindByValue("BAJAS"));

            if (!IsPostBack)
            {
                CargarResponsables();
                CargarEstadosMorosidad();
                MostrarEstadoEsquema();
                LimpiarDetalleSeleccionado();
                hfFiltroKpi.Value = "TOTAL";
                CargarIndicadores();
                CargarCartera();
                CargarSolicitudesCobranza();

                int idDocumento = LeerEntero(Request.QueryString["idDoc"]);
                int idCliente = LeerEntero(Request.QueryString["idCli"]);
                if (idDocumento > 0)
                {
                    DataRow documento = _dataAccess.ObtenerDetalleDocumento(idDocumento);
                    if (documento != null)
                        CargarDetalleCliente(LeerEntero(documento["IdCliente"]), idDocumento);
                }
                else if (idCliente > 0)
                {
                    CargarDetalleCliente(idCliente, 0);
                }
            }

            ConfigurarAccionesSegunPermisos();
            ConfigurarAutocompleteClientes();
        }

        protected bool VerSolicitudes => pnlSolicitudesCobranza.Visible && hfVistaCartera.Value == "solicitudes";

        private void CargarSolicitudesCobranza(bool procesarVencimientos = true)
        {
            pnlSolicitudesCobranza.Visible = SolicitudCobranzaService.EsquemaDisponible();
            if (procesarVencimientos && pnlSolicitudesCobranza.Visible && PuedeResponderSolicitudCobranza())
            {
                try { SolicitudCobranzaService.ProcesarVencimientos(); }
                catch (System.Data.SqlClient.SqlException ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Cobranza: no se pudieron procesar los vencimientos. Error SQL {0}.", ex.Number);
                }
            }
            DataTable solicitudes = pnlSolicitudesCobranza.Visible
                ? SolicitudCobranzaService.ObtenerBandejaCobranza()
                : null;
            int total = solicitudes?.Rows.Count ?? 0;
            int ultimaPagina = total == 0 ? 0 : (total - 1) / gvSolicitudesCobranza.PageSize;
            gvSolicitudesCobranza.PageIndex = Math.Min(gvSolicitudesCobranza.PageIndex, ultimaPagina);
            gvSolicitudesCobranza.DataSource = solicitudes;
            gvSolicitudesCobranza.DataBind();
            lblTotalSolicitudes.Text = total == 1 ? "1 solicitud" : total + " solicitudes";
        }

        protected bool PuedeResponderSolicitudCobranza()
        {
            return CobranzaAuthorization.PuedeGestionar(Session);
        }

        protected void gvSolicitudesCobranza_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            hfVistaCartera.Value = "solicitudes";
            gvSolicitudesCobranza.PageIndex = e.NewPageIndex;
            CargarSolicitudesCobranza(false);
        }

        protected void gvSolicitudesCobranza_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            bool aceptar = e.CommandName == "AceptarSolicitud";
            if (!aceptar && e.CommandName != "DevolverSolicitud")
                return;
            hfVistaCartera.Value = "solicitudes";
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("Su perfil no tiene permiso para responder solicitudes.");
                return;
            }
            GridViewRow fila = ((Control)e.CommandSource).NamingContainer as GridViewRow;
            TextBox comentario = fila == null ? null : fila.FindControl("txtComentarioRespuestaCobranza") as TextBox;
            string texto = comentario == null ? string.Empty : comentario.Text.Trim();
            if (!aceptar && string.IsNullOrWhiteSpace(texto))
            {
                MostrarMensaje("Ingrese el motivo antes de devolver la solicitud a Comercial.");
                return;
            }
            int solicitudId = LeerEntero(e.CommandArgument);
            int usuarioId = LeerEntero(Session["userId"]);
            bool respondida = SolicitudCobranzaService.ResponderDesdeCobranza(
                solicitudId, usuarioId, aceptar, texto);
            MostrarMensaje(respondida
                ? (aceptar
                    ? "Solicitud aceptada. La venta ya está disponible en la cartera de Cobranza."
                    : "Solicitud devuelta a Comercial para corrección.")
                : "No fue posible responder la solicitud; verifique que continúe pendiente.");
            CargarSolicitudesCobranza();
            CargarIndicadores();
            CargarCartera();
        }

        private void MostrarEstadoEsquema()
        {
            lblSchemaWarning.Visible = !_dataAccess.EsquemaCobranzaDisponible();
            lblSchemaWarning.Text = _dataAccess.ObtenerMensajeEsquema();
        }

        private void CargarResponsables()
        {
            ddlResponsable.DataSource = _dataAccess.ObtenerResponsablesCobranza();
            ddlResponsable.DataTextField = "usu_nombre";
            ddlResponsable.DataValueField = "usu_secuencial";
            ddlResponsable.DataBind();
            ddlResponsable.Items.Insert(0, new ListItem("Todos", "0"));
        }

        private void CargarEstadosMorosidad()
        {
            ddlMorosidad.DataSource = _dataAccess.ObtenerEstadosMorosidad();
            ddlMorosidad.DataTextField = "Descripcion";
            ddlMorosidad.DataValueField = "Descripcion";
            ddlMorosidad.DataBind();
            ddlMorosidad.Items.Insert(0, new ListItem("Todas", string.Empty));
        }

        private CobranzaFiltro CrearFiltro()
        {
            return new CobranzaFiltro
            {
                Cliente = txtCliente.Text.Trim(),
                ResponsableCobranzaId = LeerEntero(ddlResponsable.SelectedValue),
                Identificacion = txtIdentificacion.Text.Trim(),
                EstadoCobranza = ddlEstado.SelectedValue,
                RangoAntiguedad = ddlAntiguedad.SelectedValue,
                EstadoMorosidad = ddlMorosidad.SelectedValue,
                TipoCliente = ddlTipoCliente.SelectedValue,
                FechaDesde = LeerFecha(txtFechaDesde.Text),
                FechaHasta = LeerFecha(txtFechaHasta.Text),
                ConPromesaActiva = chkConPromesa.Checked,
                ConAcuerdoActivo = chkConAcuerdo.Checked,
                SinGestionReciente = chkSinGestion.Checked
            };
        }

        private void CargarIndicadores()
        {
            DataTable tabla = _dataAccess.ObtenerResumenGestionCartera();
            if (tabla.Rows.Count == 0)
                return;

            DataRow row = tabla.Rows[0];
            lblKpiTotal.Text = FormatearDinero(row["TotalPorCobrar"]);
            lblKpiTotalClientes.Text = FormatearClientes(row["ClientesTotal"]);
            lblKpi30.Text = FormatearDinero(row["Vencido30"]);
            lblKpi30Clientes.Text = FormatearClientes(row["Clientes30"]);
            lblKpi60.Text = FormatearDinero(row["Vencido60"]);
            lblKpi60Clientes.Text = FormatearClientes(row["Clientes60"]);
            lblKpi90.Text = FormatearDinero(row["Vencido90"]);
            lblKpi90Clientes.Text = FormatearClientes(row["Clientes90"]);
            lblKpiOlder.Text = FormatearDinero(row["VencidoMas90"]);
            lblKpiOlderClientes.Text = FormatearClientes(row["ClientesMas90"]);
            lblKpiCollected.Text = FormatearDinero(row["CobradoPendienteFacturar"]);
            lblKpiCollectedClientes.Text = FormatearClientes(row["ClientesCobradoPendienteFacturar"]);
        }

        private void CargarCartera()
        {
            if (ddlEstado.SelectedValue == "BAJAS") return;
            DataTable documentos = string.Equals(hfFiltroKpi.Value, "COBRADO", StringComparison.OrdinalIgnoreCase)
                ? _dataAccess.ObtenerCarteraCobradoPendienteFacturar()
                : _dataAccess.ObtenerCartera(CrearFiltro());
            DataTable clientes = CrearBandejaClientes(documentos);
            gvCartera.DataSource = clientes;
            gvCartera.DataBind();
            lblResultados.Text = clientes.Rows.Count == 1 ? "1 cliente" : clientes.Rows.Count + " clientes";

            if (clientes.Rows.Count > 0 && LeerEntero(hfClienteSeleccionado.Value) <= 0)
            {
                DataRow primero = clientes.Rows[0];
                CargarDetalleCliente(LeerEntero(primero["IdCliente"]), LeerEntero(primero["IdDocumentoCartera"]));
            }
        }

        private static DataTable CrearBandejaClientes(DataTable documentos)
        {
            DataTable clientes = new DataTable();
            clientes.Columns.Add("IdCliente", typeof(int));
            clientes.Columns.Add("IdDocumentoCartera", typeof(int));
            clientes.Columns.Add("Cliente", typeof(string));
            clientes.Columns.Add("Identificacion", typeof(string));
            clientes.Columns.Add("TipoCliente", typeof(string));
            clientes.Columns.Add("SaldoActual", typeof(decimal));
            clientes.Columns.Add("FechaVencimiento", typeof(DateTime));
            clientes.Columns.Add("DiasMora", typeof(int));
            clientes.Columns.Add("RangoAntiguedad", typeof(string));
            clientes.Columns.Add("EstadoCobranza", typeof(string));
            clientes.Columns.Add("ResponsableCobranza", typeof(string));
            clientes.Columns.Add("ServiciosPendientes", typeof(int));
            clientes.Columns.Add("PuntajePrioridad", typeof(decimal));
            clientes.Columns.Add("NivelPrioridad", typeof(string));

            Dictionary<int, DataRow> agrupados = new Dictionary<int, DataRow>();
            foreach (DataRow documento in documentos.Rows)
            {
                int idCliente = LeerEntero(documento["IdCliente"]);
                if (idCliente <= 0)
                    continue;

                DataRow cliente;
                if (!agrupados.TryGetValue(idCliente, out cliente))
                {
                    cliente = clientes.NewRow();
                    cliente["IdCliente"] = idCliente;
                    cliente["IdDocumentoCartera"] = LeerEntero(documento["IdDocumentoCartera"]);
                    cliente["Cliente"] = Texto(documento, "Cliente");
                    cliente["Identificacion"] = Texto(documento, "Identificacion");
                    cliente["TipoCliente"] = Texto(documento, "TipoCliente");
                    cliente["SaldoActual"] = 0m;
                    cliente["FechaVencimiento"] = DBNull.Value;
                    cliente["DiasMora"] = 0;
                    cliente["EstadoCobranza"] = Texto(documento, "EstadoCobranza");
                    cliente["ResponsableCobranza"] = Texto(documento, "ResponsableCobranza");
                    cliente["ServiciosPendientes"] = 0;
                    cliente["PuntajePrioridad"] = 0m;
                    cliente["NivelPrioridad"] = "BAJO";
                    clientes.Rows.Add(cliente);
                    agrupados.Add(idCliente, cliente);
                }

                cliente["SaldoActual"] = DecimalSeguro(cliente["SaldoActual"]) + DecimalSeguro(documento, "SaldoPendiente");
                cliente["ServiciosPendientes"] = LeerEntero(cliente["ServiciosPendientes"]) + 1;

                DateTime fecha;
                if (FechaSegura(documento, "FechaVencimiento", out fecha)
                    && (cliente["FechaVencimiento"] == DBNull.Value || fecha < Convert.ToDateTime(cliente["FechaVencimiento"])))
                    cliente["FechaVencimiento"] = fecha;

                int dias = EnteroSeguro(documento, "DiasMora");
                if (dias > LeerEntero(cliente["DiasMora"]))
                    cliente["DiasMora"] = dias;

                decimal puntaje = DecimalSeguro(documento, "PuntajePrioridad");
                if (puntaje >= DecimalSeguro(cliente["PuntajePrioridad"]))
                {
                    cliente["PuntajePrioridad"] = puntaje;
                    cliente["NivelPrioridad"] = Texto(documento, "NivelPrioridad");
                    cliente["IdDocumentoCartera"] = LeerEntero(documento["IdDocumentoCartera"]);
                    cliente["EstadoCobranza"] = Texto(documento, "EstadoCobranza");
                    cliente["ResponsableCobranza"] = Texto(documento, "ResponsableCobranza");
                }
            }

            foreach (DataRow cliente in clientes.Rows)
                cliente["RangoAntiguedad"] = CalcularRango(LeerEntero(cliente["DiasMora"]));

            DataView vista = clientes.DefaultView;
            vista.Sort = "PuntajePrioridad DESC, DiasMora DESC, SaldoActual DESC, Cliente ASC";
            return vista.ToTable();
        }

        protected void btnFiltrar_Click(object sender, EventArgs e)
        {
            hfVistaCartera.Value = "clientes";
            lblMessage.Visible = false;
            hfFiltroKpi.Value = string.Empty;
            gvCartera.PageIndex = 0;
            LimpiarDetalleSeleccionado();
            CargarCartera();
        }

        protected void btnLimpiarFiltros_Click(object sender, EventArgs e)
        {
            RestablecerFiltros();
            hfFiltroKpi.Value = "TOTAL";
            lblMessage.Visible = false;
            gvCartera.PageIndex = 0;
            LimpiarDetalleSeleccionado();
            CargarCartera();
        }

        protected void KpiFiltro_Command(object sender, CommandEventArgs e)
        {
            string filtro = Convert.ToString(e.CommandArgument).Trim().ToUpperInvariant();
            RestablecerFiltros();
            hfFiltroKpi.Value = filtro;

            if (filtro == "1-30" || filtro == "31-60" || filtro == "61-90" || filtro == "90+")
                ddlAntiguedad.SelectedValue = filtro;

            gvCartera.PageIndex = 0;
            LimpiarDetalleSeleccionado();
            CargarCartera();
            MostrarMensaje("Filtro rápido aplicado: " + NombreFiltroKpi(filtro) + ".");
        }

        private void RestablecerFiltros()
        {
            hfVistaCartera.Value = "clientes";
            txtCliente.Text = string.Empty;
            txtIdentificacion.Text = string.Empty;
            ddlResponsable.SelectedIndex = 0;
            ddlEstado.SelectedIndex = 0;
            ddlAntiguedad.SelectedIndex = 0;
            ddlMorosidad.SelectedIndex = 0;
            ddlTipoCliente.SelectedIndex = 0;
            txtFechaDesde.Text = string.Empty;
            txtFechaHasta.Text = string.Empty;
            chkConPromesa.Checked = false;
            chkConAcuerdo.Checked = false;
            chkSinGestion.Checked = false;
        }

        public string CssKpiActivo(string filtro)
        {
            return string.Equals(hfFiltroKpi.Value, filtro, StringComparison.OrdinalIgnoreCase) ? "kpi-active" : string.Empty;
        }

        private static string NombreFiltroKpi(string filtro)
        {
            switch (filtro)
            {
                case "1-30": return "vencido de 0 a 30 días";
                case "31-60": return "vencido de 31 a 60 días";
                case "61-90": return "vencido de 61 a 90 días";
                case "90+": return "más de 90 días";
                case "COBRADO": return "cobrado pendiente de facturar";
                default: return "total por cobrar";
            }
        }

        protected void gvCartera_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvCartera.PageIndex = e.NewPageIndex;
            CargarCartera();
        }

        protected void gvCartera_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SeleccionarCliente")
                return;

            string[] valores = Convert.ToString(e.CommandArgument).Split('|');
            int idCliente = valores.Length > 0 ? LeerEntero(valores[0]) : 0;
            int idDocumento = valores.Length > 1 ? LeerEntero(valores[1]) : 0;
            if (idCliente > 0)
                CargarDetalleCliente(idCliente, idDocumento);
        }

        private void CargarDetalleCliente(int idCliente, int idDocumentoPreferido)
        {
            DataTable documentos = _dataAccess.ObtenerDocumentosCliente(idCliente);
            if (documentos.Rows.Count == 0)
                return;

            int idDocumento = idDocumentoPreferido;
            if (idDocumento <= 0)
                idDocumento = LeerEntero(documentos.Rows[0]["IdDocumentoCartera"]);

            DataRow detalle = _dataAccess.ObtenerDetalleDocumento(idDocumento);
            if (detalle == null || LeerEntero(detalle["IdCliente"]) != idCliente)
            {
                idDocumento = LeerEntero(documentos.Rows[0]["IdDocumentoCartera"]);
                detalle = _dataAccess.ObtenerDetalleDocumento(idDocumento);
            }
            if (detalle == null)
                return;

            hfDocumentoSeleccionado.Value = idDocumento.ToString();
            hfClienteSeleccionado.Value = idCliente.ToString();
            lblCliente.Text = Texto(detalle, "Cliente");
            lblClienteAccion.Text = Texto(detalle, "Cliente");
            lblIdentificacion.Text = Texto(detalle, "Identificacion");
            lblTipoClienteDetalle.Text = Texto(detalle, "TipoCliente");

            decimal saldo = 0m;
            int diasMora = 0;
            DateTime? vencimiento = null;
            foreach (DataRow documento in documentos.Rows)
            {
                saldo += DecimalSeguro(documento, "SaldoPendiente");
                diasMora = Math.Max(diasMora, EnteroSeguro(documento, "DiasMora"));
                DateTime fecha;
                if (FechaSegura(documento, "FechaVencimiento", out fecha) && (!vencimiento.HasValue || fecha < vencimiento.Value))
                    vencimiento = fecha;
            }

            lblSaldo.Text = FormatearDinero(saldo);
            lblDiasMora.Text = diasMora.ToString();
            lblVencimiento.Text = vencimiento.HasValue ? vencimiento.Value.ToString("dd/MM/yyyy") : "-";
            lblMorosidad.Text = TextoRango(CalcularRango(diasMora));
            lblResponsableDetalle.Text = Texto(detalle, "ResponsableCobranza");
            lblTotalServicios.Text = documentos.Rows.Count.ToString();

            string celular = ObtenerTextoDetalle(detalle, "TelefonoMovilCobranza", "celular");
            string telefono = ObtenerTextoDetalle(detalle, "TelefonoFijoCobranza", "telefonoConvencional");
            string correo = ObtenerTextoDetalle(detalle, "CorreoCobranza", "correo");
            string numeroPrincipal = !string.IsNullOrWhiteSpace(celular) ? celular : telefono;
            string numeroMarcacion = LimpiarTelefono(numeroPrincipal);
            string numeroWhatsapp = NormalizarTelefonoWhatsapp(numeroMarcacion);
            hfTelefonoCliente.Value = string.IsNullOrWhiteSpace(numeroPrincipal) ? string.Empty : numeroPrincipal.Trim();

            ConfigurarEnlace(hlTelefono, string.Empty, false, "Las llamadas se marcan manualmente desde un celular personal.", false);
            ConfigurarEnlace(hlWhatsapp, "https://wa.me/" + numeroWhatsapp, !string.IsNullOrWhiteSpace(numeroWhatsapp), "El cliente no tiene teléfono registrado.", true);
            ConfigurarEnlace(hlCorreo, "mailto:" + correo, !string.IsNullOrWhiteSpace(correo), "El cliente no tiene correo registrado.", true);
            ConfigurarEnlace(hlEstadoCuenta, "~/GestionTributaria/Cobranza/EstadoCuenta.aspx?idCli=" + idCliente, true, string.Empty, false);
            ConfigurarEnlace(hlRegistrarPago, "~/GestionTributaria/Cobranza/RegistroPago.aspx?idCli=" + idCliente + "&idDoc=" + idDocumento, UsuarioPuedeRegistrarPago(), "No tiene permisos para registrar pagos.", false);

            DataTable servicios = _dataAccess.ObtenerDocumentosSelector(idCliente);
            gvDocumentosCliente.DataSource = servicios;
            gvDocumentosCliente.DataBind();
            CargarDocumentosAccion(documentos, idDocumento);

            DataTable historial = _dataAccess.ObtenerHistorialGestiones(0, idCliente);
            rpHistorial.DataSource = historial;
            rpHistorial.DataBind();
            lblHistorialVacio.Visible = historial.Rows.Count == 0;
            lblUltimaGestion.Text = historial.Rows.Count == 0
                ? "Sin gestiones"
                : Texto(historial.Rows[0], "TipoGestion") + " · " + Texto(historial.Rows[0], "Resultado");

            ConfigurarAccionesCliente(true);
        }

        protected void gvDocumentosCliente_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
                return;

            DataRowView vista = e.Row.DataItem as DataRowView;
            if (vista == null)
                return;

            DataRow servicio = vista.Row;
            decimal saldoPendiente = DecimalSeguro(servicio, "SaldoPendiente");
            decimal montoPagado = DecimalSeguro(servicio, "MontoPagado");
            DateTime fechaVencimiento;

            if (saldoPendiente <= 0)
                e.Row.CssClass = "service-paid";
            else if (montoPagado > 0)
                e.Row.CssClass = "service-partial";
            else if (FechaSegura(servicio, "FechaVencimiento", out fechaVencimiento)
                && fechaVencimiento.Date < DateTime.Today)
                e.Row.CssClass = "service-overdue";
        }

        private void CargarDocumentosAccion(DataTable documentos, int seleccionado)
        {
            DataTable copia = documentos.Copy();
            if (!copia.Columns.Contains("DescripcionAccion"))
                copia.Columns.Add("DescripcionAccion", typeof(string));
            foreach (DataRow row in copia.Rows)
                row["DescripcionAccion"] = Texto(row, "NumeroDocumento") + " · " + FormatearDinero(DecimalSeguro(row, "SaldoPendiente"));

            ddlDocumentoAccion.DataSource = copia;
            ddlDocumentoAccion.DataTextField = "DescripcionAccion";
            ddlDocumentoAccion.DataValueField = "IdDocumentoCartera";
            ddlDocumentoAccion.DataBind();
            ListItem item = ddlDocumentoAccion.Items.FindByValue(seleccionado.ToString());
            if (item != null)
                ddlDocumentoAccion.SelectedValue = seleccionado.ToString();
        }

        public string CssRango(object valor)
        {
            switch (Convert.ToString(valor))
            {
                case "1-30": return "bucket-30";
                case "31-60": return "bucket-60";
                case "61-90": return "bucket-90";
                case "90+": return "bucket-older";
                default: return "bucket-current";
            }
        }

        public string TextoRango(object valor)
        {
            switch (Convert.ToString(valor))
            {
                case "1-30": return "Vencido 0 - 30 días";
                case "31-60": return "Vencido 31 - 60 días";
                case "61-90": return "Vencido 61 - 90 días";
                case "90+": return "Más de 90 días";
                default: return "Vigente";
            }
        }

        public string FormatearProximaGestion(object valor)
        {
            DateTime fecha;
            return DateTime.TryParse(Convert.ToString(valor), out fecha) ? "Siguiente acción: " + fecha.ToString("dd/MM/yyyy HH:mm") : string.Empty;
        }

        protected void btnAbrirAcciones_Click(object sender, EventArgs e)
        {
            if (LeerEntero(hfClienteSeleccionado.Value) <= 0)
            {
                MostrarMensaje("Seleccione primero un cliente de la cartera.");
                return;
            }

            accionesCobranza.Limpiar();
            hfAccionSeleccionada.Value = string.Empty;
            pnlSeleccionAccion.Visible = true;
            pnlRegistroAccion.Visible = false;
            pnlActionModal.Visible = true;
        }

        protected void btnCerrarAcciones_Click(object sender, EventArgs e)
        {
            pnlActionModal.Visible = false;
            pnlRegistroAccion.Visible = false;
            pnlSeleccionAccion.Visible = true;
        }

        protected void btnCambiarAccion_Click(object sender, EventArgs e)
        {
            hfAccionSeleccionada.Value = string.Empty;
            pnlSeleccionAccion.Visible = true;
            pnlRegistroAccion.Visible = false;
            pnlActionModal.Visible = true;
        }

        protected void Accion_Command(object sender, CommandEventArgs e)
        {
            string tipo = Convert.ToString(e.CommandArgument).Trim().ToUpperInvariant();
            if (tipo == "SUSPENSION" && !UsuarioPuedeSuspender())
            {
                MostrarMensaje("No tiene permisos para suspender servicios.");
                pnlActionModal.Visible = false;
                return;
            }
            if (tipo == "REGISTRAR_PAGO")
            {
                int idCliente = LeerEntero(hfClienteSeleccionado.Value);
                int idDocumento = LeerEntero(ddlDocumentoAccion.SelectedValue);
                Response.Redirect("~/GestionTributaria/Cobranza/RegistroPago.aspx?idCli=" + idCliente + "&idDoc=" + idDocumento);
                return;
            }

            accionesCobranza.Limpiar();
            accionesCobranza.TipoGestion = tipo;
            accionesCobranza.Resultado = ResultadoPredeterminado(tipo);
            hfAccionSeleccionada.Value = tipo;
            lblAccionSeleccionada.Text = NombreAccion(tipo);
            ConfigurarCanalAccion(tipo);
            pnlSeleccionAccion.Visible = false;
            pnlRegistroAccion.Visible = true;
            pnlActionModal.Visible = true;
        }

        protected void btnGuardarAccion_Click(object sender, EventArgs e)
        {
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("No tiene permisos para registrar gestiones de cobranza.");
                return;
            }

            int idDocumento = LeerEntero(ddlDocumentoAccion.SelectedValue);
            int idCliente = LeerEntero(hfClienteSeleccionado.Value);
            if (idCliente <= 0 || idDocumento <= 0)
            {
                MostrarMensaje("Seleccione un cliente y un servicio válido.");
                return;
            }

            try
            {
                _dataAccess.GuardarGestion(new CobranzaGestionInput
                {
                    IdDocumentoCartera = idDocumento,
                    IdCliente = idCliente,
                    TipoGestion = accionesCobranza.TipoGestion,
                    Resultado = accionesCobranza.Resultado,
                    Observacion = accionesCobranza.Observacion,
                    ProximaFechaGestion = accionesCobranza.ProximaFechaGestion,
                    EvidenciaUrl = accionesCobranza.EvidenciaUrl,
                    UsuarioGestion = LeerEntero(Session["userId"]),
                    FechaPromesa = accionesCobranza.FechaPromesa,
                    MontoPrometido = accionesCobranza.MontoPrometido,
                    MontoAcuerdo = accionesCobranza.MontoAcuerdo,
                    MontoInicial = accionesCobranza.MontoInicial,
                    NumeroCuotas = accionesCobranza.NumeroCuotas,
                    FechaRecordatorio = accionesCobranza.FechaRecordatorio,
                    AsuntoRecordatorio = accionesCobranza.AsuntoRecordatorio
                });

                accionesCobranza.Limpiar();
                pnlActionModal.Visible = false;
                CargarIndicadores();
                CargarCartera();
                CargarDetalleCliente(idCliente, idDocumento);
                MostrarMensaje("La gestión se guardó y ya aparece en el historial del cliente.");
            }
            catch (Exception ex)
            {
                pnlActionModal.Visible = true;
                pnlRegistroAccion.Visible = true;
                MostrarMensaje(ex.Message);
            }
        }

        private void ConfigurarCanalAccion(string tipo)
        {
            hlEjecutarCanal.Visible = false;
            pnlNumeroLlamada.Visible = false;
            pnlNumeroLlamada.CssClass = "call-number-card";
            lblNumeroLlamada.Text = string.Empty;

            if (tipo == "LLAMADA")
            {
                string numero = hfTelefonoCliente.Value.Trim();
                bool tieneNumero = !string.IsNullOrWhiteSpace(numero);
                lblNumeroLlamada.Text = tieneNumero ? numero : "Sin número registrado";
                pnlNumeroLlamada.CssClass = tieneNumero ? "call-number-card" : "call-number-card no-phone";
                pnlNumeroLlamada.Visible = true;
                return;
            }

            HyperLink origen = null;
            string texto = string.Empty;
            if (tipo == "WHATSAPP") { origen = hlWhatsapp; texto = "Abrir WhatsApp"; }
            else if (tipo == "CORREO") { origen = hlCorreo; texto = "Redactar correo"; }
            else if (tipo == "ESTADO_CUENTA") { origen = hlEstadoCuenta; texto = "Abrir estado de cuenta"; }

            if (origen != null && origen.Enabled && !string.IsNullOrWhiteSpace(origen.NavigateUrl))
            {
                hlEjecutarCanal.NavigateUrl = origen.NavigateUrl;
                hlEjecutarCanal.Target = origen.Target;
                hlEjecutarCanal.Text = texto + " ↗";
                hlEjecutarCanal.Visible = true;
            }
        }

        private static string ResultadoPredeterminado(string tipo)
        {
            switch (tipo)
            {
                case "SUSPENSION": return "SUSPENDIDO_SERVICIO";
                case "RECORDATORIO": return "RECONTACTAR";
                default: return "CONTACTADO";
            }
        }

        private static string NombreAccion(string tipo)
        {
            switch (tipo)
            {
                case "LLAMADA": return "Llamar";
                case "WHATSAPP": return "Mensaje WhatsApp";
                case "CORREO": return "Enviar correo";
                case "SUSPENSION": return "Suspender servicio";
                case "ACUERDO": return "Acuerdo de pago";
                case "RECORDATORIO": return "Generar recordatorio";
                case "ESTADO_CUENTA": return "Enviar estado de cuenta";
                default: return tipo;
            }
        }

        private void MostrarMensaje(string texto)
        {
            lblMessage.Text = texto;
            lblMessage.Visible = true;
        }

        private void ConfigurarAutocompleteClientes()
        {
            txtCliente.Attributes["list"] = "dlClientesGestionCartera";
            txtCliente.Attributes["autocomplete"] = "off";
            litClientesDatalist.Text = ConstruirDatalistClientes("dlClientesGestionCartera");
        }

        private string ConstruirDatalistClientes(string listId)
        {
            DataTable clientes = _dataAccess.ObtenerClientesCobranza();
            StringBuilder builder = new StringBuilder();
            builder.Append("<datalist id=\"").Append(listId).Append("\">");
            foreach (DataRow row in clientes.Rows)
                builder.Append("<option value=\"").Append(HttpUtility.HtmlEncode(Convert.ToString(row["Cliente"]))).Append("\"></option>");
            builder.Append("</datalist>");
            return builder.ToString();
        }

        private void ConfigurarAccionesSegunPermisos()
        {
            accionesCobranza.ConfigurarPermisos(UsuarioPuedeSuspender(), UsuarioPuedeRegistrarPago());
            btnAccionSuspension.Visible = UsuarioPuedeSuspender();
            btnAccionFacturar.Visible = UsuarioPuedeRegistrarPago();
            ConfigurarAccionesCliente(LeerEntero(hfClienteSeleccionado.Value) > 0);
        }

        private void ConfigurarAccionesCliente(bool hayClienteSeleccionado)
        {
            btnAbrirAcciones.Enabled = hayClienteSeleccionado && CobranzaAuthorization.PuedeGestionar(Session);
            if (hayClienteSeleccionado)
                return;

            ConfigurarEnlace(hlTelefono, string.Empty, false, "Seleccione un cliente para llamar.", false);
            ConfigurarEnlace(hlWhatsapp, string.Empty, false, "Seleccione un cliente para abrir WhatsApp.", true);
            ConfigurarEnlace(hlCorreo, string.Empty, false, "Seleccione un cliente para enviar correo.", true);
            ConfigurarEnlace(hlEstadoCuenta, string.Empty, false, "Seleccione un cliente para consultar su estado de cuenta.", false);
            ConfigurarEnlace(hlRegistrarPago, string.Empty, false, "Seleccione un cliente para registrar un pago.", false);
        }

        private void LimpiarDetalleSeleccionado()
        {
            hfDocumentoSeleccionado.Value = string.Empty;
            hfClienteSeleccionado.Value = string.Empty;
            hfAccionSeleccionada.Value = string.Empty;
            hfTelefonoCliente.Value = string.Empty;
            lblCliente.Text = "Seleccione un cliente";
            lblClienteAccion.Text = string.Empty;
            lblIdentificacion.Text = "-";
            lblSaldo.Text = "$ 0,00";
            lblVencimiento.Text = "-";
            lblDiasMora.Text = "0";
            lblMorosidad.Text = "-";
            lblTipoClienteDetalle.Text = "-";
            lblTotalServicios.Text = "0";
            lblResponsableDetalle.Text = "-";
            lblUltimaGestion.Text = "-";
            gvDocumentosCliente.DataSource = null;
            gvDocumentosCliente.DataBind();
            rpHistorial.DataSource = null;
            rpHistorial.DataBind();
            lblHistorialVacio.Visible = true;
            ddlDocumentoAccion.Items.Clear();
            pnlNumeroLlamada.Visible = false;
            lblNumeroLlamada.Text = string.Empty;
            pnlActionModal.Visible = false;
            ConfigurarAccionesCliente(false);
        }

        private bool UsuarioPuedeSuspender()
        {
            return CobranzaAuthorization.PuedeGestionar(Session);
        }

        private bool UsuarioPuedeRegistrarPago()
        {
            return CobranzaAuthorization.PuedeGestionar(Session);
        }

        private static void ConfigurarEnlace(HyperLink enlace, string url, bool habilitado, string mensajeNoDisponible, bool abrirNuevaVentana)
        {
            enlace.Enabled = habilitado;
            enlace.NavigateUrl = habilitado ? url : string.Empty;
            enlace.Target = habilitado && abrirNuevaVentana ? "_blank" : string.Empty;
            enlace.CssClass = habilitado ? string.Empty : "cob-link-disabled";
            enlace.ToolTip = habilitado ? string.Empty : mensajeNoDisponible;
        }

        private static int LeerEntero(object valor)
        {
            int resultado;
            int.TryParse(Convert.ToString(valor), out resultado);
            return resultado;
        }

        private static int EnteroSeguro(DataRow row, string columna)
        {
            return row.Table.Columns.Contains(columna) && row[columna] != DBNull.Value ? LeerEntero(row[columna]) : 0;
        }

        private static decimal DecimalSeguro(DataRow row, string columna)
        {
            return row.Table.Columns.Contains(columna) && row[columna] != DBNull.Value ? DecimalSeguro(row[columna]) : 0m;
        }

        private static decimal DecimalSeguro(object valor)
        {
            decimal resultado;
            decimal.TryParse(Convert.ToString(valor), out resultado);
            return resultado;
        }

        private static bool FechaSegura(DataRow row, string columna, out DateTime fecha)
        {
            fecha = DateTime.MinValue;
            return row.Table.Columns.Contains(columna) && row[columna] != DBNull.Value && DateTime.TryParse(Convert.ToString(row[columna]), out fecha);
        }

        private static string Texto(DataRow row, string columna)
        {
            return row.Table.Columns.Contains(columna) && row[columna] != DBNull.Value ? Convert.ToString(row[columna]) : string.Empty;
        }

        private static DateTime? LeerFecha(string valor)
        {
            DateTime fecha;
            return DateTime.TryParse(valor, out fecha) ? fecha.Date : (DateTime?)null;
        }

        private static string CalcularRango(int diasMora)
        {
            if (diasMora <= 0) return "VIGENTE";
            if (diasMora <= 30) return "1-30";
            if (diasMora <= 60) return "31-60";
            if (diasMora <= 90) return "61-90";
            return "90+";
        }

        private static string FormatearDinero(object valor)
        {
            return "$ " + DecimalSeguro(valor).ToString("N2");
        }

        private static string FormatearClientes(object valor)
        {
            int cantidad = LeerEntero(valor);
            return cantidad == 1 ? "1 cliente" : cantidad + " clientes";
        }

        private static string LimpiarTelefono(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return string.Empty;
            StringBuilder builder = new StringBuilder();
            foreach (char item in valor)
                if (char.IsDigit(item)) builder.Append(item);
            return builder.ToString();
        }

        private static string ObtenerTextoDetalle(DataRow detalle, params string[] columnas)
        {
            foreach (string columna in columnas)
            {
                if (!detalle.Table.Columns.Contains(columna) || detalle[columna] == DBNull.Value)
                    continue;
                string valor = Convert.ToString(detalle[columna]).Trim();
                if (!string.IsNullOrWhiteSpace(valor)) return valor;
            }
            return string.Empty;
        }

        private static string NormalizarTelefonoWhatsapp(string numero)
        {
            if (string.IsNullOrWhiteSpace(numero)) return string.Empty;
            string resultado = numero;
            if (resultado.StartsWith("00")) resultado = resultado.Substring(2);
            if (resultado.StartsWith("0")) return "593" + resultado.Substring(1);
            if (resultado.Length == 9 && resultado.StartsWith("9")) return "593" + resultado;
            return resultado;
        }
    }
}
