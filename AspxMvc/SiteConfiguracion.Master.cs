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
            RadMenu1.DataTextField = "descripcion";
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
            menu = sql.EjecutarConsulta("select id,padre,descripcion,url from menu, menuAcceso where mac_idmenu= id and mac_idUser = " + Session["userId"] + " AND tipo = 'CONFIG'", null).Tables[0];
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
