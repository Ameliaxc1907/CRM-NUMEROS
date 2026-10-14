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
        private string referenciaEfact;
        private string ReferenciaEfact
        {
            get { return referenciaEfact ?? (referenciaEfact = Guid.NewGuid().ToString("N")); }
        }

        private void RegistrarPasoEfact(string etapa, JObject solicitud = null, string detalle = null)
        {
            Clases.EfactRegistroClienteService.RegistrarLog(ReferenciaEfact, etapa,
                v.validaNumInt(lblIdCliente.Text), solicitud, detalle);
        }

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
            string usuario = txtUsuario.Text.Trim();
            return RegistroEfactSeleccionado() && usuario == "" ? CorreoFormularioEfact(true) : usuario;
        }

        protected bool RegistroEfactSeleccionado()
        {
            return EsRegistroEfact(ddlInstitucion.SelectedValue, ddlSistemaFacturacion.SelectedValue);
        }

        private string PrimerDatoEfact(string actual, string clave, string area, string tipo = null, bool buscarGuardado = false)
        {
            if (!string.IsNullOrWhiteSpace(actual)) return actual.Trim();
            DataRow fila = TablaPendiente(clave).Rows.Cast<DataRow>().FirstOrDefault(r => Convert.ToString(r["area"]) == area
                && (tipo == null || Convert.ToString(r["tipo"]) == tipo) && !string.IsNullOrWhiteSpace(Convert.ToString(r["descripcion"])));
            if (fila != null) return Convert.ToString(fila["descripcion"]).Trim();
            int clienteId = lblIdCliente == null ? 0 : v.validaNumInt(lblIdCliente.Text);
            if (!buscarGuardado || clienteId <= 0) return "";
            if (clave == PendCorreosKey)
                return db.GTEMAILPARAM.Where(r => r.idCliente == clienteId && r.area == area && r.estado == true)
                    .OrderBy(r => r.sec).Select(r => r.descripcion).FirstOrDefault() ?? "";
            if (clave == PendTelefonosKey)
                return db.GTTELEFONOSPARAM.Where(r => r.idCliente == clienteId && r.area == area && r.tipo == tipo && r.estado == true)
                    .OrderBy(r => r.sec).Select(r => r.descripcion).FirstOrDefault() ?? "";
            return "";
        }

        protected string CorreoFormularioEfact(bool buscarGuardado)
        {
            bool empresa = cbxTCliente.SelectedValue == "2";
            string correo = PrimerDatoEfact(empresa ? txtEmailSoc.Text : txtCorreoNat.Text,
                PendCorreosKey, empresa ? "sociedad" : "natural", buscarGuardado: buscarGuardado);
            if (empresa && correo == "")
            {
                DataRow contacto = TablaPendiente(PendContactosKey).Rows.Cast<DataRow>().FirstOrDefault();
                if (contacto != null) correo = Convert.ToString(contacto["email"]).Trim();
            }
            return correo;
        }

        private JObject CapturarSolicitudEfact()
        {
            string institucionEfact = "FACTURADOR" + SeparadorSistemaFacturacion + "Efact";
            DataRow credencial = TablaPendiente(PendClavesKey).Rows.Cast<DataRow>().LastOrDefault(r =>
                string.Equals(Convert.ToString(r["institucion"]), institucionEfact, StringComparison.OrdinalIgnoreCase));
            Datos.CLIENTEPASSWORD guardada = null;
            int clienteId = lblIdCliente == null ? 0 : v.validaNumInt(lblIdCliente.Text);
            if (!RegistroEfactSeleccionado() && credencial == null && clienteId > 0)
                guardada = db.CLIENTEPASSWORD.Where(r => r.idCliente == clienteId && r.Institucion == institucionEfact)
                    .OrderByDescending(r => r.sec).FirstOrDefault();
            if (!RegistroEfactSeleccionado() && credencial == null && guardada == null) return null;
            string password = RegistroEfactSeleccionado() ? txtContrasena.Text
                : credencial != null ? Convert.ToString(credencial["password"]) : guardada.Password;
            int tipoCliente = v.validaNumInt(cbxTCliente.SelectedValue);
            bool empresa = tipoCliente == 2;
            ListControl documento = empresa ? (ListControl)ddlTipoIdSoc : cbxTIdentNat;
            string area = empresa ? "sociedad" : "natural";
            string correo = CorreoFormularioEfact(true);
            string celular = PrimerDatoEfact(empresa ? txtMovilSoc.Text : txtMovilNat.Text, PendTelefonosKey, area, "movil", true);
            if (empresa)
            {
                DataRow contacto = TablaPendiente(PendContactosKey).Rows.Cast<DataRow>().FirstOrDefault();
                if (contacto != null)
                {
                    if (correo == "") correo = Convert.ToString(contacto["email"]);
                    if (celular == "") celular = Convert.ToString(contacto["movil"]);
                }
            }
            string identificacion = (empresa ? txtNumIdSoc.Text : txtNIdentNat.Text).Trim();
            string usuario = RegistroEfactSeleccionado() ? UsuarioCredencialActual()
                : credencial != null ? Convert.ToString(credencial["nombreusuario"]).Trim() : (guardada.NombreUsuario ?? "").Trim();
            if (usuario != "" && usuario != identificacion) correo = usuario;
            if (!EmailValido(correo)) throw new InvalidOperationException("El usuario de Efact debe ser un correo electrónico válido.");
            return Clases.EfactRegistroClienteService.CrearSolicitud(tipoCliente,
                (txtNombre1.Text.Trim() + " " + txtNombre2.Text.Trim()).Trim(),
                (txtApellidoP.Text.Trim() + " " + txtApellidoM.Text.Trim()).Trim(), txtRazonSocialSoc.Text,
                correo, empresa ? txtDireccionSoc.Text : txtDireccionNat.Text, celular,
                Clases.EfactRegistroClienteService.TipoDocumento(documento.SelectedValue, documento.SelectedItem == null ? "" : documento.SelectedItem.Text),
                identificacion, password);
        }

        private void MostrarErrorRegistroEfact(string mensaje)
        {
            var contenido = Master.FindControl("MainContent");
            var panel = (Panel)contenido.FindControl("pnlRegistroEfact");
            panel.Visible = true;
            ((Label)contenido.FindControl("lblRegistroEfact")).Text = Server.HtmlEncode("El cliente está guardado en el CRM. " + mensaje + " Referencia Efact: " + ReferenciaEfact);
            ScriptManager.RegisterStartupScript(this, GetType(), "MostrarErrorRegistroEfact",
                "document.getElementById('" + panel.ClientID + "').scrollIntoView({block:'center'});", true);
        }

        private async Task<bool> EnviarRegistroEfactAsync(int clienteId, JObject solicitud)
        {
            string clave = RegistroEfactKey;
            if (Convert.ToInt32(Session[clave + ".Completado"] ?? 0) == clienteId
                && string.Equals(Session[clave + ".EmailConfirmado"] as string, (string)solicitud["email"], StringComparison.OrdinalIgnoreCase))
            {
                RegistrarPasoEfact("POST_OMITIDO_CONFIRMADO_EN_SESION");
                return true;
            }
            // El JSON queda únicamente en la sesión del servidor para un reintento explícito.
            Session[clave + ".Json"] = solicitud.ToString(Newtonsoft.Json.Formatting.None);
            Session[clave + ".Cliente"] = clienteId;
            try
            {
                await Clases.EfactRegistroClienteService.RegistrarAsync(solicitud, ReferenciaEfact, clienteId);
                Session[clave + ".Completado"] = clienteId;
                Session[clave + ".EmailConfirmado"] = (string)solicitud["email"];
                RegistrarPasoEfact("REGISTRO_EFACT_CONFIRMADO");
                Session.Remove(clave + ".Json");
                Session.Remove(clave + ".Cliente");
                ((Panel)Master.FindControl("MainContent").FindControl("pnlRegistroEfact")).Visible = false;
                return true;
            }
            catch (InvalidOperationException ex)
            {
                RegistrarPasoEfact("REGISTRO_EFACT_ERROR", solicitud, ex.Message);
                MostrarErrorRegistroEfact(ex.Message);
                return false;
            }
            catch (Exception ex)
            {
                RegistrarPasoEfact("REGISTRO_EFACT_EXCEPCION", solicitud, ex.GetBaseException().GetType().FullName + ": " + ex.GetBaseException().Message);
                MostrarErrorRegistroEfact("No se pudo completar la comunicación con Efact. Revise el log de esta referencia.");
                return false;
            }
        }

        protected void ReintentarRegistroEfact(object sender, EventArgs e)
        {
            RegistrarPasoEfact("REINTENTO_SOLICITADO");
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
            string confirmacionEfact = Convert.ToInt32(Session[RegistroEfactKey + ".Completado"] ?? 0) == clienteId
                ? "El cliente está guardado en el CRM y Efact confirmó el registro. Referencia: " + ReferenciaEfact : "";
            ScriptManager.RegisterStartupScript(this, GetType(), "ShowSuccessModal",
                $"mostrarModalExito('{redirectUrl}', '{redirectServicios}', {System.Web.HttpUtility.JavaScriptStringEncode(confirmacionEfact, true)});", true);
        }
    }
}
