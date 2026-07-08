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
    public partial class gtReporteRenta : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        decimal suma = 0;
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                lblIdMovimiento.Text = Session["idMovimiento"].ToString();
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                    lblAnio.Text = ini.anio.ToString();
                    lblNombre.Text = db.CLIENTES.Single(a => a.codCliente == ini.idCli).nombreRazonSocial;
                    txtEmail.Text = db.CLIENTES.Single(a => a.codCliente == ini.idCli).correo;
                    lblIdCli.Text = ini.idCli.ToString();
                    lblRegimen.Text = ini.regimen.ToString();
                    calcular();
                }
            }

        }
        void calcular()
        {
            ReportDocument rep = new ReportDocument();
            rep = new ReportDocument();
            rep.Load(Server.MapPath(@"..\Reportes\gtRepRenta.rpt"));
            int idMov = v.validaNumInt(lblIdMovimiento.Text);
            decimal sumaTipoFac = 0;
            try
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                DataTable dt = sql.EjecutarConsulta("select  alimentacion as Alimentación, vivienda, educacion, vestimenta, salud,turismo from GTGASTOSPERSONALES where idMovimiento = " + idMov, null).Tables[0];
                rep.Subreports[0].SetDataSource(dt);
            }
            catch
            {

            }
            //ingresos
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                decimal c191 = 0;
                decimal c170 = 0;
                decimal c175 = 0;
                try
                {
                    var exc = db.GTRENTASEXENTAS.Single(a => a.idMovimiento == idMov);
                    rep.SetParameterValue("ingLoteria", ""); exc.loteria.ToString();
                    rep.SetParameterValue("herencia", ""); exc.herencia.ToString();
                    rep.SetParameterValue("pensiones", ""); exc.pensiones.ToString();
                    rep.SetParameterValue("rendimiento", ""); exc.rendimientos.ToString();
                    rep.SetParameterValue("bonificacion", ""); exc.bonificacion.ToString();
                    rep.SetParameterValue("otrosIngEx", ""); exc.otros.ToString();
                    c191 = v.validaNum(exc.ExoAgroExp.ToString());
                    c170 = v.validaNum(exc.ExoBananera.ToString());
                    c175 = v.validaNum(exc.exoneracion1.ToString());
                }
                catch
                {
                    rep.SetParameterValue("ingLoteria", "");
                    rep.SetParameterValue("herencia", "");
                    rep.SetParameterValue("pensiones", "");
                    rep.SetParameterValue("rendimiento", "");
                    rep.SetParameterValue("bonificacion", "");
                    rep.SetParameterValue("otrosIngEx", "");

                }
                try
                {
                    var exc2 = db.GTINGRESOSRELDEP.Single(a => a.idMovimiento == idMov);
                    rep.SetParameterValue("decTer", (exc2.decimoCuarto + exc2.decimoTercer + exc2.Fondo).ToString());
                }
                catch
                {
                    rep.SetParameterValue("decTer", "");

                }

                try
                {
                    rep.SetParameterValue("valorVentas", db.GTINGRESOINFORMATIVO.Single(a => a.idMovimiento == idMov).informativo.ToString());
                }
                catch
                {
                    rep.SetParameterValue("valorVentas", "");
                }

                DateTime fecInicial = Convert.ToDateTime(lblAnio.Text + "/01" + "/01 00:00:00");
                DateTime fecFinal = Convert.ToDateTime(lblAnio.Text + "/12" + "/31 23:59:59");
                int idCli = v.validaNumInt(lblIdCli.Text);
                List<int?> c = new List<int?>();
                decimal ingresos;
                decimal egresos;

                rep.SetParameterValue("nombre", lblNombre.Text);
                decimal valorTipoRimpe2 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 9 || a.tipoFacturacion == 8 || a.tipoFacturacion == 2)).Sum(b => b.@base).ToString());
                decimal valorTipoRimpeNC2 = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 9 || a.tipoFacturacion == 8 || a.tipoFacturacion == 2)).Sum(b => b.@base).ToString());
                decimal valorTipoRimpe2Eg = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 9 || a.tipoFacturacion == 8 || a.tipoFacturacion == 2)).Sum(b => b.@base).ToString());
                decimal valorTipoRimpeNC2Eg = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 9 || a.tipoFacturacion == 8 || a.tipoFacturacion == 2)).Sum(b => b.@base).ToString());



                c = act("611", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                rep.SetParameterValue("actividadIng", ingresos - egresos);

                c = act("631", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(1);
                sumaTipoFac += sumaEmpDep(2);
                sumaTipoFac += sumaEmpDep(14);
                sumaTipoFac += sumaEmpDep(13);
                sumaTipoFac += sumaEmpDep(12);
                sumaTipoFac += sumaEmpDep(15);
                sumaTipoFac += sumaEmpDep(10);
                sumaTipoFac += sumaEmpDep(8);
                sumaTipoFac += sumaEmpDep(9);
                decimal c631 = ingresos - egresos + sumaTipoFac;
                suma = 0;
                sumaTipoFac = 0;

                rep.SetParameterValue("actividadEgr", c631);
                c = act("611", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal c611 = ingresos - egresos;

                c = act("612", 1);
                decimal ingresosLibreI = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal egresosLibreI = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal c612 = ingresosLibreI - egresosLibreI;
                rep.SetParameterValue("libreIng", c612);
                c = act("632", 2);
                decimal ingresosLibreE = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.casilla != "535" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal egresosLibreE = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(3);
                decimal c632 = ingresosLibreE - egresosLibreE + sumaTipoFac;
                suma = 0;
                sumaTipoFac = 0;

                rep.SetParameterValue("libreGas", c632);

                c = act("613", 1);
                decimal ingresosOcupacionI = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal egresosOcupacionI = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal c613 = ingresosOcupacionI - egresosOcupacionI;
                rep.SetParameterValue("ocupacionIng", c613);

                c = act("633", 2);
                decimal ingresosOcupacionE = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal egresosOcupacionE = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal c633 = 0;
                sumaTipoFac = sumaEmpDep(4);
                c633 = ingresosOcupacionE - egresosOcupacionE + sumaTipoFac;
                suma = 0;
                sumaTipoFac = 0;
                rep.SetParameterValue("ocupacionGas", c633);

                c = act("614", 3);
                decimal ingresos614 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal egresos614 = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal c614 = ingresos614 - egresos614;
                rep.SetParameterValue("arriendoBienIng", c614);

                c = act("634", 2);
                decimal ingresos634 = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal egresos634 = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(5);
                decimal c634 = ingresos634 - egresos634 + sumaTipoFac;
                suma = 0;
                sumaTipoFac = 0;
                rep.SetParameterValue("arriendoBienGas", c634);

                c = act("615", 3);
                decimal ingresos615 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal egresos615 = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal c615 = ingresos615 - egresos615;
                rep.SetParameterValue("arriendoOtrosIng", c615);

                c = act("635", 2);
                decimal ingresos635 = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal egresos635 = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(6);
                decimal c635 = ingresos635 - egresos635 + sumaTipoFac;
                suma = 0;
                sumaTipoFac = 0;
                rep.SetParameterValue("arriendoOtrosGas", c635);

                c = act("616", 3);
                decimal ingresos616 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal egresos616 = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal c616 = ingresos616 - egresos616;
                rep.SetParameterValue("rentaIng", c616);

                c = act("636", 2);
                decimal ingresos636 = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal egresos636 = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(7);
                decimal c636 = ingresos636 - egresos636 + sumaTipoFac;
                suma = 0;
                sumaTipoFac = 0;
                rep.SetParameterValue("rentaGas", c636);
                decimal ingresosRegalias = 0;
                try
                {
                    ingresosRegalias = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).regalias.ToString());
                    rep.SetParameterValue("regaliasIng", ingresosRegalias);
                }
                catch
                {
                    rep.SetParameterValue("regaliasIng", "");
                }

                decimal ingresosRend = 0;
                try
                {
                    ingresosRend = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).rendFin.ToString());
                    rep.SetParameterValue("rendIng", ingresosRend);
                }
                catch
                {
                    rep.SetParameterValue("rendIng", "");
                }

                decimal ingresosDiv = 0;
                try
                {
                    ingresosDiv = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).divRes.ToString());
                    rep.SetParameterValue("diviRecIng", ingresosDiv);
                }
                catch
                {
                    rep.SetParameterValue("diviRecIng", "");
                }
                decimal ingresosDivNo = 0;
                try
                {
                    ingresosDivNo = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).divNoRes.ToString());
                    rep.SetParameterValue("diviRecSocIng", ingresosDivNo);
                }
                catch
                {
                    rep.SetParameterValue("diviRecSocIng", "");
                }
                decimal ingresosOtros = 0;
                try
                {
                    ingresosOtros = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).otros.ToString());
                    rep.SetParameterValue("otrasRentIng", ingresosOtros);
                }
                catch
                {
                    rep.SetParameterValue("otrasRentIng", "");
                }
                decimal ingresosIngExt = 0;
                try
                {
                    ingresosIngExt = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).ingExt.ToString());
                    rep.SetParameterValue("otrasRentExtIng", ingresosIngExt);
                }
                catch
                {
                    rep.SetParameterValue("otrasRentExtIng", "");
                }


                c = act("765", 3);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                rep.SetParameterValue("ingRegIng", ingresos - egresos);
                decimal c765 = ingresos - egresos;
                c = act("766", 4);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                rep.SetParameterValue("ingRegGas", ingresos - egresos);
                decimal sueldoSal = 0;
                decimal sobresueldo = 0;
                decimal participacion = 0;
                try
                {
                    sueldoSal = v.validaNum(db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.suedos).ToString());
                    sobresueldo = v.validaNum(db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.sobresueldos).ToString());
                    participacion = v.validaNum(db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.participacion).ToString());

                    rep.SetParameterValue("sueldoIng", (sueldoSal + sobresueldo + participacion).ToString());
                    rep.SetParameterValue("sueldoGas", db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.aporte).ToString());
                }
                catch
                {
                    rep.SetParameterValue("sueldoIng", "");
                    rep.SetParameterValue("sueldoGas", "");

                }

                try
                {

                    decimal eduacion = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).educacion.ToString());
                    decimal salud = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).salud.ToString());
                    decimal alimentacion = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).alimentacion.ToString());
                    decimal vivienda = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).vivienda.ToString());
                    decimal vestimenta = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).vestimenta.ToString());
                    decimal turismo = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).turismo.ToString());

                    rep.SetParameterValue("cargas", db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).numCargas.ToString());
                    rep.SetParameterValue("eduacion", eduacion);
                    rep.SetParameterValue("salud", salud);
                    rep.SetParameterValue("alimentacion", alimentacion);
                    rep.SetParameterValue("vivienda", vivienda);
                    rep.SetParameterValue("vestimenta", vestimenta);
                    rep.SetParameterValue("turismo", turismo);




                    rep.SetParameterValue("totalGastos", eduacion + salud + vivienda + vestimenta + turismo + alimentacion);
                }
                catch
                {
                    rep.SetParameterValue("cargas", "");
                    rep.SetParameterValue("eduacion", "");
                    rep.SetParameterValue("salud", "");
                    rep.SetParameterValue("alimentacion", "");
                    rep.SetParameterValue("vivienda", "");
                    rep.SetParameterValue("vestimenta", "");
                    rep.SetParameterValue("turismo", "");

                    rep.SetParameterValue("totalGastos", 0);
                }




                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                int idCliente = v.validaNumInt(ini.idCli.ToString());
                int mes = v.validaNumInt(ini.desdeMesNum.ToString());
                int anio = v.validaNumInt(ini.anio.ToString());
                string terceraEdad = ini.aplicaTerceraEdad;
                string discapacidad = ini.aplicaDiscapacidad;
                int casillaDisc = v.validaNumInt(ini.actividadRebaja.ToString());
                int casillaDiscDis = v.validaNumInt(ini.actividadRebajaDis.ToString());
                decimal c783 = 0;
                if (terceraEdad == "SI")
                {
                    c783 = v.validaNum(db.GTBASEIMPONIBLEANUAL.Where(a => a.anio == anio).Sum(b => b.baseImp).ToString());
                    rep.SetParameterValue("rebajaTer", db.GTBASEIMPONIBLEANUAL.Where(a => a.anio == anio).Sum(b => b.baseImp).ToString());
                }
                else
                {
                    rep.SetParameterValue("rebajaTer", "");
                }
                string c791 = "";
                if (discapacidad == "SI")
                {
                    c791 = db.GTBASEIMPONIBLEANUAL.Where(a => a.anio == anio).Sum(b => b.baseImp).ToString();
                    c791 = (v.validaNum(c791) * 2).ToString();
                    int? por = ini.c790;
                    try
                    {
                        int? beneficio = db.GTDISCAPACIDADBENEFICIOPARAM.Single(a => a.gradoDiscapcidad == por).porcentajeBeneficio;
                        c791 = (v.validaNum(c791) * beneficio / 100).ToString();
                    }
                    catch
                    {

                    }
                    rep.SetParameterValue("rebajaDis", c791);

                }
                else
                {
                    rep.SetParameterValue("rebajaDis", "");
                }



                decimal valorTipoFac = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 1)).Sum(b => b.@base).ToString());
                decimal valorTIpoGas = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 1)).Sum(b => b.@base).ToString());
                decimal vatorTipo = valorTipoFac - valorTIpoGas;

                decimal valorTipoC = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 1)).Sum(b => b.@base).ToString());
                decimal valorTIpoGasC = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 1)).Sum(b => b.@base).ToString());
                decimal vatorTipoC = valorTipoC - valorTIpoGasC;

                decimal c642 = 0;
                decimal c643 = 0;
                try
                {
                    c642 = v.validaNum(db.GTGASTOSRENTAS.Single(a => a.idMovimiento == idMov).gastoRentaLocal.ToString());
                    c643 = v.validaNum(db.GTGASTOSRENTAS.Single(a => a.idMovimiento == idMov).gastoRentaExt.ToString());
                }
                catch
                {
                }


                decimal c832 = 0;
                decimal c797 = 0;
                decimal c672 = 0;
                decimal c767 = 0;
                decimal c768 = 0;
                decimal c771 = 0;
                decimal c798 = 0;
                decimal c773 = 0;
                decimal c774 = 0;
                decimal c775 = 0;
                decimal c776 = 0;
                decimal c777 = 0;
                decimal c796 = 0;
                c = act("672", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c672 = ingresos - egresos;

                try
                {
                    c767 = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).numCargas.ToString());
                    c768 = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).cargasFamPregunta.ToString());//siempre grabar estos 3 campos
                    c771 = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).aplicaTituloPregunta.ToString());
                    c798 = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).ejercicioFiscalPregunta.ToString());
                    c773 = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).educacion.ToString());
                    c774 = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).salud.ToString());
                    c775 = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).alimentacion.ToString());
                    c776 = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).vivienda.ToString());
                    c777 = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).vestimenta.ToString());
                    c796 = v.validaNum(db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).turismo.ToString());
                }
                catch
                {

                }
                c797 = c672 + c798 + c773 + c774
                    + c775 + c776 + c777 + c796;
                decimal c741 = sueldoSal + sobresueldo + participacion;

                decimal c751 = v.validaNum(db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.aporte).ToString());

                decimal c604 = v.validaNum(db.GTGASTOSBIENES.Where(a => a.idMovimiento == idMov).Sum(b => b.avaluo).ToString());
                decimal c605 = v.validaNum(db.GTGASTOSBIENES.Where(a => a.idMovimiento == idMov).Sum(b => b.avaluoOtrosActivos).ToString());
                decimal c606 = v.validaNum(db.GTGASTOSBIENES.Where(a => a.idMovimiento == idMov).Sum(b => b.avaluoRenta).ToString());

                c634 = c634 + c604 * 0.01m;

                decimal c759 = c741 - c751;
                decimal valorPara832 = vatorTipo - vatorTipoC + c612 + c613 + c614
                   + c615 + c616 + ingresosRegalias + ingresosRend + ingresosDiv + ingresosDivNo
                   + ingresosOtros + ingresosIngExt - c632 - c633 - c634 - c635
                   - c636 - c642 - c643 + c759 - c783 - v.validaNum(c791);
                if (v.validaNumInt(lblAnio.Text) < 2022)
                {
                    //decimal sumaBases759mas749menos797menos783menos791 = v.validaNum(c759.Text) + v.validaNum(c749.Text) - v.validaNum(c797.Text) - v.validaNum(c783.Text) - v.validaNum(c791.Text);
                    c832 = valorPara832 - c797;//((sumaBases759mas749menos797menos783menos791) ).ToString();//- v.validaNum(c653.Text)
                }
                else
                {
                    //decimal sumaBases759mas749menos791menos783 = v.validaNum(c759.Text) + v.validaNum(c749.Text) - v.validaNum(c791.Text) - v.validaNum(c783.Text);
                    c832 = valorPara832;//((sumaBases759mas749menos791menos783) ).ToString();//- v.validaNum(c653.Text)
                }
                if (c832 < 0)
                    c832 = 0;

                rep.SetParameterValue("baseImp", c832);
                decimal c839 = 0;
                if (lblRegimen.Text == "1")
                {
                    var tablaGeneral = db.GTRIMPEPARAM.Where(a => a.tipo == "general" && a.anio == anio).OrderBy(a => a.limInferior);
                    foreach (var a in tablaGeneral)
                    {
                        if (a.limInferior <= c832 && a.limSuperior >= c832)
                        {
                            c839 = v.validaNum(((c832 - a.limInferior) * a.tipoMarginal / 100 + a.impuesto).ToString());
                            break;
                        }
                    }
                }
                rep.SetParameterValue("totalImp", c839);

                decimal c827 = 0;
                if (lblRegimen.Text == "3")
                {
                    decimal c8271 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 2).Sum(b => b.@base).ToString());
                    decimal c8272 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 8).Sum(b => b.@base).ToString());


                    decimal nc8271 = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 2).Sum(b => b.@base).ToString());
                    decimal nc8272 = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 8).Sum(b => b.@base).ToString());
                    c827 = c8271 + c8272 - nc8271 - nc8272;
                    var tablaEmprendedores = db.GTRIMPEPARAM.Where(a => a.tipo == "emprendedores" && a.anio == anio).OrderBy(a => a.limInferior);
                    foreach (var a in tablaEmprendedores)
                    {
                        if (a.limInferior <= c827 && a.limSuperior >= c827)
                        {
                            c827 = v.validaNum(((v.validaNum(c827.ToString()) - a.limInferior) * a.tipoMarginal / 100 + a.impuesto).ToString());
                            break;
                        }
                    }
                }
                rep.SetParameterValue("impCausado", c827);
                decimal c828 = 0;
                try
                {
                    string numCargas = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).numCargas.ToString();
                    decimal valorCanasta = 0;
                    decimal sumaGastosPersonales = c797;
                    decimal gastosPCanastas = 0;
                    decimal porcentaje = 0;
                    int numCanastas = 0;
                    try
                    {
                        valorCanasta = v.validaNum(db.GTCANASTA.Single(a => a.anio == anio).valor.ToString());
                        porcentaje = v.validaNum(db.GTCANASTA.Single(a => a.anio == anio).porcentaje.ToString());
                        porcentaje = porcentaje / 100;
                    }
                    catch
                    {

                    }
                    try
                    {
                        numCanastas = v.validaNumInt(db.GTNUMEROCARGAS.Single(a => a.cargasFamiliares == numCargas).numeroCanastas.ToString());
                    }
                    catch
                    {

                    }
                    decimal cargasCanasta = numCanastas * valorCanasta;
                    if (cargasCanasta < sumaGastosPersonales)
                        gastosPCanastas = cargasCanasta * porcentaje;
                    else
                        gastosPCanastas = sumaGastosPersonales * porcentaje;

                    c828 = gastosPCanastas;
                }
                catch
                {

                }

                rep.SetParameterValue("rebajaImp", c828);

                decimal c842 = 0;
                if (c839 > c828)
                    c842 = c839 - c828 + c827;
                else
                    c842 = c827;
                rep.SetParameterValue("impRenta", c842);

                decimal c845 = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli &&
               (a.tipoIngresoAsociado == 1 || a.tipoIngresoAsociado == 2 || a.tipoIngresoAsociado == 3 || a.tipoIngresoAsociado == 4 || a.tipoIngresoAsociado == 5
                || a.tipoIngresoAsociado == 6 || a.tipoIngresoAsociado == 7 || a.tipoIngresoAsociado == 8 || a.tipoIngresoAsociado == 15 ||
                a.tipoIngresoAsociado == 20 || a.tipoIngresoAsociado == 21 || a.tipoIngresoAsociado == 22
                 || a.tipoIngresoAsociado == 26 || a.tipoIngresoAsociado == 27 || a.tipoIngresoAsociado == 28 || a.tipoIngresoAsociado == 29 ||
                 a.tipoIngresoAsociado == 30 || a.tipoIngresoAsociado == 31)).Sum(b => b.valorRetRenta).ToString());
                rep.SetParameterValue("retFuente", c845);

                decimal c846 = v.validaNum(db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.valorImpTra).ToString());
                rep.SetParameterValue("retFuenteDep", c846);

                decimal aniosAnteriores = v.validaNum(db.GTINICIALANIOSANTERIORES.Where(a => a.idMovimiento == idMov).Sum(b => b.valor).ToString());
                decimal c850 = aniosAnteriores;
                decimal c851 = v.validaNum(ini.isdAnterior.ToString());
                rep.SetParameterValue("credTrib", c850);
                rep.SetParameterValue("credTribISD", c851);

                decimal valorIngExp = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 14)).Sum(b => b.@base).ToString());
                decimal valorGasExp = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 14)).Sum(b => b.@base).ToString());

                decimal c188 = 0;
                decimal resExp = valorIngExp - valorGasExp;
                var tablaExp = db.GTRIMPEPARAM.Where(a => a.tipo == "agropecuarioExp" && a.anio == anio).OrderBy(a => a.limInferior);
                foreach (var a in tablaExp)
                {
                    if (a.limInferior <= resExp && a.limSuperior >= resExp)
                    {
                        c188 = v.validaNum((resExp - a.limInferior) * a.tipoMarginal / 100 + v.validaNum(a.impuesto.ToString()).ToString());
                        break;
                    }
                }
                rep.SetParameterValue("impuesto", c188);

                decimal c189 = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 14).Sum(b => b.valorRetRenta).ToString());
                rep.SetParameterValue("retFuenteUnico", c189);



                decimal cas192 = c188 - c191;
                decimal c192 = 0;
                decimal c190 = 0;
                decimal c193 = 0;
                if (cas192 < 0)
                    c192 = c189 + c190;
                else
                {
                    cas192 = cas192 - c189 - c190;
                    if (cas192 >= 0)
                        c193 = cas192;
                    if (cas192 < 0)
                        c192 = (cas192 * -1);
                }
                rep.SetParameterValue("credAgro", c192);
                rep.SetParameterValue("impAgro", c193);

                rep.SetParameterValue("baseRimpe", valorTipoRimpe2 - valorTipoRimpeNC2);

                decimal c864 = 0;
                decimal c197 = 0;
                c197 = valorTipoRimpe2 - valorTipoRimpeNC2;
                if (lblRegimen.Text == "2")
                {
                    var tablaPopulares = db.GTRIMPEPARAM.Where(a => a.tipo == "populares" && a.anio == anio).OrderBy(a => a.limInferior);
                    foreach (var a in tablaPopulares)
                    {
                        if (a.limInferior <= c197 && a.limSuperior >= c197)
                        {
                            c864 = c197 - Convert.ToDecimal(a.limInferior) * Convert.ToDecimal(a.tipoMarginal) / 100 + v.validaNum(a.impuesto.ToString());
                            break;
                        }
                    }
                }
                rep.SetParameterValue("impRimpe", c864);

                decimal valRetRimpeEmp = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && (a.tipoIngresoAsociado == 9)).Sum(b => b.valorRetRenta).ToString());
                decimal c865 = valRetRimpeEmp;
                decimal c866 = 0;
                decimal c867 = 0;
                rep.SetParameterValue("retRimpe", c865);
                if (c865 >= c864)
                {
                    c866 = c865 - c864;
                }
                else
                {
                    c867 = c864 - c865;
                }


                rep.SetParameterValue("credRimpe", c866);


                rep.SetParameterValue("impPagarRimpe", c867);



                decimal c843 = 0;
                decimal c847 = 0;
                decimal c849 = 0;
                decimal c1111 = 0;
                decimal c1112 = 0;
                decimal c1114 = 0;
                decimal c869 = 0;
                decimal c856 = 0;
                decimal exoneracion = v.validaNum(db.GTGASTOSREBAJAS.Where(a => a.idMovimiento == idMov).Sum(b => b.exoneracion).ToString());
                decimal c852 = v.validaNum(exoneracion.ToString());
                decimal c848 = 0;
                try
                {
                    c848 = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).valorRetenidoExt.ToString());
                }
                catch
                {

                }

                decimal c854 = v.validaNum(ini.creditoTributarioAporteP.ToString());
                decimal c855 = c842 - c843 - c845 - c846 - c847 - c848 - c849 - c1111 - c1112 - c1114 - c850 - c851 - c852 - c854;
                decimal v855 = c855;
                if (v855 >= 0)
                {
                    c856 = 0;
                }
                else
                {
                    c856 = c855 * -1;
                    c855 = 0;
                }
                decimal c868 = c855 + c867 - c866;
                if (c868 < 0)
                    c868 = 0;
                rep.SetParameterValue("impLiq", c868);
                if (lblRegimen.Text == "1")
                {
                    c869 = c856 + c866;
                }
                else
                {
                    c869 = c856;
                }
                rep.SetParameterValue("saldo", c869);
                decimal c897 = v.validaNum(ini.interes.ToString());
                decimal c898 = v.validaNum(ini.impuesto.ToString());
                decimal c899 = v.validaNum(ini.multa.ToString());

                //multa
                calculoPeriodos();
                if (c868 > 0)
                {
                    c899 = decimal.Round(c868 * 0.03m * v.validaNumInt(lblNumPeriodos.Text), 2);
                    if (c899 > c868)
                    {
                        c899 = c868;
                    }
                }
                decimal sumaMulta = 0;
                decimal c617 = 0;
                decimal c618 = 0;
                decimal c619 = 0;
                decimal c620 = 0;
                decimal c622 = 0;
                decimal c623 = 0;
                c = act("671", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal c671 = ingresos - egresos;

                c = act("673", 3);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal c673 = ingresos - egresos;

                c = act("676", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(15);
                decimal c676 = ingresos - egresos + sumaTipoFac;

                c = act("6731", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal c6731 = ingresos - egresos;

                c = act("675", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal c675 = ingresos - egresos;

                c = act("651", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal c651 = ingresos - egresos;

                if (c868 == 0)
                {

                    try
                    {
                        c617 = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).regalias.ToString());
                        c618 = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).rendFin.ToString());
                        c619 = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).divRes.ToString());
                        c620 = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).divNoRes.ToString());
                        c622 = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).otros.ToString());
                        c623 = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).ingExt.ToString());
                    }
                    catch
                    {

                    }
                    decimal c659 = c611 + c612 + c613 + c614 + c615
                    + c616 + c617 + c618 + c619
                    + c620 + c622 + c623;
                    sumaMulta = c659 + c765 + c671 + c673 + c676 + c6731 + c675 + c651;
                    c899 = decimal.Round((sumaMulta) * 0.001m * v.validaNumInt(lblNumPeriodos.Text), 2);
                    decimal valor5porc = c899 * 0.005m;
                    if (valor5porc > sumaMulta)
                    {
                        c899 = c868;
                    }

                }


                decimal c890 = c897 + c898 + c899;
                decimal c857 = 0;

                if (ini.numCajas != null)
                {
                    var tablaBananero = db.GTRIMPEPARAM.Where(a => a.tipo == "banano" && a.anio == anio).OrderBy(a => a.limInferior);
                    decimal porBan = 0;
                    foreach (var a in tablaBananero)
                    {
                        if (a.limInferior <= ini.numCajas && a.limSuperior >= ini.numCajas)
                        {
                            if (ini.CertificadoBMP == "NO")
                                porBan = v.validaNum(a.impuesto.ToString());
                            else
                                porBan = v.validaNum(a.tipoMarginal.ToString());
                            break;
                        }
                    }

                    c857 = (c671 * porBan / 100);
                }
                decimal valRetBan = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 13).Sum(b => b.valorRetRenta).ToString());
                decimal c858 = valRetBan;
                decimal c171 = 0;
                decimal c863 = 0;
                decimal c172 = 0;
                decimal c859 = 0;

                decimal cas171 = c857 - c170;
                if (cas171 < 0)
                    c171 = c858;
                else
                {
                    cas171 = cas171 - c858;
                    if (cas171 >= 0)
                        c172 = cas171;
                    if (cas171 < 0)
                        c171 = cas171 * -1;
                }
                var tablaAgopecuario = db.GTRIMPEPARAM.Where(a => a.tipo == "agropecuario" && a.anio == anio).OrderBy(a => a.limInferior);
                foreach (var a in tablaAgopecuario)
                {
                    if (a.limInferior <= c673 && a.limSuperior >= c673)
                    {
                        c859 = v.validaNum(((c673 - a.limInferior) * a.tipoMarginal / 100 + v.validaNum(a.impuesto.ToString())).ToString());
                        break;
                    }
                }
                decimal valRetAgr = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 12).Sum(b => b.valorRetRenta).ToString());
                decimal c860 = valRetAgr;

                decimal cas176 = c859 - c175;
                decimal c176 = 0;
                decimal c174 = 0;
                decimal c177 = 0;
                if (cas176 < 0)
                    c176 = c860 + c174;
                else
                {
                    cas176 = cas176 - c860 - c174;
                    if (cas176 >= 0)
                        c177 = cas176;
                    if (cas176 < 0)
                        c176 = cas176 * -1;
                }

                decimal c861 = c675 - c176 * 0.1m;
                decimal c862 = v.validaNum(ini.enagenación.ToString());
                decimal valRetPro = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 24).Sum(b => b.valorRetRenta).ToString());
                decimal c203 = valRetPro;
                c = act("688", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal c688 = ingresos - egresos;
                decimal c200 = c688;
                decimal c180 = c200 * 0.15m;
                decimal c204 = c180 - c203;
                decimal c206 = 0;
                c863 = c172 + c177 + c193 + c861 - c862 + c204 + c206;
                decimal c902 = 0;

                c902 = c863 + c868 - c890;
                if (c902 < 0)
                {
                    c902 = 0;
                }
                rep.SetParameterValue("totalImpPagar", c902);

                //c903
                rep.SetParameterValue("intMora", "");

                //c904
                rep.SetParameterValue("multa", c899);


                decimal c999 = (c902); //c903 + c904;
                rep.SetParameterValue("total", "");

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
        }
        public List<int?> act(string casilla, int tipo)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                List<int?> c = new List<int?>();
                if (tipo == 1)
                {
                    var tf = db.GTACTIVIDADESPARAM.Where(a => a.casillaRentaVentas == casilla);
                    foreach (var a in tf)
                    {
                        c.Add(a.idActividad);
                    }
                }
                if (tipo == 2)
                {
                    var tf = db.GTACTIVIDADESPARAM.Where(a => a.casillaRentaCompras == casilla);
                    foreach (var a in tf)
                    {
                        c.Add(a.idActividad);
                    }
                }
                if (tipo == 3)
                {
                    var tf = db.GTACTIVIDADESPARAM.Where(a => a.casillaRentaVentas1 == casilla);
                    foreach (var a in tf)
                    {
                        c.Add(a.idActividad);
                    }
                }
                if (tipo == 4)
                {
                    var tf = db.GTACTIVIDADESPARAM.Where(a => a.casillaRentaCompras1 == casilla);
                    foreach (var a in tf)
                    {
                        c.Add(a.idActividad);
                    }
                }
                return c;
            }
        }

        protected void btnReporte_Click(object sender, EventArgs e)
        {

        }

        protected void ImageButton1_Click(object sender, ImageClickEventArgs e)
        {

        }

        protected void brnEmail_Click(object sender, EventArgs e)
        {
            try
            {
                string mensaje;
                mensaje = "Estimado(a) cliente,</br>";
                mensaje += lblNombre.Text + "</br>";
                mensaje += "Gracias por preferirnos, adjunto encontrará su reporte de renta correspondiente al año " + lblAnio.Text + " en formato PDF</br>";
                mensaje += "Saludos Cordiales.</br></br>";
                mensaje += "Números Asesores ";
                Clases.EnvioEmail email = new Clases.EnvioEmail();
                email.EnviarMailReportes(txtEmail.Text, "", "Reporte Renta Números Asesores", mensaje, Server.MapPath(lblUrl.Text));

            }
            catch (Exception ex)
            {

            }
        }
        decimal sumaEmpDep(int tipoFac)
        {
            DataTable dt;

            int idCli = v.validaNumInt(lblIdCli.Text);
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string consulta = "SELECT SUM(ISNULL(sueldo, 0)) + SUM(ISNULL(aporteP, 0)) + SUM(ISNULL(decimos, 0)) + SUM(ISNULL(fondosReseva, 0)) AS suma ";
            consulta += " FROM GTGASTOSEMP where tipoFacturacion = " + tipoFac + " and idMovimiento = " + v.validaNumInt(lblIdMovimiento.Text) + " and ";
            consulta += " idCliente = " + idCli;
            try
            {
                dt = sql.EjecutarConsulta(consulta, null).Tables[0];
                suma = v.validaNum(dt.Rows[0][0].ToString());
            }
            catch
            {

            }
            consulta = "SELECT SUM(ISNULL(depPeriodoAna, 0)) AS suma ";
            consulta += " FROM GTGASTOSDEPRECIACION where tipoFacturacion = " + tipoFac + " and idMovimiento = " + v.validaNumInt(lblIdMovimiento.Text) + " and ";
            consulta += " idCliente = " + idCli;
            try
            {
                dt = sql.EjecutarConsulta(consulta, null).Tables[0];
                suma += v.validaNum(dt.Rows[0][0].ToString());
            }
            catch
            {

            }
            return suma;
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
                    int diaMaximo = v.validaNumInt(gt.resultado);
                    int diaActual = DateTime.Today.Day;
                    int mesActual = DateTime.Today.Month;
                    int anioActual = DateTime.Today.Year;
                    int anioInicial = v.validaNumInt(lblAnio.Text);
                    //LOCAL
                    //DateTime fechaInicial = Convert.ToDateTime(diaMaximo + "/" + "03" + "/" + anioInicial);
                    //PUBLICADO
                    DateTime fechaInicial = new DateTime(anioInicial, 3, diaMaximo);

                    int NumMeses = ((3 - DateTime.Today.Month) + 12 * (fechaInicial.Year - DateTime.Today.Year)) * -1;

                    if (NumMeses >= 12)
                    {
                        int numMesExtra = NumMeses - 12;
                        if (DateTime.Today.Day > diaMaximo && NumMeses == 12)
                        {
                            lblNumPeriodos.Text = "1";
                        }
                        else
                        {
                            if (DateTime.Today.Day > diaMaximo && NumMeses == 12)
                            {
                                lblNumPeriodos.Text = (numMesExtra + 1).ToString();
                            }
                            else
                            {
                                lblNumPeriodos.Text = numMesExtra.ToString();
                            }
                        }
                    }
                    else
                        lblNumPeriodos.Text = "0";

                }
            }
            catch
            {

            }

        }
    }
}