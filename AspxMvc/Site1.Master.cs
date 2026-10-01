using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc
{
    public partial class Site1 : System.Web.UI.MasterPage
    {
        private void AsegurarTituloPagina()
        {
            if (string.IsNullOrWhiteSpace(Page.Title))
                Page.Title = "Números Asesores";
        }

        private string ObtenerModuloActual()
        {
            string ruta = Convert.ToString(Request.AppRelativeCurrentExecutionFilePath ?? string.Empty).ToUpperInvariant();
            if (ruta == "~/PRINCIPALCONFIGURACION.ASPX")
                return "CONFIG";

            if (ruta.StartsWith("~/PAGINASUSUARIOS/") && !ruta.Contains("INGRESOSISTEMA"))
                return "CONFIG";

            return Convert.ToString(Session["modulo"] ?? "Panel");
        }

        protected string GetUserDisplayName()
        {
            return Convert.ToString(Session["userName"] ?? Session["userId"] ?? "Usuario");
        }

        protected string GetModuleDisplayName()
        {
            string modulo = ObtenerModuloActual();
            switch (modulo.ToUpperInvariant())
            {
                case "COMERCIAL": return "Comercial";
                case "EXPERTICIA": return "SERVICIO AL CLIENTE";
                case "ANALISIS": return "Analisis";
                case "CONTABILIDAD": return "Contabilidad";
                case "ADMINISTRATIVO": return "Administrativo";
                case "COBRANZA": return "Cobranza";
                case "LEGAL": return "Legal";
                case "CONFIG": return "Configuracion";
                case "ADMINISRTADOR": return "Administrador";
                default: return modulo;
            }
        }

        protected string GetPortalHomeUrl()
        {
            string tipo = Convert.ToString(Session["tipouser"]);
            return tipo == "1" ? "~/Home/Index" : "~/Comercial/Index";
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            AsegurarTituloPagina();

            if (Session["userName"] == null)
            {
                try
                {
                    Response.Redirect("../PaginasUsuarios/IngresoSistema.aspx");
                }
                catch
                {


                }

                return;
            }

            if (Page.IsPostBack == false)
            {
                try
                {
                    if (Session["tipouser"].ToString() == "1")
                        cargaMenuTodos();
                    else
                        cargaMenu();
                    RepararEnlacesComerciales();
                    ConfigurarDashboardServicioCliente();
                    CompletarMenuCobranza();
                    NormalizarMenuLateral();
                    LimitarMenuFlujoAnalisis();
                    OcultarCierreDiaCobranza();
                    PrepararMenuLateral(RadMenu1.Items, 0);
                    
                    if (ObtenerModuloActual().ToUpperInvariant().Contains("COMERCIAL"))
                    {
                        MostrarAlertasCRM();
                    }

                    string url = (string)Session["url"];
                    RadMenuItem item = RadMenu1.FindItemByUrl(url);

                    //if (item.NavigateUrl != null)
                    //{
                    //    item.HighlightPath();
                    //    //item.ForeColor = Drawing.Color.FromArgb(0, 92, 142, 86)
                    //}
                    //lblSucursal.Text = (string)Session["Sucursal"];
                }
                catch
                {


                }

            }
        }

        private void MostrarTramitesDevueltos()
        {
            litTramitesDevueltos.Text = string.Empty;
            string modulo = ObtenerModuloActual().ToUpperInvariant();
            int estado;
            string bandeja;
            string area;
            if (modulo.Contains("ANALISIS"))
            {
                estado = 6;
                bandeja = string.Empty;
                area = "a Análisis para revisión";
            }
            else if (modulo.Contains("EXPERTICIA"))
            {
                estado = 3;
                bandeja = "SERVICIO_CLIENTE";
                area = "a Servicio al Cliente";
            }
            else if (modulo.Contains("COMERCIAL"))
            {
                estado = 7;
                bandeja = "COMERCIAL";
                area = "a Comercial";
            }
            else
                return;

            int usuario;
            int perfil;
            if (!int.TryParse(Convert.ToString(Session["userId"]), out usuario) || usuario <= 0
                || !int.TryParse(Convert.ToString(Session["tipouser"]), out perfil))
                return;

            try
            {
                const string consulta = @"
                    SELECT COUNT(*), MIN(S.sec)
                    FROM GTCLIENTESSERVICIOS S
                    WHERE S.estadoProceso = @Estado
                      AND UPPER(LTRIM(RTRIM(ISNULL(S.estado, '')))) = 'PROCESADO'
                      AND ISNULL(S.estadoEliminado, 'NO') <> 'SI'
                      AND EXISTS (
                          SELECT 1 FROM GTFLUJOESTADO F
                          WHERE F.idServicioFlujo = S.sec
                            AND ISNULL(F.origen, 'FLUJO') = 'FLUJO'
                            AND F.estado = 'PENDIENTE'
                            AND ISNULL(F.atendido, 0) = 0
                            AND (@Global = 1 OR F.idReceptor = @Usuario)
                      )";
                string conexion = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                int cantidad;
                int primerCaso;
                using (SqlConnection conn = new SqlConnection(conexion))
                using (SqlCommand cmd = new SqlCommand(consulta, conn))
                {
                    cmd.Parameters.Add("@Estado", SqlDbType.Int).Value = estado;
                    cmd.Parameters.Add("@Usuario", SqlDbType.Int).Value = usuario;
                    cmd.Parameters.Add("@Global", SqlDbType.Bit).Value = perfil == 1 || perfil == 7 || perfil == 13;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read()) return;
                        cantidad = reader.GetInt32(0);
                        primerCaso = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                    }
                }
                if (cantidad == 0) return;

                string ruta = "~/GestionTributaria/PrincipalFlujo.aspx?devueltos=1"
                    + (bandeja.Length > 0 ? "&gestiones=" + bandeja : string.Empty)
                    + (cantidad == 1 && primerCaso > 0 ? "&servicio=" + primerCaso : string.Empty);
                string rutaUrl = HttpUtility.HtmlAttributeEncode(ResolveUrl(ruta));
                string cantidadTexto = cantidad == 1 ? "1 gestión retornada" : cantidad + " gestiones retornadas";

                string pathCompleto = string.Concat(
                    Convert.ToString(Request.AppRelativeCurrentExecutionFilePath ?? string.Empty), " ",
                    Convert.ToString(Request.CurrentExecutionFilePath ?? string.Empty), " ",
                    Convert.ToString(Request.FilePath ?? string.Empty), " ",
                    Request.Url != null ? Request.Url.AbsolutePath : string.Empty
                ).ToUpperInvariant();

                bool esPaginaFlujo = pathCompleto.Contains("PRINCIPALFLUJO");
                bool yaEnBandeja = false;
                if (esPaginaFlujo)
                {
                    string gestionesSolicitada = Convert.ToString(Request.QueryString["gestiones"] ?? string.Empty).Trim().ToUpperInvariant();
                    if (bandeja.Length > 0)
                    {
                        yaEnBandeja = string.Equals(gestionesSolicitada, bandeja, StringComparison.OrdinalIgnoreCase);
                    }
                    else
                    {
                        yaEnBandeja = string.IsNullOrEmpty(gestionesSolicitada);
                    }
                }

                // 1. Banner superior de alta visibilidad (persistente y llamativo)
                string accionBanner = string.Empty;
                bool yaFiltradoDevueltos = esPaginaFlujo && yaEnBandeja && string.Equals(Request.QueryString["devueltos"], "1", StringComparison.OrdinalIgnoreCase);

                if (!yaFiltradoDevueltos)
                {
                    accionBanner = "<a class='crm-return-alert__action' href='" + rutaUrl + "' onclick='return crmTomarCasoDevuelto(\"" + HttpUtility.JavaScriptStringEncode(ResolveUrl(ruta)) + "\");'>"
                        + "<span>" + (yaEnBandeja ? "Ver solo los devueltos &rarr;" : "Gestionar ahora &rarr;") + "</span>"
                        + "</a>";
                }
                else
                {
                    string rutaTodos = "~/GestionTributaria/PrincipalFlujo.aspx"
                        + (bandeja.Length > 0 ? "?gestiones=" + bandeja : string.Empty);
                    accionBanner = "<a class='crm-return-alert__action' href='" + HttpUtility.HtmlAttributeEncode(ResolveUrl(rutaTodos)) + "'>"
                        + "<span>Ver todos los casos &rarr;</span>"
                        + "</a>";
                }

                string bannerHtml = "<div class='crm-return-alert' role='alert'>"
                    + "<div class='crm-return-alert__content'>"
                    + "<span class='crm-return-beacon' aria-hidden='true'></span>"
                    + "<span><span class='crm-return-alert__badge'>URGENTE</span>"
                    + "<strong>Trámite devuelto pendiente:</strong> " + cantidadTexto + " " + area
                    + ". Este aviso permanecerá activo hasta que se gestione.</span>"
                    + "</div>"
                    + accionBanner
                    + "</div>";

                // 2. Notificación emergente invasiva (Modal prioritario) si no está aún en la bandeja
                string modalHtml = string.Empty;
                if (!yaEnBandeja)
                {
                    modalHtml = "<div id='crmReturnModal' class='crm-return-modal-overlay' role='dialog' aria-modal='true' aria-labelledby='crmReturnModalTitle' style='display:none;'>"
                        + "<div class='crm-return-modal-card'>"
                        + "<div class='crm-return-modal-header'>"
                        + "<div class='crm-return-modal-badge'>"
                        + "<span class='crm-return-beacon' style='width:8px;height:8px;display:inline-block;'></span>"
                        + "<span>ACCIÓN INMEDIATA REQUERIDA</span>"
                        + "</div>"
                        + "<h2 id='crmReturnModalTitle' class='crm-return-modal-title'>Trámite Devuelto Pendiente</h2>"
                        + "</div>"
                        + "<div class='crm-return-modal-body'>"
                        + "<div class='crm-return-modal-banner'>"
                        + "<div class='crm-return-modal-icon'>"
                        + "<svg viewBox='0 0 24 24' width='24' height='24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'>"
                        + "<path d='M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z'></path>"
                        + "<line x1='12' y1='9' x2='12' y2='13'></line>"
                        + "<line x1='12' y1='17' x2='12.01' y2='17'></line>"
                        + "</svg>"
                        + "</div>"
                        + "<div>"
                        + "<div class='crm-return-modal-text-lead'>" + cantidadTexto + " " + area + "</div>"
                        + "<p class='crm-return-modal-text-desc'>Este caso fue retornado y requiere atención prioritaria antes de continuar con la operación habitual.</p>"
                        + "</div>"
                        + "</div>"
                        + "<p class='crm-return-modal-guidance'>Por política de tiempos y calidad de atención, las gestiones devueltas deben atenderse con máxima urgencia para no retrasar el flujo del cliente.</p>"
                        + "</div>"
                        + "<div class='crm-return-modal-footer'>"
                        + "<a href='" + rutaUrl + "' class='crm-return-btn-manage' onclick='return crmTomarCasoDevuelto(\"" + HttpUtility.JavaScriptStringEncode(ResolveUrl(ruta)) + "\");'>"
                        + "<svg viewBox='0 0 24 24' width='16' height='16' fill='none' stroke='currentColor' stroke-width='2.5' stroke-linecap='round' stroke-linejoin='round'><path d='M13 2L3 14h9l-1 8 10-12h-9l1-8z'></path></svg>"
                        + "<span>Tomar y gestionar caso ahora</span>"
                        + "</a>"
                        + "<a href='javascript:void(0);' role='button' class='crm-return-btn-dismiss' onclick='crmCerrarAvisoDevuelto(); return false;'>Continuar en esta pantalla y recordar luego</a>"
                        + "</div>"
                        + "</div>"
                        + "</div>";
                }

                litTramitesDevueltos.Text = bannerHtml + modalHtml;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("No se pudo consultar trámites devueltos: " + ex.Message);
            }
        }

        private void MostrarAlertasFirmaElectronica()
        {
            litAlertasFirmaElectronica.Text = string.Empty;
            if (!ObtenerModuloActual().ToUpperInvariant().Contains("EXPERTICIA"))
                return;

            try
            {
                string conexion = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                int ventaId;
                int diasRestantes;
                int totalAlertas;
                string cliente;
                DateTime fechaVencimiento;

                using (SqlConnection conn = new SqlConnection(conexion))
                {
                    conn.Open();
                    using (SqlCommand verificar = new SqlCommand(
                        "SELECT CASE WHEN COL_LENGTH('dbo.FacturacionElectronicaGestion', 'FechaAlerta') IS NULL THEN 0 ELSE 1 END", conn))
                    {
                        if (Convert.ToInt32(verificar.ExecuteScalar()) == 0)
                            return;
                    }

                    const string consulta = @"
                        WITH FirmasCliente AS
                        (
                            SELECT G.IdGestion, G.VentaId, V.idCliente, C.nombreRazonSocial AS Cliente,
                                   G.FechaVencimiento, G.FechaAlerta,
                                   ROW_NUMBER() OVER
                                   (
                                       PARTITION BY V.idCliente
                                       ORDER BY G.FechaFinalizacion DESC, G.IdGestion DESC
                                   ) AS OrdenCliente
                              FROM dbo.FacturacionElectronicaGestion G
                              INNER JOIN GTCLIENTESSERVICIOS V ON V.sec = G.VentaId
                              INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                              INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                             WHERE S.descripcion COLLATE Latin1_General_CI_AI = 'FIRMA ELECTRONICA'
                               AND G.Estado = 'FINALIZADA'
                               AND V.estadoProceso = 1
                               AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
                               AND G.FechaVencimiento IS NOT NULL
                               AND G.FechaAlerta IS NOT NULL
                        ),
                        AlertasActivas AS
                        (
                            SELECT IdGestion, VentaId, idCliente, Cliente, FechaVencimiento, FechaAlerta,
                                   DATEDIFF(DAY, CONVERT(date, GETDATE()), FechaVencimiento) AS DiasRestantes
                              FROM FirmasCliente
                             WHERE OrdenCliente = 1
                               AND FechaAlerta <= CONVERT(date, GETDATE())
                        )
                        SELECT TOP (1) VentaId, idCliente, Cliente, FechaVencimiento, DiasRestantes,
                               COUNT(*) OVER() AS TotalAlertas
                          FROM AlertasActivas
                         ORDER BY FechaVencimiento, IdGestion;";

                    using (SqlCommand cmd = new SqlCommand(consulta, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                            return;

                        ventaId = Convert.ToInt32(reader["VentaId"]);
                        cliente = Convert.ToString(reader["Cliente"]);
                        fechaVencimiento = Convert.ToDateTime(reader["FechaVencimiento"]);
                        diasRestantes = Convert.ToInt32(reader["DiasRestantes"]);
                        totalAlertas = Convert.ToInt32(reader["TotalAlertas"]);
                    }
                }

                bool vencida = diasRestantes <= 0;
                string titulo = vencida ? "FIRMA ELECTRÓNICA VENCIDA" : "FIRMA ELECTRÓNICA PRÓXIMA A VENCER";
                string distintivo = vencida ? "VENCIDA" : "PRÓXIMA A VENCER";
                string clienteHtml = HttpUtility.HtmlEncode(cliente);
                string fechaHtml = fechaVencimiento.ToString("dd/MM/yyyy");
                string cantidadHtml = totalAlertas > 1
                    ? " Hay " + totalAlertas + " alertas de firma electrónica activas."
                    : string.Empty;
                string ruta = ResolveUrl("~/GestionTributaria/firmaelectronica.aspx?alertas=1");
                string rutaHtml = HttpUtility.HtmlAttributeEncode(ruta);
                string rutaJs = HttpUtility.JavaScriptStringEncode(ruta);

                string bannerHtml = "<div class='crm-return-alert crm-signature-alert' role='alert'>"
                    + "<div class='crm-return-alert__content'>"
                    + "<span class='crm-return-beacon' aria-hidden='true'></span>"
                    + "<span><span class='crm-return-alert__badge'>" + distintivo + "</span>"
                    + "<strong>" + titulo + ":</strong> " + clienteHtml
                    + ". Vencimiento: " + fechaHtml + ". Días restantes: " + diasRestantes + "."
                    + cantidadHtml + "</span></div>"
                    + "<a class='crm-return-alert__action' href='" + rutaHtml
                    + "' onclick='crmCerrarAvisoFirmaElectronica();'>Gestionar alerta &rarr;</a>"
                    + "</div>";

                string modalHtml = "<div id='crmSignatureModal' class='crm-return-modal-overlay' role='dialog' aria-modal='true' "
                    + "aria-labelledby='crmSignatureModalTitle' data-alert-key='" + ventaId + "' style='display:none;'>"
                    + "<div class='crm-return-modal-card'>"
                    + "<div class='crm-return-modal-header'>"
                    + "<div class='crm-return-modal-badge'><span class='crm-return-beacon' style='width:8px;height:8px;display:inline-block;'></span>"
                    + "<span>ALERTA DE VENCIMIENTO</span></div>"
                    + "<h2 id='crmSignatureModalTitle' class='crm-return-modal-title'>" + titulo + "</h2>"
                    + "</div>"
                    + "<div class='crm-return-modal-body'>"
                    + "<div class='crm-return-modal-banner'><div class='crm-return-modal-icon'>"
                    + "<svg viewBox='0 0 24 24' width='24' height='24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'>"
                    + "<circle cx='12' cy='12' r='9'></circle><path d='M12 7v5l3 2'></path></svg>"
                    + "</div><div>"
                    + "<div class='crm-return-modal-text-lead'>Cliente: " + clienteHtml + "</div>"
                    + "<p class='crm-return-modal-text-desc'>Vencimiento: " + fechaHtml
                    + " &middot; Días restantes: " + diasRestantes + "</p>"
                    + "</div></div>"
                    + "<p class='crm-return-modal-guidance'>La firma electrónica de este cliente está próxima a vencer.</p>"
                    + "</div>"
                    + "<div class='crm-return-modal-footer'>"
                    + "<a href='" + rutaHtml + "' class='crm-return-btn-manage' "
                    + "onclick='return crmGestionarAlertaFirmaElectronica(\"" + rutaJs + "\");'>"
                    + "<span>Gestionar alerta de firma electrónica</span></a>"
                    + "<a href='javascript:void(0);' role='button' class='crm-return-btn-dismiss' "
                    + "onclick='crmCerrarAvisoFirmaElectronica(); return false;'>Continuar en esta pantalla y recordar luego</a>"
                    + "</div></div></div>";

                litAlertasFirmaElectronica.Text = bannerHtml + modalHtml;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("No se pudo consultar alertas de firma electrónica: " + ex.Message);
            }
        }

        protected override void OnPreRender(EventArgs e)
        {
            // MENUACCESO puede volver a enlazar el menú después de Page_Load.
            // Se elimina al final del ciclo para que "Cierre del día" no pueda mostrarse.
            OcultarCierreDiaCobranza();
            MostrarTramitesDevueltos();
            MostrarAlertasFirmaElectronica();
            base.OnPreRender(e);
        }

        private void MostrarAlertasCRM()
        {
            try
            {
                int pendingCalls = 0;
                string connString = System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                using (System.Data.SqlClient.SqlConnection conn = new System.Data.SqlClient.SqlConnection(connString))
                {
                    string sql = "SELECT COUNT(1) FROM GTSUPERINTENDENCIACLIENTES WHERE CrmEstado = 'CONTACTAR_LUEGO' AND CAST(CrmFechaProximaLlamada AS DATE) <= CAST(GETDATE() AS DATE)";
                    using (System.Data.SqlClient.SqlCommand cmd = new System.Data.SqlClient.SqlCommand(sql, conn))
                    {
                        conn.Open();
                        pendingCalls = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
                
                if (pendingCalls > 0)
                {
                    litAlertasCRM.Text = $@"
                        <div style='background-color:#fee2e2; border-left:4px solid #ef4444; color:#b91c1c; padding:10px 15px; margin:15px; border-radius:4px; display:flex; justify-content:space-between; align-items:center;'>
                            <div><strong>Atención!</strong> Tienes {pendingCalls} prospectos reagendados pendientes de llamar hoy.</div>
                            <a href='/GestionTributaria/CrmProspectos.aspx?filtro=reagendadas' style='background:#ef4444; color:white; padding:5px 12px; text-decoration:none; border-radius:4px; font-size:13px; font-weight:bold;'>Ver Llamadas</a>
                        </div>";
                }
            }
            catch { }
        }

        private void cargaMenu()
        {
            EnlazarMenu(ObtenerMenuUsuario());
        }
        private void cargaMenuTodos()
        {
            EnlazarMenu(ObtenerMenuAdministrador());
        }

        private void EnlazarMenu(DataTable menu)
        {
            if (string.Equals(Convert.ToString(Session["tipouser"]), "1", StringComparison.Ordinal))
                menu = FiltrarMenuPorModulo(menu);
            RadMenu1.DataTextField = "descripcion";
            RadMenu1.DataFieldID = "id";
            RadMenu1.DataFieldParentID = "padre";
            RadMenu1.DataNavigateUrlField = "url";
            RadMenu1.DataSource = menu;
            RadMenu1.DataBind();
        }

        private DataTable FiltrarMenuPorModulo(DataTable menu)
        {
            if (menu == null || menu.Rows.Count == 0)
                return menu;

            string modulo = ObtenerModuloActual().Trim().ToUpperInvariant();
            HashSet<string> rutasPermitidas = null;

            if (modulo == "ANALISIS")
            {
                rutasPermitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "gestiontributaria/principalflujo.aspx",
                    "gestiontributaria/oportunidadtramite.aspx",
                    "gestiontributaria/tramitesanalisis.aspx",
                    "gestiontributaria/seguimiento.aspx",
                    "gestiontributaria/ordenesdevoluciones.aspx",
                    "gestiontributaria/xperticia360.aspx"
                };
            }
            else if (modulo == "COMERCIAL")
            {
                rutasPermitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "gestiontributaria/gtventas.aspx",
                    "gestiontributaria/gtventasedicion.aspx",
                    "gestiontributaria/ventasconsultas.aspx",
                    "gestiontributaria/ventadevoluciones.aspx",
                    "gestiontributaria/gtventas.aspx?modo=devoluciones",
                    "gestiontributaria/principalflujo.aspx?gestiones=asignada",
                    "mantenimientos/clientes.aspx",
                    "gestiontributaria/gtclientesedicion.aspx",
                    "gestiontributaria/clientesreporte.aspx",
                    "gestiontributaria/gtventas.aspx?modo=cotizacion",
                    "gestiontributaria/repositoriocotizaciones.aspx",
                    "gestiontributaria/iniciocoordinador.aspx",
                    "gestiontributaria/crmprospectos.aspx",
                    "gestiontributaria/oportunidades.aspx",
                    "gestiontributaria/oportunidades.aspx?vista=crear",
                    "mantenimientos/servicioscliente.aspx?op=nuevo",
                    "mantenimientos/servicioscliente.aspx?op=consultas",
                    "gestiontributaria/xperticia360.aspx"
                };
            }
            else if (modulo == "EXPERTICIA")
            {
                rutasPermitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "gestiontributaria/inicioserviciocliente.aspx",
                    "gestiontributaria/facturacionelectronica.aspx",
                    "gestiontributaria/firmaelectronica.aspx",
                    "gestiontributaria/principalflujo.aspx?gestiones=asignada",
                    "gestiontributaria/servicioclientecrm.aspx",
                    "gestiontributaria/xperticia360.aspx"
                };
            }
            else if (modulo == "COBRANZA")
            {
                rutasPermitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "principal.aspx",
                    "gestiontributaria/cobranza/gestioncartera.aspx",
                    "gestiontributaria/cobranza/promesaspago.aspx",
                    "gestiontributaria/cobranza/acuerdospago.aspx",
                    "gestiontributaria/cobranza/recordatorios.aspx",
                    "gestiontributaria/cobranza/estadocuenta.aspx",
                    "gestiontributaria/cobranza/kpiscobranza.aspx",
                    "gestiontributaria/cobranza/bitacoracobranza.aspx",
                    "gestiontributaria/cobranza/registropago.aspx",
                    "gestiontributaria/cobranza/asignacionpagos.aspx",
                    "gestiontributaria/cobranza/reportescobranza.aspx",
                    "gestiontributaria/cobranza/resumenpagos.aspx",
                    "gestiontributaria/xperticia360.aspx"
                };
            }

            if (rutasPermitidas == null)
                return menu;

            HashSet<string> idsPermitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow fila in menu.Rows)
            {
                string descripcion = Convert.ToString(fila["descripcion"]).Trim();
                bool esSeguimientoClienteRedundante = modulo == "EXPERTICIA"
                    && string.Equals(descripcion, "SEGUIMIENTO CLIENTES", StringComparison.OrdinalIgnoreCase);
                if (!esSeguimientoClienteRedundante
                    && rutasPermitidas.Contains(NormalizarRutaMenu(Convert.ToString(fila["url"]))))
                    idsPermitidos.Add(Convert.ToString(fila["id"]));
            }

            bool agregoPadre;
            do
            {
                agregoPadre = false;
                foreach (DataRow fila in menu.Rows)
                {
                    string id = Convert.ToString(fila["id"]);
                    if (!idsPermitidos.Contains(id))
                        continue;

                    string padre = Convert.ToString(fila["padre"]).Trim();
                    if (padre.Length > 0 && idsPermitidos.Add(padre))
                        agregoPadre = true;
                }
            }
            while (agregoPadre);

            DataTable filtrado = menu.Clone();
            foreach (DataRow fila in menu.Rows)
            {
                if (idsPermitidos.Contains(Convert.ToString(fila["id"])))
                    filtrado.ImportRow(fila);
            }
            return filtrado;
        }

        private static string NormalizarRutaMenu(string ruta)
        {
            ruta = (ruta ?? string.Empty).Trim().Replace('\\', '/');
            while (ruta.StartsWith("~/", StringComparison.Ordinal) || ruta.StartsWith("/", StringComparison.Ordinal))
                ruta = ruta.StartsWith("~/", StringComparison.Ordinal) ? ruta.Substring(2) : ruta.Substring(1);
            return ruta.ToLowerInvariant();
        }

        private string ObtenerClaveMenu()
        {
            return "MenuLateralV2|" + Convert.ToString(Session["tipouser"]) + "|" + Convert.ToString(Session["userId"]) + "|" + ObtenerModuloActual();
        }

        private DataTable ObtenerMenuUsuario()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string userId = Convert.ToString(Session["userId"] ?? "0");
            string tipoUser = Convert.ToString(Session["tipouser"] ?? "0");
            string consulta = @";WITH Configuracion AS (
                SELECT CASE WHEN EXISTS (
                    SELECT 1 FROM MENUACCESO WHERE mac_idUser = " + userId + @"
                ) THEN 1 ELSE 0 END AS TienePermisosUsuario
            ),
            MenuDirecto AS (
                SELECT M.id, M.padre, M.descripcion, M.url
                FROM MENU M
                LEFT JOIN MENUACCESO A ON A.mac_idmenu = M.id AND A.mac_idUser = " + userId + @"
                LEFT JOIN PERFILES P ON P.idMenu = M.id AND P.idPerfil = " + tipoUser + @"
                CROSS JOIN Configuracion C
                WHERE (C.TienePermisosUsuario = 1 AND A.mac_idmenu IS NOT NULL)
                   OR (C.TienePermisosUsuario = 0 AND P.idMenu IS NOT NULL)
            ),
            MenuPermitido AS (
                SELECT id, padre, descripcion, url FROM MenuDirecto
                UNION ALL
                SELECT P.id, P.padre, P.descripcion, P.url
                FROM MENU P
                INNER JOIN MenuPermitido H
                    ON CONVERT(varchar(20), P.id) = LTRIM(RTRIM(ISNULL(H.padre, '')))
            )
            SELECT DISTINCT id, padre, descripcion, url FROM MenuPermitido
            OPTION (MAXRECURSION 100)";
            return sql.EjecutarConsulta(consulta, null).Tables[0];
        }

        private DataTable ObtenerMenuAdministrador()
        {
            string cacheKey = ObtenerClaveMenu();
            DataTable menu = Session[cacheKey] as DataTable;
            if (menu != null && menu.Rows.Count > 0)
                return menu.Copy();

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string modulo = ObtenerModuloActual();
            string cliente360 = new[] { "ANALISIS", "EXPERTICIA", "COBRANZA" }
                .Contains(modulo.ToUpperInvariant())
                ? " OR UPPER(LTRIM(RTRIM(descripcion))) = 'CLIENTE 360'"
                : string.Empty;
            string ventasDevueltas = modulo.Equals("COMERCIAL", StringComparison.OrdinalIgnoreCase)
                ? " OR UPPER(LTRIM(RTRIM(descripcion))) = 'VENTAS DEVUELTAS'"
                : string.Empty;
            menu = sql.EjecutarConsulta(
                "select id,padre,descripcion,url from menu WHERE TIPO = '" + modulo + "'" + cliente360 + ventasDevueltas,
                null).Tables[0];
            Session[cacheKey] = menu.Copy();
            return menu;
        }

        private void CompletarMenuComercial()
        {
            string modulo = ObtenerModuloActual();
            if (!modulo.ToUpperInvariant().Contains("COMERCIAL"))
                return;
        }

        private void CompletarMenuGestiones()
        {
            string modulo = ObtenerModuloActual().ToUpperInvariant();
            if (modulo.Contains("EXPERTICIA"))
            {
                EliminarItemPorTexto(RadMenu1.Items, "GESTIONES");
                return;
            }

            if (!modulo.Contains("COMERCIAL"))
                return;

            RadMenuItem gestiones = BuscarItemPorTexto(RadMenu1.Items, "GESTIONES");
            if (gestiones == null)
            {
                gestiones = new RadMenuItem("GESTIONES");
                RadMenu1.Items.Add(gestiones);
            }
            gestiones.NavigateUrl = string.Empty;
            AgregarItemAlGrupoSiNoExiste(gestiones, "REGISTRO DE PAGOS", "~/GestionTributaria/Cobranza/RegistroPago.aspx");
            AgregarItemAlGrupoSiNoExiste(gestiones, "ASIGNACION DE PAGOS", "~/GestionTributaria/Cobranza/AsignacionPagos.aspx");
        }

        private void CompletarAccesosCotizaciones()
        {
            RadMenuItem cotizaciones = BuscarItemPorTexto(RadMenu1.Items, "Cotizaciones");
            if (cotizaciones == null)
                return;

            AgregarItemAlGrupoSiNoExiste(cotizaciones, "Nueva cotización", "~/GestionTributaria/GTVENTAS.aspx?modo=COTIZACION");
            AgregarItemAlGrupoSiNoExiste(cotizaciones, "Repositorio de cotizaciones", "~/GestionTributaria/RepositorioCotizaciones.aspx");
            RenombrarItemSiExiste(cotizaciones.Items, "Nueva cotizaci\u00F3n", "NUEVA COTIZACI\u00D3N");
            RenombrarItemSiExiste(cotizaciones.Items, "Repositorio de cotizaciones", "REPOSITORIO DE COTIZACIONES");
        }

        private void CompletarAccesosClientes()
        {
            RadMenuItem clientes = BuscarItemPorTexto(RadMenu1.Items, "Clientes");
            if (clientes != null)
            {
                // Remove from Clientes if it exists
                RadMenuItem serviciosSub = BuscarItemPorTexto(clientes.Items, "Servicios");
                if (serviciosSub != null)
                {
                    clientes.Items.Remove(serviciosSub);
                }

                // Add SERVICIOS as a top-level menu item below CLIENTES
                RadMenuItem serviciosMain = BuscarItemPorTexto(RadMenu1.Items, "SERVICIOS");
                if (serviciosMain == null)
                {
                    serviciosMain = new RadMenuItem("SERVICIOS");
                    int idx = RadMenu1.Items.IndexOf(clientes);
                    if (idx >= 0)
                        RadMenu1.Items.Insert(idx + 1, serviciosMain);
                    else
                        RadMenu1.Items.Add(serviciosMain);
                }

                // Add sub-options matching CLIENTES
                AgregarItemSiNoExiste(serviciosMain.Items, "NUEVO", "~/Mantenimientos/ServiciosCliente.aspx?op=nuevo");
                AgregarItemSiNoExiste(serviciosMain.Items, "CONSULTAS", "~/Mantenimientos/ServiciosCliente.aspx?op=consultas");
            }
        }

        private void CompletarMenuCobranza()
        {
            string modulo = ObtenerModuloActual();
            if (!modulo.ToUpperInvariant().Contains("COBRANZA"))
                return;

            RadMenuItem moduloCobranza = BuscarItemPorTexto(RadMenu1.Items, "Modulo Cobranza")
                ?? BuscarItemPorTexto(RadMenu1.Items, "Modulo de Cobranza")
                ?? BuscarItemPorTexto(RadMenu1.Items, "Módulo de Cobranza");

            // Los accesos adicionales se reservan al equipo operativo; los demas usuarios conservan MENUACCESO.
            // Gestiones de pagos se muestra a cualquier perfil que ya tenga el módulo Cobranza.
            if (!string.Equals(Convert.ToString(Session["tipouser"]), "14", StringComparison.Ordinal))
            {
                if (moduloCobranza != null)
                    CompletarGestionesCobranza(moduloCobranza);
                return;
            }

            if (moduloCobranza == null)
            {
                moduloCobranza = new RadMenuItem("Módulo de Cobranza");
                RadMenu1.Items.Add(moduloCobranza);
            }
            else
            {
                moduloCobranza.Text = "Módulo de Cobranza";
            }

            AgregarItemSiNoExiste(moduloCobranza.Items, "Dashboard", "~/Principal.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "Gestion de cartera", "~/GestionTributaria/Cobranza/GestionCartera.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "Promesas de pago", "~/GestionTributaria/Cobranza/PromesasPago.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "Acuerdos de pago", "~/GestionTributaria/Cobranza/AcuerdosPago.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "Recordatorios", "~/GestionTributaria/Cobranza/Recordatorios.aspx");
            CompletarGestionesCobranza(moduloCobranza);
            AgregarItemSiNoExiste(moduloCobranza.Items, "Reportes de cobranza", "~/GestionTributaria/Cobranza/ReportesCobranza.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "Estado de cuenta", "~/GestionTributaria/Cobranza/EstadoCuenta.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "KPIs de cobranza", "~/GestionTributaria/Cobranza/KpisCobranza.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "Bitacora de cobranza", "~/GestionTributaria/Cobranza/BitacoraCobranza.aspx");
            EliminarItemPorUrl(moduloCobranza.Items, "~/GestionTributaria/Cobranza/CierreDia.aspx");
            EliminarItemPorTexto(moduloCobranza.Items, "Cierre del dia");
            EliminarItemPorTexto(moduloCobranza.Items, "Cierre del día");
            foreach (RadMenuItem item in moduloCobranza.Items)
                item.Text = (item.Text ?? "").ToUpperInvariant();
        }

        private void CompletarGestionesCobranza(RadMenuItem moduloCobranza)
        {
            QuitarAccesoDirectoPago(moduloCobranza, "~/GestionTributaria/Cobranza/RegistroPago.aspx");
            QuitarAccesoDirectoPago(moduloCobranza, "~/GestionTributaria/Cobranza/AsignacionPagos.aspx");
            RadMenuItem gestiones = BuscarItemPorTexto(moduloCobranza.Items, "GESTIONES");
            if (gestiones == null)
            {
                gestiones = new RadMenuItem("GESTIONES");
                moduloCobranza.Items.Add(gestiones);
            }
            gestiones.NavigateUrl = string.Empty;
            AgregarItemAlGrupoSiNoExiste(gestiones, "REGISTRO DE PAGOS", "~/GestionTributaria/Cobranza/RegistroPago.aspx");
            AgregarItemAlGrupoSiNoExiste(gestiones, "ASIGNACION DE PAGOS", "~/GestionTributaria/Cobranza/AsignacionPagos.aspx");
        }

        private void ReubicarRenovacionEnServicioCliente()
        {
            const string urlRenovacion = "~/GestionTributaria/Renovacion.aspx";
            string modulo = ObtenerModuloActual().ToUpperInvariant();

            if (modulo.Contains("COMERCIAL"))
            {
                EliminarItemPorUrl(RadMenu1.Items, urlRenovacion);
                EliminarItemPorTexto(RadMenu1.Items, "Renovacion");
                EliminarItemPorTexto(RadMenu1.Items, "Renovación");
                return;
            }

        }

        private void ConfigurarDashboardServicioCliente()
        {
            if (!ObtenerModuloActual().ToUpperInvariant().Contains("EXPERTICIA"))
                return;

            RadMenuItem servicioCliente = BuscarItemPorTexto(RadMenu1.Items, "EXPERTICIA AL CLIENTE")
                ?? BuscarItemPorTexto(RadMenu1.Items, "EXPERTICIA AI CLIENTE")
                ?? BuscarItemPorTexto(RadMenu1.Items, "SERVICIO AL CLIENTE");
            if (servicioCliente == null)
                return;

            const string urlFacturacionElectronica = "~/GestionTributaria/FacturacionElectronica.aspx";
            const string urlFirmaElectronica = "~/GestionTributaria/firmaelectronica.aspx";
            const string urlVentasDevueltas = "~/GestionTributaria/PrincipalFlujo.aspx?gestiones=ASIGNADA";
            const string urlDashboard = "~/GestionTributaria/InicioServicioCliente.aspx";
            const string urlCliente360 = "~/GestionTributaria/Xperticia360.aspx";
            const string urlAtencionCliente = "~/GestionTributaria/ServicioClienteCRM.aspx";
            RadMenuItem dashboard = BuscarItemPorUrl(RadMenu1.Items, urlDashboard)
                ?? BuscarItemPorTexto(RadMenu1.Items, "DASHBOARD");
            RadMenuItem facturacionElectronica = BuscarItemPorUrl(RadMenu1.Items, urlFacturacionElectronica)
                ?? BuscarItemPorTexto(RadMenu1.Items, "FACTURACIÓN ELECTRÓNICA")
                ?? BuscarItemPorTexto(RadMenu1.Items, "FACTURACION ELECTRONICA");
            RadMenuItem firmaElectronica = BuscarItemPorUrl(RadMenu1.Items, urlFirmaElectronica)
                ?? BuscarItemPorTexto(RadMenu1.Items, "FIRMA ELECTRÓNICA")
                ?? BuscarItemPorTexto(RadMenu1.Items, "FIRMA ELECTRONICA");
            RadMenuItem ventasDevueltas = BuscarItemPorUrl(RadMenu1.Items, urlVentasDevueltas)
                ?? BuscarItemPorTexto(RadMenu1.Items, "VENTAS DEVUELTAS");
            RadMenuItem cliente360 = BuscarItemPorUrl(RadMenu1.Items, urlCliente360)
                ?? BuscarItemPorTexto(RadMenu1.Items, "CLIENTE 360")
                ?? BuscarItemPorTexto(RadMenu1.Items, "XPERTICIA 360");
            RadMenuItem atencionCliente = BuscarItemPorUrl(RadMenu1.Items, urlAtencionCliente)
                ?? BuscarItemPorTexto(RadMenu1.Items, "ATENCIÓN CLIENTE")
                ?? BuscarItemPorTexto(RadMenu1.Items, "ATENCION CLIENTE");

            RadMenuItem[] orden = { dashboard, facturacionElectronica, firmaElectronica, ventasDevueltas, cliente360, atencionCliente };
            foreach (RadMenuItem item in orden.Where(a => a != null))
                ExtraerItem(RadMenu1.Items, item);

            servicioCliente.Items.Clear();
            servicioCliente.Text = "SERVICIO AL CLIENTE";
            if (RadMenu1.Items.IndexOf(servicioCliente) > 0)
            {
                RadMenu1.Items.Remove(servicioCliente);
                RadMenu1.Items.Insert(0, servicioCliente);
            }

            string[] textos = { "DASHBOARD", "FACTURACIÓN ELECTRÓNICA", "FIRMA ELECTRÓNICA", "VENTAS DEVUELTAS", "CLIENTE 360", "ATENCIÓN CLIENTE" };
            for (int i = 0; i < orden.Length; i++)
            {
                if (orden[i] == null)
                    continue;
                orden[i].Text = textos[i];
                servicioCliente.Items.Add(orden[i]);
            }

            EliminarItemPorTexto(RadMenu1.Items, "Renovacion");
            EliminarItemPorTexto(RadMenu1.Items, "Renovación");
        }

        private void ConservarSoloModuloCobranza()
        {
            if (!ObtenerModuloActual().ToUpperInvariant().Contains("COBRANZA"))
                return;

            RadMenuItem moduloCobranza = BuscarItemPorTexto(RadMenu1.Items, "Módulo de Cobranza")
                ?? BuscarItemPorTexto(RadMenu1.Items, "Modulo de Cobranza")
                ?? BuscarItemPorTexto(RadMenu1.Items, "Modulo Cobranza");
            if (moduloCobranza == null)
                return;

            if (RadMenu1.Items.IndexOf(moduloCobranza) < 0)
            {
                ExtraerItem(RadMenu1.Items, moduloCobranza);
                RadMenu1.Items.Add(moduloCobranza);
            }

            for (int i = RadMenu1.Items.Count - 1; i >= 0; i--)
            {
                if (!object.ReferenceEquals(RadMenu1.Items[i], moduloCobranza))
                    RadMenu1.Items.RemoveAt(i);
            }
        }

        private void RepararEnlacesComerciales()
        {
            ActualizarUrlItemSiExiste("Cotizaciones", "~/GestionTributaria/GTVENTAS.aspx?modo=COTIZACION");
            ActualizarUrlItemSiExiste("Repositorio de cotizaciones", "~/GestionTributaria/RepositorioCotizaciones.aspx");
            ActualizarUrlItemSiExiste("VENTA DEVOLUCIONES", "~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES");
            ActualizarUrlItemSiExiste("Venta Devoluciones", "~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES");
            ActualizarUrlItemSiExiste("VENTAS DEVOLUCIONES", "~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES");
            ActualizarUrlItemSiExiste("Ventas Devoluciones", "~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES");

            RadMenuItem cliente360 = BuscarItemPorTexto(RadMenu1.Items, "CLIENTE 360")
                ?? BuscarItemPorTexto(RadMenu1.Items, "XPERTICIA 360");
            if (cliente360 == null)
                return;

            cliente360.Text = "CLIENTE 360";

            cliente360.NavigateUrl = "~/GestionTributaria/Xperticia360.aspx";
        }

        private void NormalizarMenuLateral()
        {
            // PromoverHijosPorTexto(RadMenu1.Items, "CRM Comercial");
            PromoverHijosPorTexto(RadMenu1.Items, "Nueva Venta");
            EliminarItemPorTexto(RadMenu1.Items, "Nueva Venta");

            RadMenuItem ventaRegular = BuscarItemPorTexto(RadMenu1.Items, "REGULAR");
            if (ventaRegular != null)
                ventaRegular.Text = "NUEVO";
            if (ObtenerModuloActual().ToUpperInvariant().Contains("COBRANZA"))
                ConvertirSubmenuCobranzaAMayusculas();
            ConvertirMenuAdministrativoAMayusculas();
        }

        private void LimitarMenuFlujoAnalisis()
        {
            if (!ObtenerModuloActual().ToUpperInvariant().Contains("ANALISIS"))
                return;

            ActualizarUrlItemSiExiste("Seguimiento Trámites", "~/GestionTributaria/Seguimiento.aspx");
            ActualizarUrlItemSiExiste("Seguimiento Tramites", "~/GestionTributaria/Seguimiento.aspx");
            ActualizarUrlItemSiExiste("Seguimiento de Trámites", "~/GestionTributaria/Seguimiento.aspx");
            ActualizarUrlItemSiExiste("Seguimiento de Tramites", "~/GestionTributaria/Seguimiento.aspx");
        }

        private void CompletarAccesoOportunidadTramite()
        {
            if (!ObtenerModuloActual().ToUpperInvariant().Contains("ANALISIS"))
                return;

            RadMenuItem analisis = BuscarItemPorTexto(RadMenu1.Items, "ANÁLISIS")
                ?? BuscarItemPorTexto(RadMenu1.Items, "ANALISIS");
            if (analisis == null)
                return;

            const string textoAnterior = "CREAR OPORTUNIDAD DE TRÁMITE";
            const string texto = "REPOSITORIO DE TRÁMITES";
            const string url = "~/GestionTributaria/OportunidadTramite.aspx";
            RadMenuItem acceso = BuscarItemPorTexto(analisis.Items, texto)
                ?? BuscarItemPorTexto(analisis.Items, textoAnterior);
            if (acceso == null)
            {
                acceso = new RadMenuItem(texto);
                int indiceFlujo = -1;
                for (int i = 0; i < analisis.Items.Count; i++)
                {
                    if (string.Equals(analisis.Items[i].Text, "FLUJO", StringComparison.OrdinalIgnoreCase))
                    {
                        indiceFlujo = i;
                        break;
                    }
                }
                analisis.Items.Insert(indiceFlujo >= 0 ? indiceFlujo + 1 : analisis.Items.Count, acceso);
            }
            acceso.Text = texto;
            acceso.NavigateUrl = url;

            const string textoAnalisis = "TRÁMITES EN ANÁLISIS";
            RadMenuItem tramitesAnalisis = BuscarItemPorTexto(analisis.Items, textoAnalisis);
            if (tramitesAnalisis == null)
            {
                tramitesAnalisis = new RadMenuItem(textoAnalisis);
                int indiceRepositorio = -1;
                for (int i = 0; i < analisis.Items.Count; i++)
                {
                    if (object.ReferenceEquals(analisis.Items[i], acceso))
                    {
                        indiceRepositorio = i;
                        break;
                    }
                }
                analisis.Items.Insert(indiceRepositorio >= 0 ? indiceRepositorio + 1 : analisis.Items.Count, tramitesAnalisis);
            }
            tramitesAnalisis.NavigateUrl = "~/GestionTributaria/TramitesAnalisis.aspx";
        }

        private void ConvertirMenuAdministrativoAMayusculas()
        {
            RadMenuItem recursosHumanos = BuscarItemPorTexto(RadMenu1.Items, "Recursos Humanos");
            if (recursosHumanos != null)
                ConvertirTextoAMayusculas(recursosHumanos);
        }

        private static void ConvertirTextoAMayusculas(RadMenuItem item)
        {
            item.Text = (item.Text ?? string.Empty).ToUpperInvariant();
            foreach (RadMenuItem hijo in item.Items)
                ConvertirTextoAMayusculas(hijo);
        }

        private void ConvertirSubmenuCobranzaAMayusculas()
        {
            RadMenuItem cobranza = BuscarItemPorTexto(RadMenu1.Items, "Modulo Cobranza")
                ?? BuscarItemPorTexto(RadMenu1.Items, "Modulo de Cobranza")
                ?? BuscarItemPorTexto(RadMenu1.Items, "M\u00F3dulo de Cobranza");
            if (cobranza == null) return;

            cobranza.Text = (cobranza.Text ?? string.Empty).ToUpperInvariant();
            foreach (RadMenuItem item in cobranza.Items)
                item.Text = (item.Text ?? string.Empty).ToUpperInvariant();
        }

        private void ConservarSoloMenuComercial()
        {
            string[] permitidos = { "VENTAS", "CLIENTES", "SERVICIOS", "COTIZACIONES", "NOVEDADES", "CLIENTE 360", "XPERTICIA 360", "CRM", "GESTIONES", "PENDIENTES COORDINADOR", "ATENCIÓN CLIENTE" };
            for (int i = RadMenu1.Items.Count - 1; i >= 0; i--)
            {
                string texto = (RadMenu1.Items[i].Text ?? string.Empty).Trim().ToUpperInvariant();
                if (!permitidos.Contains(texto))
                    RadMenu1.Items.RemoveAt(i);
            }
        }

        //private void AgregarAccesoOportunidades()
        //{
        //    const string texto = "CRM";
        //    const string urlTablero = "~/GestionTributaria/Oportunidades.aspx";
        //    const string urlCrear = "~/GestionTributaria/Oportunidades.aspx?vista=crear";

        //    RadMenuItem anterior = BuscarItemPorTexto(RadMenu1.Items, "Oportunidades");
        //    if (anterior != null)
        //        anterior.Text = texto;

        //    for (int i = 0; i < RadMenu1.Items.Count; i++)
        //    {
        //        RadMenuItem actual = RadMenu1.Items[i];
        //        if (string.Equals(actual.Text, texto, StringComparison.OrdinalIgnoreCase))
        //        {
        //            actual.NavigateUrl = string.Empty;
        //            RenombrarItemSiExiste(actual.Items, "VER CRM", "VER OPORTUNIDADES");
        //            RenombrarItemSiExiste(actual.Items, "Crear oportunidad", "CREAR OPORTUNIDAD");
        //            AgregarItemAlGrupoSiNoExiste(actual, "VER OPORTUNIDADES", urlTablero);
        //            AgregarItemAlGrupoSiNoExiste(actual, "CREAR OPORTUNIDAD", urlCrear);
        //            return;
        //        }

        //        if (string.Equals(actual.Text, "Cotizaciones", StringComparison.OrdinalIgnoreCase))
        //        {
        //            RadMenuItem oportunidades = new RadMenuItem(texto);
        //            AgregarItemAlGrupoSiNoExiste(oportunidades, "VER OPORTUNIDADES", urlTablero);
        //            AgregarItemAlGrupoSiNoExiste(oportunidades, "CREAR OPORTUNIDAD", urlCrear);
        //            RadMenu1.Items.Insert(i + 1, oportunidades);
        //            return;
        //        }
        //    }

        //    RadMenuItem accesoFinal = new RadMenuItem(texto);
        //    AgregarItemAlGrupoSiNoExiste(accesoFinal, "VER OPORTUNIDADES", urlTablero);
        //    AgregarItemAlGrupoSiNoExiste(accesoFinal, "CREAR OPORTUNIDAD", urlCrear);
        //    RadMenu1.Items.Add(accesoFinal);
        //}

        private void RenombrarItemSiExiste(RadMenuItemCollection items, string actual, string nuevo)
        {
            RadMenuItem item = BuscarItemPorTexto(items, actual);
            if (item != null)
                item.Text = nuevo;
        }

        private bool PromoverHijosPorTexto(RadMenuItemCollection items, string texto)
        {
            for (int i = 0; i < items.Count; i++)
            {
                RadMenuItem item = items[i];
                if (string.Equals(item.Text, texto, StringComparison.OrdinalIgnoreCase) && item.Items.Count > 0)
                {
                    int insertIndex = i;
                    var hijos = item.Items.Cast<RadMenuItem>().ToList();
                    items.Remove(item);

                    foreach (var hijo in hijos)
                    {
                        item.Items.Remove(hijo);
                        items.Insert(insertIndex, hijo);
                        insertIndex++;
                    }
                    return true;
                }

                if (PromoverHijosPorTexto(item.Items, texto))
                    return true;
            }

            return false;
        }

        private bool EliminarItemPorTexto(RadMenuItemCollection items, string texto)
        {
            for (int i = 0; i < items.Count; i++)
            {
                RadMenuItem item = items[i];
                if (string.Equals(item.Text, texto, StringComparison.OrdinalIgnoreCase))
                {
                    items.Remove(item);
                    return true;
                }

                if (EliminarItemPorTexto(item.Items, texto))
                    return true;
            }

            return false;
        }

        private void OcultarCierreDiaCobranza()
        {
            EliminarCierresDia(RadMenu1.Items);
        }

        private void EliminarCierresDia(RadMenuItemCollection items)
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                RadMenuItem item = items[i];
                string texto = (item.Text ?? string.Empty).Trim();
                string url = item.NavigateUrl ?? string.Empty;
                bool esCierreDia = string.Equals(texto, "Cierre del dia", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(texto, "Cierre del día", StringComparison.OrdinalIgnoreCase)
                    || url.IndexOf("CierreDia.aspx", StringComparison.OrdinalIgnoreCase) >= 0;

                if (esCierreDia)
                {
                    items.RemoveAt(i);
                    continue;
                }

                EliminarCierresDia(item.Items);
            }
        }

        private bool EliminarItemPorUrl(RadMenuItemCollection items, string url)
        {
            for (int i = 0; i < items.Count; i++)
            {
                RadMenuItem item = items[i];
                if (string.Equals(item.NavigateUrl, url, StringComparison.OrdinalIgnoreCase))
                {
                    items.RemoveAt(i);
                    return true;
                }

                if (EliminarItemPorUrl(item.Items, url))
                    return true;
            }

            return false;
        }

        private static void QuitarAccesoDirectoPago(RadMenuItem moduloCobranza, string url)
        {
            for (int i = moduloCobranza.Items.Count - 1; i >= 0; i--)
            {
                if (string.Equals(moduloCobranza.Items[i].NavigateUrl, url, StringComparison.OrdinalIgnoreCase))
                    moduloCobranza.Items.RemoveAt(i);
            }
        }

        private bool ExtraerItem(RadMenuItemCollection items, RadMenuItem objetivo)
        {
            for (int i = 0; i < items.Count; i++)
            {
                RadMenuItem item = items[i];
                if (object.ReferenceEquals(item, objetivo))
                {
                    items.RemoveAt(i);
                    return true;
                }

                if (ExtraerItem(item.Items, objetivo))
                    return true;
            }

            return false;
        }

        private bool EliminarDesdeTexto(RadMenuItemCollection items, string texto)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i].Text, texto, StringComparison.OrdinalIgnoreCase))
                {
                    while (items.Count > i)
                        items.RemoveAt(i);
                    return true;
                }

                if (EliminarDesdeTexto(items[i].Items, texto))
                    return true;
            }

            return false;
        }

        private void PrepararMenuLateral(RadMenuItemCollection items, int level)
        {
            foreach (RadMenuItem item in items)
            {
                item.ToolTip = item.Text;
                if (item.Items.Count > 0)
                {
                    item.NavigateUrl = string.Empty;
                    item.CssClass = (item.CssClass + " side-menu-section").Trim();
                }
                else
                {
                    item.CssClass = (item.CssClass + " side-menu-leaf").Trim();
                    if (!string.IsNullOrEmpty(item.NavigateUrl) &&
                        !item.NavigateUrl.StartsWith("~") &&
                        !item.NavigateUrl.StartsWith("/") &&
                        !item.NavigateUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase) &&
                        !item.NavigateUrl.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase))
                    {
                        item.NavigateUrl = "~/" + item.NavigateUrl;
                    }
                }

                if (level > 0)
                    item.CssClass = (item.CssClass + " side-menu-level-" + level).Trim();

                PrepararMenuLateral(item.Items, level + 1);
            }
        }

        private void ActualizarUrlItemSiExiste(string texto, string url)
        {
            RadMenuItem item = BuscarItemPorTexto(RadMenu1.Items, texto);
            if (item != null)
                item.NavigateUrl = url;
        }

        private void AgregarItemSiNoExiste(RadMenuItemCollection items, string texto, string url)
        {
            RadMenuItem itemPorTexto = BuscarItemPorTexto(items, texto);
            if (itemPorTexto != null)
            {
                itemPorTexto.NavigateUrl = url;
                return;
            }

            if (BuscarItemPorUrl(RadMenu1.Items, url) != null)
                return;

            RadMenuItem item = new RadMenuItem(texto);
            item.NavigateUrl = url;
            items.Add(item);
        }

        private void AgregarItemAlGrupoSiNoExiste(RadMenuItem padre, string texto, string url)
        {
            RadMenuItem item = BuscarItemPorTexto(padre.Items, texto);
            if (item == null)
            {
                item = new RadMenuItem(texto);
                padre.Items.Add(item);
            }
            item.NavigateUrl = url;
        }

        private RadMenuItem BuscarItemPorTexto(RadMenuItemCollection items, string texto)
        {
            foreach (RadMenuItem item in items)
            {
                if (string.Equals(item.Text, texto, StringComparison.OrdinalIgnoreCase))
                    return item;

                RadMenuItem encontrado = BuscarItemPorTexto(item.Items, texto);
                if (encontrado != null)
                    return encontrado;
            }
            return null;
        }

        private RadMenuItem BuscarItemPorUrl(RadMenuItemCollection items, string url)
        {
            foreach (RadMenuItem item in items)
            {
                if (string.Equals(item.NavigateUrl, url, StringComparison.OrdinalIgnoreCase))
                    return item;

                RadMenuItem encontrado = BuscarItemPorUrl(item.Items, url);
                if (encontrado != null)
                    return encontrado;
            }
            return null;
        }


        //protected void Unnamed_LoggingOut(object sender, LoginCancelEventArgs e)
        //{
        //    Context.GetOwinContext().Authentication.SignOut();
        //}
    }

}
