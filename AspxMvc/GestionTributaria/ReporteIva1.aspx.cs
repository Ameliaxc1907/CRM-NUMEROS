using AspxMvc.Clases;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class ReporteIva1 : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                try
                {
                    lblIdCli.Text = Session["idCliente"].ToString();
                    int idCli = v.validaNumInt(lblIdCli.Text);
                    int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                    lblIdServicio.Text = Session["idServicio"].ToString();
                    lblIdMovimiento.Text = Session["idMovimiento"].ToString();

                    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        try
                        {
                            int idMovi = v.validaNumInt(lblIdMovimiento.Text);
                            Datos.GTINICIAL ini = new Datos.GTINICIAL();
                            ini = db.GTINICIAL.Single(a => a.sec == idMovi);
                            lblAnio.Text = ini.anio.ToString();
                        }
                        catch
                        {


                        }

                    }
                    cargaMeses();
                }
                catch
                {

                }
              
            }
        }
        void cargaMeses()
        {

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int anio = v.validaNumInt(lblAnio.Text);
                int idCli = v.validaNumInt(lblIdCli.Text);
                List<ReporteTotal> l = new List<ReporteTotal>();
                var ini = db.GTPERIODICIDADTIPO.Where(a => a.idPeriodoTipo <= 12).OrderBy(a => a.idPeriodoTipo);
                ReporteTotal m = new ReporteTotal();

                foreach (var a in ini)
                {

                    sqlMetodos sql = new sqlMetodos();
                    DataTable dt = sql.EjecutarConsulta("select sum(base) from gtingresos where MONTH(fechaEmision) = " + a.idPeriodoTipo + " and idCliente = " + lblIdCli.Text + " and year(fechaEmision) = " + lblAnio.Text + " and estado = 'true'", null).Tables[0];
                    m.NumMes = a.idPeriodoTipo;
                    m.Mes = a.descripcion;
                    try
                    {
                        m.Ingresos = v.validaNum(dt.Rows[0][0].ToString());

                    }
                    catch
                    {
                        m.Ingresos = 0;

                    }
                    dt = sql.EjecutarConsulta("select sum(base) from gtCompras where MONTH(fechaEmision) = " + a.idPeriodoTipo + " and idCliente = " + lblIdCli.Text + " and year(fechaEmision) = " + lblAnio.Text + " and estado = 'true'", null).Tables[0];
                  
                    try
                    {
                        m.Compras = v.validaNum(dt.Rows[0][0].ToString());

                    }
                    catch
                    {
                        m.Compras = 0;

                    }
                    
                     dt = sql.EjecutarConsulta("select sum(baseRet) from gtingresoRete where MONTH(fechaEmision) = " + a.idPeriodoTipo + " and idCliente = " + lblIdCli.Text + " and year(fechaEmision) = " + lblAnio.Text + " and estado = 'true' and tipo = 'RENTA'", null).Tables[0];
                  
                    try
                    {
                        m.RetRenta = v.validaNum(dt.Rows[0][0].ToString());

                    }
                    catch
                    {
                        m.RetRenta = 0;

                    }
                    dt = sql.EjecutarConsulta("select sum(baseRet) from gtingresoRete where MONTH(fechaEmision) = " + a.idPeriodoTipo + " and idCliente = " + lblIdCli.Text + " and year(fechaEmision) = " + lblAnio.Text + " and estado = 'true' and tipo = 'IVA'", null).Tables[0];

                    try
                    {
                        m.RetIva = v.validaNum(dt.Rows[0][0].ToString());

                    }
                    catch
                    {
                        m.RetIva = 0;

                    }

                    l.Add(m);
                    m = new ReporteTotal();
                }
                rdgMeses.DataSource = l;
                rdgMeses.DataBind();

                RadChart2.DataSource = l;
                RadChart2.DataBind();


            }
        }
        class ReporteTotal
        {
            int numMes;
            string mes;
            decimal ingresos;
            decimal compras;
            decimal retRenta;
            decimal retIva;

            public int NumMes { get => numMes; set => numMes = value; }
            public string Mes { get => mes; set => mes = value; }
            public decimal Ingresos { get => ingresos; set => ingresos = value; }
            public decimal Compras { get => compras; set => compras = value; }
            public decimal RetRenta { get => retRenta; set => retRenta = value; }
            public decimal RetIva { get => retIva; set => retIva = value; }
        }
    }
}
