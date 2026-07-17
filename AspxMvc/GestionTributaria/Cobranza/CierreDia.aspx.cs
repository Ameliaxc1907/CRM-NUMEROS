using AspxMvc.Clases;
using System;
using System.Data;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class CierreDia : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!UsuarioPuedeCerrarDia())
            {
                Response.Redirect("~/Principal.aspx");
                return;
            }

            if (!IsPostBack)
            {
                txtFecha.Text = DateTime.Today.ToString("yyyy-MM-dd");
                lblSchemaWarning.Visible = !_dataAccess.EsquemaCobranzaDisponible();
                lblSchemaWarning.Text = _dataAccess.ObtenerMensajeEsquema();
                lblCierreWarning.Visible = !_dataAccess.EsquemaCierreDiaDisponible();
                lblCierreWarning.Text = _dataAccess.ObtenerMensajeEsquemaCierreDia();
                CargarResponsables();
                CargarCierre();
            }
        }

        protected void btnConsultar_Click(object sender, EventArgs e)
        {
            lblMessage.Visible = false;
            CargarCierre();
        }

        protected void btnGuardar_Click(object sender, EventArgs e)
        {
            try
            {
                DateTime fecha = ResolverFecha();
                int usuarioId = LeerEntero(Session["userId"]);
                int idCierre = _dataAccess.GuardarCierreDia(fecha, LeerEntero(ddlResponsable.SelectedValue), usuarioId, txtObservacion.Text.Trim());
                CargarCierre();
                MostrarMensaje("El cierre del dia se guardo correctamente. Registro #" + idCierre + ".", false);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, true);
            }
        }

        public string FormatearValor(object valor, object tipoValor)
        {
            decimal numero;
            decimal.TryParse(Convert.ToString(valor), out numero);

            string tipo = Convert.ToString(tipoValor);
            return string.Equals(tipo, "MONEDA", StringComparison.OrdinalIgnoreCase)
                ? numero.ToString("N2")
                : numero.ToString("N0");
        }

        private void CargarResponsables()
        {
            ddlResponsable.DataSource = _dataAccess.ObtenerResponsablesCobranza();
            ddlResponsable.DataTextField = "usu_nombre";
            ddlResponsable.DataValueField = "usu_secuencial";
            ddlResponsable.DataBind();
            ddlResponsable.Items.Insert(0, new ListItem("Todos", "0"));
        }

        private void CargarCierre()
        {
            DateTime fecha = ResolverFecha();
            int responsableId = LeerEntero(ddlResponsable.SelectedValue);

            if (_dataAccess.EsquemaCobranzaDisponible())
            {
                _dataAccess.SincronizarDocumentos();
                _dataAccess.MarcarPromesasIncumplidas(LeerEntero(Session["userId"]));
            }

            rptResumen.DataSource = _dataAccess.ObtenerResumenCierreDia(fecha, responsableId);
            rptResumen.DataBind();

            gvPagos.DataSource = _dataAccess.ObtenerPagosCierreDia(fecha, responsableId);
            gvPagos.DataBind();

            gvGestiones.DataSource = _dataAccess.ObtenerGestionesCierreDia(fecha, responsableId);
            gvGestiones.DataBind();

            gvPendientes.DataSource = _dataAccess.ObtenerPendientesCierreDia(fecha.AddDays(1), responsableId);
            gvPendientes.DataBind();

            DateTime? fechaHistorial = string.IsNullOrWhiteSpace(txtFecha.Text) ? (DateTime?)null : fecha.Date;
            gvHistorial.DataSource = _dataAccess.ObtenerHistorialCierreDia(fechaHistorial, responsableId);
            gvHistorial.DataBind();
        }

        private DateTime ResolverFecha()
        {
            DateTime fecha;
            if (!DateTime.TryParse(txtFecha.Text, out fecha))
                fecha = DateTime.Today;

            txtFecha.Text = fecha.ToString("yyyy-MM-dd");
            return fecha.Date;
        }

        private void MostrarMensaje(string texto, bool esError)
        {
            lblMessage.Text = texto;
            lblMessage.CssClass = esError ? "cob-note" : "cob-note cob-success";
            lblMessage.Visible = true;
        }

        private static int LeerEntero(object valor)
        {
            int resultado;
            int.TryParse(Convert.ToString(valor), out resultado);
            return resultado;
        }

        private bool UsuarioPuedeCerrarDia()
        {
            return CobranzaAuthorization.PuedeGestionar(Session);
        }
    }
}
