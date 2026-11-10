using AspxMvc.Clases;
using System;
using System.Collections.Generic;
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
        protected bool DesdePendientes => Request.QueryString["origen"] == "pendientes";
        private static readonly string[] ExtensionesPermitidas = { ".jpg", ".jpeg", ".jpe", ".png", ".gif", ".bmp", ".webp", ".tif", ".tiff" };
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
                txtFechaPago.Text = DateTime.Now.ToString("yyyy-MM-dd");
                txtFechaPagoGlobal.Text = DateTime.Now.ToString("yyyy-MM-dd");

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
                CargarPagosIngresados();
                CargarSolicitudCobranza();
                if (DesdePendientes && LeerEntero(Request.QueryString["idDoc"]) > 0 && ddlDocumento.SelectedValue == "0")
                    MostrarMensaje("El proceso seleccionado ya no tiene saldo disponible para registrar desde Pendientes.");
            }

            ConfigurarAutocompleteClientes();
            ConfigurarAutocompleteClientesGlobales();
        }

        protected void txtCliente_TextChanged(object sender, EventArgs e)
        {
            CargarDocumentos();
            CargarDetalleDocumento();
            CargarPagos();
            CargarSolicitudCobranza();
        }

        protected void ddlDocumento_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarDetalleDocumento();
            CargarPagos();
            CargarSolicitudCobranza();
        }

        protected void btnEnviarSolicitudCobranza_Click(object sender, EventArgs e)
        {
            int solicitudId = LeerEntero(pnlSolicitudCobranza.Attributes["data-solicitud"]);
            if (solicitudId <= 0 || string.IsNullOrWhiteSpace(txtComentarioSolicitudCobranza.Text))
            {
                MostrarMensaje("Ingrese un comentario antes de enviar la solicitud a Cobranza.");
                return;
            }
            int tipoUsuario = LeerEntero(Session["tipouser"]);
            bool puedeVerTodo = tipoUsuario == 1 || tipoUsuario == 7 || tipoUsuario == 13;
            bool enviada = SolicitudCobranzaService.EnviarACobranza(
                solicitudId, LeerEntero(Session["userId"]), puedeVerTodo, txtComentarioSolicitudCobranza.Text);
            MostrarMensaje(enviada ? "Solicitud enviada a Cobranza." : "No fue posible enviar la solicitud.");
            CargarSolicitudCobranza();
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
                TryLeerMonto(txtMonto.Text, out monto);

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

                _dataAccess.RegistrarPagoStandBy(input, EsCobroComercial(), DesdePendientes);

                txtMonto.Text = string.Empty;
                txtReferencia.Text = string.Empty;
                txtObservacion.Text = string.Empty;
                ddlMetodoPago.SelectedIndex = 0;

                CargarDocumentos();
                if (ddlDocumento.Items.FindByValue(idDocumento.ToString()) != null)
                    ddlDocumento.SelectedValue = idDocumento.ToString();

                CargarDetalleDocumento();
                CargarPagos();
                CargarPagosIngresados();
                MostrarMensaje("El pago ha sido registrado en Stand By y está pendiente de revisión.");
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

        private void CargarPagosIngresados()
        {
            gvPendientesIngresados.DataSource = _dataAccess.ObtenerPagosStandByPorUsuario("STAND_BY", LeerEntero(Session["userId"]));
            gvPendientesIngresados.DataBind();
        }

        protected void gvPendientesIngresados_RowEditing(object sender, GridViewEditEventArgs e)
        {
            gvPendientesIngresados.EditIndex = e.NewEditIndex;
            CargarPagosIngresados();
        }

        protected void gvPendientesIngresados_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e)
        {
            gvPendientesIngresados.EditIndex = -1;
            CargarPagosIngresados();
        }

        protected void gvPendientesIngresados_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            try
            {
                GridViewRow row = gvPendientesIngresados.Rows[e.RowIndex];
                int idValidacion = Convert.ToInt32(gvPendientesIngresados.DataKeys[e.RowIndex].Value);
                DateTime fecha;
                decimal monto;
                if (!DateTime.TryParse(((TextBox)row.FindControl("txtEditFecha")).Text, out fecha))
                    throw new InvalidOperationException("Ingrese una fecha valida.");
                if (!TryLeerMonto(((TextBox)row.FindControl("txtEditMonto")).Text, out monto))
                    throw new InvalidOperationException("Ingrese un monto valido.");

                _dataAccess.ActualizarPagoStandBy(idValidacion, fecha, monto,
                    ((DropDownList)row.FindControl("ddlEditMetodo")).SelectedValue,
                    ((TextBox)row.FindControl("txtEditReferencia")).Text,
                    ((TextBox)row.FindControl("txtEditObservacion")).Text,
                    LeerEntero(Session["userId"]), true);
                gvPendientesIngresados.EditIndex = -1;
                CargarDocumentos();
                CargarDetalleDocumento();
                CargarPagosIngresados();
                MostrarMensaje("El pago pendiente fue actualizado.");
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message);
            }
        }

        protected void gvPendientesIngresados_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EliminarPendiente")
                return;
            try
            {
                _dataAccess.EliminarPagoStandBy(Convert.ToInt32(e.CommandArgument), LeerEntero(Session["userId"]), true);
                gvPendientesIngresados.EditIndex = -1;
                CargarDocumentos();
                CargarDetalleDocumento();
                CargarPagosIngresados();
                MostrarMensaje("El pago pendiente fue eliminado.");
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message);
            }
        }
        private void CargarDocumentos()
        {
            int idCliente = ResolverClienteSeleccionado();
            DataTable documentos = ObtenerDocumentosParaCliente(idCliente);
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
            ddlDocumento.Items.Insert(0, new ListItem(idCliente > 0 && documentos.Rows.Count == 0 ? "Sin documentos con saldo disponible" : "Seleccione un documento", "0"));

            int idDoc = LeerEntero(Request.QueryString["idDoc"]);
            if (idDoc > 0 && ddlDocumento.Items.FindByValue(idDoc.ToString()) != null)
                ddlDocumento.SelectedValue = idDoc.ToString();
            else
            {
                string numeroProceso = (Request.QueryString["proceso"] ?? "").Trim();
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

            DataRow detalle = EsCobroComercial()
                ? _dataAccess.ObtenerDetalleDocumentoCobroComercial(idDocumento, DesdePendientes)
                : _dataAccess.ObtenerDetalleDocumento(idDocumento);
            if (detalle == null)
                return;

            DataRow documentoSeleccionado = null;
            DataTable documentos = ObtenerDocumentosParaCliente(ResolverClienteSeleccionado());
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

        private void CargarSolicitudCobranza()
        {
            pnlSolicitudCobranza.Visible = false;
            pnlSolicitudCobranza.Attributes.Remove("data-solicitud");
            if (!EsCobroComercial()) return;
            DataRow solicitud = SolicitudCobranzaService.ObtenerSolicitudPorDocumento(LeerEntero(ddlDocumento.SelectedValue));
            if (solicitud == null) return;
            string estado = Convert.ToString(solicitud["Estado"]);
            bool puedeEnviar = estado == SolicitudCobranzaService.PendienteComercial || estado == SolicitudCobranzaService.DevueltaComercial;
            pnlSolicitudCobranza.Visible = true;
            pnlSolicitudCobranza.Attributes["data-solicitud"] = Convert.ToString(solicitud["IdSolicitud"]);
            txtComentarioSolicitudCobranza.Visible = puedeEnviar;
            btnEnviarSolicitudCobranza.Visible = puedeEnviar;
            lblSolicitudCobranza.Text = estado == SolicitudCobranzaService.EnviadaCobranza
                ? "Solicitud enviada a Cobranza; esperando aceptaci?n."
                : estado == SolicitudCobranzaService.DevueltaComercial
                    ? "Cobranza devolvi? la solicitud: " + Convert.ToString(solicitud["ComentarioCobranza"])
                    : "Esta venta cumpli? el plazo comercial. Agregue un comentario para enviarla a Cobranza.";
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
                throw new InvalidOperationException("Solo se permiten comprobantes en formato de imagen.");
            if (fuComprobante.PostedFile.ContentLength <= 0)
                throw new InvalidOperationException("El archivo del comprobante no contiene datos.");
            if (fuComprobante.PostedFile.ContentLength > TamanoMaximoComprobante)
                throw new InvalidOperationException("El comprobante supera el tamano maximo permitido de 8 MB.");

            ValidarContenidoImagen(fuComprobante.PostedFile, extension);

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
            if (DesdePendientes)
                return CobranzaAuthorization.PuedeCobrarEnComercial(Session);

            if (CobranzaAuthorization.PuedeGestionar(Session))
                return true;

            int tipoUsuario = LeerEntero(Session["tipouser"]);
            return (tipoUsuario == 1 || tipoUsuario == 2 || tipoUsuario == 3 || tipoUsuario == 7 || tipoUsuario == 13)
                && string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase);
        }

        private bool EsCobroComercial()
        {
            if (DesdePendientes) return true;

            int tipoUsuario = LeerEntero(Session["tipouser"]);
            string modulo = Convert.ToString(Session["modulo"] ?? string.Empty).Trim();

            if (modulo.IndexOf("COBRANZA", StringComparison.OrdinalIgnoreCase) >= 0)
                return false;

            return modulo.IndexOf("COMERCIAL", StringComparison.OrdinalIgnoreCase) >= 0
                || tipoUsuario == 1
                || tipoUsuario == 2
                || tipoUsuario == 3;
        }

        private DataTable ObtenerDocumentosParaCliente(int idCliente)
        {
            return _dataAccess.ObtenerDocumentosPendientesPago(idCliente, EsCobroComercial(), true, DesdePendientes);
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
            if (TryLeerMonto(Convert.ToString(valor, CultureInfo.InvariantCulture), out resultado))
                return resultado;

            return 0m;
        }

        private static bool TryLeerMonto(string texto, out decimal resultado)
        {
            // Punto y coma son decimales; no interpretar ninguno como separador de miles.
            return decimal.TryParse((texto ?? string.Empty).Trim().Replace(',', '.'),
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out resultado);
        }

        private static string FormatearFecha(object valor)
        {
            DateTime fecha;
            if (DateTime.TryParse(Convert.ToString(valor), out fecha))
                return fecha.ToString("dd/MM/yyyy");
            return "-";
        }
            [Serializable]
        public class PagoGlobalDistribucionItem
        {
            public int IdClienteDestino { get; set; }
            public string Cliente { get; set; }
            public int IdDocumentoDestino { get; set; }
            public string Documento { get; set; }
            public decimal Monto { get; set; }
        }

        private List<PagoGlobalDistribucionItem> DistribucionesGlobales
        {
            get
            {
                if (ViewState["DistribucionesGlobales"] == null)
                    ViewState["DistribucionesGlobales"] = new List<PagoGlobalDistribucionItem>();
                return (List<PagoGlobalDistribucionItem>)ViewState["DistribucionesGlobales"];
            }
            set
            {
                ViewState["DistribucionesGlobales"] = value;
            }
        }

        private void ConfigurarAutocompleteClientesGlobales()
        {
            txtClienteGlobal.Attributes["list"] = "dlClientesGlobal";
            txtClienteGlobal.Attributes["autocomplete"] = "off";
            txtClienteGlobal.Attributes["oninput"] = "cobranzaSyncAutocomplete('" + txtClienteGlobal.ClientID + "','" + hfClienteGlobalId.ClientID + "','dlClientesGlobal')";
            litClientesGlobalDatalist.Text = ConstruirDatalistClientes("dlClientesGlobal");
            
            txtClienteDestinoGlobal.Attributes["list"] = "dlClientesDestinoGlobal";
            txtClienteDestinoGlobal.Attributes["autocomplete"] = "off";
            txtClienteDestinoGlobal.Attributes["oninput"] = "cobranzaSyncAutocomplete('" + txtClienteDestinoGlobal.ClientID + "','" + hfClienteDestinoGlobalId.ClientID + "','dlClientesDestinoGlobal')";
            litClientesDestinoDatalist.Text = ConstruirDatalistClientes("dlClientesDestinoGlobal");
        }

                protected void txtClienteGlobal_TextChanged(object sender, EventArgs e)
        {
            int idCliente = _dataAccess.ObtenerIdClienteCobranza(txtClienteGlobal.Text.Trim());
            hfClienteGlobalId.Value = idCliente > 0 ? idCliente.ToString() : string.Empty;
            if (idCliente > 0)
            {
                txtClienteGlobal.Text = _dataAccess.ObtenerNombreClienteCobranza(idCliente);
                CargarDocumentosPropios(idCliente);
            }
        }

        private void CargarDocumentosPropios(int idCliente)
        {
            DataTable documentos = ObtenerDocumentosParaCliente(idCliente);
            if (!documentos.Columns.Contains("Descripcion"))
                documentos.Columns.Add("Descripcion");

            foreach (DataRow row in documentos.Rows)
            {
                string numeroDocumento = Convert.ToString(row["NumeroDocumento"]);
                decimal saldo = row.Table.Columns.Contains("SaldoPendiente") && row["SaldoPendiente"] != DBNull.Value
                    ? Convert.ToDecimal(row["SaldoPendiente"])
                    : 0m;
                string servicio = row.Table.Columns.Contains("Servicio") ? Convert.ToString(row["Servicio"]) : string.Empty;
                row["Descripcion"] = numeroDocumento + " | " + (string.IsNullOrWhiteSpace(servicio) ? "Servicio sin registrar" : servicio)
                    + " | Pendiente: " + saldo.ToString("N2");
            }

            ddlServicioPropio.DataSource = documentos;
            ddlServicioPropio.DataTextField = "Descripcion";
            ddlServicioPropio.DataValueField = "IdDocumentoCartera";
            ddlServicioPropio.DataBind();
            ddlServicioPropio.Items.Insert(0, new ListItem("Seleccione un servicio propio", "0"));
        }

        protected void btnAgregarServicioPropio_Click(object sender, EventArgs e)
        {
            int idClienteGlobal = LeerEntero(hfClienteGlobalId.Value);
            int idDocumento = LeerEntero(ddlServicioPropio.SelectedValue);
            decimal monto = 0;
            TryLeerMonto(txtMontoServicioPropio.Text, out monto);

            if (idClienteGlobal <= 0)
            {
                MostrarMensaje("Seleccione primero un cliente de pago global.");
                return;
            }
            if (idDocumento <= 0)
            {
                MostrarMensaje("Seleccione un servicio propio a pagar.");
                return;
            }
            if (monto <= 0)
            {
                MostrarMensaje("Ingrese un valor a aplicar v?lido mayor a cero.");
                return;
            }

            var distribuciones = ViewState["DistribucionesGlobales"] as List<PagoGlobalDistribucionItem> ?? new List<PagoGlobalDistribucionItem>();
            distribuciones.Add(new PagoGlobalDistribucionItem
            {
                IdClienteDestino = idClienteGlobal,
                Cliente = txtClienteGlobal.Text.Trim(),
                IdDocumentoDestino = idDocumento,
                Documento = ddlServicioPropio.SelectedItem.Text,
                Monto = monto
            });
            ViewState["DistribucionesGlobales"] = distribuciones;

            ddlServicioPropio.SelectedIndex = 0;
            txtMontoServicioPropio.Text = "";

            ActualizarGrillaGlobal();
        }

        protected void btnUsarClienteGlobal_Click(object sender, EventArgs e)
        {
            int idClienteGlobal = LeerEntero(hfClienteGlobalId.Value);
            if (idClienteGlobal > 0)
            {
                txtClienteDestinoGlobal.Text = txtClienteGlobal.Text;
                hfClienteDestinoGlobalId.Value = idClienteGlobal.ToString();
                CargarDocumentosDestinoGlobal(idClienteGlobal);
            }
            else
            {
                MostrarMensaje("Seleccione primero un cliente de pago global vlido.");
            }
        }

        protected void txtClienteDestinoGlobal_TextChanged(object sender, EventArgs e)
        {
            int idCliente = _dataAccess.ObtenerIdClienteCobranza(txtClienteDestinoGlobal.Text.Trim());
            hfClienteDestinoGlobalId.Value = idCliente > 0 ? idCliente.ToString() : string.Empty;
            if (idCliente > 0)
            {
                txtClienteDestinoGlobal.Text = _dataAccess.ObtenerNombreClienteCobranza(idCliente);
                CargarDocumentosDestinoGlobal(idCliente);
            }
            else
            {
                ddlDocumentoDestinoGlobal.Items.Clear();
            }
        }

        private void CargarDocumentosDestinoGlobal(int idCliente)
        {
            DataTable documentos = ObtenerDocumentosParaCliente(idCliente);
            if (!documentos.Columns.Contains("Descripcion"))
                documentos.Columns.Add("Descripcion");

            foreach (DataRow row in documentos.Rows)
            {
                string numeroDocumento = Convert.ToString(row["NumeroDocumento"]);
                decimal saldo = row.Table.Columns.Contains("SaldoPendiente") && row["SaldoPendiente"] != DBNull.Value
                    ? Convert.ToDecimal(row["SaldoPendiente"])
                    : 0m;
                string servicio = row.Table.Columns.Contains("Servicio") ? Convert.ToString(row["Servicio"]) : string.Empty;
                row["Descripcion"] = numeroDocumento + " | " + (string.IsNullOrWhiteSpace(servicio) ? "Servicio sin registrar" : servicio)
                    + " | Pendiente: " + saldo.ToString("N2");
            }

            ddlDocumentoDestinoGlobal.DataSource = documentos;
            ddlDocumentoDestinoGlobal.DataTextField = "Descripcion";
            ddlDocumentoDestinoGlobal.DataValueField = "IdDocumentoCartera";
            ddlDocumentoDestinoGlobal.DataBind();
            ddlDocumentoDestinoGlobal.Items.Insert(0, new ListItem("Seleccione un documento", "0"));
        }

                protected void txtMontoGlobal_TextChanged(object sender, EventArgs e)
        {
            ActualizarGrillaGlobal();
        }
protected void btnAgregarDistribucionGlobal_Click(object sender, EventArgs e)
        {
            int idClienteDestino = LeerEntero(hfClienteDestinoGlobalId.Value);
            int idDocumentoDestino = LeerEntero(ddlDocumentoDestinoGlobal.SelectedValue);
            decimal montoAplicar = LeerDecimal(txtMontoDistribucionGlobal.Text);
            decimal montoGlobal = LeerDecimal(txtMontoGlobal.Text);
            
            if (idClienteDestino <= 0 || idDocumentoDestino <= 0)
            {
                MostrarMensaje("Seleccione un cliente destino y un servicio.");
                return;
            }
            if (montoAplicar <= 0)
            {
                MostrarMensaje("El valor a aplicar debe ser mayor a cero.");
                return;
            }
            if (montoGlobal <= 0)
            {
                MostrarMensaje("Ingrese un monto global antes de distribuir.");
                return;
            }
            
            var dists = DistribucionesGlobales;
            decimal totalActual = 0;
            foreach(var d in dists) totalActual += d.Monto;
            
            if (totalActual + montoAplicar > montoGlobal)
            {
                MostrarMensaje("El valor a aplicar supera el saldo disponible del pago global.");
                return;
            }
            
            dists.Add(new PagoGlobalDistribucionItem
            {
                IdClienteDestino = idClienteDestino,
                Cliente = txtClienteDestinoGlobal.Text.Trim(),
                IdDocumentoDestino = idDocumentoDestino,
                Documento = ddlDocumentoDestinoGlobal.SelectedItem.Text,
                Monto = montoAplicar
            });
            
            DistribucionesGlobales = dists;
            txtMontoDistribucionGlobal.Text = "";
            ActualizarGrillaGlobal();
        }

        protected void gvDistribucionesGlobales_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Quitar")
            {
                int index = Convert.ToInt32(e.CommandArgument);
                var dists = DistribucionesGlobales;
                if (index >= 0 && index < dists.Count)
                {
                    dists.RemoveAt(index);
                    DistribucionesGlobales = dists;
                    ActualizarGrillaGlobal();
                }
            }
        }

        private void ActualizarGrillaGlobal()
        {
            var dists = DistribucionesGlobales;
            gvDistribucionesGlobales.DataSource = dists;
            gvDistribucionesGlobales.DataBind();
            
            decimal montoGlobal = LeerDecimal(txtMontoGlobal.Text);
            decimal total = 0;
            foreach(var d in dists) total += d.Monto;
            
            lblSaldoGlobal.Text = montoGlobal.ToString("N2");
            lblTotalDistribuido.Text = total.ToString("N2");
            lblSaldoPorAsignar.Text = (montoGlobal - total).ToString("N2");
        }

        protected void btnRegistrarPagoGlobal_Click(object sender, EventArgs e)
        {
            if (!_dataAccess.EsquemaPagosCobranzaDisponible())
            {
                MostrarMensaje(_dataAccess.ObtenerMensajeEsquemaPagos());
                return;
            }
            if (!fuComprobanteGlobal.HasFile)
            {
                MostrarMensaje("Debe subir obligatoriamente el comprobante de pago.");
                return;
            }

            string rutaFisica = string.Empty;
            try
            {
                int idClienteGlobal = _dataAccess.ObtenerIdClienteCobranza(txtClienteGlobal.Text.Trim());
                if (idClienteGlobal <= 0)
                {
                    MostrarMensaje("Seleccione un cliente de pago global v?lido.");
                    return;
                }

                DateTime fechaPago;
                if (!DateTime.TryParse(txtFechaPagoGlobal.Text, out fechaPago))
                {
                    MostrarMensaje("Ingrese una fecha v?lida para el pago global.");
                    return;
                }

                decimal montoGlobal = LeerDecimal(txtMontoGlobal.Text);
                if (montoGlobal <= 0)
                {
                    MostrarMensaje("El monto global debe ser mayor a cero.");
                    return;
                }

                var dists = DistribucionesGlobales;
                decimal total = 0;
                foreach (var d in dists) total += d.Monto;

                if (total > montoGlobal)
                {
                    MostrarMensaje("El total distribuido no puede ser mayor al monto global.");
                    return;
                }

                CobranzaPagoInput pagoGlobalBase = new CobranzaPagoInput
                {
                    IdCliente = idClienteGlobal,
                    FechaPago = fechaPago,
                    MontoPagado = montoGlobal,
                    MetodoPago = ddlMetodoPagoGlobal.SelectedValue,
                    Referencia = txtReferenciaGlobal.Text.Trim(),
                    Observacion = txtObservacionGlobal.Text.Trim(),
                    UsuarioRegistro = LeerEntero(Session["userId"])
                };

                if (fuComprobanteGlobal.HasFile)
                {
                    PrepararComprobanteGlobal(pagoGlobalBase, out rutaFisica);
                    fuComprobanteGlobal.SaveAs(rutaFisica);
                }

                List<CobranzaPagoInput> listaDists = new List<CobranzaPagoInput>();
                foreach (var d in dists)
                {
                    listaDists.Add(new CobranzaPagoInput
                    {
                        IdCliente = d.IdClienteDestino,
                        IdDocumentoCartera = d.IdDocumentoDestino,
                        MontoPagado = d.Monto
                    });
                }

                _dataAccess.RegistrarPagoGlobalStandBy(pagoGlobalBase, listaDists, EsCobroComercial(), DesdePendientes);

                // Reiniciar formulario global
                txtMontoGlobal.Text = string.Empty;
                txtReferenciaGlobal.Text = string.Empty;
                txtObservacionGlobal.Text = string.Empty;
                ddlMetodoPagoGlobal.SelectedIndex = 0;
                txtClienteDestinoGlobal.Text = string.Empty;
                hfClienteDestinoGlobalId.Value = string.Empty;
                ddlDocumentoDestinoGlobal.Items.Clear();
                DistribucionesGlobales = new List<PagoGlobalDistribucionItem>();
                ActualizarGrillaGlobal();
                CargarPagosIngresados();

                MostrarMensaje("El pago global se registr? y distribuy? correctamente.");
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrWhiteSpace(rutaFisica) && File.Exists(rutaFisica))
                {
                    try { File.Delete(rutaFisica); } catch { }
                }
                MostrarMensaje(ex.Message);
            }
        }

        private void PrepararComprobanteGlobal(CobranzaPagoInput input, out string rutaFisica)
        {
            rutaFisica = string.Empty;
            string extension = System.IO.Path.GetExtension(fuComprobanteGlobal.FileName);
            if (string.IsNullOrWhiteSpace(extension))
                throw new InvalidOperationException("El comprobante debe tener una extensi?n v?lida.");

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
                throw new InvalidOperationException("Solo se permiten comprobantes en formato de imagen.");
            if (fuComprobanteGlobal.PostedFile.ContentLength <= 0)
                throw new InvalidOperationException("El archivo del comprobante no contiene datos.");
            if (fuComprobanteGlobal.PostedFile.ContentLength > TamanoMaximoComprobante)
                throw new InvalidOperationException("El comprobante supera el tama?o m?ximo permitido de 8 MB.");

            ValidarContenidoImagen(fuComprobanteGlobal.PostedFile, extension);

            string carpetaRelativa = "~/archivosCobranza/comprobantes/" + DateTime.Today.ToString("yyyyMM") + "/";
            string carpetaFisica = Server.MapPath(carpetaRelativa);
            if (!System.IO.Directory.Exists(carpetaFisica))
                System.IO.Directory.CreateDirectory(carpetaFisica);

            string nombreBase = "cob_g_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            string nombreArchivo = nombreBase + extension;

            rutaFisica = System.IO.Path.Combine(carpetaFisica, nombreArchivo);
            input.NombreArchivo = nombreArchivo;
            input.RutaArchivo = carpetaRelativa + nombreArchivo;
            input.TipoArchivo = fuComprobanteGlobal.PostedFile.ContentType;
            input.TamanoBytes = fuComprobanteGlobal.PostedFile.ContentLength;
        }
        private static void ValidarContenidoImagen(HttpPostedFile archivo, string extension)
        {
            byte[] cabecera = new byte[12];
            Stream flujo = archivo.InputStream;
            if (flujo.CanSeek)
                flujo.Position = 0;

            int leidos = flujo.Read(cabecera, 0, cabecera.Length);
            if (flujo.CanSeek)
                flujo.Position = 0;

            bool esImagen = (extension == ".jpg" || extension == ".jpeg" || extension == ".jpe")
                ? leidos >= 3 && cabecera[0] == 0xFF && cabecera[1] == 0xD8 && cabecera[2] == 0xFF
                : extension == ".png"
                    ? leidos >= 8 && cabecera[0] == 0x89 && cabecera[1] == 0x50 && cabecera[2] == 0x4E && cabecera[3] == 0x47 && cabecera[4] == 0x0D && cabecera[5] == 0x0A && cabecera[6] == 0x1A && cabecera[7] == 0x0A
                    : extension == ".gif"
                        ? leidos >= 6 && cabecera[0] == 0x47 && cabecera[1] == 0x49 && cabecera[2] == 0x46 && cabecera[3] == 0x38 && (cabecera[4] == 0x37 || cabecera[4] == 0x39) && cabecera[5] == 0x61
                        : extension == ".bmp"
                            ? leidos >= 2 && cabecera[0] == 0x42 && cabecera[1] == 0x4D
                            : extension == ".webp"
                                ? leidos >= 12 && cabecera[0] == 0x52 && cabecera[1] == 0x49 && cabecera[2] == 0x46 && cabecera[3] == 0x46 && cabecera[8] == 0x57 && cabecera[9] == 0x45 && cabecera[10] == 0x42 && cabecera[11] == 0x50
                                : (extension == ".tif" || extension == ".tiff")
                                    && leidos >= 4
                                    && ((cabecera[0] == 0x49 && cabecera[1] == 0x49 && cabecera[2] == 0x2A && cabecera[3] == 0x00)
                                        || (cabecera[0] == 0x4D && cabecera[1] == 0x4D && cabecera[2] == 0x00 && cabecera[3] == 0x2A));

            if (!esImagen)
                throw new InvalidOperationException("El archivo no corresponde a una imagen valida.");
        }
}

}
