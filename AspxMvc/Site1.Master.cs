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
            if (ruta.StartsWith("~/RRHH/", StringComparison.Ordinal))
                return "ADMINISTRATIVO";
            if (ruta.StartsWith("~/LEGAL/", StringComparison.Ordinal))
                return "LEGAL";
            if (ruta == "~/PRINCIPALCONFIGURACION.ASPX")
                return "CONFIG";

            if (ruta.StartsWith("~/PAGINASUSUARIOS/") && !ruta.Contains("INGRESOSISTEMA"))
                return "CONFIG";

            if (ruta.Contains("ASIENTOSCONTABLES") || ruta.Contains("CONFIGURACIONASIENTOS") || ruta.Contains("REPORTESCONTABLES") || ruta.Contains("CONTABILIDADPAGOSLIQUIDACIONES"))
                return "CONTABILIDAD";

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

        protected string GetCanonicalMenuUrl()
        {
            string ruta = Convert.ToString(Request.AppRelativeCurrentExecutionFilePath ?? string.Empty)
                .Trim()
                .ToUpperInvariant();
            if (ruta.EndsWith(".ASPX", StringComparison.Ordinal))
                ruta = ruta.Substring(0, ruta.Length - 5);

            if (ruta.EndsWith("/VENTADEVOLUCIONES", StringComparison.Ordinal))
                return ResolveUrl("~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES");

            if (ruta.EndsWith("/GTVENTAS", StringComparison.Ordinal))
            {
                var ventasPage = Page as GTVENTAS;
                string modo = Convert.ToString(Request.QueryString["modo"] ?? string.Empty).ToUpperInvariant();
                if ((ventasPage != null && ventasPage.EsModoDevoluciones()) || modo.Contains("DEVOLUCION"))
                    return ResolveUrl("~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES");
                if (modo.Contains("COT"))
                    return ResolveUrl("~/GestionTributaria/GTVENTAS.aspx?modo=COTIZACION");
                return ResolveUrl("~/GestionTributaria/gtVentas.aspx");
            }

            if (ruta.EndsWith("/ORDENESDEVUELTAS", StringComparison.Ordinal)
                && string.IsNullOrWhiteSpace(Request.QueryString["area"])
                && ObtenerModuloActual().Equals("COMERCIAL", StringComparison.OrdinalIgnoreCase))
            {
                return ResolveUrl("~/GestionTributaria/OrdenesDevueltas.aspx?area=COMERCIAL");
            }

            if (ruta.EndsWith("/RENOVACIONES", StringComparison.Ordinal)
                && string.IsNullOrWhiteSpace(Request.QueryString["vista"])
                && ObtenerModuloActual().Equals("EXPERTICIA", StringComparison.OrdinalIgnoreCase))
            {
                return ResolveUrl("~/GestionTributaria/Renovaciones.aspx?vista=CONSULTAR");
            }

            if (ruta.EndsWith("/ANALISISARRASTRE", StringComparison.Ordinal)
                || ruta.EndsWith("/ANALISISRENTAEMPRESASFLUJO", StringComparison.Ordinal)
                || ruta.EndsWith("/ANALISISRENTANATURALESFLUJO", StringComparison.Ordinal))
            {
                return ResolveUrl("~/GestionTributaria/ordenesdevoluciones.aspx");
            }

            return string.Empty;
        }

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            if (ObtenerModuloActual().Equals("LEGAL", StringComparison.OrdinalIgnoreCase) && RadFormDecorator1 != null)
            {
                RadFormDecorator1.DecoratedControls = Telerik.Web.UI.FormDecoratorDecoratedControls.None;
                RadFormDecorator1.Visible = false;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Request.QueryString["accion"] == "keepalive")
            {
                return;
            }

            AsegurarTituloPagina();

            if (ObtenerModuloActual().Equals("LEGAL", StringComparison.OrdinalIgnoreCase) && RadFormDecorator1 != null)
            {
                RadFormDecorator1.Visible = false;
            }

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
                    if (ObtenerModuloActual().Equals("LEGAL", StringComparison.OrdinalIgnoreCase))
                    {
                        CompletarMenuSolicitudesBaja();
                        PrepararMenuLateral(RadMenu1.Items, 0);
                        return;
                    }

                    RepararEnlacesComerciales();
                    ConfigurarDashboardServicioCliente();
                    CompletarMenuCobranza();
                    NormalizarMenuLateral();
                    LimitarMenuFlujoAnalisis();
                    CompletarMenusOrdenesDevoluciones();
                    OcultarCierreDiaCobranza();
                    string modActual = ObtenerModuloActual();
                    if (modActual.Equals("CONTABILIDAD", StringComparison.OrdinalIgnoreCase) || modActual.Equals("CONTA", StringComparison.OrdinalIgnoreCase))
                    {
                        CompletarMenuContabilidad();
                    }
                    else if (string.Equals(Convert.ToString(Session["tipouser"]), "1", StringComparison.Ordinal))
                    {
                        RemoverMenuContabilidad();
                    }
                    CompletarMenuCliente360();
                    CompletarMenuSolicitudesBaja();
                    CompletarMenuPreanalisisIva();
                    PrepararMenuLateral(RadMenu1.Items, 0);
                    int perfilActual = Convert.ToInt32(Session["tipouser"]);
                    var ordenPersonalizado = Clases.SidebarOrden.ObtenerOrden(perfilActual);
                    Clases.SidebarOrden.Aplicar(RadMenu1.Items, perfilActual);
                    AsegurarPosicionNotasNegociaciones();
                    AsegurarPosicionLiquidacionesCobranza();
                    if (ordenPersonalizado.Count == 0)
                    {
                        OrdenarMenuServicioCliente();
                        OrdenarMenuCobranza();
                        OrdenarMenuComercial();
                    }
                    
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
            if (Session["userName"] == null) return;
            try
            {
                string cacheKey = "AvisosDevueltos_" + Session["userId"] + "_" + Session["tipouser"] + "_" + ObtenerModuloActual();
                string tsKey = cacheKey + "_ts";
                if (!Page.IsPostBack && Session[cacheKey] is string cachedHtml && Session[tsKey] is DateTime ts && (DateTime.UtcNow - ts).TotalSeconds < 20)
                {
                    litTramitesDevueltos.Text = cachedHtml;
                    return;
                }
                string html = GestionTributaria.AvisosRevisionService.Consultar(Context).Html ?? string.Empty;
                Session[cacheKey] = html;
                Session[tsKey] = DateTime.UtcNow;
                litTramitesDevueltos.Text = html;
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Avisos de devolución: " + ex.Message); }
        }

        private void MostrarAlertasFirmaElectronica()
        {
            litAlertasFirmaElectronica.Text = string.Empty;
            return;
        }

        private void MostrarAlertasFirmaElectronicaDeshabilitado()
        {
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
            OcultarServiciosComercial(ObtenerModuloActual());
            ConfigurarPendientesComercial();
            int perfilPreRender;
            bool sinOrdenPersonalizado = int.TryParse(Convert.ToString(Session["tipouser"]), out perfilPreRender)
                && Clases.SidebarOrden.ObtenerOrden(perfilPreRender).Count == 0;
            if (sinOrdenPersonalizado)
            {
                OrdenarMenuComercial();
                OrdenarMenuServicioCliente();
            }
            Clases.SidebarOrden.OrdenarRenovaciones(RadMenu1.Items, ObtenerModuloActual());
            MostrarTramitesDevueltos();
            MostrarAlertasFirmaElectronica();
            MostrarRenovacionesPendientes();
            base.OnPreRender(e);
            ScriptManager.RegisterStartupScript(Page, GetType(), "filtrosAutomaticos",
                "window.crmFiltrosGrid=" + Clases.FiltrosAutomaticos.ReglasGrids(Page)
                + ";if(window.crmInicializarFiltros)crmInicializarFiltros();", true);
        }

        private void OcultarServiciosComercial(string modulo)
        {
            if (!string.Equals(modulo, "COMERCIAL", StringComparison.OrdinalIgnoreCase)) return;
            EliminarItemPorTexto(RadMenu1.Items, "SERVICIOS");
            EliminarItemPorUrl(RadMenu1.Items, "~/Mantenimientos/ServiciosCliente.aspx?op=nuevo");
            EliminarItemPorUrl(RadMenu1.Items, "~/Mantenimientos/ServiciosCliente.aspx?op=consultas");
        }

        private void ConfigurarPendientesComercial()
        {
            if (!string.Equals(ObtenerModuloActual(), "COMERCIAL", StringComparison.OrdinalIgnoreCase)
                || !Clases.CobranzaAuthorization.PuedeCobrarEnComercial(Session))
                return;

            var item = BuscarItemPorTexto(RadMenu1.Items, "PENDIENTES COORDINADOR")
                ?? BuscarItemPorTexto(RadMenu1.Items, "PENDIENTES");
            if (item == null)
            {
                item = new RadMenuItem("PENDIENTES") { CssClass = "side-menu-leaf" };
                RadMenu1.Items.Add(item);
            }
            item.Text = item.ToolTip = "PENDIENTES";
            item.NavigateUrl = ResolveUrl("~/GestionTributaria/InicioCoordinador.aspx");
        }

        private void CompletarMenuPreanalisisIva()
        {
            string perfil = Convert.ToString(Session["tipouser"]);
            string modulo = ObtenerModuloActual();
            bool administrador = perfil == "1";
            bool comercial = (administrador || perfil == "2" || perfil == "3") && modulo.Equals("COMERCIAL", StringComparison.OrdinalIgnoreCase);
            bool analisis = (perfil == "4" || perfil == "10") &&
                (modulo.Equals("ANALISIS", StringComparison.OrdinalIgnoreCase) || modulo.Equals("ANÁLISIS", StringComparison.OrdinalIgnoreCase));
            if (!administrador && !comercial && !analisis) return;

            const string url = "~/GestionTributaria/PreanalisisIvaProspectos.aspx";
            if (BuscarItemPorUrl(RadMenu1.Items, url) != null) return;
            RadMenuItem padre = comercial ? BuscarItemPorTexto(RadMenu1.Items, "CRM")
                : BuscarItemPorTexto(RadMenu1.Items, "ANÁLISIS") ?? BuscarItemPorTexto(RadMenu1.Items, "ANALISIS");
            var items = padre == null ? RadMenu1.Items : padre.Items;
            items.Add(new RadMenuItem("PREANÁLISIS IVA") { NavigateUrl = url });
        }

        private void MostrarAlertasCRM()
        {
            try
            {
                string cacheKey = "AlertasCRM_" + Session["userId"] + "_" + Session["tipouser"];
                string tsKey = cacheKey + "_ts";
                if (Session[cacheKey] is string cachedCrm && Session[tsKey] is DateTime ts && (DateTime.UtcNow - ts).TotalSeconds < 120)
                {
                    litAlertasCRM.Text += cachedCrm;
                    return;
                }
                string htmlGenerado = string.Empty;
                int pendingCalls = 0;
                int usuarioId;
                int resultadosPreanalisis = 0;
                string connString = System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                using (System.Data.SqlClient.SqlConnection conn = new System.Data.SqlClient.SqlConnection(connString))
                {
                    string sql = "SELECT COUNT(1) FROM GTSUPERINTENDENCIACLIENTES WHERE CrmEstado = 'CONTACTAR_LUEGO' AND CAST(CrmFechaProximaLlamada AS DATE) <= CAST(GETDATE() AS DATE)";
                    using (System.Data.SqlClient.SqlCommand cmd = new System.Data.SqlClient.SqlCommand(sql, conn))
                    {
                        conn.Open();
                        pendingCalls = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    string perfil = Convert.ToString(Session["tipouser"]);
                    if ((perfil == "2" || perfil == "3") && int.TryParse(Convert.ToString(Session["userId"]), out usuarioId))
                    {
                        try { resultadosPreanalisis = GestionTributaria.PreanalisisIvaProspectoService.ContarResultadosNuevos(conn, usuarioId); }
                        catch (SqlException ex) { System.Diagnostics.Trace.TraceWarning("Alerta de preanálisis IVA. Error SQL {0}.", ex.Number); }
                    }
                }
                if (resultadosPreanalisis > 0)
                {
                    string url = ResolveUrl("~/GestionTributaria/PreanalisisIvaProspectos.aspx");
                    string aviso = resultadosPreanalisis == 1 ? "Tienes 1 resultado de preanálisis nuevo."
                        : $"Tienes {resultadosPreanalisis} resultados de preanálisis nuevos.";
                    htmlGenerado += $@"
                        <div class='crm-return-alert crm-return-alert--preanalisis' role='status'>
                            <div class='crm-return-alert__content'><span>{aviso}</span></div>
                            <a class='crm-return-alert__action' href='{HttpUtility.HtmlAttributeEncode(url)}'>Ver resultados &rarr;</a>
                        </div>";
                }
                
                if (pendingCalls > 0)
                {
                    string llamadasUrl = ResolveUrl("~/GestionTributaria/CrmProspectos.aspx?filtro=reagendadas");
                    htmlGenerado += $@"
                        <div class='crm-return-alert' role='alert'>
                            <div class='crm-return-alert__content'>
                                <span class='crm-return-beacon' aria-hidden='true'></span>
                                <span><span class='crm-return-alert__badge'>PROSPECTOS</span>
                                <strong>Atención:</strong> Tienes {pendingCalls} prospectos reagendados pendientes de llamar hoy.</span>
                            </div>
                            <a class='crm-return-alert__action' href='{HttpUtility.HtmlAttributeEncode(llamadasUrl)}'>Ver Llamadas &rarr;</a>
                        </div>";
                }
                Session[cacheKey] = htmlGenerado;
                Session[tsKey] = DateTime.UtcNow;
                litAlertasCRM.Text += htmlGenerado;
            }
            catch { }
        }

        private void cargaMenu()
        {
            if (ObtenerModuloActual().Equals("ADMINISTRATIVO", StringComparison.OrdinalIgnoreCase))
                Clases.SidebarAdministrativo.RegistrarMenus();
            if (ObtenerModuloActual().Equals("LEGAL", StringComparison.OrdinalIgnoreCase))
            {
                EnlazarMenu(ObtenerMenuLegal());
                return;
            }
            EnlazarMenu(ObtenerMenuUsuario());
        }
        private void cargaMenuTodos()
        {
            if (ObtenerModuloActual().Equals("ADMINISTRATIVO", StringComparison.OrdinalIgnoreCase))
                Clases.SidebarAdministrativo.RegistrarMenus();
            if (ObtenerModuloActual().Equals("LEGAL", StringComparison.OrdinalIgnoreCase))
            {
                EnlazarMenu(ObtenerMenuLegal());
                return;
            }
            EnlazarMenu(ObtenerMenuAdministrador());
        }

        private DataTable ObtenerMenuLegal()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("id", typeof(int));
            dt.Columns.Add("padre", typeof(int));
            dt.Columns.Add("descripcion", typeof(string));
            dt.Columns.Add("url", typeof(string));

            dt.Rows.Add(1, DBNull.Value, "Inicio", "~/Legal/DashboardLegal");
            dt.Rows.Add(2, DBNull.Value, "Solicitudes", "~/Legal/Solicitudes");
            dt.Rows.Add(3, DBNull.Value, "Asuntos", "~/Legal/Asuntos");
            dt.Rows.Add(4, DBNull.Value, "Clientes", "~/Legal/Clientes");
            dt.Rows.Add(5, DBNull.Value, "Contratos", "~/Legal/Contratos");
            dt.Rows.Add(6, DBNull.Value, "Tareas", "~/Legal/Tareas");
            dt.Rows.Add(7, DBNull.Value, "Calendario", "~/Legal/Calendario");
            dt.Rows.Add(8, DBNull.Value, "Pa\u00EDses", "~/Legal/Paises");
            dt.Rows.Add(13, DBNull.Value, "Sociedades", "~/Legal/Sociedades");
            dt.Rows.Add(9, DBNull.Value, "Biblioteca Jur\u00EDdica", "~/Legal/BibliotecaJuridica");
            dt.Rows.Add(15, DBNull.Value, "OneDrive Legal", "~/Legal/OneDriveLegal");
            dt.Rows.Add(14, DBNull.Value, "Themis IA", "~/Legal/ThemisIA");
            dt.Rows.Add(11, DBNull.Value, "Reportes", "~/Legal/Reportes");
            dt.Rows.Add(12, DBNull.Value, "Configuraci\u00F3n", "~/Legal/Configuracion");
            return dt;
        }

        private void EnlazarMenu(DataTable menu)
        {
            if (!ObtenerModuloActual().Equals("LEGAL", StringComparison.OrdinalIgnoreCase))
            {
                Clases.SidebarOrden.PromoverHistorialDevueltas(menu);
                Clases.SidebarOrden.CompletarCliente360(menu);
                Clases.SidebarOrden.CompletarNotasNegociaciones(menu, ObtenerModuloActual());
                Clases.SidebarOrden.CompletarLiquidaciones(menu, ObtenerModuloActual());
                if (string.Equals(Convert.ToString(Session["tipouser"]), "1", StringComparison.Ordinal))
                    menu = FiltrarMenuPorModulo(menu);
            }
            if (menu != null)
            {
                for (int i = menu.Rows.Count - 1; i >= 0; i--)
                {
                    DataRow r = menu.Rows[i];
                    int idMenu = r["id"] != DBNull.Value ? Convert.ToInt32(r["id"]) : 0;
                    string urlMenu = r["url"] != DBNull.Value ? Convert.ToString(r["url"]).Trim() : string.Empty;
                    if (idMenu == 10 || urlMenu.EndsWith("GestionTributaria/renovacion.aspx", StringComparison.OrdinalIgnoreCase))
                        menu.Rows.RemoveAt(i);
                }
            }
            RadMenu1.DataTextField = "descripcion";
            RadMenu1.DataValueField = "id";
            RadMenu1.DataFieldID = "id";
            RadMenu1.DataFieldParentID = "padre";
            RadMenu1.DataNavigateUrlField = "url";
            RadMenu1.DataSource = menu;
            RadMenu1.DataBind();
        }

        private DataTable FiltrarMenuPorModulo(DataTable menu)
        {
            return Clases.SidebarOrden.FiltrarPorModulo(menu, ObtenerModuloActual());
        }

        private string ObtenerClaveMenu()
        {
            return "MenuLateralV10|" + Convert.ToString(Session["tipouser"]) + "|" + Convert.ToString(Session["userId"]) + "|" + ObtenerModuloActual() + "|" + Clases.SidebarOrden.ObtenerFirmaMenu();
        }

        private DataTable ObtenerMenuUsuario()
        {
            string cacheKey = ObtenerClaveMenu() + "|USR";
            string tsKey = cacheKey + "_ts";
            if (Session[cacheKey] is DataTable cachedMenu && Session[tsKey] is DateTime ts && (DateTime.UtcNow - ts).TotalSeconds < 60)
                return cachedMenu.Copy();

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
                WHERE ((C.TienePermisosUsuario = 1 AND A.mac_idmenu IS NOT NULL)
                   OR (C.TienePermisosUsuario = 0 AND P.idMenu IS NOT NULL))
                  AND UPPER(LTRIM(RTRIM(ISNULL(M.tipo, '')))) <> 'RENOLD'
            ),
            MenuPermitido AS (
                SELECT id, padre, descripcion, url FROM MenuDirecto
                UNION ALL
                SELECT P.id, P.padre, P.descripcion, P.url
                FROM MENU P
                INNER JOIN MenuPermitido H
                    ON CONVERT(varchar(20), P.id) = LTRIM(RTRIM(ISNULL(H.padre, '')))
                WHERE UPPER(LTRIM(RTRIM(ISNULL(P.tipo, '')))) <> 'RENOLD'
            )
            SELECT DISTINCT id, padre, descripcion, url FROM MenuPermitido
            OPTION (MAXRECURSION 100)";
            DataTable dtMenuUsr = sql.EjecutarConsulta(consulta, null).Tables[0];
            Session[cacheKey] = dtMenuUsr.Copy();
            Session[tsKey] = DateTime.UtcNow;
            return dtMenuUsr;
        }

        private DataTable ObtenerMenuAdministrador()
        {
            string cacheKey = ObtenerClaveMenu();
            DataTable menu = Session[cacheKey] as DataTable;
            if (menu != null && menu.Rows.Count > 0)
                return menu.Copy();

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string modulo = ObtenerModuloActual();
            bool esContabilidad = modulo.Equals("CONTABILIDAD", StringComparison.OrdinalIgnoreCase) || modulo.Equals("CONTA", StringComparison.OrdinalIgnoreCase);
            string contabilidadExtra = esContabilidad
                ? " OR TIPO IN ('CONTA', 'CONTABILIDAD') OR id IN (102, 103, 104, 105) OR UPPER(descripcion) IN ('CONTABILIDAD', 'ASIENTOS CONTABLES', 'ASIENTOS AUTOMATICOS', 'REPORTES CONTABLES', 'PAGO LIQUIDACIONES', 'PAGOS LIQUIDACIONES IVA', 'CONFIGURACION CONTABLE', 'CONFIGURACIÓN CONTABLE') OR LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url,''))),'~/','')) LIKE 'gestiontributaria/contabilidadpagosliquidaciones.aspx%' OR LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url,''))),'~/','')) LIKE 'gestiontributaria/configuracioncontable.aspx%'"
                : string.Empty;
            string filtroModulo = modulo.Equals("ADMINISTRATIVO", StringComparison.OrdinalIgnoreCase)
                ? "TIPO IN ('RRHH','ADMINISTRATIVO')"
                : (esContabilidad
                    ? "TIPO IN ('CONTA','CONTABILIDAD')"
                    : "TIPO = '" + modulo + "'");
            string cliente360 = " OR UPPER(LTRIM(RTRIM(descripcion))) IN ('CLIENTE 360', 'XPERTICIA 360') OR id = 67";
            string ventasDevueltas = new[] { "COMERCIAL", "ANALISIS", "EXPERTICIA", "COBRANZA" }
                .Contains(modulo.ToUpperInvariant())
                ? " OR UPPER(LTRIM(RTRIM(descripcion))) = 'VENTAS DEVUELTAS'"
                : string.Empty;
            string historialDevueltas = new[] { "COMERCIAL", "ANALISIS", "EXPERTICIA", "COBRANZA" }
                .Contains(modulo.ToUpperInvariant())
                ? " OR LOWER(REPLACE(LTRIM(RTRIM(url)),'~/','')) = 'gestiontributaria/historialdevueltas.aspx'"
                : string.Empty;
            string notasNegociaciones = string.Empty;
            if (AspxMvc.Clases.AccesoAdministrador.Actual)
            {
                if (modulo.ToUpperInvariant().Contains("ANALISIS"))
                    notasNegociaciones = " OR UPPER(LTRIM(RTRIM(descripcion))) IN ('NOTAS Y NEGOCIACIONES', 'NEGOCIACIONES')";
                else if (modulo.ToUpperInvariant().Contains("COBRANZA"))
                    notasNegociaciones = " OR UPPER(LTRIM(RTRIM(descripcion))) = 'LIQUIDACIONES'";
            }
            menu = sql.EjecutarConsulta("select id,padre,descripcion,url from menu WHERE (" + filtroModulo + contabilidadExtra + ")" + cliente360 + ventasDevueltas + historialDevueltas + notasNegociaciones,
                null).Tables[0];
            Session[cacheKey] = menu.Copy();
            return menu;
        }

                        private void CompletarMenuCliente360()
        {
            RadMenuItem cliente360 = BuscarItemPorTexto(RadMenu1.Items, "CLIENTE 360")
                ?? BuscarItemPorTexto(RadMenu1.Items, "XPERTICIA 360")
                ?? BuscarItemPorUrl(RadMenu1.Items, "~/GestionTributaria/Xperticia360.aspx");
            if (cliente360 == null)
            {
                cliente360 = new RadMenuItem("CLIENTE 360");
                cliente360.Value = "67";
                RadMenu1.Items.Add(cliente360);
            }
            cliente360.Text = "CLIENTE 360";
            cliente360.NavigateUrl = "~/GestionTributaria/Xperticia360.aspx";
        }

        private void CompletarMenuSolicitudesBaja()
        {
            if (Session["userId"] == null)
                return;

            const string urlSolicitudesBaja = "~/GestionTributaria/BajaServiciosSolicitudes.aspx";
            RadMenuItem item = BuscarItemPorUrl(RadMenu1.Items, urlSolicitudesBaja)
                ?? BuscarItemPorTexto(RadMenu1.Items, "SOLICITUDES DE BAJA");
            if (item == null)
            {
                item = new RadMenuItem("SOLICITUDES DE BAJA");
                item.Value = "967";
                RadMenu1.Items.Add(item);
            }
            item.Text = "SOLICITUDES DE BAJA";
            item.NavigateUrl = urlSolicitudesBaja;
        }

        private void CompletarMenuContabilidad()
        {
            int tipoRol = 0;
            int.TryParse(Convert.ToString(Session["tipouser"] ?? Session["userRole"] ?? "0"), out tipoRol);
            bool rolContabilidadAutorizado = GestionTributaria.PostLiquidacionIvaService.EsRolContabilidad(tipoRol);

            RadMenuItem contabilidad = BuscarItemPorTexto(RadMenu1.Items, "CONTABILIDAD");
            if (contabilidad == null)
            {
                if (!rolContabilidadAutorizado)
                    return;
                contabilidad = new RadMenuItem("CONTABILIDAD");
                contabilidad.Value = "CONTA_ROOT";
                RadMenu1.Items.Add(contabilidad);
            }
            contabilidad.NavigateUrl = string.Empty;
            AgregarItemAlGrupoSiNoExiste(contabilidad, "ASIENTOS CONTABLES", "~/GestionTributaria/AsientosContables.aspx");
            AgregarItemAlGrupoSiNoExiste(contabilidad, "ASIENTOS AUTOMATICOS", "~/GestionTributaria/ConfiguracionAsientos.aspx");
            AgregarItemAlGrupoSiNoExiste(contabilidad, "REPORTES CONTABLES", "~/GestionTributaria/ReportesContables.aspx");
            // Si la ruta ya existe en dbo.MENU, su visibilidad la gobiernan dbo.MENU + dbo.MENUACCESO/PERFILES.
            if (rolContabilidadAutorizado && !Clases.SidebarOrden.ExisteRutaEnMenu("gestiontributaria/contabilidadpagosliquidaciones.aspx"))
            {
                AgregarItemAlGrupoSiNoExiste(contabilidad, "PAGO LIQUIDACIONES", "~/GestionTributaria/ContabilidadPagosLiquidaciones.aspx");
            }
            if (rolContabilidadAutorizado && !Clases.SidebarOrden.ExisteRutaEnMenu("gestiontributaria/configuracioncontable.aspx"))
            {
                AgregarItemAlGrupoSiNoExiste(contabilidad, "CONFIGURACIÓN CONTABLE", "~/GestionTributaria/ConfiguracionContable.aspx");
            }
            foreach (RadMenuItem item in contabilidad.Items)
            {
                item.Text = (item.Text ?? string.Empty).ToUpperInvariant();
            }
        }

        private void RemoverMenuContabilidad()
        {
            for (int i = RadMenu1.Items.Count - 1; i >= 0; i--)
            {
                RadMenuItem item = RadMenu1.Items[i];
                string desc = (item.Text ?? string.Empty).Trim().ToUpperInvariant();
                string url = (item.NavigateUrl ?? string.Empty).ToLowerInvariant();
                if (desc == "CONTABILIDAD" || desc == "ASIENTOS CONTABLES" || desc == "ASIENTOS AUTOMATICOS" || desc == "REPORTES CONTABLES"
                    || desc == "PAGO LIQUIDACIONES" || desc == "PAGOS LIQUIDACIONES IVA"
                    || desc == "CONFIGURACION CONTABLE" || desc == "CONFIGURACIÓN CONTABLE"
                    || url.Contains("asientoscontables") || url.Contains("configuracionasientos") || url.Contains("reportescontables") || url.Contains("contabilidadpagosliquidaciones") || url.Contains("configuracioncontable"))
                {
                    RadMenu1.Items.RemoveAt(i);
                }
            }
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
            AgregarItemAlGrupoSiNoExiste(cotizaciones, "Manejo Contable", "~/GestionTributaria/CotizadorManejoContable.aspx");
            RenombrarItemSiExiste(cotizaciones.Items, "Nueva cotizaci\u00F3n", "NUEVA COTIZACI\u00D3N");
            RenombrarItemSiExiste(cotizaciones.Items, "Repositorio de cotizaciones", "REPOSITORIO DE COTIZACIONES");
            RenombrarItemSiExiste(cotizaciones.Items, "Manejo Contable", "MANEJO CONTABLE");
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
                {
                    CompletarGestionesCobranza(moduloCobranza);
                    AgregarItemSiNoExiste(moduloCobranza.Items, "LIQUIDACIONES", "~/GestionTributaria/Liquidaciones.aspx");
                    EliminarItemPorUrl(moduloCobranza.Items, "~/GestionTributaria/Cobranza/AcuerdosPago.aspx");
                    EliminarItemPorTexto(moduloCobranza.Items, "Acuerdos de pago");
                }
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
            EliminarItemPorUrl(moduloCobranza.Items, "~/GestionTributaria/Cobranza/AcuerdosPago.aspx");
            EliminarItemPorTexto(moduloCobranza.Items, "Acuerdos de pago");
            AgregarItemSiNoExiste(moduloCobranza.Items, "Recordatorios", "~/GestionTributaria/Cobranza/Recordatorios.aspx");
            CompletarGestionesCobranza(moduloCobranza);
            AgregarItemSiNoExiste(moduloCobranza.Items, "Reportes de cobranza", "~/GestionTributaria/Cobranza/ReportesCobranza.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "Estado de cuenta", "~/GestionTributaria/Cobranza/EstadoCuenta.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "KPIs de cobranza", "~/GestionTributaria/Cobranza/KpisCobranza.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "Bitacora de cobranza", "~/GestionTributaria/Cobranza/BitacoraCobranza.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "LIQUIDACIONES", "~/GestionTributaria/Liquidaciones.aspx");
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
            bool esExperticia = ObtenerModuloActual().ToUpperInvariant().Contains("EXPERTICIA");
            RadMenuItem servicioCliente = BuscarItemPorTexto(RadMenu1.Items, "EXPERTICIA AL CLIENTE")
                ?? BuscarItemPorTexto(RadMenu1.Items, "EXPERTICIA AI CLIENTE")
                ?? BuscarItemPorTexto(RadMenu1.Items, "SERVICIO AL CLIENTE");
            if (servicioCliente == null)
                return;

            const string urlFacturacionElectronica = "~/GestionTributaria/FacturacionElectronica.aspx";
            const string urlVentasDevueltas = "~/GestionTributaria/PrincipalFlujo.aspx?gestiones=SERVICIO_CLIENTE";
            const string urlDashboard = "~/GestionTributaria/InicioServicioCliente.aspx";
            const string urlCliente360 = "~/GestionTributaria/Xperticia360.aspx";
            const string urlAtencionCliente = "~/GestionTributaria/ServicioClienteCRM.aspx";
            const string urlOrdenesDevueltas = "~/GestionTributaria/OrdenesDevueltas.aspx?area=SERVICIO_CLIENTE";

            // Cuando el módulo actual no es EXPERTICIA, se empareja solo por URL específica
            // para no arrastrar opciones genéricas (ej. "DASHBOARD") de otra área.
            RadMenuItem dashboard = BuscarItemPorUrl(RadMenu1.Items, urlDashboard)
                ?? (esExperticia ? BuscarItemPorTexto(RadMenu1.Items, "DASHBOARD") : null);
            RadMenuItem facturacionElectronica = BuscarItemPorUrl(RadMenu1.Items, urlFacturacionElectronica)
                ?? BuscarItemPorTexto(RadMenu1.Items, "FACTURACIÓN ELECTRÓNICA")
                ?? BuscarItemPorTexto(RadMenu1.Items, "FACTURACION ELECTRONICA");
            RadMenuItem ventasDevueltas = BuscarItemPorUrl(RadMenu1.Items, urlVentasDevueltas)
                ?? (esExperticia ? BuscarItemPorTexto(RadMenu1.Items, "VENTAS DEVUELTAS") : null);
            if (ventasDevueltas != null)
                ventasDevueltas.NavigateUrl = urlVentasDevueltas;
            RadMenuItem cliente360 = BuscarItemPorUrl(RadMenu1.Items, urlCliente360)
                ?? BuscarItemPorTexto(RadMenu1.Items, "CLIENTE 360")
                ?? BuscarItemPorTexto(RadMenu1.Items, "XPERTICIA 360");
            RadMenuItem atencionCliente = BuscarItemPorUrl(RadMenu1.Items, urlAtencionCliente)
                ?? BuscarItemPorTexto(RadMenu1.Items, "ATENCIÓN CLIENTE")
                ?? BuscarItemPorTexto(RadMenu1.Items, "ATENCION CLIENTE");
            RadMenuItem ordenesDevueltas = BuscarItemPorUrl(RadMenu1.Items, urlOrdenesDevueltas)
                ?? BuscarItemPorUrl(servicioCliente.Items, urlOrdenesDevueltas);

            RadMenuItem[] orden = { dashboard, facturacionElectronica, ventasDevueltas, atencionCliente, ordenesDevueltas };
            foreach (RadMenuItem item in orden.Where(a => a != null))
                ExtraerItem(RadMenu1.Items, item);
            if (cliente360 != null)
                ExtraerItem(RadMenu1.Items, cliente360);

            servicioCliente.Items.Clear();
            servicioCliente.Text = "SERVICIO AL CLIENTE";
            if (esExperticia && RadMenu1.Items.IndexOf(servicioCliente) > 0)
            {
                RadMenu1.Items.Remove(servicioCliente);
                RadMenu1.Items.Insert(0, servicioCliente);
            }

            string[] textos = { "DASHBOARD", "FACTURACIÓN ELECTRÓNICA", "VENTAS DEVUELTAS", "ATENCIÓN CLIENTE", "ÓRDENES DEVUELTAS" };
            for (int i = 0; i < orden.Length; i++)
            {
                if (orden[i] == null)
                    continue;
                orden[i].Text = textos[i];
                servicioCliente.Items.Add(orden[i]);
            }

            if (cliente360 != null)
            {
                cliente360.Text = "CLIENTE 360";
                cliente360.NavigateUrl = urlCliente360;
                RadMenu1.Items.Add(cliente360);
            }

            EliminarItemPorTexto(RadMenu1.Items, "Renovacion");
            EliminarItemPorTexto(RadMenu1.Items, "Renovación");
        }

        private void OrdenarMenuServicioCliente()
        {
            if (!ObtenerModuloActual().ToUpperInvariant().Contains("EXPERTICIA"))
                return;

            RadMenuItem servicioCliente = BuscarItemPorTexto(RadMenu1.Items, "SERVICIO AL CLIENTE")
                ?? BuscarItemPorTexto(RadMenu1.Items, "EXPERTICIA AL CLIENTE")
                ?? BuscarItemPorTexto(RadMenu1.Items, "EXPERTICIA AI CLIENTE");
            RadMenuItem renovaciones = RadMenu1.Items.Cast<RadMenuItem>().FirstOrDefault(i =>
                string.Equals((i.Text ?? string.Empty).Trim(), "SERVICIOS RECURRENTES", StringComparison.OrdinalIgnoreCase)
                || string.Equals((i.Text ?? string.Empty).Trim(), "RENOVACIONES", StringComparison.OrdinalIgnoreCase));
            RadMenuItem historialDevueltas = BuscarItemPorTexto(RadMenu1.Items, "HISTORIAL DEVUELTAS");
            RadMenuItem cliente360 = BuscarItemPorUrl(RadMenu1.Items, "~/GestionTributaria/Xperticia360.aspx")
                ?? BuscarItemPorTexto(RadMenu1.Items, "CLIENTE 360")
                ?? BuscarItemPorTexto(RadMenu1.Items, "XPERTICIA 360");
            RadMenuItem solicitudesBaja = BuscarItemPorUrl(RadMenu1.Items, "~/GestionTributaria/BajaServiciosSolicitudes.aspx")
                ?? BuscarItemPorTexto(RadMenu1.Items, "SOLICITUDES DE BAJA");
            RadMenuItem preanalisisIva = BuscarItemPorUrl(RadMenu1.Items, "~/GestionTributaria/PreanalisisIvaProspectos.aspx")
                ?? BuscarItemPorTexto(RadMenu1.Items, "PREANÁLISIS IVA")
                ?? BuscarItemPorTexto(RadMenu1.Items, "PREANALISIS IVA");

            RadMenuItem[] primeros = { servicioCliente, renovaciones, historialDevueltas, cliente360, solicitudesBaja, preanalisisIva };
            var ordenados = new System.Collections.Generic.List<RadMenuItem>();

            foreach (RadMenuItem item in primeros)
            {
                if (item != null && !ordenados.Contains(item))
                {
                    ExtraerItem(RadMenu1.Items, item);
                    ordenados.Add(item);
                }
            }

            foreach (RadMenuItem restante in RadMenu1.Items.Cast<RadMenuItem>().ToList())
            {
                if (!ordenados.Contains(restante))
                    ordenados.Add(restante);
            }

            RadMenu1.Items.Clear();
            foreach (RadMenuItem item in ordenados)
                RadMenu1.Items.Add(item);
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
            ActualizarUrlItemSiExiste("Manejo Contable", "~/GestionTributaria/CotizadorManejoContable.aspx");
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
            string mod = ObtenerModuloActual().ToUpperInvariant();
            if (!mod.Contains("ANALISIS") && !mod.Contains("ADMINIS") && !mod.Contains("GERENCIA"))
                return;

            ActualizarUrlItemSiExiste("FLUJO", "~/GestionTributaria/PrincipalFlujo.aspx");
            ActualizarUrlItemSiExiste("Flujo", "~/GestionTributaria/PrincipalFlujo.aspx");
            ActualizarUrlItemSiExiste("Seguimiento Trámites", "~/GestionTributaria/Seguimiento.aspx");
            ActualizarUrlItemSiExiste("Seguimiento Tramites", "~/GestionTributaria/Seguimiento.aspx");
            ActualizarUrlItemSiExiste("ORDENES DEVOLUCIONES", "~/GestionTributaria/ordenesdevoluciones.aspx");
            ActualizarUrlItemSiExiste("Ordenes Devoluciones", "~/GestionTributaria/ordenesdevoluciones.aspx");
            ActualizarUrlItemSiExiste("\u00D3RDENES DEVOLUCIONES", "~/GestionTributaria/ordenesdevoluciones.aspx");
            ActualizarUrlItemSiExiste("\u00D3rdenes Devoluciones", "~/GestionTributaria/ordenesdevoluciones.aspx");
            ActualizarUrlItemSiExiste("Seguimiento de Trámites", "~/GestionTributaria/Seguimiento.aspx");
            ActualizarUrlItemSiExiste("Seguimiento de Tramites", "~/GestionTributaria/Seguimiento.aspx");
            ActualizarUrlItemSiExiste("Notas y Negociaciones", "~/GestionTributaria/NotasNegociaciones.aspx");
            ActualizarUrlItemSiExiste("NOTAS Y NEGOCIACIONES", "~/GestionTributaria/NotasNegociaciones.aspx");
            ActualizarUrlItemSiExiste("Negociaciones", "~/GestionTributaria/NotasNegociaciones.aspx");
            ActualizarUrlItemSiExiste("NEGOCIACIONES", "~/GestionTributaria/NotasNegociaciones.aspx");
            ActualizarUrlItemSiExiste("Liquidaciones", "~/GestionTributaria/Liquidaciones.aspx");
            ActualizarUrlItemSiExiste("LIQUIDACIONES", "~/GestionTributaria/Liquidaciones.aspx");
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

            const string textoAnalisis = "ÓRDENES EN ANÁLISIS";
            RadMenuItem tramitesAnalisis = BuscarItemPorTexto(analisis.Items, textoAnalisis)
                ?? BuscarItemPorTexto(analisis.Items, "TRÁMITES EN ANÁLISIS");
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
            tramitesAnalisis.Text = textoAnalisis;
        }

                private void AsegurarPosicionNotasNegociaciones()
        {
            if (!AspxMvc.Clases.AccesoAdministrador.PuedeGestionarNegociaciones)
                return;

            RadMenuItem analisis = BuscarItemPorTexto(RadMenu1.Items, "AN\u00C1LISIS") ?? BuscarItemPorTexto(RadMenu1.Items, "ANALISIS");
            if (analisis == null) return;

            string targetUrl = ResolveUrl("~/GestionTributaria/NotasNegociaciones.aspx");

            RadMenuItem notas = BuscarItemPorTexto(RadMenu1.Items, "NEGOCIACIONES")
                ?? BuscarItemPorTexto(RadMenu1.Items, "Negociaciones")
                ?? BuscarItemPorTexto(RadMenu1.Items, "NOTAS Y NEGOCIACIONES")
                ?? BuscarItemPorTexto(RadMenu1.Items, "Notas y Negociaciones")
                ?? BuscarItemPorUrl(RadMenu1.Items, "~/GestionTributaria/NotasNegociaciones.aspx")
                ?? BuscarItemPorUrl(RadMenu1.Items, targetUrl);
            if (notas == null)
            {
                notas = new RadMenuItem("Negociaciones", targetUrl);
            }
            else
            {
                ExtraerItem(RadMenu1.Items, notas);
            }

            notas.Text = "Negociaciones";
            notas.NavigateUrl = targetUrl;
            notas.ToolTip = "Negociaciones";
            notas.CssClass = "side-menu-leaf";

            int indiceAnalisis = RadMenu1.Items.IndexOf(analisis);
            if (indiceAnalisis >= 0)
            {
                int nuevoIndice = indiceAnalisis + 1;
                if (nuevoIndice > RadMenu1.Items.Count) nuevoIndice = RadMenu1.Items.Count;
                RadMenu1.Items.Insert(nuevoIndice, notas);
            }
            else
            {
                RadMenu1.Items.Add(notas);
            }
        }

        private void AsegurarPosicionLiquidacionesCobranza()
        {
            var sesion = HttpContext.Current == null ? null : HttpContext.Current.Session;
            if (sesion == null) return;
            if (!AspxMvc.Clases.AccesoAdministrador.Actual && !AspxMvc.Clases.CobranzaAuthorization.PuedeGestionar(sesion))
                return;

            string modulo = ObtenerModuloActual().ToUpperInvariant();
            if (!modulo.Contains("COBRANZA"))
                return;

            string targetUrl = ResolveUrl("~/GestionTributaria/Liquidaciones.aspx");

            RadMenuItem liq = BuscarItemPorTexto(RadMenu1.Items, "LIQUIDACIONES")
                ?? BuscarItemPorUrl(RadMenu1.Items, "~/GestionTributaria/Liquidaciones.aspx")
                ?? BuscarItemPorUrl(RadMenu1.Items, targetUrl);

            RadMenuItem moduloCobranza = BuscarItemPorTexto(RadMenu1.Items, "Modulo Cobranza")
                ?? BuscarItemPorTexto(RadMenu1.Items, "Modulo de Cobranza")
                ?? BuscarItemPorTexto(RadMenu1.Items, "MODULO COBRANZA")
                ?? BuscarItemPorTexto(RadMenu1.Items, "COBRANZA");

            if (liq == null)
            {
                liq = new RadMenuItem("LIQUIDACIONES", targetUrl);
                int idxCobranza = moduloCobranza == null ? -1 : RadMenu1.Items.IndexOf(moduloCobranza);
                if (idxCobranza >= 0)
                    RadMenu1.Items.Insert(idxCobranza + 1, liq);
                else
                    RadMenu1.Items.Add(liq);
            }
            else
            {
                liq.Text = "LIQUIDACIONES";
                liq.NavigateUrl = targetUrl;
                if (moduloCobranza != null)
                {
                    ExtraerItem(RadMenu1.Items, liq);
                    int idxCobranza = RadMenu1.Items.IndexOf(moduloCobranza);
                    if (idxCobranza >= 0)
                        RadMenu1.Items.Insert(idxCobranza + 1, liq);
                    else
                        RadMenu1.Items.Add(liq);
                }
            }
            liq.ToolTip = "Liquidaciones y Transferencias";
            liq.CssClass = "side-menu-leaf";
        }

        private void OrdenarMenuCobranza()
        {
            if (!ObtenerModuloActual().ToUpperInvariant().Contains("COBRANZA"))
                return;

            RadMenuItem moduloCobranza = BuscarItemPorTexto(RadMenu1.Items, "Modulo Cobranza")
                ?? BuscarItemPorTexto(RadMenu1.Items, "Modulo de Cobranza")
                ?? BuscarItemPorTexto(RadMenu1.Items, "Módulo de Cobranza")
                ?? BuscarItemPorTexto(RadMenu1.Items, "MODULO COBRANZA")
                ?? BuscarItemPorTexto(RadMenu1.Items, "COBRANZA");
            RadMenuItem liquidaciones = BuscarItemPorUrl(RadMenu1.Items, "~/GestionTributaria/Liquidaciones.aspx")
                ?? BuscarItemPorTexto(RadMenu1.Items, "LIQUIDACIONES");
            RadMenuItem ventasDevueltas = BuscarItemPorTexto(RadMenu1.Items, "VENTAS DEVUELTAS");
            RadMenuItem historialDevueltas = BuscarItemPorTexto(RadMenu1.Items, "HISTORIAL DEVUELTAS");
            RadMenuItem cliente360 = BuscarItemPorUrl(RadMenu1.Items, "~/GestionTributaria/Xperticia360.aspx")
                ?? BuscarItemPorTexto(RadMenu1.Items, "CLIENTE 360")
                ?? BuscarItemPorTexto(RadMenu1.Items, "XPERTICIA 360");
            RadMenuItem solicitudesBaja = BuscarItemPorUrl(RadMenu1.Items, "~/GestionTributaria/BajaServiciosSolicitudes.aspx")
                ?? BuscarItemPorTexto(RadMenu1.Items, "SOLICITUDES DE BAJA");

            RadMenuItem[] primeros = { moduloCobranza, liquidaciones, ventasDevueltas, historialDevueltas, cliente360 };
            var ordenados = new System.Collections.Generic.List<RadMenuItem>();

            foreach (RadMenuItem item in primeros)
            {
                if (item != null && !ordenados.Contains(item))
                {
                    ExtraerItem(RadMenu1.Items, item);
                    ordenados.Add(item);
                }
            }

            foreach (RadMenuItem restante in RadMenu1.Items.Cast<RadMenuItem>().ToList())
            {
                if (!object.ReferenceEquals(restante, solicitudesBaja) && !ordenados.Contains(restante))
                    ordenados.Add(restante);
            }

            if (solicitudesBaja != null && !ordenados.Contains(solicitudesBaja))
            {
                ExtraerItem(RadMenu1.Items, solicitudesBaja);
                ordenados.Add(solicitudesBaja);
            }

            RadMenu1.Items.Clear();
            foreach (RadMenuItem item in ordenados)
                RadMenu1.Items.Add(item);
        }

        private void OrdenarMenuComercial()
        {
            if (!string.Equals(ObtenerModuloActual(), "COMERCIAL", StringComparison.OrdinalIgnoreCase))
                return;

            RadMenuItem ventas = BuscarItemPorTexto(RadMenu1.Items, "VENTAS");
            RadMenuItem clientes = BuscarItemPorTexto(RadMenu1.Items, "CLIENTES");
            RadMenuItem cotizaciones = BuscarItemPorTexto(RadMenu1.Items, "COTIZACIONES");
            RadMenuItem crm = BuscarItemPorTexto(RadMenu1.Items, "CRM");
            RadMenuItem pendientes = BuscarItemPorUrl(RadMenu1.Items, "~/GestionTributaria/InicioCoordinador.aspx")
                ?? BuscarItemPorTexto(RadMenu1.Items, "PENDIENTES")
                ?? BuscarItemPorTexto(RadMenu1.Items, "PENDIENTES COORDINADOR");
            RadMenuItem ventasDevueltas = BuscarItemPorTexto(RadMenu1.Items, "VENTAS DEVUELTAS");
            RadMenuItem historialDevueltas = BuscarItemPorTexto(RadMenu1.Items, "HISTORIAL DEVUELTAS");
            RadMenuItem cliente360 = BuscarItemPorUrl(RadMenu1.Items, "~/GestionTributaria/Xperticia360.aspx")
                ?? BuscarItemPorTexto(RadMenu1.Items, "CLIENTE 360")
                ?? BuscarItemPorTexto(RadMenu1.Items, "XPERTICIA 360");
            RadMenuItem solicitudesBaja = BuscarItemPorUrl(RadMenu1.Items, "~/GestionTributaria/BajaServiciosSolicitudes.aspx")
                ?? BuscarItemPorTexto(RadMenu1.Items, "SOLICITUDES DE BAJA");

            RadMenuItem[] primeros = { ventas, clientes, cotizaciones, crm, pendientes, ventasDevueltas, historialDevueltas, cliente360 };
            var ordenados = new System.Collections.Generic.List<RadMenuItem>();

            foreach (RadMenuItem item in primeros)
            {
                if (item != null && !ordenados.Contains(item))
                {
                    ExtraerItem(RadMenu1.Items, item);
                    ordenados.Add(item);
                }
            }

            foreach (RadMenuItem restante in RadMenu1.Items.Cast<RadMenuItem>().ToList())
            {
                if (!object.ReferenceEquals(restante, solicitudesBaja) && !ordenados.Contains(restante))
                    ordenados.Add(restante);
            }

            if (solicitudesBaja != null && !ordenados.Contains(solicitudesBaja))
            {
                ExtraerItem(RadMenu1.Items, solicitudesBaja);
                ordenados.Add(solicitudesBaja);
            }

            RadMenu1.Items.Clear();
            foreach (RadMenuItem item in ordenados)
                RadMenu1.Items.Add(item);
        }

        private void CompletarMenusOrdenesDevoluciones()
        {
            string moduloActual = ObtenerModuloActual();
            bool esServicioCliente = moduloActual.Equals("EXPERTICIA", StringComparison.OrdinalIgnoreCase);

            RadMenuItem ventas = BuscarItemPorTexto(RadMenu1.Items, "VENTAS");
            if (ventas != null)
            {
                if (esServicioCliente)
                    EliminarItemPorUrl(ventas.Items, "~/GestionTributaria/OrdenesDevueltas.aspx?area=COMERCIAL");
                else
                    AgregarItemAlGrupoSiNoExiste(ventas, "ÓRDENES DEVUELTAS", "~/GestionTributaria/OrdenesDevueltas.aspx?area=COMERCIAL");
            }
            RadMenuItem servicio = BuscarItemPorTexto(RadMenu1.Items, "SERVICIO AL CLIENTE")
                ?? BuscarItemPorTexto(RadMenu1.Items, "EXPERTICIA AL CLIENTE") ?? BuscarItemPorTexto(RadMenu1.Items, "EXPERTICIA AI CLIENTE");
            if (servicio != null)
                AgregarItemAlGrupoSiNoExiste(servicio, "ÓRDENES DEVUELTAS", "~/GestionTributaria/OrdenesDevueltas.aspx?area=SERVICIO_CLIENTE");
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
                    bool esRenovaciones = string.Equals((item.NavigateUrl ?? string.Empty).TrimStart('~', '/'), "GestionTributaria/Renovaciones.aspx", StringComparison.OrdinalIgnoreCase);
                    if (esRenovaciones)
                    {
                        item.Text = "Servicios Recurrentes";
                        item.ToolTip = item.Text;
                        item.CssClass = (item.CssClass + " side-renovaciones").Trim();
                    }
                    else item.NavigateUrl = string.Empty;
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
                    if (!string.IsNullOrEmpty(item.NavigateUrl) && item.NavigateUrl.StartsWith("~"))
                    {
                        item.NavigateUrl = ResolveUrl(item.NavigateUrl);
                    }
                    if (Request.QueryString["embedded"] == "1" && !string.IsNullOrEmpty(item.NavigateUrl)
                        && !item.NavigateUrl.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase)
                        && !item.NavigateUrl.StartsWith("#")
                        && !item.NavigateUrl.Contains("embedded="))
                    {
                        item.NavigateUrl += (item.NavigateUrl.Contains("?") ? "&" : "?") + "embedded=1";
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
            {
                string targetUrl = !string.IsNullOrEmpty(url) && url.StartsWith("~") ? ResolveUrl(url) : url;
                if (Request.QueryString["embedded"] == "1" && !string.IsNullOrEmpty(targetUrl)
                    && !targetUrl.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase)
                    && !targetUrl.StartsWith("#")
                    && !targetUrl.Contains("embedded="))
                {
                    targetUrl += (targetUrl.Contains("?") ? "&" : "?") + "embedded=1";
                }
                item.NavigateUrl = targetUrl;
            }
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
