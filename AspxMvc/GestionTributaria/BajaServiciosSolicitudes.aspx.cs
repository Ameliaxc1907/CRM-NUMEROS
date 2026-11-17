using System;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.UI;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class BajaServiciosSolicitudes : System.Web.UI.Page
    {
        private readonly Clases.valida v = new Clases.valida();

        protected int ObtenerUsuarioActualId()
        {
            return v.validaNumInt(Convert.ToString(Session["userId"] ?? string.Empty));
        }

        protected bool PuedeGestionarSolicitudes()
        {
            int userId = ObtenerUsuarioActualId();
            return BajaServicioAutorizacionService.EsCoordinadorAutorizado(userId)
                || BajaServicioAutorizacionService.EsAdministradorExcepcional(userId);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null || ObtenerUsuarioActualId() <= 0)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            bool puedeGestionar = PuedeGestionarSolicitudes();
            btnTabAsignadas.Visible = puedeGestionar;
            if (puedeGestionar)
                ActualizarBadgePendientes();

            if (!IsPostBack)
                MostrarVista(puedeGestionar ? "ASIGNADAS" : "MIS");
        }

        private void ActualizarBadgePendientes()
        {
            DataTable dt = BajaServicioAutorizacionService.ListarSolicitudesParaCoordinador(ObtenerUsuarioActualId(), "PENDIENTES");
            int total = dt != null ? dt.Rows.Count : 0;
            btnTabAsignadas.Text = "<i class=\"fas fa-user-shield\" aria-hidden=\"true\"></i> Solicitudes Asignadas <span class=\"baja-tab-badge\">"
                + total.ToString(CultureInfo.InvariantCulture) + "</span>";
        }

        private void MostrarVista(string vista)
        {
            bool esAsignadas = vista == "ASIGNADAS" && PuedeGestionarSolicitudes();
            pnlAsignadas.Visible = esAsignadas;
            pnlMisSolicitudes.Visible = !esAsignadas;

            btnTabAsignadas.CssClass = "baja-tab-btn" + (esAsignadas ? " is-active" : string.Empty);
            btnTabMisSolicitudes.CssClass = "baja-tab-btn" + (!esAsignadas ? " is-active" : string.Empty);

            if (esAsignadas)
                RadGridAsignadas.Rebind();
            else
                RadGridMisSolicitudes.Rebind();
        }

        protected void btnTabAsignadas_Click(object sender, EventArgs e)
        {
            if (!PuedeGestionarSolicitudes())
            {
                MostrarAlerta("Acceso denegado: no tiene coordinación de área asignada.");
                MostrarVista("MIS");
                return;
            }
            MostrarVista("ASIGNADAS");
        }

        protected void btnTabMisSolicitudes_Click(object sender, EventArgs e)
        {
            MostrarVista("MIS");
        }

        protected void ddlFiltroEstado_SelectedIndexChanged(object sender, EventArgs e)
        {
            RadGridAsignadas.Rebind();
        }

        protected void btnActualizarAsignadas_Click(object sender, EventArgs e)
        {
            ActualizarBadgePendientes();
            RadGridAsignadas.Rebind();
        }

        protected void RadGridAsignadas_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            if (!PuedeGestionarSolicitudes())
            {
                RadGridAsignadas.DataSource = new DataTable();
                return;
            }
            RadGridAsignadas.DataSource = BajaServicioAutorizacionService.ListarSolicitudesParaCoordinador(
                ObtenerUsuarioActualId(),
                ddlFiltroEstado.SelectedValue);
        }

        protected void RadGridMisSolicitudes_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            RadGridMisSolicitudes.DataSource = BajaServicioAutorizacionService.ListarSolicitudesDeUsuario(ObtenerUsuarioActualId());
        }

        protected string ObtenerClaseEstadoSolicitud(object estadoObj)
        {
            string estado = Convert.ToString(estadoObj ?? string.Empty).Trim().ToUpperInvariant();
            switch (estado)
            {
                case "PENDIENTE_APROBACION": return "baja-status-pill baja-status-pend";
                case "PENDIENTE_RESPONSABLE": return "baja-status-pill baja-status-resp";
                case "APROBADA": return "baja-status-pill baja-status-aprob";
                case "EJECUTADA": return "baja-status-pill baja-status-ejec";
                case "RECHAZADA": return "baja-status-pill baja-status-rech";
                default: return "baja-status-pill";
            }
        }

        protected bool PuedeAprobarORechazarFila(object estadoObj)
        {
            string estado = Convert.ToString(estadoObj ?? string.Empty).Trim().ToUpperInvariant();
            if (estado == BajaServicioAutorizacionService.EstadoPendienteAprobacion)
                return true;

            if (estado == BajaServicioAutorizacionService.EstadoPendienteResponsable)
                return BajaServicioAutorizacionService.EsAdministradorExcepcional(ObtenerUsuarioActualId());

            return false;
        }

        protected void RadGridAsignadas_ItemCommand(object sender, GridCommandEventArgs e)
        {
            int solId = v.validaNumInt(Convert.ToString(e.CommandArgument));
            if (solId <= 0)
                return;

            int userId = ObtenerUsuarioActualId();
            if (!PuedeGestionarSolicitudes())
            {
                MostrarAlerta("Acceso denegado.");
                return;
            }

            if (e.CommandName == "AbrirAprobar")
            {
                hfResolucionSolicitudId.Value = solId.ToString(CultureInfo.InvariantCulture);
                hfResolucionAccion.Value = "APROBAR";
                bool esAdmin54 = BajaServicioAutorizacionService.EsAdministradorExcepcional(userId);
                lblTituloResolucion.Text = esAdmin54 ? "Aprobación (Administrador)" : "Confirmar aprobación";
                lblMensajeResolucion.Text = "¿Confirma aprobar la solicitud #" + solId + " y ejecutar la desactivación del servicio?";
                lblEtiquetaMotivo.Text = esAdmin54 ? "Motivo de resolución (obligatorio para excepción)" : "Comentario de resolución (opcional)";
                txtMotivoResolucion.Text = string.Empty;
                pnlModalResolucion.Visible = true;
                return;
            }

            if (e.CommandName == "AbrirRechazar")
            {
                hfResolucionSolicitudId.Value = solId.ToString(CultureInfo.InvariantCulture);
                hfResolucionAccion.Value = "RECHAZAR";
                lblTituloResolucion.Text = "Confirmar rechazo";
                lblMensajeResolucion.Text = "¿Confirma rechazar la solicitud #" + solId + "? El servicio permanecerá activo.";
                lblEtiquetaMotivo.Text = "Motivo del rechazo *";
                txtMotivoResolucion.Text = string.Empty;
                pnlModalResolucion.Visible = true;
                return;
            }

            if (e.CommandName == "ReintentarEjecucion")
            {
                var res = BajaServicioAutorizacionService.EjecutarBajaAprobada(solId, userId);
                ActualizarBadgePendientes();
                RadGridAsignadas.Rebind();
                MostrarAlerta(res.Mensaje);
            }
        }

        protected void btnCancelarResolucion_Click(object sender, EventArgs e)
        {
            pnlModalResolucion.Visible = false;
            hfResolucionSolicitudId.Value = string.Empty;
            hfResolucionAccion.Value = string.Empty;
            txtMotivoResolucion.Text = string.Empty;
        }

        protected void btnConfirmarResolucion_Click(object sender, EventArgs e)
        {
            int solId = v.validaNumInt(hfResolucionSolicitudId.Value);
            string accion = (hfResolucionAccion.Value ?? string.Empty).Trim().ToUpperInvariant();
            string motivo = (txtMotivoResolucion.Text ?? string.Empty).Trim();
            int userId = ObtenerUsuarioActualId();
            bool esAdmin54 = BajaServicioAutorizacionService.EsAdministradorExcepcional(userId);
            bool esCoord = BajaServicioAutorizacionService.EsCoordinadorAutorizado(userId);
            bool esExcepcional = esAdmin54 && !esCoord;

            BajaServicioAutorizacionService.ResultadoOperacionBaja res;
            if (accion == "APROBAR")
            {
                if (esExcepcional && string.IsNullOrWhiteSpace(motivo))
                {
                    MostrarAlerta("La aprobación excepcional requiere un motivo obligatorio.");
                    return;
                }
                res = BajaServicioAutorizacionService.AprobarYEjecutarSolicitud(solId, userId, motivo, esExcepcional);
            }
            else if (accion == "RECHAZAR")
            {
                if (string.IsNullOrWhiteSpace(motivo))
                {
                    MostrarAlerta("El motivo del rechazo es obligatorio.");
                    return;
                }
                res = BajaServicioAutorizacionService.RechazarSolicitud(solId, userId, motivo, esExcepcional);
            }
            else
            {
                return;
            }

            pnlModalResolucion.Visible = false;
            hfResolucionSolicitudId.Value = string.Empty;
            hfResolucionAccion.Value = string.Empty;
            txtMotivoResolucion.Text = string.Empty;

            ActualizarBadgePendientes();
            RadGridAsignadas.Rebind();
            MostrarAlerta(res.Mensaje);
        }

        private void MostrarAlerta(string mensaje)
        {
            ScriptManager.RegisterClientScriptBlock(
                this,
                GetType(),
                "bajaSolMsg_" + Guid.NewGuid().ToString("N"),
                "alert('" + HttpUtility.JavaScriptStringEncode(mensaje ?? string.Empty) + "');",
                true);
        }
    }
}
