using AspxMvc.Clases;
using System;
using System.Data;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class AcuerdosPago : System.Web.UI.Page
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
                CargarAcuerdos();
                txtFechaInicio.Text = DateTime.Today.ToString("yyyy-MM-dd");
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
        }

        private void CargarAcuerdos()
        {
            gvAcuerdos.DataSource = _dataAccess.ObtenerAcuerdos(ResolverClienteSeleccionado(), 0, string.Empty);
            gvAcuerdos.DataBind();
        }

        protected void txtCliente_TextChanged(object sender, EventArgs e)
        {
            CargarDocumentos();
            CargarAcuerdos();
        }

        protected void btnGuardar_Click(object sender, EventArgs e)
        {
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("No tiene permisos para registrar acuerdos de pago.");
                return;
            }

            try
            {
                DateTime fechaInicio;
                if (!DateTime.TryParse(txtFechaInicio.Text, out fechaInicio))
                {
                    MostrarMensaje("Ingrese una fecha de inicio valida.");
                    return;
                }

                decimal montoTotal;
                decimal montoInicial;
                int numeroCuotas;
                decimal.TryParse(txtMontoTotal.Text, out montoTotal);
                decimal.TryParse(txtMontoInicial.Text, out montoInicial);
                int.TryParse(txtNumeroCuotas.Text, out numeroCuotas);

                _dataAccess.GuardarAcuerdo(new CobranzaAcuerdoInput
                {
                    IdDocumentoCartera = LeerEntero(ddlDocumento.SelectedValue),
                    IdCliente = ResolverClienteSeleccionado(),
                    MontoTotal = montoTotal,
                    MontoInicial = montoInicial,
                    NumeroCuotas = numeroCuotas,
                    FechaInicio = fechaInicio,
                    Estado = "ACTIVO",
                    Observacion = txtObservacion.Text.Trim(),
                    UsuarioRegistro = LeerEntero(Session["userId"])
                });

                txtMontoTotal.Text = string.Empty;
                txtMontoInicial.Text = string.Empty;
                txtNumeroCuotas.Text = "3";
                txtObservacion.Text = string.Empty;
                CargarAcuerdos();
                MostrarMensaje("El acuerdo de pago se guardo correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message);
            }
        }

        protected void gvAcuerdos_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "VerCuotas")
                return;

            int index = Convert.ToInt32(e.CommandArgument);
            DataTable data = _dataAccess.ObtenerAcuerdos(ResolverClienteSeleccionado(), 0, string.Empty);
            if (index < 0 || index >= data.Rows.Count)
                return;

            int idAcuerdo = LeerEntero(data.Rows[index]["IdAcuerdo"]);
            lblCuotasTitulo.Text = "Cuotas del acuerdo #" + idAcuerdo;
            gvCuotas.DataSource = _dataAccess.ObtenerCuotasAcuerdo(idAcuerdo);
            gvCuotas.DataBind();
        }

        private void MostrarMensaje(string texto)
        {
            lblMessage.Text = texto;
            lblMessage.Visible = true;
        }

        private void ConfigurarAutocompleteClientes()
        {
            txtCliente.Attributes["list"] = "dlClientesAcuerdos";
            txtCliente.Attributes["autocomplete"] = "off";
            txtCliente.Attributes["oninput"] = "cobranzaSyncAutocomplete('" + txtCliente.ClientID + "','" + hfClienteId.ClientID + "','dlClientesAcuerdos')";
            litClientesDatalist.Text = ConstruirDatalistClientes("dlClientesAcuerdos");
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
