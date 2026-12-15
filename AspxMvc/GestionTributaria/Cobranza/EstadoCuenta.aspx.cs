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
    public partial class EstadoCuenta : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();

        // Controles incorporados en Fase 1 sin alterar EstadoCuenta.aspx.designer.cs
        protected global::System.Web.UI.WebControls.CheckBox chkIncluirPagados;
        protected global::System.Web.UI.WebControls.Button btnDescargarPdf;
        protected global::System.Web.UI.WebControls.Label lblInfoEstadoCuenta;
        protected global::System.Web.UI.WebControls.Label lblEcCliente;
        protected global::System.Web.UI.WebControls.Label lblEcCodigo;
        protected global::System.Web.UI.WebControls.Label lblEcFecha;
        protected global::System.Web.UI.WebControls.Label lblTotalFooter;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl divHeadingBusqueda;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl divCampoCliente;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl divCheckPagados;

        private int IdDocumentoPendienteComercial
        {
            get { return ViewState["IdDocumentoPendienteComercial"] == null ? 0 : Convert.ToInt32(ViewState["IdDocumentoPendienteComercial"], CultureInfo.InvariantCulture); }
            set { ViewState["IdDocumentoPendienteComercial"] = value; }
        }

        private bool EsAccesoPendientesComercial()
        {
            if (IdDocumentoPendienteComercial > 0)
                return true;

            return string.Equals(Convert.ToString(Request.QueryString["origen"]), "pendientes", StringComparison.OrdinalIgnoreCase)
                && LeerEntero(Request.QueryString["idDoc"]) > 0;
        }

        private bool TienePermisoAcceso()
        {
            if (CobranzaAuthorization.PuedeVer(Session, "~/GestionTributaria/Cobranza/EstadoCuenta.aspx"))
                return true;

            return EsAccesoPendientesComercial() && CobranzaAuthorization.PuedeCobrarEnComercial(Session);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!TienePermisoAcceso())
            {
                Response.Redirect("~/Principal.aspx");
                return;
            }

            if (!IsPostBack)
            {
                lblSchemaWarning.Visible = !_dataAccess.EsquemaCobranzaDisponible();
                lblSchemaWarning.Text = _dataAccess.ObtenerMensajeEsquema();
                chkIncluirPagados.Checked = false;
                int idCli = LeerEntero(Request.QueryString["idCli"]);
                int idDoc = LeerEntero(Request.QueryString["idDoc"]);
                bool modoPendientes = string.Equals(Convert.ToString(Request.QueryString["origen"]), "pendientes", StringComparison.OrdinalIgnoreCase) && idDoc > 0;

                if (modoPendientes)
                {
                    string motivoRechazo;
                    if (!_dataAccess.EsElegibleEstadoCuentaComercial(idCli, idDoc, out motivoRechazo))
                    {
                        IdDocumentoPendienteComercial = -1;
                        ConfigurarModoPendientesComercial();
                        gvEstadoCuenta.DataSource = null;
                        gvEstadoCuenta.DataBind();
                        lblInfoEstadoCuenta.Text = motivoRechazo;
                        lblInfoEstadoCuenta.Visible = true;
                        btnDescargarPdf.Visible = false;
                        return;
                    }
                    IdDocumentoPendienteComercial = idDoc;
                }

                if (idCli > 0)
                {
                    DataRow datosCliente = _dataAccess.ObtenerDatosBasicosClienteCobranza(idCli);
                    if (datosCliente != null)
                    {
                        hfClienteId.Value = idCli.ToString(CultureInfo.InvariantCulture);
                        txtCliente.Text = FormatearEtiquetaCliente(
                            idCli,
                            Convert.ToString(datosCliente["Cliente"]),
                            Convert.ToString(datosCliente["Identificacion"]));
                        if (Request.QueryString["pdf"] == "1" && !modoPendientes)
                        {
                            DescargarPdf(idCli, false);
                            return;
                        }
                    }
                }
                ConfigurarModoPendientesComercial();
                ConsultarEstadoCuenta();
            }
            else
            {
                ConfigurarModoPendientesComercial();
            }

            if (!EsAccesoPendientesComercial())
                ConfigurarAutocompleteClientes();
        }

        private void ConfigurarModoPendientesComercial()
        {
            if (!EsAccesoPendientesComercial())
                return;

            if (divHeadingBusqueda != null) divHeadingBusqueda.Visible = false;
            if (divCampoCliente != null) divCampoCliente.Visible = false;
            if (divCheckPagados != null) divCheckPagados.Visible = false;
        }

        protected void txtCliente_TextChanged(object sender, EventArgs e)
        {
            gvEstadoCuenta.EditIndex = -1;
            ResolverClienteSeleccionado();
            ConsultarEstadoCuenta();
        }

        protected void btnConsultar_Click(object sender, EventArgs e)
        {
            gvEstadoCuenta.EditIndex = -1;
            ConsultarEstadoCuenta();
        }

        protected void chkIncluirPagados_CheckedChanged(object sender, EventArgs e)
        {
            gvEstadoCuenta.EditIndex = -1;
            ConsultarEstadoCuenta();
        }

        protected void btnDescargarPdf_Click(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!TienePermisoAcceso())
            {
                Response.Redirect("~/Principal.aspx");
                return;
            }

            int idCliente = ResolverClienteSeleccionado();
            if (idCliente <= 0)
            {
                ConsultarEstadoCuenta();
                lblInfoEstadoCuenta.Text = "Seleccione un cliente válido antes de descargar el estado de cuenta en PDF.";
                lblInfoEstadoCuenta.Visible = true;
                return;
            }

            if (IdDocumentoPendienteComercial > 0)
            {
                string motivoRechazo;
                if (!_dataAccess.EsElegibleEstadoCuentaComercial(idCliente, IdDocumentoPendienteComercial, out motivoRechazo))
                {
                    lblInfoEstadoCuenta.Text = motivoRechazo;
                    lblInfoEstadoCuenta.Visible = true;
                    return;
                }
                DataRow datosBasicos = _dataAccess.ObtenerDatosBasicosClienteCobranza(idCliente);
                DescargarPdfDocumentoPendiente(Response, _dataAccess, idCliente, IdDocumentoPendienteComercial, datosBasicos);
                return;
            }

            DescargarPdf(idCliente, chkIncluirPagados != null && chkIncluirPagados.Checked);
        }

        private void DescargarPdf(int idCliente, bool incluirPagados)
        {
            DataTable datos = _dataAccess.ObtenerEstadoCuenta(idCliente, incluirPagados);
            AsegurarColumnasEstadoCuenta(datos);

            string nombreCliente = ObtenerNombreClienteDesdeDatos(datos, txtCliente.Text.Trim());
            string identificacion = ObtenerIdentificacionDesdeDatos(datos);
            decimal totalPendiente;
            int vencidos;
            CalcularResumenPendientes(datos, out totalPendiente, out vencidos);

            byte[] pdfBytes = GenerarPdfEstadoCuenta(
                datos,
                nombreCliente,
                idCliente.ToString(CultureInfo.InvariantCulture),
                identificacion,
                totalPendiente,
                vencidos,
                incluirPagados);

            string nombreArchivo = ConstruirNombreArchivoPdf(idCliente, nombreCliente);
            Response.Clear();
            Response.Buffer = true;
            Response.ContentType = "application/pdf";
            Response.AddHeader("Content-Disposition", "attachment; filename=" + nombreArchivo);
            Response.AddHeader("Content-Length", pdfBytes.Length.ToString(CultureInfo.InvariantCulture));
            Response.BinaryWrite(pdfBytes);
            Response.Flush();
            Response.SuppressContent = true;
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        internal static void DescargarPdfDocumentoPendiente(HttpResponse response, CobranzaDataAccess dataAccess, int idCliente, int idDocumentoCartera, DataRow datosBasicosCliente = null)
        {
            if (response == null || dataAccess == null || idCliente <= 0 || idDocumentoCartera <= 0)
                return;

            DataTable todos = dataAccess.ObtenerEstadoCuenta(idCliente, false);
            DataTable datos = todos.Clone();
            foreach (DataRow row in todos.Rows)
            {
                if (row["IdDocumentoCartera"] != DBNull.Value && Convert.ToInt32(row["IdDocumentoCartera"], CultureInfo.InvariantCulture) == idDocumentoCartera)
                    datos.ImportRow(row);
            }

            if (datos.Rows.Count == 0)
            {
                datos = dataAccess.ObtenerEstadoCuentaDocumento(idCliente, idDocumentoCartera);
            }

            AsegurarColumnasEstadoCuenta(datos);

            string nombreFallback = datosBasicosCliente != null
                ? Convert.ToString(datosBasicosCliente["Cliente"]).Trim()
                : string.Empty;
            string nombreCliente = ObtenerNombreClienteDesdeDatos(datos, nombreFallback);
            string identificacion = ObtenerIdentificacionDesdeDatos(datos);
            if (string.IsNullOrWhiteSpace(identificacion) && datosBasicosCliente != null)
                identificacion = Convert.ToString(datosBasicosCliente["Identificacion"]).Trim();

            decimal totalPendiente;
            int vencidos;
            CalcularResumenPendientes(datos, out totalPendiente, out vencidos);

            byte[] pdfBytes = GenerarPdfEstadoCuenta(
                datos,
                nombreCliente,
                idCliente.ToString(CultureInfo.InvariantCulture),
                identificacion,
                totalPendiente,
                vencidos,
                false);

            string nombreArchivo = ConstruirNombreArchivoPdf(idCliente, nombreCliente);
            response.Clear();
            response.Buffer = true;
            response.ContentType = "application/pdf";
            response.AddHeader("Content-Disposition", "attachment; filename=" + nombreArchivo);
            response.AddHeader("Content-Length", pdfBytes.Length.ToString(CultureInfo.InvariantCulture));
            response.BinaryWrite(pdfBytes);
            response.Flush();
            response.SuppressContent = true;
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        protected void gvEstadoCuenta_RowEditing(object sender, GridViewEditEventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                lblInfoEstadoCuenta.Text = "No tiene permisos para editar deuda o abonos.";
                lblInfoEstadoCuenta.Visible = true;
                return;
            }

            gvEstadoCuenta.EditIndex = e.NewEditIndex;
            ConsultarEstadoCuenta();
        }

        protected void gvEstadoCuenta_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e)
        {
            gvEstadoCuenta.EditIndex = -1;
            ConsultarEstadoCuenta();
        }

        protected void gvEstadoCuenta_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                lblInfoEstadoCuenta.Text = "No tiene permisos para editar deuda o abonos.";
                lblInfoEstadoCuenta.Visible = true;
                return;
            }

            int idDocumento = Convert.ToInt32(gvEstadoCuenta.DataKeys[e.RowIndex].Value, CultureInfo.InvariantCulture);
            GridViewRow row = gvEstadoCuenta.Rows[e.RowIndex];
            TextBox txtDeuda = row.FindControl("txtEditDeuda") as TextBox;
            TextBox txtAbono = row.FindControl("txtEditAbono") as TextBox;

            decimal nuevaDeuda;
            decimal nuevoAbono;
            if (!TryParseMonto(txtDeuda != null ? txtDeuda.Text : string.Empty, out nuevaDeuda)
                || !TryParseMonto(txtAbono != null ? txtAbono.Text : string.Empty, out nuevoAbono)
                || nuevaDeuda < 0m
                || nuevoAbono < 0m)
            {
                lblInfoEstadoCuenta.Text = "Ingrese valores numéricos válidos (mayores o iguales a cero) para Deuda y Abono.";
                lblInfoEstadoCuenta.Visible = true;
                return;
            }

            int usuarioId = 0;
            if (Session["userId"] != null)
                int.TryParse(Convert.ToString(Session["userId"]), NumberStyles.Integer, CultureInfo.InvariantCulture, out usuarioId);

            string mensaje;
            bool ok = _dataAccess.ActualizarDeudaYAbonoDocumento(idDocumento, nuevaDeuda, nuevoAbono, usuarioId, out mensaje);
            if (!ok)
            {
                lblInfoEstadoCuenta.Text = string.IsNullOrWhiteSpace(mensaje) ? "No fue posible actualizar los valores." : mensaje;
                lblInfoEstadoCuenta.Visible = true;
                return;
            }

            gvEstadoCuenta.EditIndex = -1;
            ConsultarEstadoCuenta();
            lblInfoEstadoCuenta.Text = mensaje;
            lblInfoEstadoCuenta.Visible = true;
        }

        private static bool TryParseMonto(string texto, out decimal valor)
        {
            valor = 0m;
            string limpio = (texto ?? string.Empty).Trim().Replace("$", string.Empty).Replace(" ", string.Empty);
            if (string.IsNullOrEmpty(limpio))
                return false;

            if (decimal.TryParse(limpio, NumberStyles.Number, CultureInfo.InvariantCulture, out valor))
                return true;

            string conPunto = limpio.Replace(',', '.');
            return decimal.TryParse(conPunto, NumberStyles.Number, CultureInfo.InvariantCulture, out valor);
        }

        protected void gvEstadoCuenta_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
                return;

            DataRowView drv = e.Row.DataItem as DataRowView;
            if (drv == null)
                return;

            decimal saldo = LeerDecimal(drv["SaldoPendiente"]);
            if (saldo <= 0m)
            {
                e.Row.CssClass = string.IsNullOrWhiteSpace(e.Row.CssClass)
                    ? "cob-row-paid"
                    : e.Row.CssClass + " cob-row-paid";
            }
        }

        private void ConsultarEstadoCuenta()
        {
            lblInfoEstadoCuenta.Visible = false;
            int idCliente = ResolverClienteSeleccionado();
            if (idCliente <= 0)
            {
                gvEstadoCuenta.DataSource = null;
                gvEstadoCuenta.DataBind();
                lblCliente.Text = "-";
                lblTotalPendiente.Text = "0.00";
                lblVencidos.Text = "0";
                lblEcCliente.Text = "-";
                lblEcCodigo.Text = "-";
                lblEcFecha.Text = ObtenerFechaLocalEcuador().ToString("dd/MM/yyyy");
                lblTotalFooter.Text = "0.00";
                if (!string.IsNullOrWhiteSpace(txtCliente.Text))
                {
                    lblInfoEstadoCuenta.Text = "No se encontró ningún cliente activo que coincida con el código, nombre o identificación ingresado.";
                    lblInfoEstadoCuenta.Visible = true;
                }
                return;
            }

            bool incluirPagados = IdDocumentoPendienteComercial <= 0 && chkIncluirPagados != null && chkIncluirPagados.Checked;
            DataTable datos;
            if (IdDocumentoPendienteComercial > 0)
            {
                DataTable todos = _dataAccess.ObtenerEstadoCuenta(idCliente, false);
                datos = todos.Clone();
                foreach (DataRow row in todos.Rows)
                {
                    if (row["IdDocumentoCartera"] != DBNull.Value && Convert.ToInt32(row["IdDocumentoCartera"], CultureInfo.InvariantCulture) == IdDocumentoPendienteComercial)
                        datos.ImportRow(row);
                }
                if (datos.Rows.Count == 0)
                    datos = _dataAccess.ObtenerEstadoCuentaDocumento(idCliente, IdDocumentoPendienteComercial);
            }
            else
            {
                datos = _dataAccess.ObtenerEstadoCuenta(idCliente, incluirPagados);
            }
            AsegurarColumnasEstadoCuenta(datos);

            if (gvEstadoCuenta.Columns.Count > 0)
                gvEstadoCuenta.Columns[gvEstadoCuenta.Columns.Count - 1].Visible = IdDocumentoPendienteComercial <= 0 && CobranzaAuthorization.PuedeGestionar(Session);

            gvEstadoCuenta.DataSource = datos;
            gvEstadoCuenta.DataBind();

            decimal total;
            int vencidos;
            CalcularResumenPendientes(datos, out total, out vencidos);

            DataRow datosBasicos = _dataAccess.ObtenerDatosBasicosClienteCobranza(idCliente);
            string nombreFallback = datosBasicos != null
                ? Convert.ToString(datosBasicos["Cliente"]).Trim()
                : txtCliente.Text.Trim();
            string nombreCliente = ObtenerNombreClienteDesdeDatos(datos, nombreFallback);
            string identificacion = ObtenerIdentificacionDesdeDatos(datos);
            if (string.IsNullOrWhiteSpace(identificacion) && datosBasicos != null)
                identificacion = Convert.ToString(datosBasicos["Identificacion"]).Trim();

            string codigoDisplay = string.IsNullOrWhiteSpace(identificacion)
                ? idCliente.ToString(CultureInfo.InvariantCulture)
                : idCliente.ToString(CultureInfo.InvariantCulture) + " · " + identificacion;

            lblCliente.Text = nombreCliente;
            lblTotalPendiente.Text = total.ToString("N2");
            lblVencidos.Text = vencidos.ToString(CultureInfo.InvariantCulture);

            lblEcCliente.Text = nombreCliente;
            lblEcCodigo.Text = codigoDisplay;
            lblEcFecha.Text = ObtenerFechaLocalEcuador().ToString("dd/MM/yyyy");
            lblTotalFooter.Text = total.ToString("N2");
        }

        private static void CalcularResumenPendientes(DataTable datos, out decimal totalPendiente, out int vencidos)
        {
            totalPendiente = 0m;
            vencidos = 0;

            if (datos == null)
                return;

            foreach (DataRow row in datos.Rows)
            {
                decimal saldo = LeerDecimal(row["SaldoPendiente"]);
                if (saldo <= 0m)
                    continue;

                totalPendiente += saldo;
                int diasMora = LeerEntero(Convert.ToString(row["DiasMora"]));
                if (diasMora > 0)
                    vencidos++;
            }
        }

        private static void AsegurarColumnasEstadoCuenta(DataTable datos)
        {
            if (datos == null)
                return;

            AsegurarColumna(datos, "Identificacion", typeof(string), string.Empty);
            AsegurarColumna(datos, "NumeroDocumento", typeof(string), string.Empty);
            AsegurarColumna(datos, "FechaEmision", typeof(DateTime), DBNull.Value);
            AsegurarColumna(datos, "FechaVencimiento", typeof(DateTime), DBNull.Value);
            AsegurarColumna(datos, "Servicio", typeof(string), "Servicio sin registrar");
            AsegurarColumna(datos, "Detalle", typeof(string), string.Empty);
            AsegurarColumna(datos, "MontoOriginal", typeof(decimal), 0m);
            AsegurarColumna(datos, "MontoPagado", typeof(decimal), 0m);
            AsegurarColumna(datos, "Anticipo", typeof(decimal), 0m);
            AsegurarColumna(datos, "MontoCondonado", typeof(decimal), 0m);
            AsegurarColumna(datos, "SaldoPendiente", typeof(decimal), 0m);
            AsegurarColumna(datos, "EstadoCobranza", typeof(string), "PENDIENTE");
            AsegurarColumna(datos, "DiasMora", typeof(int), 0);
        }

        private static void AsegurarColumna(DataTable tabla, string nombre, Type tipo, object valorDefecto)
        {
            if (tabla.Columns.Contains(nombre))
                return;

            DataColumn col = new DataColumn(nombre, tipo);
            if (valorDefecto != DBNull.Value)
                col.DefaultValue = valorDefecto;
            tabla.Columns.Add(col);
        }

        private static string ObtenerNombreClienteDesdeDatos(DataTable datos, string fallback)
        {
            if (datos != null && datos.Rows.Count > 0 && datos.Columns.Contains("Cliente"))
            {
                string nombre = Convert.ToString(datos.Rows[0]["Cliente"]).Trim();
                if (!string.IsNullOrWhiteSpace(nombre))
                    return nombre;
            }
            return string.IsNullOrWhiteSpace(fallback) ? "-" : fallback;
        }

        private static string ObtenerIdentificacionDesdeDatos(DataTable datos)
        {
            if (datos != null && datos.Rows.Count > 0 && datos.Columns.Contains("Identificacion"))
                return Convert.ToString(datos.Rows[0]["Identificacion"]).Trim();

            return string.Empty;
        }

        protected static string FormatearMonto(object valor)
        {
            return LeerDecimal(valor).ToString("N2");
        }

        protected static string FormatearMontoEdicion(object valor)
        {
            return LeerDecimal(valor).ToString("0.00", CultureInfo.InvariantCulture);
        }

        protected static string FormatearAbono(object montoPagadoObj)
        {
            return LeerDecimal(montoPagadoObj).ToString("N2");
        }

        protected static string FormatearAjustes(object anticipoObj, object condonadoObj)
        {
            decimal anticipo = LeerDecimal(anticipoObj);
            decimal condonado = LeerDecimal(condonadoObj);
            List<string> partes = new List<string>();
            if (anticipo > 0m)
                partes.Add("Ant: " + anticipo.ToString("N2"));
            if (condonado > 0m)
                partes.Add("Cond: " + condonado.ToString("N2"));

            if (partes.Count == 0)
                return string.Empty;

            return "<span class='ec-subnote'>" + HttpUtility.HtmlEncode(string.Join(" | ", partes)) + "</span>";
        }

        protected static string CssEstado(object estadoObj, object saldoObj)
        {
            decimal saldo = LeerDecimal(saldoObj);
            string estado = Convert.ToString(estadoObj ?? string.Empty).Trim().ToUpperInvariant();
            if (saldo <= 0m || estado == "COBRADO_TOTAL")
                return "ec-pill-pag";
            if (estado.Contains("INCUMPLID") || estado == "SUSPENDIDO" || estado == "CANCELADO" || estado == "DISPUTA")
                return "ec-pill-alert";
            if (estado == "COBRADO_PARCIAL" || estado == "PROMESA_ACTIVA" || estado == "ACUERDO_ACTIVO")
                return "ec-pill-parc";
            return "ec-pill-pend";
        }

        private void ConfigurarAutocompleteClientes()
        {
            txtCliente.Attributes["list"] = "dlClientesEstadoCuenta";
            txtCliente.Attributes["autocomplete"] = "off";
            txtCliente.Attributes["oninput"] = "cobranzaSyncAutocomplete('" + txtCliente.ClientID + "','" + hfClienteId.ClientID + "','dlClientesEstadoCuenta')";
            litClientesDatalist.Text = ConstruirDatalistClientes("dlClientesEstadoCuenta");
        }

        private int ResolverClienteSeleccionado()
        {
            string textoIngresado = txtCliente.Text.Trim();
            int idCliente = LeerEntero(hfClienteId.Value);
            if (idCliente > 0)
            {
                DataRow datos = _dataAccess.ObtenerDatosBasicosClienteCobranza(idCliente);
                if (datos != null)
                {
                    string nombreCliente = Convert.ToString(datos["Cliente"]).Trim();
                    string identificacion = Convert.ToString(datos["Identificacion"]).Trim();
                    string etiqueta = FormatearEtiquetaCliente(idCliente, nombreCliente, identificacion);
                    if (string.Equals(textoIngresado, nombreCliente, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(textoIngresado, etiqueta, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(textoIngresado, idCliente.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
                        || (!string.IsNullOrWhiteSpace(identificacion) && string.Equals(textoIngresado, identificacion, StringComparison.OrdinalIgnoreCase)))
                    {
                        return idCliente;
                    }
                }

                hfClienteId.Value = string.Empty;
            }

            idCliente = _dataAccess.BuscarIdClienteEstadoCuenta(textoIngresado);
            hfClienteId.Value = idCliente > 0 ? idCliente.ToString(CultureInfo.InvariantCulture) : string.Empty;
            if (idCliente > 0)
            {
                DataRow datos = _dataAccess.ObtenerDatosBasicosClienteCobranza(idCliente);
                if (datos != null)
                {
                    txtCliente.Text = FormatearEtiquetaCliente(
                        idCliente,
                        Convert.ToString(datos["Cliente"]).Trim(),
                        Convert.ToString(datos["Identificacion"]).Trim());
                }
            }

            return idCliente;
        }

        private string ConstruirDatalistClientes(string listId)
        {
            DataTable clientes = _dataAccess.ObtenerClientesCobranza();
            StringBuilder builder = new StringBuilder();
            builder.Append("<datalist id=\"").Append(listId).Append("\">");

            foreach (DataRow row in clientes.Rows)
            {
                int idCliente = LeerEntero(Convert.ToString(row["IdCliente"]));
                string nombre = Convert.ToString(row["Cliente"]).Trim();
                string identificacion = clientes.Columns.Contains("Identificacion")
                    ? Convert.ToString(row["Identificacion"]).Trim()
                    : string.Empty;

                builder.Append("<option value=\"")
                    .Append(HttpUtility.HtmlEncode(FormatearEtiquetaCliente(idCliente, nombre, identificacion)))
                    .Append("\" data-id=\"")
                    .Append(HttpUtility.HtmlAttributeEncode(idCliente.ToString(CultureInfo.InvariantCulture)))
                    .Append("\"></option>");
            }

            builder.Append("</datalist>");
            return builder.ToString();
        }

        private static string FormatearEtiquetaCliente(int idCliente, string nombre, string identificacion)
        {
            string codigo = idCliente.ToString(CultureInfo.InvariantCulture);
            string nombreLimpio = (nombre ?? string.Empty).Trim();
            string idLimpio = (identificacion ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(idLimpio))
                return codigo + " | " + nombreLimpio;
            return codigo + " | " + nombreLimpio + " | " + idLimpio;
        }

        private static DateTime ObtenerFechaLocalEcuador()
        {
            try
            {
                TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            }
            catch
            {
                return DateTime.Now;
            }
        }

        private static string ConstruirNombreArchivoPdf(int idCliente, string nombreCliente)
        {
            string limpio = (nombreCliente ?? "CLIENTE").Trim().Replace(' ', '_');
            foreach (char c in Path.GetInvalidFileNameChars())
                limpio = limpio.Replace(c.ToString(), string.Empty);

            if (limpio.Length > 40)
                limpio = limpio.Substring(0, 40);
            if (string.IsNullOrWhiteSpace(limpio))
                limpio = "CLIENTE";

            return "Estado_Cuenta_" + idCliente.ToString(CultureInfo.InvariantCulture) + "_" + limpio + ".pdf";
        }

        private static int LeerEntero(string valor)
        {
            int resultado;
            int.TryParse(valor, out resultado);
            return resultado;
        }

        private static decimal LeerDecimal(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return 0m;
            if (valor is decimal)
                return (decimal)valor;
            if (valor is int || valor is long || valor is double || valor is float)
                return Convert.ToDecimal(valor, CultureInfo.InvariantCulture);

            decimal resultado;
            string texto = Convert.ToString(valor);
            if (decimal.TryParse(texto, NumberStyles.Any, CultureInfo.CurrentCulture, out resultado))
                return resultado;
            decimal.TryParse(Convert.ToString(valor, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out resultado);
            return resultado;
        }

        // Generador PDF 1.4 multipagina A4 (595x842 pt) sin dependencias externas
        internal static byte[] GenerarPdfEstadoCuenta(
            DataTable datos,
            string nombreCliente,
            string codigoCliente,
            string identificacion,
            decimal totalPendiente,
            int vencidos,
            bool incluyePagados)
        {
            const float pageW = 595f;
            const float pageH = 842f;
            const float marginL = 28f;
            const float marginR = 28f;
            const float contentW = pageW - marginL - marginR; // 539 pt
            const float bottomLimit = 55f;

            // Columnas: Proceso, Fecha, Vence, Servicio, Detalle, Deuda, Abono, Saldo, Estado
            float[] colX = { marginL, 84f, 130f, 176f, 274f, 376f, 422f, 468f, 514f };
            float[] colW = { 54f, 44f, 44f, 96f, 100f, 44f, 44f, 44f, 53f };

            List<StringBuilder> paginas = new List<StringBuilder>();
            StringBuilder sb = new StringBuilder();
            paginas.Add(sb);

            float y = pageH - 28f;

            // Banner superior (#00b0f0)
            float bannerH = 44f;
            sb.AppendFormat(CultureInfo.InvariantCulture, "0.000 0.690 0.941 rg {0:0.00} {1:0.00} {2:0.00} {3:0.00} re f\n", marginL, y - bannerH, contentW, bannerH);
            AgregarTextoPdf(sb, "Estado de cuenta Numeros Asesores", marginL + 12f, y - 27f, 13.5f, true, 1f, 1f, 1f);

            // Caja blanca logo
            sb.AppendFormat(CultureInfo.InvariantCulture, "1 1 1 rg {0:0.00} {1:0.00} 118 30 re f\n", marginL + contentW - 128f, y - 37f);
            AgregarTextoPdf(sb, "NUMEROS", marginL + contentW - 118f, y - 20f, 10f, true, 0.00f, 0.47f, 0.71f);
            AgregarTextoPdf(sb, "ASESORIA Y SERVICIOS", marginL + contentW - 118f, y - 31f, 6.2f, true, 0.39f, 0.45f, 0.55f);

            y -= (bannerH + 14f);

            // Bloque datos cliente
            string codigoTexto = string.IsNullOrWhiteSpace(identificacion) ? codigoCliente : codigoCliente + " / " + identificacion;
            string fechaEmision = ObtenerFechaLocalEcuador().ToString("dd/MM/yyyy");
            sb.AppendFormat(CultureInfo.InvariantCulture, "0.973 0.980 0.988 rg {0:0.00} {1:0.00} {2:0.00} 42 re f\n", marginL, y - 42f, contentW);
            sb.AppendFormat(CultureInfo.InvariantCulture, "0.886 0.910 0.941 RG 0.6 w {0:0.00} {1:0.00} {2:0.00} 42 re S\n", marginL, y - 42f, contentW);

            AgregarTextoPdf(sb, "Cliente:", marginL + 8f, y - 14f, 8.5f, true, 0.28f, 0.33f, 0.41f);
            AgregarTextoPdf(sb, TruncarParaAncho(nombreCliente, 240f, 8.5f, false), marginL + 52f, y - 14f, 8.5f, false, 0.06f, 0.09f, 0.16f);
            AgregarTextoPdf(sb, "Fecha:", marginL + 360f, y - 14f, 8.5f, true, 0.28f, 0.33f, 0.41f);
            AgregarTextoPdf(sb, fechaEmision, marginL + 398f, y - 14f, 8.5f, false, 0.06f, 0.09f, 0.16f);

            AgregarTextoPdf(sb, "Codigo:", marginL + 8f, y - 30f, 8.5f, true, 0.28f, 0.33f, 0.41f);
            AgregarTextoPdf(sb, codigoTexto, marginL + 52f, y - 30f, 8.5f, false, 0.06f, 0.09f, 0.16f);
            AgregarTextoPdf(sb, "Filtro:", marginL + 360f, y - 30f, 8.5f, true, 0.28f, 0.33f, 0.41f);
            AgregarTextoPdf(sb, incluyePagados ? "Pendientes y pagados" : "Solo pendientes", marginL + 398f, y - 30f, 8.5f, false, 0.06f, 0.09f, 0.16f);

            y -= 52f;

            Action<StringBuilder, float> dibujarCabeceraTabla = delegate(StringBuilder target, float topY)
            {
                target.AppendFormat(CultureInfo.InvariantCulture, "0.000 0.690 0.941 rg {0:0.00} {1:0.00} {2:0.00} 18 re f\n", marginL, topY - 18f, contentW);
                string[] headers = { "PROCESO", "EMISION", "VENCE", "SERVICIO", "DETALLE", "DEUDA", "ABONO", "SALDO", "ESTADO" };
                for (int i = 0; i < headers.Length; i++)
                {
                    if (i >= 5 && i <= 7)
                        AgregarTextoDerechaPdf(target, headers[i], colX[i] + colW[i] - 2f, topY - 12f, 7f, true, 1f, 1f, 1f);
                    else
                        AgregarTextoPdf(target, headers[i], colX[i] + 2f, topY - 12f, 7f, true, 1f, 1f, 1f);
                }
            };

            dibujarCabeceraTabla(sb, y);
            y -= 22f;

            if (datos == null || datos.Rows.Count == 0)
            {
                AgregarTextoPdf(sb, "No existen documentos registrados para el filtro seleccionado.", marginL + 6f, y - 8f, 8.5f, false, 0.39f, 0.45f, 0.55f);
                y -= 24f;
            }
            else
            {
                foreach (DataRow row in datos.Rows)
                {
                    string proceso = Convert.ToString(row["NumeroDocumento"]);
                    string emision = FormatearFechaPdf(row["FechaEmision"]);
                    string vence = FormatearFechaPdf(row["FechaVencimiento"]);
                    string servicio = Convert.ToString(row["Servicio"]);
                    string detalle = Convert.ToString(row["Detalle"]);
                    decimal deuda = LeerDecimal(row["MontoOriginal"]);
                    decimal abono = LeerDecimal(row["MontoPagado"]);
                    decimal anticipo = datos.Columns.Contains("Anticipo") ? LeerDecimal(row["Anticipo"]) : 0m;
                    decimal condonado = datos.Columns.Contains("MontoCondonado") ? LeerDecimal(row["MontoCondonado"]) : 0m;
                    decimal saldo = LeerDecimal(row["SaldoPendiente"]);
                    string estado = Convert.ToString(row["EstadoCobranza"]);

                    List<string> lProceso = DividirTextoEnLineas(proceso, colW[0] - 4f, 7f, false);
                    List<string> lServicio = DividirTextoEnLineas(servicio, colW[3] - 4f, 7f, true);
                    List<string> lDetalle = DividirTextoEnLineas(string.IsNullOrWhiteSpace(detalle) ? "-" : detalle, colW[4] - 4f, 7f, false);
                    List<string> lEstado = DividirTextoEnLineas((estado ?? string.Empty).Replace("_", " "), colW[8] - 4f, 6.5f, false);

                    string notaAjuste = string.Empty;
                    if (anticipo > 0m || condonado > 0m)
                    {
                        List<string> notas = new List<string>();
                        if (anticipo > 0m) notas.Add("Ant:" + anticipo.ToString("N2", CultureInfo.InvariantCulture));
                        if (condonado > 0m) notas.Add("Cond:" + condonado.ToString("N2", CultureInfo.InvariantCulture));
                        notaAjuste = string.Join(" ", notas);
                    }

                    int maxLineas = Math.Max(Math.Max(lProceso.Count, lServicio.Count), Math.Max(lDetalle.Count, lEstado.Count));
                    if (!string.IsNullOrEmpty(notaAjuste))
                        maxLineas = Math.Max(maxLineas, 2);

                    float rowH = Math.Max(16f, maxLineas * 9.5f + 6f);

                    if (y - rowH < bottomLimit + 70f)
                    {
                        sb = new StringBuilder();
                        paginas.Add(sb);
                        y = pageH - 36f;
                        dibujarCabeceraTabla(sb, y);
                        y -= 22f;
                    }

                    bool esPagado = saldo <= 0m;
                    float cr = esPagado ? 0.45f : 0.06f;
                    float cg = esPagado ? 0.50f : 0.09f;
                    float cb = esPagado ? 0.56f : 0.16f;

                    float textTopY = y - 9f;
                    for (int i = 0; i < lProceso.Count; i++)
                        AgregarTextoPdf(sb, lProceso[i], colX[0] + 2f, textTopY - (i * 9.5f), 7f, false, cr, cg, cb);

                    AgregarTextoPdf(sb, emision, colX[1] + 2f, textTopY, 7f, false, cr, cg, cb);
                    AgregarTextoPdf(sb, vence, colX[2] + 2f, textTopY, 7f, false, cr, cg, cb);

                    for (int i = 0; i < lServicio.Count; i++)
                        AgregarTextoPdf(sb, lServicio[i], colX[3] + 2f, textTopY - (i * 9.5f), 7f, true, cr, cg, cb);

                    for (int i = 0; i < lDetalle.Count; i++)
                        AgregarTextoPdf(sb, lDetalle[i], colX[4] + 2f, textTopY - (i * 9.5f), 7f, false, cr, cg, cb);

                    AgregarTextoDerechaPdf(sb, deuda.ToString("N2", CultureInfo.InvariantCulture), colX[5] + colW[5] - 2f, textTopY, 7f, false, cr, cg, cb);
                    AgregarTextoDerechaPdf(sb, abono.ToString("N2", CultureInfo.InvariantCulture), colX[6] + colW[6] - 2f, textTopY, 7f, false, cr, cg, cb);
                    if (!string.IsNullOrEmpty(notaAjuste))
                        AgregarTextoDerechaPdf(sb, notaAjuste, colX[6] + colW[6] - 2f, textTopY - 9f, 5.5f, false, 0.01f, 0.52f, 0.78f);

                    AgregarTextoDerechaPdf(sb, saldo.ToString("N2", CultureInfo.InvariantCulture), colX[7] + colW[7] - 2f, textTopY, 7.2f, true, cr, cg, cb);

                    for (int i = 0; i < lEstado.Count; i++)
                        AgregarTextoPdf(sb, lEstado[i], colX[8] + 2f, textTopY - (i * 8.5f), 6.5f, false, cr, cg, cb);

                    y -= rowH;
                    sb.AppendFormat(CultureInfo.InvariantCulture, "0.886 0.910 0.941 RG 0.4 w {0:0.00} {1:0.00} m {2:0.00} {1:0.00} l S\n", marginL, y, marginL + contentW);
                }
            }

            if (y < bottomLimit + 76f)
            {
                sb = new StringBuilder();
                paginas.Add(sb);
                y = pageH - 42f;
            }

            y -= 6f;
            sb.AppendFormat(CultureInfo.InvariantCulture, "0.973 0.980 0.988 rg {0:0.00} {1:0.00} {2:0.00} 22 re f\n", marginL, y - 22f, contentW);
            AgregarTextoPdf(sb, "Documentos vencidos: " + vencidos.ToString(CultureInfo.InvariantCulture), marginL + 10f, y - 14f, 8.5f, false, 0.28f, 0.33f, 0.41f);
            AgregarTextoDerechaPdf(sb, "Total saldo pendiente: $ " + totalPendiente.ToString("N2", CultureInfo.InvariantCulture), marginL + contentW - 10f, y - 14f, 10f, true, 0.06f, 0.09f, 0.16f);

            y -= 32f;
            float boxH = 42f;
            sb.AppendFormat(CultureInfo.InvariantCulture, "0.580 0.639 0.722 RG 0.7 w {0:0.00} {1:0.00} {2:0.00} {3:0.00} re S\n", marginL, y - boxH, contentW, boxH);
            AgregarTextoPdf(sb, "Por favor realizar su pago a la Cuenta Corriente Banco Pichincha No. 2100332918, RUC 1793225825001", marginL + 10f, y - 12f, 7.5f, false, 0.06f, 0.09f, 0.16f);
            AgregarTextoPdf(sb, "a nombre de NUMEROS ASESORIA LEGAL Y TRIBUTARIA S.A.S.", marginL + 10f, y - 23f, 7.5f, true, 0.06f, 0.09f, 0.16f);
            AgregarTextoPdf(sb, "Le agradecemos confirmar su pago a: administrativo@numerosasesores.com  |  WhatsApp: 098-458-2615", marginL + 10f, y - 34f, 7.5f, true, 0.06f, 0.09f, 0.16f);

            return CompilarDocumentoPdf(paginas, pageW, pageH);
        }

        private static byte[] CompilarDocumentoPdf(List<StringBuilder> paginas, float pageW, float pageH)
        {
            Encoding enc = Encoding.GetEncoding(1252);
            List<byte[]> objetos = new List<byte[]>();
            objetos.Add(new byte[0]); // 0 dummy

            // 1: Catalog, 2: Pages, 3: Font F1, 4: Font F2
            objetos.Add(enc.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"));
            objetos.Add(new byte[0]); // placeholder Pages
            objetos.Add(enc.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"));
            objetos.Add(enc.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"));

            List<int> pageObjNums = new List<int>();
            foreach (StringBuilder pagina in paginas)
            {
                int contentNum = objetos.Count;
                byte[] streamBytes = enc.GetBytes(pagina.ToString());
                byte[] streamHeader = enc.GetBytes("<< /Length " + streamBytes.Length + " >>\nstream\n");
                byte[] streamFooter = enc.GetBytes("\nendstream");
                byte[] streamObj = new byte[streamHeader.Length + streamBytes.Length + streamFooter.Length];
                System.Buffer.BlockCopy(streamHeader, 0, streamObj, 0, streamHeader.Length);
                System.Buffer.BlockCopy(streamBytes, 0, streamObj, streamHeader.Length, streamBytes.Length);
                System.Buffer.BlockCopy(streamFooter, 0, streamObj, streamHeader.Length + streamBytes.Length, streamFooter.Length);
                objetos.Add(streamObj);

                int pageNum = objetos.Count;
                pageObjNums.Add(pageNum);
                string pageDict = string.Format(
                    CultureInfo.InvariantCulture,
                    "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0:0} {1:0}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {2} 0 R >>",
                    pageW, pageH, contentNum);
                objetos.Add(enc.GetBytes(pageDict));
            }

            StringBuilder kids = new StringBuilder();
            foreach (int pNum in pageObjNums)
                kids.Append(pNum).Append(" 0 R ");
            objetos[2] = enc.GetBytes("<< /Type /Pages /Kids [" + kids.ToString().Trim() + "] /Count " + pageObjNums.Count + " >>");

            using (MemoryStream ms = new MemoryStream())
            {
                byte[] header = enc.GetBytes("%PDF-1.4\n");
                ms.Write(header, 0, header.Length);

                long[] offsets = new long[objetos.Count];
                for (int i = 1; i < objetos.Count; i++)
                {
                    offsets[i] = ms.Position;
                    byte[] objHead = enc.GetBytes(i.ToString(CultureInfo.InvariantCulture) + " 0 obj\n");
                    ms.Write(objHead, 0, objHead.Length);
                    ms.Write(objetos[i], 0, objetos[i].Length);
                    byte[] objFoot = enc.GetBytes("\nendobj\n");
                    ms.Write(objFoot, 0, objFoot.Length);
                }

                long xrefOffset = ms.Position;
                byte[] xrefHead = enc.GetBytes("xref\n0 " + objetos.Count.ToString(CultureInfo.InvariantCulture) + "\n0000000000 65535 f \n");
                ms.Write(xrefHead, 0, xrefHead.Length);

                for (int i = 1; i < objetos.Count; i++)
                {
                    byte[] entry = enc.GetBytes(offsets[i].ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
                    ms.Write(entry, 0, entry.Length);
                }

                byte[] trailer = enc.GetBytes("trailer\n<< /Size " + objetos.Count.ToString(CultureInfo.InvariantCulture) + " /Root 1 0 R >>\nstartxref\n" + xrefOffset.ToString(CultureInfo.InvariantCulture) + "\n%%EOF");
                ms.Write(trailer, 0, trailer.Length);
                return ms.ToArray();
            }
        }

        private static void AgregarTextoPdf(StringBuilder sb, string texto, float x, float y, float size, bool bold, float r, float g, float b)
        {
            sb.AppendFormat(CultureInfo.InvariantCulture, "BT\n{0:0.000} {1:0.000} {2:0.000} rg\n{3} {4:0.0} Tf\n{5:0.00} {6:0.00} Td\n({7}) Tj\nET\n",
                r, g, b, bold ? "/F2" : "/F1", size, x, y, EscaparPdf(texto));
        }

        private static void AgregarTextoDerechaPdf(StringBuilder sb, string texto, float rightX, float y, float size, bool bold, float r, float g, float b)
        {
            float ancho = MedirTextoPdf(texto, bold, size);
            AgregarTextoPdf(sb, texto, rightX - ancho, y, size, bold, r, g, b);
        }

        private static string FormatearFechaPdf(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return "-";
            DateTime dt;
            if (DateTime.TryParse(Convert.ToString(valor), out dt))
                return dt.ToString("dd/MM/yyyy");
            return "-";
        }

        private static List<string> DividirTextoEnLineas(string texto, float anchoMax, float size, bool bold)
        {
            List<string> lineas = new List<string>();
            string limpio = LimpiarTextoPdf(texto);
            if (string.IsNullOrEmpty(limpio))
            {
                lineas.Add("-");
                return lineas;
            }

            string[] palabras = limpio.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            StringBuilder actual = new StringBuilder();
            foreach (string palabra in palabras)
            {
                string candidato = actual.Length == 0 ? palabra : actual.ToString() + " " + palabra;
                if (MedirTextoPdf(candidato, bold, size) <= anchoMax)
                {
                    actual.Clear();
                    actual.Append(candidato);
                }
                else
                {
                    if (actual.Length > 0)
                    {
                        lineas.Add(actual.ToString());
                        actual.Clear();
                    }
                    if (MedirTextoPdf(palabra, bold, size) <= anchoMax)
                    {
                        actual.Append(palabra);
                    }
                    else
                    {
                        lineas.Add(TruncarParaAncho(palabra, anchoMax, size, bold));
                    }
                }
            }
            if (actual.Length > 0)
                lineas.Add(actual.ToString());

            return lineas.Count == 0 ? new List<string> { "-" } : lineas;
        }

        private static string TruncarParaAncho(string texto, float anchoMax, float size, bool bold)
        {
            string limpio = LimpiarTextoPdf(texto);
            if (MedirTextoPdf(limpio, bold, size) <= anchoMax)
                return limpio;

            StringBuilder sb = new StringBuilder();
            foreach (char c in limpio)
            {
                if (MedirTextoPdf(sb.ToString() + c + "...", bold, size) > anchoMax)
                    break;
                sb.Append(c);
            }
            return sb.ToString() + "...";
        }

        private static float MedirTextoPdf(string texto, bool bold, float size)
        {
            if (string.IsNullOrEmpty(texto))
                return 0f;
            float factor = size / 1000f;
            float total = 0f;
            foreach (char c in texto)
            {
                if (c == ' ' || c == '.' || c == ',' || c == ':' || c == ';' || c == 'i' || c == 'l' || c == 'I')
                    total += 278f * factor;
                else if (c == 'm' || c == 'w' || c == 'M' || c == 'W')
                    total += (bold ? 944f : 833f) * factor;
                else if (char.IsUpper(c))
                    total += (bold ? 722f : 667f) * factor;
                else if (char.IsDigit(c))
                    total += 556f * factor;
                else
                    total += (bold ? 600f : 535f) * factor;
            }
            return total;
        }

        private static string LimpiarTextoPdf(string texto)
        {
            string norm = (texto ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Replace("\t", " ").Trim();
            Encoding win1252 = Encoding.GetEncoding(1252);
            byte[] bytes = win1252.GetBytes(norm);
            return win1252.GetString(bytes);
        }

        private static string EscaparPdf(string texto)
        {
            return LimpiarTextoPdf(texto).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }
    }
}
