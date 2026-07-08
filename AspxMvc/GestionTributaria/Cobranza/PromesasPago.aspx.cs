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
            ddlDocumento.DataSource = _dataAccess.ObtenerDocumentosSelector(idCliente);
            ddlDocumento.DataTextField = "NumeroDocumento";
            ddlDocumento.DataValueField = "IdDocumentoCartera";
            ddlDocumento.DataBind();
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
            if (e.CommandName != "Cumplida" && e.CommandName != "Incumplida")
                return;

            int index = Convert.ToInt32(e.CommandArgument);
            DataTable data = _dataAccess.ObtenerPromesas(ResolverClienteSeleccionado(), 0, string.Empty);
            if (index < 0 || index >= data.Rows.Count)
                return;

            int idPromesa = LeerEntero(data.Rows[index]["IdPromesa"]);
            string estado = e.CommandName == "Cumplida" ? "CUMPLIDA" : "INCUMPLIDA";
            _dataAccess.ActualizarEstadoPromesa(idPromesa, estado, estado == "INCUMPLIDA" ? "Marcada desde bandeja de promesas." : null, LeerEntero(Session["userId"]));
            CargarPromesas();
            MostrarMensaje("La promesa se actualizo a " + estado + ".");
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
                return idCliente;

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
