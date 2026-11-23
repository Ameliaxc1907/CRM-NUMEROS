using System;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class DatosAccesoEfact : UserControl
    {
        protected Label titulo, usuario, mensaje, clave;
        protected HyperLink enlace;

        public void Cargar(int clienteId, string proveedor = "Efact")
        {
            if (!Clases.EfactApiFabrica.IntegracionHabilitada && string.Equals(proveedor, "Efact", StringComparison.OrdinalIgnoreCase))
            {
                Visible = false;
                return;
            }
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var credencial = db.CLIENTEPASSWORD.Where(c => c.idCliente == clienteId).OrderByDescending(c => c.sec)
                    .ToList().FirstOrDefault(c => FacturacionElectronicaFlujoService.InstitucionCorresponde(c.Institucion, proveedor));
                titulo.Text = HttpUtility.HtmlEncode("ACCESO A " + proveedor.ToUpperInvariant());
                usuario.Text = HttpUtility.HtmlEncode(credencial == null ? "No registrado" : credencial.NombreUsuario);
                string password = credencial == null ? "" : credencial.Password;
                clave.Attributes["data-pass"] = password ?? "";
                clave.Attributes["data-masked"] = "1";
                clave.Text = string.IsNullOrEmpty(password) ? "No registrada" : "••••••••";
                mensaje.Text = credencial == null ? "No hay credenciales registradas para este servicio." : "";
                mensaje.Visible = credencial == null;
                enlace.NavigateUrl = Clases.AccesosFacturacion.DatosAcceso(proveedor,
                    credencial == null ? "" : FacturacionElectronicaFlujoService.ExtraerUrlAcceso(credencial.DatosAdicionales));
                enlace.Text = HttpUtility.HtmlEncode(enlace.NavigateUrl);
            }
        }
    }
}
