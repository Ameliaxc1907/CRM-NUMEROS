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

            if (string.Equals(Request.AppRelativeCurrentExecutionFilePath,
                "~/GestionTributaria/InicioCoordinador.aspx",
                StringComparison.OrdinalIgnoreCase))
            {
                Response.Redirect("~/GestionTributaria/PrincipalFlujo.aspx");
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
                    CompletarMenuComercial();
                    CompletarMenuGestiones();
                    CompletarAccesosCotizaciones();
                    CompletarAccesosClientes();
                    CompletarMenuCobranza();
                    ReubicarRenovacionEnServicioCliente();
                    ConfigurarDashboardServicioCliente();
                    ConservarSoloModuloCobranza();
                    RepararEnlacesComerciales();
                    NormalizarMenuLateral();
                    LimitarMenuFlujoAnalisis();
                    CompletarAccesoOportunidadTramite();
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

        protected override void OnPreRender(EventArgs e)
        {
            // MENUACCESO puede volver a enlazar el menú después de Page_Load.
            // Se elimina al final del ciclo para que "Cierre del día" no pueda mostrarse.
            OcultarCierreDiaCobranza();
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
            RadMenu1.DataTextField = "descripcion";
            RadMenu1.DataFieldID = "id";
            RadMenu1.DataFieldParentID = "padre";
            RadMenu1.DataNavigateUrlField = "url";
            RadMenu1.DataSource = menu;
            RadMenu1.DataBind();
        }

        private string ObtenerClaveMenu()
        {
            return "MenuLateral|" + Convert.ToString(Session["tipouser"]) + "|" + Convert.ToString(Session["userId"]) + "|" + ObtenerModuloActual();
        }

        private DataTable ObtenerMenuUsuario()
        {
            string cacheKey = ObtenerClaveMenu();
            DataTable menu = Session[cacheKey] as DataTable;
            if (menu != null && menu.Rows.Count > 0)
                return menu.Copy();

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string modulo = ObtenerModuloActual();
            menu = sql.EjecutarConsulta(
                "select id,padre,descripcion,url from menu, menuAcceso where mac_idmenu= id and mac_idUser = " + Session["userId"] + " AND tipo = '" + modulo + "'",
                null).Tables[0];
            Session[cacheKey] = menu.Copy();
            return menu;
        }

        private DataTable ObtenerMenuAdministrador()
        {
            string cacheKey = ObtenerClaveMenu();
            DataTable menu = Session[cacheKey] as DataTable;
            if (menu != null && menu.Rows.Count > 0)
                return menu.Copy();

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string modulo = ObtenerModuloActual();
            menu = sql.EjecutarConsulta(
                "select id,padre,descripcion,url from menu WHERE TIPO = '" + modulo + "'",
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
                AgregarItemSiNoExiste(RadMenu1.Items, "VENTAS DEVUELTAS",
                    "~/GestionTributaria/PrincipalFlujo.aspx?gestiones=SERVICIO_CLIENTE");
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
            AgregarItemAlGrupoSiNoExiste(gestiones, "VENTAS DEVUELTAS",
                "~/GestionTributaria/PrincipalFlujo.aspx?gestiones=COMERCIAL");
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

            RadMenuItem dashboard = BuscarItemPorTexto(RadMenu1.Items, "EXPERTICIA AL CLIENTE");
            if (dashboard == null)
            {
                dashboard = new RadMenuItem();
                RadMenu1.Items.Insert(0, dashboard);
            }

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
            ActualizarUrlItemSiExiste("Repositorio de cotizaciones", "~/GestionTributaria/RepositorioCotizaciones.aspx");

            RadMenuItem cliente360 = BuscarItemPorTexto(RadMenu1.Items, "CLIENTE 360")
                ?? BuscarItemPorTexto(RadMenu1.Items, "XPERTICIA 360")
                ?? BuscarItemPorTexto(RadMenu1.Items, "NOVEDADES");
            if (cliente360 == null)
            {
                cliente360 = new RadMenuItem("CLIENTE 360");
                RadMenu1.Items.Add(cliente360);
            }
            else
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
            if (ObtenerModuloActual().ToUpperInvariant().Contains("COMERCIAL"))
            {
                EliminarItemPorTexto(RadMenu1.Items, "Pendientes Coordinador");
                //AgregarAccesoOportunidades();
                ConservarSoloMenuComercial();
            }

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
            EliminarItemPorTexto(RadMenu1.Items, "Flujo Trámites");
            EliminarItemPorTexto(RadMenu1.Items, "Flujo Tramites");
            EliminarItemPorTexto(RadMenu1.Items, "Órdenes de Stand");
            EliminarItemPorTexto(RadMenu1.Items, "Ordenes de Stand");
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
            string[] permitidos = { "VENTAS", "CLIENTES", "SERVICIOS", "COTIZACIONES", "NOVEDADES", "CLIENTE 360", "XPERTICIA 360", "CRM", "GESTIONES" };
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
