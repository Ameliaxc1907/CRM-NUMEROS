using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using System.Web.Security;
using System.Web.SessionState;
using AspxMvc.Clases;

namespace AspxMvc
{
    public class Global : HttpApplication
    {
        void Application_Start(object sender, EventArgs e)
        {
            // Código que se ejecuta al iniciar la aplicación
            AreaRegistration.RegisterAllAreas();
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
            BundleTable.EnableOptimizations = true;
        }

        void Session_Start(object sender, EventArgs e)
        {
            if (Session != null)
                Session.Timeout = 480;
        }

        void Application_PreRequestHandlerExecute(object sender, EventArgs e)
        {
            AppLoaderResponseFilter.Attach(Context);
        }

        void Application_PostAcquireRequestState(object sender, EventArgs e)
        {
            if (Context.Session == null)
                return;

            string rutaActual = Request.AppRelativeCurrentExecutionFilePath;
            if (!SesionPersistenteHelper.EsRutaExcluida(rutaActual))
            {
                if (Context.Session["userName"] == null)
                    SesionPersistenteHelper.IntentarRestaurarSesion(Context);

                if (Context.Session["userName"] != null)
                    SesionPersistenteHelper.SincronizarCookieSiNecesario(Context);
            }

            if (Context.Session["userName"] == null
                || CambioPasswordService.EsRutaPermitida(rutaActual)
                || !CambioPasswordService.Activo)
                return;

            int usuarioId;
            if (!int.TryParse(Convert.ToString(Context.Session["userId"]), out usuarioId)
                || !CambioPasswordService.Pendiente(usuarioId))
                return;

            if (Request.HttpMethod == "GET" && Context.Session[CambioPasswordService.RetornoSesion] == null
                && CambioPasswordService.EsRetornoLocal(Request.RawUrl))
                Context.Session[CambioPasswordService.RetornoSesion] = Request.RawUrl;

            Response.Redirect(CambioPasswordService.Ruta);
        }

        void Application_Error(object sender, EventArgs e)
        {
            var exception = Server.GetLastError();
            if (exception == null)
                return;

            var httpEx = exception as HttpException ?? exception.InnerException as HttpException;
            if (httpEx != null && (
                httpEx.WebEventCode == System.Web.Management.WebEventCodes.RuntimeErrorPostTooLarge ||
                (httpEx.Message ?? string.Empty).IndexOf("Maximum request length exceeded", StringComparison.OrdinalIgnoreCase) >= 0 ||
                (httpEx.Message ?? string.Empty).IndexOf("longitud máxima de solicitud", StringComparison.OrdinalIgnoreCase) >= 0 ||
                (httpEx.Message ?? string.Empty).IndexOf("longitud maxima de solicitud", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                Server.ClearError();
                string rawUrl = Request != null && Request.RawUrl != null ? Request.RawUrl : "~/GestionTributaria/GTVENTAS.aspx";
                if (rawUrl.IndexOf("errTamano=1", StringComparison.OrdinalIgnoreCase) < 0)
                    rawUrl += (rawUrl.IndexOf('?') >= 0 ? "&" : "?") + "errTamano=1";
                Response.Redirect(rawUrl, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!(exception is HttpAntiForgeryException))
                return;

            Server.ClearError();
            FormsAuthentication.SignOut();
            SesionPersistenteHelper.LimpiarCookie(Context);

            if (Context.Session != null)
            {
                Context.Session.Clear();
                Context.Session.Abandon();
            }

            Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx?motivo=sesion-vencida", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
