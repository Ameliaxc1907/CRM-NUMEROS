using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class ServiciosSaldoFavor : Page
    {
        private bool MostrarSoloPendientes
        {
            get
            {
                object val = ViewState["MostrarSoloPendientes"];
                return val == null ? true : (bool)val;
            }
            set
            {
                ViewState["MostrarSoloPendientes"] = value;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!IsPostBack)
            {
                CargarDatos();
            }
        }



        protected void btnFiltroPendientes_Click(object sender, EventArgs e)
        {
            MostrarSoloPendientes = true;
            btnFiltroPendientes.CssClass = "sf-pill active";
            btnFiltroTodos.CssClass = "sf-pill";
            CargarDatos();
        }

        protected void btnFiltroTodos_Click(object sender, EventArgs e)
        {
            MostrarSoloPendientes = false;
            btnFiltroPendientes.CssClass = "sf-pill";
            btnFiltroTodos.CssClass = "sf-pill active";
            CargarDatos();
        }

        private void CargarDatos()
        {
            try
            {
                int idUsuario = Convert.ToInt32(Session["userId"] ?? 0);
                int tipoUsuario = Convert.ToInt32(Session["tipouser"] ?? 0);
                bool esGlobal = tipoUsuario == 1 || tipoUsuario == 4 || tipoUsuario == 14 || tipoUsuario == 15 || tipoUsuario == 16;

                var todosLosCasos = SaldoFavorRentaService.ObtenerCasos(idUsuario, esGlobal, soloPendientes: false);
                var casosPendientes = todosLosCasos.Where(c => c.SaldoFavor > 0 && (c.Estado == SaldoFavorRentaService.EstadoPendiente || c.Estado == SaldoFavorRentaService.EstadoAceptado)).ToList();

                litCountPendientes.Text = casosPendientes.Count.ToString("N0");
                litCountTodos.Text = todosLosCasos.Count.ToString("N0");

                List<CasoSaldoFavorDto> casosMostrar = MostrarSoloPendientes
                    ? casosPendientes
                    : todosLosCasos;

                lblInfoFiltro.Text = MostrarSoloPendientes
                    ? string.Format("Mostrando {0} caso(s) pendiente(s) de decisión comercial", casosMostrar.Count)
                    : string.Format("Mostrando historial completo ({0} casos registrados)", casosMostrar.Count);

                rptCasos.DataSource = casosMostrar;
                rptCasos.DataBind();

                pnlSinCasos.Visible = casosMostrar.Count == 0;
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al cargar los casos: " + ex.Message, esError: true);
            }
        }

        protected void rptCasos_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int tareaId = 0;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), NumberStyles.Integer, CultureInfo.InvariantCulture, out tareaId) || tareaId <= 0)
            {
                MostrarMensaje("Identificador de caso no válido.", esError: true);
                return;
            }

            int usuarioId = Convert.ToInt32(Session["userId"] ?? 1);
            string mensajeResultado;

            if (e.CommandName == "Aceptar")
            {
                if (SaldoFavorRentaService.RegistrarAceptacionCliente(tareaId, usuarioId, string.Empty, out mensajeResultado))
                {
                    MostrarMensaje(mensajeResultado, esError: false);
                    CargarDatos();
                }
                else
                {
                    MostrarMensaje(mensajeResultado, esError: true);
                }
            }
            else if (e.CommandName == "Rechazar")
            {
                if (SaldoFavorRentaService.RegistrarRechazoCliente(tareaId, usuarioId, string.Empty, out mensajeResultado))
                {
                    MostrarMensaje(mensajeResultado, esError: false);
                    CargarDatos();
                }
                else
                {
                    MostrarMensaje(mensajeResultado, esError: true);
                }
            }
        }

        private void MostrarMensaje(string texto, bool esError)
        {
            pnlMensaje.Visible = true;
            pnlMensaje.CssClass = esError ? "sf-alert-msg sf-alert-msg--error" : "sf-alert-msg sf-alert-msg--success";
            lblMensaje.Text = Server.HtmlEncode(texto);
        }

        protected string GetBadgeCssClass(string estado)
        {
            if (string.IsNullOrEmpty(estado)) return "sf-badge sf-badge--pending";
            switch (estado.ToUpperInvariant())
            {
                case "PENDIENTE": return "sf-badge sf-badge--pending";
                case "ACEPTADO": return "sf-badge sf-badge--accepted";
                case "RECHAZADO": return "sf-badge sf-badge--rejected";
                case "VENTA_GENERADA": return "sf-badge sf-badge--done";
                default: return "sf-badge";
            }
        }

        protected string GetEstadoNombre(string estado)
        {
            if (string.IsNullOrEmpty(estado)) return "Pendiente";
            switch (estado.ToUpperInvariant())
            {
                case "PENDIENTE": return "Pendiente de contacto";
                case "ACEPTADO": return "Cliente aceptó";
                case "RECHAZADO": return "Cliente no aceptó";
                case "VENTA_GENERADA": return "Venta generada";
                default: return estado;
            }
        }
        protected string GetCelularHtml(object celularObj)
        {
            string cel = Convert.ToString(celularObj ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(cel))
            {
                return "<span style='font-size:0.77rem; color:#0369a1; font-weight:600;'>Celular: " + Server.HtmlEncode(cel) + "</span>";
            }
            return "<span style='font-size:0.75rem; color:#94a3b8; font-style:italic;'>Sin celular registrado</span>";
        }
    }
}