using AspxMvc.Clases;
using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class RegistroPago : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();
        private static readonly string[] ExtensionesPermitidas = { ".pdf", ".jpg", ".jpeg", ".png" };
        private const int TamanoMaximoComprobante = 8 * 1024 * 1024;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!UsuarioPuedeRegistrarPago())
            {
                Response.Redirect("~/Principal.aspx");
                return;
            }

            if (!IsPostBack)
            {
                lblSchemaWarning.Visible = !_dataAccess.EsquemaPagosCobranzaDisponible();
                lblSchemaWarning.Text = _dataAccess.EsquemaPagosCobranzaDisponible()
                    ? string.Empty
                    : _dataAccess.ObtenerMensajeEsquemaPagos();

                int idCli = LeerEntero(Request.QueryString["idCli"]);
                if (idCli > 0)
                {
                    hfClienteId.Value = idCli.ToString();
                    txtCliente.Text = _dataAccess.ObtenerNombreClienteCobranza(idCli);
                }

                txtFechaPago.Text = DateTime.Today.ToString("yyyy-MM-dd");
                CargarDocumentos();
                CargarDetalleDocumento();
                CargarPagos();
            }

            ConfigurarAutocompleteClientes();
        }

        protected void txtCliente_TextChanged(object sender, EventArgs e)
        {
            CargarDocumentos();
            CargarDetalleDocumento();
            CargarPagos();
        }

        protected void ddlDocumento_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarDetalleDocumento();
            CargarPagos();
        }

        protected void btnGuardar_Click(object sender, EventArgs e)
        {
            if (!_dataAccess.EsquemaPagosCobranzaDisponible())
            {
                MostrarMensaje(_dataAccess.ObtenerMensajeEsquemaPagos());
                return;
            }

            string rutaFisica = string.Empty;
            try
            {
                int idCliente = ResolverClienteSeleccionado();
                int idDocumento = LeerEntero(ddlDocumento.SelectedValue);
                if (idCliente <= 0 || idDocumento <= 0)
                {
                    MostrarMensaje("Seleccione un cliente y documento valido.");
                    return;
                }

                DateTime fechaPago;
                if (!DateTime.TryParse(txtFechaPago.Text, out fechaPago))
                {
                    MostrarMensaje("Ingrese una fecha valida para el pago.");
                    return;
                }

                decimal monto;
                if (!decimal.TryParse(txtMonto.Text, NumberStyles.Any, CultureInfo.CurrentCulture, out monto))
                    decimal.TryParse(txtMonto.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out monto);

                if (monto <= 0)
                {
                    MostrarMensaje("El monto del pago debe ser mayor a cero.");
                    return;
                }

                CobranzaPagoInput input = new CobranzaPagoInput
                {
                    IdCliente = idCliente,
                    IdDocumentoCartera = idDocumento,
                    FechaPago = fechaPago,
                    MontoPagado = monto,
                    MetodoPago = ddlMetodoPago.SelectedValue,
                    Referencia = txtReferencia.Text.Trim(),
                    Observacion = txtObservacion.Text.Trim(),
                    UsuarioRegistro = LeerEntero(Session["userId"])
                };

                if (fuComprobante.HasFile)
                {
                    PrepararComprobante(input, out rutaFisica);
                    fuComprobante.SaveAs(rutaFisica);
                }

                _dataAccess.RegistrarPago(input);

                txtMonto.Text = string.Empty;
                txtReferencia.Text = string.Empty;
                txtObservacion.Text = string.Empty;
                ddlMetodoPago.SelectedIndex = 0;

                CargarDocumentos();
                if (ddlDocumento.Items.FindByValue(idDocumento.ToString()) != null)
                    ddlDocumento.SelectedValue = idDocumento.ToString();

                CargarDetalleDocumento();
                CargarPagos();
                MostrarMensaje("El pago se registro correctamente.");
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrWhiteSpace(rutaFisica) && File.Exists(rutaFisica))
                {
                    try
                    {
                        File.Delete(rutaFisica);
                    }
                    catch
                    {
                    }
                }

                MostrarMensaje(ex.Message);
            }
        }

        protected void gvPagos_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "AnularPago")
                return;

            try
            {
                int index = Convert.ToInt32(e.CommandArgument);
                int idPago = Convert.ToInt32(gvPagos.DataKeys[index].Value);
                int idDocumento = LeerEntero(ddlDocumento.SelectedValue);
                _dataAccess.AnularPago(idPago, LeerEntero(Session["userId"]), txtMotivoAnulacion.Text.Trim());
                txtMotivoAnulacion.Text = string.Empty;
                CargarDocumentos();
                if (ddlDocumento.Items.FindByValue(idDocumento.ToString()) != null)
                    ddlDocumento.SelectedValue = idDocumento.ToString();
                CargarDetalleDocumento();
                CargarPagos();
                MostrarMensaje("El pago se anulo y el saldo fue recalculado correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message);
            }
        }

        private void CargarDocumentos()
        {
            int idCliente = ResolverClienteSeleccionado();
            DataTable documentos = _dataAccess.ObtenerDocumentosPendientesPago(idCliente, EsCobroComercial());
            if (!documentos.Columns.Contains("Descripcion"))
                documentos.Columns.Add("Descripcion");

            foreach (DataRow row in documentos.Rows)
            {
                string numeroDocumento = Convert.ToString(row["NumeroDocumento"]);
                decimal saldo = row.Table.Columns.Contains("SaldoPendiente") && row["SaldoPendiente"] != DBNull.Value
                    ? Convert.ToDecimal(row["SaldoPendiente"])
                    : 0m;
                decimal montoOriginal = row.Table.Columns.Contains("MontoOriginal") && row["MontoOriginal"] != DBNull.Value
                    ? Convert.ToDecimal(row["MontoOriginal"])
                    : saldo;
                string servicio = row.Table.Columns.Contains("Servicio") ? Convert.ToString(row["Servicio"]) : string.Empty;
                row["Descripcion"] = numeroDocumento + " | " + (string.IsNullOrWhiteSpace(servicio) ? "Servicio sin registrar" : servicio)
                    + " | Saldo: " + montoOriginal.ToString("N2") + " | Pendiente: " + saldo.ToString("N2");
            }

            ddlDocumento.DataSource = documentos;
            ddlDocumento.DataTextField = "Descripcion";
            ddlDocumento.DataValueField = "IdDocumentoCartera";
            ddlDocumento.DataBind();
            ddlDocumento.Items.Insert(0, new ListItem("Seleccione un documento", "0"));

            int idDoc = LeerEntero(Request.QueryString["idDoc"]);
            if (idDoc > 0 && ddlDocumento.Items.FindByValue(idDoc.ToString()) != null)
                ddlDocumento.SelectedValue = idDoc.ToString();
            else
            {
                string numeroProceso = Convert.ToString(Request.QueryString["proceso"]).Trim();
                if (!String.IsNullOrWhiteSpace(numeroProceso))
                {
                    foreach (DataRow documento in documentos.Rows)
                    {
                        if (!String.Equals(Convert.ToString(documento["NumeroDocumento"]).Trim(), numeroProceso, StringComparison.OrdinalIgnoreCase))
                            continue;

                        string idDocumento = Convert.ToString(documento["IdDocumentoCartera"]);
                        if (ddlDocumento.Items.FindByValue(idDocumento) != null)
                            ddlDocumento.SelectedValue = idDocumento;
                        break;
                    }
                }
            }
        }

        private void CargarDetalleDocumento()
        {
            int idDocumento = LeerEntero(ddlDocumento.SelectedValue);
            if (idDocumento <= 0)
            {
                lblCliente.Text = txtCliente.Text.Trim();
                lblDocumento.Text = "-";
                lblMontoOriginal.Text = "0.00";
                lblSaldoPendiente.Text = "0.00";
                lblEstadoDocumento.Text = "-";
                lblFechaVencimiento.Text = "-";
                lblDiasMora.Text = "0";
                return;
            }

            DataRow detalle = _dataAccess.ObtenerDetalleDocumento(idDocumento);
            if (detalle == null)
                return;

            DataRow documentoSeleccionado = null;
            DataTable documentos = _dataAccess.ObtenerDocumentosPendientesPago(ResolverClienteSeleccionado(), EsCobroComercial());
            foreach (DataRow documento in documentos.Rows)
            {
                if (Convert.ToInt32(documento["IdDocumentoCartera"]) == idDocumento)
                {
                    documentoSeleccionado = documento;
                    break;
                }
            }

            lblCliente.Text = Convert.ToString(detalle["Cliente"]);
            string servicioDetalle = detalle.Table.Columns.Contains("Servicio") ? Convert.ToString(detalle["Servicio"]) : string.Empty;
            decimal montoOriginal = documentoSeleccionado == null
                ? LeerDecimal(detalle["MontoOriginal"])
                : LeerDecimal(documentoSeleccionado["MontoOriginal"]);
            decimal saldoPendiente = documentoSeleccionado == null
                ? LeerDecimal(detalle["SaldoPendiente"])
                : LeerDecimal(documentoSeleccionado["SaldoPendiente"]);
            lblDocumento.Text = Convert.ToString(detalle["NumeroDocumento"])
                + (string.IsNullOrWhiteSpace(servicioDetalle) ? string.Empty : " | " + servicioDetalle);
            lblMontoOriginal.Text = montoOriginal.ToString("N2");
            lblSaldoPendiente.Text = saldoPendiente.ToString("N2");
            ActualizarDescripcionDocumentoSeleccionado(idDocumento, Convert.ToString(detalle["NumeroDocumento"]), servicioDetalle, montoOriginal, saldoPendiente);
            lblEstadoDocumento.Text = Convert.ToString(detalle["EstadoCobranza"]);
            lblFechaVencimiento.Text = FormatearFecha(detalle["FechaVencimiento"]);
            lblDiasMora.Text = Convert.ToString(detalle["DiasMora"]);
        }

        private void ActualizarDescripcionDocumentoSeleccionado(int idDocumento, string numeroDocumento, string servicio, decimal montoOriginal, decimal saldoPendiente)
        {
            ListItem item = ddlDocumento.Items.FindByValue(idDocumento.ToString());
            if (item == null)
                return;

            item.Text = numeroDocumento + " | "
                + (string.IsNullOrWhiteSpace(servicio) ? "Servicio sin registrar" : servicio)
                + " | Saldo: " + montoOriginal.ToString("N2")
                + " | Pendiente: " + saldoPendiente.ToString("N2");
        }

        private void CargarPagos()
        {
            gvPagos.DataSource = _dataAccess.ObtenerPagosPorDocumento(LeerEntero(ddlDocumento.SelectedValue));
            gvPagos.DataBind();
        }

        private void PrepararComprobante(CobranzaPagoInput input, out string rutaFisica)
        {
            rutaFisica = string.Empty;
            string extension = Path.GetExtension(fuComprobante.FileName);
            if (string.IsNullOrWhiteSpace(extension))
                throw new InvalidOperationException("El comprobante debe tener una extension valida.");

            extension = extension.ToLowerInvariant();
            bool permitido = false;
            foreach (string item in ExtensionesPermitidas)
            {
                if (item == extension)
                {
                    permitido = true;
                    break;
                }
            }

            if (!permitido)
                throw new InvalidOperationException("Solo se permiten comprobantes en formato PDF, JPG, JPEG o PNG.");
            if (fuComprobante.PostedFile.ContentLength <= 0)
                throw new InvalidOperationException("El archivo del comprobante no contiene datos.");
            if (fuComprobante.PostedFile.ContentLength > TamanoMaximoComprobante)
                throw new InvalidOperationException("El comprobante supera el tamano maximo permitido de 8 MB.");

            string carpetaRelativa = "~/archivosCobranza/comprobantes/" + DateTime.Today.ToString("yyyyMM") + "/";
            string carpetaFisica = Server.MapPath(carpetaRelativa);
            if (!Directory.Exists(carpetaFisica))
                Directory.CreateDirectory(carpetaFisica);

            string nombreBase = "cob_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            string nombreArchivo = nombreBase + extension;

            rutaFisica = Path.Combine(carpetaFisica, nombreArchivo);
            input.NombreArchivo = nombreArchivo;
            input.RutaArchivo = carpetaRelativa + nombreArchivo;
            input.TipoArchivo = fuComprobante.PostedFile.ContentType;
            input.TamanoBytes = fuComprobante.PostedFile.ContentLength;
        }

        private bool UsuarioPuedeRegistrarPago()
        {
            if (CobranzaAuthorization.PuedeGestionar(Session))
                return true;

            int tipoUsuario = LeerEntero(Session["tipouser"]);
            return (tipoUsuario == 2 || tipoUsuario == 3)
                && string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase);
        }

        private bool EsCobroComercial()
        {
            int tipoUsuario = LeerEntero(Session["tipouser"]);
            return (tipoUsuario == 2 || tipoUsuario == 3)
                && string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase);
        }

        private void ConfigurarAutocompleteClientes()
        {
            txtCliente.Attributes["list"] = "dlClientesRegistroPago";
            txtCliente.Attributes["autocomplete"] = "off";
            txtCliente.Attributes["oninput"] = "cobranzaSyncAutocomplete('" + txtCliente.ClientID + "','" + hfClienteId.ClientID + "','dlClientesRegistroPago')";
            litClientesDatalist.Text = ConstruirDatalistClientes("dlClientesRegistroPago");
        }

        private int ResolverClienteSeleccionado()
        {
            int idCliente = LeerEntero(hfClienteId.Value);
            if (idCliente > 0)
            {
                string nombreCliente = _dataAccess.ObtenerNombreClienteCobranza(idCliente);
                if (string.Equals(nombreCliente, txtCliente.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                    return idCliente;

                hfClienteId.Value = string.Empty;
            }

            idCliente = _dataAccess.ObtenerIdClienteCobranza(txtCliente.Text.Trim());
            hfClienteId.Value = idCliente > 0 ? idCliente.ToString() : string.Empty;
            if (idCliente > 0)
                txtCliente.Text = _dataAccess.ObtenerNombreClienteCobranza(idCliente);

            return idCliente;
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
                    .Append("\" data-id=\"")
                    .Append(HttpUtility.HtmlAttributeEncode(Convert.ToString(row["IdCliente"])))
                    .Append("\"></option>");
            }

            builder.Append("</datalist>");
            return builder.ToString();
        }

        private void MostrarMensaje(string texto)
        {
            lblMessage.Text = texto;
            lblMessage.Visible = true;
        }

        private static int LeerEntero(object valor)
        {
            int resultado;
            int.TryParse(Convert.ToString(valor), out resultado);
            return resultado;
        }

        private static decimal LeerDecimal(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return 0m;

            decimal resultado;
            if (decimal.TryParse(Convert.ToString(valor), NumberStyles.Any, CultureInfo.CurrentCulture, out resultado)
                || decimal.TryParse(Convert.ToString(valor), NumberStyles.Any, CultureInfo.InvariantCulture, out resultado))
                return resultado;

            return 0m;
        }

        private static string FormatearFecha(object valor)
        {
            DateTime fecha;
            if (DateTime.TryParse(Convert.ToString(valor), out fecha))
                return fecha.ToString("dd/MM/yyyy");
            return "-";
        }
    }
}
