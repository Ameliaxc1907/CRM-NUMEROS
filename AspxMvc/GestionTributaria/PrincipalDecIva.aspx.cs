using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class PrincipalDecIva : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                
                ltrVentas.Text = @"<iframe width =""100%"" src=inicioSinMaster.aspx></iframe>";
            }
        }
        protected void RadTabStrip1_TabClick1(object sender, RadTabStripEventArgs e)
        {
            ltrCompras.Text = "";
            ltrDdeclaracion.Text = "";
            ltrReportes.Text = "";
            ltrVentas.Text = "";
            if (RadTabStrip1.SelectedIndex == 0)
            {
                ltrInicio.Text = @"<iframe width =""100%"" src=inicioSinMaster.aspx></iframe>";

            }
            if (RadTabStrip1.SelectedIndex == 1)
            {
                ltrVentas.Text = @"<iframe width =""100%"" src=ingresos.aspx></iframe>";

            }
            if (RadTabStrip1.SelectedIndex == 2)
            {
                ltrCompras.Text = @"<iframe width =""100%"" src=compras.aspx></iframe>";

            }
            if (RadTabStrip1.SelectedIndex == 3)
            {
                ltrDdeclaracion.Text = @"<iframe width =""100%"" src=DeclaracionIva.aspx></iframe>";

            }
        }
    }
}
