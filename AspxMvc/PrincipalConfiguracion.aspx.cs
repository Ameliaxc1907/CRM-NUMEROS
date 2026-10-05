using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc
{
    public partial class PrincipalConfiguracion : System.Web.UI.Page
    {
        protected HyperLink FirmasCorreoLink;
        protected void Page_Load(object sender, EventArgs e)
        {
            FirmasCorreoLink.Visible = Convert.ToString(Session["tipouser"]) == "1";
        }
    }
}