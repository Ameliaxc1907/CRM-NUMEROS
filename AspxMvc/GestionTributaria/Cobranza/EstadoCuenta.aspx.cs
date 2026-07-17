using AspxMvc.Clases;
using System;
using System.Data;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class EstadoCuenta : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!CobranzaAuthorization.PuedeVer(Session, "~/GestionTributaria/Cobranza/EstadoCuenta.aspx"))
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
                ConsultarEstadoCuenta();
            }

            ConfigurarAutocompleteClientes();
        }

        protected void txtCliente_TextChanged(object sender, EventArgs e)
        {
            ResolverClienteSeleccionado();
            ConsultarEstadoCuenta();
        }

        protected void btnConsultar_Click(object sender, EventArgs e)
        {
            ConsultarEstadoCuenta();
        }

        private void ConsultarEstadoCuenta()
        {
            int idCliente = ResolverClienteSeleccionado();
            if (idCliente <= 0)
            {
                gvEstadoCuenta.DataSource = null;
                gvEstadoCuenta.DataBind();
                lblCliente.Text = "-";
                lblTotalPendiente.Text = "0.00";
                lblVencidos.Text = "0";
                return;
            }

            DataTable datos = _dataAccess.ObtenerEstadoCuenta(idCliente);
            gvEstadoCuenta.DataSource = datos;
            gvEstadoCuenta.DataBind();

            decimal total = 0m;
            int vencidos = 0;
            foreach (DataRow row in datos.Rows)
            {
                decimal saldo;
                decimal.TryParse(Convert.ToString(row["SaldoPendiente"]), out saldo);
                total += saldo;

                int diasMora;
                int.TryParse(Convert.ToString(row["DiasMora"]), out diasMora);
                if (diasMora > 0)
                    vencidos++;
            }

            lblCliente.Text = txtCliente.Text.Trim();
            lblTotalPendiente.Text = total.ToString("N2");
            lblVencidos.Text = vencidos.ToString();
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

        private static int LeerEntero(string valor)
        {
            int resultado;
            int.TryParse(valor, out resultado);
            return resultado;
        }
    }
}
