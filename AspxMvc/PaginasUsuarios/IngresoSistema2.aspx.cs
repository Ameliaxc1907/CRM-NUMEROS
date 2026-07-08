using AspxMvc.Clases;
using System;
using System.Data;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
namespace AspxMvc.PaginasUsuarios2
{
    public partial class ingreso : System.Web.UI.Page
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();

        protected void Button1_Click(object sender, EventArgs e)
        {
            //ValidaLicencia vl = new ValidaLicencia();
            //if (vl.validaAcceso() == false) {
            //    ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Error con el número de licencias, por favor comuníquese con Enlace Central para solucionar el inconveniente, www.enlacecentral.net - 0983315159');", true);
            //    return;
            //}
            valida v = new valida();
            Administracion ingreso = new Administracion();
            int userId = ingreso.datosLogin(userName.Text, password.Text);
            if (userId == 0)
            {

                ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Usuario o clave invalidos');", true);
            }
            else
            {
                try
                {
                    Session["idBodega"] = db.PRODUCTOBODEGAS.Single(a => a.principal == true).idBodega;
                }
                catch
                {
                    Session["idBodega"] = 1;
                }
                Session["userName"] = userName.Text;
                Session["userId"] = userId;
                var emi = db.EMISOR.ToList();
                foreach (Datos.EMISOR em in emi)
                {
                    Session["ambiente"] = em.TIPO_AMBIENTE;
                    Session["emision"] = em.tipoEmision;
                    Session["idEmpresa"] = Convert.ToInt32(em.idEmpresa);

                }

                int idCaja = 0;
                Session["idSucursal"] = 1;
                var usu = db.Usuario.Where(a => a.usu_secuencial == userId).ToList();
                foreach (Datos.Usuario us in usu)
                {
                    Session["idSucursal"] = us.idSucursal;
                    idCaja = (int)us.idCaja;
                    Session["tipouser"] = v.validaNumInt(us.tipoUsuario.ToString());
                }

                var caj = db.CAJA.Where(a => a.numCaja == idCaja).ToList();
                foreach (Datos.CAJA ca in caj)
                {
                    Session["serie"] = ca.serie;
                    Session["serieCompras"] = ca.serieCompras;
                    Session["serieGuia"] = ca.serieGuia;
                    Session["caja"] = ca.numCaja;
                    Session["serieNotasCred"] = ca.serieNotasCred;
                }
                int idSucursal = (int)Session["idSucursal"];
                var suc = db.SUCURSAL.Where(a => a.idSucursal == idSucursal).ToList();
                foreach (Datos.SUCURSAL su in suc)
                {
                    Session["sucursal"] = su.Sucursal1;
                }
                Datos.PARAMETROSGLOBALES online = db.PARAMETROSGLOBALES.Single();
                Session["online"] = online.online;
                //Session.Add("Sucursal", Valor);
               // if (cargaAlertas() == false)
                    Response.Redirect("../Home/Index");
                //else
                //    Response.Redirect("/GestionTributaria/Alertas.aspx");
                //Response.Redirect("empresa.aspx");

            }
        }
        Boolean cargaAlertas()
        {
            int idUser = (int)Session["userId"];
            DataTable dt;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string consulta = "SELECT GTFLUJOESTADO.sec, CLIENTES.nombreRazonSocial as Cliente, GTSERVICIOS.descripcion as Servicio, GTFLUJOESTADO.fechaEmisor, GTFLUJOESTADO.mensajeEmisor, GTFLUJOESTADO.mensajeReceptor" +
                     " FROM            GTSERVICIOS INNER JOIN" +
                     " GTCLIENTESSERVICIOS ON GTSERVICIOS.idServicio = GTCLIENTESSERVICIOS.idServicio INNER JOIN" +
                            " GTFLUJOESTADO ON GTCLIENTESSERVICIOS.sec = GTFLUJOESTADO.idServicioFlujo INNER JOIN" +
                            " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente where idReceptor = " + idUser;

            dt = sql.EjecutarConsulta(consulta, null).Tables[0];
            if (dt.Rows.Count > 0)
            {
                return true;
            }
            return false;
        }
        protected void RadioButton1_CheckedChanged(object sender, EventArgs e)
        {

        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Encriptar en = new Encriptar();
            if (Page.IsPostBack == false)
            {
                Session.Clear();
                if (Request.QueryString["user"] != null)
                {
                    userName.Text = Request.QueryString["user"];
                    password.Text = en.DesencriptarCadenaDeCaracteres(Request.QueryString["id"], "perishairport");
                    Button1_Click(null, null);
                }

            }
        }



    }
}