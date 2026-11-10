using System;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class DeclaracionRentaSinMaster : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {

            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            lblIdMovimiento.Text = Session["idMovimiento"].ToString();
            int idMov = v.validaNumInt(lblIdMovimiento.Text);
            Datos.GTINICIAL ini;
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ini = db.GTINICIAL.Single(a => a.sec == idMov);
                lblAnio.Text = ini.anio.ToString();
                lblNombre.Text = db.CLIENTES.Single(a => a.codCliente == ini.idCli).nombreRazonSocial;
                lblIdCli.Text = ini.idCli.ToString();
                lblRegimen.Text = ini.regimen.ToString();
                
            }
            var calculo = new CalculoDeclaracionRenta(ini);
            foreach (var casilla in calculo.Casillas)
            {
                var etiqueta = (Label)FindControl("c" + casilla.Key.ToString(CultureInfo.InvariantCulture));
                etiqueta.Text = casilla.Value;
            }
            lblNumPeriodos.Text = calculo.NumeroPeriodos;
            c999.Text = (calculo.ImpuestoPagar + v.validaNum(c903.Text) + v.validaNum(c904.Text)).ToString();
            if (v.validaNumInt(lblRegimen.Text) != 1)
            {
                if (v.validaNum(c611.Text) >= 300000)
                {
                    lblMensajeRegimen.Text = "Valor supera el r間imen registrado, c醡bielo a R蒅IMEN GENERAL";
                }
                else
                {
                    lblMensajeRegimen.Text = "";
                }
            }
            else
            {
                lblMensajeRegimen.Text = "";
            }
            if (!IsPostBack)
            {
                VerificarAvisoSaldoFavor();
            }
        }
        private void VerificarAvisoSaldoFavor()
        {
            int idMov = v.validaNumInt(lblIdMovimiento.Text);
            if (idMov <= 0) return;

            decimal saldoFavor = v.validaNum(c869.Text);
            decimal impuestoCausado = v.validaNum(c868.Text);
            decimal impuestoPagar = v.validaNum(c902.Text);

            // Condici贸n estricta: saldo a favor v谩lido (> 0), sin impuesto causado (868 == 0) ni impuesto a pagar (902 == 0)
            bool esSaldoFavorValido = CalculoDeclaracionRenta.EsSaldoReclamable(saldoFavor, impuestoCausado, impuestoPagar);
            if (!esSaldoFavorValido)
            {
                pnlAvisoSaldoFavor.Visible = false;
                return;
            }

            int clienteId = v.validaNumInt(lblIdCli.Text);
            string anioFiscal = lblAnio.Text.Trim();

            int usuarioActualId;
            string errPermiso;
            ObtenerUsuarioActual(out usuarioActualId, out errPermiso);

            int tareaId;
            string estadoDecision;
            int responsableId;
            string responsableNombre;
            string mensajeAlerta;

            bool tareaProcesada = OrdenesDevolucionesService.ObtenerOCrearAlertaServicioCliente(
                idMov, clienteId, anioFiscal, saldoFavor, usuarioActualId,
                out tareaId, out estadoDecision, out responsableId, out responsableNombre, out mensajeAlerta);

            pnlAvisoSaldoFavor.Visible = true;
            lblMontoSaldoFavor.Text = "$" + saldoFavor.ToString("N2", CultureInfo.InvariantCulture);
            lblInfoCliente.Text = lblNombre.Text;
            lblInfoAnio.Text = anioFiscal;
            lblInfoResponsable.Text = !string.IsNullOrEmpty(responsableNombre) ? responsableNombre : "Servicio al Cliente";

            // Obtener RUC si es posible
            using (var dbCli = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var cData = dbCli.CLIENTES.FirstOrDefault(a => a.codCliente == clienteId);
                lblInfoRuc.Text = cData != null ? (cData.numeroIdentificacion ?? string.Empty) : string.Empty;
            }

            if (estadoDecision == "CON_ORDEN_ACTIVA")
            {
                int ordenExistenteId;
                int ventaExistenteId;
                string estadoExistente;
                OrdenesDevolucionesService.ExisteOrdenActivaRenta(clienteId, anioFiscal, out ordenExistenteId, out ventaExistenteId, out estadoExistente);

                pnlAvisoMensajeNormal.Visible = false;
                pnlAvisoReclamoExistente.Visible = true;
                pnlAvisoResultadoExito.Visible = false;
                pnlAvisoResultadoRechazo.Visible = false;
                pnlAvisoResultadoError.Visible = false;

                litMensajeReclamoExistente.Text = string.Format(
                    "Ya existe un tr谩mite de Devoluci贸n de Renta activo para este cliente en el ejercicio fiscal {0} (Orden #{1}, Venta #{2}, Estado: {3}).",
                    HttpUtility.HtmlEncode(anioFiscal),
                    ordenExistenteId,
                    ventaExistenteId,
                    HttpUtility.HtmlEncode(estadoExistente));

                btnClienteAcepta.Visible = false;
                btnClienteRechaza.Visible = false;
                btnPendienteContacto.Visible = false;
                lnkIrEdicionVenta.Visible = ventaExistenteId > 0;
                if (ventaExistenteId > 0)
                    lnkIrEdicionVenta.NavigateUrl = ResolveUrl("~/GestionTributaria/GTVENTASEDICION.aspx?idVenta=" + ventaExistenteId);
                lnkIrOrdenDevolucion.Visible = true;
                lnkIrOrdenDevolucion.NavigateUrl = ResolveUrl("~/GestionTributaria/ordenesdevoluciones.aspx?tab=registradas&orden=" + ordenExistenteId);
                btnCerrarModal.Visible = true;
                return;
            }

            if (estadoDecision == "Rechazada")
            {
                pnlAvisoMensajeNormal.Visible = false;
                pnlAvisoReclamoExistente.Visible = false;
                pnlAvisoResultadoExito.Visible = false;
                pnlAvisoResultadoRechazo.Visible = true;
                pnlAvisoResultadoError.Visible = false;

                litMensajeRechazo.Text = string.Format(
                    "El cliente indic贸 que NO desea iniciar el tr谩mite de reclamo de Devoluci贸n de Renta para el ejercicio fiscal {0}. Decisi贸n registrada en el sistema.",
                    HttpUtility.HtmlEncode(anioFiscal));

                btnClienteAcepta.Visible = false;
                btnClienteRechaza.Visible = false;
                btnPendienteContacto.Visible = false;
                lnkIrEdicionVenta.Visible = false;
                lnkIrOrdenDevolucion.Visible = false;
                btnCerrarModal.Visible = true;
                return;
            }

            if (estadoDecision == "Completada")
            {
                int ordenExistenteId;
                int ventaExistenteId;
                string estadoExistente;
                OrdenesDevolucionesService.ExisteOrdenActivaRenta(clienteId, anioFiscal, out ordenExistenteId, out ventaExistenteId, out estadoExistente);

                pnlAvisoMensajeNormal.Visible = false;
                pnlAvisoReclamoExistente.Visible = false;
                pnlAvisoResultadoExito.Visible = true;
                pnlAvisoResultadoRechazo.Visible = false;
                pnlAvisoResultadoError.Visible = false;

                litMensajeExito.Text = string.Format(
                    "Tr谩mite de Devoluci贸n de Renta aceptado (Orden #{0}, Venta #{1}, Estado: {2}).",
                    ordenExistenteId, ventaExistenteId, HttpUtility.HtmlEncode(estadoExistente));

                btnClienteAcepta.Visible = false;
                btnClienteRechaza.Visible = false;
                btnPendienteContacto.Visible = false;
                lnkIrEdicionVenta.Visible = ventaExistenteId > 0;
                if (ventaExistenteId > 0)
                    lnkIrEdicionVenta.NavigateUrl = ResolveUrl("~/GestionTributaria/GTVENTASEDICION.aspx?idVenta=" + ventaExistenteId);
                lnkIrOrdenDevolucion.Visible = true;
                lnkIrOrdenDevolucion.NavigateUrl = ResolveUrl("~/GestionTributaria/ordenesdevoluciones.aspx?tab=registradas&orden=" + ordenExistenteId);
                btnCerrarModal.Visible = true;
                return;
            }

            // Tarea Pendiente
            lblInfoEstadoTarea.Text = "Tarea #" + tareaId + " (Pendiente de llamada)";
            pnlAvisoMensajeNormal.Visible = true;
            pnlAvisoReclamoExistente.Visible = false;
            pnlAvisoResultadoExito.Visible = false;
            pnlAvisoResultadoRechazo.Visible = false;
            pnlAvisoResultadoError.Visible = false;

            btnClienteAcepta.Visible = true;
            btnClienteRechaza.Visible = true;
            btnPendienteContacto.Visible = true;
            lnkIrEdicionVenta.Visible = false;
            lnkIrOrdenDevolucion.Visible = false;
            btnCerrarModal.Visible = true;
        }

        private bool ValidarPermisoServicioCliente(out int usuarioId, out string mensajeError)
        {
            usuarioId = 0;
            mensajeError = string.Empty;

            if (!ObtenerUsuarioActual(out usuarioId, out mensajeError))
                return false;

            int tipoUsuario = 0;
            if (Session["tipouser"] != null)
            {
                int.TryParse(Convert.ToString(Session["tipouser"]), out tipoUsuario);
            }
            if (tipoUsuario == 0)
            {
                int uidLocal = usuarioId;
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var u = db.Usuario.FirstOrDefault(x => x.usu_secuencial == uidLocal);
                    if (u != null && u.tipoUsuario.HasValue) tipoUsuario = u.tipoUsuario.Value;
                }
            }

            // Roles autorizados: Servicio al Cliente (5, 8), Comercial (2, 3), Administradores/Globales (1, 7, 13)
            bool esAutorizado = (tipoUsuario == 5 || tipoUsuario == 8 || tipoUsuario == 2 || tipoUsuario == 3 || tipoUsuario == 1 || tipoUsuario == 7 || tipoUsuario == 13);
            if (!esAutorizado)
            {
                mensajeError = "No cuenta con los permisos necesarios para registrar la decisi贸n comercial de Servicio al Cliente.";
                return false;
            }

            return true;
        }

        private bool ObtenerUsuarioActual(out int usuarioId, out string mensajeError)
        {
            usuarioId = 0;
            mensajeError = string.Empty;

            if (Session["userId"] != null)
            {
                int.TryParse(Convert.ToString(Session["userId"]), out usuarioId);
            }
            if (usuarioId == 0 && Session["userName"] != null)
            {
                string uname = Convert.ToString(Session["userName"]);
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var u = db.Usuario.FirstOrDefault(x => x.usu_userName == uname || x.usu_nombre == uname);
                    if (u != null) usuarioId = u.usu_secuencial;
                }
            }
            if (usuarioId <= 0)
            {
                mensajeError = "No se pudo identificar al usuario en sesi贸n. Inicie sesi贸n nuevamente.";
                return false;
            }

            return true;
        }

        protected void btnClienteAcepta_Click(object sender, EventArgs e)
        {
            try
            {
                int usuarioId;
                string mensajeError;
                if (!ValidarPermisoServicioCliente(out usuarioId, out mensajeError))
                {
                    pnlAvisoResultadoError.Visible = true;
                    litMensajeError.Text = mensajeError;
                    return;
                }

                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                int clienteId = v.validaNumInt(lblIdCli.Text);
                string anioFiscal = lblAnio.Text.Trim();
                decimal saldoFavor = v.validaNum(c869.Text);
                decimal impuestoCausado = v.validaNum(c868.Text);
                decimal impuestoPagar = v.validaNum(c902.Text);

                if (!CalculoDeclaracionRenta.EsSaldoReclamable(saldoFavor, impuestoCausado, impuestoPagar))
                {
                    pnlAvisoSaldoFavor.Visible = false;
                    return;
                }

                int ventaId;
                int ordenId;
                string cotizacion;
                string mensajeResultado;

                bool ok = OrdenesDevolucionesService.RegistrarDecisionLlamadaServicioCliente(
                    idMov, clienteId, anioFiscal, saldoFavor, usuarioId,
                    "ACEPTA", txtObservacionesLlamada.Text,
                    out ventaId, out ordenId, out cotizacion, out mensajeResultado);

                pnlAvisoMensajeNormal.Visible = false;
                pnlAvisoReclamoExistente.Visible = false;
                pnlAvisoResultadoError.Visible = false;
                pnlAvisoResultadoRechazo.Visible = false;
                pnlAvisoResultadoExito.Visible = true;
                litMensajeExito.Text = mensajeResultado;

                btnClienteAcepta.Visible = false;
                btnClienteRechaza.Visible = false;
                btnPendienteContacto.Visible = false;

                lnkIrEdicionVenta.Visible = ventaId > 0;
                if (ventaId > 0)
                    lnkIrEdicionVenta.NavigateUrl = ResolveUrl("~/GestionTributaria/GTVENTASEDICION.aspx?idVenta=" + ventaId);

                lnkIrOrdenDevolucion.Visible = ordenId > 0;
                if (ordenId > 0)
                    lnkIrOrdenDevolucion.NavigateUrl = ResolveUrl("~/GestionTributaria/ordenesdevoluciones.aspx?tab=registradas&orden=" + ordenId);

                btnCerrarModal.Visible = true;

                // Redirecci贸n autom谩tica a la edici贸n de la venta generada
                if (ventaId > 0)
                {
                    string urlVenta = ResolveUrl("~/GestionTributaria/GTVENTASEDICION.aspx?idVenta=" + ventaId);
                    string script = "setTimeout(function() { if (window.top) { window.top.location.href = '" + urlVenta + "'; } else { window.location.href = '" + urlVenta + "'; } }, 1500);";
                    ScriptManager.RegisterStartupScript(this, GetType(), "redirEdicionVenta", script, true);
                }
            }
            catch (Exception ex)
            {
                pnlAvisoResultadoError.Visible = true;
                litMensajeError.Text = "Error al procesar la aceptaci贸n: " + HttpUtility.HtmlEncode(ex.Message);
            }
        }

        protected void btnClienteRechaza_Click(object sender, EventArgs e)
        {
            try
            {
                int usuarioId;
                string mensajeError;
                if (!ValidarPermisoServicioCliente(out usuarioId, out mensajeError))
                {
                    pnlAvisoResultadoError.Visible = true;
                    litMensajeError.Text = mensajeError;
                    return;
                }

                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                int clienteId = v.validaNumInt(lblIdCli.Text);
                string anioFiscal = lblAnio.Text.Trim();
                decimal saldoFavor = v.validaNum(c869.Text);

                int ventaId;
                int ordenId;
                string cotizacion;
                string mensajeResultado;

                bool ok = OrdenesDevolucionesService.RegistrarDecisionLlamadaServicioCliente(
                    idMov, clienteId, anioFiscal, saldoFavor, usuarioId,
                    "RECHAZA", txtObservacionesLlamada.Text,
                    out ventaId, out ordenId, out cotizacion, out mensajeResultado);

                pnlAvisoMensajeNormal.Visible = false;
                pnlAvisoReclamoExistente.Visible = false;
                pnlAvisoResultadoError.Visible = false;
                pnlAvisoResultadoExito.Visible = false;
                pnlAvisoResultadoRechazo.Visible = true;
                litMensajeRechazo.Text = mensajeResultado;

                btnClienteAcepta.Visible = false;
                btnClienteRechaza.Visible = false;
                btnPendienteContacto.Visible = false;
                lnkIrEdicionVenta.Visible = false;
                lnkIrOrdenDevolucion.Visible = false;
                btnCerrarModal.Visible = true;
            }
            catch (Exception ex)
            {
                pnlAvisoResultadoError.Visible = true;
                litMensajeError.Text = "Error al registrar el rechazo: " + HttpUtility.HtmlEncode(ex.Message);
            }
        }

        protected void btnPendienteContacto_Click(object sender, EventArgs e)
        {
            try
            {
                int usuarioId;
                string mensajeError;
                if (!ValidarPermisoServicioCliente(out usuarioId, out mensajeError))
                {
                    pnlAvisoResultadoError.Visible = true;
                    litMensajeError.Text = mensajeError;
                    return;
                }

                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                int clienteId = v.validaNumInt(lblIdCli.Text);
                string anioFiscal = lblAnio.Text.Trim();
                decimal saldoFavor = v.validaNum(c869.Text);

                int ventaId;
                int ordenId;
                string cotizacion;
                string mensajeResultado;

                bool ok = OrdenesDevolucionesService.RegistrarDecisionLlamadaServicioCliente(
                    idMov, clienteId, anioFiscal, saldoFavor, usuarioId,
                    "PENDIENTE_CONTACTO", txtObservacionesLlamada.Text,
                    out ventaId, out ordenId, out cotizacion, out mensajeResultado);

                pnlAvisoMensajeNormal.Visible = false;
                pnlAvisoReclamoExistente.Visible = false;
                pnlAvisoResultadoError.Visible = false;
                pnlAvisoResultadoRechazo.Visible = false;
                pnlAvisoResultadoExito.Visible = true;
                litMensajeExito.Text = mensajeResultado;

                btnClienteAcepta.Visible = false;
                btnClienteRechaza.Visible = false;
                btnPendienteContacto.Visible = false;
                lnkIrEdicionVenta.Visible = false;
                lnkIrOrdenDevolucion.Visible = false;
                btnCerrarModal.Visible = true;
            }
            catch (Exception ex)
            {
                pnlAvisoResultadoError.Visible = true;
                litMensajeError.Text = "Error al registrar contacto pendiente: " + HttpUtility.HtmlEncode(ex.Message);
            }
        }

        protected void btnCerrarModal_Click(object sender, EventArgs e)
        {
            pnlAvisoSaldoFavor.Visible = false;
        }

        // Metodos auxiliares de compatibilidad hacia atras
        protected void btnIniciarReclamo_Click(object sender, EventArgs e)
        {
            btnClienteAcepta_Click(sender, e);
        }

        protected void btnNoPorAhora_Click(object sender, EventArgs e)
        {
            btnPendienteContacto_Click(sender, e);
        }
    }
}
