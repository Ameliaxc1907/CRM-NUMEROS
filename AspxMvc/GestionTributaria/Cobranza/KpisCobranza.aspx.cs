using AspxMvc.Clases;
using System;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class KpisCobranza : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!CobranzaAuthorization.PuedeVer(Session, "~/GestionTributaria/Cobranza/KpisCobranza.aspx"))
            {
                Response.Redirect("~/Principal.aspx");
                return;
            }

            if (!IsPostBack)
            {
                lblSchemaWarning.Visible = !_dataAccess.EsquemaCobranzaDisponible();
                lblSchemaWarning.Text = _dataAccess.ObtenerMensajeEsquema();
                CargarKpis();
            }
        }

        private void CargarKpis()
        {
            rptResumen.DataSource = _dataAccess.ObtenerKpisResumen();
            rptResumen.DataBind();

            gvAntiguedad.DataSource = _dataAccess.ObtenerKpisAntiguedad();
            gvAntiguedad.DataBind();

            gvTopClientes.DataSource = _dataAccess.ObtenerTopClientesCriticos();
            gvTopClientes.DataBind();

            gvGestiones.DataSource = _dataAccess.ObtenerGestionesPorCobrador();
            gvGestiones.DataBind();
        }
    }
}
