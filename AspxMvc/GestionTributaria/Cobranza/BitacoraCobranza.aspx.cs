using AspxMvc.Clases;
using System;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class BitacoraCobranza : System.Web.UI.Page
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
                CargarBitacora();
            }
        }

        protected void btnConsultar_Click(object sender, EventArgs e)
        {
            CargarBitacora();
        }

        private void CargarBitacora()
        {
            gvBitacora.DataSource = _dataAccess.ObtenerBitacora(ddlEntidad.SelectedValue, LeerEntero(txtIdEntidad.Text));
            gvBitacora.DataBind();
        }

        private static int LeerEntero(string valor)
        {
            int resultado;
            int.TryParse(valor, out resultado);
            return resultado;
        }
    }
}
