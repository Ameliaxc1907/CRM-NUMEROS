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

            if (!IsPostBack)
            {
                CargarResponsables();
                MostrarEstadoEsquema();
                CargarCartera();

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
            CargarCartera();
        }

        protected void btnLimpiarFiltros_Click(object sender, EventArgs e)
        {
            txtCliente.Text = string.Empty;
            ddlResponsable.SelectedIndex = 0;
            ddlEstado.SelectedIndex = 0;
            ddlAntiguedad.SelectedIndex = 0;
            ddlMorosidad.SelectedIndex = 0;
            txtIdentificacion.Text = string.Empty;
            chkConPromesa.Checked = false;
            chkConAcuerdo.Checked = false;
            chkSinGestion.Checked = false;
            lblMessage.Visible = false;
            CargarCartera();
        }

        protected void gvCartera_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SeleccionarDocumento")
                return;

            int rowIndex = Convert.ToInt32(e.CommandArgument);
            GridViewRow row = gvCartera.Rows[rowIndex];
            object dataKeyValue = gvCartera.DataKeys.Count > rowIndex && gvCartera.DataKeys[rowIndex] != null
                ? gvCartera.DataKeys[rowIndex].Value
                : null;
            int idDocumento = LeerEntero(dataKeyValue);

            if (idDocumento <= 0)
            {
                string documentoTexto = row.Cells.Count > 0 ? row.Cells[0].Text : string.Empty;
                idDocumento = BuscarIdDocumentoPorFila(rowIndex);
                if (idDocumento <= 0 && !string.IsNullOrWhiteSpace(documentoTexto))
                    idDocumento = LeerEntero(documentoTexto);
            }

            if (idDocumento > 0)
                CargarDetalle(idDocumento);
        }

        private int BuscarIdDocumentoPorFila(int rowIndex)
        {
            DataTable cartera = _dataAccess.ObtenerCartera(new CobranzaFiltro
            {
                Cliente = txtCliente.Text.Trim(),
                ResponsableCobranzaId = LeerEntero(ddlResponsable.SelectedValue),
                Identificacion = txtIdentificacion.Text.Trim(),
                    EstadoCobranza = ddlEstado.SelectedValue,
                    RangoAntiguedad = ddlAntiguedad.SelectedValue,
                    EstadoMorosidad = ddlMorosidad.SelectedValue,
                    ConPromesaActiva = chkConPromesa.Checked,
                    ConAcuerdoActivo = chkConAcuerdo.Checked,
                    SinGestionReciente = chkSinGestion.Checked
            });

            if (rowIndex >= 0 && rowIndex < cartera.Rows.Count)
                return LeerEntero(cartera.Rows[rowIndex]["IdDocumentoCartera"]);

            return 0;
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

            string celular = Convert.ToString(detalle.Table.Columns.Contains("celular") ? detalle["celular"] : string.Empty);
            string telefono = Convert.ToString(detalle.Table.Columns.Contains("telefonoConvencional") ? detalle["telefonoConvencional"] : string.Empty);
            string correo = Convert.ToString(detalle.Table.Columns.Contains("correo") ? detalle["correo"] : string.Empty);

            string numeroPrincipal = !string.IsNullOrWhiteSpace(celular) ? celular : telefono;
            hlTelefono.NavigateUrl = !string.IsNullOrWhiteSpace(numeroPrincipal) ? "tel:" + numeroPrincipal : "#";
            hlWhatsapp.NavigateUrl = !string.IsNullOrWhiteSpace(numeroPrincipal) ? "https://wa.me/" + LimpiarTelefono(numeroPrincipal) : "#";
            hlCorreo.NavigateUrl = !string.IsNullOrWhiteSpace(correo) ? "mailto:" + correo : "#";
            hlEstadoCuenta.NavigateUrl = "~/GestionTributaria/Cobranza/EstadoCuenta.aspx?idCli=" + idCliente;
            hlRegistrarPago.NavigateUrl = "~/GestionTributaria/Cobranza/RegistroPago.aspx?idCli=" + idCliente + "&idDoc=" + idDocumentoCartera;
            hlRegistrarPago.Visible = UsuarioPuedeRegistrarPago();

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

        private bool UsuarioPuedeSuspender()
        {
            return LeerEntero(Session["tipouser"]) == 14;
        }

        private bool UsuarioPuedeRegistrarPago()
        {
            return LeerEntero(Session["tipouser"]) == 14;
        }

        private void ConfigurarAccionesSegunPermisos()
        {
            accionesCobranza.ConfigurarPermisos(UsuarioPuedeSuspender(), UsuarioPuedeRegistrarPago());
            hlRegistrarPago.Visible = UsuarioPuedeRegistrarPago();
        }
    }
}
