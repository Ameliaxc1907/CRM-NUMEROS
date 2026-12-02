using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;
using System.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class PreanalisisIvaProspectos : Page
    {
        private const string MensajeEsquemaPendiente = "El módulo de preanálisis requiere una actualización de la base de datos. Solicite a soporte que la aplique y vuelva a abrir la solicitud.";
        private PreanalisisIvaProspectoService servicio;
        protected System.Web.UI.WebControls.Button btnCrearClienteContinuar;
        private bool descargar;
        private int usuarioId;
        private bool ConexionSeguraSri { get { return PreanalisisIvaProspectoService.ConexionSeguraSri(Request); } }

        protected override void OnInit(EventArgs e)
        {
            if (Session["userName"] == null || !int.TryParse(Convert.ToString(Session["userId"]), out usuarioId) || usuarioId <= 0)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            ViewStateUserKey = Session.SessionID + ":" + usuarioId;
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            servicio = new PreanalisisIvaProspectoService(usuarioId);
            if (!servicio.PuedeSolicitar && !servicio.EsAnalista)
                throw new HttpException(403, "No tiene acceso al preanálisis.");
            base.OnInit(e);
            Page.Form.Enctype = "multipart/form-data";
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;
            lnkProspectos.Visible = servicio.PuedeSolicitar;
            pnlCapturaSri.Visible = ConexionSeguraSri;
            lblConectarHttps.Visible = !ConexionSeguraSri;
            try
            {
                int archivo = IdRuta("archivo");
                if (archivo > 0)
                {
                    Descargar(archivo, string.Equals(Request.QueryString["ver"], "1", StringComparison.Ordinal));
                    return;
                }

                int solicitud = IdRuta("solicitud");
                if (solicitud > 0)
                {
                    CargarSolicitud(solicitud);
                    return;
                }

                bool potencial = IdRuta("potencial") > 0;
                int prospecto = IdRuta(potencial ? "potencial" : "prospecto");
                if (prospecto > 0)
                {
                    int oportunidad = IdRuta("oportunidad");
                    DataTable solicitudes = servicio.ObtenerProspecto(prospecto, potencial, oportunidad);
                    DataRow fila = PrimeraFila(solicitudes);
                    if (solicitudes.Rows.Count > 1)
                    {
                        CargarBandeja(prospecto, potencial, oportunidad);
                        return;
                    }
                    if (fila["Id"] != DBNull.Value)
                    {
                        Redirigir(Ruta("solicitud", fila["Id"]));
                        return;
                    }
                    pnlDetalle.Visible = pnlEnvio.Visible = true;
                    litProspecto.Text = Identificacion(fila["ruc"], fila["nombre"]);
                    litEstado.Text = "Nueva solicitud";
                    int srvNuevo = Convert.ToInt32(fila["ServicioPrincipalId"]);
                    ViewState["ServicioPrincipalId"] = srvNuevo;
                    ViewState["OportunidadId"] = oportunidad;
                    ConfigurarPeriodosRentaEnvio(srvNuevo, null);
                    pnlAccesoAnalisisRentaPre.Visible = false;
                }
                else
                    CargarBandeja();
            }
            catch (SqlException ex) when (FaltaEsquemaPreanalisis(ex))
            {
                Mensaje(MensajeEsquemaPendiente, true);
            }
        }

        protected void Enviar_Click(object sender, EventArgs e)
        {
            try
            {
                if (chkSri.Checked && !ConexionSeguraSri)
                    throw new InvalidOperationException("Abra el CRM mediante HTTPS para utilizar las credenciales del SRI.");
                int id = IdRuta("solicitud");
                DataRow fila = id == 0 ? null : PrimeraFila(servicio.ObtenerSolicitud(id));
                bool potencial = fila == null ? IdRuta("potencial") > 0 : (bool)fila["EsClientePotencial"];
                int prospecto = fila == null ? IdRuta(potencial ? "potencial" : "prospecto") : (int)fila["ProspectoId"];
                bool tieneAccesoSri = fila != null && (bool)fila["TieneSri"];
                int srvEnvio = Convert.ToInt32(ViewState["ServicioPrincipalId"]);
                if (fila != null && srvEnvio != Convert.ToInt32(fila["ServicioPrincipalId"]))
                    throw new InvalidOperationException("Cambió el servicio. Vuelva a abrir la solicitud.");
                int oportunidad = Convert.ToInt32(ViewState["OportunidadId"]);
                int solicitud = servicio.Enviar(prospecto, potencial, ddlTipo.SelectedValue, chkSri.Checked, txtUsuarioSri.Text, txtClaveSri.Text,
                    fuDeclaraciones.PostedFiles, fuAdicionales.PostedFiles, id, VersionActual, tieneAccesoSri, oportunidad, srvEnvio,
                    EsRentaSolicitud ? LeerPeriodosRentaEnvio() : null);
                Redirigir(Ruta("solicitud", solicitud));
            }
            catch (InvalidOperationException ex) { Mensaje(ex.Message, true); }
            catch (SqlException ex) when (FaltaEsquemaPreanalisis(ex)) { Mensaje(MensajeEsquemaPendiente, true); }
            finally { txtUsuarioSri.Text = txtClaveSri.Text = string.Empty; }
        }

        private static bool FaltaEsquemaPreanalisis(SqlException ex)
        {
            return ex.Number == 208 || (ex.Number == 207
                && (ex.Message.IndexOf("'OportunidadId'", StringComparison.OrdinalIgnoreCase) >= 0
                    || ex.Message.IndexOf("'ServicioPrincipalId'", StringComparison.OrdinalIgnoreCase) >= 0));
        }

        private void CargarSolicitud(int id)
        {
            DataRow fila = PrimeraFila(servicio.ObtenerSolicitud(id));
            string estado = (string)fila["Estado"];
            int srvId = Convert.ToInt32(fila["ServicioPrincipalId"]);
            ViewState["VersionSolicitud"] = fila["VersionFila"];
            ViewState["ServicioPrincipalId"] = srvId;
            pnlDetalle.Visible = true;
            pnlDetalle.Attributes["data-estado"] = estado;
            litProspecto.Text = Identificacion(fila["ruc"], fila["nombre"]);
            litEstado.Text = EtiquetaEstado(estado);
            ddlTipo.SelectedValue = (string)fila["TipoProspecto"];
            litTipo.Text = EtiquetaTipo(fila["TipoProspecto"]);
            pnlEnvio.Visible = servicio.PuedeSolicitar && estado == "INCOMPLETO" && (int)fila["VendedorId"] == usuarioId;
            chkSri.Checked = (bool)fila["TieneSri"];
            if (pnlEnvio.Visible)
            {
                btnEnviar.Text = "Reenviar a Análisis";
                if (chkSri.Checked)
                    litAyudaSri.Text = "Deje ambos campos vacíos para conservar el acceso guardado. Desmarque la casilla si ya no está disponible.";
            }
            if (EsRentaSolicitud)
            {
                bool desdeAnalisis = servicio.PuedeVerAnalisisRenta(Convert.ToString(Session["modulo"]));
                string urlRenta = ResolveUrl("~/GestionTributaria/AnalisisDocumentalRenta.aspx?origen="
                    + AnalisisDocumentalRentaService.OrigenPreanalisis + "&id=" + id);
                if (desdeAnalisis && Request.QueryString["ficha"] != "1")
                {
                    Redirigir(urlRenta);
                    return;
                }
                if (pnlEnvio.Visible || desdeAnalisis)
                {
                    var periodosRenta = ReclamoRentaPeriodosService.ObtenerPeriodosPreanalisis(id);
                    if (pnlEnvio.Visible)
                        ConfigurarPeriodosRentaEnvio(srvId, periodosRenta);
                    pnlAccesoAnalisisRentaPre.Visible = desdeAnalisis;
                    litResumenRentaPre.Text = "Ejercicios fiscales: " + (periodosRenta.Count > 0 ? string.Join(", ", periodosRenta) : "Sin definir");
                    hlAbrirAnalisisRentaPre.NavigateUrl = urlRenta;
                }
            }
            var adjuntos = servicio.ListarAdjuntos(id);
            rptAdjuntos.Visible = adjuntos.Rows.Count > 0;
            rptAdjuntos.DataSource = adjuntos;
            rptAdjuntos.DataBind();
            CargarAcciones(fila);
            CargarResultado(fila, estado);
        }

        private void CargarBandeja(int prospectoId = 0, bool potencial = false, int oportunidadId = 0)
        {
            pnlBandeja.Visible = true;
            lnkBandeja.Visible = prospectoId > 0;
            int pagina = Math.Min(IdRuta("pagina"), int.MaxValue / 25 - 1);
            var solicitudes = servicio.ListarSolicitudes(pagina, prospectoId, potencial, oportunidadId);
            string filtro = prospectoId > 0 ? "&" + (potencial ? "potencial" : "prospecto") + "=" + prospectoId : string.Empty;
            if (oportunidadId > 0)
                filtro += "&oportunidad=" + oportunidadId;
            lnkAnterior.Visible = pagina > 0;
            lnkAnterior.NavigateUrl = Ruta("pagina", pagina - 1) + filtro;
            lnkSiguiente.Visible = solicitudes.Rows.Count > 25;
            lnkSiguiente.NavigateUrl = Ruta("pagina", pagina + 1) + filtro;
            if (lnkSiguiente.Visible) solicitudes.Rows.RemoveAt(25);
            lblVacia.Visible = solicitudes.Rows.Count == 0;
            rptSolicitudes.Visible = !lblVacia.Visible;
            rptSolicitudes.DataSource = solicitudes;
            rptSolicitudes.DataBind();
        }

        private void CargarAcciones(DataRow fila)
        {
            string estado = (string)fila["Estado"];
            int asignado = fila["AnalistaId"] == DBNull.Value ? 0 : (int)fila["AnalistaId"];
            if (!EsRentaSolicitud && servicio.PuedeAsignar(estado))
            {
                pnlAsignacion.Visible = true;
                ddlAnalista.DataSource = servicio.ListarAnalistas();
                ddlAnalista.DataValueField = "usu_secuencial";
                ddlAnalista.DataTextField = "usu_nombre";
                ddlAnalista.DataBind();
                ddlAnalista.Items.Insert(0, new System.Web.UI.WebControls.ListItem("Seleccione", ""));
                string seleccion = asignado.ToString(CultureInfo.InvariantCulture);
                if (ddlAnalista.Items.FindByValue(seleccion) != null) ddlAnalista.SelectedValue = seleccion;
                btnTomar.Visible = asignado != usuarioId;
            }
            bool puedeRegistrar = servicio.EsAnalista && estado == "ASIGNADO" && asignado == usuarioId;
            pnlRegistroResultado.Visible = puedeRegistrar && !EsRentaSolicitud;
            pnlAccesoSri.Visible = pnlRegistroResultado.Visible && ConexionSeguraSri && (bool)fila["TieneSri"];
        }

        private void CargarResultado(DataRow fila, string estado)
        {
            bool revisionAnterior = estado == "PENDIENTE" || estado == "ASIGNADO";
            pnlResultado.Visible = fila["Observaciones"] != DBNull.Value;
            if (!pnlResultado.Visible) return;

            if (revisionAnterior) litTituloResultado.Text = "Información solicitada en la revisión anterior";
            litObservaciones.Text = Convert.ToString(fila["Observaciones"]);
            btnMarcarLeido.Visible = VerAviso(fila["ResultadoPendienteLectura"]);
            pnlEstimacion.Visible = estado == "FAVORABLE";
            ConfigurarContinuacionComercial(estado);
            if (!pnlEstimacion.Visible) return;

            litValor.Text = "USD " + ((decimal)fila["Valor"]).ToString("N2", CultureInfo.CurrentCulture);
            litPeriodo.Text = ((DateTime)fila["PeriodoInicial"]).ToString("MM/yyyy", CultureInfo.InvariantCulture)
                + " a " + ((DateTime)fila["PeriodoFinal"]).ToString("MM/yyyy", CultureInfo.InvariantCulture);
        }

        private void ConfigurarContinuacionComercial(string estado)
        {
            if (btnCrearClienteContinuar == null) return;
            btnCrearClienteContinuar.Visible = false;
            if (estado != "FAVORABLE" || !servicio.PuedeSolicitar)
                return;

            var cont = servicio.ObtenerDatosContinuacion(IdRuta("solicitud"));
            if (cont == null || (cont.EsClientePotencial && cont.OportunidadId <= 0))
                return;

            btnCrearClienteContinuar.Visible = true;
            if (cont.ClienteId > 0 && cont.ClienteFormal)
                btnCrearClienteContinuar.Text = "Continuar a venta";
            else if (cont.ClienteId > 0)
                btnCrearClienteContinuar.Text = "Completar cliente y continuar";
            else
                btnCrearClienteContinuar.Text = "Crear cliente y continuar";
        }

        protected void CrearClienteContinuar_Click(object sender, EventArgs e)
        {
            try
            {
                int id = IdRuta("solicitud");
                var cont = servicio.ObtenerDatosContinuacion(id);
                if (cont == null)
                    throw new InvalidOperationException("El preanálisis no está disponible para continuar.");

                string modoVenta = cont.EsServicioDevolucion ? "DEVOLUCIONES" : "VENTA";
                if (cont.ClienteId > 0 && cont.ClienteFormal)
                {
                    int oportunidadId = cont.OportunidadId > 0 ? servicio.PrepararOportunidadParaConversion(id, cont.ClienteId) : 0;
                    string urlVenta = "~/GestionTributaria/GTVENTAS.aspx?modo=" + modoVenta + "&idCli=" + cont.ClienteId + "&preanalisisId=" + id;
                    if (oportunidadId > 0) urlVenta += "&oportunidadId=" + oportunidadId;
                    Redirigir(ResolveUrl(urlVenta));
                    return;
                }

                int opId = cont.OportunidadId > 0 ? servicio.PrepararOportunidadParaConversion(id) : 0;
                string urlCliente = "~/Mantenimientos/Clientes.aspx?destino=" + modoVenta + "&preanalisisId=" + id;
                if (opId > 0) urlCliente += "&oportunidadId=" + opId;
                if (cont.ClienteId > 0) urlCliente += "&nhcl=" + cont.ClienteId;
                Redirigir(ResolveUrl(urlCliente));
            }
            catch (InvalidOperationException ex)
            {
                Mensaje(ex.Message, true);
            }
        }

        protected void GuardarResultado_Click(object sender, EventArgs e)
        {
            try
            {
                int id = IdRuta("solicitud");
                decimal valor;
                decimal? importe = decimal.TryParse(txtValor.Text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor)
                    ? (decimal?)valor : null;
                DateTime? inicio = LeerPeriodo(txtInicio.Text);
                DateTime? fin = LeerPeriodo(txtFin.Text);
                servicio.RegistrarResultado(id, ddlResultado.SelectedValue, importe, inicio, fin, txtObservaciones.Text, VersionActual);
                Redirigir(servicio.EsCoordinador || ddlResultado.SelectedValue != "INCOMPLETO"
                    ? Ruta("solicitud", id) : ResolveUrl("~/GestionTributaria/PreanalisisIvaProspectos.aspx"));
            }
            catch (InvalidOperationException ex) { Mensaje(ex.Message, true); }
        }

        protected void MarcarLeido_Click(object sender, EventArgs e)
        {
            try
            {
                int id = IdRuta("solicitud");
                servicio.MarcarResultadoLeido(id, VersionActual);
                Redirigir(Ruta("solicitud", id));
            }
            catch (InvalidOperationException ex) { Mensaje(ex.Message, true); }
        }

        private void ConfigurarPeriodosRentaEnvio(int servicioId, System.Collections.Generic.List<int> seleccionados)
        {
            if (pnlRentaPeriodosEnvio == null || cblRentaPeriodosEnvio == null) return;
            bool esRenta = OrdenesDevolucionesService.EsReclamoRentaId(servicioId);
            pnlRentaPeriodosEnvio.Visible = esRenta;
            if (!esRenta) return;

            cblRentaPeriodosEnvio.Items.Clear();
            foreach (int anio in ReclamoRentaPeriodosService.ObtenerAniosDisponibles())
            {
                string s = anio.ToString(CultureInfo.InvariantCulture);
                cblRentaPeriodosEnvio.Items.Add(new System.Web.UI.WebControls.ListItem(s, s)
                {
                    Selected = seleccionados != null && seleccionados.Contains(anio)
                });
            }
        }

        private System.Collections.Generic.List<int> LeerPeriodosRentaEnvio()
        {
            var raw = new System.Collections.Generic.List<int>();
            if (cblRentaPeriodosEnvio != null)
            {
                foreach (System.Web.UI.WebControls.ListItem item in cblRentaPeriodosEnvio.Items)
                {
                    if (item.Selected && int.TryParse(item.Value, out int anio))
                        raw.Add(anio);
                }
            }
            return raw;
        }

        protected bool EsRentaSolicitud
        {
            get { return OrdenesDevolucionesService.EsReclamoRentaId(Convert.ToInt32(ViewState["ServicioPrincipalId"])); }
        }

        private static DateTime? LeerPeriodo(string texto)
        {
            DateTime fecha;
            return DateTime.TryParseExact(texto, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha)
                ? (DateTime?)fecha : null;
        }

        protected void Asignar_Click(object sender, EventArgs e)
        {
            int analista;
            if (!int.TryParse(ddlAnalista.SelectedValue, out analista))
            {
                Mensaje("Seleccione un analista.", true);
                return;
            }
            Asignar(analista);
        }

        protected void Tomar_Click(object sender, EventArgs e) { Asignar(usuarioId); }

        private void Asignar(int analista)
        {
            try
            {
                int id = IdRuta("solicitud");
                servicio.Asignar(id, analista, VersionActual);
                Redirigir(Ruta("solicitud", id));
            }
            catch (InvalidOperationException ex) { Mensaje(ex.Message, true); }
        }

        protected void VerSri_Click(object sender, EventArgs e)
        {
            try
            {
                if (!ConexionSeguraSri)
                    throw new InvalidOperationException("Abra el CRM mediante HTTPS para consultar las credenciales del SRI.");
                servicio.ConsultarAccesoSri(IdRuta("solicitud"), out string usuario, out string clave);
                litUsuarioSri.Text = usuario;
                litClaveSri.Text = clave;
                pnlDatosSri.Visible = true;
            }
            catch (InvalidOperationException ex) { Mensaje(ex.Message, true); }
        }

        protected static string EtiquetaTipo(object tipo) { return Convert.ToString(tipo) == "NATURAL" ? "Persona natural" : "Empresa"; }
        protected bool VerAviso(object pendiente) { return servicio.PuedeSolicitar && (bool)pendiente; }

        private byte[] VersionActual { get { return ViewState["VersionSolicitud"] as byte[]; } }

        private void Descargar(int archivo, bool vistaPrevia)
        {
            DataRow fila = PrimeraFila(servicio.DescargarAdjunto(archivo));
            descargar = true;
            Response.Clear();
            string nombreOriginal = Convert.ToString(fila["Nombre"]);
            bool inline = vistaPrevia && EsPrevisualizable(nombreOriginal);
            Response.ContentType = inline ? ObtenerContentType(nombreOriginal) : "application/octet-stream";
            string nombre = Uri.EscapeDataString(nombreOriginal).Replace("'", "%27");
            Response.AddHeader("Content-Disposition", (inline ? "inline" : "attachment") + "; filename*=UTF-8''" + nombre);
            Response.BinaryWrite((byte[])fila["Contenido"]);
            Context.ApplicationInstance.CompleteRequest();
        }

        public static bool EsPrevisualizable(object nombreObj)
        {
            string ext = System.IO.Path.GetExtension(Convert.ToString(nombreObj)).ToLowerInvariant();
            return ext == ".pdf" || ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".xml" || ext == ".csv";
        }

        private static string ObtenerContentType(string nombre)
        {
            switch (System.IO.Path.GetExtension(nombre).ToLowerInvariant())
            {
                case ".pdf": return "application/pdf";
                case ".png": return "image/png";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".xml": return "application/xml; charset=utf-8";
                case ".csv": return "text/csv; charset=utf-8";
                default: return "application/octet-stream";
            }
        }

        protected override void Render(HtmlTextWriter writer)
        {
            if (!descargar) base.Render(writer);
        }

        protected string Ruta(string parametro, object id)
        {
            return ResolveUrl("~/GestionTributaria/PreanalisisIvaProspectos.aspx") + "?" + parametro + "=" + Convert.ToInt32(id);
        }

        private void Redirigir(string ruta)
        {
            Response.Redirect(ruta, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private int IdRuta(string nombre)
        {
            int id;
            return int.TryParse(Request.QueryString[nombre], out id) && id > 0 ? id : 0;
        }

        private static DataRow PrimeraFila(DataTable tabla)
        {
            if (tabla.Rows.Count == 0) throw new HttpException(404, "Registro no disponible.");
            return tabla.Rows[0];
        }

        protected static string Identificacion(object ruc, object nombre)
        {
            string identificacion = Convert.ToString(ruc);
            return string.IsNullOrWhiteSpace(identificacion) ? Convert.ToString(nombre) : identificacion + " · " + Convert.ToString(nombre);
        }

        protected static string EtiquetaEstado(object valor)
        {
            switch (Convert.ToString(valor))
            {
                case "PENDIENTE": return "Pendiente de asignación";
                case "ASIGNADO": return "En análisis";
                case "INCOMPLETO": return "Información incompleta";
                case "FAVORABLE": return "Preanálisis favorable";
                case "SIN_CREDITO": return "Sin crédito tributario identificado";
                default: return string.Empty;
            }
        }

        private void Mensaje(string texto, bool error)
        {
            lblMensaje.Text = HttpUtility.HtmlEncode(texto);
            lblMensaje.CssClass = error ? "pa-message pa-message-error" : "pa-message";
            lblMensaje.Visible = true;
        }
    }
}
