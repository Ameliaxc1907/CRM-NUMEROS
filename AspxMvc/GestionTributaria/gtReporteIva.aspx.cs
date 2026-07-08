using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Shared;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class gtReporteIva : System.Web.UI.Page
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
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int idMov = v.validaNumInt(lblIdMovimiento.Text); http://localhost:1428/GestionTributaria/gtReporteIva.aspx.cs
                    Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                    int idCliente = v.validaNumInt(ini.idCli.ToString());
                    lblIdCliente.Text = ini.idCli.ToString();
                    int mes = v.validaNumInt(ini.desdeMesNum.ToString());
                    int anio = v.validaNumInt(ini.anio.ToString());
                    txtAnioInicio.Text = anio.ToString();
                    lblNombre.Text = db.CLIENTES.Single(a => a.codCliente == ini.idCli).nombreRazonSocial;
                    txtEmail.Text = db.CLIENTES.Single(a => a.codCliente == ini.idCli).correo;
                    if (mes < 13)
                    {
                        lblTipo.Text = "MENSUAL";
                        lblMes.Text = ddlMesInicio.SelectedItem.Text;
                        calcularCampos();
                    }
                    else
                    {

                        if (ini.desdeMes == "PRIMER SEMESTRE")
                        {
                            lblTipo.Text = "SEMESTRAL";
                            lblMes.Text = "PRIMER SEMESTRE";
                            ddlMesInicio.SelectedValue = "13";
                        }
                        else
                        {
                            lblTipo.Text = "SEMESTRAL";
                            lblMes.Text = "SEGUNDO SEMESTRE";
                            ddlMesInicio.SelectedValue = "14";
                        }
                        calcularCampos6Meses(v.validaNumInt(ddlMesInicio.SelectedValue), anio, idCliente);
                    }
                }

            }
        }
        void calcularCampos()
        {
            ReportDocument rep = new ReportDocument();
            decimal baseIvaIng = 0;
            decimal baseIvaNC = 0;
            decimal baseSinIvaIng = 0;
            decimal baseSinIvaNC = 0;
            decimal baseIvaIngIVA = 0;
            decimal baseIvaNCIVA = 0;
            decimal baseIvaIngC = 0;
            decimal baseIvaNCC = 0;
            decimal baseSinIvaIngC = 0;
            decimal baseSinIvaNCC = 0;
            decimal baseIvaIngIVAC = 0;
            decimal baseIvaNCIVAC = 0;
            decimal retencion = 0;
            string nombre = "";
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                int idCLi = v.validaNumInt(lblIdCliente.Text);
                //ingresos
                baseIvaIng = v.validaNum(db.GTINGRESOS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false && a.tarifa != 0).Sum(b => b.@base).ToString());
                baseIvaNC = v.validaNum(db.GTNOTASCREDITO.Where(a => a.idMovimiento == idMov && a.estado == true && a.tarifa != 0).Sum(b => b.@base).ToString());
                baseIvaIngIVA = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                baseIvaNCIVA = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                try
                {
                    baseSinIvaIng = v.validaNum(db.GTINGRESOS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false && a.tarifa == 0).Sum(b => b.@base).ToString());

                }
                catch
                {

                }
                try
                {
                    baseSinIvaNC = v.validaNum(db.GTNOTASCREDITO.Where(a => a.idMovimiento == idMov && a.estado == true && a.tarifa == 0).Sum(b => b.@base).ToString());
                }
                catch
                {

                }

                retencion = v.validaNum(db.GTINGRESORETE.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Sum(b => b.valorRetIva).ToString());
                nombre = db.CLIENTES.Single(a => a.codCliente == idCLi).nombreRazonSocial;



                //Compras 
                baseIvaIngC = v.validaNum(db.GTCOMPRAS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.tarifa != 0).Sum(b => b.@base).ToString());
                baseIvaNCC = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tarifa != 0).Sum(b => b.@base).ToString());
                baseIvaIngIVAC = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Sum(b => b.valorAlIva)), 2);
                baseIvaNCIVAC = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                baseSinIvaIngC = v.validaNum(db.GTCOMPRAS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.tarifa == 0).Sum(b => b.@base).ToString());
                baseSinIvaNCC = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tarifa == 0).Sum(b => b.@base).ToString());

                rep = new ReportDocument();

                rep.Load(Server.MapPath(@"..\Reportes\gtRepIva.rpt"));
                rep.SetParameterValue("tipo", lblTipo.Text);
                rep.SetParameterValue("perdiodo", lblMes.Text);
                rep.SetParameterValue("nombre", nombre);
                rep.SetParameterValue("base", baseIvaIng - baseIvaNC);
                rep.SetParameterValue("iva", baseIvaIngIVA - baseIvaNCIVA);
                rep.SetParameterValue("retencion", retencion);
                rep.SetParameterValue("totalFac", baseSinIvaIng - baseSinIvaNC);
                rep.SetParameterValue("baseCompra", baseIvaIngC - baseIvaNCC);
                rep.SetParameterValue("ivaCompra", baseIvaIngIVAC - baseIvaNCIVAC);
                rep.SetParameterValue("comprasSinIva", baseSinIvaIngC - baseSinIvaNCC);

                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                DateTime fecActual;
                int mes = v.validaNumInt(ini.desdeMesNum.ToString());
                int anio = v.validaNumInt(ini.anio.ToString());
                int idCliente = v.validaNumInt(ini.idCli.ToString());
                decimal c483 = 0;
                decimal c484 = 0;
                try
                {
                    fecActual = Convert.ToDateTime(anio + "/" + mes + "/01");

                }
                catch
                {
                    return;
                }

                int mesDecAnterior = 0;
                int anioDecAnterior = 0;
                DateTime fecResultante = fecActual.AddMonths(-1);

                mesDecAnterior = fecResultante.Month;
                if (mesDecAnterior == 12 || mesDecAnterior == 11 || mesDecAnterior == 10)
                    anioDecAnterior = anio - 1;
                else
                    anioDecAnterior = anio;
                if (ini.IvaPendiente > 0)
                {
                    c483 = v.validaNum (ini.IvaPendiente.ToString ());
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
                            c483 = p;
                    }
                    catch
                    {

                    }
                }
                decimal iva = v.validaNum(db.GTINGRESOS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva).ToString());//&& a.casilla != "434"
                decimal ivaNC = v.validaNum(db.GTNOTASCREDITO.Where(a => a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva).ToString());
                decimal ivaCred = v.validaNum(db.GTINGRESOS.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorIva).ToString());
                decimal ivaReembolsos = v.validaNum(db.GTINGRESOS.Where(a => a.idMovimiento == idMov && a.tipo == "IVA" && a.anulados == false && a.casilla == "434" && a.estado == true).Sum(b => b.valorAlIva).ToString());
                c484 = iva - ivaNC - ivaCred - ivaReembolsos;
                rep.SetParameterValue("consolidadoIva", c484 + c483);


                decimal c564 = 0;
                decimal c520 = 0;
                decimal c521 = 0;
                decimal c534 = 0;
                decimal c560 = 0;
                decimal c523 = 0;
                decimal c524 = 0;
                decimal c525 = 0;
                decimal c526 = 0;
                decimal c527 = 0;
                decimal c563 = 0;
                decimal iva500 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "500" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva510 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "510" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c520 = iva500 - iva510;
                decimal iva501 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "501" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva511 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "511" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c521 = iva501 - iva511;
                decimal iva503 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "503" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva513 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "513" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c523 = iva503 - iva513;
                decimal iva505 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "505" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva515 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "515" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c525 = iva505 - iva515;
                decimal iva530 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "530" && a.tipo == "IVA" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva533 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "533" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.valorIva)), 2);
                c534 = iva530 - iva533;
                decimal c540 = v.validaNum(db.GTCOMPRAS.Where(a => a.casilla == "540" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Sum(b => b.@base).ToString());
                decimal c550 = (c540 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "550" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString()));

                c560 = (decimal.Round(c550 * 0.05m / 100, 2));
                try
                {
                    decimal c401 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "401" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c411 = v.validaNum((c401 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "411" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c402 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "402" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c412 = v.validaNum((c402 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "412" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c410 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "410" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c420 = v.validaNum((c410 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "420" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c403 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "403" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c413 = v.validaNum((c403 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "413" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c404 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "404" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c414 = v.validaNum((c404 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "414" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c407 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "407" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c417 = v.validaNum((c407 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "417" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c425 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "425" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c435 = v.validaNum((c425 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "435" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c405 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "405" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c415 = v.validaNum((c405 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "415" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c406 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "406" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c416 = v.validaNum((c406 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "416" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c408 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "408" && a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c418 = v.validaNum((c408 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "418" && a.idMovimiento == idMov && a.estado == true).Sum(b => b.@base).ToString())).ToString());



                    decimal suma1 = c411 + c412 + c420 + c435 + c415 + c416 + c418;

                    decimal c419 = c411 + c412 + c420 + c435 + c413 + c414 + c415 + c416 + c417 + c418;



                    c563 = decimal.Round(suma1 / c419, 2);
                }
                catch
                {

                }
                try
                {
                    decimal suma3 = c520 + c521 + c534 + c560 + c523 + c524 + c525 + c526 - c527;
                    c564 = (decimal.Round(suma3 * c563, 2));
                    if (c564 < 0)
                    {
                        c564 = 0;
                    }
                }
                catch
                {

                }

                rep.SetParameterValue("consolidadoCompras", c564);
                //rep.SetParameterValue("consolidadoRetencion", "");

                decimal c605 = 0;
                decimal c606 = 0;
                //int mesDecAnterior = 0;
                //int anioDecAnterior = 0;
                //DateTime fecResultante = fecActual.AddMonths(-1);

                mesDecAnterior = fecResultante.Month;
                try
                {
                    Datos.GTDECLARACIONIVA inic = db.GTDECLARACIONIVA.Single(a => a.mes == mesDecAnterior && a.anio == anioDecAnterior && a.idCliente == idCliente);
                    c605 = v.validaNum(inic.c615.ToString());
                    c606 = v.validaNum(inic.c617.ToString());

                }
                catch
                {
                    c605 = v.validaNum((ini.ctCompras).ToString());
                    //606 coge los valores de la 617 de la declaración anterior, si no hay coge del valor ctCompras ingresado en el inicio
                    c606 = v.validaNum((ini.ctRetencion).ToString());
                }

                rep.SetParameterValue("consolidadoCredTrib", c605 + c606);
                if (c605 + c606 + c564 + -c484 + c483 + retencion > 0)
                {
                    rep.SetParameterValue("creditoTributario", c605 + c606 + c564 + -(c484 + c483) + retencion);
                }
                else
                {
                    rep.SetParameterValue("creditoTributario", 0);
                }
                if ((c484 + c483) - (c605 + c606 + c564 + retencion) > 0)
                {
                    rep.SetParameterValue("impuestoPagar", (c484 + c483) - (c605 + c606 + c564 + retencion));
                }
                else
                    rep.SetParameterValue("impuestoPagar", "");
            }
            ExportOptions crExportOptions;
            DiskFileDestinationOptions crDestination = new DiskFileDestinationOptions();
            PdfRtfWordFormatOptions tipo = new PdfRtfWordFormatOptions();
            string fecHora = Convert.ToString(DateTime.Now).Replace("/", "").Replace(":", "").Replace(" ", "");
            crDestination.DiskFileName = Server.MapPath("..\\temporales\\RepIng" + fecHora + ".pdf");

            crExportOptions = rep.ExportOptions;
            {
                crExportOptions.ExportDestinationType = ExportDestinationType.DiskFile;
                crExportOptions.ExportFormatType = ExportFormatType.PortableDocFormat;
                crExportOptions.ExportDestinationOptions = crDestination;
                crExportOptions.ExportFormatOptions = tipo;
            }
            try
            {
                rep.Export();
                rep.Dispose();
                rep.Close();
            }
            catch (Exception ex)
            {
                rep.Dispose();
                rep.Close();
            }
            RadPdfViewer1.PdfjsProcessingSettings.File = "../temporales/RepIng" + fecHora + ".pdf";
            lblUrl.Text = "..\\temporales\\RepIng" + fecHora + ".pdf";
        }

        /// <summary>
        /// ////////////////////////////////////////////////////////////////////////////////////////
        /// </summary>
        /// <param name="periodo"></param>
        /// <param name="anio"></param>
        /// <param name="idCli"></param>
        void calcularCampos6Meses(int periodo, int anio, int idCli)
        {
            ReportDocument rep = new ReportDocument();
            DateTime fecInicial;
            DateTime fecFinal;
            if (periodo == 6)
            {
                fecInicial = Convert.ToDateTime(anio + "/01" + "/01 00:00:00");
                fecFinal = Convert.ToDateTime(anio + "/06" + "/30 23:59:59");
            }
            else
            {
                fecInicial = Convert.ToDateTime(anio + "/07" + "/01 00:00:00");
                fecFinal = Convert.ToDateTime(anio + "/12" + "/31 23:59:59");
            }
            decimal baseIvaIng = 0;
            decimal baseIvaNC = 0;
            decimal baseIvaIngIVA = 0;
            decimal baseIvaNCIVA = 0;
            decimal baseIvaIngC = 0;
            decimal baseIvaNCC = 0;
            decimal baseIvaIngIVAC = 0;
            decimal baseIvaNCIVAC = 0;
            decimal baseSinIvaIngC = 0;
            decimal baseSinIvaNCC = 0;
            decimal retencion = 0;
            string nombre = "";
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                int idCLi = v.validaNumInt(lblIdCliente.Text);
                //ingresos
                baseIvaIng = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                baseIvaNC = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString());
                baseIvaIngIVA = decimal.Round(Convert.ToDecimal(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                baseIvaNCIVA = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                retencion = v.validaNum(db.GTINGRESORETE.Where(a => a.idMovimiento == idMov && a.estado == true && a.tipo == "IVA").Sum(b => b.valorRetIva).ToString());
                nombre = db.CLIENTES.Single(a => a.codCliente == idCLi).nombreRazonSocial;



                //Compras 
                baseIvaIngC = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                baseIvaNCC = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.@base).ToString());
                baseIvaIngIVAC = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva)), 2);
                baseIvaNCIVAC = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva)), 2);
                baseSinIvaIngC = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.tarifa == 0).Sum(b => b.@base).ToString());
                baseSinIvaNCC = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tarifa == 0).Sum(b => b.@base).ToString());

                rep = new ReportDocument();

                rep.Load(Server.MapPath(@"..\Reportes\gtRepIva.rpt"));
                rep.SetParameterValue("tipo", lblTipo.Text);
                rep.SetParameterValue("perdiodo", lblMes.Text);
                rep.SetParameterValue("nombre", nombre);
                rep.SetParameterValue("base", baseIvaIng - baseIvaNC);
                rep.SetParameterValue("iva", baseIvaIngIVA - baseIvaNCIVA);
                rep.SetParameterValue("retencion", retencion);
                rep.SetParameterValue("totalFac", baseSinIvaIngC - baseSinIvaNCC);
                rep.SetParameterValue("baseCompra", baseIvaIngC - baseIvaNCC);
                rep.SetParameterValue("ivaCompra", baseIvaIngIVAC - baseIvaNCIVAC);
                rep.SetParameterValue("comprasSinIva", baseSinIvaIngC - baseSinIvaNCC);



                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                DateTime fecActual;
                int mes = v.validaNumInt(ini.desdeMesNum.ToString());
                int idCliente = v.validaNumInt(ini.idCli.ToString());
                decimal c483 = 0;
                decimal c484 = 0;
             
                if (ini.IvaPendiente > 0)
                {
                    c483 = v.validaNum(ini.IvaPendiente.ToString());
                  
                }
                else
                {
                    try
                    {
                        decimal p = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCliente).Sum(b => b.valorIva).ToString());
                        if (p != 0)
                            c483 = v.validaNum(p.ToString());
                    }
                    catch
                    {

                    }
                }
                decimal iva = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorAlIva).ToString());//&& a.casilla != "434"
                decimal ivaNC = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.valorIva).ToString());
                decimal ivaCred = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.valorIva).ToString());
                decimal ivaReembolsos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.tipo == "IVA" && a.anulados == false && a.casilla == "434" && a.estado == true).Sum(b => b.valorAlIva).ToString());
                c484 = iva - ivaNC - ivaCred - ivaReembolsos;
                rep.SetParameterValue("consolidadoIva", c484 + c483);


                decimal c564 = 0;
                decimal c520 = 0;
                decimal c521 = 0;
                decimal c534 = 0;
                decimal c560 = 0;
                decimal c523 = 0;
                decimal c524 = 0;
                decimal c525 = 0;
                decimal c526 = 0;
                decimal c527 = 0;
                decimal c563 = 0;
                decimal iva500 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "500" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva510 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "510" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.valorIva)), 2);
                c520 = iva500 - iva510;
                decimal iva501 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "501" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva511 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "511" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.valorIva)), 2);
                c521 = iva501 - iva511;
                decimal iva503 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "503" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva513 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "513" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.valorIva)), 2);
                c523 = iva503 - iva513;
                decimal iva505 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "505" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva515 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "515" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.valorIva)), 2);
                c525 = iva505 - iva515;
                decimal iva530 = decimal.Round(Convert.ToDecimal(db.GTCOMPRAS.Where(a => a.casilla == "530" && a.tipo == "IVA" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.valorAlIva)), 2);
                decimal iva533 = decimal.Round(Convert.ToDecimal(db.GTNOTASCREDITOCOMPRAS.Where(a => a.casilla == "533" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.valorIva)), 2);
                c534 = iva530 - iva533;
                decimal c540 = v.validaNum(db.GTCOMPRAS.Where(a => a.casilla == "540" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA").Sum(b => b.@base).ToString());
                decimal c550 = (c540 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "550" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.@base).ToString()));

                c560 = (decimal.Round(c550 * 0.05m / 100, 2));
                try
                {
                    decimal c401 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "401" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c411 = v.validaNum((c401 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "411" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c402 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "402" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c412 = v.validaNum((c402 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "412" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c410 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "410" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c420 = v.validaNum((c410 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "420" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c403 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "403" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c413 = v.validaNum((c403 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "413" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c404 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "404" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c414 = v.validaNum((c404 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "414" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c407 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "407" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c417 = v.validaNum((c407 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "417" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c425 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "425" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c435 = v.validaNum((c425 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "435" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c405 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "405" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c415 = v.validaNum((c405 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "415" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c406 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "406" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c416 = v.validaNum((c406 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "416" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.@base).ToString())).ToString());

                    decimal c408 = v.validaNum(db.GTINGRESOS.Where(a => a.casilla == "408" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.tipo == "IVA" && a.anulados == false).Sum(b => b.@base).ToString());
                    decimal c418 = v.validaNum((c408 - v.validaNum(db.GTNOTASCREDITO.Where(a => a.casilla == "418" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true).Sum(b => b.@base).ToString())).ToString());



                    decimal suma1 = c411 + c412 + c420 + c435 + c415 + c416 + c418;

                    decimal c419 = c411 + c412 + c420 + c435 + c413 + c414 + c415 + c416 + c417 + c418;



                    c563 = decimal.Round(suma1 / c419, 2);
                }
                catch
                {

                }
                try
                {
                    decimal suma3 = c520 + c521 + c534 + c560 + c523 + c524 + c525 + c526 - c527;
                    c564 = (decimal.Round(suma3 * c563, 2));
                    if (c564 < 0)
                    {
                        c564 = 0;
                    }
                }
                catch
                {

                }

                rep.SetParameterValue("consolidadoCompras", c564);
                //rep.SetParameterValue("consolidadoRetencion", "");

                decimal c605 = 0;
                decimal c606 = 0;
                int mesDecAnterior = 0;
                int anioDecAnterior = 0;


                if (mes == 13)
                    anioDecAnterior = anio - 1;
                else
                    anioDecAnterior = anio;
                try
                {
                    Datos.GTDECLARACIONIVA inic = db.GTDECLARACIONIVA.Single(a => a.mes == mesDecAnterior && a.anio == anioDecAnterior && a.idCliente == idCliente);
                    c605 = v.validaNum(inic.c615.ToString());
                    c606 = v.validaNum(inic.c617.ToString());

                }
                catch
                {
                    c605 = v.validaNum((ini.ctCompras).ToString());
                    //606 coge los valores de la 617 de la declaración anterior, si no hay coge del valor ctCompras ingresado en el inicio
                    c606 = v.validaNum((ini.ctRetencion).ToString());
                }

                rep.SetParameterValue("consolidadoCredTrib", c605 + c606);
                if (c605 + c606 + c564 + -c484 + c483 + retencion > 0)
                {
                    rep.SetParameterValue("creditoTributario", c605 + c606 + c564 + -(c484 + c483) + retencion);
                }
                else
                {
                    rep.SetParameterValue("creditoTributario", 0);
                }
                if ((c484 + c483) - (c605 + c606 + c564 + retencion) > 0)
                {
                    rep.SetParameterValue("impuestoPagar", (c484 + c483) - (c605 + c606 + c564 + retencion));
                }
                else
                    rep.SetParameterValue("impuestoPagar", "");
            }




            ExportOptions crExportOptions;
            DiskFileDestinationOptions crDestination = new DiskFileDestinationOptions();
            PdfRtfWordFormatOptions tipo = new PdfRtfWordFormatOptions();
            string fecHora = Convert.ToString(DateTime.Now).Replace("/", "").Replace(":", "").Replace(" ", "");
            crDestination.DiskFileName = Server.MapPath("..\\temporales\\RepIng" + fecHora + ".pdf");

            crExportOptions = rep.ExportOptions;
            {
                crExportOptions.ExportDestinationType = ExportDestinationType.DiskFile;
                crExportOptions.ExportFormatType = ExportFormatType.PortableDocFormat;
                crExportOptions.ExportDestinationOptions = crDestination;
                crExportOptions.ExportFormatOptions = tipo;
            }
            try
            {
                rep.Export();
                rep.Dispose();
                rep.Close();
            }
            catch (Exception ex)
            {
                rep.Dispose();
                rep.Close();
            }
            RadPdfViewer1.PdfjsProcessingSettings.File = "../temporales/RepIng" + fecHora + ".pdf";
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

        protected void ImageButton1_Click(object sender, ImageClickEventArgs e)
        {

        }

        protected void ddlMesInicio_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        protected void btnReporte_Click(object sender, EventArgs e)
        {

        }

        protected void brnEmail_Click(object sender, EventArgs e)
        {
            try
            {
                string mensaje;
                mensaje = "Estimado(a) cliente,</br>";
                mensaje += lblNombre.Text + "</br>";
                mensaje += "Gracias por preferirnos, adjunto encontrará su reporte de IVA correspondiente al año " + txtAnioInicio.Text + ", mes: " + ddlMesInicio.SelectedItem.Text + " en formato PDF</br>";
                mensaje += "Saludos Cordiales.</br></br>";
                mensaje += "Números Asesores";
                Clases.EnvioEmail email = new Clases.EnvioEmail();
                email.EnviarMailReportes(txtEmail.Text, "", "Reporte IVA Números Asesores", mensaje, Server.MapPath(lblUrl.Text));

            }
            catch (Exception ex)
            {

            }
        }
    }
}