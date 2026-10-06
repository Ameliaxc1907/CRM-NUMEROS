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
    public partial class SiteConfiguracion : System.Web.UI.MasterPage
    {
        private void AsegurarTituloPagina()
        {
            if (string.IsNullOrWhiteSpace(Page.Title))
                Page.Title = "Números Asesores";
        }

        protected string GetUserDisplayName()
        {
            return Convert.ToString(Session["userName"] ?? Session["userId"] ?? "Usuario");
        }

        protected string GetModuleDisplayName()
        {
            return "Configuracion";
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

                    Response.Redirect("../PaginasUsuarios/IngresoSistema.aspx");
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
                    PrepararMenuLateral(RadMenu1.Items, 0);
                    Clases.SidebarOrden.Aplicar(RadMenu1.Items, Convert.ToInt32(Session["tipouser"]));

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
            Clases.SidebarOrden.PromoverHistorialDevueltas(menu);
            Clases.SidebarOrden.CompletarCliente360(menu);
            RadMenu1.DataTextField = "descripcion";
            RadMenu1.DataValueField = "id";
            RadMenu1.DataFieldID = "id";
            RadMenu1.DataFieldParentID = "padre";
            RadMenu1.DataNavigateUrlField = "url";
            RadMenu1.DataSource = menu;
            RadMenu1.DataBind();
        }

        private string ObtenerClaveMenu()
        {
            return "MenuConfig|" + Convert.ToString(Session["tipouser"]) + "|" + Convert.ToString(Session["userId"]);
        }

        private DataTable ObtenerMenuUsuario()
        {
            string cacheKey = ObtenerClaveMenu();
            DataTable menu = Session[cacheKey] as DataTable;
            if (menu != null)
                return menu.Copy();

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
                      AND M.tipo = 'CONFIG'
                ),
                MenuPermitido AS (
                    SELECT id, padre, descripcion, url FROM MenuDirecto
                    UNION ALL
                    SELECT P.id, P.padre, P.descripcion, P.url
                    FROM MENU P
                    INNER JOIN MenuPermitido H
                        ON CONVERT(varchar(20), P.id) = LTRIM(RTRIM(ISNULL(H.padre, '')))
                    WHERE P.tipo = 'CONFIG'
                )
                SELECT DISTINCT id, padre, descripcion, url FROM MenuPermitido
                OPTION (MAXRECURSION 100)";
            menu = sql.EjecutarConsulta(consulta, null).Tables[0];
            Session[cacheKey] = menu.Copy();
            return menu;
        }

        private DataTable ObtenerMenuAdministrador()
        {
            string cacheKey = ObtenerClaveMenu();
            DataTable menu = Session[cacheKey] as DataTable;
            if (menu != null)
                return menu.Copy();

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            menu = sql.EjecutarConsulta("select id,padre,descripcion,url from menu where tipo = 'CONFIG'", null).Tables[0];
            Session[cacheKey] = menu.Copy();
            return menu;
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


        //protected void Unnamed_LoggingOut(object sender, LoginCancelEventArgs e)
        //{
        //    Context.GetOwinContext().Authentication.SignOut();
        //}
    }

}
