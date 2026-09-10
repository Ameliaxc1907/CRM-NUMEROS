using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class DeclaracionIva : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {

            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                lblIdMovimiento.Text = Session["idMovimiento"].ToString();
                cargaTipoPeriodo();
                cargaIvaDeclaracion();
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                    int idCliente = v.validaNumInt(ini.idCli.ToString());
                    int mes = v.validaNumInt(ini.desdeMesNum.ToString());
                    int anio = v.validaNumInt(ini.anio.ToString());


                    if (mes < 13)
                    {
                        calcularCampos();
                    }
                    else
                    {

                        int periodoCalculo = 14;
                        if (ini.desdeMes == "PRIMER SEMESTRE")
                        {
                            txtAnioInicio.Text = anio.ToString();
                            ddlMesInicio.SelectedValue = "13";
                            periodoCalculo = 13;
                        }
                        else
                        {
                            txtAnioInicio.Text = anio.ToString();
                            ddlMesInicio.SelectedValue = "14";
                        }
                        calcularCampos6Meses(periodoCalculo, anio, idCliente);
                    }
                }
                grabaIvaDec();
            }
        }
        void cargaIvaDeclaracion()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    c119.Text = iv.c119.ToString();
                    c904.Text = iv.c904.ToString();
                    c423.Text = iv.c423.ToString();
                    c424.Text = iv.c424.ToString();
                    c442.Text = iv.c442.ToString();
                    c443.Text = iv.c443.ToString();
                    c453.Text = iv.c453.ToString();
                    c526.Text = iv.c526.ToString();
                    c527.Text = iv.c527.ToString();
                    c543.Text = iv.c543.ToString();
                    c563.Text = iv.c563.ToString();
                    c604.Text = iv.c604.ToString();
                    c607.Text = iv.c607.ToString();
                    c608.Text = iv.c608.ToString();
                    c610.Text = iv.c610.ToString();
                    c611.Text = iv.c611.ToString();
                    c612.Text = iv.c612.ToString();
                    c614.Text = iv.c614.ToString();
                    c615.Text = iv.c615.ToString();
                    c617.Text = iv.c617.ToString();
                    c618.Text = iv.c618.ToString();
                    c619.Text = iv.c619.ToString();
                    c621.Text = iv.c621.ToString();
                    c622.Text = iv.c622.ToString();
                    c700.Text = iv.c700.ToString();
                    c701.Text = iv.c701.ToString();
                    c702.Text = iv.c702.ToString();
                    c721.Text = iv.c721.ToString();
                    c723.Text = iv.c723.ToString();
                    c725.Text = iv.c725.ToString();
                    c727.Text = iv.c727.ToString();
                    c729.Text = iv.c729.ToString();
                    c731.Text = iv.c731.ToString();
                    c800.Text = iv.c800.ToString();
                    c802.Text = iv.c802.ToString();
                    c903.Text = iv.c903.ToString();
                    c904.Text = iv.c904.ToString();
                    lblNumPeriodos.Text = iv.numPeriodos.ToString();
                }
                catch
                {

                }

            }
        }
        void grabaIvaDec()
        {
            Boolean grabar = false;
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    grabar = false;
                }
                catch
                {
                    grabar = true;
                }
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                iv.idCliente = ini.idCli;
                lblIdCli.Text = ini.idCli.ToString();
                iv.c119 = v.validaNum(c119.Text);
                iv.c904 = v.validaNum(c904.Text);
                iv.c423 = v.validaNum(c423.Text);
                iv.c424 = v.validaNum(c424.Text);
                iv.c442 = v.validaNum(c442.Text);
                iv.c443 = v.validaNum(c443.Text);
                iv.c453 = v.validaNum(c453.Text);
                iv.c526 = v.validaNum(c526.Text);
                iv.c527 = v.validaNum(c527.Text);
                iv.c543 = v.validaNum(c543.Text);
                iv.c563 = v.validaNum(c563.Text);
                iv.c604 = v.validaNum(c604.Text);
                iv.c607 = v.validaNum(c607.Text);
                iv.c608 = v.validaNum(c608.Text);
                iv.c610 = v.validaNum(c610.Text);
                iv.c611 = v.validaNum(c611.Text);
                iv.c612 = v.validaNum(c612.Text);
                iv.c614 = v.validaNum(c614.Text);
                iv.c615 = v.validaNum(c615.Text);
                iv.c617 = v.validaNum(c617.Text);
                iv.c618 = v.validaNum(c618.Text);
                iv.c619 = v.validaNum(c619.Text);
                iv.c621 = v.validaNum(c621.Text);
                iv.c622 = v.validaNum(c622.Text);
                iv.c700 = v.validaNum(c700.Text);
                iv.c701 = v.validaNum(c701.Text);
                iv.c702 = v.validaNum(c702.Text);
                iv.c721 = v.validaNum(c721.Text);
                iv.c723 = v.validaNum(c723.Text);
                iv.c725 = v.validaNum(c725.Text);
                iv.c727 = v.validaNum(c727.Text);
                iv.c729 = v.validaNum(c729.Text);
                iv.c731 = v.validaNum(c731.Text);
                iv.c800 = v.validaNum(c800.Text);
                iv.c802 = v.validaNum(c802.Text);
                iv.c903 = v.validaNum(c903.Text);
                iv.c904 = v.validaNum(c904.Text);
                iv.c485 = v.validaNum(c485.Text);
                if (grabar == true)
                {

                    iv.numPeriodos = v.validaNumInt(lblNumPeriodos.Text);
                    db.GTDECLARACIONIVA.Add(iv);
                }
                db.SaveChanges();
            }
        }
        void cargaTipoPeriodo()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlMesInicio.DataSource = db.GTPERIODICIDADTIPO.ToList();
                ddlMesInicio.DataTextField = "descripcion";
                ddlMesInicio.DataValueField = "idPeriodoTipo";
                ddlMesInicio.DataBind();
            }
        }
        void calcularCampos6Meses(int periodo, int anio, int idCli)
        {
            DateTime fecInicial;
            DateTime fecFinal;
            if (periodo >= 1 && periodo <= 12)
            {
                fecInicial = new DateTime(anio, periodo, 1, 0, 0, 0);
                fecFinal = new DateTime(anio, periodo, DateTime.DaysInMonth(anio, periodo), 23, 59, 59);
            }
            else if (periodo == 13)
            {
                fecInicial = Convert.ToDateTime(anio + "/01" + "/01 00:00:00");
                fecFinal = Convert.ToDateTime(anio + "/06" + "/30 23:59:59");
            }
            else
            {
                fecInicial = Convert.ToDateTime(anio + "/07" + "/01 00:00:00");
                fecFinal = Convert.ToDateTime(anio + "/12" + "/30 23:59:59");
            }
            //int idCli = v.validaNumInt(lblIdCli.Text);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                //ingresos
                c401.Text = db.GTINGRESOS.Where(a => a.casilla == "401" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c411.Text = (v.validaNum(c401.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "411" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c421.Text = (decimal.Round(v.validaNum(c411.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva401 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "401" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                decimal iva411 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "411" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                c421.Text = Convert.ToString(iva401 - iva411);

                c402.Text = db.GTINGRESOS.Where(a => a.casilla == "402" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c412.Text = (v.validaNum(c402.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "412" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c422.Text = (decimal.Round(v.validaNum(c412.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva402 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "402" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                decimal iva412 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "412" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                c422.Text = Convert.ToString(iva402 - iva412);


                c410.Text = db.GTINGRESOS.Where(a => a.casilla == "410" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c420.Text = (v.validaNum(c410.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "420" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c430.Text = (decimal.Round(v.validaNum(c420.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva410 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "410" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                decimal iva420 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "420" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                c430.Text = Convert.ToString(iva410 - iva420);

                c425.Text = db.GTINGRESOS.Where(a => a.casilla == "425" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c435.Text = (v.validaNum(c425.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "435" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                c445.Text = (decimal.Round(v.validaNum(c435.Text) * 0.05m, 2)).ToString();


                c403.Text = db.GTINGRESOS.Where(a => a.casilla == "403" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c413.Text = (v.validaNum(c403.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "413" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c404.Text = db.GTINGRESOS.Where(a => a.casilla == "404" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c414.Text = (v.validaNum(c404.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "414" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c405.Text = db.GTINGRESOS.Where(a => a.casilla == "405" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c415.Text = (v.validaNum(c405.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "415" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c406.Text = db.GTINGRESOS.Where(a => a.casilla == "406" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c416.Text = (v.validaNum(c406.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "416" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c407.Text = db.GTINGRESOS.Where(a => a.casilla == "407" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c417.Text = (v.validaNum(c407.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "417" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c408.Text = db.GTINGRESOS.Where(a => a.casilla == "408" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c418.Text = (v.validaNum(c408.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "418" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c409.Text = (v.validaNum(c401.Text) + v.validaNum(c402.Text) + v.validaNum(c410.Text) + v.validaNum(c425.Text) + v.validaNum(c403.Text) + v.validaNum(c404.Text) + v.validaNum(c405.Text) + v.validaNum(c406.Text) + v.validaNum(c407.Text) + v.validaNum(c408.Text)).ToString();
                c419.Text = (v.validaNum(c411.Text) + v.validaNum(c412.Text) + v.validaNum(c420.Text) + v.validaNum(c435.Text) + v.validaNum(c413.Text) + v.validaNum(c414.Text) + v.validaNum(c415.Text) + v.validaNum(c416.Text) + v.validaNum(c417.Text) + v.validaNum(c418.Text)).ToString();

                c429.Text = (v.validaNum(c421.Text) + v.validaNum(c422.Text) + v.validaNum(c430.Text) + v.validaNum(c445.Text) + v.validaNum(c430.Text) + v.validaNum(c423.Text) + v.validaNum(c424.Text)).ToString();
                c453.Text = "0";
                if (v.validaNum(c429.Text) < 0)
                {
                    c453.Text = (v.validaNum(c429.Text) * -1).ToString();
                    c429.Text = "0";
                }
                if (v.validaNum(c419.Text) < 0)
                    c419.Text = "0";
                if (v.validaNum(c445.Text) < 0)
                    c445.Text = "0";
                if (v.validaNum(c430.Text) < 0)
                    c430.Text = "0";
                if (v.validaNum(c422.Text) < 0)
                    c422.Text = "0";
                if (v.validaNum(c421.Text) < 0)
                    c421.Text = "0";
                c431.Text = db.GTINGRESOS.Where(a => a.casilla == "431" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c434.Text = db.GTINGRESOS.Where(a => a.casilla == "434" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c441.Text = (v.validaNum(c431.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "441" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                decimal sum442 = v.validaNum(c413.Text) + v.validaNum(c414.Text) + v.validaNum(c415.Text) + v.validaNum(c416.Text);
                if (sum442 < 0)
                {
                    c442.Text = (sum442 * -1).ToString();
                    c413.Text = "0";
                    c415.Text = "0";
                    c415.Text = "0";
                    c416.Text = "0";
                }

                c442.Text = "0";
                c443.Text = "0";
                decimal sum443 = v.validaNum(c411.Text) + v.validaNum(c412.Text) + v.validaNum(c420.Text) + v.validaNum(c435.Text);
                if (sum443 < 0)
                {
                    c443.Text = (sum443 * -1).ToString();
                    c411.Text = "0";
                    c435.Text = "0";
                    c420.Text = "0";
                    c412.Text = "0";
                }


                c444.Text = (v.validaNum(c434.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "444" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                //c454.Text = (decimal.Round(v.validaNum(c444.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva434 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "434" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.anulados == false && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva444 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "444" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                c454.Text = Convert.ToString(iva434 - iva444);



                c481.Text = db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.ventasCredIva).ToString();
                c480.Text = (v.validaNum(c411.Text) + v.validaNum(c412.Text) + v.validaNum(c420.Text) + v.validaNum(c435.Text) - v.validaNum(c481.Text)).ToString();
                if (v.validaNum(c480.Text) < 0)
                    c480.Text = "0";
                c482.Text = c429.Text;
                decimal iva = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva).ToString());//&& a.casilla != "434"
                decimal ivaNC = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva).ToString());
                decimal ivaCred = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorIva).ToString());
                decimal ivaReembolsos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.tipo == "IVA" && a.anulados == false && a.casilla == "434" && a.estado == true).Sum(b => b.valorAlIva).ToString());
                c484.Text = (iva - ivaNC - ivaCred - ivaReembolsos).ToString();
                if (v.validaNum(c484.Text) < 0)
                    c484.Text = "0";
                c485.Text = (v.validaNum(c484.Text) - v.validaNum(c482.Text)).ToString();//(ivaCred + ivaReembolsos).ToString();
                if (v.validaNum(c485.Text) < 0)
                    c485.Text = (v.validaNum(c485.Text) * -1).ToString();

                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                int idCliente = v.validaNumInt(ini.idCli.ToString());
                int mes = v.validaNumInt(ini.desdeMesNum.ToString());
                c486.Text = ini.casilla486.ToString();
                c487.Text = ini.casilla487.ToString();
                //txtAnioInicio.Text = anio.ToString();
                //ddlMesInicio.SelectedValue = mes.ToString();

                //cantidad facturas emitidas y anuladas
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                c111.Text = sql.EjecutarConsulta("SELECT COUNT(*) AS Expr1 " +
    "FROM(SELECT COUNT(numFactura) AS Expr1 " +
                  "FROM      GTINGRESOS " +
                  "WHERE(estado = 'true' and fechaEmision >= '" + fecInicial.ToString("yyyyMMdd 00:00:00") + "' and fechaEmision <= '" + fecFinal.ToString("yyyyMMdd 11:59:59") + "' and tipo = 'IVA' and idCliente = " + idCli + ") " +
                  "GROUP BY numFactura, serie, ruc) AS filas", null).Tables[0].Rows[0][0].ToString();

                c113.Text = sql.EjecutarConsulta("SELECT COUNT(*) AS Expr1 " +
"FROM(SELECT COUNT(numFactura) AS Expr1 " +
              "FROM      GTINGRESOS " +
              "WHERE(estado = 'true' and fechaEmision >= '" + fecInicial.ToString("yyyyMMdd 00:00:00") + "' and fechaEmision <= '" + fecFinal.ToString("yyyyMMdd 11:59:59") + "' and anulados = 'true' and tipo = 'IVA' and idCliente = " + idCli + ") " +
              "GROUP BY numFactura, serie, ruc) AS filas", null).Tables[0].Rows[0][0].ToString();
                //fin ingresos

                //Compras 
                c500.Text = db.GTCOMPRAS.Where(a => a.casilla == "500" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA").Sum(b => b.@base).ToString();
                decimal v510 = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "510" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString());
                c510.Text = (v.validaNum(c500.Text) - v510).ToString();

                //c520.Text = (decimal.Round(v.validaNum(c510.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva500 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "500" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva510 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "510" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                c520.Text = Convert.ToString(iva500 - iva510);



                c501.Text = db.GTCOMPRAS.Where(a => a.casilla == "501" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c511.Text = (v.validaNum(c501.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "511" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                //c521.Text = (decimal.Round(v.validaNum(c511.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva501 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "501" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva511 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "511" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                c521.Text = Convert.ToString(iva501 - iva511);


                c502.Text = db.GTCOMPRAS.Where(a => a.casilla == "502" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c512.Text = (v.validaNum(c502.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "512" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                //c522.Text = (decimal.Round(v.validaNum(c512.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva502 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "502" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva512 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "512" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                c522.Text = Convert.ToString(iva502 - iva512);


                c503.Text = db.GTCOMPRAS.Where(a => a.casilla == "503" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c513.Text = (v.validaNum(c503.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "513" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                c514.Text = (v.validaNum(c504.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "514" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                //c523.Text = (decimal.Round(v.validaNum(c513.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva503 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "503" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva513 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "513" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                c523.Text = Convert.ToString(iva503 - iva513);

                c505.Text = db.GTCOMPRAS.Where(a => a.casilla == "505" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c515.Text = (v.validaNum(c505.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "515" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                //c525.Text = (decimal.Round(v.validaNum(c515.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva505 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "505" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva515 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "515" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                c525.Text = Convert.ToString(iva505 - iva515);


                c506.Text = db.GTCOMPRAS.Where(a => a.casilla == "506" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();

                c507.Text = db.GTCOMPRAS.Where(a => a.casilla == "507" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c516.Text = (v.validaNum(c506.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "516" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                c517.Text = (v.validaNum(c507.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "517" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c508.Text = db.GTCOMPRAS.Where(a => a.casilla == "508" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c518.Text = (v.validaNum(c508.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "518" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();


                c531.Text = db.GTCOMPRAS.Where(a => a.casilla == "531" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c541.Text = (v.validaNum(c531.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "541" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c530.Text = db.GTCOMPRAS.Where(a => a.casilla == "530" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c533.Text = (v.validaNum(c530.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "533" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                //c534.Text = (decimal.Round(v.validaNum(c533.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva530 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "530" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva533 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "533" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                c534.Text = Convert.ToString(iva530 - iva533);

                c540.Text = db.GTCOMPRAS.Where(a => a.casilla == "540" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA").Sum(b => b.@base).ToString();
                c550.Text = (v.validaNum(c540.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "550" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c560.Text = (decimal.Round((v.validaNum(c540.Text) - v.validaNum(c550.Text)) * 0.05m / 100, 2)).ToString();


                c532.Text = db.GTCOMPRAS.Where(a => a.casilla == "532" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA").Sum(b => b.@base).ToString();
                c542.Text = (v.validaNum(c532.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "542" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                decimal suma516c517c518 = v.validaNum(c516.Text) + v.validaNum(c517.Text) + v.validaNum(c518.Text);
                if (suma516c517c518 < 0)
                {
                    c543.Text = (suma516c517c518 * -1).ToString();
                    if (v.validaNum(c516.Text) < 0)
                    {
                        c516.Text = "0";
                    }
                    if (v.validaNum(c517.Text) < 0)
                    {
                        c517.Text = "0";
                    }

                    if (v.validaNum(c518.Text) < 0)
                    {
                        c518.Text = "0";
                    }
                }
                c535.Text = db.GTCOMPRAS.Where(a => a.casilla == "535" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA").Sum(b => b.@base).ToString();
                c545.Text = (v.validaNum(c535.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "545" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c555.Text = (decimal.Round(v.validaNum(c545.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva535 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "535" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva545 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "545" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);

                c555.Text = Convert.ToString(iva535 - iva545);

                try
                {
                    c563.Text = (decimal.Round((v.validaNum(c411.Text) + v.validaNum(c412.Text) + v.validaNum(c420.Text) + v.validaNum(c435.Text) + v.validaNum(c415.Text) + v.validaNum(c416.Text) + v.validaNum(c417.Text) + v.validaNum(c418.Text)) / v.validaNum(c419.Text), 4)).ToString();

                }
                catch
                {

                }

             

                c115.Text = db.GTCOMPRAS.Where(a => (a.tipoFacturacion != null && a.tipoFacturacion != 0) && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA").Count().ToString();
                c119.Text = "0";




                c509.Text = (v.validaNum(c508.Text) + v.validaNum(c507.Text) + v.validaNum(c506.Text) + v.validaNum(c505.Text) + v.validaNum(c504.Text) + v.validaNum(c503.Text) + v.validaNum(c502.Text) + v.validaNum(c501.Text) + v.validaNum(c500.Text) + v.validaNum(c530.Text) + v.validaNum(c540.Text)).ToString();

                decimal sumac510c511c533c550c512c513c514c515;
                sumac510c511c533c550c512c513c514c515 = v.validaNum(c510.Text) + v.validaNum(c511.Text) + v.validaNum(c533.Text) + v.validaNum(c550.Text) + v.validaNum(c512.Text) + v.validaNum(c513.Text) + v.validaNum(c514.Text) + v.validaNum(c515.Text) + v.validaNum(c516.Text) + v.validaNum(c517.Text);
                if (sumac510c511c533c550c512c513c514c515 < 0)
                {
                    c544.Text = (sumac510c511c533c550c512c513c514c515 * -1).ToString();
                    if (v.validaNum(c511.Text) < 0)
                    {
                        c511.Text = "0";
                    }
                    if (v.validaNum(c550.Text) < 0)
                    {
                        c550.Text = "0";
                    }

                    if (v.validaNum(c515.Text) < 0)
                    {
                        c515.Text = "0";
                    }
                    if (v.validaNum(c533.Text) < 0)
                    {
                        c533.Text = "0";
                    }
                    if (v.validaNum(c513.Text) < 0)
                    {
                        c513.Text = "0";
                    }
                    if (v.validaNum(c514.Text) < 0)
                    {
                        c514.Text = "0";
                    }
                    if (v.validaNum(c512.Text) < 0)
                    {
                        c512.Text = "0";
                    }
                    if (v.validaNum(c510.Text) < 0)
                    {
                        c510.Text = "0";
                    }
                }
                else
                {
                    c519.Text = (sumac510c511c533c550c512c513c514c515).ToString();
                }




                try
                {
                    c529.Text = decimal.Round((v.validaNum(c525.Text) + v.validaNum(c524.Text) + v.validaNum(c523.Text) + v.validaNum(c522.Text) + v.validaNum(c521.Text) + v.validaNum(c520.Text) + v.validaNum(c526.Text) + v.validaNum(c527.Text) + v.validaNum(c534.Text) + v.validaNum(c560.Text)),2).ToString();
                }
                catch
                {

                }
                try
                {
                    c564.Text = decimal.Round((v.validaNum(c529.Text) * v.validaNum(c563.Text)), 2).ToString();
                    if (v.validaNum(c564.Text) < 0)
                    {
                        c564.Text = "0";
                    }
                }
                catch
                {

                }
                if (v.validaNum(c529.Text) < 0)
                {

                    c554.Text = (v.validaNum(c529.Text) * -1).ToString();
                    c529.Text = "0";
                    if (v.validaNum(c525.Text) < 0)
                        c525.Text = "0";
                    if (v.validaNum(c524.Text) < 0)
                        c524.Text = "0";
                    if (v.validaNum(c523.Text) < 0)
                        c523.Text = "0";
                    if (v.validaNum(c522.Text) < 0)
                        c522.Text = "0";
                    if (v.validaNum(c521.Text) < 0)
                        c521.Text = "0";
                    if (v.validaNum(c526.Text) < 0)
                        c526.Text = "0";
                    if (v.validaNum(c527.Text) < 0)
                        c527.Text = "0";
                    if (v.validaNum(c520.Text) < 0)
                    {
                        c520.Text = "0";
                    }
                    if (v.validaNum(c534.Text) < 0)
                    {
                        c534.Text = "0";
                    }
                    if (v.validaNum(c560.Text) < 0)
                    {
                        c560.Text = "0";
                    }
                }
                c115.Text = db.GTCOMPRAS.Where(a => (a.tipoFacturacion != null && a.tipoFacturacion != 0) && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA").Count().ToString();
                c117.Text = db.GTCOMPRAS.Where(a => a.casilla == "508" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Count().ToString();

                //605 coge los valores de la 615 de la declaracion anterior, si no hay coge del valor ctCompras ingresado en el inicio
                //DateTime fecActual;
                //fecActual = Convert.ToDateTime(anio + "/" + mes + "/01");
                if (ini.IvaPendiente > 0)
                {
                    c483.Text = ini.IvaPendiente.ToString();
                   
                }
                else
                {
                    try
                    {
                        DateTime? fecMesAnteriorInicial = null;
                        DateTime? fecMesAnteriorFinal = null;
                        fecMesAnteriorInicial = fecInicial.AddMonths(-6);
                        fecMesAnteriorFinal = fecFinal.AddMonths(-6).AddDays(1);
                        decimal p = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecMesAnteriorInicial && a.fechaEmision <= fecMesAnteriorFinal && a.idCliente == idCliente).Sum(b => b.valorIva).ToString());
                        if (p != 0)
                            c483.Text = p.ToString();
                    }
                    catch
                    {

                    }
                }
                DateTime fecInicialAnt;
                DateTime fecFinalAnt;
                int mesDecAnterior = 0;
                int anioDecAnterior = 0;
                if (periodo == 13)
                {
                    fecInicialAnt = Convert.ToDateTime(anio + "/01" + "/01 00:00:00");
                    fecFinalAnt = Convert.ToDateTime(anio + "/06" + "/30 23:59:59");
                }
                else
                {
                    fecInicialAnt = Convert.ToDateTime(anio + "/07" + "/01 00:00:00");
                    fecFinalAnt = Convert.ToDateTime(anio + "/12" + "/31 23:59:59");
                }

                if (mes == 13)
                    anioDecAnterior = anio - 1;
                else
                    anioDecAnterior = anio;
                try
                {
                    Datos.GTDECLARACIONIVA inic = db.GTDECLARACIONIVA.Single(a => a.mes == mesDecAnterior && a.anio == anioDecAnterior && a.idCliente == idCliente);
                    c605.Text = inic.c615.ToString();
                    c606.Text = inic.c617.ToString();

                }
                catch
                {
                    c605.Text = (ini.ctCompras).ToString();
                    //606 coge los valores de la 617 de la declaracion anterior, si no hay coge del valor ctCompras ingresado en el inicio
                    //c606.Text = (ini.ctRetencion).ToString();
                    c606.Text = ini.c485Credito.ToString();
                }
                c499.Text = (v.validaNum(c483.Text) + v.validaNum(c484.Text)).ToString();
                decimal c601 = v.validaNum(c499.Text) - v.validaNum(c564.Text);
                if (c601 > 0)
                    this.c601.Text = c601.ToString();
                else
                    c602.Text = (c601 * -1).ToString();

                if (v.validaNum(c564.Text) == 0)
                {
                    c602.Text = "0";
                }


                c604.Text = "0";
                c607.Text = "0";
                c608.Text = "0";
                c609.Text = db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA").Sum(b => b.valorRetIva).ToString();
                c610.Text = "0";
                c611.Text = "0";
                c612.Text = "0";
                c613.Text = (ini.rebaja).ToString();
                c614.Text = "0";
                c618.Text = "0";
                c619.Text = "0";
                c625.Text = ini.c625.ToString();
                decimal suma1 = v.validaNum(c411.Text) + v.validaNum(c412.Text) + v.validaNum(c420.Text) + v.validaNum(c435.Text) + v.validaNum(c415.Text) + v.validaNum(c416.Text) + v.validaNum(c418.Text);
                //4 DECIMALES
                try
                {
                    c563.Text = (decimal.Round(suma1 / v.validaNum(c419.Text), 4)).ToString();
                }
                catch
                {

                }

                //revisar 615

                decimal c602mas605 = v.validaNum(this.c602.Text) + v.validaNum(c605.Text);
                decimal c606mas609 = v.validaNum(this.c606.Text) + v.validaNum(c609.Text);
                decimal c601menos605 = v.validaNum(this.c601.Text) - v.validaNum(c605.Text);
                decimal c602mas605menos613 = v.validaNum(this.c602.Text) + v.validaNum(c605.Text) - v.validaNum(this.c613.Text);

                decimal c606mas609menos613 = v.validaNum(this.c606.Text) + v.validaNum(c609.Text) - v.validaNum(this.c613.Text);
                decimal c601menos605menos606menos609mass613 = 0;
                if (v.validaNum(c602.Text) > 0)
                {
                    c601menos605menos606menos609mass613 = v.validaNum(this.c606.Text) + v.validaNum(this.c609.Text) - v.validaNum(c613.Text);
                }
                else
                {
                    c601menos605menos606menos609mass613 = v.validaNum(this.c601.Text) - v.validaNum(c605.Text) - v.validaNum(this.c606.Text) - v.validaNum(this.c609.Text) + v.validaNum(c613.Text);
                }
                decimal suma602mas606mas609menos613 = v.validaNum(this.c602.Text) + v.validaNum(c606.Text) + v.validaNum(c609.Text) - v.validaNum(this.c613.Text);

                if (suma602mas606mas609menos613 < 0)
                {
                    c620.Text = (suma602mas606mas609menos613 * -1).ToString();
                    c617.Text = "0";
                    c615.Text = "0";
                }
                //else
                //{
                //{
                if (v.validaNum(this.c602.Text) >= 0)
                {

                    c615.Text = c602mas605.ToString();
                    c617.Text = c606mas609menos613.ToString();
                }
                decimal c613menos617 = 0;
                if (v.validaNum(this.c613.Text) > 0)
                {
                    if (v.validaNum(this.c613.Text) > v.validaNum(this.c617.Text))
                    {
                        c613menos617 = v.validaNum(this.c613.Text) - v.validaNum(this.c617.Text);
                        c617.Text = "0";
                        //c615.Text = (v.validaNum(this.c615.Text) - c613menos617).ToString();
                        //if ((v.validaNum(this.c615.Text) < 0))
                        if ((c613menos617 < 0))
                        {
                            c620.Text = (c613menos617 - v.validaNum(this.c615.Text)).ToString();
                            //c615.Text = "0";

                        }
                    }

                }
                if (v.validaNum(this.c601.Text) > 0)
                {
                    if (v.validaNum(this.c601.Text) < v.validaNum(this.c605.Text))
                    {
                        //if (c602mas605menos613 < 0)
                        //{
                        //    this.c615.Text = "0";
                        //}
                        //else
                        //{
                        //this.c615.Text = c602mas605menos613.ToString();
                        this.c615.Text = (v.validaNum(this.c605.Text) - v.validaNum(this.c601.Text)).ToString();
                        if (c606mas609menos613 >= 0)
                            c617.Text = (c606mas609menos613).ToString();
                        else
                        {
                            c617.Text = "0";
                            c620.Text = (v.validaNum(c617.Text) + c606mas609menos613).ToString();
                            if (v.validaNum(c620.Text) < 0)
                            {
                                c620.Text = (v.validaNum(c620.Text) * -1).ToString();
                            }
                        }


                        //}


                    }
                    if (v.validaNum(this.c601.Text) > v.validaNum(this.c605.Text))
                    {
                        this.c615.Text = "0";
                        if (c601menos605menos606menos609mass613 < 0)
                        {
                            c617.Text = (c601menos605menos606menos609mass613 * -1).ToString();
                            c620.Text = "0";
                        }
                        else
                        {
                            c620.Text = (c601menos605menos606menos609mass613).ToString();
                            c617.Text = "0";
                        }
                    }
                }
                //}
                if (v.validaNum(c620.Text) < 0)
                    c620.Text = (v.validaNum(c620.Text) * -1).ToString();
                c622.Text = "0";
                c699.Text = (v.validaNum(c620.Text) + v.validaNum(c621.Text)).ToString();
                c700.Text = "0";
                c701.Text = "0";
                c702.Text = "0";
                c721.Text = "0";
                c723.Text = "0";
                c725.Text = "0";
                c727.Text = "0";
                c729.Text = "0";
                c731.Text = "0";
                c799.Text = (v.validaNum(c721.Text) + v.validaNum(c723.Text) + v.validaNum(c725.Text) + v.validaNum(c727.Text) + v.validaNum(c729.Text) + v.validaNum(c731.Text)).ToString();
                c800.Text = "0";
                c802.Text = "0";
                //c801.Text = (v.validaNum(c800.Text) + v.validaNum(c802.Text) + v.validaNum(c799.Text)).ToString();
                //c890.Text = (v.validaNum(c897.Text) + v.validaNum(c898.Text) + v.validaNum(c899.Text)).ToString();
                //c897.Text = (ini.interes).ToString();
                //c898.Text = (ini.impuesto).ToString();
                //c899.Text = (ini.multa).ToString();
                //c890.Text = (v.validaNum(c897.Text) + v.validaNum(c898.Text) + v.validaNum(c899.Text)).ToString();
                //c859.Text = (v.validaNum(c699.Text) + v.validaNum(c801.Text)).ToString();
                //c902.Text = ((v.validaNum(c859.Text) - v.validaNum(c898.Text))).ToString();
                //if (v.validaNum(c902.Text) < 0)
                //    c902.Text = (v.validaNum(c902.Text) * -1).ToString();
                //c903.Text = "0";

                //if (v.validaNum(c409.Text) == 0 && v.validaNum(c509.Text) == 0)
                //{
                //    c904.Text = "30";

                //}
                //else
                //{
                //    //calculoPeriodos();
                //    calculoPeriodosSemestral();
                //    if (v.validaNum(c699.Text) == 0)
                //    {
                //        c904.Text = (decimal.Round(v.validaNum(c409.Text) * 0.001m * v.validaNumInt(lblNumPeriodos.Text), 2)).ToString();
                //    }
                //    if (v.validaNum(c699.Text) > 0)
                //    {
                //        c904.Text = (decimal.Round(v.validaNum(c902.Text) * 0.03m * v.validaNumInt(lblNumPeriodos.Text), 2)).ToString();
                //    }
                //}
                ////}

                //c905.Text = (v.validaNum(c902.Text) + v.validaNum(c903.Text) + v.validaNum(c904.Text)).ToString();
                c565.Text = (v.validaNum(c529.Text) - v.validaNum(c564.Text)).ToString();
                if (v.validaNum(c401.Text) == 0 && v.validaNum(c402.Text) == 0 && v.validaNum(c405.Text) == 0 && v.validaNum(c425.Text) == 0 && v.validaNum(c410.Text) == 0)
                {
                    if (v.validaNum(c403.Text) > 0 && v.validaNum(c408.Text) > 0)
                    {
                        c624.Text = c529.Text;
                    }


                }
            }
        }

        void calcularCampos()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                //ingresos
                c401.Text = db.GTINGRESOS.Where(a => a.casilla == "401" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c411.Text = (v.validaNum(c401.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "411" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c421.Text = (decimal.Round(v.validaNum(c411.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva401 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "401" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                decimal iva411 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "411" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c421.Text = Convert.ToString(iva401 - iva411);

                c402.Text = db.GTINGRESOS.Where(a => a.casilla == "402" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c412.Text = (v.validaNum(c402.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "412" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c422.Text = (decimal.Round(v.validaNum(c412.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva402 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "402" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                decimal iva412 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "412" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c422.Text = Convert.ToString(iva402 - iva412);


                c410.Text = db.GTINGRESOS.Where(a => a.casilla == "410" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c420.Text = (v.validaNum(c410.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "420" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c430.Text = (decimal.Round(v.validaNum(c420.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva410 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "410" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                decimal iva420 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "420" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c430.Text = Convert.ToString(iva410 - iva420);

                c425.Text = db.GTINGRESOS.Where(a => a.casilla == "425" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c435.Text = (v.validaNum(c425.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "435" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                c445.Text = (decimal.Round(v.validaNum(c435.Text) * 0.05m, 2)).ToString();


                c403.Text = db.GTINGRESOS.Where(a => a.casilla == "403" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c413.Text = (v.validaNum(c403.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "413" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c404.Text = db.GTINGRESOS.Where(a => a.casilla == "404" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c414.Text = (v.validaNum(c404.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "414" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c405.Text = db.GTINGRESOS.Where(a => a.casilla == "405" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c415.Text = (v.validaNum(c405.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "415" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c406.Text = db.GTINGRESOS.Where(a => a.casilla == "406" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c416.Text = (v.validaNum(c406.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "416" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c407.Text = db.GTINGRESOS.Where(a => a.casilla == "407" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c417.Text = (v.validaNum(c407.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "417" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c408.Text = db.GTINGRESOS.Where(a => a.casilla == "408" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c418.Text = (v.validaNum(c408.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "418" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c409.Text = (v.validaNum(c401.Text) + v.validaNum(c402.Text) + v.validaNum(c410.Text) + v.validaNum(c425.Text) + v.validaNum(c403.Text) + v.validaNum(c404.Text) + v.validaNum(c405.Text) + v.validaNum(c406.Text) + v.validaNum(c407.Text) + v.validaNum(c408.Text)).ToString();
                c419.Text = (v.validaNum(c411.Text) + v.validaNum(c412.Text) + v.validaNum(c420.Text) + v.validaNum(c435.Text) + v.validaNum(c413.Text) + v.validaNum(c414.Text) + v.validaNum(c415.Text) + v.validaNum(c416.Text) + v.validaNum(c417.Text) + v.validaNum(c418.Text)).ToString();

                c429.Text = (v.validaNum(c421.Text) + v.validaNum(c422.Text) + v.validaNum(c430.Text) + v.validaNum(c445.Text) + v.validaNum(c430.Text) + v.validaNum(c423.Text) + v.validaNum(c424.Text)).ToString();
                c453.Text = "0";
                if (v.validaNum(c429.Text) < 0)
                {
                    c453.Text = (v.validaNum(c429.Text) * -1).ToString();
                    c429.Text = "0";
                }
                if (v.validaNum(c419.Text) < 0)
                    c419.Text = "0";
                if (v.validaNum(c445.Text) < 0)
                    c445.Text = "0";
                if (v.validaNum(c430.Text) < 0)
                    c430.Text = "0";
                if (v.validaNum(c422.Text) < 0)
                    c422.Text = "0";
                if (v.validaNum(c421.Text) < 0)
                    c421.Text = "0";
                c431.Text = db.GTINGRESOS.Where(a => a.casilla == "431" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c434.Text = db.GTINGRESOS.Where(a => a.casilla == "434" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                c441.Text = (v.validaNum(c431.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "441" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                decimal sum442 = v.validaNum(c413.Text) + v.validaNum(c414.Text) + v.validaNum(c415.Text) + v.validaNum(c416.Text);
                if (sum442 < 0)
                {
                    c442.Text = (sum442 * -1).ToString();
                    c413.Text = "0";
                    c415.Text = "0";
                    c415.Text = "0";
                    c416.Text = "0";
                }

                c442.Text = "0";
                c443.Text = "0";
                decimal sum443 = v.validaNum(c411.Text) + v.validaNum(c412.Text) + v.validaNum(c420.Text) + v.validaNum(c435.Text);
                if (sum443 < 0)
                {
                    c443.Text = (sum443 * -1).ToString();
                    c411.Text = "0";
                    c435.Text = "0";
                    c420.Text = "0";
                    c412.Text = "0";
                }


                c444.Text = (v.validaNum(c434.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "444" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                //c454.Text = (decimal.Round(v.validaNum(c444.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva434 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "434" && a.tipo == "IVA" && a.anulados == false && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva444 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "444" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c454.Text = Convert.ToString(iva434 - iva444);



                c481.Text = db.GTINGRESOS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.ventasCredIva).ToString();
                c480.Text = (v.validaNum(c411.Text) + v.validaNum(c412.Text) + v.validaNum(c420.Text) + v.validaNum(c435.Text) - v.validaNum(c481.Text)).ToString();
                if (v.validaNum(c480.Text) < 0)
                    c480.Text = "0";
                c482.Text = c429.Text;
                decimal iva = v.validaNum(db.GTINGRESOS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva).ToString());//&& a.casilla != "434"
                decimal ivaNC = v.validaNum(db.GTNOTASCREDITO.Where(a => a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva).ToString());
                decimal ivaCred = v.validaNum(db.GTINGRESOS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorIva).ToString());
                decimal ivaReembolsos = v.validaNum(db.GTINGRESOS.Where(a => a.idMovimiento == idMov && a.tipo == "IVA" && a.anulados == false && a.casilla == "434" && a.estado == true).Sum(b => b.valorAlIva).ToString());
                c484.Text = (iva - ivaNC - ivaCred - ivaReembolsos).ToString();
                if (v.validaNum(c484.Text) < 0)
                    c484.Text = "0";
                c485.Text = (v.validaNum(c484.Text) - v.validaNum(c482.Text)).ToString();//(ivaCred + ivaReembolsos).ToString();
                if (v.validaNum(c485.Text) < 0)
                    c485.Text = (v.validaNum(c485.Text) * -1).ToString();

                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                int idCliente = v.validaNumInt(ini.idCli.ToString());
                int mes = v.validaNumInt(ini.desdeMesNum.ToString());
                int anio = v.validaNumInt(ini.anio.ToString());
                c486.Text = ini.casilla486.ToString();
                c487.Text = ini.casilla487.ToString();
                txtAnioInicio.Text = anio.ToString();
                ddlMesInicio.SelectedValue = mes.ToString();

                //cantidad facturas emitidas y anuladas
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                c111.Text = sql.EjecutarConsulta("SELECT COUNT(*) AS Expr1 " +
    "FROM(SELECT COUNT(numFactura) AS Expr1 " +
                  "FROM      GTINGRESOS " +
                  "WHERE(estado = 'true' and idMovimiento = " + idMov + " and tipo = 'IVA') " +
                  "GROUP BY numFactura, serie, ruc) AS filas", null).Tables[0].Rows[0][0].ToString();

                c113.Text = sql.EjecutarConsulta("SELECT COUNT(*) AS Expr1 " +
"FROM(SELECT COUNT(numFactura) AS Expr1 " +
              "FROM      GTINGRESOS " +
              "WHERE(estado = 'true' and idMovimiento = " + idMov + " and anulados = 'true' and tipo = 'IVA') " +
              "GROUP BY numFactura, serie, ruc) AS filas", null).Tables[0].Rows[0][0].ToString();
                //fin ingresos

                //Compras 
                c500.Text = db.GTCOMPRAS.Where(a => a.casilla == "500" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Sum(b => b.@base).ToString();
                decimal v510 = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "510" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString());
                c510.Text = (v.validaNum(c500.Text) - v510).ToString();

                //c520.Text = (decimal.Round(v.validaNum(c510.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva500 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "500" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva510 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "510" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c520.Text = Convert.ToString(iva500 - iva510);



                c501.Text = db.GTCOMPRAS.Where(a => a.casilla == "501" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c511.Text = (v.validaNum(c501.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "511" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                //c521.Text = (decimal.Round(v.validaNum(c511.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva501 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "501" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva511 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "511" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c521.Text = Convert.ToString(iva501 - iva511);


                c502.Text = db.GTCOMPRAS.Where(a => a.casilla == "502" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c512.Text = (v.validaNum(c502.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "512" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                //c522.Text = (decimal.Round(v.validaNum(c512.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva502 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "502" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva512 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "512" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c522.Text = Convert.ToString(iva502 - iva512);


                c503.Text = db.GTCOMPRAS.Where(a => a.casilla == "503" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c513.Text = (v.validaNum(c503.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "513" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                c514.Text = (v.validaNum(c504.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "514" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                //c523.Text = (decimal.Round(v.validaNum(c513.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva503 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "503" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva513 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "513" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c523.Text = Convert.ToString(iva503 - iva513);

                c505.Text = db.GTCOMPRAS.Where(a => a.casilla == "505" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c515.Text = (v.validaNum(c505.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "515" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                //c525.Text = (decimal.Round(v.validaNum(c515.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva505 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "505" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva515 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "515" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c525.Text = Convert.ToString(iva505 - iva515);


                c506.Text = db.GTCOMPRAS.Where(a => a.casilla == "506" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();

                c507.Text = db.GTCOMPRAS.Where(a => a.casilla == "507" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c516.Text = (v.validaNum(c506.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "516" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                c517.Text = (v.validaNum(c507.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "517" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c508.Text = db.GTCOMPRAS.Where(a => a.casilla == "508" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c518.Text = (v.validaNum(c508.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "518" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();


                c531.Text = db.GTCOMPRAS.Where(a => a.casilla == "531" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c541.Text = (v.validaNum(c531.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "541" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c530.Text = db.GTCOMPRAS.Where(a => a.casilla == "530" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true).Sum(b => b.@base).ToString();
                c533.Text = (v.validaNum(c530.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "533" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                //c534.Text = (decimal.Round(v.validaNum(c533.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva530 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "530" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva533 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "533" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c534.Text = Convert.ToString(iva530 - iva533);

                c540.Text = db.GTCOMPRAS.Where(a => a.casilla == "540" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Sum(b => b.@base).ToString();
                c550.Text = (v.validaNum(c540.Text) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "550" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                c560.Text = (decimal.Round((v.validaNum(c540.Text) - v.validaNum(c550.Text)) * 0.05m / 100, 2)).ToString();


                c532.Text = db.GTCOMPRAS.Where(a => a.casilla == "532" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Sum(b => b.@base).ToString();
                c542.Text = (v.validaNum(c532.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "542" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                decimal suma516c517c518 = v.validaNum(c516.Text) + v.validaNum(c517.Text) + v.validaNum(c518.Text);
                if (suma516c517c518 < 0)
                {
                    c543.Text = (decimal.Round(suma516c517c518 * -1, 2)).ToString();
                    if (v.validaNum(c516.Text) < 0)
                    {
                        c516.Text = "0";
                    }
                    if (v.validaNum(c517.Text) < 0)
                    {
                        c517.Text = "0";
                    }

                    if (v.validaNum(c518.Text) < 0)
                    {
                        c518.Text = "0";
                    }
                }
                c535.Text = db.GTCOMPRAS.Where(a => a.casilla == "535" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Sum(b => b.@base).ToString();
                c545.Text = (v.validaNum(c535.Text) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "545" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c555.Text = (decimal.Round(v.validaNum(c545.Text) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva535 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "535" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva545 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "545" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);

                c555.Text = Convert.ToString(iva535 - iva545);

                try
                {
                    c563.Text = (decimal.Round((v.validaNum(c411.Text) + v.validaNum(c412.Text) + v.validaNum(c420.Text) + v.validaNum(c435.Text) + v.validaNum(c415.Text) + v.validaNum(c416.Text) + v.validaNum(c417.Text) + v.validaNum(c418.Text)) / v.validaNum(c419.Text), 4)).ToString();

                }
                catch
                {

                }



                //c115.Text = db.GTCOMPRAS.Where(a => (a.tipoFacturacion != null && a.tipoFacturacion != 0) && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Sum(b => b.@base).ToString();
                c115.Text = db.GTCOMPRAS.Where(a => (a.tipoFacturacion != null && a.tipoFacturacion != 0) && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Count().ToString();
                c119.Text = "0";




                c509.Text = (v.validaNum(c508.Text) + v.validaNum(c507.Text) + v.validaNum(c506.Text) + v.validaNum(c505.Text) + v.validaNum(c504.Text) + v.validaNum(c503.Text) + v.validaNum(c502.Text) + v.validaNum(c501.Text) + v.validaNum(c500.Text) + v.validaNum(c530.Text) + v.validaNum(c540.Text)).ToString();

                decimal sumac510c511c533c550c512c513c514c515;
                sumac510c511c533c550c512c513c514c515 = v.validaNum(c510.Text) + v.validaNum(c511.Text) + v.validaNum(c533.Text) + v.validaNum(c550.Text) + v.validaNum(c512.Text) + v.validaNum(c513.Text) + v.validaNum(c514.Text) + v.validaNum(c515.Text) + v.validaNum(c516.Text) + v.validaNum(c517.Text);
                if (sumac510c511c533c550c512c513c514c515 < 0)
                {
                    c544.Text = (sumac510c511c533c550c512c513c514c515 * -1).ToString();
                    if (v.validaNum(c511.Text) < 0)
                    {
                        c511.Text = "0";
                    }
                    if (v.validaNum(c550.Text) < 0)
                    {
                        c550.Text = "0";
                    }

                    if (v.validaNum(c515.Text) < 0)
                    {
                        c515.Text = "0";
                    }
                    if (v.validaNum(c533.Text) < 0)
                    {
                        c533.Text = "0";
                    }
                    if (v.validaNum(c513.Text) < 0)
                    {
                        c513.Text = "0";
                    }
                    if (v.validaNum(c514.Text) < 0)
                    {
                        c514.Text = "0";
                    }
                    if (v.validaNum(c512.Text) < 0)
                    {
                        c512.Text = "0";
                    }
                    if (v.validaNum(c510.Text) < 0)
                    {
                        c510.Text = "0";
                    }
                    if (v.validaNum(c516.Text) < 0)
                    {
                        c516.Text = "0";
                    }
                    if (v.validaNum(c517.Text) < 0)
                    {
                        c517.Text = "0";
                    }
                }
                else
                {
                    c519.Text = (sumac510c511c533c550c512c513c514c515).ToString();
                }




                try
                {
                    c529.Text = decimal.Round((v.validaNum(c525.Text) + v.validaNum(c524.Text) + v.validaNum(c523.Text) + v.validaNum(c522.Text) + v.validaNum(c521.Text) + v.validaNum(c520.Text) + v.validaNum(c526.Text) + v.validaNum(c527.Text) + v.validaNum(c534.Text) + v.validaNum(c560.Text)), 2).ToString();
                }
                catch
                {

                }
                try
                {
                    c564.Text = decimal.Round ((v.validaNum(c529.Text) * v.validaNum(c563.Text)),2).ToString();
                    if (v.validaNum(c564.Text) < 0)
                    {
                        c564.Text = "0";
                    }
                }
                catch
                {

                }
                if (v.validaNum(c529.Text) < 0)
                {

                    c554.Text = (v.validaNum(c529.Text) * -1).ToString();
                    c529.Text = "0";
                    if (v.validaNum(c525.Text) < 0)
                        c525.Text = "0";
                    if (v.validaNum(c524.Text) < 0)
                        c524.Text = "0";
                    if (v.validaNum(c523.Text) < 0)
                        c523.Text = "0";
                    if (v.validaNum(c522.Text) < 0)
                        c522.Text = "0";
                    if (v.validaNum(c521.Text) < 0)
                        c521.Text = "0";
                    if (v.validaNum(c526.Text) < 0)
                        c526.Text = "0";
                    if (v.validaNum(c527.Text) < 0)
                        c527.Text = "0";
                    if (v.validaNum(c520.Text) < 0)
                    {
                        c520.Text = "0";
                    }
                    if (v.validaNum(c534.Text) < 0)
                    {
                        c534.Text = "0";
                    }
                    if (v.validaNum(c560.Text) < 0)
                    {
                        c560.Text = "0";
                    }
                }
                c115.Text = db.GTCOMPRAS.Where(a => (a.tipoFacturacion != null && a.tipoFacturacion != 0) && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Count().ToString();
                c117.Text = db.GTCOMPRAS.Where(a => a.casilla == "508" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true).Count().ToString();

                //605 coge los valores de la 615 de la declaracion anterior, si no hay coge del valor ctCompras ingresado en el inicio
                DateTime fecActual;
                fecActual = Convert.ToDateTime(anio + "/" + mes + "/01");
               
                int mesDecAnterior = 0;
                int anioDecAnterior = 0;
                DateTime fecResultante = fecActual.AddMonths(-1);

                mesDecAnterior = fecResultante.Month;
                if (mesDecAnterior == 12 || mesDecAnterior == 11 || mesDecAnterior == 10)
                    anioDecAnterior = anio - 1;
                else
                    anioDecAnterior = anio;
                try
                {
                    Datos.GTDECLARACIONIVA inic = db.GTDECLARACIONIVA.Single(a => a.mes == mesDecAnterior && a.anio == anioDecAnterior && a.idCliente == idCliente);
                    c605.Text = inic.c615.ToString();
                    c606.Text = inic.c617.ToString();
                    
                }

                catch
                {
                    c605.Text = (ini.ctCompras).ToString();
                    //606 coge los valores de la 617 de la declaracion anterior, si no hay coge del valor ctCompras ingresado en el inicio
                    //c606.Text = (ini.ctRetencion).ToString();
                    c606.Text = ini.c485Credito.ToString();
                }


                if (ini.IvaPendiente > 0)
                {
                    c483.Text = ini.IvaPendiente.ToString();
                }
                else
                {
                    DateTime? fecMesAnteriorInicial = null;
                    DateTime? fecMesAnteriorFinal = null;
                    fecMesAnteriorInicial = Convert.ToDateTime(anioDecAnterior + "/" + mesDecAnterior + "/01");
                    fecMesAnteriorFinal = Convert.ToDateTime(anioDecAnterior + "/" + mesDecAnterior + "/" + DateTime.DaysInMonth(anio, mesDecAnterior));
                    try
                    {
                        decimal p = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecMesAnteriorInicial && a.fechaEmision <= fecMesAnteriorFinal && a.idCliente == idCliente).Sum(b => b.valorIva).ToString());
                        if (p != 0)
                            c483.Text = p.ToString();
                    }
                    catch
                    {

                    }
                }


                c499.Text = (v.validaNum(c483.Text) + v.validaNum(c484.Text)).ToString();
                decimal c601 = v.validaNum(c499.Text) - v.validaNum(c564.Text);
                if (c601 > 0)
                    this.c601.Text = c601.ToString();
                else
                    c602.Text = (c601 * -1).ToString();

                if (v.validaNum(c564.Text) == 0)
                {
                    c602.Text = "0";
                }


                c604.Text = "0";
                c607.Text = "0";
                c608.Text = "0";
                c609.Text = db.GTINGRESORETE.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Sum(b => b.valorRetIva).ToString();
                c610.Text = "0";
                c611.Text = "0";
                c612.Text = "0";
                c613.Text = (ini.rebaja).ToString();
                c614.Text = "0";
                c618.Text = "0";
                c619.Text = "0";
                c625.Text = ini.c625.ToString();
                decimal suma1 = v.validaNum(c411.Text) + v.validaNum(c412.Text) + v.validaNum(c420.Text) + v.validaNum(c435.Text) + v.validaNum(c415.Text) + v.validaNum(c416.Text) + v.validaNum(c418.Text);
                //4 DECIMALES
                try
                {
                    c563.Text = (decimal.Round(suma1 / v.validaNum(c419.Text), 4)).ToString();
                }
                catch
                {

                }

                //revisar 615

                decimal c602mas605 = v.validaNum(this.c602.Text) + v.validaNum(c605.Text);
                decimal c606mas609 = v.validaNum(this.c606.Text) + v.validaNum(c609.Text);
                decimal c601menos605 = v.validaNum(this.c601.Text) - v.validaNum(c605.Text);
                decimal c602mas605menos613 = v.validaNum(this.c602.Text) + v.validaNum(c605.Text) - v.validaNum(this.c613.Text);

                decimal c606mas609menos613 = v.validaNum(this.c606.Text) + v.validaNum(c609.Text) - v.validaNum(this.c613.Text);
                decimal c601menos605menos606menos609mass613 = 0;
                if (v.validaNum(c602.Text) > 0)
                {
                    c601menos605menos606menos609mass613 = v.validaNum(this.c606.Text) + v.validaNum(this.c609.Text) - v.validaNum(c613.Text);
                }
                else
                {
                    c601menos605menos606menos609mass613 = v.validaNum(this.c601.Text) - v.validaNum(c605.Text) - v.validaNum(this.c606.Text) - v.validaNum(this.c609.Text) + v.validaNum(c613.Text);
                }
                decimal suma602mas606mas609menos613 = v.validaNum(this.c602.Text) + v.validaNum(c606.Text) + v.validaNum(c609.Text) - v.validaNum(this.c613.Text);

                if (suma602mas606mas609menos613 < 0)
                {
                    c620.Text = (suma602mas606mas609menos613 * -1).ToString();
                    c617.Text = "0";
                    c615.Text = "0";
                }
                //else
                //{
                //{
                if (v.validaNum(this.c602.Text) >= 0)
                {

                    c615.Text = c602mas605.ToString();
                    c617.Text = c606mas609menos613.ToString();
                }
                decimal c613menos617 = 0;
                if (v.validaNum(this.c613.Text) > 0)
                {
                    if (v.validaNum(this.c613.Text) > v.validaNum(this.c617.Text))
                    {
                        c613menos617 = v.validaNum(this.c613.Text) - v.validaNum(this.c617.Text);
                        c617.Text = "0";
                        //c615.Text = (v.validaNum(this.c615.Text) - c613menos617).ToString();
                        //if ((v.validaNum(this.c615.Text) < 0))
                        if ((c613menos617 < 0))
                        {
                            c620.Text = (c613menos617 - v.validaNum(this.c615.Text)).ToString();
                            //c615.Text = "0";

                        }
                    }

                }
                if (v.validaNum(this.c601.Text) > 0)
                {
                    if (v.validaNum(this.c601.Text) < v.validaNum(this.c605.Text))
                    {
                        //if (c602mas605menos613 < 0)
                        //{
                        //    this.c615.Text = "0";
                        //}
                        //else
                        //{
                        //this.c615.Text = c602mas605menos613.ToString();
                        this.c615.Text = (v.validaNum(this.c605.Text) - v.validaNum(this.c601.Text)).ToString();
                        if (c606mas609menos613 >= 0)
                            c617.Text = (c606mas609menos613).ToString();
                        else
                        {
                            c617.Text = "0";
                            c620.Text = (v.validaNum(c617.Text) + c606mas609menos613).ToString();
                            if (v.validaNum(c620.Text) < 0)
                            {
                                c620.Text = (v.validaNum(c620.Text) * -1).ToString();
                            }
                        }


                        //}


                    }
                    if (v.validaNum(this.c601.Text) > v.validaNum(this.c605.Text))
                    {
                        this.c615.Text = "0";
                        if (c601menos605menos606menos609mass613 < 0)
                        {
                            c617.Text = (c601menos605menos606menos609mass613 * -1).ToString();
                            c620.Text = "0";
                        }
                        else
                        {
                            c620.Text = (c601menos605menos606menos609mass613).ToString();
                            c617.Text = "0";
                        }
                    }
                }
                //}
                if (v.validaNum(c620.Text) < 0)
                    c620.Text = (v.validaNum(c620.Text) * -1).ToString();
                c622.Text = "0";
                c699.Text = (v.validaNum(c620.Text) + v.validaNum(c621.Text)).ToString();
                c700.Text = "0";
                c701.Text = "0";
                c702.Text = "0";
                c721.Text = "0";
                c723.Text = "0";
                c725.Text = "0";
                c727.Text = "0";
                c729.Text = "0";
                c731.Text = "0";
                c799.Text = (v.validaNum(c721.Text) + v.validaNum(c723.Text) + v.validaNum(c725.Text) + v.validaNum(c727.Text) + v.validaNum(c729.Text) + v.validaNum(c731.Text)).ToString();
                c800.Text = "0";
                c802.Text = "0";
                //c801.Text = (v.validaNum(c800.Text) + v.validaNum(c802.Text) + v.validaNum(c799.Text)).ToString();
                //c890.Text = (v.validaNum(c897.Text) + v.validaNum(c898.Text) + v.validaNum(c899.Text)).ToString();
                //c897.Text = (ini.interes).ToString();
                //c898.Text = (ini.impuesto).ToString();
                //c899.Text = (ini.multa).ToString();
                //c890.Text = (v.validaNum(c897.Text) + v.validaNum(c898.Text) + v.validaNum(c899.Text)).ToString();
                //c859.Text = (v.validaNum(c699.Text) + v.validaNum(c801.Text)).ToString();
                //c902.Text = ((v.validaNum(c859.Text) - v.validaNum(c898.Text))).ToString();
                //if (v.validaNum(c902.Text) < 0)
                   // c902.Text = (v.validaNum(c902.Text) * -1).ToString();
                //c903.Text = "0";
                //try
                //{
                //    Datos.GTDECLARACIONIVA decIva = db.GTDECLARACIONIVA.Single(a => a.mes == mesDecAnterior && a.anio == anioDecAnterior && a.idCliente == idCliente);
                //    c904.Text = decIva.c904.ToString();
                //}
                //catch (Exception)
                //{
                //if (v.validaNum(c409.Text) == 0 && v.validaNum(c509.Text) == 0)
                //{
                //    c904.Text = "30";

                //}
                //else
                //{
                //    //calculoPeriodos();
                //    calculoPeriodosSemestral();
                //    if (v.validaNum(c699.Text) == 0)
                //    {
                //        c904.Text = (decimal.Round(v.validaNum(c409.Text) * 0.001m * v.validaNumInt(lblNumPeriodos.Text), 2)).ToString();
                //    }
                //    if (v.validaNum(c699.Text) > 0)
                //    {
                //        c904.Text = (decimal.Round(v.validaNum(c902.Text) * 0.03m * v.validaNumInt(lblNumPeriodos.Text), 2)).ToString();
                //    }
                //}
                //}

                //c905.Text = (v.validaNum(c902.Text) + v.validaNum(c903.Text) + v.validaNum(c904.Text)).ToString();
                c565.Text = (v.validaNum(c529.Text) - v.validaNum(c564.Text)).ToString();
                if (v.validaNum(c401.Text) == 0 && v.validaNum(c402.Text) == 0 && v.validaNum(c405.Text) == 0 && v.validaNum(c425.Text) == 0 && v.validaNum(c410.Text) == 0)
                {
                    if (v.validaNum(c403.Text) > 0 || v.validaNum(c408.Text) > 0)
                    {
                        c624.Text = c529.Text;
                    }


                }
            }
        }
        void calculoPeriodos()
        {
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    int idCli = v.validaNumInt(db.GTINICIAL.Single(a => a.sec == idMov).idCli.ToString());
                    string txtNIdentNat = db.CLIENTES.Single(a => a.codCliente == idCli).numeroIdentificacion;
                    string f = txtNIdentNat.Substring(8, 1);
                    Datos.GTFECHADECLARACIONSRI gt = new Datos.GTFECHADECLARACIONSRI();
                    gt = db.GTFECHADECLARACIONSRI.Single(a => a.digitoVerificador == f);
                    string diaMaximo = gt.resultado;
                    int diaActual = DateTime.Today.Day;
                    int mesActual = DateTime.Today.Month;
                    int anioActual = DateTime.Today.Year;
                    int anioDeclaracion = v.validaNumInt(txtAnioInicio.Text);
                    int numPeriodos = 0;
                    if (anioActual > anioDeclaracion)
                    {
                        numPeriodos = 11 * (anioActual - anioDeclaracion);
                    }
                    if (mesActual - v.validaNumInt(ddlMesInicio.SelectedValue) > 1)
                    {
                        if (anioActual == anioDeclaracion)
                            numPeriodos = mesActual - v.validaNumInt(ddlMesInicio.SelectedValue) - 1;
                        else
                            numPeriodos += mesActual - v.validaNumInt(ddlMesInicio.SelectedValue);
                    }
                    if (diaActual > v.validaNumInt(diaMaximo))
                    {
                        numPeriodos += 1;
                    }
                    lblNumPeriodos.Text = numPeriodos.ToString();
                }
            }
            catch
            {

            }

        }
        void calculoPeriodosSemestral()
        {
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    int idCli = v.validaNumInt(db.GTINICIAL.Single(a => a.sec == idMov).idCli.ToString());
                    string txtNIdentNat = db.CLIENTES.Single(a => a.codCliente == idCli).numeroIdentificacion;
                    string f = txtNIdentNat.Substring(8, 1);
                    Datos.GTFECHADECLARACIONSRI gt = new Datos.GTFECHADECLARACIONSRI();
                    gt = db.GTFECHADECLARACIONSRI.Single(a => a.digitoVerificador == f);
                    string diaMaximo = gt.resultado;
                    int diaActual = DateTime.Today.Day;
                    int mesActual = DateTime.Today.Month;
                    int anioActual = DateTime.Today.Year;
                    int anioDeclaracion = v.validaNumInt(txtAnioInicio.Text);
                    int numPeriodos = 0;
                    if (anioActual > anioDeclaracion)
                    {
                        numPeriodos = 12 * (anioActual - anioDeclaracion);
                    }
                    if (mesActual - v.validaNumInt(ddlMesInicio.SelectedValue) > 1)
                    {
                        if (anioActual == anioDeclaracion)
                            numPeriodos = mesActual - v.validaNumInt(ddlMesInicio.SelectedValue) - 1;
                        else
                            numPeriodos += mesActual - v.validaNumInt(ddlMesInicio.SelectedValue);
                    }
                    else
                    {
                        if (anioActual == anioDeclaracion)
                            numPeriodos = mesActual - v.validaNumInt(ddlMesInicio.SelectedValue) - 1;
                        else
                            numPeriodos = numPeriodos - (v.validaNumInt(ddlMesInicio.SelectedValue) - mesActual);
                    }
                    if (diaActual > v.validaNumInt(diaMaximo))
                    {
                        numPeriodos += 1;
                    }
                    lblNumPeriodos.Text = numPeriodos.ToString();
                }
            }
            catch
            {

            }

        }
        protected void c800_TextChanged(object sender, EventArgs e)
        {
            c801.Text = (v.validaNum(c800.Text) + v.validaNum(c802.Text) + v.validaNum(c799.Text)).ToString();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c800 = v.validaNum(c800.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c800 = v.validaNum(c800.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c802_TextChanged(object sender, EventArgs e)
        {
            c801.Text = (v.validaNum(c800.Text) + v.validaNum(c802.Text) + v.validaNum(c799.Text)).ToString();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c802 = v.validaNum(c802.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c802 = v.validaNum(c802.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c721_TextChanged(object sender, EventArgs e)
        {
            c799.Text = (v.validaNum(c721.Text) + v.validaNum(c723.Text) + v.validaNum(c725.Text) + v.validaNum(c727.Text) + v.validaNum(c729.Text) + v.validaNum(c731.Text)).ToString();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c721 = v.validaNum(c721.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c721 = v.validaNum(c721.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c723_TextChanged(object sender, EventArgs e)
        {
            c799.Text = (v.validaNum(c721.Text) + v.validaNum(c723.Text) + v.validaNum(c725.Text) + v.validaNum(c727.Text) + v.validaNum(c729.Text) + v.validaNum(c731.Text)).ToString();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c723 = v.validaNum(c723.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c723 = v.validaNum(c723.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c725_TextChanged(object sender, EventArgs e)
        {
            c799.Text = (v.validaNum(c721.Text) + v.validaNum(c723.Text) + v.validaNum(c725.Text) + v.validaNum(c727.Text) + v.validaNum(c729.Text) + v.validaNum(c731.Text)).ToString();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c725 = v.validaNum(c725.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c725 = v.validaNum(c725.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c727_TextChanged(object sender, EventArgs e)
        {
            c799.Text = (v.validaNum(c721.Text) + v.validaNum(c723.Text) + v.validaNum(c725.Text) + v.validaNum(c727.Text) + v.validaNum(c729.Text) + v.validaNum(c731.Text)).ToString();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c727 = v.validaNum(c727.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c727 = v.validaNum(c727.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c729_TextChanged(object sender, EventArgs e)
        {
            c799.Text = (v.validaNum(c721.Text) + v.validaNum(c723.Text) + v.validaNum(c725.Text) + v.validaNum(c727.Text) + v.validaNum(c729.Text) + v.validaNum(c731.Text)).ToString();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c729 = v.validaNum(c729.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c729 = v.validaNum(c729.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c731_TextChanged(object sender, EventArgs e)
        {
            c799.Text = (v.validaNum(c721.Text) + v.validaNum(c723.Text) + v.validaNum(c725.Text) + v.validaNum(c727.Text) + v.validaNum(c729.Text) + v.validaNum(c731.Text)).ToString();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c731 = v.validaNum(c731.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c731 = v.validaNum(c731.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c621_TextChanged(object sender, EventArgs e)
        {
            c699.Text = (v.validaNum(c620.Text) + v.validaNum(c621.Text)).ToString();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c621 = v.validaNum(c621.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c621 = v.validaNum(c621.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c423_TextChanged(object sender, EventArgs e)
        {
            c429.Text = (v.validaNum(c421.Text) + v.validaNum(c422.Text) + v.validaNum(c430.Text) + v.validaNum(c445.Text) + v.validaNum(c430.Text) + v.validaNum(c423.Text) + v.validaNum(c424.Text)).ToString();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c423 = v.validaNum(c423.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c423 = v.validaNum(c423.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c424_TextChanged(object sender, EventArgs e)
        {
            c429.Text = (v.validaNum(c421.Text) + v.validaNum(c422.Text) + v.validaNum(c430.Text) + v.validaNum(c445.Text) + v.validaNum(c430.Text) + v.validaNum(c423.Text) + v.validaNum(c424.Text)).ToString();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c424 = v.validaNum(c424.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c424 = v.validaNum(c424.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c526_TextChanged(object sender, EventArgs e)
        {
            try
            {
                c564.Text = ((v.validaNum(c520.Text) + v.validaNum(c521.Text) + v.validaNum(c523.Text) + v.validaNum(c524.Text) + v.validaNum(c525.Text) + v.validaNum(c526.Text) + v.validaNum(c527.Text) + v.validaNum(c534.Text) + v.validaNum(c560.Text)) * v.validaNum(c563.Text)).ToString();
            }
            catch
            {

            }
            try
            {
                c529.Text = (v.validaNum(c525.Text) + v.validaNum(c524.Text) + v.validaNum(c523.Text) + v.validaNum(c522.Text) + v.validaNum(c521.Text) + v.validaNum(c520.Text) + v.validaNum(c526.Text) + v.validaNum(c527.Text) + v.validaNum(c534.Text) + v.validaNum(c560.Text)).ToString();
            }
            catch
            {

            }
            try
            {
                c564.Text = (v.validaNum(c529.Text) * v.validaNum(c563.Text)).ToString();
            }
            catch
            {

            }
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c526 = v.validaNum(c526.Text);
                    db.SaveChanges();


                    ////////////////////
                    decimal c601 = v.validaNum(c499.Text) - v.validaNum(c564.Text);
                    if (c601 > 0)
                        this.c601.Text = c601.ToString();
                    else
                        c602.Text = (c601 * -1).ToString();
                    c604.Text = "0";
                    c607.Text = "0";
                    c608.Text = "0";
                    c609.Text = db.GTINGRESORETE.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Sum(b => b.valorRetIva).ToString();
                    c610.Text = "0";
                    c611.Text = "0";
                    c612.Text = "0";
                    c613.Text = (ini.rebaja).ToString();
                    c614.Text = "0";
                    c618.Text = "0";
                    c619.Text = "0";
                    c625.Text = ini.c625.ToString ();
                    //revisar 615



                    decimal c601menos605 = v.validaNum(this.c601.Text) - v.validaNum(c605.Text);
                    if (c601menos605 > 0)
                        this.c615.Text = "0";
                    else
                    {
                        decimal c602mas605menos601 = v.validaNum(this.c602.Text) + v.validaNum(c605.Text) - v.validaNum(this.c601.Text);
                        this.c615.Text = c602mas605menos601.ToString();
                    }

                    decimal c601menos605menos606menos609mass613 = 0;
                    if (v.validaNum(c602.Text) > 0)
                    {
                        c615.Text = (v.validaNum(this.c602.Text) + v.validaNum(this.c609.Text)).ToString();
                        c601menos605menos606menos609mass613 = v.validaNum(this.c606.Text) + v.validaNum(this.c609.Text) - v.validaNum(c613.Text);
                    }
                    else
                    {
                        c601menos605menos606menos609mass613 = v.validaNum(this.c601.Text) - v.validaNum(c605.Text) - v.validaNum(this.c606.Text) - v.validaNum(this.c609.Text) + v.validaNum(c613.Text);
                    }
                    if (v.validaNum(this.c605.Text) > 0)
                    {
                        c617.Text = (v.validaNum(this.c606.Text) + v.validaNum(this.c609.Text) - v.validaNum(this.c613.Text)).ToString();
                        c620.Text = "0";
                    }
                    else
                    {
                        if (v.validaNum(this.c601.Text) > 0)
                        {
                            if (c601menos605menos606menos609mass613 > 0)
                            {
                                c620.Text = (c601menos605menos606menos609mass613).ToString();
                                c617.Text = "0";
                            }

                        }
                        else
                        {
                            if (c601menos605menos606menos609mass613 < 0)
                                c617.Text = ((c601menos605menos606menos609mass613) * -1).ToString();
                            else
                                c617.Text = ((c601menos605menos606menos609mass613)).ToString();
                            c620.Text = "0";
                        }
                    }
                    return;
                }
                catch
                {

                }
                iv.c526 = v.validaNum(c526.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();

            }
        }

        protected void c527_TextChanged(object sender, EventArgs e)
        {
            try
            {
                c564.Text = ((v.validaNum(c520.Text) + v.validaNum(c521.Text) + v.validaNum(c523.Text) + v.validaNum(c524.Text) + v.validaNum(c525.Text) + v.validaNum(c526.Text) + v.validaNum(c527.Text) + v.validaNum(c418.Text)) * v.validaNum(c563.Text)).ToString();

            }
            catch
            {

            }
            try
            {
                c529.Text = (v.validaNum(c525.Text) + v.validaNum(c524.Text) + v.validaNum(c523.Text) + v.validaNum(c522.Text) + v.validaNum(c521.Text) + v.validaNum(c520.Text) + v.validaNum(c526.Text) + v.validaNum(c527.Text)).ToString();
            }
            catch
            {

            }
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c527 = v.validaNum(c527.Text);
                    db.SaveChanges();

                    ////////////////////
                    decimal c601 = v.validaNum(c499.Text) - v.validaNum(c564.Text);
                    if (c601 > 0)
                        this.c601.Text = c601.ToString();
                    else
                        c602.Text = (c601 * -1).ToString();
                    c604.Text = "0";
                    c607.Text = "0";
                    c608.Text = "0";
                    c609.Text = db.GTINGRESORETE.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Sum(b => b.valorRetIva).ToString();
                    c610.Text = "0";
                    c611.Text = "0";
                    c612.Text = "0";
                    c613.Text = (ini.rebaja).ToString();
                    c614.Text = "0";
                    c618.Text = "0";
                    c619.Text = "0";
                    c625.Text = ini.c625.ToString();
                    //revisar 615



                    decimal c601menos605 = v.validaNum(this.c601.Text) - v.validaNum(c605.Text);
                    if (c601menos605 > 0)
                        this.c615.Text = "0";
                    else
                    {
                        decimal c602mas605menos601 = v.validaNum(this.c602.Text) + v.validaNum(c605.Text) - v.validaNum(this.c601.Text);
                        this.c615.Text = c602mas605menos601.ToString();
                    }

                    decimal c601menos605menos606menos609mass613 = 0;
                    if (v.validaNum(c602.Text) > 0)
                    {
                        c615.Text = (v.validaNum(this.c602.Text) + v.validaNum(this.c609.Text)).ToString();
                        c601menos605menos606menos609mass613 = v.validaNum(this.c606.Text) + v.validaNum(this.c609.Text) - v.validaNum(c613.Text);
                    }
                    else
                    {
                        c601menos605menos606menos609mass613 = v.validaNum(this.c601.Text) - v.validaNum(c605.Text) - v.validaNum(this.c606.Text) - v.validaNum(this.c609.Text) + v.validaNum(c613.Text);
                    }
                    if (v.validaNum(this.c605.Text) > 0)
                    {
                        c617.Text = (v.validaNum(this.c606.Text) + v.validaNum(this.c609.Text) - v.validaNum(this.c613.Text)).ToString();
                        c620.Text = "0";
                    }
                    else
                    {
                        if (v.validaNum(this.c601.Text) > 0)
                        {
                            if (c601menos605menos606menos609mass613 > 0)
                            {
                                c620.Text = (c601menos605menos606menos609mass613).ToString();
                                c617.Text = "0";
                            }

                        }
                        else
                        {
                            if (c601menos605menos606menos609mass613 < 0)
                                c617.Text = ((c601menos605menos606menos609mass613) * -1).ToString();
                            else
                                c617.Text = ((c601menos605menos606menos609mass613)).ToString();
                            c620.Text = "0";
                        }
                    }
                    return;
                }
                catch
                {

                }
                iv.c527 = v.validaNum(c527.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();


            }
        }

        protected void c564_TextChanged(object sender, EventArgs e)
        {
            c499.Text = (v.validaNum(c483.Text) + v.validaNum(c484.Text)).ToString();
            decimal c601 = v.validaNum(c499.Text) - v.validaNum(c564.Text);
            if (c601 > 0)
                this.c601.Text = c601.ToString();
            else
                c602.Text = (c601 * -1).ToString();

            if (v.validaNum(c564.Text) == 0)
            {
                c602.Text = "0";
            }
            if (v.validaNum(c602.Text) > 0)
            {
                c615.Text = (v.validaNum(this.c602.Text) + v.validaNum(this.c605.Text)).ToString();

            }
        }

        protected void c442_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c442 = v.validaNum(c442.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c442 = v.validaNum(c442.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c443_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c443 = v.validaNum(c443.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c443 = v.validaNum(c443.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c453_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c453 = v.validaNum(c453.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c453 = v.validaNum(c453.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c543_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c543 = v.validaNum(c543.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c543 = v.validaNum(c543.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c119_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c119 = v.validaNum(c119.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c119 = v.validaNum(c119.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c604_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c604 = v.validaNum(c604.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c604 = v.validaNum(c604.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c607_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c607 = v.validaNum(c607.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c607 = v.validaNum(c607.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c608_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c608 = v.validaNum(c608.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c608 = v.validaNum(c608.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c622_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c622 = v.validaNum(c622.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c622 = v.validaNum(c622.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c610_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c610 = v.validaNum(c610.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c610 = v.validaNum(c610.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c611_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c611 = v.validaNum(c611.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c611 = v.validaNum(c611.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c612_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c612 = v.validaNum(c612.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c612 = v.validaNum(c612.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c614_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c614 = v.validaNum(c614.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c614 = v.validaNum(c614.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c618_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c618 = v.validaNum(c618.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c618 = v.validaNum(c618.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c619_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c619 = v.validaNum(c619.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c619 = v.validaNum(c619.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c700_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c700 = v.validaNum(c700.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c700 = v.validaNum(c700.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c701_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c701 = v.validaNum(c701.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c701 = v.validaNum(c701.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c702_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c702 = v.validaNum(c702.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c702 = v.validaNum(c702.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c903_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c903 = v.validaNum(c903.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c903 = v.validaNum(c903.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void c904_TextChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    iv = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                    iv.c904 = v.validaNum(c904.Text);
                    db.SaveChanges();
                    return;
                }
                catch
                {

                }
                iv.c904 = v.validaNum(c904.Text);
                iv.idInicial = idMov;
                iv.idServicio = ini.idServicio;
                iv.idCliente = ini.idCli;
                iv.mes = ini.desdeMesNum;
                iv.anio = ini.anio;
                db.GTDECLARACIONIVA.Add(iv);
                db.SaveChanges();
            }
        }

        protected void ddlMesInicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                try
                {
                    int periodoSeleccionado = v.validaNumInt(ddlMesInicio.SelectedValue);
                    int anio = v.validaNumInt(txtAnioInicio.Text);
                    int idCli = v.validaNumInt(ini.idCli.ToString());
                    string descripcionPeriodo = (ddlMesInicio.SelectedItem == null ? "" : ddlMesInicio.SelectedItem.Text).ToUpperInvariant();

                    if (descripcionPeriodo.Contains("SEMESTRE"))
                    {
                        calcularCampos6Meses(descripcionPeriodo.Contains("PRIMER") ? 13 : 14, anio, idCli);
                    }
                    else
                    {
                        calcularCampos6Meses(periodoSeleccionado, anio, idCli);
                    }
                }
                catch
                {

                }

            }
        }
    }
}
