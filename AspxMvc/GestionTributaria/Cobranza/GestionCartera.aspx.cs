using AspxMvc.Clases;
using System;
using System.Data;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class GestionCartera : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!CobranzaAuthorization.PuedeVer(Session, "~/GestionTributaria/Cobranza/GestionCartera.aspx"))
            {
                Response.Redirect("~/Principal.aspx");
                return;
            }

            if (!IsPostBack)
            {
                CargarResponsables();
                CargarEstadosMorosidad();
                MostrarEstadoEsquema();
                CargarCartera();
                LimpiarDetalleSeleccionado();

                int idDocumento = LeerEntero(Request.QueryString["idDoc"]);
                int idCliente = LeerEntero(Request.QueryString["idCli"]);
                if (idDocumento > 0)
                    CargarDetalle(idDocumento);
                else if (idCliente > 0)
                    txtCliente.Text = _dataAccess.ObtenerNombreClienteCobranza(idCliente);
            }

            ConfigurarAccionesSegunPermisos();
            ConfigurarAutocompleteClientes();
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
            ddlResponsable.Items.Insert(0, new ListItem("Todos los responsables", "0"));
        }

        private void CargarEstadosMorosidad()
        {
            ddlMorosidad.DataSource = _dataAccess.ObtenerEstadosMorosidad();
            ddlMorosidad.DataTextField = "Descripcion";
            ddlMorosidad.DataValueField = "Descripcion";
            ddlMorosidad.DataBind();
            ddlMorosidad.Items.Insert(0, new ListItem("Todas", string.Empty));
        }

        private void CargarCartera()
        {
            CobranzaFiltro filtro = new CobranzaFiltro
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

            DataTable cartera = _dataAccess.ObtenerCartera(filtro);
            gvCartera.DataSource = cartera;
            gvCartera.DataBind();
        }

        protected void btnFiltrar_Click(object sender, EventArgs e)
        {
            lblMessage.Visible = false;
            gvCartera.PageIndex = 0;
            LimpiarDetalleSeleccionado();
            CargarCartera();
        }

        protected void btnLimpiarFiltros_Click(object sender, EventArgs e)
        {
            txtCliente.Text = string.Empty;
            ddlResponsable.SelectedIndex = 0;
            ddlEstado.SelectedIndex = 0;
            ddlAntiguedad.SelectedIndex = 0;
            ddlMorosidad.SelectedIndex = 0;
            ddlTipoCliente.SelectedIndex = 0;
            txtFechaDesde.Text = string.Empty;
            txtFechaHasta.Text = string.Empty;
            txtIdentificacion.Text = string.Empty;
            chkConPromesa.Checked = false;
            chkConAcuerdo.Checked = false;
            chkSinGestion.Checked = false;
            lblMessage.Visible = false;
            gvCartera.PageIndex = 0;
            LimpiarDetalleSeleccionado();
            CargarCartera();
        }

        protected void gvCartera_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvCartera.PageIndex = e.NewPageIndex;
            CargarCartera();
        }

        protected void gvCartera_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SeleccionarDocumento")
                return;

            int idDocumento = LeerEntero(e.CommandArgument);

            if (idDocumento > 0)
                CargarDetalle(idDocumento);
        }

        private void CargarDetalle(int idDocumentoCartera)
        {
            DataRow detalle = _dataAccess.ObtenerDetalleDocumento(idDocumentoCartera);
            if (detalle == null)
                return;

            int idCliente = LeerEntero(detalle["IdCliente"]);
            hfDocumentoSeleccionado.Value = idDocumentoCartera.ToString();
            hfClienteSeleccionado.Value = idCliente.ToString();

            lblCliente.Text = Convert.ToString(detalle["Cliente"]);
            lblIdentificacion.Text = Convert.ToString(detalle["Identificacion"]);
            lblDocumento.Text = Convert.ToString(detalle["NumeroDocumento"]);
            lblSaldo.Text = string.Format("{0:N2}", detalle["SaldoPendiente"]);
            lblVencimiento.Text = FormatearFecha(detalle["FechaVencimiento"]);
            lblDiasMora.Text = Convert.ToString(detalle["DiasMora"]);
            lblMorosidad.Text = Convert.ToString(detalle.Table.Columns.Contains("EstadoMorosidad") ? detalle["EstadoMorosidad"] : "-");
            lblAccionSugerida.Text = Convert.ToString(detalle.Table.Columns.Contains("AccionSugerida") ? detalle["AccionSugerida"] : "-");
            lblPromesa.Text = FormatearPromesa(detalle);
            lblAcuerdo.Text = FormatearAcuerdo(detalle);
            lblResponsableDetalle.Text = Convert.ToString(detalle["ResponsableCobranza"]);
            lblEscalamiento.Text = Convert.ToString(detalle.Table.Columns.Contains("EscalamientoSugerido") ? detalle["EscalamientoSugerido"] : "COBRANZA");
            lblUltimaGestion.Text = FormatearUltimaGestion(detalle);

            string celular = ObtenerTextoDetalle(detalle, "TelefonoMovilCobranza", "celular");
            string telefono = ObtenerTextoDetalle(detalle, "TelefonoFijoCobranza", "telefonoConvencional");
            string correo = ObtenerTextoDetalle(detalle, "CorreoCobranza", "correo");

            string numeroPrincipal = !string.IsNullOrWhiteSpace(celular) ? celular : telefono;
            string numeroMarcacion = LimpiarTelefono(numeroPrincipal);
            string numeroWhatsapp = NormalizarTelefonoWhatsapp(numeroMarcacion);

            ConfigurarEnlace(hlTelefono, "tel:" + numeroMarcacion, !string.IsNullOrWhiteSpace(numeroMarcacion), "El cliente no tiene telefono registrado.", true);
            ConfigurarEnlace(hlWhatsapp, "https://wa.me/" + numeroWhatsapp, !string.IsNullOrWhiteSpace(numeroWhatsapp), "El cliente no tiene telefono registrado.", true);
            ConfigurarEnlace(hlCorreo, "mailto:" + correo, !string.IsNullOrWhiteSpace(correo), "El cliente no tiene correo registrado.", true);
            ConfigurarEnlace(hlEstadoCuenta, "~/GestionTributaria/Cobranza/EstadoCuenta.aspx?idCli=" + idCliente, true, string.Empty, false);
            ConfigurarEnlace(hlRegistrarPago, "~/GestionTributaria/Cobranza/RegistroPago.aspx?idCli=" + idCliente + "&idDoc=" + idDocumentoCartera, UsuarioPuedeRegistrarPago(), "No tiene permisos para registrar pagos.", false);
            ConfigurarAccionesCliente(true);

            gvDocumentosCliente.DataSource = _dataAccess.ObtenerDocumentosCliente(idCliente);
            gvDocumentosCliente.DataBind();

            gvHistorial.DataSource = _dataAccess.ObtenerHistorialGestiones(idDocumentoCartera, idCliente);
            gvHistorial.DataBind();
        }

        public string CssMorosidad(object valor)
        {
            string estado = Convert.ToString(valor).Trim().ToUpperInvariant();
            switch (estado)
            {
                case "VIGENTE":
                    return "mora-vigente";
                case "MORA LEVE":
                    return "mora-leve";
                case "MORA MEDIA":
                    return "mora-media";
                case "MORA ALTA":
                    return "mora-alta";
                case "MORA CRITICA":
                    return "mora-critica";
                case "SUSPENDIDO":
                    return "mora-suspendido";
                case "EN DISPUTA":
                    return "mora-disputa";
                case "INCOBRABLE":
                    return "mora-incobrable";
                default:
                    return "mora-vigente";
            }
        }

        protected void btnGuardarAccion_Click(object sender, EventArgs e)
        {
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("No tiene permisos para registrar gestiones de cobranza.");
                return;
            }

            int idDocumento = LeerEntero(hfDocumentoSeleccionado.Value);
            int idCliente = LeerEntero(hfClienteSeleccionado.Value);
            if (idCliente <= 0)
            {
                MostrarMensaje("Seleccione primero un documento de la cartera.");
                return;
            }

            if (string.Equals(accionesCobranza.TipoGestion, "REGISTRAR_PAGO", StringComparison.OrdinalIgnoreCase))
            {
                Response.Redirect("~/GestionTributaria/Cobranza/RegistroPago.aspx?idCli=" + idCliente + "&idDoc=" + idDocumento);
                return;
            }

            if (string.Equals(accionesCobranza.TipoGestion, "SUSPENSION", StringComparison.OrdinalIgnoreCase) && !UsuarioPuedeSuspender())
            {
                MostrarMensaje("Solo los usuarios de cobranza tipo 14 pueden suspender o cancelar servicios.");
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
                CargarCartera();
                CargarDetalle(idDocumento);
                MostrarMensaje("La gestion de cobranza se guardo correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message);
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
            {
                builder.Append("<option value=\"")
                    .Append(HttpUtility.HtmlEncode(Convert.ToString(row["Cliente"])))
                    .Append("\"></option>");
            }

            builder.Append("</datalist>");
            return builder.ToString();
        }

        private static int LeerEntero(object valor)
        {
            int resultado;
            int.TryParse(Convert.ToString(valor), out resultado);
            return resultado;
        }

        private static DateTime? LeerFecha(string valor)
        {
            DateTime fecha;
            return DateTime.TryParse(valor, out fecha) ? fecha.Date : (DateTime?)null;
        }

        private static string FormatearFecha(object valor)
        {
            DateTime fecha;
            if (DateTime.TryParse(Convert.ToString(valor), out fecha))
                return fecha.ToString("dd/MM/yyyy");
            return "-";
        }

        private static string FormatearPromesa(DataRow row)
        {
            if (!row.Table.Columns.Contains("FechaPromesa") || row["FechaPromesa"] == DBNull.Value)
                return "Sin promesa activa";

            return FormatearFecha(row["FechaPromesa"]) + " / " + string.Format("{0:N2}", row["MontoPrometido"]);
        }

        private static string FormatearAcuerdo(DataRow row)
        {
            if (!row.Table.Columns.Contains("IdAcuerdo") || row["IdAcuerdo"] == DBNull.Value)
                return "Sin acuerdo activo";

            return string.Format("{0:N2}", row["MontoAcuerdo"]) + " / " + Convert.ToString(row["EstadoAcuerdo"]);
        }

        private static string FormatearUltimaGestion(DataRow row)
        {
            string tipo = row.Table.Columns.Contains("UltimaGestionTipo") ? Convert.ToString(row["UltimaGestionTipo"]) : string.Empty;
            string resultado = row.Table.Columns.Contains("UltimaGestionResultado") ? Convert.ToString(row["UltimaGestionResultado"]) : string.Empty;
            if (string.IsNullOrWhiteSpace(tipo) && string.IsNullOrWhiteSpace(resultado))
                return "Sin gestiones registradas";

            return (tipo + " / " + resultado).Trim(' ', '/');
        }

        private static string LimpiarTelefono(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return string.Empty;

            char[] permitidos = valor.ToCharArray();
            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            foreach (char item in permitidos)
            {
                if (char.IsDigit(item))
                    builder.Append(item);
            }
            return builder.ToString();
        }

        private static string ObtenerTextoDetalle(DataRow detalle, params string[] columnas)
        {
            foreach (string columna in columnas)
            {
                if (!detalle.Table.Columns.Contains(columna) || detalle[columna] == DBNull.Value)
                    continue;

                string valor = Convert.ToString(detalle[columna]).Trim();
                if (!string.IsNullOrWhiteSpace(valor))
                    return valor;
            }

            return string.Empty;
        }

        private static string NormalizarTelefonoWhatsapp(string numero)
        {
            if (string.IsNullOrWhiteSpace(numero))
                return string.Empty;

            string resultado = numero;
            if (resultado.StartsWith("00"))
                resultado = resultado.Substring(2);

            if (resultado.StartsWith("0"))
                return "593" + resultado.Substring(1);

            if (resultado.Length == 9 && resultado.StartsWith("9"))
                return "593" + resultado;

            return resultado;
        }

        private bool UsuarioPuedeSuspender()
        {
            return CobranzaAuthorization.PuedeGestionar(Session);
        }

        private bool UsuarioPuedeRegistrarPago()
        {
            return CobranzaAuthorization.PuedeGestionar(Session);
        }

        private void ConfigurarAccionesSegunPermisos()
        {
            accionesCobranza.ConfigurarPermisos(UsuarioPuedeSuspender(), UsuarioPuedeRegistrarPago());
            ConfigurarAccionesCliente(LeerEntero(hfClienteSeleccionado.Value) > 0);
        }

        private void LimpiarDetalleSeleccionado()
        {
            hfDocumentoSeleccionado.Value = string.Empty;
            hfClienteSeleccionado.Value = string.Empty;
            lblCliente.Text = "-";
            lblIdentificacion.Text = "-";
            lblDocumento.Text = "-";
            lblSaldo.Text = "0.00";
            lblVencimiento.Text = "-";
            lblDiasMora.Text = "0";
            lblMorosidad.Text = "-";
            lblAccionSugerida.Text = "-";
            lblPromesa.Text = "-";
            lblAcuerdo.Text = "-";
            lblResponsableDetalle.Text = "-";
            lblEscalamiento.Text = "-";
            lblUltimaGestion.Text = "-";
            gvDocumentosCliente.DataSource = null;
            gvDocumentosCliente.DataBind();
            gvHistorial.DataSource = null;
            gvHistorial.DataBind();
            ConfigurarAccionesCliente(false);
        }

        private void ConfigurarAccionesCliente(bool hayClienteSeleccionado)
        {
            bool puedeGestionar = hayClienteSeleccionado && CobranzaAuthorization.PuedeGestionar(Session);
            bool puedeRegistrarPago = puedeGestionar && UsuarioPuedeRegistrarPago();
            accionesCobranza.Visible = puedeGestionar;
            btnGuardarAccion.Visible = puedeGestionar;

            if (!hayClienteSeleccionado)
            {
                ConfigurarEnlace(hlTelefono, string.Empty, false, "Seleccione un cliente para llamar.", true);
                ConfigurarEnlace(hlWhatsapp, string.Empty, false, "Seleccione un cliente para abrir WhatsApp.", true);
                ConfigurarEnlace(hlCorreo, string.Empty, false, "Seleccione un cliente para enviar correo.", true);
                ConfigurarEnlace(hlEstadoCuenta, string.Empty, false, "Seleccione un cliente para consultar su estado de cuenta.", false);
            }

            if (!hayClienteSeleccionado || !puedeRegistrarPago)
                ConfigurarEnlace(hlRegistrarPago, string.Empty, false, hayClienteSeleccionado ? "No tiene permisos para registrar pagos." : "Seleccione un cliente para registrar un pago.", false);
        }

        private static void ConfigurarEnlace(HyperLink enlace, string url, bool habilitado, string mensajeNoDisponible, bool abrirNuevaVentana)
        {
            enlace.Enabled = habilitado;
            enlace.NavigateUrl = habilitado ? url : string.Empty;
            enlace.Target = habilitado && abrirNuevaVentana ? "_blank" : string.Empty;
            enlace.CssClass = habilitado ? string.Empty : "cob-link-disabled";
            enlace.ToolTip = habilitado ? string.Empty : mensajeNoDisponible;
        }
    }
}
