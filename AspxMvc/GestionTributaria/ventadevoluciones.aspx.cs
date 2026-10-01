using System;
using System.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class VentaDevoluciones : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Response.Redirect("~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
