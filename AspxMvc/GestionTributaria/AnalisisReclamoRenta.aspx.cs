using System;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class AnalisisReclamoRenta : Page
    {
        protected Label lblError;
        protected Panel pnlContinuar;

        private int UsuarioId
        {
            get { return int.TryParse(Convert.ToString(Session["userId"]), out int id) ? id : 0; }
        }

        protected override void OnInit(EventArgs e)
        {
            if (Session != null) ViewStateUserKey = Session.SessionID;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (UsuarioId <= 0)
            {
                pnlContinuar.Visible = false;
                Redirigir("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (IsPostBack) return;
            if (!int.TryParse(Request.QueryString["venta"], out int ventaId) || ventaId <= 0)
            {
                MostrarError("No se ha seleccionado una orden válida.");
                return;
            }

            if (Gestionar(ventaId, false))
                ViewState["VentaId"] = ventaId;
        }

        protected void Continuar_Click(object sender, EventArgs e)
        {
            if (UsuarioId <= 0) return;
            if (!(ViewState["VentaId"] is int ventaId))
            {
                MostrarError("Vuelve a abrir la orden desde Flujo para continuar.");
                return;
            }

            if (Gestionar(ventaId, true))
                Redirigir("~/GestionTributaria/ordenesdevoluciones.aspx?tab=aceptadas&venta=" + ventaId);
        }

        private bool Gestionar(int ventaId, bool finalizar)
        {
            try
            {
                OrdenesDevolucionesGestionService.GestionarAnalisisRenta(ventaId, UsuarioId, finalizar);
                return true;
            }
            catch (InvalidOperationException ex)
            {
                MostrarError(ex.Message);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("No se pudo gestionar el análisis de Reclamo de Renta. Venta {0}: {1}", ventaId, ex);
                MostrarError("No se pudo gestionar la orden. Vuelve a consultarla desde Flujo.");
            }
            return false;
        }

        private void MostrarError(string mensaje)
        {
            pnlContinuar.Visible = false;
            lblError.Visible = true;
            lblError.Text = Server.HtmlEncode(mensaje);
        }

        private void Redirigir(string url)
        {
            Response.Redirect(url, false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
