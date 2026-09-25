using AspxMvc.Clases;
using System;
using System.Data;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class ResumenPagos : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }
            if (!CobranzaAuthorization.PuedeVer(Session, "~/GestionTributaria/Cobranza/ResumenPagos.aspx"))
            {
                Response.Redirect("~/Principal.aspx");
                return;
            }
            if (!IsPostBack)
                CargarPagos();
        }

        protected void btnBuscar_Click(object sender, EventArgs e)
        {
            CargarPagos();
        }

        protected void gvResumenPagos_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "AnularYReabrir")
                return;
            try
            {
                int usuarioId;
                if (!int.TryParse(Convert.ToString(Session["userId"]), out usuarioId) || usuarioId <= 0)
                    usuarioId = (int?)Session["usu_secuencial"] ?? 1;
                _dataAccess.AnularPagoAprobadoYReabrir(Convert.ToInt32(e.CommandArgument), usuarioId, txtMotivo.Text.Trim());
                txtMotivo.Text = string.Empty;
                MostrarMensaje("El pago fue anulado y regresó a Stand By para una nueva asignación.", false);
                CargarPagos();
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, true);
            }
        }

        private void CargarPagos()
        {
            try
            {
                DataTable datos = _dataAccess.ObtenerResumenPagosAprobados();
                string filtro = txtBuscarCliente.Text.Trim();
                if (!string.IsNullOrWhiteSpace(filtro))
                {
                    DataView vista = datos.DefaultView;
                    vista.RowFilter = "Cliente LIKE '%" + filtro.Replace("'", "''") + "%'";
                    datos = vista.ToTable();
                }
                gvResumenPagos.DataSource = datos;
                gvResumenPagos.DataBind();
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, true);
            }
        }

        private void MostrarMensaje(string mensaje, bool error)
        {
            lblMensaje.Text = mensaje;
            lblMensaje.CssClass = error ? "pagos-message pagos-error" : "pagos-message";
            lblMensaje.Visible = true;
        }
    }
}
