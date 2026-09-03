using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc
{
    public partial class gtRepConsolidadoIva : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {

            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            lblIdMovimiento.Text = Session["idMovimiento"].ToString();
            //cargaTipoPeriodo();
            //cargaIvaDeclaracion();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                try
                {
                    Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                
              
                int mes = v.validaNumInt(ini.desdeMesNum.ToString());
                int anio = v.validaNumInt(ini.anio.ToString());


                if (mes < 13)
                {
                    calculosMensual("01", lblCredTrib, lblDevIVA, lblVentas, lblCompras, lblImpCausado, lblRetencionesIVA, lblCreditoTributarioMes, lblImpPagarMes);
                    calculosMensual("02", lblCredTrib0, lblDevIVA0, lblVentas0, lblCompras0, lblImpCausado0, lblRetencionesIVA0, lblCreditoTributarioMes0, lblImpPagarMes0);
                    calculosMensual("03", lblCredTrib1, lblDevIVA1, lblVentas1, lblCompras1, lblImpCausado1, lblRetencionesIVA1, lblCreditoTributarioMes1, lblImpPagarMes1);
                    calculosMensual("04", lblCredTrib2, lblDevIVA2, lblVentas2, lblCompras2, lblImpCausado2, lblRetencionesIVA2, lblCreditoTributarioMes2, lblImpPagarMes2);
                    calculosMensual("05", lblCredTrib3, lblDevIVA3, lblVentas3, lblCompras3, lblImpCausado3, lblRetencionesIVA3, lblCreditoTributarioMes3, lblImpPagarMes3);
                    calculosMensual("06", lblCredTrib4, lblDevIVA4, lblVentas4, lblCompras4, lblImpCausado4, lblRetencionesIVA4, lblCreditoTributarioMes4, lblImpPagarMes4);
                    calculosMensual("07", lblCredTrib5, lblDevIVA5, lblVentas5, lblCompras5, lblImpCausado5, lblRetencionesIVA5, lblCreditoTributarioMes5, lblImpPagarMes5);
                    calculosMensual("08", lblCredTrib6, lblDevIVA6, lblVentas6, lblCompras6, lblImpCausado6, lblRetencionesIVA6, lblCreditoTributarioMes6, lblImpPagarMes6);
                    calculosMensual("09", lblCredTrib7, lblDevIVA7, lblVentas7, lblCompras7, lblImpCausado7, lblRetencionesIVA7, lblCreditoTributarioMes7, lblImpPagarMes7);
                    calculosMensual("10", lblCredTrib8, lblDevIVA8, lblVentas8, lblCompras8, lblImpCausado8, lblRetencionesIVA8, lblCreditoTributarioMes8, lblImpPagarMes8);
                    calculosMensual("11", lblCredTrib9, lblDevIVA9, lblVentas9, lblCompras9, lblImpCausado9, lblRetencionesIVA9, lblCreditoTributarioMes9, lblImpPagarMes9);
                    calculosMensual("12", lblCredTrib10, lblDevIVA10, lblVentas10, lblCompras10, lblImpCausado10, lblRetencionesIVA10, lblCreditoTributarioMes10, lblImpPagarMes10);
                    totalMes();
                }
                else
                {
                    calculosSemestral(13, lblCredTrib12, lblDevIVA12, lblVentas12, lblCompras12, lblImpCausado12, lblRetencionesIVA12, lblCreditoTributarioMes12, lblImpPagarMes12);
                    calculosSemestral(14, lblCredTrib13, lblDevIVA13, lblVentas13, lblCompras13, lblImpCausado13, lblRetencionesIVA13, lblCreditoTributarioMes13, lblImpPagarMes13);
                    totalSemestre();
                }

            }
              catch 
                {

            }
            }
            //grabaIvaDec();
        }
        void totalMes()
        {
            lblCredTrib11.Text = (v.validaNum(lblCredTrib.Text) + v.validaNum(lblCredTrib0.Text) + v.validaNum(lblCredTrib1.Text) + v.validaNum(lblCredTrib2.Text) + v.validaNum(lblCredTrib3.Text)
                + v.validaNum(lblCredTrib4.Text) + v.validaNum(lblCredTrib5.Text) + v.validaNum(lblCredTrib6.Text) + v.validaNum(lblCredTrib7.Text) + v.validaNum(lblCredTrib8.Text) + v.validaNum(lblCredTrib9.Text)
                + v.validaNum(lblCredTrib10.Text)).ToString();

            lblDevIVA11.Text = (v.validaNum(lblDevIVA.Text) + v.validaNum(lblDevIVA0.Text) + v.validaNum(lblDevIVA1.Text) + v.validaNum(lblDevIVA2.Text) + v.validaNum(lblDevIVA3.Text)
                + v.validaNum(lblDevIVA4.Text) + v.validaNum(lblDevIVA5.Text) + v.validaNum(lblDevIVA6.Text) + v.validaNum(lblDevIVA7.Text) + v.validaNum(lblDevIVA8.Text) + v.validaNum(lblDevIVA9.Text)
                + v.validaNum(lblDevIVA10.Text)).ToString();


            lblVentas11.Text = (v.validaNum(lblVentas.Text) + v.validaNum(lblVentas0.Text) + v.validaNum(lblVentas1.Text) + v.validaNum(lblVentas2.Text) + v.validaNum(lblVentas3.Text)
                + v.validaNum(lblVentas4.Text) + v.validaNum(lblVentas5.Text) + v.validaNum(lblVentas6.Text) + v.validaNum(lblVentas7.Text) + v.validaNum(lblVentas8.Text) + v.validaNum(lblVentas9.Text)
                + v.validaNum(lblVentas10.Text)).ToString();



            lblCompras11.Text = (v.validaNum(lblCompras.Text) + v.validaNum(lblCompras0.Text) + v.validaNum(lblCompras1.Text) + v.validaNum(lblCompras2.Text) + v.validaNum(lblCompras3.Text)
                + v.validaNum(lblCompras4.Text) + v.validaNum(lblCompras5.Text) + v.validaNum(lblCompras6.Text) + v.validaNum(lblCompras7.Text) + v.validaNum(lblCompras8.Text) + v.validaNum(lblCompras9.Text)
                + v.validaNum(lblCompras10.Text)).ToString();


            lblImpCausado11.Text = (v.validaNum(lblImpCausado.Text) + v.validaNum(lblImpCausado0.Text) + v.validaNum(lblImpCausado1.Text) + v.validaNum(lblImpCausado2.Text) + v.validaNum(lblImpCausado3.Text)
                + v.validaNum(lblImpCausado4.Text) + v.validaNum(lblImpCausado5.Text) + v.validaNum(lblImpCausado6.Text) + v.validaNum(lblImpCausado7.Text) + v.validaNum(lblImpCausado8.Text) + v.validaNum(lblImpCausado9.Text)
                + v.validaNum(lblImpCausado10.Text)).ToString();


            lblRetencionesIVA11.Text = (v.validaNum(lblRetencionesIVA.Text) + v.validaNum(lblRetencionesIVA0.Text) + v.validaNum(lblRetencionesIVA1.Text) + v.validaNum(lblRetencionesIVA2.Text) + v.validaNum(lblRetencionesIVA3.Text)
                + v.validaNum(lblRetencionesIVA4.Text) + v.validaNum(lblRetencionesIVA5.Text) + v.validaNum(lblRetencionesIVA6.Text) + v.validaNum(lblRetencionesIVA7.Text) + v.validaNum(lblRetencionesIVA8.Text) + v.validaNum(lblRetencionesIVA9.Text)
                + v.validaNum(lblRetencionesIVA10.Text)).ToString();


            lblCreditoTributarioMes11.Text = (v.validaNum(lblCreditoTributarioMes.Text) + v.validaNum(lblCreditoTributarioMes0.Text) + v.validaNum(lblCreditoTributarioMes1.Text) + v.validaNum(lblCreditoTributarioMes2.Text) + v.validaNum(lblCreditoTributarioMes3.Text)
                + v.validaNum(lblCreditoTributarioMes4.Text) + v.validaNum(lblCreditoTributarioMes5.Text) + v.validaNum(lblCreditoTributarioMes6.Text) + v.validaNum(lblCreditoTributarioMes7.Text) + v.validaNum(lblCreditoTributarioMes8.Text) + v.validaNum(lblCreditoTributarioMes9.Text)
                + v.validaNum(lblCreditoTributarioMes10.Text)).ToString();


            lblImpPagarMes11.Text = (v.validaNum(lblImpPagarMes.Text) + v.validaNum(lblImpPagarMes0.Text) + v.validaNum(lblImpPagarMes1.Text) + v.validaNum(lblImpPagarMes2.Text) + v.validaNum(lblImpPagarMes3.Text)
                + v.validaNum(lblImpPagarMes4.Text) + v.validaNum(lblImpPagarMes5.Text) + v.validaNum(lblImpPagarMes6.Text) + v.validaNum(lblImpPagarMes7.Text) + v.validaNum(lblImpPagarMes8.Text) + v.validaNum(lblImpPagarMes9.Text)
                + v.validaNum(lblImpPagarMes10.Text)).ToString();

        }
        void totalSemestre()
        {
            lblCredTrib14.Text = (v.validaNum(lblCredTrib12.Text) + v.validaNum(lblCredTrib13.Text)).ToString();
            lblDevIVA14.Text = (v.validaNum(lblDevIVA12.Text) + v.validaNum(lblDevIVA13.Text)).ToString();
            lblVentas14.Text = (v.validaNum(lblVentas12.Text) + v.validaNum(lblVentas13.Text)).ToString();
            lblCompras14.Text = (v.validaNum(lblCompras12.Text) + v.validaNum(lblCompras13.Text)).ToString();
            lblImpCausado14.Text = (v.validaNum(lblImpCausado12.Text) + v.validaNum(lblImpCausado13.Text)).ToString();
            lblRetencionesIVA14.Text = (v.validaNum(lblRetencionesIVA12.Text) + v.validaNum(lblRetencionesIVA13.Text)).ToString();
            lblCreditoTributarioMes14.Text = (v.validaNum(lblCreditoTributarioMes12.Text) + v.validaNum(lblCreditoTributarioMes13.Text)).ToString();
            lblImpPagarMes14.Text = (v.validaNum(lblImpPagarMes12.Text) + v.validaNum(lblImpPagarMes13.Text)).ToString();
        }

        void calculosMensual(string mes, Label lblCredTrib, Label lblDevIVA, Label lblVentas, Label lblCompras, Label lblImpCausado, Label lblRetencionesIVA, Label lblCreditoTributarioMes, Label lblImpPagarMes)
        {
            lblIdMovimiento.Text = Session["idMovimiento"].ToString();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                lblIdCli.Text = ini.idCli.ToString();
                int idCli = v.validaNumInt(ini.idCli.ToString());
                int mesDecAnterior = 0;
                int anioDecAnterior = 0;
                decimal c605 = 0;
                decimal c606 = 0;
                int anio = v.validaNumInt(ini.anio.ToString());
                try
                {
                    if (mes == "01")
                        idMov = v.validaNumInt(db.GTINICIAL.Single(a => a.desdeMesNum == 1 && a.anio == anio && a.idCli == idCli).sec.ToString());
                }
                catch 
                {
                    return;
                }
                try
                {
                    if (mes == "02")
                        idMov = v.validaNumInt(db.GTINICIAL.Single(a => a.desdeMesNum == 2 && a.anio == anio && a.idCli == idCli).sec.ToString());
                }
                catch 
                {
                    return;
                }
                try
                {
                    if (mes == "03")
                        idMov = v.validaNumInt(db.GTINICIAL.Single(a => a.desdeMesNum == 3 && a.anio == anio && a.idCli == idCli).sec.ToString());
                }
                catch
                {
                    return;
                }
                try
                {
                    if (mes == "04")
                        idMov = v.validaNumInt(db.GTINICIAL.Single(a => a.desdeMesNum == 4 && a.anio == anio && a.idCli == idCli).sec.ToString());
                }
                catch
                {
                    return;
                }
                try
                {
                    if (mes == "05")
                        idMov = v.validaNumInt(db.GTINICIAL.Single(a => a.desdeMesNum == 5 && a.anio == anio && a.idCli == idCli).sec.ToString());
                }
                catch
                {
                    return;
                }
                try
                {
                    if (mes == "06")
                        idMov = v.validaNumInt(db.GTINICIAL.Single(a => a.desdeMesNum == 6 && a.anio == anio && a.idCli == idCli).sec.ToString());
                }
                catch
                {
                    return;
                }
                try
                {
                    if (mes == "07")
                        idMov = v.validaNumInt(db.GTINICIAL.Single(a => a.desdeMesNum == 7 && a.anio == anio && a.idCli == idCli).sec.ToString());
                }
                catch
                {
                    return;
                }
                try
                {
                    if (mes == "08")
                        idMov = v.validaNumInt(db.GTINICIAL.Single(a => a.desdeMesNum == 8 && a.anio == anio && a.idCli == idCli).sec.ToString());
                }
                catch
                {
                    return;
                }
                try
                {
                    if (mes == "09")
                        idMov = v.validaNumInt(db.GTINICIAL.Single(a => a.desdeMesNum == 9 && a.anio == anio && a.idCli == idCli).sec.ToString());
                }
                catch
                {
                    return;
                }
                try
                {
                    if (mes == "10")
                        idMov = v.validaNumInt(db.GTINICIAL.Single(a => a.desdeMesNum == 10 && a.anio == anio && a.idCli == idCli).sec.ToString());
                }
                catch
                {
                    return;
                }
                try
                {
                    if (mes == "11")
                        idMov = v.validaNumInt(db.GTINICIAL.Single(a => a.desdeMesNum == 11 && a.anio == anio && a.idCli == idCli).sec.ToString());
                }
                catch
                {
                    return;
                }
                try
                {
                    if (mes == "12")
                        idMov = v.validaNumInt(db.GTINICIAL.Single(a => a.desdeMesNum == 12 && a.anio == anio && a.idCli == idCli).sec.ToString());

                }
                catch
                {
                    return;
                }

                ini = db.GTINICIAL.Single(a => a.sec == idMov);

                //fecInicial = Convert.ToDateTime(anio + "/" + mes + "" + "/01 00:00:00");
                //if (mes == "01" || mes == "03" || mes == "05" || mes == "07" || mes == "08" || mes == "10" || mes == "12")
                //    fecFinal = Convert.ToDateTime(anio + "/" + mes + "" + "/31 23:59:59");
                //else
                //    if (mes == "02")
                //    fecFinal = Convert.ToDateTime(anio + "/" + mes + "" + "/" + DateTime.DaysInMonth(anio, 2) + " 23:59:59");
                //else
                //    fecFinal = Convert.ToDateTime(anio + "/" + mes + "" + "/30 23:59:59");
                DateTime fecActual;
                fecActual = Convert.ToDateTime(anio + "/" + mes + "/01");
                DateTime fecResultante = fecActual.AddMonths(-1);
                mesDecAnterior = fecResultante.Month;
                if (mesDecAnterior == 12 || mesDecAnterior == 11 || mesDecAnterior == 10)
                    anioDecAnterior = anio - 1;
                else
                    anioDecAnterior = anio;
                try
                {
                    Datos.GTDECLARACIONIVA inic = db.GTDECLARACIONIVA.Single(a => a.mes == mesDecAnterior && a.anio == anioDecAnterior && a.idCliente == idCli);
                    c605 = v.validaNum(inic.c615.ToString());
                    c606 = v.validaNum(inic.c617.ToString());

                }
                catch
                {
                    c605 = v.validaNum(ini.ctCompras.ToString());
                    c606 = v.validaNum(ini.ctRetencion.ToString());
                }

                lblCredTrib.Text = (c605 + c606).ToString();

                ///////////
                ///devoluciones de iva casiller 613  *poner para cada mes
                ///
                try
                {
                    lblDevIVA.Text = ini.rebaja.ToString();
                }
                catch
                {

                }
                string c613 = lblDevIVA.Text;
                ///////////////////////////////////////
                ///ventas
                ///


                string c401 = db.GTINGRESOS.Where(a => a.casilla == "401" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c411 = (v.validaNum(c401) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "411" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c421 = (decimal.Round(v.validaNum(c411) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva401 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "401" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                decimal iva411 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "411" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                string c421 = Convert.ToString(iva401 - iva411);

                string c402 = db.GTINGRESOS.Where(a => a.casilla == "402" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c412 = (v.validaNum(c402) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "412" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c422 = (decimal.Round(v.validaNum(c412) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva402 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "402" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                decimal iva412 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "412" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                string c422 = Convert.ToString(iva402 - iva412);


                string c410 = db.GTINGRESOS.Where(a => a.casilla == "410" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c420 = (v.validaNum(c410) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "420" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c430 = (decimal.Round(v.validaNum(c420) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva410 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "410" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                decimal iva420 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "420" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                string c430 = Convert.ToString(iva410 - iva420);

                string c425 = db.GTINGRESOS.Where(a => a.casilla == "425" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c435 = (v.validaNum(c425) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "435" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                string c445 = (decimal.Round(v.validaNum(c435) * 0.05m, 2)).ToString();


                string c403 = db.GTINGRESOS.Where(a => a.casilla == "403" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c413 = (v.validaNum(c403) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "413" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                string c404 = db.GTINGRESOS.Where(a => a.casilla == "404" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c414 = (v.validaNum(c404) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "414" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                string c405 = db.GTINGRESOS.Where(a => a.casilla == "405" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c415 = (v.validaNum(c405) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "415" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                string c406 = db.GTINGRESOS.Where(a => a.casilla == "406" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c416 = (v.validaNum(c406) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "416" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                string c407 = db.GTINGRESOS.Where(a => a.casilla == "407" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c417 = (v.validaNum(c407) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "417" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                string c408 = db.GTINGRESOS.Where(a => a.casilla == "408" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c418 = (v.validaNum(c408) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "418" && a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                string c419 = (v.validaNum(c411) + v.validaNum(c412) + v.validaNum(c420) + v.validaNum(c435) + v.validaNum(c413) + v.validaNum(c414) + v.validaNum(c415) + v.validaNum(c416) + v.validaNum(c417) + v.validaNum(c418)).ToString();
                lblVentas.Text = c419;



                ///////////////compras
                ///
                 //Compras 
                string c500 = db.GTCOMPRAS.Where(a => a.casilla == "500" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.idCliente == idCli).Sum(b => b.@base).ToString();
                decimal v510 = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "510" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString());
                string c510 = (v.validaNum(c500) - v510).ToString();

                //c520 = (decimal.Round(v.validaNum(c510) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva500 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "500" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva)), 2);
                decimal iva510 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "510" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva)), 2);
                string c520 = Convert.ToString(iva500 - iva510);



                string c501 = db.GTCOMPRAS.Where(a => a.casilla == "501" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c511 = (v.validaNum(c501) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "511" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                //c521 = (decimal.Round(v.validaNum(c511) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva501 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "501" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva)), 2);
                decimal iva511 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "511" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva)), 2);
                string c521 = Convert.ToString(iva501 - iva511);


                string c502 = db.GTCOMPRAS.Where(a => a.casilla == "502" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c512 = (v.validaNum(c502) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "512" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                //c522 = (decimal.Round(v.validaNum(c512) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva502 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "502" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva)), 2);
                decimal iva512 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "512" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva)), 2);
                string c522 = Convert.ToString(iva502 - iva512);

                string c504 = "";
                string c503 = db.GTCOMPRAS.Where(a => a.casilla == "503" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c513 = (v.validaNum(c503) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "513" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();
                string c514 = (v.validaNum(c504) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "514" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                //c523 = (decimal.Round(v.validaNum(c513) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva503 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "503" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva)), 2);
                decimal iva513 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "513" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva)), 2);
                string c523 = Convert.ToString(iva503 - iva513);

                string c505 = db.GTCOMPRAS.Where(a => a.casilla == "505" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c515 = (v.validaNum(c505) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "515" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                //c525 = (decimal.Round(v.validaNum(c515) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva505 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "505" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva)), 2);
                decimal iva515 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "515" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva)), 2);
                string c525 = Convert.ToString(iva505 - iva515);


                string c506 = db.GTCOMPRAS.Where(a => a.casilla == "506" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();

                string c507 = db.GTCOMPRAS.Where(a => a.casilla == "507" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c516 = (v.validaNum(c506) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "516" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();
                string c517 = (v.validaNum(c507) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "517" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                string c508 = db.GTCOMPRAS.Where(a => a.casilla == "508" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c518 = (v.validaNum(c508) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "518" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();


                string c531 = db.GTCOMPRAS.Where(a => a.casilla == "531" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c541 = (v.validaNum(c531) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "541" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                string c530 = db.GTCOMPRAS.Where(a => a.casilla == "530" && a.idMovimiento == idMov && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c533 = (v.validaNum(c530) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "533" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                //c534 = (decimal.Round(v.validaNum(c533) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva530 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "530" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva)), 2);
                decimal iva533 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "533" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva)), 2);
                string c534 = Convert.ToString(iva530 - iva533);

                string c540 = db.GTCOMPRAS.Where(a => a.casilla == "540" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c550 = (v.validaNum(c540) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "550" && a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                decimal sumac510c511c533c550c512c513c514c515;
                sumac510c511c533c550c512c513c514c515 = v.validaNum(c510) + v.validaNum(c511) + v.validaNum(c533) + v.validaNum(c550) + v.validaNum(c512) + v.validaNum(c513) + v.validaNum(c514) + v.validaNum(c515);
                lblCompras.Text = sumac510c511c533c550c512c513c514c515.ToString();


                ////Impuesto causado
                ///
                string c483 = "";
                if (ini.IvaPendiente > 0)
                {
                    c483 = ini.IvaPendiente.ToString();
                }
                else
                {
                    DateTime? fecMesAnteriorInicial = null;
                    DateTime? fecMesAnteriorFinal = null;
                    fecMesAnteriorInicial = Convert.ToDateTime(anioDecAnterior + "/" + mesDecAnterior + "/01");
                    fecMesAnteriorFinal = Convert.ToDateTime(anioDecAnterior + "/" + mesDecAnterior + "/" + DateTime.DaysInMonth(anio, mesDecAnterior));
                    try
                    {
                        decimal p = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecMesAnteriorInicial && a.fechaEmision <= fecMesAnteriorFinal && a.idCliente == idCli).Sum(b => b.valorIva).ToString());
                        if (p != 0)
                            c483 = p.ToString();
                    }
                    catch
                    {

                    }
                }
                decimal iva = v.validaNum(db.GTINGRESOS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false && a.idCliente == idCli).Sum(b => b.valorAlIva).ToString());//&& a.casilla != "434"
                decimal ivaNC = v.validaNum(db.GTNOTASCREDITO.Where(a => a.idMovimiento == idMov && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva).ToString());
                decimal ivaCred = v.validaNum(db.GTINGRESOS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false && a.idCliente == idCli).Sum(b => b.valorIva).ToString());
                decimal ivaReembolsos = v.validaNum(db.GTINGRESOS.Where(a => a.idMovimiento == idMov && a.tipo == "IVA" && a.anulados == false && a.casilla == "434" && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva).ToString());
                string c484 = (iva - ivaNC - ivaCred - ivaReembolsos).ToString();
                if (v.validaNum(c484) < 0)
                    c484 = "0";
                string c499 = (v.validaNum(c483) + v.validaNum(c484)).ToString();


                string c560 = (decimal.Round(v.validaNum(c550) * 0.05m / 100, 2)).ToString();
                string c564 = "";
                string c524 = "";
                string c526 = "";
                string c527 = "";
                string c563 = "";
                decimal suma1 = v.validaNum(c411) + v.validaNum(c412) + v.validaNum(c420) + v.validaNum(c435) + v.validaNum(c415) + v.validaNum(c416) + v.validaNum(c418);
                try
                {
                    c563 = (decimal.Round(suma1 / v.validaNum(c419), 4)).ToString();
                }
                catch
                {

                }
                try
                {
                    decimal suma3 = v.validaNum(c520) + v.validaNum(c521) + v.validaNum(c534) + v.validaNum(c560) + v.validaNum(c523) + v.validaNum(c524) + v.validaNum(c525) + v.validaNum(c526) - v.validaNum(c527);
                    c564 = (decimal.Round(suma3 * v.validaNum(c563), 2)).ToString();
                    if (v.validaNum(c564) < 0)
                    {
                        c564 = "0";
                    }
                }
                catch
                {

                }
                string c602 = "";
                decimal c601 = v.validaNum(c499) - v.validaNum(c564);
                if (c601 > 0)
                    lblImpCausado.Text = c601.ToString();
                else
                    c602 = (c601 * -1).ToString();

                if (v.validaNum(c564) == 0)
                {
                    c602 = "0";
                }

                string c609 = db.GTINGRESORETE.Where(a => a.idMovimiento == idMov && a.idCliente == idCli && a.estado == true && a.tipo == "IVA").Sum(b => b.valorRetIva).ToString();
                lblRetencionesIVA.Text = c609;



                ////////credito tributario  mes
                ///

                decimal c602mas605 = v.validaNum(c602) + c605;
                decimal c606mas609 = c606 + v.validaNum(c609);
                decimal c601menos605 = c601 - c605;
                decimal c602mas605menos613 = v.validaNum(c602) + c605 - v.validaNum(c613);

                decimal c606mas609menos613 = c606 + v.validaNum(c609) - v.validaNum(c613);
                decimal c601menos605menos606menos609mass613 = 0;
                if (v.validaNum(c602) > 0)
                {
                    c601menos605menos606menos609mass613 = c606 + v.validaNum(c609) - v.validaNum(c613);
                }
                else
                {
                    c601menos605menos606menos609mass613 = c601 - c605 - c606 - v.validaNum(c609) + v.validaNum(c613);
                }
                decimal suma602mas606mas609menos613 = v.validaNum(c602) + c606 + v.validaNum(c609) - v.validaNum(c613);
                string c620 = "";
                string c617 = "";
                string c615 = "";
                if (suma602mas606mas609menos613 < 0)
                {
                    c620 = (suma602mas606mas609menos613 * -1).ToString();
                    c617 = "0";
                    c615 = "0";
                }
                //else
                //{
                //{
                if (v.validaNum(c602) >= 0)
                {

                    c615 = c602mas605.ToString();
                    c617 = c606mas609menos613.ToString();
                }
                decimal c613menos617 = 0;
                if (v.validaNum(c613) > 0)
                {
                    if (v.validaNum(c613) > v.validaNum(c617))
                    {
                        c613menos617 = v.validaNum(c613) - v.validaNum(c617);
                        c617 = "0";
                        //c615 = (v.validaNum(c615) - c613menos617).ToString();
                        //if ((v.validaNum(c615) < 0))
                        if ((c613menos617 < 0))
                        {
                            c620 = (c613menos617 - v.validaNum(c615)).ToString();
                            //c615 = "0";

                        }
                    }

                }
                if (c601 > 0)
                {
                    if (c601 < c605)
                    {
                        //if (c602mas605menos613 < 0)
                        //{
                        //    c615 = "0";
                        //}
                        //else
                        //{
                        //c615 = c602mas605menos613.ToString();
                        c615 = (c605 - c601).ToString();
                        if (c606mas609menos613 >= 0)
                            c617 = (c606mas609menos613).ToString();
                        else
                        {
                            c617 = "0";
                            c620 = (v.validaNum(c617) + c606mas609menos613).ToString();
                            if (v.validaNum(c620) < 0)
                            {
                                c620 = (v.validaNum(c620) * -1).ToString();
                            }
                        }


                        //}


                    }
                    if (c601 > c605)
                    {
                        c615 = "0";
                        if (c601menos605menos606menos609mass613 < 0)
                        {
                            c617 = (c601menos605menos606menos609mass613 * -1).ToString();
                            c620 = "0";
                        }
                        else
                        {
                            c620 = (c601menos605menos606menos609mass613).ToString();
                            c617 = "0";
                        }
                    }
                    

                    lblImpPagarMes.Text = c620;
                }
                
                Datos.GTDECLARACIONIVA inic2 = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                lblCreditoTributarioMes.Text = (inic2.c617 + inic2.c615).ToString();  //(v.validaNum(c615) + v.validaNum(c617)).ToString();revizar

            }
        }
        void calculosSemestral(int mes, Label lblCredTrib, Label lblDevIVA, Label lblVentas, Label lblCompras, Label lblImpCausado, Label lblRetencionesIVA, Label lblCreditoTributarioMes, Label lblImpPagarMes)
        {
            lblIdMovimiento.Text = Session["idMovimiento"].ToString();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                Datos.GTDECLARACIONIVA iv = new Datos.GTDECLARACIONIVA();
                lblIdCli.Text = ini.idCli.ToString();
                int idCli = v.validaNumInt(ini.idCli.ToString());
                DateTime fecInicial;
                DateTime fecFinal;
                int mesDecAnterior = 0;
                int anioDecAnterior = 0;
                decimal c605 = 0;
                decimal c606 = 0;
                int anio = v.validaNumInt(ini.anio.ToString());






                DateTime fecInicialAnt;
                DateTime fecFinalAnt;

                if (mes == 13)
                {
                    fecInicialAnt = Convert.ToDateTime(anio + "/01" + "/01 00:00:00");
                    fecFinalAnt = Convert.ToDateTime(anio + "/06" + "/30 23:59:59");
                }
                else
                {
                    fecInicialAnt = Convert.ToDateTime(anio + "/07" + "/01 00:00:00");
                    fecFinalAnt = Convert.ToDateTime(anio + "/12" + "/31 23:59:59");
                }
                fecInicial = fecInicialAnt;
                fecFinal = fecFinalAnt;
                if (mes == 13)
                    anioDecAnterior = anio - 1;
                else
                    anioDecAnterior = anio;
                try
                {
                    Datos.GTDECLARACIONIVA inic = db.GTDECLARACIONIVA.Single(a => a.mes == mesDecAnterior && a.anio == anioDecAnterior && a.idCliente == idCli);
                    c605 = v.validaNum(inic.c615.ToString());
                    c606 = v.validaNum(inic.c617.ToString());

                }
                catch
                {
                    c605 = v.validaNum(ini.ctCompras.ToString());
                    //606 coge los valores de la 617 de la declaración anterior, si no hay coge del valor ctCompras ingresado en el inicio
                    c606 = v.validaNum(ini.ctRetencion.ToString());
                }

                lblCredTrib.Text = (c605 + c606).ToString();

                ///////////
                ///devoluciones de iva casiller 613  *poner para cada mes
                ///
                try
                {
                    lblDevIVA.Text = ini.rebaja.ToString();
                }
                catch
                {

                }
                string c613 = lblDevIVA.Text;
                ///////////////////////////////////////
                ///ventas
                ///


                string c401 = db.GTINGRESOS.Where(a => a.casilla == "401" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c411 = (v.validaNum(c401) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "411" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c421 = (decimal.Round(v.validaNum(c411) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva401 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "401" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                decimal iva411 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "411" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                string c421 = Convert.ToString(iva401 - iva411);

                string c402 = db.GTINGRESOS.Where(a => a.casilla == "402" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c412 = (v.validaNum(c402) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "412" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c422 = (decimal.Round(v.validaNum(c412) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva402 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "402" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                decimal iva412 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "412" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                string c422 = Convert.ToString(iva402 - iva412);


                string c410 = db.GTINGRESOS.Where(a => a.casilla == "410" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c420 = (v.validaNum(c410) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "420" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                //c430 = (decimal.Round(v.validaNum(c420) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva410 = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.casilla == "410" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                decimal iva420 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "420" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                string c430 = Convert.ToString(iva410 - iva420);

                string c425 = db.GTINGRESOS.Where(a => a.casilla == "425" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c435 = (v.validaNum(c425) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "435" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();
                string c445 = (decimal.Round(v.validaNum(c435) * 0.05m, 2)).ToString();


                string c403 = db.GTINGRESOS.Where(a => a.casilla == "403" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c413 = (v.validaNum(c403) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "413" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                string c404 = db.GTINGRESOS.Where(a => a.casilla == "404" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c414 = (v.validaNum(c404) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "414" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                string c405 = db.GTINGRESOS.Where(a => a.casilla == "405" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c415 = (v.validaNum(c405) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "415" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                string c406 = db.GTINGRESOS.Where(a => a.casilla == "406" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c416 = (v.validaNum(c406) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "416" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                string c407 = db.GTINGRESOS.Where(a => a.casilla == "407" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c417 = (v.validaNum(c407) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "417" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                string c408 = db.GTINGRESOS.Where(a => a.casilla == "408" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString();
                string c418 = (v.validaNum(c408) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "418" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString())).ToString();

                string c419 = (v.validaNum(c411) + v.validaNum(c412) + v.validaNum(c420) + v.validaNum(c435) + v.validaNum(c413) + v.validaNum(c414) + v.validaNum(c415) + v.validaNum(c416) + v.validaNum(c417) + v.validaNum(c418)).ToString();

                lblVentas.Text = c419;



                ///////////////compras
                ///
                 //Compras 
                string c500 = db.GTCOMPRAS.Where(a => a.casilla == "500" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.idCliente == idCli).Sum(b => b.@base).ToString();
                decimal v510 = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "510" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString());
                string c510 = (v.validaNum(c500) - v510).ToString();

                //c520 = (decimal.Round(v.validaNum(c510) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva500 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "500" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva)), 2);
                decimal iva510 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "510" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva)), 2);
                string c520 = Convert.ToString(iva500 - iva510);



                string c501 = db.GTCOMPRAS.Where(a => a.casilla == "501" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c511 = (v.validaNum(c501) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "511" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                //c521 = (decimal.Round(v.validaNum(c511) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva501 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "501" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva)), 2);
                decimal iva511 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "511" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva)), 2);
                string c521 = Convert.ToString(iva501 - iva511);


                string c502 = db.GTCOMPRAS.Where(a => a.casilla == "502" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c512 = (v.validaNum(c502) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "512" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                //c522 = (decimal.Round(v.validaNum(c512) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva502 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "502" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva)), 2);
                decimal iva512 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "512" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva)), 2);
                string c522 = Convert.ToString(iva502 - iva512);

                string c504 = "";
                string c503 = db.GTCOMPRAS.Where(a => a.casilla == "503" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c513 = (v.validaNum(c503) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "513" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();
                string c514 = (v.validaNum(c504) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "514" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                //c523 = (decimal.Round(v.validaNum(c513) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva503 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "503" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva)), 2);
                decimal iva513 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "513" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva)), 2);
                string c523 = Convert.ToString(iva503 - iva513);

                string c505 = db.GTCOMPRAS.Where(a => a.casilla == "505" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c515 = (v.validaNum(c505) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "515" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                //c525 = (decimal.Round(v.validaNum(c515) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva505 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "505" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva)), 2);
                decimal iva515 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "515" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva)), 2);
                string c525 = Convert.ToString(iva505 - iva515);


                string c506 = db.GTCOMPRAS.Where(a => a.casilla == "506" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();

                string c507 = db.GTCOMPRAS.Where(a => a.casilla == "507" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c516 = (v.validaNum(c506) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "516" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();
                string c517 = (v.validaNum(c507) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "517" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                string c508 = db.GTCOMPRAS.Where(a => a.casilla == "508" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c518 = (v.validaNum(c508) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "518" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();


                string c531 = db.GTCOMPRAS.Where(a => a.casilla == "531" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c541 = (v.validaNum(c531) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "541" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                string c530 = db.GTCOMPRAS.Where(a => a.casilla == "530" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.tipo == "IVA" && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c533 = (v.validaNum(c530) - v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "533" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                //c534 = (decimal.Round(v.validaNum(c533) * v.validaNum(db.PARAMETROSGLOBALES.Single().porcentajeIVA.ToString()) / 100, 2)).ToString();
                decimal iva530 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "530" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva)), 2);
                decimal iva533 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "533" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva)), 2);
                string c534 = Convert.ToString(iva530 - iva533);

                string c540 = db.GTCOMPRAS.Where(a => a.casilla == "540" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.idCliente == idCli).Sum(b => b.@base).ToString();
                string c550 = (v.validaNum(c540) - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "550" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.@base).ToString())).ToString();

                decimal sumac510c511c533c550c512c513c514c515;
                sumac510c511c533c550c512c513c514c515 = v.validaNum(c510) + v.validaNum(c511) + v.validaNum(c533) + v.validaNum(c550) + v.validaNum(c512) + v.validaNum(c513) + v.validaNum(c514) + v.validaNum(c515);
                lblCompras.Text = sumac510c511c533c550c512c513c514c515.ToString();


                ////Impuesto causado
                ///
                string c483 = "";
                if (ini.IvaPendiente > 0)
                {
                    c483 = ini.IvaPendiente.ToString();
                    
                }
                else
                {
                    try
                    {
                        decimal p = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente  == idCli).Sum(b => b.valorIva).ToString());
                        if (p != 0)
                            c483 = p.ToString();
                    }
                    catch
                    {

                    }
                }
                decimal iva = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false && a.idCliente == idCli).Sum(b => b.valorAlIva).ToString());//&& a.casilla != "434"
                decimal ivaNC = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli).Sum(b => b.valorIva).ToString());
                decimal ivaCred = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false && a.idCliente == idCli).Sum(b => b.valorIva).ToString());
                decimal ivaReembolsos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.tipo == "IVA" && a.anulados == false && a.casilla == "434" && a.estado == true && a.idCliente == idCli).Sum(b => b.valorAlIva).ToString());
                string c484 = (iva - ivaNC - ivaCred - ivaReembolsos).ToString();
                if (v.validaNum(c484) < 0)
                    c484 = "0";
                string c499 = (v.validaNum(c483) + v.validaNum(c484)).ToString();


                string c560 = (decimal.Round(v.validaNum(c550) * 0.05m / 100, 2)).ToString();
                string c564 = "";
                string c524 = "";
                string c526 = "";
                string c527 = "";
                string c563 = "";
                decimal suma1 = v.validaNum(c411) + v.validaNum(c412) + v.validaNum(c420) + v.validaNum(c435) + v.validaNum(c415) + v.validaNum(c416) + v.validaNum(c418);
                try
                {
                    c563 = (decimal.Round(suma1 / v.validaNum(c419), 4)).ToString();
                }
                catch
                {

                }
                try
                {
                    decimal suma3 = v.validaNum(c520) + v.validaNum(c521) + v.validaNum(c534) + v.validaNum(c560) + v.validaNum(c523) + v.validaNum(c524) + v.validaNum(c525) + v.validaNum(c526) - v.validaNum(c527);
                    c564 = (decimal.Round(suma3 * v.validaNum(c563), 2)).ToString();
                    if (v.validaNum(c564) < 0)
                    {
                        c564 = "0";
                    }
                }
                catch
                {

                }
                string c602 = "";
                decimal c601 = v.validaNum(c499) - v.validaNum(c564);
                if (c601 > 0)
                    lblImpCausado.Text = c601.ToString();
                else
                    c602 = (c601 * -1).ToString();

                if (v.validaNum(c564) == 0)
                {
                    c602 = "0";
                }

                string c609 = db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA").Sum(b => b.valorRetIva).ToString();
                lblRetencionesIVA.Text = c609;



                ////////credito tributario  mes
                ///

                decimal c602mas605 = v.validaNum(c602) + c605;
                decimal c606mas609 = c606 + v.validaNum(c609);
                decimal c601menos605 = c601 - c605;
                decimal c602mas605menos613 = v.validaNum(c602) + c605 - v.validaNum(c613);

                decimal c606mas609menos613 = c606 + v.validaNum(c609) - v.validaNum(c613);
                decimal c601menos605menos606menos609mass613 = 0;
                if (v.validaNum(c602) > 0)
                {
                    c601menos605menos606menos609mass613 = c606 + v.validaNum(c609) - v.validaNum(c613);
                }
                else
                {
                    c601menos605menos606menos609mass613 = c601 - c605 - c606 - v.validaNum(c609) + v.validaNum(c613);
                }
                decimal suma602mas606mas609menos613 = v.validaNum(c602) + c606 + v.validaNum(c609) - v.validaNum(c613);
                string c620 = "";
                string c617 = "";
                string c615 = "";
                if (suma602mas606mas609menos613 < 0)
                {
                    c620 = (suma602mas606mas609menos613 * -1).ToString();
                    c617 = "0";
                    c615 = "0";
                }
                //else
                //{
                //{
                if (v.validaNum(c602) >= 0)
                {

                    c615 = c602mas605.ToString();
                    c617 = c606mas609menos613.ToString();
                }
                decimal c613menos617 = 0;
                if (v.validaNum(c613) > 0)
                {
                    if (v.validaNum(c613) > v.validaNum(c617))
                    {
                        c613menos617 = v.validaNum(c613) - v.validaNum(c617);
                        c617 = "0";
                        //c615 = (v.validaNum(c615) - c613menos617).ToString();
                        //if ((v.validaNum(c615) < 0))
                        if ((c613menos617 < 0))
                        {
                            c620 = (c613menos617 - v.validaNum(c615)).ToString();
                            //c615 = "0";

                        }
                    }

                }
                if (c601 > 0)
                {
                    if (c601 < c605)
                    {
                        //if (c602mas605menos613 < 0)
                        //{
                        //    c615 = "0";
                        //}
                        //else
                        //{
                        //c615 = c602mas605menos613.ToString();
                        c615 = (c605 - c601).ToString();
                        if (c606mas609menos613 >= 0)
                            c617 = (c606mas609menos613).ToString();
                        else
                        {
                            c617 = "0";
                            c620 = (v.validaNum(c617) + c606mas609menos613).ToString();
                            if (v.validaNum(c620) < 0)
                            {
                                c620 = (v.validaNum(c620) * -1).ToString();
                            }
                        }


                        //}


                    }
                    if (c601 > c605)
                    {
                        c615 = "0";
                        if (c601menos605menos606menos609mass613 < 0)
                        {
                            c617 = (c601menos605menos606menos609mass613 * -1).ToString();
                            c620 = "0";
                        }
                        else
                        {
                            c620 = (c601menos605menos606menos609mass613).ToString();
                            c617 = "0";
                        }
                    }
     
                    lblImpPagarMes.Text = c620;
                }
                Datos.GTDECLARACIONIVA inic2 = db.GTDECLARACIONIVA.Single(a => a.idInicial == idMov);
                lblCreditoTributarioMes.Text = (inic2.c617 + inic2.c615).ToString();  //(v.validaNum(c615) + v.validaNum(c617)).ToString();revizar


            }
        }
    }
}