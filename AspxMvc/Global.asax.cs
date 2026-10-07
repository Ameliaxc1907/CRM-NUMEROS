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

        void Application_PreRequestHandlerExecute(object sender, EventArgs e)
        {
            AppLoaderResponseFilter.Attach(Context);
        }

        void Application_PostAcquireRequestState(object sender, EventArgs e)
        {
            if (Context.Session == null || Context.Session["userName"] == null
                || CambioPasswordService.EsRutaPermitida(Request.AppRelativeCurrentExecutionFilePath)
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
            if (!(exception is HttpAntiForgeryException))
                return;

            Server.ClearError();
            FormsAuthentication.SignOut();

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
