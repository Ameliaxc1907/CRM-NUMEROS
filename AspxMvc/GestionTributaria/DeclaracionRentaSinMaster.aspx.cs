using System;
using System.Globalization;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class DeclaracionRentaSinMaster : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {

            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            lblIdMovimiento.Text = Session["idMovimiento"].ToString();
            int idMov = v.validaNumInt(lblIdMovimiento.Text);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                lblAnio.Text = ini.anio.ToString();
                lblNombre.Text = db.CLIENTES.Single(a => a.codCliente == ini.idCli).nombreRazonSocial;
                lblIdCli.Text = ini.idCli.ToString();
                lblRegimen.Text = ini.regimen.ToString();
                
            }
            calculoInformacion();
            if (v.validaNumInt(lblRegimen.Text) != 1)
            {
                if (v.validaNum(c611.Text) >= 300000)
                {
                    lblMensajeRegimen.Text = "Valor supera el r間imen registrado, c醡bielo a R蒅IMEN GENERAL";
                }
                else
                {
                    lblMensajeRegimen.Text = "";
                }
            if (!IsPostBack)
            {
                VerificarAvisoSaldoFavor();
            }
            }
            else
            {
                lblMensajeRegimen.Text = "";
            }
        }
        decimal suma = 0;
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
        void calculoInformacion()
        {
            decimal sumaTipoFac = 0;
            int idMov = v.validaNumInt(lblIdMovimiento.Text);
            //ingresos
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                DateTime fecInicial = Convert.ToDateTime(lblAnio.Text + "/01" + "/01 00:00:00");
                DateTime fecFinal = Convert.ToDateTime(lblAnio.Text + "/12" + "/31 23:59:59");
                int idCli = v.validaNumInt(lblIdCli.Text);
                List<int?> c = new List<int?>();
                c = act("611", 1);
                decimal ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c611.Text = (ingresos - egresos).ToString();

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
                c631.Text = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("612", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c612.Text = (ingresos - egresos).ToString();

                c = act("613", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c613.Text = (ingresos - egresos).ToString();

                c = act("614", 3);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c614.Text = (ingresos - egresos).ToString();

                c = act("615", 3);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c615.Text = (ingresos - egresos).ToString();

                c = act("616", 3);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c616.Text = (ingresos - egresos).ToString();

                c = act("632", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.casilla != "535" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(3);
                c632.Text = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("633", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(4);
                c633.Text = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("634", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(5);
                c634.Text = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("635", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(6);
                c635.Text = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("636", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(7);
                c636.Text = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("651", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c651.Text = (ingresos - egresos).ToString();

                c = act("652", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c652.Text = (ingresos - egresos).ToString();

                c = act("653", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c653.Text = (ingresos - egresos).ToString();

                c = act("688", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c688.Text = (ingresos - egresos).ToString();

                c = act("673", 3);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c673.Text = (ingresos - egresos).ToString();

                c = act("765", 3);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c765.Text = (ingresos - egresos).ToString();

                c = act("766", 4);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(2);
                sumaTipoFac += sumaEmpDep(10);
                sumaTipoFac += sumaEmpDep(8);
                sumaTipoFac += sumaEmpDep(9);
                c766.Text = (ingresos - egresos + sumaTipoFac).ToString();
                sumaTipoFac = 0;
                suma = 0;

                c604.Text = v.validaNum(db.GTGASTOSBIENES.Where(a => a.idMovimiento == idMov).Sum(b => b.avaluo).ToString()).ToString();
                c605.Text = v.validaNum(db.GTGASTOSBIENES.Where(a => a.idMovimiento == idMov).Sum(b => b.avaluoOtrosActivos).ToString()).ToString();
                c606.Text = v.validaNum(db.GTGASTOSBIENES.Where(a => a.idMovimiento == idMov).Sum(b => b.avaluoRenta).ToString()).ToString();

                c634.Text = (v.validaNum(c634.Text) + v.validaNum(c604.Text) * 0.01m).ToString();


                //c635.Text = (v.validaNum(c605.Text) * 0.01m).ToString();
                //c636.Text = (v.validaNum(c606.Text) * 0.01m).ToString();
                try
                {
                    c617.Text = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).regalias.ToString()).ToString();
                    c618.Text = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).rendFin.ToString()).ToString();
                    c619.Text = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).divRes.ToString()).ToString();
                    c620.Text = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).divNoRes.ToString()).ToString();
                    c622.Text = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).otros.ToString()).ToString();
                    c623.Text = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).ingExt.ToString()).ToString();
                    c755.Text = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).ingresoCFC.ToString()).ToString();
                    c848.Text = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).valorRetenidoExt.ToString()).ToString();
                }

                catch
                {
                }


                try
                {
                    sumaTipoFac = sumaEmpDep(32);
                    c642.Text = (sumaTipoFac + v.validaNum(db.GTGASTOSRENTAS.Single(a => a.idMovimiento == idMov).gastoRentaLocal.ToString())).ToString();
                    suma = 0;
                    sumaTipoFac = 0;

                    sumaTipoFac = sumaEmpDep(33);
                    c643.Text = (sumaTipoFac + v.validaNum(db.GTGASTOSRENTAS.Single(a => a.idMovimiento == idMov).gastoRentaExt.ToString())).ToString();
                    suma = 0;
                    sumaTipoFac = 0;
                }
                catch
                {
                }



                c659.Text = (v.validaNum(c611.Text) + v.validaNum(c612.Text) + v.validaNum(c613.Text) + v.validaNum(c614.Text) + v.validaNum(c615.Text)
                    + v.validaNum(c616.Text) + v.validaNum(c617.Text) + v.validaNum(c618.Text) + v.validaNum(c619.Text)
                    + v.validaNum(c620.Text) + v.validaNum(c622.Text) + v.validaNum(c623.Text)).ToString();
                c669.Text = (v.validaNum(c631.Text) + v.validaNum(c632.Text) + v.validaNum(c633.Text) + v.validaNum(c634.Text) + v.validaNum(c635.Text)
                    + v.validaNum(c636.Text) + v.validaNum(c642.Text) + v.validaNum(c643.Text)).ToString();

                c = act("671", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c671.Text = (ingresos - egresos).ToString();

                c = act("672", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(13);
                c672.Text = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("6731", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c6731.Text = (ingresos - egresos).ToString();

                c = act("675", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                c675.Text = (ingresos - egresos).ToString();

                c = act("674", 4);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(12);
                c674.Text = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("676", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(15);
                c676.Text = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("6741", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(14);
                c6741.Text = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla == "434").Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla == "434").Sum(b => b.@base).ToString());
                c677.Text = (ingresos - egresos).ToString();


                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla == "535").Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla == "535").Sum(b => b.@base).ToString());

                c679.Text = (ingresos - egresos).ToString();

                decimal suma659menos669;
                suma659menos669 = (v.validaNum(c659.Text) - v.validaNum(c669.Text));

                decimal suma765menos766 = 0;
                suma765menos766 = (v.validaNum(c765.Text) - v.validaNum(c766.Text));

                decimal resultado659669765766;
                resultado659669765766 = suma659menos669 - suma765menos766; //resultado
                decimal resultado1 = 0;
                if (resultado659669765766 > 0)
                {
                    decimal resta671c673c675c651 = resultado659669765766 - (v.validaNum(c671.Text) + v.validaNum(c673.Text) + v.validaNum(c675.Text) + v.validaNum(c651.Text));
                    decimal suma672c674c676c652c653 = v.validaNum(c672.Text) + v.validaNum(c674.Text) + v.validaNum(c676.Text) + v.validaNum(c652.Text) + v.validaNum(c653.Text);
                    resultado1 = suma672c674c676c652c653 + resta671c673c675c651;

                }



                c749.Text = resultado1.ToString();

                decimal sueldoSal = v.validaNum(db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.suedos).ToString());
                decimal sobresueldo = v.validaNum(db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.sobresueldos).ToString());
                decimal participacion = v.validaNum(db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.participacion).ToString());

                c741.Text = (sueldoSal + sobresueldo + participacion).ToString();

                c751.Text = db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.aporte).ToString();

                c759.Text = (v.validaNum(c741.Text) - v.validaNum(c751.Text)).ToString();
                c769.Text = (v.validaNum(c749.Text) + v.validaNum(c759.Text)).ToString();
                try
                {
                    c767.Text = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).numCargas.ToString();
                    c768.Text = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).cargasFamPregunta.ToString();//siempre grabar estos 3 campos
                    c771.Text = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).aplicaTituloPregunta.ToString();
                    c798.Text = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).ejercicioFiscalPregunta.ToString();
                    c773.Text = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).educacion.ToString();
                    c774.Text = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).salud.ToString();
                    c775.Text = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).alimentacion.ToString();
                    c776.Text = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).vivienda.ToString();
                    c777.Text = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).vestimenta.ToString();
                    c796.Text = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).turismo.ToString();
                }
                catch
                {

                }

                c797.Text = (v.validaNum(c672.Text) + v.validaNum(c798.Text) + v.validaNum(c773.Text) + v.validaNum(c774.Text)
                    + v.validaNum(c775.Text) + v.validaNum(c776.Text) + v.validaNum(c777.Text) + v.validaNum(c796.Text)).ToString();


                Datos.GTINICIAL ini = db.GTINICIAL.Single(a => a.sec == idMov);
                int idCliente = v.validaNumInt(ini.idCli.ToString());
                int mes = v.validaNumInt(ini.desdeMesNum.ToString());
                int anio = v.validaNumInt(ini.anio.ToString());
                string terceraEdad = ini.aplicaTerceraEdad;
                string discapacidad = ini.aplicaDiscapacidad;
                int casillaDisc = v.validaNumInt(ini.actividadRebaja.ToString());
                int casillaDiscDis = v.validaNumInt(ini.actividadRebajaDis.ToString());
                c751.Text = db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.aporte).ToString();
                if (terceraEdad == "SI")
                {
                    c783.Text = db.GTBASEIMPONIBLEANUAL.Where(a => a.anio == anio).Sum(b => b.baseImp).ToString();
                    if (casillaDisc == 7831)
                        c7831.Text = c783.Text;
                    if (casillaDisc == 7832)
                        c7832.Text = c783.Text;
                    if (casillaDisc == 7833)
                        c7833.Text = c783.Text;
                    if (casillaDisc == 7834)
                        c7834.Text = c783.Text;
                }
                if (discapacidad == "SI")
                {
                    c791.Text = db.GTBASEIMPONIBLEANUAL.Where(a => a.anio == anio).Sum(b => b.baseImp).ToString();
                    c791.Text = (decimal.Round(v.validaNum(c791.Text) * 2, 2)).ToString();
                    int? por = ini.c790;
                    try
                    {
                        int? beneficio = db.GTDISCAPACIDADBENEFICIOPARAM.Single(a => a.gradoDiscapcidad == por).porcentajeBeneficio;
                        c791.Text = (decimal.Round(v.validaNum(c791.Text) * Convert.ToDecimal(beneficio) / 100, 2)).ToString();
                    }
                    catch
                    {

                    }

                    if (casillaDiscDis == 7911)
                        c7911.Text = c791.Text;
                    if (casillaDiscDis == 7912)
                        c7912.Text = c791.Text;
                    if (casillaDiscDis == 7913)
                        c7913.Text = c791.Text;
                    if (casillaDiscDis == 7914)
                        c7914.Text = c791.Text;

                    c784.Text = ini.c784;
                    c785.Text = ini.c785;
                    c786.Text = ini.c786;
                    try
                    {
                        c787.Text = Convert.ToDateTime(ini.c787).ToString("dd/MM/yyyy");
                    }
                    catch
                    {

                    }

                    c788.Text = ini.c788;
                    try
                    {
                        c789.Text = Convert.ToDateTime(ini.c789).ToString("dd/MM/yyyy");
                    }
                    catch
                    {

                    }
                    c790.Text = ini.c790.ToString();

                }
                c792.Text = ini.idenConyuge;
                c793.Text = ini.nombreConyuge;
                List<int?> miLista = new List<int?> { 1, 3, 4, 5, 6, 7 };

                decimal suma1 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 1).Sum(b => b.@base).ToString());
                decimal suma1NC = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 1).Sum(b => b.@base).ToString());
                //decimal suma3 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 3).Sum(b => b.@base).ToString());
                //decimal suma4 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 4).Sum(b => b.@base).ToString());
                //decimal suma5 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 5).Sum(b => b.@base).ToString());
                //decimal suma6 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 6).Sum(b => b.@base).ToString());
                //decimal suma7 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 7).Sum(b => b.@base).ToString());
                //decimal otrosGastos = v.validaNum(c617.Text) + v.validaNum(c618.Text) + v.validaNum(c619.Text) + v.validaNum(c620.Text)
                //    + v.validaNum(c622.Text) + v.validaNum(c623.Text);
                decimal otrosGastos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 1).Sum(b => b.@base).ToString());
                if (ini.idenConyuge != "")
                    c794.Text = (decimal.Round(suma1 - suma1NC - otrosGastos) / 2, 2).ToString();
                else
                    c794.Text = "0";
                c795.Text = (v.validaNum(c783.Text) + v.validaNum(c791.Text) + v.validaNum(c794.Text)).ToString();
                try
                {
                    var exc = db.GTRENTASEXENTAS.Single(a => a.idMovimiento == idMov);
                    c607.Text = exc.impLoteria.ToString();
                    c681.Text = exc.loteria.ToString();
                    c608.Text = exc.impHerencia.ToString();
                    c682.Text = exc.herencia.ToString();
                    c683.Text = exc.pensiones.ToString();
                    c684.Text = exc.rendimientos.ToString();
                    c170.Text = exc.ExoBananera.ToString();
                    c686.Text = exc.bonificacion.ToString();
                    c687.Text = exc.otros.ToString();
                    c175.Text = exc.exoneracion1.ToString();
                    c191.Text = exc.ExoAgroExp.ToString();
                    decimal val1 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 23).Sum(b => b.@base).ToString());
                    decimal val2 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 24).Sum(b => b.@base).ToString());

                    //c688.Text = (val1+val2).ToString();

                }
                catch
                {

                }
                try
                {
                    var exc = db.GTINGRESOSRELDEP.Single(a => a.idMovimiento == idMov);
                    c685.Text = (exc.decimoCuarto + exc.decimoTercer + exc.Fondo).ToString();
                }
                catch
                {


                }
                c689.Text = (v.validaNum(c681.Text) + v.validaNum(c682.Text) + v.validaNum(c683.Text) + v.validaNum(c684.Text)
                   + v.validaNum(c685.Text) + v.validaNum(c686.Text) + v.validaNum(c687.Text) + v.validaNum(c688.Text)).ToString();
                try
                {
                    c690.Text = db.GTINGRESOINFORMATIVO.Single(a => a.idMovimiento == idMov).informativo.ToString();
                }
                catch
                {

                }
                decimal valorTipoFac = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 1)).Sum(b => b.@base).ToString());
                decimal valorTIpoGas = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 1)).Sum(b => b.@base).ToString());
                decimal vatorTipo = valorTipoFac - valorTIpoGas;

                decimal valorTipoC = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 1)).Sum(b => b.@base).ToString());
                decimal valorTIpoGasC = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 1)).Sum(b => b.@base).ToString());
                decimal vatorTipoC = valorTipoC - valorTIpoGasC;

                //decimal valorPara832 = vatorTipo - vatorTipoC + v.validaNum(c612.Text) + v.validaNum(c613.Text) + v.validaNum(c614.Text)
                //    + v.validaNum(c615.Text) + v.validaNum(c616.Text) + v.validaNum(c617.Text) + v.validaNum(c618.Text) + v.validaNum(c619.Text) + v.validaNum(c620.Text)
                //    + v.validaNum(c622.Text) + v.validaNum(c623.Text) - v.validaNum(c632.Text) - v.validaNum(c633.Text) - v.validaNum(c634.Text) - v.validaNum(c635.Text)
                //    - v.validaNum(c636.Text) - v.validaNum(c642.Text) - v.validaNum(c643.Text) + v.validaNum(c759.Text) - v.validaNum(c783.Text) - v.validaNum(c791.Text);
                decimal valorPara832 = v.validaNum(c749.Text) + v.validaNum(c759.Text) - v.validaNum(c795.Text);
                if (v.validaNumInt(lblAnio.Text) < 2022)
                {
                    //decimal sumaBases759mas749menos797menos783menos791 = v.validaNum(c759.Text) + v.validaNum(c749.Text) - v.validaNum(c797.Text) - v.validaNum(c783.Text) - v.validaNum(c791.Text);
                    c832.Text = (valorPara832 - v.validaNum(c797.Text)).ToString();//((sumaBases759mas749menos797menos783menos791) ).ToString();//- v.validaNum(c653.Text)
                }
                else
                {
                    //decimal sumaBases759mas749menos791menos783 = v.validaNum(c759.Text) + v.validaNum(c749.Text) - v.validaNum(c791.Text) - v.validaNum(c783.Text);
                    c832.Text = valorPara832.ToString();//((sumaBases759mas749menos791menos783) ).ToString();//- v.validaNum(c653.Text)
                }
                if (v.validaNum(c832.Text) < 0)
                    c832.Text = "0";

                //Regimen popular
                if (lblRegimen.Text == "1")
                {
                    var tablaGeneral = db.GTRIMPEPARAM.Where(a => a.tipo == "general" && a.anio == anio).OrderBy(a => a.limInferior);
                    foreach (var a in tablaGeneral)
                    {
                        if (a.limInferior <= v.validaNum(c832.Text) && a.limSuperior >= v.validaNum(c832.Text))
                        {
                            c839.Text = (decimal.Round((v.validaNum(c832.Text) - Convert.ToDecimal(a.limInferior)) * Convert.ToDecimal(a.tipoMarginal) / 100 + Convert.ToDecimal(a.impuesto), 2)).ToString();
                            break;
                        }
                    }
                }
                //RIMPE EMPRENDEDORES
                if (lblRegimen.Text == "3")
                {
                    decimal c8271 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 2).Sum(b => b.@base).ToString());
                    decimal c8272 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 8).Sum(b => b.@base).ToString());


                    decimal nc8271 = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 2).Sum(b => b.@base).ToString());
                    decimal nc8272 = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 8).Sum(b => b.@base).ToString());
                    c827.Text = (c8271 + c8272 - nc8271 - nc8272).ToString();
                    var tablaEmprendedores = db.GTRIMPEPARAM.Where(a => a.tipo == "emprendedores" && a.anio == anio).OrderBy(a => a.limInferior);
                    foreach (var a in tablaEmprendedores)
                    {
                        if (a.limInferior <= v.validaNum(c827.Text) && a.limSuperior >= v.validaNum(c827.Text))
                        {
                            c827.Text = (decimal.Round((v.validaNum(c827.Text) - Convert.ToDecimal(a.limInferior)) * Convert.ToDecimal(a.tipoMarginal) / 100 + Convert.ToDecimal(a.impuesto), 2)).ToString();
                            break;
                        }
                    }
                }


                string numCargas = c767.Text;
                decimal valorCanasta = 0;
                decimal sumaGastosPersonales = v.validaNum(c797.Text);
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

                c828.Text = decimal.Round(gastosPCanastas, 2).ToString();
                if (v.validaNum(c839.Text) > v.validaNum(c828.Text))
                    c842.Text = (v.validaNum(c839.Text) - v.validaNum(c828.Text) + v.validaNum(c827.Text)).ToString();
                else
                    c842.Text = c827.Text;
                ///////////////////////////////////////////////////////////////////////////////
                //retencion GRABAR TIPO DE FACTURACION AL MOMENTO DE INGRESAR LA RETENCION GUIANDONOS CON LA FACTURA, ESTO EN INGRESOS DECLARACI覰 DE IVA, EN RENTA YA GRABA EL TIPO DE FACTURACION
                decimal valRet = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli &&
                (a.tipoIngresoAsociado == 1 || a.tipoIngresoAsociado == 2 || a.tipoIngresoAsociado == 3 || a.tipoIngresoAsociado == 4 || a.tipoIngresoAsociado == 5
                 || a.tipoIngresoAsociado == 6 || a.tipoIngresoAsociado == 7 || a.tipoIngresoAsociado == 8 || a.tipoIngresoAsociado == 15 ||
                 a.tipoIngresoAsociado == 20 || a.tipoIngresoAsociado == 21 || a.tipoIngresoAsociado == 22
                  || a.tipoIngresoAsociado == 26 || a.tipoIngresoAsociado == 27 || a.tipoIngresoAsociado == 28 || a.tipoIngresoAsociado == 29 ||
                  a.tipoIngresoAsociado == 30 || a.tipoIngresoAsociado == 31)).Sum(b => b.valorRetRenta).ToString());
                c845.Text = valRet.ToString();
                ///////////////////////////////////////////////////////////////////////////////
                ///
                decimal valRetRimpe = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && (a.tipoIngresoAsociado == 2 || a.tipoIngresoAsociado == 8)).Sum(b => b.valorRetRenta).ToString());
                c1115.Text = valRetRimpe.ToString();
                //////////////////////////////////////////////////////////
                ///

                decimal valRelInd = v.validaNum(db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.valorImpTra).ToString());
                c846.Text = valRelInd.ToString();
                decimal aniosAnteriores = v.validaNum(db.GTINICIALANIOSANTERIORES.Where(a => a.idMovimiento == idMov).Sum(b => b.valor).ToString());
                c850.Text = aniosAnteriores.ToString();
                c851.Text = ini.isdAnterior.ToString();
                decimal exoneracion = v.validaNum(db.GTGASTOSREBAJAS.Where(a => a.idMovimiento == idMov).Sum(b => b.exoneracion).ToString());
                c852.Text = exoneracion.ToString();
                c854.Text = ini.creditoTributarioAporteP.ToString();
                c855.Text = (v.validaNum(c842.Text) - v.validaNum(c843.Text) - v.validaNum(c845.Text) - v.validaNum(c846.Text) - v.validaNum(c847.Text) - v.validaNum(c848.Text) - v.validaNum(c849.Text) - v.validaNum(c1111.Text) - v.validaNum(c1112.Text) - v.validaNum(c1114.Text) - v.validaNum(c850.Text) - v.validaNum(c851.Text) - v.validaNum(c852.Text) - v.validaNum(c854.Text)).ToString();
                decimal v855 = v.validaNum(c855.Text);
                if (v855 >= 0)
                {
                    c856.Text = "0";
                }
                else
                {
                    c856.Text = (v.validaNum(c855.Text) * -1).ToString();
                    c855.Text = "0";
                }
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
                    c857.Text = (decimal.Round(v.validaNum(c671.Text) * porBan / 100, 2)).ToString();
                }
                decimal valRetBan = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 13).Sum(b => b.valorRetRenta).ToString());
                c858.Text = valRetBan.ToString();
                decimal cas171 = v.validaNum(c857.Text) - v.validaNum(c170.Text);
                if (cas171 < 0)
                    c171.Text = c858.Text;
                else
                {
                    cas171 = cas171 - v.validaNum(c858.Text);
                    if (cas171 >= 0)
                        c172.Text = (cas171).ToString();
                    if (cas171 < 0)
                        c171.Text = (cas171 * -1).ToString();
                }


                var tablaAgopecuario = db.GTRIMPEPARAM.Where(a => a.tipo == "agropecuario" && a.anio == anio).OrderBy(a => a.limInferior);
                foreach (var a in tablaAgopecuario)
                {
                    if (a.limInferior <= v.validaNum(c673.Text) && a.limSuperior >= v.validaNum(c673.Text))
                    {
                        c859.Text = (decimal.Round((v.validaNum(c673.Text) - Convert.ToDecimal(a.limInferior)) * Convert.ToDecimal(a.tipoMarginal) / 100 + v.validaNum(a.impuesto.ToString()), 2)).ToString();
                        break;
                    }
                }
                decimal valRetAgr = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 12).Sum(b => b.valorRetRenta).ToString());
                c860.Text = valRetAgr.ToString();
                decimal cas176 = v.validaNum(c859.Text) - v.validaNum(c175.Text);
                if (cas176 < 0)
                    c176.Text = (v.validaNum(c860.Text) + v.validaNum(c174.Text)).ToString();
                else
                {
                    cas176 = cas176 - v.validaNum(c860.Text) - v.validaNum(c174.Text);
                    if (cas176 >= 0)
                        c177.Text = (cas176).ToString();
                    if (cas176 < 0)
                        c176.Text = (cas176 * -1).ToString();
                }
                decimal valorIngExp = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 14)).Sum(b => b.@base).ToString());
                decimal valorGasExp = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 14)).Sum(b => b.@base).ToString());

                decimal resExp = valorIngExp - valorGasExp;
                var tablaExp = db.GTRIMPEPARAM.Where(a => a.tipo == "agropecuarioExp" && a.anio == anio).OrderBy(a => a.limInferior);
                foreach (var a in tablaExp)
                {
                    if (a.limInferior <= resExp && a.limSuperior >= resExp)
                    {
                        c188.Text = (decimal.Round((resExp - Convert.ToDecimal(a.limInferior)) * Convert.ToDecimal(a.tipoMarginal) / 100 + v.validaNum(a.impuesto.ToString()), 2)).ToString();
                        break;
                    }
                }

                decimal valRetAgroExt = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 14).Sum(b => b.valorRetRenta).ToString());
                c189.Text = valRetAgroExt.ToString();

                decimal valRetAgrExt = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 12).Sum(b => b.valorRetRenta).ToString());
                c860.Text = valRetAgr.ToString();
                decimal cas192 = v.validaNum(c188.Text) - v.validaNum(c191.Text);
                if (cas192 < 0)
                    c192.Text = (v.validaNum(c189.Text) + v.validaNum(c190.Text)).ToString();
                else
                {
                    cas192 = cas192 - v.validaNum(c189.Text) - v.validaNum(c190.Text);
                    if (cas192 >= 0)
                        c193.Text = (cas192).ToString();
                    if (cas192 < 0)
                        c192.Text = (cas192 * -1).ToString();
                }
                c861.Text = decimal.Round((v.validaNum(c675.Text) - v.validaNum(c176.Text) * 0.1m), 2).ToString();
                c862.Text = ini.enagenaci髇.ToString();
                c200.Text = c688.Text;
                c180.Text = (decimal.Round(v.validaNum(c200.Text) * 0.15m, 2)).ToString();

                decimal valRetPro = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 24).Sum(b => b.valorRetRenta).ToString());
                c203.Text = valRetPro.ToString();
                c204.Text = (v.validaNum(c180.Text) - v.validaNum(c203.Text)).ToString();
                if (ini.regimen == 2 || ini.regimen == 3)
                {
                    c127.Text = "SI";
                    c128.Text = db.GTREGIMENPARAM.Single(a => a.sec == ini.regimen).descripcion;
                }
                decimal valorTipoRimpe = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 9)).Sum(b => b.@base).ToString());
                decimal valorTipoRimpeNC = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 9)).Sum(b => b.@base).ToString());
                if ((valorTipoRimpe - valorTipoRimpeNC) > 20000)
                    c129.Text = "NO";
                else
                    c129.Text = "SI";


                decimal valorTipoRimpe2 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 9 || a.tipoFacturacion == 8 || a.tipoFacturacion == 2)).Sum(b => b.@base).ToString());
                decimal valorTipoRimpeNC2 = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 9 || a.tipoFacturacion == 8 || a.tipoFacturacion == 2)).Sum(b => b.@base).ToString());
                c197.Text = (valorTipoRimpe2 - valorTipoRimpeNC2).ToString();


                c863.Text = (v.validaNum(c172.Text) + v.validaNum(c177.Text) + v.validaNum(c193.Text) + v.validaNum(c861.Text) - v.validaNum(c862.Text) + v.validaNum(c204.Text) + v.validaNum(c206.Text)).ToString();

                if (lblRegimen.Text == "2")
                {
                    var tablaPopulares = db.GTRIMPEPARAM.Where(a => a.tipo == "populares" && a.anio == anio).OrderBy(a => a.limInferior);
                    foreach (var a in tablaPopulares)
                    {
                        if (a.limInferior <= v.validaNum(c197.Text) && a.limSuperior >= v.validaNum(c197.Text))
                        {
                            c864.Text = decimal.Round(((v.validaNum(c197.Text) - Convert.ToDecimal(a.limInferior)) * Convert.ToDecimal(a.tipoMarginal) / 100 + v.validaNum(a.impuesto.ToString())), 2).ToString();
                            break;
                        }
                    }
                }
                decimal valRetRimpeEmp = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && (a.tipoIngresoAsociado == 9)).Sum(b => b.valorRetRenta).ToString());
                c865.Text = valRetRimpeEmp.ToString();
                if (v.validaNum(c865.Text) >= v.validaNum(c864.Text))
                {
                    c866.Text = (v.validaNum(c865.Text) - v.validaNum(c864.Text)).ToString();
                }
                else
                {
                    c867.Text = (v.validaNum(c864.Text) - v.validaNum(c865.Text)).ToString();
                }
                c868.Text = (v.validaNum(c855.Text) + v.validaNum(c867.Text) - v.validaNum(c866.Text)).ToString();
                if (v.validaNum(c868.Text) < 0)
                    c868.Text = "0";
                //if (v.validaNum(c867.Text) == 0) { 
                //    if (v.validaNum(c868.Text) <= 0) { 
                //        c869.Text = (v.validaNum(c856.Text) + v.validaNum(c866.Text)).ToString();
                //    }
                //}
                if (lblRegimen.Text == "1")
                {
                    c869.Text = (v.validaNum(c856.Text) + v.validaNum(c866.Text)).ToString();
                }
                else
                {
                    c869.Text = c856.Text;
                }
                c897.Text = ini.interes.ToString();
                c898.Text = ini.impuesto.ToString();
                c899.Text = ini.multa.ToString();
                c890.Text = (v.validaNum(c897.Text) + v.validaNum(c898.Text) + v.validaNum(c899.Text)).ToString();


                //multa
                calculoPeriodos();
                if (v.validaNum(c868.Text) > 0)
                {
                    c899.Text = (decimal.Round(v.validaNum(c868.Text) * 0.03m * v.validaNumInt(lblNumPeriodos.Text), 2)).ToString();
                    if (v.validaNum(c899.Text) > v.validaNum(c868.Text))
                    {
                        c899.Text = c868.Text;
                    }
                }
                decimal sumaMulta = 0;
                if (v.validaNum(c868.Text) == 0)
                {

                    sumaMulta = v.validaNum(c659.Text) + v.validaNum(c765.Text) + v.validaNum(c671.Text) + v.validaNum(c673.Text) + v.validaNum(c676.Text) + v.validaNum(c6731.Text) + v.validaNum(c675.Text) + v.validaNum(c651.Text);
                    c899.Text = (decimal.Round((sumaMulta) * 0.001m * v.validaNumInt(lblNumPeriodos.Text), 2)).ToString();
                    decimal valor5porc = v.validaNum(c899.Text) * 0.005m;
                    if (valor5porc > sumaMulta)
                    {
                        c899.Text = c868.Text;
                    }

                }

                c902.Text = (v.validaNum(c863.Text) + v.validaNum(c868.Text) - v.validaNum(c890.Text)).ToString();
                if (v.validaNum(c902.Text) < 0)
                {
                    c902.Text = "0";
                }
                c999.Text = (v.validaNum(c902.Text) + v.validaNum(c903.Text) + v.validaNum(c904.Text)).ToString();
                c6005.Text = ini.numEmp.ToString();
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

        private void VerificarAvisoSaldoFavor()
        {
            int idMov = v.validaNumInt(lblIdMovimiento.Text);
            if (idMov <= 0) return;

            decimal saldoFavor = v.validaNum(c869.Text);
            decimal impuestoCausado = v.validaNum(c868.Text);
            decimal impuestoPagar = v.validaNum(c902.Text);

            // Condici贸n estricta: saldo a favor v谩lido (> 0), sin impuesto causado (868 == 0) ni impuesto a pagar (902 == 0)
            bool esSaldoFavorValido = saldoFavor > 0 && impuestoCausado == 0 && impuestoPagar == 0;
            if (!esSaldoFavorValido)
            {
                pnlAvisoSaldoFavor.Visible = false;
                return;
            }

            int clienteId = v.validaNumInt(lblIdCli.Text);
            string anioFiscal = lblAnio.Text.Trim();

            int usuarioActualId;
            string errPermiso;
            ObtenerUsuarioActual(out usuarioActualId, out errPermiso);

            int tareaId;
            string estadoDecision;
            int responsableId;
            string responsableNombre;
            string mensajeAlerta;

            bool tareaProcesada = OrdenesDevolucionesService.ObtenerOCrearAlertaServicioCliente(
                idMov, clienteId, anioFiscal, saldoFavor, usuarioActualId,
                out tareaId, out estadoDecision, out responsableId, out responsableNombre, out mensajeAlerta);

            pnlAvisoSaldoFavor.Visible = true;
            lblMontoSaldoFavor.Text = "$" + saldoFavor.ToString("N2", CultureInfo.InvariantCulture);
            lblInfoCliente.Text = lblNombre.Text;
            lblInfoAnio.Text = anioFiscal;
            lblInfoResponsable.Text = !string.IsNullOrEmpty(responsableNombre) ? responsableNombre : "Servicio al Cliente";

            // Obtener RUC si es posible
            using (var dbCli = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var cData = dbCli.CLIENTES.FirstOrDefault(a => a.codCliente == clienteId);
                lblInfoRuc.Text = cData != null ? (cData.numeroIdentificacion ?? string.Empty) : string.Empty;
            }

            if (estadoDecision == "CON_ORDEN_ACTIVA")
            {
                int ordenExistenteId;
                int ventaExistenteId;
                string estadoExistente;
                OrdenesDevolucionesService.ExisteOrdenActivaRenta(clienteId, anioFiscal, out ordenExistenteId, out ventaExistenteId, out estadoExistente);

                pnlAvisoMensajeNormal.Visible = false;
                pnlAvisoReclamoExistente.Visible = true;
                pnlAvisoResultadoExito.Visible = false;
                pnlAvisoResultadoRechazo.Visible = false;
                pnlAvisoResultadoError.Visible = false;

                litMensajeReclamoExistente.Text = string.Format(
                    "Ya existe un tr谩mite de Devoluci贸n de Renta activo para este cliente en el ejercicio fiscal {0} (Orden #{1}, Venta #{2}, Estado: {3}).",
                    HttpUtility.HtmlEncode(anioFiscal),
                    ordenExistenteId,
                    ventaExistenteId,
                    HttpUtility.HtmlEncode(estadoExistente));

                btnClienteAcepta.Visible = false;
                btnClienteRechaza.Visible = false;
                btnPendienteContacto.Visible = false;
                lnkIrEdicionVenta.Visible = ventaExistenteId > 0;
                if (ventaExistenteId > 0)
                    lnkIrEdicionVenta.NavigateUrl = ResolveUrl("~/GestionTributaria/GTVENTASEDICION.aspx?idVenta=" + ventaExistenteId);
                lnkIrOrdenDevolucion.Visible = true;
                lnkIrOrdenDevolucion.NavigateUrl = ResolveUrl("~/GestionTributaria/ordenesdevoluciones.aspx?tab=registradas&orden=" + ordenExistenteId);
                btnCerrarModal.Visible = true;
                return;
            }

            if (estadoDecision == "Rechazada")
            {
                pnlAvisoMensajeNormal.Visible = false;
                pnlAvisoReclamoExistente.Visible = false;
                pnlAvisoResultadoExito.Visible = false;
                pnlAvisoResultadoRechazo.Visible = true;
                pnlAvisoResultadoError.Visible = false;

                litMensajeRechazo.Text = string.Format(
                    "El cliente indic贸 que NO desea iniciar el tr谩mite de reclamo de Devoluci贸n de Renta para el ejercicio fiscal {0}. Decisi贸n registrada en el sistema.",
                    HttpUtility.HtmlEncode(anioFiscal));

                btnClienteAcepta.Visible = false;
                btnClienteRechaza.Visible = false;
                btnPendienteContacto.Visible = false;
                lnkIrEdicionVenta.Visible = false;
                lnkIrOrdenDevolucion.Visible = false;
                btnCerrarModal.Visible = true;
                return;
            }

            if (estadoDecision == "Completada")
            {
                int ordenExistenteId;
                int ventaExistenteId;
                string estadoExistente;
                OrdenesDevolucionesService.ExisteOrdenActivaRenta(clienteId, anioFiscal, out ordenExistenteId, out ventaExistenteId, out estadoExistente);

                pnlAvisoMensajeNormal.Visible = false;
                pnlAvisoReclamoExistente.Visible = false;
                pnlAvisoResultadoExito.Visible = true;
                pnlAvisoResultadoRechazo.Visible = false;
                pnlAvisoResultadoError.Visible = false;

                litMensajeExito.Text = string.Format(
                    "Tr谩mite de Devoluci贸n de Renta aceptado (Orden #{0}, Venta #{1}, Estado: {2}).",
                    ordenExistenteId, ventaExistenteId, HttpUtility.HtmlEncode(estadoExistente));

                btnClienteAcepta.Visible = false;
                btnClienteRechaza.Visible = false;
                btnPendienteContacto.Visible = false;
                lnkIrEdicionVenta.Visible = ventaExistenteId > 0;
                if (ventaExistenteId > 0)
                    lnkIrEdicionVenta.NavigateUrl = ResolveUrl("~/GestionTributaria/GTVENTASEDICION.aspx?idVenta=" + ventaExistenteId);
                lnkIrOrdenDevolucion.Visible = true;
                lnkIrOrdenDevolucion.NavigateUrl = ResolveUrl("~/GestionTributaria/ordenesdevoluciones.aspx?tab=registradas&orden=" + ordenExistenteId);
                btnCerrarModal.Visible = true;
                return;
            }

            // Tarea Pendiente
            lblInfoEstadoTarea.Text = "Tarea #" + tareaId + " (Pendiente de llamada)";
            pnlAvisoMensajeNormal.Visible = true;
            pnlAvisoReclamoExistente.Visible = false;
            pnlAvisoResultadoExito.Visible = false;
            pnlAvisoResultadoRechazo.Visible = false;
            pnlAvisoResultadoError.Visible = false;

            btnClienteAcepta.Visible = true;
            btnClienteRechaza.Visible = true;
            btnPendienteContacto.Visible = true;
            lnkIrEdicionVenta.Visible = false;
            lnkIrOrdenDevolucion.Visible = false;
            btnCerrarModal.Visible = true;
        }

        private bool ValidarPermisoServicioCliente(out int usuarioId, out string mensajeError)
        {
            usuarioId = 0;
            mensajeError = string.Empty;

            if (!ObtenerUsuarioActual(out usuarioId, out mensajeError))
                return false;

            int tipoUsuario = 0;
            if (Session["tipouser"] != null)
            {
                int.TryParse(Convert.ToString(Session["tipouser"]), out tipoUsuario);
            }
            if (tipoUsuario == 0)
            {
                int uidLocal = usuarioId;
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var u = db.Usuario.FirstOrDefault(x => x.usu_secuencial == uidLocal);
                    if (u != null && u.tipoUsuario.HasValue) tipoUsuario = u.tipoUsuario.Value;
                }
            }

            // Roles autorizados: Servicio al Cliente (5, 8), Comercial (2, 3), Administradores/Globales (1, 7, 13)
            bool esAutorizado = (tipoUsuario == 5 || tipoUsuario == 8 || tipoUsuario == 2 || tipoUsuario == 3 || tipoUsuario == 1 || tipoUsuario == 7 || tipoUsuario == 13);
            if (!esAutorizado)
            {
                mensajeError = "No cuenta con los permisos necesarios para registrar la decisi贸n comercial de Servicio al Cliente.";
                return false;
            }

            return true;
        }

        private bool ObtenerUsuarioActual(out int usuarioId, out string mensajeError)
        {
            usuarioId = 0;
            mensajeError = string.Empty;

            if (Session["userId"] != null)
            {
                int.TryParse(Convert.ToString(Session["userId"]), out usuarioId);
            }
            if (usuarioId == 0 && Session["userName"] != null)
            {
                string uname = Convert.ToString(Session["userName"]);
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var u = db.Usuario.FirstOrDefault(x => x.usu_userName == uname || x.usu_nombre == uname);
                    if (u != null) usuarioId = u.usu_secuencial;
                }
            }
            if (usuarioId <= 0)
            {
                mensajeError = "No se pudo identificar al usuario en sesi贸n. Inicie sesi贸n nuevamente.";
                return false;
            }

            return true;
        }

        protected void btnClienteAcepta_Click(object sender, EventArgs e)
        {
            try
            {
                int usuarioId;
                string mensajeError;
                if (!ValidarPermisoServicioCliente(out usuarioId, out mensajeError))
                {
                    pnlAvisoResultadoError.Visible = true;
                    litMensajeError.Text = mensajeError;
                    return;
                }

                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                int clienteId = v.validaNumInt(lblIdCli.Text);
                string anioFiscal = lblAnio.Text.Trim();
                decimal saldoFavor = v.validaNum(c869.Text);
                decimal impuestoCausado = v.validaNum(c868.Text);
                decimal impuestoPagar = v.validaNum(c902.Text);

                if (saldoFavor <= 0 || impuestoCausado > 0 || impuestoPagar > 0)
                {
                    pnlAvisoSaldoFavor.Visible = false;
                    return;
                }

                int ventaId;
                int ordenId;
                string cotizacion;
                string mensajeResultado;

                bool ok = OrdenesDevolucionesService.RegistrarDecisionLlamadaServicioCliente(
                    idMov, clienteId, anioFiscal, saldoFavor, usuarioId,
                    "ACEPTA", txtObservacionesLlamada.Text,
                    out ventaId, out ordenId, out cotizacion, out mensajeResultado);

                pnlAvisoMensajeNormal.Visible = false;
                pnlAvisoReclamoExistente.Visible = false;
                pnlAvisoResultadoError.Visible = false;
                pnlAvisoResultadoRechazo.Visible = false;
                pnlAvisoResultadoExito.Visible = true;
                litMensajeExito.Text = mensajeResultado;

                btnClienteAcepta.Visible = false;
                btnClienteRechaza.Visible = false;
                btnPendienteContacto.Visible = false;

                lnkIrEdicionVenta.Visible = ventaId > 0;
                if (ventaId > 0)
                    lnkIrEdicionVenta.NavigateUrl = ResolveUrl("~/GestionTributaria/GTVENTASEDICION.aspx?idVenta=" + ventaId);

                lnkIrOrdenDevolucion.Visible = ordenId > 0;
                if (ordenId > 0)
                    lnkIrOrdenDevolucion.NavigateUrl = ResolveUrl("~/GestionTributaria/ordenesdevoluciones.aspx?tab=registradas&orden=" + ordenId);

                btnCerrarModal.Visible = true;

                // Redirecci贸n autom谩tica a la edici贸n de la venta generada
                if (ventaId > 0)
                {
                    string urlVenta = ResolveUrl("~/GestionTributaria/GTVENTASEDICION.aspx?idVenta=" + ventaId);
                    string script = "setTimeout(function() { if (window.top) { window.top.location.href = '" + urlVenta + "'; } else { window.location.href = '" + urlVenta + "'; } }, 1500);";
                    ScriptManager.RegisterStartupScript(this, GetType(), "redirEdicionVenta", script, true);
                }
            }
            catch (Exception ex)
            {
                pnlAvisoResultadoError.Visible = true;
                litMensajeError.Text = "Error al procesar la aceptaci贸n: " + HttpUtility.HtmlEncode(ex.Message);
            }
        }

        protected void btnClienteRechaza_Click(object sender, EventArgs e)
        {
            try
            {
                int usuarioId;
                string mensajeError;
                if (!ValidarPermisoServicioCliente(out usuarioId, out mensajeError))
                {
                    pnlAvisoResultadoError.Visible = true;
                    litMensajeError.Text = mensajeError;
                    return;
                }

                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                int clienteId = v.validaNumInt(lblIdCli.Text);
                string anioFiscal = lblAnio.Text.Trim();
                decimal saldoFavor = v.validaNum(c869.Text);

                int ventaId;
                int ordenId;
                string cotizacion;
                string mensajeResultado;

                bool ok = OrdenesDevolucionesService.RegistrarDecisionLlamadaServicioCliente(
                    idMov, clienteId, anioFiscal, saldoFavor, usuarioId,
                    "RECHAZA", txtObservacionesLlamada.Text,
                    out ventaId, out ordenId, out cotizacion, out mensajeResultado);

                pnlAvisoMensajeNormal.Visible = false;
                pnlAvisoReclamoExistente.Visible = false;
                pnlAvisoResultadoError.Visible = false;
                pnlAvisoResultadoExito.Visible = false;
                pnlAvisoResultadoRechazo.Visible = true;
                litMensajeRechazo.Text = mensajeResultado;

                btnClienteAcepta.Visible = false;
                btnClienteRechaza.Visible = false;
                btnPendienteContacto.Visible = false;
                lnkIrEdicionVenta.Visible = false;
                lnkIrOrdenDevolucion.Visible = false;
                btnCerrarModal.Visible = true;
            }
            catch (Exception ex)
            {
                pnlAvisoResultadoError.Visible = true;
                litMensajeError.Text = "Error al registrar el rechazo: " + HttpUtility.HtmlEncode(ex.Message);
            }
        }

        protected void btnPendienteContacto_Click(object sender, EventArgs e)
        {
            try
            {
                int usuarioId;
                string mensajeError;
                if (!ValidarPermisoServicioCliente(out usuarioId, out mensajeError))
                {
                    pnlAvisoResultadoError.Visible = true;
                    litMensajeError.Text = mensajeError;
                    return;
                }

                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                int clienteId = v.validaNumInt(lblIdCli.Text);
                string anioFiscal = lblAnio.Text.Trim();
                decimal saldoFavor = v.validaNum(c869.Text);

                int ventaId;
                int ordenId;
                string cotizacion;
                string mensajeResultado;

                bool ok = OrdenesDevolucionesService.RegistrarDecisionLlamadaServicioCliente(
                    idMov, clienteId, anioFiscal, saldoFavor, usuarioId,
                    "PENDIENTE_CONTACTO", txtObservacionesLlamada.Text,
                    out ventaId, out ordenId, out cotizacion, out mensajeResultado);

                pnlAvisoMensajeNormal.Visible = false;
                pnlAvisoReclamoExistente.Visible = false;
                pnlAvisoResultadoError.Visible = false;
                pnlAvisoResultadoRechazo.Visible = false;
                pnlAvisoResultadoExito.Visible = true;
                litMensajeExito.Text = mensajeResultado;

                btnClienteAcepta.Visible = false;
                btnClienteRechaza.Visible = false;
                btnPendienteContacto.Visible = false;
                lnkIrEdicionVenta.Visible = false;
                lnkIrOrdenDevolucion.Visible = false;
                btnCerrarModal.Visible = true;
            }
            catch (Exception ex)
            {
                pnlAvisoResultadoError.Visible = true;
                litMensajeError.Text = "Error al registrar contacto pendiente: " + HttpUtility.HtmlEncode(ex.Message);
            }
        }

        protected void btnCerrarModal_Click(object sender, EventArgs e)
        {
            pnlAvisoSaldoFavor.Visible = false;
        }

        // Metodos auxiliares de compatibilidad hacia atras
        protected void btnIniciarReclamo_Click(object sender, EventArgs e)
        {
            btnClienteAcepta_Click(sender, e);
        }

        protected void btnNoPorAhora_Click(object sender, EventArgs e)
        {
            btnPendienteContacto_Click(sender, e);
        }
    }
}
