using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;


namespace AspxMvc
{
    public partial class SiteMaster : MasterPage
    {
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
                case "EXPERTICIA": return "Experticia";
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

        protected bool MostrarBotonAgendaCabecera()
        {
            return !ObtenerModuloActual().ToUpperInvariant().Contains("ADMINISTRATIVO");
        }

        protected void Page_Load(object sender, EventArgs e)
        {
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
                    CompletarMenuCobranza();
                    NormalizarMenuLateral();
                    PrepararMenuLateral(RadMenu1.Items, 0);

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
            if (menu != null)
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

            RadMenuItem crm = BuscarItemPorTexto(RadMenu1.Items, "CRM Comercial");
            if (crm == null)
            {
                crm = new RadMenuItem("CRM Comercial");
                RadMenu1.Items.Add(crm);
            }

            AgregarItemSiNoExiste(crm.Items, "Dashboard", "~/Principal.aspx");
            RadMenuItem oportunidades = BuscarItemPorTexto(crm.Items, "Oportunidades");
            if (oportunidades != null)
                oportunidades.Text = "CRM";
            AgregarItemSiNoExiste(crm.Items, "CRM", "~/GestionTributaria/Oportunidades.aspx");
            AgregarItemSiNoExiste(crm.Items, "Prospectos", "~/GestionTributaria/Ordenes.aspx");

            RadMenuItem clientes = BuscarItemPorTexto(crm.Items, "Clientes");
            if (clientes == null)
            {
                clientes = new RadMenuItem("Clientes");
                crm.Items.Add(clientes);
            }
            AgregarItemSiNoExiste(clientes.Items, "Crear cliente", "~/Mantenimientos/Clientes.aspx");
            AgregarItemSiNoExiste(clientes.Items, "Editar cliente", "~/GestionTributaria/GTCLIENTESEDICION.aspx");
            AgregarItemSiNoExiste(clientes.Items, "Consultar clientes", "~/GestionTributaria/ClientesReporte.aspx");

            AgregarItemSiNoExiste(crm.Items, "Cotizaciones", "~/GestionTributaria/GTVENTAS.aspx?modo=COTIZACION");
            AgregarItemSiNoExiste(crm.Items, "Ventas", "~/GestionTributaria/GTVENTAS.aspx");

            RadMenuItem reportes = BuscarItemPorTexto(crm.Items, "Reportes");
            if (reportes == null)
            {
                reportes = new RadMenuItem("Reportes");
                crm.Items.Add(reportes);
            }
            AgregarItemSiNoExiste(reportes.Items, "Clientes", "~/GestionTributaria/ClientesReporte.aspx");
            AgregarItemSiNoExiste(reportes.Items, "Ventas", "~/GestionTributaria/VentasConsultas.aspx");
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
            AgregarItemSiNoExiste(gestiones.Items, "REGISTRO DE PAGOS",
                "~/GestionTributaria/Cobranza/RegistroPago.aspx");
        }

        private void CompletarMenuCobranza()
        {
            string modulo = ObtenerModuloActual();
            if (!modulo.ToUpperInvariant().Contains("COBRANZA"))
                return;

            RadMenuItem moduloCobranza = BuscarItemPorTexto(RadMenu1.Items, "Modulo Cobranza")
                ?? BuscarItemPorTexto(RadMenu1.Items, "Modulo de Cobranza")
                ?? BuscarItemPorTexto(RadMenu1.Items, "Módulo de Cobranza");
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
            AgregarItemSiNoExiste(moduloCobranza.Items, "Registro de pagos", "~/GestionTributaria/Cobranza/RegistroPago.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "Reportes de cobranza", "~/GestionTributaria/Cobranza/ReportesCobranza.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "Estado de cuenta", "~/GestionTributaria/Cobranza/EstadoCuenta.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "KPIs de cobranza", "~/GestionTributaria/Cobranza/KpisCobranza.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "Cierre del dia", "~/GestionTributaria/Cobranza/CierreDia.aspx");
            AgregarItemSiNoExiste(moduloCobranza.Items, "Bitacora de cobranza", "~/GestionTributaria/Cobranza/BitacoraCobranza.aspx");
            foreach (RadMenuItem item in moduloCobranza.Items)
                item.Text = (item.Text ?? "").ToUpperInvariant();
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

            RadMenuItem dashboard = BuscarItemPorTexto(RadMenu1.Items, "EXPERTICIA AL CLIENTE");
            if (dashboard == null)
                return;

            dashboard.Text = "DASHBOARD";
            dashboard.NavigateUrl = "~/GestionTributaria/InicioServicioCliente.aspx";
            dashboard.Items.Clear();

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
            ActualizarUrlItemSiExiste("VENTA DEVOLUCIONES", "~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES");
            ActualizarUrlItemSiExiste("Venta Devoluciones", "~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES");
            ActualizarUrlItemSiExiste("VENTAS DEVOLUCIONES", "~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES");
            ActualizarUrlItemSiExiste("Ventas Devoluciones", "~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES");
        }

        private void NormalizarMenuLateral()
        {
            PromoverHijosPorTexto(RadMenu1.Items, "CRM Comercial");
            PromoverHijosPorTexto(RadMenu1.Items, "Nueva Venta");
            EliminarItemPorTexto(RadMenu1.Items, "Nueva Venta");
            if (ObtenerModuloActual().ToUpperInvariant().Contains("COBRANZA"))
                ConvertirSubmenuCobranzaAMayusculas();
            ConvertirMenuAdministrativoAMayusculas();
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
