using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Web.UI;
using System.Web.UI.WebControls;
using Newtonsoft.Json.Linq;

namespace AspxMvc
{
    public partial class Formulario_web1
    {
        private string RegistroEfactKey
        {
            get
            {
                if (ViewState["RegistroEfactFormulario"] == null) ViewState["RegistroEfactFormulario"] = Guid.NewGuid().ToString("N");
                return "Cliente.Efact." + ViewState["RegistroEfactFormulario"];
            }
        }

        private string UsuarioCredencialActual()
        {
            return RegistroEfactSeleccionado() ? (cbxTCliente.SelectedValue == "2" ? txtNumIdSoc.Text : txtNIdentNat.Text).Trim() : txtUsuario.Text.Trim();
        }

        private bool RegistroEfactSeleccionado()
        {
            return EsRegistroEfact(ddlInstitucion.SelectedValue, ddlSistemaFacturacion.SelectedValue);
        }

        private string PrimerDatoEfact(string actual, string clave, string area, string tipo = null)
        {
            if (!string.IsNullOrWhiteSpace(actual)) return actual.Trim();
            DataRow fila = TablaPendiente(clave).Rows.Cast<DataRow>().FirstOrDefault(r => Convert.ToString(r["area"]) == area
                && (tipo == null || Convert.ToString(r["tipo"]) == tipo) && !string.IsNullOrWhiteSpace(Convert.ToString(r["descripcion"])));
            return fila == null ? "" : Convert.ToString(fila["descripcion"]).Trim();
        }

        private JObject CapturarSolicitudEfact()
        {
            string institucionEfact = "FACTURADOR" + SeparadorSistemaFacturacion + "Efact";
            DataRow credencial = TablaPendiente(PendClavesKey).Rows.Cast<DataRow>().LastOrDefault(r =>
                string.Equals(Convert.ToString(r["institucion"]), institucionEfact, StringComparison.OrdinalIgnoreCase));
            if (!RegistroEfactSeleccionado() && credencial == null) return null;
            string password = RegistroEfactSeleccionado() ? txtContrasena.Text : Convert.ToString(credencial["password"]);
            int tipoCliente = v.validaNumInt(cbxTCliente.SelectedValue);
            bool empresa = tipoCliente == 2;
            ListControl documento = empresa ? (ListControl)ddlTipoIdSoc : cbxTIdentNat;
            string area = empresa ? "sociedad" : "natural";
            string correo = PrimerDatoEfact(empresa ? txtEmailSoc.Text : txtCorreoNat.Text, PendCorreosKey, area);
            string celular = PrimerDatoEfact(empresa ? txtMovilSoc.Text : txtMovilNat.Text, PendTelefonosKey, area, "movil");
            if (empresa)
            {
                DataRow contacto = TablaPendiente(PendContactosKey).Rows.Cast<DataRow>().FirstOrDefault();
                if (contacto != null)
                {
                    if (correo == "") correo = Convert.ToString(contacto["email"]);
                    if (celular == "") celular = Convert.ToString(contacto["movil"]);
                }
            }
            return Clases.EfactRegistroClienteService.CrearSolicitud(tipoCliente,
                (txtNombre1.Text.Trim() + " " + txtNombre2.Text.Trim()).Trim(),
                (txtApellidoP.Text.Trim() + " " + txtApellidoM.Text.Trim()).Trim(), txtRazonSocialSoc.Text,
                correo, empresa ? txtDireccionSoc.Text : txtDireccionNat.Text, celular,
                Clases.EfactRegistroClienteService.TipoDocumento(documento.SelectedValue, documento.SelectedItem == null ? "" : documento.SelectedItem.Text),
                empresa ? txtNumIdSoc.Text : txtNIdentNat.Text, password);
        }

        private void MostrarErrorRegistroEfact(string mensaje)
        {
            var contenido = Master.FindControl("MainContent");
            ((Panel)contenido.FindControl("pnlRegistroEfact")).Visible = true;
            ((Label)contenido.FindControl("lblRegistroEfact")).Text = Server.HtmlEncode("El cliente está guardado en el CRM. " + mensaje);
        }

        private async Task<bool> EnviarRegistroEfactAsync(int clienteId, JObject solicitud)
        {
            string clave = RegistroEfactKey;
            if (Convert.ToInt32(Session[clave + ".Completado"] ?? 0) == clienteId) return true;
            // El JSON queda únicamente en la sesión del servidor para un reintento explícito.
            Session[clave + ".Json"] = solicitud.ToString(Newtonsoft.Json.Formatting.None);
            Session[clave + ".Cliente"] = clienteId;
            try
            {
                await Clases.EfactRegistroClienteService.RegistrarAsync(solicitud);
                Session[clave + ".Completado"] = clienteId;
                Session.Remove(clave + ".Json");
                Session.Remove(clave + ".Cliente");
                ((Panel)Master.FindControl("MainContent").FindControl("pnlRegistroEfact")).Visible = false;
                return true;
            }
            catch (InvalidOperationException ex)
            {
                MostrarErrorRegistroEfact(ex.Message);
                return false;
            }
        }

        protected void ReintentarRegistroEfact(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(async () =>
            {
                string clave = RegistroEfactKey;
                string json = Session[clave + ".Json"] as string;
                int clienteId = Convert.ToInt32(Session[clave + ".Cliente"] ?? 0);
                if (string.IsNullOrEmpty(json) || clienteId <= 0 || clienteId != v.validaNumInt(lblIdCliente.Text))
                {
                    Mensaje("No hay un registro de Efact pendiente para este cliente.");
                    return;
                }
                if (await EnviarRegistroEfactAsync(clienteId, JObject.Parse(json))) CompletarGuardadoCliente(clienteId);
            }));
        }

        private void CompletarGuardadoCliente(int clienteId)
        {
            if (EsClienteDesdeOportunidad())
            {
                VincularOportunidadYContinuar(clienteId);
                return;
            }
            string redirectUrl = "../Mantenimientos/Clientes.aspx";
            string redirectServicios = "../Mantenimientos/ServiciosCliente.aspx?idCli=" + clienteId;
            ScriptManager.RegisterStartupScript(this, GetType(), "ShowSuccessModal",
                $"mostrarModalExito('{redirectUrl}', '{redirectServicios}');", true);
        }
    }
}
