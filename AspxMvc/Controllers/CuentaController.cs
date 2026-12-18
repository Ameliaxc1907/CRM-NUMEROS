using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;

namespace AspxMvc.Controllers
{
    public class CuentaController : Controller
    {
        [HttpGet]
        public ActionResult Salir()
        {
            FormsAuthentication.SignOut();
            AspxMvc.Clases.SesionPersistenteHelper.LimpiarCookie(System.Web.HttpContext.Current);
            HttpContext.Session.Clear();
            HttpContext.Session.Abandon();
            return Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
        }

        [HttpPost]
        [ValidateAntiForgeryToken] // Protege contra la falsificación de solicitudes
        public ActionResult CerrarSesion()
        {
            // 1. Cerrar la Autenticación (FormsAuthentication)
            FormsAuthentication.SignOut();
            AspxMvc.Clases.SesionPersistenteHelper.LimpiarCookie(System.Web.HttpContext.Current);

            // 2. Limpiar y abandonar la Sesión (aunque SignOut ya maneja la cookie)
            // Esto asegura que cualquier variable Session[] también se borre.
            HttpContext.Session.Clear();
            HttpContext.Session.Abandon();

            // 3. Redireccionar a la página de ingreso (.aspx)
            // Asume que tu página de ingreso está en la raíz de la aplicación o una ruta específica.
            // Reemplaza "~/PaginaDeIngreso.aspx" con la ruta real de tu página de inicio de sesión ASPX.
            return Redirect("~/PaginasUsuarios/IngresoSistema.aspx");

            // Opcional: Si quieres usar la URL que FormsAuthentication tiene configurada:
            // return Redirect(FormsAuthentication.LoginUrl); 
        }
    }
}
