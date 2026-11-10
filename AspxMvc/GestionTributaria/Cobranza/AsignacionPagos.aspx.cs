using AspxMvc.Clases;
using System;
using System.Data;
using System.Globalization;
using System.Text;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class AsignacionPagos : System.Web.UI.Page
    {
        private CobranzaDataAccess _dataAccess = new CobranzaDataAccess();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                Response.Redirect("~/Principal.aspx");
                return;
            }

            if (!IsPostBack)
            {
                ViewState["CurrentEstado"] = "STAND_BY";
                ConfigurarAutocompleteClientes();
                CargarPagos("STAND_BY");
            }
        }

        private void MostrarMensaje(string mensaje, bool esError = false)
        {
            lblMensaje.Text = mensaje;
            lblMensaje.CssClass = esError ? "cob-error" : "cob-message";
            lblMensaje.Visible = true;
        }

        private void ConfigurarAutocompleteClientes()
        {
            try
            {
                txtBuscarCliente.Attributes["list"] = "dlClientesAsignacion";
                txtBuscarCliente.Attributes["autocomplete"] = "off";
                DataTable clientes = _dataAccess.ObtenerClientesCobranza();
                StringBuilder sb = new StringBuilder();
                sb.Append("<datalist id=\"dlClientesAsignacion\">");
                foreach (DataRow row in clientes.Rows)
                {
                    string nombre = Convert.ToString(row["Cliente"]).Trim();
                    if (!string.IsNullOrEmpty(nombre))
                    {
                        sb.AppendFormat("<option value=\"{0}\"></option>", System.Web.HttpUtility.HtmlEncode(nombre));
                    }
                }
                sb.Append("</datalist>");
                litClientesDatalist.Text = sb.ToString();
            }
            catch { }
        }

        private void CargarPagos(string estado, string filtroCliente = "")
        {
            try
            {
                DataTable dt = _dataAccess.ObtenerPagosStandBy(estado);
                
                if (!string.IsNullOrWhiteSpace(filtroCliente))
                {
                    DataView dv = dt.DefaultView;
                    dv.RowFilter = string.Format("Cliente LIKE '%{0}%'", filtroCliente.Replace("'", "''"));
                    dt = dv.ToTable();
                }

                gvPagos.DataSource = dt;
                gvPagos.DataBind();

                // Llenar dropdown de selección de pagos
                ddlPagos.Items.Clear();
                ddlPagos.Items.Add(new ListItem("-- Seleccione un pago encontrado --", "0"));

                foreach (DataRow r in dt.Rows)
                {
                    int id = Convert.ToInt32(r["IdValidacion"]);
                    string cliente = Convert.ToString(r["Cliente"]);
                    decimal monto = Convert.ToDecimal(r["MontoPagado"]);
                    string fecha = Convert.ToDateTime(r["FechaPago"]).ToString("dd/MM/yyyy");
                    string destino = DescribirDestinoPago(r["EsGlobal"], r["NumeroProceso"], r["Servicio"], r["DocumentoExterno"]);
                    string texto = string.Format("{0} | {1:C} | {2} | Pago #{3} | {4}", destino, monto, fecha, id, cliente);
                    ddlPagos.Items.Add(new ListItem(texto, id.ToString()));
                }

                ViewState["CurrentEstado"] = estado;
                if (estado == "STAND_BY")
                {
                    btnTabStandBy.CssClass = "cob-tab-btn is-active";
                    btnTabAsignados.CssClass = "cob-tab-btn";
                    lblTituloPanel.Text = "Información del pago en Stand By";
                    lblTituloTabla.Text = "Listado de pagos en Stand By (Pendientes de asignación)";
                    lblEstadoBadge.Text = "● EN STAND BY";
                    lblEstadoBadge.CssClass = "badge badge-standby";
                    btnAprobarPago.Visible = true;
                }
                else
                {
                    btnTabStandBy.CssClass = "cob-tab-btn";
                    btnTabAsignados.CssClass = "cob-tab-btn is-active";
                    lblTituloPanel.Text = "Información del pago asignado";
                    lblTituloTabla.Text = "Historial de pagos asignados y validados";
                    lblEstadoBadge.Text = "✓ PAGO ASIGNADO Y VALIDADO";
                    lblEstadoBadge.CssClass = "badge badge-asignado";
                    btnAprobarPago.Visible = false;
                }

                // Si se buscó un cliente y tiene pagos, desplegar automáticamente el primero
                if (dt.Rows.Count > 0 && !string.IsNullOrWhiteSpace(filtroCliente))
                {
                    int primerId = Convert.ToInt32(dt.Rows[0]["IdValidacion"]);
                    ddlPagos.SelectedValue = primerId.ToString();
                    CargarDetallePago(primerId, dt.Rows[0]);
                }
                else if (ddlPagos.SelectedValue == "0" || string.IsNullOrEmpty(ddlPagos.SelectedValue))
                {
                    LimpiarFormularioDetalle();
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al consultar los pagos: " + ex.Message, true);
            }
        }

        private void LimpiarFormularioDetalle()
        {
            hfIdValidacion.Value = "0";
            txtCliente.Text = string.Empty;
            txtDocumento.Text = string.Empty;
            txtFechaPago.Text = string.Empty;
            txtMetodoPago.Text = string.Empty;
            txtMonto.Text = string.Empty;
            txtReferencia.Text = string.Empty;
            txtObservacion.Text = string.Empty;
            imgComprobante.Visible = false;
            lnkComprobante.Visible = false;
            lblSinComprobante.Visible = true;
            pnlDistribuciones.Visible = false;
            pnlFormularioDetalle.Visible = false;
            pnlSinSeleccion.Visible = true;
        }

        protected static string DescribirDestinoPago(object esGlobal, object proceso, object servicio, object documentoExterno)
        {
            if (Convert.ToBoolean(esGlobal))
                return "Pago global";

            string numero = Convert.ToString(proceso).Trim();
            string nombre = Convert.ToString(servicio).Trim();
            if (numero.Length > 0)
                return nombre.Length > 0 ? "Proceso " + numero + " · " + nombre : "Proceso " + numero;
            if (nombre.Length > 0)
                return nombre;

            string documento = Convert.ToString(documentoExterno).Trim();
            return documento.Length > 0 ? "Documento " + documento : "Sin datos de la venta";
        }

        private void CargarDetallePago(int idValidacion, DataRow row = null)
        {
            if (idValidacion <= 0)
            {
                LimpiarFormularioDetalle();
                return;
            }

            try
            {
                if (row == null)
                {
                    string estado = Convert.ToString(ViewState["CurrentEstado"]) ?? "STAND_BY";
                    DataTable pagos = _dataAccess.ObtenerPagosStandBy(estado, idValidacion);
                    if (pagos.Rows.Count > 0)
                        row = pagos.Rows[0];
                }

                if (row == null)
                {
                    LimpiarFormularioDetalle();
                    return;
                }

                hfIdValidacion.Value = idValidacion.ToString();
                txtCliente.Text = Convert.ToString(row["Cliente"]);
                txtFechaPago.Text = Convert.ToDateTime(row["FechaPago"]).ToString("dd/MM/yyyy");
                txtMetodoPago.Text = Convert.ToString(row["MetodoPago"]);
                txtMonto.Text = Convert.ToDecimal(row["MontoPagado"]).ToString("N2");
                txtReferencia.Text = Convert.ToString(row["Referencia"]);
                txtObservacion.Text = Convert.ToString(row["Observacion"]);

                bool esGlobal = Convert.ToBoolean(row["EsGlobal"]);
                if (esGlobal)
                {
                    divDocumento.Visible = false;
                    pnlDistribuciones.Visible = true;

                    DataTable dtDetalles = _dataAccess.ObtenerDetallesValidacion(idValidacion);
                    gvDistribuciones.DataSource = dtDetalles;
                    gvDistribuciones.DataBind();
                }
                else
                {
                    divDocumento.Visible = true;
                    pnlDistribuciones.Visible = false;
                    txtDocumento.Text = DescribirDestinoPago(false, row["NumeroProceso"], row["Servicio"], row["DocumentoExterno"]);
                }

                // Comprobante
                string rutaRelativa = Convert.ToString(row["RutaArchivo"]);
                if (!string.IsNullOrWhiteSpace(rutaRelativa))
                {
                    string rutaUrl = ResolveUrl(rutaRelativa);
                    string extension = System.IO.Path.GetExtension(rutaRelativa).ToLowerInvariant();

                    lnkComprobante.NavigateUrl = rutaUrl;
                    lnkComprobante.Visible = true;
                    lblSinComprobante.Visible = false;

                    if (extension == ".jpg" || extension == ".jpeg" || extension == ".jpe" || extension == ".png" || extension == ".gif" || extension == ".bmp" || extension == ".webp" || extension == ".tif" || extension == ".tiff")
                    {
                        imgComprobante.ImageUrl = rutaUrl;
                        imgComprobante.Visible = true;
                    }
                    else
                    {
                        imgComprobante.Visible = false;
                    }
                }
                else
                {
                    imgComprobante.Visible = false;
                    lnkComprobante.Visible = false;
                    lblSinComprobante.Visible = true;
                }

                if (ddlPagos.Items.FindByValue(idValidacion.ToString()) != null)
                {
                    ddlPagos.SelectedValue = idValidacion.ToString();
                }

                // Mostrar formulario y ocultar placeholder vacío
                pnlFormularioDetalle.Visible = true;
                pnlSinSeleccion.Visible = false;
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al mostrar los detalles del pago: " + ex.Message, true);
            }
        }

        protected void btnTabStandBy_Click(object sender, EventArgs e)
        {
            txtBuscarCliente.Text = string.Empty;
            CargarPagos("STAND_BY");
        }

        protected void btnTabAsignados_Click(object sender, EventArgs e)
        {
            txtBuscarCliente.Text = string.Empty;
            CargarPagos("ASIGNADO");
        }

        protected void txtBuscarCliente_TextChanged(object sender, EventArgs e)
        {
            string estado = Convert.ToString(ViewState["CurrentEstado"]) ?? "STAND_BY";
            CargarPagos(estado, txtBuscarCliente.Text.Trim());
        }

        protected void ddlPagos_SelectedIndexChanged(object sender, EventArgs e)
        {
            int idValidacion;
            if (int.TryParse(ddlPagos.SelectedValue, out idValidacion) && idValidacion > 0)
            {
                CargarDetallePago(idValidacion);
            }
            else
            {
                LimpiarFormularioDetalle();
            }
        }

        protected void gvPagos_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "CargarPago")
            {
                int idValidacion = Convert.ToInt32(e.CommandArgument);
                CargarDetallePago(idValidacion);
            }
            else if (e.CommandName == "EliminarPendiente")
            {
                try
                {
                    _dataAccess.EliminarPagoStandBy(Convert.ToInt32(e.CommandArgument), ObtenerUsuarioActual(), false);
                    gvPagos.EditIndex = -1;
                    LimpiarFormularioDetalle();
                    CargarPagos("STAND_BY", txtBuscarCliente.Text.Trim());
                    MostrarMensaje("El pago pendiente fue eliminado.");
                }
                catch (Exception ex)
                {
                    MostrarMensaje(ex.Message, true);
                }
            }
        }

        protected void gvPagos_RowEditing(object sender, GridViewEditEventArgs e)
        {
            if (!string.Equals(Convert.ToString(ViewState["CurrentEstado"]), "STAND_BY", StringComparison.OrdinalIgnoreCase))
            {
                e.Cancel = true;
                return;
            }
            gvPagos.EditIndex = e.NewEditIndex;
            CargarPagos("STAND_BY", txtBuscarCliente.Text.Trim());
        }

        protected void gvPagos_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e)
        {
            gvPagos.EditIndex = -1;
            CargarPagos(Convert.ToString(ViewState["CurrentEstado"]) ?? "STAND_BY", txtBuscarCliente.Text.Trim());
        }

        protected void gvPagos_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            try
            {
                GridViewRow row = gvPagos.Rows[e.RowIndex];
                int idValidacion = Convert.ToInt32(gvPagos.DataKeys[e.RowIndex].Value);
                DateTime fecha;
                decimal monto;
                if (!DateTime.TryParse(((TextBox)row.FindControl("txtEditFecha")).Text, out fecha))
                    throw new InvalidOperationException("Ingrese una fecha valida.");
                if (!decimal.TryParse(((TextBox)row.FindControl("txtEditMonto")).Text, NumberStyles.Any, CultureInfo.CurrentCulture, out monto)
                    && !decimal.TryParse(((TextBox)row.FindControl("txtEditMonto")).Text, NumberStyles.Any, CultureInfo.InvariantCulture, out monto))
                    throw new InvalidOperationException("Ingrese un monto valido.");

                _dataAccess.ActualizarPagoStandBy(idValidacion, fecha, monto,
                    ((DropDownList)row.FindControl("ddlEditMetodo")).SelectedValue,
                    ((TextBox)row.FindControl("txtEditReferencia")).Text,
                    ((TextBox)row.FindControl("txtEditObservacion")).Text,
                    ObtenerUsuarioActual(), false);
                gvPagos.EditIndex = -1;
                CargarPagos("STAND_BY", txtBuscarCliente.Text.Trim());
                MostrarMensaje("El pago pendiente fue actualizado.");
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, true);
            }
        }

        private int ObtenerUsuarioActual()
        {
            int usuario;
            if (int.TryParse(Convert.ToString(Session["userId"]), out usuario) && usuario > 0)
                return usuario;
            return (int?)Session["usu_secuencial"] ?? 1;
        }

        protected void btnCerrarDetalle_Click(object sender, EventArgs e)
        {
            LimpiarFormularioDetalle();
            if (ddlPagos.Items.Count > 0)
                ddlPagos.SelectedIndex = 0;
        }

        protected void btnAprobarPago_Click(object sender, EventArgs e)
        {
            try
            {
                int idValidacion;
                if (!int.TryParse(hfIdValidacion.Value, out idValidacion) || idValidacion <= 0)
                {
                    MostrarMensaje("Seleccione un pago en Stand By válido para aprobar.", true);
                    return;
                }

                int usuarioActual = ObtenerUsuarioActual();
                _dataAccess.AprobarPagoStandBy(idValidacion, usuarioActual);

                MostrarMensaje("¡El pago #" + idValidacion + " ha sido validado, debitado y asignado exitosamente al sistema!");
                LimpiarFormularioDetalle();
                CargarPagos("STAND_BY");
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al aprobar la asignación del pago: " + ex.Message, true);
            }
        }
    }
}
