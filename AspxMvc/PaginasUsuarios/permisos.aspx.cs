using System;
using System.Linq;
using System.Web.UI;

namespace AspxMvc.PaginasUsuarios
{
    public partial class permisos : System.Web.UI.Page
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Page.IsPostBack == false)
            {
                NombreUsuario.Text = Session["NombreUsuario"].ToString();
                idUsuario.Text = Session["idUsuario"].ToString();
                cargaPermisos();
            }
        }
        public void cargaPermisos()
        {
            try
            {
                int userId = Convert.ToInt32(idUsuario.Text);
                Datos.PERMISO p = new Datos.PERMISO();
                p = db.PERMISO.Single(a => a.userId == userId);
                if (p.usuarios == "S")
                    usu.Checked = true;
                else
                    usu.Checked = false;

                if (p.Productos == "S")

                    pro.Checked = true;
                else
                    pro.Checked = false;

                if (p.Emisor == "S")
                    emi.Checked = true;
                else
                    emi.Checked = false;

                if (p.Clientes == "S")
                    cli.Checked = true;
                else
                    cli.Checked = false;

                if (p.Factura == "S")
                    fac.Checked = true;
                else
                    fac.Checked = false;

                if (p.NotaCredito == "S")
                    notcre.Checked = true;
                else
                    notcre.Checked = false;

                if (p.GuiaRemisión == "S")
                    guia.Checked = true;
                else
                    guia.Checked = false;

                if (p.NotaDebito == "S")
                    notdeb.Checked = true;
                else
                    notdeb.Checked = false;

                if (p.Retencion == "S")
                    ret.Checked = true;
                else
                    ret.Checked = false;

            }
            catch
            {


            }

        }

        protected void Button1_Click(object sender, EventArgs e)
        {
            try
            {
                int idUser = Convert.ToInt32(idUsuario.Text);
                Datos.PERMISO p = new Datos.PERMISO();
                p = db.PERMISO.Single(a => a.userId == idUser);
                if (usu.Checked == true)
                    p.usuarios = "S";
                else
                    p.usuarios = "N";

                if (pro.Checked == true)
                    p.Productos = "S";
                else
                    p.Productos = "N";

                if (emi.Checked == true)
                    p.Emisor = "S";
                else
                    p.Emisor = "N";

                if (cli.Checked == true)
                    p.Clientes = "S";
                else
                    p.Clientes = "N";

                if (fac.Checked == true)
                    p.Factura = "S";
                else
                    p.Factura = "N";

                if (notcre.Checked == true)
                    p.NotaCredito = "S";
                else
                    p.NotaCredito = "N";

                if (notdeb.Checked == true)
                    p.NotaDebito = "S";
                else
                    p.NotaDebito = "N";

                if (guia.Checked == true)
                    p.GuiaRemisión = "S";
                else
                    p.GuiaRemisión = "N";
                if (ret.Checked == true)
                    p.Retencion = "S";
                else
                    p.Retencion = "N";
                //p.userId = Convert.ToInt32(Session["userId"]);
                try
                {
                    db.SaveChanges();
                    ClientScript.RegisterClientScriptBlock(GetType(), "mensaje", "alert('Transacción Exitosa');", true);

                }
                catch
                {
                    ClientScript.RegisterClientScriptBlock(GetType(), "mensaje", "alert('Error al grabar los permisos. Comuníquese con el administrador del sistema');", true);

                }

            }
            catch
            {
            }

        }
    }
}