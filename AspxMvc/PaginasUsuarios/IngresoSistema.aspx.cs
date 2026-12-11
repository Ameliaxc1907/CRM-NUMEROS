using AspxMvc.Clases;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.PaginasUsuarios
{
    public partial class ingreso : System.Web.UI.Page
    {
        protected void Button1_Click(object sender, EventArgs e)
        {
            valida v = new valida();
            Administracion ingreso = new Administracion();
            int userId = ingreso.datosLogin(userName.Text, password.Text);
            if (userId == 0)
            {
                ClientScript.RegisterClientScriptBlock(GetType(), "mensaje", "alert('Usuario o clave invalidos');", true);
            }
            else
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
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
                }

                string tipoUserStr = Convert.ToString(Session["tipouser"] ?? "0");
                if (tipoUserStr != "1" && tipoUserStr != "17")
                {
                    try
                    {
                        Clases.sqlMetodos sqlPerm = new Clases.sqlMetodos();
                        string qMod = @"SELECT TOP 1 M.tipo 
                                        FROM dbo.MENUACCESO A 
                                        INNER JOIN dbo.MENU M ON M.id = A.mac_idmenu 
                                        WHERE A.mac_idUser = " + userId + @" 
                                        GROUP BY M.tipo 
                                        ORDER BY COUNT(*) DESC";
                        var dsMod = sqlPerm.EjecutarConsulta(qMod, null);
                        if (dsMod != null && dsMod.Tables.Count > 0 && dsMod.Tables[0].Rows.Count > 0)
                        {
                            string modAcceso = Convert.ToString(dsMod.Tables[0].Rows[0]["tipo"]).Trim().ToUpperInvariant();
                            if (!string.IsNullOrEmpty(modAcceso))
                            {
                                Session["modulo"] = modAcceso;
                                Response.Redirect("../Comercial/Index");
                                return;
                            }
                        }
                    }
                    catch { }
                }

                if (Session["tipouser"].ToString() == "10" || Session["tipouser"].ToString() == "4")
                {
                    Session["modulo"] = "ANALISIS";
                    Response.Redirect("../Comercial/Index");
                }
                if (Session["tipouser"].ToString() == "2" || Session["tipouser"].ToString() == "3")
                {
                    Session["modulo"] = "COMERCIAL";
                    Response.Redirect("../Comercial/Index");
                }
                if (Session["tipouser"].ToString() == "5" || Session["tipouser"].ToString() == "8")
                {
                    Session["modulo"] = "EXPERTICIA";
                    Response.Redirect("../Comercial/Index");
                }
                if (Session["tipouser"].ToString() == "14")
                {
                    Session["modulo"] = "COBRANZA";
                    Response.Redirect("../Comercial/Index");
                }
                if (Session["tipouser"].ToString() == "15")
                {
                    Session["modulo"] = "LEGAL";
                    Response.Redirect("../Comercial/Index");
                }
                if (Session["tipouser"].ToString() == "6" || Session["tipouser"].ToString() == "16")
                {
                    Session["modulo"] = "CONTABILIDAD";
                    Response.Redirect("../Comercial/Index");
                }
                if (Session["tipouser"].ToString() == "1")
                {
                    Session["modulo"] = "ADMINISRTADOR";
                    Response.Redirect("../home/Index");
                }
                if (Session["tipouser"].ToString() == "13")
                {
                    Session["modulo"] = "GERENCIA";
                    Response.Redirect("../Comercial/Index");
                }
                if (Session["tipouser"].ToString() == "7")
                {
                    Session["modulo"] = "ADMINISTRATIVO";
                    Response.Redirect("../Comercial/Index");
                }
                if (Session["tipouser"].ToString() == "17")
                {
                    Session["modulo"] = "ADMINISRTADOR";
                    Response.Redirect("../home/Index");
                }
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
            return dt.Rows.Count > 0;
        }

        protected void RadioButton1_CheckedChanged(object sender, EventArgs e)
        {
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Encriptar en = new Encriptar();
            if (Page.IsPostBack == false)
            {
                // Cuando una página interna detecta una sesión vencida, el login puede llegar a
                // cargarse dentro del iframe principal de Comercial. Si se autentica ahí, Home o
                // Comercial se vuelven a cargar dentro del iframe y aparecen dos cabeceras.
                // Sacar siempre el login a la ventana principal evita cualquier shell anidado.
                ClientScript.RegisterStartupScript(
                    GetType(),
                    "loginTopWindow",
                    "if(window.top!==window.self){window.top.location.replace(window.location.href);}",
                    true);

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