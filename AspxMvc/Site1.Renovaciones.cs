using System;
using System.Web;
using System.Web.UI.WebControls;
using AspxMvc.GestionTributaria;

namespace AspxMvc
{
    public partial class Site1
    {
        protected Literal litRenovaciones;

        private void MostrarRenovacionesPendientes()
        {
            litRenovaciones.Text = string.Empty;
            if (!RenovacionesService.ModuloPermitido(Context) || Request.QueryString["renovacion"] != null
                || Request.QueryString["renovacionesLote"] != null || Request.QueryString["popup"] != null) return;
            try
            {
                int usuario = Convert.ToInt32(Session["userId"]);
                string cacheKey = "RenovPendientesHtml_" + usuario + "_" + DateTime.Today.ToString("yyyyMMdd");
                string tsKey = cacheKey + "_ts";
                if (!Page.IsPostBack && Session[cacheKey] is string cachedHtml && Session[tsKey] is DateTime ts && (DateTime.UtcNow - ts).TotalSeconds < 120)
                {
                    litRenovaciones.Text = cachedHtml;
                    return;
                }
                if (!RenovacionesService.Disponible()) return;
                RenovacionesService.Sincronizar(usuario, DateTime.Today);
                int cantidad = RenovacionesService.ContarPendientesMes(usuario, DateTime.Today);
                string html = string.Empty;
                if (cantidad > 0)
                {
                    string ruta = ResolveUrl("~/GestionTributaria/Renovaciones.aspx?vista=GESTIONAR&mes=" + DateTime.Today.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture));
                    html = HtmlAlertaRenovaciones(cantidad, ruta, usuario + "|" + DateTime.Today.ToString("yyyyMM") + "|" + cantidad);
                }
                Session[cacheKey] = html;
                Session[tsKey] = DateTime.UtcNow;
                litRenovaciones.Text = html;
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Alerta de renovaciones: {0}", ex); }
        }

        private static string HtmlAlertaRenovaciones(int cantidad, string ruta, string clave)
        {
            if (cantidad <= 0) return string.Empty;
            string url = HttpUtility.HtmlAttributeEncode(ruta);
            string mensaje = "Existen " + cantidad + " renovaciones que requieren confirmación o gestión durante este mes.";
            return "<div class='crm-return-alert' role='status'><div class='crm-return-alert__content'>"
                + "<span><strong>RENOVACIONES PENDIENTES</strong><br/>" + mensaje
                + "</span></div><a class='crm-return-alert__action' href='" + url + "' onclick='crmRenovacionesAvisoCerrar()'>GESTIONAR AHORA</a></div>"
                + "<div id='crmRenovacionesModal' class='crm-return-modal-overlay' role='dialog' aria-modal='true' aria-labelledby='crmRenovacionesModalTitle' data-alert-key='"
                + HttpUtility.HtmlAttributeEncode(clave) + "' style='display:none'><div class='crm-return-modal-card'>"
                + "<div class='crm-return-modal-header'><span class='crm-return-heading-icon' aria-hidden='true'><svg viewBox='0 0 24 24' width='24' height='24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><path d='M10 3L2 18a2 2 0 0 0 2 3h16a2 2 0 0 0 2-3L14 3a2 2 0 0 0-4 0z'/><path d='M12 9v4m0 4h.01'/></svg></span>"
                + "<div><span class='crm-return-modal-badge'>SERVICIO AL CLIENTE · ATENCIÓN MENSUAL</span><h2 id='crmRenovacionesModalTitle'>RENOVACIONES PENDIENTES</h2></div>"
                + "<button type='button' class='crm-return-close' aria-label='Cerrar y recordar luego' onclick='crmRenovacionesAvisoCerrar()'>&times;</button></div>"
                + "<div class='crm-return-modal-body'><p class='crm-return-modal-guidance'>" + mensaje + "</p></div>"
                + "<div class='crm-return-modal-footer'><button type='button' class='crm-return-btn-dismiss' onclick='crmRenovacionesAvisoCerrar()'>Recordar luego</button>"
                + "<a class='crm-return-btn-manage' href='" + url + "' onclick='crmRenovacionesAvisoCerrar()'>Gestionar ahora</a></div></div></div>";
        }
    }
}
