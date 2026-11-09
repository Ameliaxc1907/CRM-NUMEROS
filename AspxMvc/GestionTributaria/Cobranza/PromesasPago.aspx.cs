using AspxMvc.Clases;
using System;
using System.Data;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class PromesasPago : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();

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
                lblSchemaWarning.Visible = !_dataAccess.EsquemaCobranzaDisponible();
                lblSchemaWarning.Text = _dataAccess.ObtenerMensajeEsquema();
                int idCli = LeerEntero(Request.QueryString["idCli"]);
                if (idCli > 0)
                {
                    hfClienteId.Value = idCli.ToString();
                    txtCliente.Text = _dataAccess.ObtenerNombreClienteCobranza(idCli);
                }
                CargarDocumentos();
                CargarPromesas();
                txtFechaPromesa.Text = DateTime.Today.ToString("yyyy-MM-dd");
            }

            ConfigurarAutocompleteClientes();
        }

        private void CargarDocumentos()
        {
            int idCliente = ResolverClienteSeleccionado();
            ddlDocumento.Items.Clear();
            if (idCliente <= 0)
            {
                ddlDocumento.Items.Add(new ListItem("Seleccione primero un cliente", "0"));
                ddlDocumento.Enabled = false;
                return;
            }

            ddlDocumento.DataSource = _dataAccess.ObtenerDocumentosSelector(idCliente);
            ddlDocumento.DataTextField = "Descripcion";
            ddlDocumento.DataValueField = "IdDocumentoCartera";
            ddlDocumento.DataBind();
            ddlDocumento.Enabled = true;
            ddlDocumento.Items.Insert(0, new ListItem("Sin documento especifico", "0"));

            int idDoc = LeerEntero(Request.QueryString["idDoc"]);
            if (idDoc > 0 && ddlDocumento.Items.FindByValue(idDoc.ToString()) != null)
                ddlDocumento.SelectedValue = idDoc.ToString();
        }

        private void CargarPromesas()
        {
            gvPromesas.DataSource = _dataAccess.ObtenerPromesas(ResolverClienteSeleccionado(), 0, string.Empty);
            gvPromesas.DataBind();
        }

        protected void txtCliente_TextChanged(object sender, EventArgs e)
        {
            CargarDocumentos();
            CargarPromesas();
        }

        protected void btnGuardar_Click(object sender, EventArgs e)
        {
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("No tiene permisos para registrar promesas de pago.");
                return;
            }

            try
            {
                DateTime fechaPromesa;
                if (!DateTime.TryParse(txtFechaPromesa.Text, out fechaPromesa))
                {
                    MostrarMensaje("Ingrese una fecha valida para la promesa.");
                    return;
                }

                decimal monto;
                decimal.TryParse(txtMonto.Text, out monto);

                _dataAccess.GuardarPromesa(new CobranzaPromesaInput
                {
                    IdPromesaAnterior = LeerEntero(hfPromesaAnteriorId.Value),
                    IdDocumentoCartera = LeerEntero(ddlDocumento.SelectedValue),
                    IdCliente = ResolverClienteSeleccionado(),
                    FechaPromesa = fechaPromesa,
                    MontoPrometido = monto,
                    Estado = ddlEstado.SelectedValue,
                    Observacion = txtObservacion.Text.Trim(),
                    UsuarioRegistro = LeerEntero(Session["userId"])
                });

                txtMonto.Text = string.Empty;
                txtObservacion.Text = string.Empty;
                ddlEstado.SelectedValue = "VIGENTE";
                hfPromesaAnteriorId.Value = string.Empty;
                btnCancelarReprogramacion.Visible = false;
                btnGuardar.Text = "Guardar promesa";
                CargarPromesas();
                MostrarMensaje("La promesa se guardo correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message);
            }
        }

        protected void gvPromesas_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Cumplida" && e.CommandName != "Incumplida" && e.CommandName != "Reprogramar")
                return;

            int index;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out index) || index < 0 || index >= gvPromesas.DataKeys.Count)
                return;

            int idPromesa = LeerEntero(gvPromesas.DataKeys[index].Value);
            if (idPromesa <= 0)
                return;

            DataTable data = _dataAccess.ObtenerPromesas(ResolverClienteSeleccionado(), 0, string.Empty, idPromesa);
            if (data.Rows.Count == 0)
            {
                CargarPromesas();
                MostrarMensaje("La promesa seleccionada ya no está disponible.");
                return;
            }

            if (e.CommandName == "Reprogramar")
            {
                DataRow promesa = data.Rows[0];
                hfPromesaAnteriorId.Value = idPromesa.ToString();
                if (promesa["IdDocumentoCartera"] != DBNull.Value && ddlDocumento.Items.FindByValue(Convert.ToString(promesa["IdDocumentoCartera"])) != null)
                    ddlDocumento.SelectedValue = Convert.ToString(promesa["IdDocumentoCartera"]);
                txtFechaPromesa.Text = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd");
                txtMonto.Text = Convert.ToDecimal(promesa["MontoPrometido"]).ToString("0.00");
                txtObservacion.Text = "Reprogramacion de promesa #" + idPromesa + ". ";
                ddlEstado.SelectedValue = "VIGENTE";
                btnGuardar.Text = "Guardar reprogramacion";
                btnCancelarReprogramacion.Visible = true;
                MostrarMensaje("Edite la fecha, monto u observacion y guarde la reprogramacion.");
                return;
            }
            string estado = e.CommandName == "Cumplida" ? "CUMPLIDA" : "INCUMPLIDA";
            _dataAccess.ActualizarEstadoPromesa(idPromesa, estado, estado == "INCUMPLIDA" ? "Marcada desde bandeja de promesas." : null, LeerEntero(Session["userId"]));
            CargarPromesas();
            MostrarMensaje("La promesa se actualizo a " + estado + ".");
        }

        protected void btnCancelarReprogramacion_Click(object sender, EventArgs e)
        {
            hfPromesaAnteriorId.Value = string.Empty;
            btnCancelarReprogramacion.Visible = false;
            btnGuardar.Text = "Guardar promesa";
            txtMonto.Text = string.Empty;
            txtObservacion.Text = string.Empty;
        }

        private void MostrarMensaje(string texto)
        {
            lblMessage.Text = texto;
            lblMessage.Visible = true;
        }

        private void ConfigurarAutocompleteClientes()
        {
            txtCliente.Attributes["list"] = "dlClientesPromesas";
            txtCliente.Attributes["autocomplete"] = "off";
            txtCliente.Attributes["oninput"] = "cobranzaSyncAutocomplete('" + txtCliente.ClientID + "','" + hfClienteId.ClientID + "','dlClientesPromesas')";
            litClientesDatalist.Text = ConstruirDatalistClientes("dlClientesPromesas");
        }

        private int ResolverClienteSeleccionado()
        {
            int idCliente = LeerEntero(hfClienteId.Value);
            if (idCliente > 0)
            {
                string nombreCliente = _dataAccess.ObtenerNombreClienteCobranza(idCliente);
                if (string.Equals(nombreCliente, txtCliente.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                    return idCliente;

                // El usuario cambio el nombre despues de seleccionar otra sugerencia.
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

        private static int LeerEntero(object valor)
        {
            int resultado;
            int.TryParse(Convert.ToString(valor), out resultado);
            return resultado;
        }
    }
}
