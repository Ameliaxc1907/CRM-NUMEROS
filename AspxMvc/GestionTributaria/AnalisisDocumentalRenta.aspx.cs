using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class AnalisisDocumentalRenta : Page
    {
        private int UsuarioId
        {
            get { return int.TryParse(Convert.ToString(Session["userId"]), out int uid) ? uid : 0; }
        }

        protected override void OnInit(EventArgs e)
        {
            if (Session != null) ViewStateUserKey = Session.SessionID + ":" + UsuarioId;
            base.OnInit(e);
            if (Page != null && Page.Form != null)
                Page.Form.Enctype = "multipart/form-data";
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (UsuarioId <= 0)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (string.Equals(Request.QueryString["origen"]?.Trim(), AnalisisDocumentalRentaService.OrigenPreanalisis, StringComparison.OrdinalIgnoreCase)
                || ViewState["PreanalisisId"] is int)
            {
                if (!OrdenesDevolucionesGestionService.EsModuloAnalisis(Convert.ToString(Session["modulo"])))
                {
                    if (IsPostBack)
                        throw new HttpException(403, "El análisis documental de esta solicitud se consulta desde Análisis.");

                    int.TryParse(Request.QueryString["id"], out int solicitudId);
                    Response.Redirect(ResolveUrl("~/GestionTributaria/PreanalisisIvaProspectos.aspx?solicitud=" + solicitudId + "&ficha=1"), false);
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.Cache.SetNoStore();
            }

            var sm = ScriptManager.GetCurrent(Page);
            if (sm != null)
            {
                if (btnGuardarBorradorPre != null) sm.RegisterPostBackControl(btnGuardarBorradorPre);
                if (btnEnviarPreanalisis != null) sm.RegisterPostBackControl(btnEnviarPreanalisis);
                if (btnGuardarResultadoOportunidad != null) sm.RegisterPostBackControl(btnGuardarResultadoOportunidad);
                sm.RegisterPostBackControl(btnAsignarOportunidad);
                sm.RegisterPostBackControl(btnTomarOportunidad);
                sm.RegisterPostBackControl(btnVerSriOportunidad);
            }

            if (!IsPostBack)
                InicializarDesdeBackend(UsuarioId);
        }

        private void InicializarDesdeBackend(int usuarioId)
        {
            string origen = (Request.QueryString["origen"] ?? string.Empty).Trim().ToUpperInvariant();
            int id = int.TryParse(Request.QueryString["id"], out int idVal) ? idVal : 0;
            string modulo = Convert.ToString(Session["modulo"]);

            if (id <= 0 || (origen != AnalisisDocumentalRentaService.OrigenOrden && origen != AnalisisDocumentalRentaService.OrigenPreanalisis))
            {
                MostrarError("Solicitud no válida o parámetro de origen incompleto.", "~/GestionTributaria/ordenesdevoluciones.aspx");
                return;
            }

            try
            {
                if (origen == AnalisisDocumentalRentaService.OrigenOrden)
                    CargarDesdeOrden(id, usuarioId, modulo);
                else
                    CargarDesdePreanalisis(id, usuarioId);
            }
            catch (Exception ex)
            {
                string retornoDefault = origen == AnalisisDocumentalRentaService.OrigenPreanalisis
                    ? "~/GestionTributaria/PreanalisisIvaProspectos.aspx?solicitud=" + id + "&ficha=1"
                    : "~/GestionTributaria/ordenesdevoluciones.aspx?tab=analisis";
                MostrarError(ex.Message, retornoDefault);
            }
        }

        private void CargarDesdeOrden(int ordenId, int usuarioId, string modulo)
        {
            int perfil = OrdenesDevolucionesGestionService.Perfil(usuarioId);
            if (!OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "ANALISIS")
                && !OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "COMERCIAL")
                && !OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "COBRANZA"))
            {
                throw new InvalidOperationException("No tiene permisos para consultar el análisis documental de esta orden.");
            }

            int ventaId = 0, servicioId = 0;
            decimal? valorComercial = null, valorRecuperable = null;
            string ruc = string.Empty, razonSocial = string.Empty, proceso = string.Empty;
            string estadoOrden = string.Empty, analistaNombre = string.Empty, etapa = string.Empty;
            string telefono = string.Empty, correo = string.Empty, obs = string.Empty, evidencia = string.Empty;
            DateTime? fechaDesde = null, fechaHasta = null;

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            using (var cmd = new SqlCommand(@"
                SELECT TOP (1)
                    od.VentaId,
                    ISNULL(cs.idServicio, 0) AS ServicioId,
                    ISNULL(cs.proceso, '') AS Proceso,
                    cs.valorReclamo,
                    COALESCE(od.ValorRecuperable, od.ValorSaldoFavorEstimado) AS ValorRec,
                    ISNULL(c.numeroIdentificacion, '') AS Ruc,
                    ISNULL(c.nombreRazonSocial, '') AS RazonSocial,
                    ISNULL(c.celular, '') AS Telefono,
                    ISNULL(c.correo, '') AS Correo,
                    ISNULL(od.Estado, '') AS EstadoOrden,
                    ISNULL(g.Etapa, '') AS Etapa,
                    ISNULL(g.Observaciones, '') AS Observaciones,
                    ISNULL(g.Evidencia, '') AS Evidencia,
                    ISNULL(u.usu_nombre, '') AS AnalistaNombre,
                    od.FechaDesde,
                    od.FechaHasta
                FROM dbo.GTORDENESDEVOLUCIONES od WITH (NOLOCK)
                INNER JOIN dbo.GTCLIENTESSERVICIOS cs WITH (NOLOCK) ON cs.sec = od.VentaId
                LEFT JOIN dbo.CLIENTES c WITH (NOLOCK) ON c.codCliente = cs.idCliente
                LEFT JOIN dbo.GTOrdenDevolucionGestion g WITH (NOLOCK) ON g.OrdenId = od.Id
                LEFT JOIN dbo.Usuario u WITH (NOLOCK) ON u.usu_secuencial = COALESCE(g.ResponsableAnalisisId, od.ActualizadoPor)
                WHERE od.Id = @ordenId", cn))
            {
                cmd.Parameters.Add("@ordenId", SqlDbType.Int).Value = ordenId;
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read())
                        throw new InvalidOperationException("No se encontró la orden de devolución #" + ordenId + ".");
                    ventaId = rd.GetInt32(0);
                    servicioId = rd.GetInt32(1);
                    proceso = rd.GetString(2).Trim();
                    valorComercial = rd.IsDBNull(3) ? (decimal?)null : rd.GetDecimal(3);
                    valorRecuperable = rd.IsDBNull(4) ? (decimal?)null : rd.GetDecimal(4);
                    ruc = rd.GetString(5).Trim();
                    razonSocial = rd.GetString(6).Trim();
                    telefono = rd.GetString(7).Trim();
                    correo = rd.GetString(8).Trim();
                    estadoOrden = rd.GetString(9).Trim();
                    etapa = rd.GetString(10).Trim();
                    obs = rd.GetString(11).Trim();
                    evidencia = rd.GetString(12).Trim();
                    analistaNombre = rd.GetString(13).Trim();
                    fechaDesde = rd.IsDBNull(14) ? (DateTime?)null : rd.GetDateTime(14);
                    fechaHasta = rd.IsDBNull(15) ? (DateTime?)null : rd.GetDateTime(15);
                }
            }

            if (!OrdenesDevolucionesService.EsReclamoRentaId(servicioId))
                throw new InvalidOperationException("El análisis de Renta aplica únicamente a Reclamo de Renta Empresas (68) o Naturales (69).");

            bool esEmpresas = servicioId == OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId;
            litTituloPagina.Text = esEmpresas ? "Preanálisis de Reclamo de Renta Empresas" : "Preanálisis de Reclamo de Renta Naturales";

            var periodos = ReclamoRentaPeriodosService.ObtenerPeriodosVenta(ventaId);
            string bandeja = (Request.QueryString["bandeja"] ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(bandeja))
            {
                bandeja = (etapa == "EN_ANALISIS" || string.IsNullOrEmpty(etapa))
                    ? "ANALISIS"
                    : ((etapa == "ORDENES_ACEPTADAS" || etapa == "EN_SEGUIMIENTO") ? "ACEPTADAS" : "DEVUELTAS");
            }
            string areaQuery = (Request.QueryString["area"] ?? string.Empty).Trim().ToUpperInvariant();

            bool esAnalisis = OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "ANALISIS");
            bool esComercial = OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "COMERCIAL");
            bool esCobranza = OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "COBRANZA");
            if (bandeja == "ANALISIS" && !esAnalisis)
                throw new InvalidOperationException("No tiene permisos para acceder a la bandeja de Análisis.");

            string areaConsulta;
            if (areaQuery == "COMERCIAL")
            {
                if (!esComercial) throw new InvalidOperationException("No tiene permisos para consultar órdenes de Comercial.");
                areaConsulta = "COMERCIAL";
            }
            else if (areaQuery == "COBRANZA")
            {
                if (!esCobranza) throw new InvalidOperationException("No tiene permisos para consultar órdenes de Cobranza.");
                areaConsulta = "COBRANZA";
            }
            else if (areaQuery == "ANALISIS")
            {
                if (!esAnalisis) throw new InvalidOperationException("No tiene permisos para consultar órdenes de Análisis.");
                areaConsulta = "ANALISIS";
            }
            else if ((bandeja == "DEVUELTAS" || bandeja == "ACEPTADAS") && esComercial)
            {
                areaConsulta = "COMERCIAL";
            }
            else if (esAnalisis)
            {
                areaConsulta = "ANALISIS";
            }
            else if (esComercial)
            {
                areaConsulta = "COMERCIAL";
            }
            else
            {
                areaConsulta = "COBRANZA";
            }

            bool esModuloAnalisis = OrdenesDevolucionesGestionService.EsModuloAnalisis(modulo) || esAnalisis;
            bool esModoConsultaExterna = areaConsulta == "COMERCIAL" || areaConsulta == "COBRANZA" || bandeja == "DEVUELTAS" || bandeja == "ACEPTADAS";
            bool puedePreparar = !esModoConsultaExterna && esModuloAnalisis && bandeja == "ANALISIS" && (etapa == "EN_ANALISIS" || string.IsNullOrEmpty(etapa));

            ViewState["OrigenTipo"] = AnalisisDocumentalRentaService.OrigenOrden;
            ViewState["OrdenId"] = ordenId;
            ViewState["VentaId"] = ventaId;
            ViewState["ServicioId"] = servicioId;
            ViewState["Bandeja"] = bandeja;
            ViewState["Ruc"] = ruc;
            ViewState["RazonSocial"] = razonSocial;
            ViewState["PeriodosTexto"] = string.Join(",", periodos);

            string urlRetorno = bandeja == "DEVUELTAS"
                ? "~/GestionTributaria/OrdenesDevueltas.aspx?venta=" + ventaId
                : (bandeja == "ACEPTADAS"
                    ? "~/GestionTributaria/ordenesdevoluciones.aspx?tab=aceptadas&venta=" + ventaId
                    : "~/GestionTributaria/ordenesdevoluciones.aspx?tab=analisis");

            hlRegresarSolicitud.NavigateUrl = ResolveUrl(urlRetorno);
            if (string.IsNullOrWhiteSpace(analistaNombre))
                analistaNombre = Convert.ToString(Session["userName"] ?? Session["nombreUsuario"] ?? string.Empty);

            litOrigenResumen.Text = string.Format(CultureInfo.InvariantCulture,
                "Proceso {0} · Orden #{1} · Estado: {2} · Analista: {3}",
                string.IsNullOrEmpty(proceso) ? "N/D" : proceso, ordenId, estadoOrden, analistaNombre);

            pnlInfoOrdenCompleta.Visible = true;
            litContribuyente.Text = string.IsNullOrWhiteSpace(razonSocial) ? "N/D" : razonSocial;
            litRucInfo.Text = string.IsNullOrWhiteSpace(ruc) ? "N/D" : ruc;
            litProcesoInfo.Text = (string.IsNullOrEmpty(proceso) ? "N/D" : proceso) + " (Orden #" + ordenId + ")";
            string rangoFechas = fechaDesde.HasValue && fechaHasta.HasValue
                ? fechaDesde.Value.ToString("dd/MM/yyyy") + " a " + fechaHasta.Value.ToString("dd/MM/yyyy")
                : string.Empty;
            litPeriodosInfo.Text = (periodos.Count > 0 ? string.Join(", ", periodos) : "Sin definir")
                + (string.IsNullOrEmpty(rangoFechas) ? "" : " (" + rangoFechas + ")");
            litServicioInfo.Text = esEmpresas ? "RECLAMO DE RENTA EMPRESAS (68)" : "RECLAMO DE RENTA NATURALES (69)";
            litResponsableInfo.Text = analistaNombre;
            litContactoInfo.Text = (string.IsNullOrWhiteSpace(telefono) ? "Sin teléfono" : telefono)
                + (string.IsNullOrWhiteSpace(correo) ? "" : " · " + correo);

            var inv = CultureInfo.CurrentCulture;
            litValorComercial.Text = valorComercial.HasValue ? "USD " + valorComercial.Value.ToString("N2", inv) : "USD 0,00";
            litValorRecuperable.Text = valorRecuperable.HasValue ? "USD " + valorRecuperable.Value.ToString("N2", inv) : "Pendiente";
            litValorDiferencia.Text = valorRecuperable.HasValue
                ? "USD " + ((valorComercial ?? 0m) - valorRecuperable.Value).ToString("N2", inv)
                : "-";

            if (puedePreparar)
            {
                pnlDestinoPre.Visible = true;
                litDestinoPre.Text = OrdenesDevolucionesGestionService.ResolverDestinoPreanalisis(ventaId).EtiquetaDestino;
            }
            hlMovimientos.Visible = true;
            hlMovimientos.NavigateUrl = ResolveUrl("~/GestionTributaria/HistorialDevueltas.aspx?venta=" + ventaId);

            pnlPrepararPreanalisisOrden.Visible = puedePreparar;
            if (puedePreparar)
            {
                txtValorRecuperablePre.Text = valorRecuperable.HasValue ? valorRecuperable.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;
                txtObservacionPre.Text = obs;
                hlEvidenciaPre.Visible = !string.IsNullOrWhiteSpace(evidencia);
                if (hlEvidenciaPre.Visible) hlEvidenciaPre.NavigateUrl = ResolveUrl(evidencia);
            }

            pnlHistorialOrden.Visible = true;
            if (bandeja != "ANALISIS" && areaConsulta == "ANALISIS" && esComercial)
                areaConsulta = "COMERCIAL";
            gvHistorialOrden.DataSource = OrdenesDevolucionesGestionService.Historial(ventaId, areaConsulta, usuarioId, bandeja);
            gvHistorialOrden.DataBind();

            if (ProcesarDescargaDirecta(AnalisisDocumentalRentaService.OrigenOrden, ordenId, servicioId, ruc, razonSocial, periodos, analistaNombre, !puedePreparar))
                return;
            ucAnalisisRenta.Cargar(
                AnalisisDocumentalRentaService.OrigenOrden,
                ordenId,
                servicioId,
                ruc,
                razonSocial,
                periodos,
                !puedePreparar,
                analistaNombre);
        }

        private void CargarDesdePreanalisis(int preanalisisId, int usuarioId)
        {
            var servicio = new PreanalisisIvaProspectoService(usuarioId);
            if (!servicio.PuedeVerAnalisisRenta(Convert.ToString(Session["modulo"])))
                throw new InvalidOperationException("No tiene permisos para consultar el análisis documental de esta solicitud.");

            DataTable tabla = servicio.ObtenerSolicitud(preanalisisId);
            if (tabla == null || tabla.Rows.Count == 0)
                throw new InvalidOperationException("No se encontró la solicitud de preanálisis #" + preanalisisId + " o no tiene permisos para consultarla.");

            DataRow fila = tabla.Rows[0];
            int servicioId = Convert.ToInt32(fila["ServicioPrincipalId"]);
            if (!OrdenesDevolucionesService.EsReclamoRentaId(servicioId))
                throw new InvalidOperationException("El análisis de Renta aplica únicamente a Reclamo de Renta Empresas (68) o Naturales (69).");

            bool esEmpresas = servicioId == OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId;
            litTituloPagina.Text = esEmpresas ? "Preanálisis de Reclamo de Renta Empresas" : "Preanálisis de Reclamo de Renta Naturales";

            string estado = Convert.ToString(fila["Estado"]);
            int asignado = fila["AnalistaId"] == DBNull.Value ? 0 : Convert.ToInt32(fila["AnalistaId"]);
            bool puedeEditar = servicio.EsAnalista && estado == "ASIGNADO" && asignado == usuarioId;
            string analistaNombre = Convert.ToString(fila["Analista"]);
            if (string.IsNullOrWhiteSpace(analistaNombre))
                analistaNombre = "Por asignar";

            var periodos = ReclamoRentaPeriodosService.ObtenerPeriodosPreanalisis(preanalisisId);
            string ruc = Convert.ToString(fila["ruc"]).Trim();
            string nombre = Convert.ToString(fila["nombre"]).Trim();
            decimal? valorEst = fila["Valor"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(fila["Valor"]);
            string obs = fila["Observaciones"] == DBNull.Value ? string.Empty : Convert.ToString(fila["Observaciones"]);
            string oportunidad = fila["OportunidadId"] == DBNull.Value ? string.Empty : " · Oportunidad #" + fila["OportunidadId"];
            string telefono = Convert.ToString(fila["Telefono"]);
            string correo = Convert.ToString(fila["Correo"]);
            decimal? valorComercial = fila.Field<decimal?>("ValorEstimado");
            string moneda = Convert.ToString(fila["Moneda"]);

            ViewState["OrigenTipo"] = AnalisisDocumentalRentaService.OrigenPreanalisis;
            ViewState["PreanalisisId"] = preanalisisId;
            ViewState["VersionSolicitud"] = fila["VersionFila"];

            hlRegresarSolicitud.NavigateUrl = ResolveUrl("~/GestionTributaria/PreanalisisIvaProspectos.aspx?solicitud=" + preanalisisId + "&ficha=1");
            hlRegresarSolicitud.Text = "← Ver ficha de solicitud";
            litOrigenResumen.Text = string.Format(CultureInfo.InvariantCulture,
                "Solicitud #{0}{1} · Estado: {2} · Analista: {3}", preanalisisId, oportunidad, estado, analistaNombre);

            pnlInfoOrdenCompleta.Visible = true;
            litContribuyente.Text = string.IsNullOrWhiteSpace(nombre) ? "N/D" : nombre;
            litRucInfo.Text = string.IsNullOrWhiteSpace(ruc) ? "Pendiente" : ruc;
            litProcesoInfo.Text = "Preanálisis #" + preanalisisId + oportunidad;
            litPeriodosInfo.Text = periodos.Count > 0 ? string.Join(", ", periodos) : "Sin definir";
            litServicioInfo.Text = esEmpresas ? "RECLAMO DE RENTA EMPRESAS (68)" : "RECLAMO DE RENTA NATURALES (69)";
            litResponsableInfo.Text = analistaNombre;
            litContactoInfo.Text = (string.IsNullOrWhiteSpace(telefono) ? "Sin teléfono" : telefono)
                + (string.IsNullOrWhiteSpace(correo) ? "" : " · " + correo);
            var cultura = CultureInfo.CurrentCulture;
            litValorComercial.Text = valorComercial.HasValue ? moneda + " " + valorComercial.Value.ToString("N2", cultura) : "N/D";
            litValorRecuperable.Text = valorEst.HasValue ? "USD " + valorEst.Value.ToString("N2", cultura) : "Pendiente";
            litValorDiferencia.Text = valorComercial.HasValue && valorEst.HasValue && moneda == "USD"
                ? "USD " + (valorComercial.Value - valorEst.Value).ToString("N2", cultura)
                : "-";

            pnlResultadoPreanalisisOportunidad.Visible = puedeEditar;
            if (puedeEditar)
            {
                if (valorEst.HasValue)
                    txtValorPreOportunidad.Text = valorEst.Value.ToString("0.00", CultureInfo.InvariantCulture);
                txtObsPreOportunidad.Text = obs;
            }

            ViewState["Ruc"] = ruc;
            ViewState["RazonSocial"] = nombre;
            ViewState["ServicioId"] = servicioId;
            ViewState["PeriodosTexto"] = string.Join(",", periodos);
            if (ProcesarDescargaDirecta(AnalisisDocumentalRentaService.OrigenPreanalisis, preanalisisId, servicioId, ruc, nombre, periodos, analistaNombre, !puedeEditar))
                return;

            CargarAccesoSriOportunidad((bool)fila["TieneSri"], estado, puedeEditar);
            if (servicio.PuedeAsignar(estado))
                CargarAsignacionOportunidad(servicio, asignado);
            var adjuntos = servicio.ListarAdjuntos(preanalisisId);
            pnlAdjuntosOportunidad.Visible = adjuntos.Rows.Count > 0;
            rptAdjuntosOportunidad.DataSource = adjuntos;
            rptAdjuntosOportunidad.DataBind();

            ucAnalisisRenta.Cargar(
                AnalisisDocumentalRentaService.OrigenPreanalisis,
                preanalisisId,
                servicioId,
                ruc,
                nombre,
                periodos,
                !puedeEditar,
                analistaNombre);
        }

        private void CargarAsignacionOportunidad(PreanalisisIvaProspectoService servicio, int asignado)
        {
            pnlAsignacionOportunidad.Visible = true;
            ddlAnalistaOportunidad.DataSource = servicio.ListarAnalistas();
            ddlAnalistaOportunidad.DataBind();
            string seleccion = asignado.ToString(CultureInfo.InvariantCulture);
            if (ddlAnalistaOportunidad.Items.FindByValue(seleccion) != null)
                ddlAnalistaOportunidad.SelectedValue = seleccion;
            btnTomarOportunidad.Visible = asignado != UsuarioId;
        }

        protected void btnAsignarOportunidad_Click(object sender, EventArgs e)
        {
            int.TryParse(ddlAnalistaOportunidad.SelectedValue, out int analistaId);
            AsignarOportunidad(analistaId);
        }

        protected void btnTomarOportunidad_Click(object sender, EventArgs e)
        {
            AsignarOportunidad(UsuarioId);
        }

        private void AsignarOportunidad(int analistaId)
        {
            try
            {
                if (analistaId <= 0)
                    throw new InvalidOperationException("Seleccione un analista.");
                if (!(ViewState["PreanalisisId"] is int solicitudId))
                    throw new InvalidOperationException("No se identificó la solicitud de preanálisis.");

                var servicio = new PreanalisisIvaProspectoService(UsuarioId);
                servicio.Asignar(solicitudId, analistaId, ViewState["VersionSolicitud"] as byte[]);
                Response.Redirect(ResolveUrl("~/GestionTributaria/AnalisisDocumentalRenta.aspx?origen="
                    + AnalisisDocumentalRentaService.OrigenPreanalisis + "&id=" + solicitudId), false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (InvalidOperationException ex)
            {
                pnlErrorAcceso.Visible = true;
                litErrorAcceso.Text = ex.Message;
            }
        }

        private void CargarAccesoSriOportunidad(bool tieneSri, string estado, bool puedeEditar)
        {
            pnlSriOportunidad.Visible = true;

            bool conexionSegura = PreanalisisIvaProspectoService.ConexionSeguraSri(Request);
            btnVerSriOportunidad.Visible = tieneSri && puedeEditar && conexionSegura;

            if (!tieneSri)
                litEstadoSriOportunidad.Text = "La solicitud no tiene credenciales del SRI registradas.";
            else if (estado == "PENDIENTE")
                litEstadoSriOportunidad.Text = "Credenciales recibidas. El coordinador de Análisis debe asignar la solicitud para que el analista pueda consultarlas.";
            else if (estado != "ASIGNADO")
                litEstadoSriOportunidad.Text = "Credenciales recibidas. Están disponibles durante la revisión de una solicitud asignada.";
            else if (!puedeEditar)
                litEstadoSriOportunidad.Text = "Credenciales recibidas. Solo el analista asignado puede consultarlas.";
            else if (!conexionSegura)
                litEstadoSriOportunidad.Text = "Credenciales recibidas. Abra el CRM mediante HTTPS para consultarlas.";
            else
                litEstadoSriOportunidad.Text = "Credenciales recibidas.";
        }

        protected void btnVerSriOportunidad_Click(object sender, EventArgs e)
        {
            try
            {
                if (!PreanalisisIvaProspectoService.ConexionSeguraSri(Request))
                    throw new InvalidOperationException("Abra el CRM mediante HTTPS para consultar las credenciales del SRI.");
                if (!(ViewState["PreanalisisId"] is int solicitudId))
                    throw new InvalidOperationException("No se identificó la solicitud de preanálisis.");

                var servicio = new PreanalisisIvaProspectoService(UsuarioId);
                servicio.ConsultarAccesoSri(solicitudId, out string usuario, out string clave);
                litUsuarioSriOportunidad.Text = usuario;
                litClaveSriOportunidad.Text = clave;
                pnlDatosSriOportunidad.Visible = true;
            }
            catch (InvalidOperationException ex)
            {
                pnlErrorAcceso.Visible = true;
                litErrorAcceso.Text = ex.Message;
            }
        }

        private bool ProcesarDescargaDirecta(
            string origenTipo,
            int origenId,
            int servicioId,
            string ruc,
            string razonSocial,
            System.Collections.Generic.List<int> periodos,
            string analistaNombre,
            bool soloLectura)
        {
            if (int.TryParse(Request.QueryString["verDoc"], out int docId) && docId > 0)
            {
                if (!AnalisisDocumentalRentaService.DocumentoPerteneceAOrigen(docId, origenTipo, origenId))
                    throw new InvalidOperationException("El documento solicitado no pertenece a esta solicitud.");
                byte[] pdfDoc = AnalisisDocumentalRentaService.ObtenerContenidoPdfDocumento(docId, out string nombre);
                if (pdfDoc == null || pdfDoc.Length == 0)
                    throw new InvalidOperationException("No se encontró el archivo PDF solicitado.");
                EnviarPdfRespuesta(pdfDoc, "inline; filename=\"" + (nombre ?? "declaracion.pdf").Replace("\"", "") + "\"");
                return true;
            }

            if (string.Equals(Request.QueryString["descargarWord"], "1", StringComparison.Ordinal))
            {
                var inf = RentaInformeDiagnosticoWordService.ObtenerInformeParaConsulta(origenTipo, origenId, soloLectura);
                if (inf == null || inf.Contenido == null || inf.Contenido.Length == 0)
                    throw new InvalidOperationException(soloLectura
                        ? "Todavía no se ha generado o enviado un Informe de Diagnóstico Word para esta solicitud."
                        : "Primero genere el Informe de Diagnóstico Word.");

                if (!soloLectura)
                {
                    inf = RentaInformeDiagnosticoWordService.AsegurarPlantillaEnBorradorGenerado(
                        inf, ruc, razonSocial, periodos, UsuarioId, analistaNombre);
                }

                Response.Clear();
                Response.ClearHeaders();
                Response.ClearContent();
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.Cache.SetNoStore();
                Response.ContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                Response.AddHeader("Content-Disposition", "attachment; filename=\"" + (inf.NombreArchivo ?? "Informe_Diagnostico.docx").Replace("\"", "") + "\"");
                Response.BinaryWrite(inf.Contenido);
                Response.Flush();
                Context.ApplicationInstance.CompleteRequest();
                return true;
            }

            if (string.Equals(Request.QueryString["exportarPdf"], "1", StringComparison.Ordinal))
            {
                var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(origenTipo, origenId, periodos, servicioId);
                string srvDesc = servicioId == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId
                    ? "RECLAMO DE RENTA NATURALES"
                    : "RECLAMO DE RENTA EMPRESAS";
                byte[] pdfAnalisis = AnalisisDocumentalRentaPdfService.GenerarPdf(
                    matriz, ruc, razonSocial, srvDesc, analistaNombre);
                AnalisisDocumentalRentaService.RegistrarGeneracionPdf(origenTipo, origenId, UsuarioId, analistaNombre);
                EnviarPdfRespuesta(pdfAnalisis, "attachment; filename=Analisis_Renta_" + origenTipo + "_" + origenId + ".pdf");
                return true;
            }

            return false;
        }

        private void EnviarPdfRespuesta(byte[] pdf, string contentDisposition)
        {
            Response.Clear();
            Response.ClearHeaders();
            Response.ClearContent();
            Response.ContentType = "application/pdf";
            Response.AddHeader("Content-Disposition", contentDisposition);
            Response.BinaryWrite(pdf);
            Response.Flush();
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void btnGuardarBorradorPre_Click(object sender, EventArgs e)
        {
            ProcesarPreanalisisOrden(false);
        }

        protected void btnEnviarPreanalisis_Click(object sender, EventArgs e)
        {
            ProcesarPreanalisisOrden(true);
        }

        private void ProcesarPreanalisisOrden(bool enviar)
        {
            string rutaNueva = null;
            try
            {
                if (!(ViewState["VentaId"] is int ventaId) || ventaId <= 0)
                    throw new InvalidOperationException("No se identificó la venta asociada a la orden.");

                decimal importe = OrdenesDevolucionesGestionService.Importe(txtValorRecuperablePre.Text, true);
                if (enviar && importe <= 0m)
                    throw new InvalidOperationException("Ingrese un valor recuperable estimado mayor a cero antes de enviar el preanálisis.");

                string evidencia = SubirEvidencia(out rutaNueva);
                InformeDiagnosticoAlmacenadoDto informeWord = null;
                if (enviar && ViewState["OrdenId"] is int ordenIdEnvio)
                {
                    informeWord = RentaInformeDiagnosticoWordService.ObtenerInformeActivo(AnalisisDocumentalRentaService.OrigenOrden, ordenIdEnvio);
                    informeWord = RentaInformeDiagnosticoWordService.AsegurarPlantillaEnBorradorGenerado(
                        informeWord,
                        Convert.ToString(ViewState["Ruc"]),
                        Convert.ToString(ViewState["RazonSocial"]),
                        ReclamoRentaPeriodosService.ParsearAnios(Convert.ToString(ViewState["PeriodosTexto"])),
                        UsuarioId,
                        Convert.ToString(Session["userName"] ?? Session["nombreUsuario"] ?? string.Empty));
                    if (informeWord != null && informeWord.Contenido != null && informeWord.Contenido.Length > 0 && string.IsNullOrEmpty(evidencia))
                    {
                        string nombreWord = string.Format(CultureInfo.InvariantCulture, "InformeDiagnostico_Orden_{0}_v{1}.docx", ordenIdEnvio, informeWord.Version);
                        int cliWord = AspxMvc.Clases.OneDriveStorageService.ResolverClientePorVenta(ventaId);
                        evidencia = cliWord > 0
                            ? AspxMvc.Clases.OneDriveStorageService.SubirBytesCliente(cliWord, "RENTA", nombreWord, informeWord.Contenido)
                            : AspxMvc.Clases.OneDriveStorageService.SubirBytesSinCliente("RENTA", "INFORMES", nombreWord, informeWord.Contenido);
                        rutaNueva = null;
                    }
                }

                OrdenesDevolucionesGestionService.GuardarPreanalisis(
                    ventaId, importe, txtObservacionPre.Text, evidencia, UsuarioId,
                    enviar ? "AUTO" : null, null, null, null, null);

                if (enviar && informeWord != null)
                {
                    RentaInformeDiagnosticoWordService.MarcarEnviadoComercial(
                        informeWord.Id, UsuarioId, Convert.ToString(Session["userName"] ?? Session["nombreUsuario"] ?? string.Empty));
                    if (ViewState["OrdenId"] is int ordenIdCli360)
                    {
                        RentaInformeDiagnosticoWordService.RegistrarEnCliente360PorOrden(
                            ordenIdCli360, ventaId, informeWord.Id, UsuarioId, Server.MapPath("~/"));
                    }
                }

                if (enviar)
                {
                    var destinoInfo = OrdenesDevolucionesGestionService.ResolverDestinoPreanalisis(ventaId);
                    Session["od_mensaje"] = "Preanálisis completado. La venta se dirigió a " + destinoInfo.EtiquetaDestino + ".";
                    Response.Redirect("~/GestionTributaria/ordenesdevoluciones.aspx?tab=analisis", false);
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }

                pnlMensajeOk.Visible = true;
                litMensajeOk.Text = "Borrador de preanálisis guardado correctamente.";
                if (ViewState["OrdenId"] is int ordenId)
                    CargarDesdeOrden(ordenId, UsuarioId, Convert.ToString(Session["modulo"]));
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(rutaNueva) && File.Exists(rutaNueva))
                {
                    try { File.Delete(rutaNueva); } catch { }
                }
                pnlErrorAcceso.Visible = true;
                litErrorAcceso.Text = ex.Message;
            }
        }

        protected void btnGuardarResultadoOportunidad_Click(object sender, EventArgs e)
        {
            try
            {
                if (!(ViewState["PreanalisisId"] is int preId) || preId <= 0)
                    throw new InvalidOperationException("No se identificó la solicitud de preanálisis.");

                var servicio = new PreanalisisIvaProspectoService(UsuarioId);
                decimal? importe = decimal.TryParse((txtValorPreOportunidad.Text ?? string.Empty).Trim().Replace(",", "."),
                    NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal val)
                    ? (decimal?)decimal.Round(val, 2) : null;

                DateTime? inicio = null, fin = null;
                if (ddlResultadoPre.SelectedValue == "FAVORABLE")
                {
                    var periodos = ReclamoRentaPeriodosService.ObtenerPeriodosPreanalisis(preId);
                    if (periodos.Count > 0)
                    {
                        inicio = new DateTime(periodos[0], 1, 1);
                        fin = new DateTime(periodos[periodos.Count - 1], 12, 1);
                    }
                }

                var informeWord = RentaInformeDiagnosticoWordService.ObtenerInformeActivo(AnalisisDocumentalRentaService.OrigenPreanalisis, preId);
                informeWord = RentaInformeDiagnosticoWordService.AsegurarPlantillaEnBorradorGenerado(
                    informeWord,
                    Convert.ToString(ViewState["Ruc"]),
                    Convert.ToString(ViewState["RazonSocial"]),
                    ReclamoRentaPeriodosService.ParsearAnios(Convert.ToString(ViewState["PeriodosTexto"])),
                    UsuarioId,
                    Convert.ToString(Session["userName"] ?? Session["nombreUsuario"] ?? string.Empty));
                if (informeWord != null && informeWord.Contenido != null && informeWord.Contenido.Length > 0)
                {
                    byte[] hashBytes;
                    using (var sha = System.Security.Cryptography.SHA256.Create())
                        hashBytes = sha.ComputeHash(informeWord.Contenido);

                    using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
                    {
                        cn.Open();
                        using (var cmdAdj = new SqlCommand(@"
                            INSERT dbo.PreanalisisIvaProspectoAdjunto (SolicitudId, Declaracion, Nombre, Huella, Contenido)
                            SELECT @sol, 0, @nom, @hue, @cont
                            WHERE NOT EXISTS (SELECT 1 FROM dbo.PreanalisisIvaProspectoAdjunto
                                              WHERE SolicitudId = @sol AND Declaracion = 0 AND Huella = @hue);", cn))
                        {
                            cmdAdj.Parameters.Add("@sol", SqlDbType.Int).Value = preId;
                            cmdAdj.Parameters.Add("@nom", SqlDbType.NVarChar, 180).Value = informeWord.NombreArchivo ?? ("Informe_Diagnostico_" + preId + ".docx");
                            cmdAdj.Parameters.Add("@hue", SqlDbType.Binary, 32).Value = hashBytes;
                            cmdAdj.Parameters.Add("@cont", SqlDbType.VarBinary, -1).Value = informeWord.Contenido;
                            cmdAdj.ExecuteNonQuery();
                        }
                    }
                    RentaInformeDiagnosticoWordService.MarcarEnviadoComercial(
                        informeWord.Id, UsuarioId, Convert.ToString(Session["userName"] ?? Session["nombreUsuario"] ?? string.Empty));
                }

                servicio.RegistrarResultado(preId, ddlResultadoPre.SelectedValue, importe, inicio, fin,
                    txtObsPreOportunidad.Text, ViewState["VersionSolicitud"] as byte[]);

                Session["od_mensaje"] = "Resultado de preanálisis registrado y notificado a Comercial.";
                Response.Redirect("~/GestionTributaria/PreanalisisIvaProspectos.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                pnlErrorAcceso.Visible = true;
                litErrorAcceso.Text = ex.Message;
            }
        }

        private string SubirEvidencia(out string ruta)
        {
            ruta = null;
            if (fuEvidenciaPre == null || !fuEvidenciaPre.HasFile) return null;
            if (fuEvidenciaPre.PostedFile.ContentLength > 4 * 1024 * 1024)
                throw new InvalidOperationException("La evidencia admite hasta 4 MB.");
            string extension = Path.GetExtension(fuEvidenciaPre.FileName).ToLowerInvariant();
            byte[] bytes = fuEvidenciaPre.FileBytes;
            bool valido = extension == ".pdf" ? bytes.Length >= 5 && Encoding.ASCII.GetString(bytes, 0, 5) == "%PDF-"
                : extension == ".png" ? bytes.Length >= 8 && bytes.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
                : (extension == ".jpg" || extension == ".jpeg") && bytes.Length >= 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255;
            if (!valido) throw new InvalidOperationException("Adjunte un PDF, PNG o JPG válido.");
            string nombre = Guid.NewGuid().ToString("N") + extension;
            int cliEv = 0;
            if (ViewState["VentaId"] is int vidEv && vidEv > 0) cliEv = AspxMvc.Clases.OneDriveStorageService.ResolverClientePorVenta(vidEv);
            else if (ViewState["OrdenId"] is int oidEv && oidEv > 0) cliEv = AspxMvc.Clases.OneDriveStorageService.ResolverClientePorOrden(oidEv);
            ruta = null;
            return cliEv > 0
                ? AspxMvc.Clases.OneDriveStorageService.SubirBytesCliente(cliEv, "RENTA", nombre, bytes)
                : AspxMvc.Clases.OneDriveStorageService.SubirBytesSinCliente("RENTA", "EVIDENCIAS", nombre, bytes);
        }

        private void MostrarError(string mensaje, string retornoUrl)
        {
            pnlErrorAcceso.Visible = true;
            pnlInfoOrdenCompleta.Visible = false;
            pnlPrepararPreanalisisOrden.Visible = false;
            pnlResultadoPreanalisisOportunidad.Visible = false;
            pnlHistorialOrden.Visible = false;
            litErrorAcceso.Text = mensaje;
            hlRegresarSolicitud.NavigateUrl = ResolveUrl(retornoUrl);
            ucAnalisisRenta.Ocultar();
        }
    }
}
