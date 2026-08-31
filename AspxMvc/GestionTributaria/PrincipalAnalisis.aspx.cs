using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class PrincipalAnalisis : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
        }

        protected void lnkClientes_Click(object sender, EventArgs e)
        {
            Response.Redirect("/GestionTributaria/PrincipalFlujo.aspx");
        }

        protected void ImgFlujo_Click(object sender, ImageClickEventArgs e)
        {
            Response.Redirect("/GestionTributaria/PrincipalFlujo.aspx");
        }

        protected void imgSeguimientoTramites_Click(object sender, ImageClickEventArgs e)
        {
            Response.Redirect("/GestionTributaria/Seguimiento.aspx");
        }

        protected void lnkSeguimientoTramites_Click(object sender, EventArgs e)
        {
            Response.Redirect("/GestionTributaria/Seguimiento.aspx");
        }

        protected void imgInicio_Click(object sender, ImageClickEventArgs e)
        {
            cargaTipoUsuario();
        }

        protected void lnkInicio_Click(object sender, EventArgs e)
        {
            cargaTipoUsuario();
        }
        void cargaTipoUsuario()
        {
            int idUser = (int)Session["userId"];
            int idTipoUsuario = 0;
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    idTipoUsuario = int.Parse(db.Usuario.Single(a => a.usu_secuencial == idUser).tipoUsuario.ToString());
                }
                catch
                {

                }

            }
            //if (idTipoUsuario == 3)
            //    Response.Redirect("../Principal.aspx");
            //if (idTipoUsuario == 2)
                Response.Redirect("../Principal.aspx");
        }
    }
}
