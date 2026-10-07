using AspxMvc.Clases;
using System;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.PaginasUsuarios
{
    public class CambiarPassword : Page
    {
        protected TextBox PasswordActual, PasswordNueva, PasswordConfirmacion;
        protected Label MensajeError;

        private int UsuarioId { get { return Convert.ToInt32(Session["userId"]); } }

        protected override void OnInit(EventArgs e)
        {
            if (Session["userName"] == null || Session["userId"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            ViewStateUserKey = Session.SessionID;
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!CambioPasswordService.Activo || !CambioPasswordService.Pendiente(UsuarioId))
                Volver();
            if (!IsPostBack)
            {
                ViewState["PasswordFormulario"] = true;
                PasswordActual.Focus();
            }
        }

        protected void Guardar_Click(object sender, EventArgs e)
        {
            if (!Equals(ViewState["PasswordFormulario"], true))
                throw new HttpException(403, "La solicitud de cambio de contraseña no es válida.");

            try
            {
                string error;
                if (CambioPasswordService.Cambiar(UsuarioId, PasswordActual.Text,
                    PasswordNueva.Text, PasswordConfirmacion.Text, out error))
                {
                    PasswordActual.Text = PasswordNueva.Text = PasswordConfirmacion.Text = string.Empty;
                    Volver();
                    return;
                }
                MensajeError.Text = Server.HtmlEncode(error);
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("CambioPassword: error SQL {0}", ex.Number);
                MensajeError.Text = "No se pudo guardar el cambio. Tu contraseña sigue pendiente; inténtalo nuevamente.";
            }
            MensajeError.Visible = true;
        }

        private void Volver()
        {
            string destino = Convert.ToString(Session[CambioPasswordService.RetornoSesion]);
            Session.Remove(CambioPasswordService.RetornoSesion);
            if (!CambioPasswordService.EsRetornoLocal(destino))
            {
                string perfil = Convert.ToString(Session["tipouser"]);
                destino = ResolveUrl(perfil == "1" || perfil == "17" ? "~/Home/Index" : "~/Comercial/Index");
            }
            Response.Redirect(destino);
        }
    }
}
