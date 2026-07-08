using AspxMvc.Clases;
using System;
using System.Data;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class Recordatorios : System.Web.UI.Page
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
                CargarResponsables();
                CargarDocumentos();
                CargarRecordatorios();
            }

            ConfigurarAutocompleteClientes();
        }

        private void CargarResponsables()
        {
            ddlResponsable.DataSource = _dataAccess.ObtenerResponsablesCobranza();
            ddlResponsable.DataTextField = "usu_nombre";
            ddlResponsable.DataValueField = "usu_secuencial";
            ddlResponsable.DataBind();
            ddlResponsable.Items.Insert(0, new ListItem("Usuario actual", "0"));
        }

        private void CargarDocumentos()
        {
            ddlDocumento.DataSource = _dataAccess.ObtenerDocumentosSelector(ResolverClienteSeleccionado());
            ddlDocumento.DataTextField = "NumeroDocumento";
            ddlDocumento.DataValueField = "IdDocumentoCartera";
            ddlDocumento.DataBind();
            ddlDocumento.Items.Insert(0, new ListItem("Sin documento especifico", "0"));
        }

        private void CargarRecordatorios()
        {
            gvRecordatorios.DataSource = _dataAccess.ObtenerRecordatorios(ResolverClienteSeleccionado(), 0, string.Empty);
            gvRecordatorios.DataBind();
        }

        protected void txtCliente_TextChanged(object sender, EventArgs e)
        {
            CargarDocumentos();
            CargarRecordatorios();
        }

        protected void btnGuardar_Click(object sender, EventArgs e)
        {
            try
            {
                DateTime fecha;
                if (!DateTime.TryParse(txtFechaRecordatorio.Text, out fecha))
                {
                    MostrarMensaje("Ingrese una fecha valida para el recordatorio.");
                    return;
                }

                int idUsuario = LeerEntero(ddlResponsable.SelectedValue);
                if (idUsuario == 0)
                    idUsuario = LeerEntero(Session["userId"]);

                _dataAccess.GuardarRecordatorio(new CobranzaRecordatorioInput
                {
                    IdDocumentoCartera = LeerEntero(ddlDocumento.SelectedValue),
                    IdCliente = ResolverClienteSeleccionado(),
                    FechaRecordatorio = fecha,
                    Asunto = txtAsunto.Text.Trim(),
                    Descripcion = txtDescripcion.Text.Trim(),
                    Estado = "PENDIENTE",
                    UsuarioAsignado = idUsuario,
                    UsuarioRegistro = LeerEntero(Session["userId"])
                });

                txtFechaRecordatorio.Text = string.Empty;
                txtAsunto.Text = string.Empty;
                txtDescripcion.Text = string.Empty;
                CargarRecordatorios();
                MostrarMensaje("El recordatorio se guardo correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message);
            }
        }

        protected void gvRecordatorios_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Completar")
                return;

            int index = Convert.ToInt32(e.CommandArgument);
            DataTable data = _dataAccess.ObtenerRecordatorios(ResolverClienteSeleccionado(), 0, string.Empty);
            if (index < 0 || index >= data.Rows.Count)
                return;

            int idRecordatorio = LeerEntero(data.Rows[index]["IdRecordatorio"]);
            _dataAccess.ActualizarEstadoRecordatorio(idRecordatorio, "COMPLETADO", LeerEntero(Session["userId"]));
            CargarRecordatorios();
            MostrarMensaje("El recordatorio se marco como completado.");
        }

        private void MostrarMensaje(string texto)
        {
            lblMessage.Text = texto;
            lblMessage.Visible = true;
        }

        private void ConfigurarAutocompleteClientes()
        {
            txtCliente.Attributes["list"] = "dlClientesRecordatorios";
            txtCliente.Attributes["autocomplete"] = "off";
            txtCliente.Attributes["oninput"] = "cobranzaSyncAutocomplete('" + txtCliente.ClientID + "','" + hfClienteId.ClientID + "','dlClientesRecordatorios')";
            litClientesDatalist.Text = ConstruirDatalistClientes("dlClientesRecordatorios");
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
