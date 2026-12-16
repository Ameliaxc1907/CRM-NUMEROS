using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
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
            if (!Clases.EfactApiFabrica.IntegracionHabilitada) return;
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
            return Clases.EfactApiFabrica.IntegracionHabilitada
                && EsRegistroEfact(ddlInstitucion.SelectedValue, ddlSistemaFacturacion.SelectedValue);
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
            if (!Clases.EfactApiFabrica.IntegracionHabilitada) return null;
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
            if (Master == null) return;
            var contenido = Master.FindControl("MainContent");
            if (contenido == null) return;
            var panel = (Panel)contenido.FindControl("pnlRegistroEfact");
            if (panel == null) return;
            panel.Visible = true;
            var lbl = (Label)contenido.FindControl("lblRegistroEfact");
            if (lbl != null) lbl.Text = Server.HtmlEncode("El cliente está guardado en el CRM. " + mensaje + " Referencia Efact: " + ReferenciaEfact);
            var btn = (Button)contenido.FindControl("btnReintentarEfact");
            if (btn != null) btn.Text = "Revisar registro Efact";
            ScriptManager.RegisterStartupScript(this, GetType(), "MostrarErrorRegistroEfact",
                "document.getElementById('" + panel.ClientID + "').scrollIntoView({block:'center'});", true);
        }

        private async Task<bool> EnviarRegistroEfactAsync(int clienteId, JObject solicitud)
        {
            string clave = RegistroEfactKey;
            Session.Remove(clave + ".Json");
            Session.Remove(clave + ".Cliente");
            Session.Remove(clave + ".Completado");
            Session.Remove(clave + ".ConfirmadoPersistente");
            Session.Remove(clave + ".Aviso");
            try
            {
                string ambiente = Clases.EfactApiFabrica.LeerConfiguracion("EfactAmbiente") ?? "PRODUCCION";
                bool habilitado;
                bool.TryParse(Clases.EfactApiFabrica.LeerConfiguracion("EfactRegistroLocalHabilitado"), out habilitado);
                bool destinoConfirmado = string.Equals(Clases.EfactApiFabrica.LeerConfiguracion("EfactRegistroEndpointConfirmado") ?? Clases.EfactRegistroClienteService.Endpoint,
                    Clases.EfactRegistroClienteService.Endpoint, StringComparison.Ordinal);
                if (!habilitado || !destinoConfirmado || string.IsNullOrWhiteSpace(ambiente))
                {
                    Session[clave + ".Aviso"] = "La información del cliente se guardó en el CRM. Efact está desactivado; no se envió ningún registro.";
                    RegistrarPasoEfact("ENVIO_DESACTIVADO");
                    // Permitir la continuación del CRM no equivale a confirmar un registro externo.
                    return true;
                }
                string cadena = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                int usuarioId;
                bool localAutorizado = int.TryParse(Convert.ToString(Session["userId"]), out usuarioId) && usuarioId > 0 && Context != null;
                var repositorio = localAutorizado ? new Clases.EfactVinculoRepositorio(cadena, usuarioId) : null;
                var coordinador = new Clases.EfactRegistroCoordinador(repositorio,
                    json => Clases.EfactRegistroClienteService.RegistrarAsync(json, ReferenciaEfact, clienteId),
                    ambiente, habilitado && localAutorizado && destinoConfirmado);
                // Fase 1.5: revisar no autoriza un POST ni guardar una asociación externa incompleta.
                Clases.EfactRegistroResultado resultado = await coordinador.RevisarVinculoAsync(clienteId, solicitud, ReferenciaEfact,
                    json => Clases.EfactRegistroClienteService.BuscarUsuarioAsync(json), BusquedaEfactHabilitada() && localAutorizado);
                RegistrarPasoEfact("RESULTADO_" + resultado.Estado, solicitud, resultado.Mensaje);
                if (!resultado.Confirmado)
                {
                    MostrarErrorRegistroEfact(resultado.Mensaje);
                    return false;
                }
                Session[clave + ".Completado"] = clienteId;
                Session[clave + ".ConfirmadoPersistente"] = true;
                Session[clave + ".Resultado"] = resultado.Mensaje;
                if (Master != null)
                {
                    var contenido = Master.FindControl("MainContent");
                    if (contenido != null)
                    {
                        var panel = (Panel)contenido.FindControl("pnlRegistroEfact");
                        if (panel != null) panel.Visible = false;
                    }
                }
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

        private static bool EsBaseLocalEfact(string cadena)
        {
            string servidor = new SqlConnectionStringBuilder(cadena).DataSource;
            if (servidor.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase)) servidor = servidor.Substring(4);
            if (servidor.StartsWith("lpc:", StringComparison.OrdinalIgnoreCase)) servidor = servidor.Substring(4);
            servidor = servidor.Split('\\', ',')[0];
            return servidor == "." || string.Equals(servidor, "(local)", StringComparison.OrdinalIgnoreCase)
                || string.Equals(servidor, "(localdb)", StringComparison.OrdinalIgnoreCase)
                || string.Equals(servidor, "localhost", StringComparison.OrdinalIgnoreCase)
                || servidor == "127.0.0.1" || servidor == "::1"
                || string.Equals(servidor, Environment.MachineName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool BusquedaEfactHabilitada()
        {
            bool habilitada, anonimaConfirmada;
            return Clases.EfactApiFabrica.LecturasProduccionAutorizadas(clave => ConfigurationManager.AppSettings[clave])
                && bool.TryParse(ConfigurationManager.AppSettings["EfactBusquedaLocalHabilitada"], out habilitada) && habilitada
                && bool.TryParse(ConfigurationManager.AppSettings["EfactBusquedaAnonimaConfirmada"], out anonimaConfirmada) && anonimaConfirmada
                && string.Equals(ConfigurationManager.AppSettings["EfactBusquedaEndpointConfirmado"],
                    Clases.EfactRegistroClienteService.EndpointBusqueda, StringComparison.Ordinal);
        }

        protected void ReintentarRegistroEfact(object sender, EventArgs e)
        {
            if (!Clases.EfactApiFabrica.IntegracionHabilitada) return;
            RegistrarPasoEfact("REVISION_REGISTRO_SOLICITADA");
            if (!BusquedaEfactHabilitada() || string.IsNullOrWhiteSpace(Clases.EfactApiFabrica.LeerConfiguracion("EfactAmbiente")))
            {
                MostrarErrorRegistroEfact("La búsqueda Efact está desactivada hasta confirmar ambiente y acceso. No se repetirá el POST.");
                return;
            }
            RegisterAsyncTask(new PageAsyncTask(async () =>
            {
                try
                {
                    string cadena = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                    int usuarioId;
                    if (Context == null || !int.TryParse(Convert.ToString(Session["userId"]), out usuarioId) || usuarioId <= 0)
                    {
                        MostrarErrorRegistroEfact("La revisión Efact requiere una sesión de usuario autorizada.");
                        return;
                    }
                    int clienteId = v.validaNumInt(lblIdCliente.Text);
                    var cliente = db.CLIENTES.Where(c => c.codCliente == clienteId)
                        .Select(c => new { c.numeroIdentificacion, c.tipoIdentificacion }).SingleOrDefault();
                    if (cliente == null) { MostrarErrorRegistroEfact("No se encontró el cliente guardado para revisar Efact."); return; }
                    var identidad = new JObject { ["identificacion"] = cliente.numeroIdentificacion,
                        ["tipoDocumento"] = Clases.EfactRegistroClienteService.TipoDocumento(cliente.tipoIdentificacion, "") };
                    var coordinador = new Clases.EfactRegistroCoordinador(new Clases.EfactVinculoRepositorio(cadena, usuarioId),
                        null, Clases.EfactApiFabrica.LeerConfiguracion("EfactAmbiente") ?? "PRODUCCION", false);
                    var resultado = await coordinador.RevisarVinculoAsync(clienteId, identidad, ReferenciaEfact,
                        json => Clases.EfactRegistroClienteService.BuscarUsuarioAsync(json), true);
                    MostrarErrorRegistroEfact(resultado.Mensaje);
                }
                catch (Exception ex)
                {
                    RegistrarPasoEfact("REVISION_EFACT_ERROR", detalle: ex.GetBaseException().GetType().FullName);
                    MostrarErrorRegistroEfact("No se pudo revisar la vinculación Efact. No se repitió el registro.");
                }
            }));
        }

        protected void BuscarUsuarioEfact_Click(object sender, EventArgs e)
        {
            if (!Clases.EfactApiFabrica.IntegracionHabilitada) return;
            var contenido = Master.FindControl("MainContent");
            var txtBuscar = (TextBox)contenido.FindControl("txtBuscarUsuarioEfact");
            var pnlRes = (Panel)contenido.FindControl("pnlResultadoBusquedaEfact");
            var litRes = (Literal)contenido.FindControl("litResultadoBusquedaEfact");
            var hfCand = (HiddenField)contenido.FindControl("hfCandidatoIdUsuarioEfact");
            var btnAsoc = (Button)contenido.FindControl("btnAsociarUsuarioEfact");

            pnlRes.Visible = true;
            btnAsoc.Visible = false;
            hfCand.Value = "";

            string valor = (txtBuscar.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(valor))
            {
                int tipo = v.validaNumInt(cbxTCliente.SelectedValue);
                valor = (tipo == 2 ? txtNumIdSoc.Text : txtNIdentNat.Text).Trim();
                if (string.IsNullOrWhiteSpace(valor)) valor = CorreoFormularioEfact(true);
            }

            if (string.IsNullOrWhiteSpace(valor))
            {
                litRes.Text = "<span style='color:#dc2626;'>Ingrese un número de identificación o correo para buscar en Efact.</span>";
                return;
            }

            RegisterAsyncTask(new PageAsyncTask(async () =>
            {
                try
                {
                    var req = new JObject { ["identificacion"] = valor };
                    var resultado = await Clases.EfactRegistroClienteService.BuscarUsuarioAsync(req);
                    
                    if (resultado.Estado == Clases.EfactRegistroEstado.UsuarioExistenteVerificado || (resultado.IdUsuario.HasValue && resultado.IdUsuario.Value > 0 && resultado.Estado != Clases.EfactRegistroEstado.Error))
                    {
                        hfCand.Value = resultado.IdUsuario.Value.ToString();
                        litRes.Text = $"<strong style='color:#16a34a;'>Usuario encontrado en Efact:</strong><br/>"
                            + $"• ID Usuario Externo: <strong>{resultado.IdUsuario.Value}</strong><br/>"
                            + $"• Estado: {resultado.Estado}<br/>"
                            + $"• Detalle: {Server.HtmlEncode(resultado.Mensaje)}";
                        btnAsoc.Visible = true;
                    }
                    else if (resultado.Estado == Clases.EfactRegistroEstado.UsuarioExistentePendienteVerificacion)
                    {
                        litRes.Text = $"<strong style='color:#d97706;'>Revisión requerida:</strong> {Server.HtmlEncode(resultado.Mensaje)}<br/>"
                            + $"<small>Se detectó multiplicidad o ambigüedad de cuentas. La asociación automática permanece bloqueada.</small>";
                    }
                    else
                    {
                        litRes.Text = $"<span style='color:#dc2626;'>{Server.HtmlEncode(resultado.Mensaje)}</span>";
                    }
                }
                catch (Exception ex)
                {
                    litRes.Text = $"<span style='color:#dc2626;'>Error al consultar Efact: {Server.HtmlEncode(ex.Message)}</span>";
                }
            }));
        }

        protected void AsociarUsuarioEfact_Click(object sender, EventArgs e)
        {
            if (!Clases.EfactApiFabrica.IntegracionHabilitada) return;
            var contenido = Master.FindControl("MainContent");
            var hfCand = (HiddenField)contenido.FindControl("hfCandidatoIdUsuarioEfact");
            var litRes = (Literal)contenido.FindControl("litResultadoBusquedaEfact");
            var btnAsoc = (Button)contenido.FindControl("btnAsociarUsuarioEfact");

            long idUsuario;
            if (!long.TryParse(hfCand.Value, out idUsuario) || idUsuario <= 0)
            {
                litRes.Text = "<span style='color:#dc2626;'>No hay un candidato válido seleccionado para asociar.</span>";
                return;
            }

            int clienteId = lblIdCliente == null ? 0 : v.validaNumInt(lblIdCliente.Text);
            if (clienteId <= 0)
            {
                litRes.Text = "<span style='color:#dc2626;'>Primero debe guardar el cliente en el CRM antes de asociar el usuario externo.</span>";
                return;
            }

            string cadena = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
            int usuarioId;
            if (!int.TryParse(Convert.ToString(Session["userId"]), out usuarioId) || usuarioId <= 0)
            {
                litRes.Text = "<span style='color:#dc2626;'>Sesión no autorizada para realizar la asociación.</span>";
                return;
            }

            try
            {
                var cliente = db.CLIENTES.Where(c => c.codCliente == clienteId)
                    .Select(c => new { c.numeroIdentificacion, c.tipoIdentificacion }).SingleOrDefault();
                if (cliente == null)
                {
                    litRes.Text = "<span style='color:#dc2626;'>No se encontró el registro del cliente en la base local.</span>";
                    return;
                }

                string tipoDoc = Clases.EfactRegistroClienteService.TipoDocumento(cliente.tipoIdentificacion, "");
                string ambiente = ConfigurationManager.AppSettings["EfactAmbiente"] ?? "PRODUCCION";
                var repo = new Clases.EfactVinculoRepositorio(cadena, usuarioId);

                repo.AsociarUsuarioConfirmado(clienteId, "Efact", ambiente, tipoDoc, cliente.numeroIdentificacion.Trim(), idUsuario, 1, ReferenciaEfact);
                litRes.Text = $"<strong style='color:#16a34a;'>✓ Cuenta de Efact (ID: {idUsuario}) asociada correctamente al cliente {clienteId}.</strong>";
                btnAsoc.Visible = false;
            }
            catch (Exception ex)
            {
                litRes.Text = $"<span style='color:#dc2626;'>No se pudo asociar la cuenta: {Server.HtmlEncode(ex.Message)}</span>";
            }
        }

        private void CompletarGuardadoCliente(int clienteId)
        {
            if (EsClienteDesdeOportunidad())
            {
                VincularOportunidadYContinuar(clienteId);
                return;
            }
            if (PreanalisisOrigenId > 0)
            {
                string modo = string.IsNullOrWhiteSpace(DestinoOportunidad) ? "VENTA" : DestinoOportunidad;
                urlContinuacionOportunidad = ResolveUrl("~/GestionTributaria/GTVENTAS.aspx?modo=" + System.Web.HttpUtility.UrlEncode(modo) + "&idCli=" + clienteId + "&preanalisisId=" + PreanalisisOrigenId);
                return;
            }
            int idCotMcPendiente = ViewState["CotizacionMcPendienteId"] != null
                ? Convert.ToInt32(ViewState["CotizacionMcPendienteId"])
                : 0;
            if (idCotMcPendiente > 0 && clienteId > 0)
            {
                ViewState["CotizacionMcPendienteId"] = null;
                new AspxMvc.Clases.CotizadorManejoContableRepository().VincularClienteACotizacion(
                    idCotMcPendiente,
                    clienteId,
                    v.validaNumInt(Convert.ToString(Session["userId"])),
                    Convert.ToString(Session["userName"]));
                string urlRepo = ResolveUrl("~/GestionTributaria/RepositorioCotizaciones.aspx");
                ScriptManager.RegisterStartupScript(this, GetType(), "clienteRegistradoDesdeCot",
                    "Swal.fire({icon:'success',title:'Cliente registrado exitosamente',text:'La cotización original quedó vinculada y disponible para generar la venta.'}).then(function(){window.location.href='" + urlRepo + "';});",
                    true);
                return;
            }
            string redirectUrl = "../Mantenimientos/Clientes.aspx";
            string redirectServicios = "../Mantenimientos/ServiciosCliente.aspx?idCli=" + clienteId;
            string confirmacionEfact = string.Empty;
            if (Clases.EfactApiFabrica.IntegracionHabilitada)
            {
                bool confirmada = Convert.ToInt32(Session[RegistroEfactKey + ".Completado"] ?? 0) == clienteId
                    && Convert.ToBoolean(Session[RegistroEfactKey + ".ConfirmadoPersistente"] ?? false);
                confirmacionEfact = confirmada
                    ? "El cliente está guardado en el CRM. " + Convert.ToString(Session[RegistroEfactKey + ".Resultado"])
                        + " Referencia: " + ReferenciaEfact
                    : Convert.ToString(Session[RegistroEfactKey + ".Aviso"]);
            }
            ScriptManager.RegisterStartupScript(this, GetType(), "ShowSuccessModal",
                $"mostrarModalExito('{redirectUrl}', '{redirectServicios}', {System.Web.HttpUtility.JavaScriptStringEncode(confirmacionEfact, true)});", true);
        }
    }
}
