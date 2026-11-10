using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace AspxMvc.GestionTributaria
{
    internal sealed class CalculoDeclaracionRenta
    {
        private readonly Datos.GTINICIAL ini;
        private readonly Clases.valida v = new Clases.valida();
        private readonly Dictionary<int, string> casillas = new Dictionary<int, string>();

        internal CalculoDeclaracionRenta(Datos.GTINICIAL movimiento)
        {
            ini = movimiento;
            CalcularCasillas();
        }

        internal IEnumerable<KeyValuePair<int, string>> Casillas { get { return casillas; } }
        internal string NumeroPeriodos { get; private set; }
        internal decimal SaldoFavor { get { return v.validaNum(this[869]); } }
        internal decimal ImpuestoLiquidado { get { return v.validaNum(this[868]); } }
        internal decimal ImpuestoPagar { get { return v.validaNum(this[902]); } }
        internal bool TieneSaldoReclamable { get { return EsSaldoReclamable(SaldoFavor, ImpuestoLiquidado, ImpuestoPagar); } }

        internal static bool EsSaldoReclamable(decimal saldoFavor, decimal impuestoLiquidado, decimal impuestoPagar)
        {
            return saldoFavor > 0m && impuestoLiquidado == 0m && impuestoPagar == 0m;
        }

        private string this[int numero]
        {
            get
            {
                string valor;
                return casillas.TryGetValue(numero, out valor) ? valor : string.Empty;
            }
            set { casillas[numero] = value; }
        }

        decimal suma = 0;
        decimal sumaEmpDep(int tipoFac)
        {
            DataTable dt;

            int idCli = ini.idCli.GetValueOrDefault();
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string consulta = "SELECT SUM(ISNULL(sueldo, 0)) + SUM(ISNULL(aporteP, 0)) + SUM(ISNULL(decimos, 0)) + SUM(ISNULL(fondosReseva, 0)) AS suma ";
            consulta += " FROM GTGASTOSEMP where tipoFacturacion = " + tipoFac + " and idMovimiento = " + ini.sec + " and ";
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
            consulta += " FROM GTGASTOSDEPRECIACION where tipoFacturacion = " + tipoFac + " and idMovimiento = " + ini.sec + " and ";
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
        void CalcularCasillas()
        {
            decimal sumaTipoFac = 0;
            int idMov = ini.sec;
            //ingresos
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                DateTime fecInicial = Convert.ToDateTime(ini.anio.ToString() + "/01" + "/01 00:00:00");
                DateTime fecFinal = Convert.ToDateTime(ini.anio.ToString() + "/12" + "/31 23:59:59");
                int idCli = ini.idCli.GetValueOrDefault();
                List<int?> c = new List<int?>();
                c = act("611", 1);
                decimal ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                decimal egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[611] = (ingresos - egresos).ToString();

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
                this[631] = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("612", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[612] = (ingresos - egresos).ToString();

                c = act("613", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[613] = (ingresos - egresos).ToString();

                c = act("614", 3);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[614] = (ingresos - egresos).ToString();

                c = act("615", 3);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[615] = (ingresos - egresos).ToString();

                c = act("616", 3);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[616] = (ingresos - egresos).ToString();

                c = act("632", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.casilla != "535" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(3);
                this[632] = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("633", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(4);
                this[633] = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("634", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(5);
                this[634] = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("635", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(6);
                this[635] = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("636", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(7);
                this[636] = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("651", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[651] = (ingresos - egresos).ToString();

                c = act("652", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[652] = (ingresos - egresos).ToString();

                c = act("653", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[653] = (ingresos - egresos).ToString();

                c = act("688", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[688] = (ingresos - egresos).ToString();

                c = act("673", 3);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[673] = (ingresos - egresos).ToString();

                c = act("765", 3);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[765] = (ingresos - egresos).ToString();

                c = act("766", 4);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(2);
                sumaTipoFac += sumaEmpDep(10);
                sumaTipoFac += sumaEmpDep(8);
                sumaTipoFac += sumaEmpDep(9);
                this[766] = (ingresos - egresos + sumaTipoFac).ToString();
                sumaTipoFac = 0;
                suma = 0;

                this[604] = v.validaNum(db.GTGASTOSBIENES.Where(a => a.idMovimiento == idMov).Sum(b => b.avaluo).ToString()).ToString();
                this[605] = v.validaNum(db.GTGASTOSBIENES.Where(a => a.idMovimiento == idMov).Sum(b => b.avaluoOtrosActivos).ToString()).ToString();
                this[606] = v.validaNum(db.GTGASTOSBIENES.Where(a => a.idMovimiento == idMov).Sum(b => b.avaluoRenta).ToString()).ToString();

                this[634] = (v.validaNum(this[634]) + v.validaNum(this[604]) * 0.01m).ToString();


                //this[635] = (v.validaNum(this[605]) * 0.01m).ToString();
                //this[636] = (v.validaNum(this[606]) * 0.01m).ToString();
                try
                {
                    this[617] = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).regalias.ToString()).ToString();
                    this[618] = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).rendFin.ToString()).ToString();
                    this[619] = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).divRes.ToString()).ToString();
                    this[620] = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).divNoRes.ToString()).ToString();
                    this[622] = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).otros.ToString()).ToString();
                    this[623] = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).ingExt.ToString()).ToString();
                    this[755] = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).ingresoCFC.ToString()).ToString();
                    this[848] = v.validaNum(db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov).valorRetenidoExt.ToString()).ToString();
                }

                catch
                {
                }


                try
                {
                    sumaTipoFac = sumaEmpDep(32);
                    this[642] = (sumaTipoFac + v.validaNum(db.GTGASTOSRENTAS.Single(a => a.idMovimiento == idMov).gastoRentaLocal.ToString())).ToString();
                    suma = 0;
                    sumaTipoFac = 0;

                    sumaTipoFac = sumaEmpDep(33);
                    this[643] = (sumaTipoFac + v.validaNum(db.GTGASTOSRENTAS.Single(a => a.idMovimiento == idMov).gastoRentaExt.ToString())).ToString();
                    suma = 0;
                    sumaTipoFac = 0;
                }
                catch
                {
                }



                this[659] = (v.validaNum(this[611]) + v.validaNum(this[612]) + v.validaNum(this[613]) + v.validaNum(this[614]) + v.validaNum(this[615])
                    + v.validaNum(this[616]) + v.validaNum(this[617]) + v.validaNum(this[618]) + v.validaNum(this[619])
                    + v.validaNum(this[620]) + v.validaNum(this[622]) + v.validaNum(this[623])).ToString();
                this[669] = (v.validaNum(this[631]) + v.validaNum(this[632]) + v.validaNum(this[633]) + v.validaNum(this[634]) + v.validaNum(this[635])
                    + v.validaNum(this[636]) + v.validaNum(this[642]) + v.validaNum(this[643])).ToString();

                c = act("671", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[671] = (ingresos - egresos).ToString();

                c = act("672", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(13);
                this[672] = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("6731", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[6731] = (ingresos - egresos).ToString();

                c = act("675", 1);
                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                this[675] = (ingresos - egresos).ToString();

                c = act("674", 4);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(12);
                this[674] = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("676", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(15);
                this[676] = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                c = act("6741", 2);
                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITOCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString());
                sumaTipoFac = sumaEmpDep(14);
                this[6741] = (ingresos - egresos + sumaTipoFac).ToString();
                suma = 0;
                sumaTipoFac = 0;

                ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla == "434").Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla == "434").Sum(b => b.@base).ToString());
                this[677] = (ingresos - egresos).ToString();


                ingresos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla == "535").Sum(b => b.@base).ToString());
                egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla == "535").Sum(b => b.@base).ToString());

                this[679] = (ingresos - egresos).ToString();

                decimal suma659menos669;
                suma659menos669 = (v.validaNum(this[659]) - v.validaNum(this[669]));

                decimal suma765menos766 = 0;
                suma765menos766 = (v.validaNum(this[765]) - v.validaNum(this[766]));

                decimal resultado659669765766;
                resultado659669765766 = suma659menos669 - suma765menos766; //resultado
                decimal resultado1 = 0;
                if (resultado659669765766 > 0)
                {
                    decimal resta671c673c675c651 = resultado659669765766 - (v.validaNum(this[671]) + v.validaNum(this[673]) + v.validaNum(this[675]) + v.validaNum(this[651]));
                    decimal suma672c674c676c652c653 = v.validaNum(this[672]) + v.validaNum(this[674]) + v.validaNum(this[676]) + v.validaNum(this[652]) + v.validaNum(this[653]);
                    resultado1 = suma672c674c676c652c653 + resta671c673c675c651;

                }



                this[749] = resultado1.ToString();

                decimal sueldoSal = v.validaNum(db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.suedos).ToString());
                decimal sobresueldo = v.validaNum(db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.sobresueldos).ToString());
                decimal participacion = v.validaNum(db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.participacion).ToString());

                this[741] = (sueldoSal + sobresueldo + participacion).ToString();

                this[751] = db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.aporte).ToString();

                this[759] = (v.validaNum(this[741]) - v.validaNum(this[751])).ToString();
                this[769] = (v.validaNum(this[749]) + v.validaNum(this[759])).ToString();
                try
                {
                    this[767] = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).numCargas.ToString();
                    this[768] = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).cargasFamPregunta.ToString();//siempre grabar estos 3 campos
                    this[771] = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).aplicaTituloPregunta.ToString();
                    this[798] = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).ejercicioFiscalPregunta.ToString();
                    this[773] = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).educacion.ToString();
                    this[774] = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).salud.ToString();
                    this[775] = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).alimentacion.ToString();
                    this[776] = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).vivienda.ToString();
                    this[777] = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).vestimenta.ToString();
                    this[796] = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov).turismo.ToString();
                }
                catch
                {

                }

                this[797] = (v.validaNum(this[672]) + v.validaNum(this[798]) + v.validaNum(this[773]) + v.validaNum(this[774])
                    + v.validaNum(this[775]) + v.validaNum(this[776]) + v.validaNum(this[777]) + v.validaNum(this[796])).ToString();


                int idCliente = v.validaNumInt(ini.idCli.ToString());
                int mes = v.validaNumInt(ini.desdeMesNum.ToString());
                int anio = v.validaNumInt(ini.anio.ToString());
                string terceraEdad = ini.aplicaTerceraEdad;
                string discapacidad = ini.aplicaDiscapacidad;
                int casillaDisc = v.validaNumInt(ini.actividadRebaja.ToString());
                int casillaDiscDis = v.validaNumInt(ini.actividadRebajaDis.ToString());
                this[751] = db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.aporte).ToString();
                if (terceraEdad == "SI")
                {
                    this[783] = db.GTBASEIMPONIBLEANUAL.Where(a => a.anio == anio).Sum(b => b.baseImp).ToString();
                    if (casillaDisc == 7831)
                        this[7831] = this[783];
                    if (casillaDisc == 7832)
                        this[7832] = this[783];
                    if (casillaDisc == 7833)
                        this[7833] = this[783];
                    if (casillaDisc == 7834)
                        this[7834] = this[783];
                }
                if (discapacidad == "SI")
                {
                    this[791] = db.GTBASEIMPONIBLEANUAL.Where(a => a.anio == anio).Sum(b => b.baseImp).ToString();
                    this[791] = (decimal.Round(v.validaNum(this[791]) * 2, 2)).ToString();
                    int? por = ini.c790;
                    try
                    {
                        int? beneficio = db.GTDISCAPACIDADBENEFICIOPARAM.Single(a => a.gradoDiscapcidad == por).porcentajeBeneficio;
                        this[791] = (decimal.Round(v.validaNum(this[791]) * Convert.ToDecimal(beneficio) / 100, 2)).ToString();
                    }
                    catch
                    {

                    }

                    if (casillaDiscDis == 7911)
                        this[7911] = this[791];
                    if (casillaDiscDis == 7912)
                        this[7912] = this[791];
                    if (casillaDiscDis == 7913)
                        this[7913] = this[791];
                    if (casillaDiscDis == 7914)
                        this[7914] = this[791];

                    this[784] = ini.c784;
                    this[785] = ini.c785;
                    this[786] = ini.c786;
                    try
                    {
                        this[787] = Convert.ToDateTime(ini.c787).ToString("dd/MM/yyyy");
                    }
                    catch
                    {

                    }

                    this[788] = ini.c788;
                    try
                    {
                        this[789] = Convert.ToDateTime(ini.c789).ToString("dd/MM/yyyy");
                    }
                    catch
                    {

                    }
                    this[790] = ini.c790.ToString();

                }
                this[792] = ini.idenConyuge;
                this[793] = ini.nombreConyuge;
                List<int?> miLista = new List<int?> { 1, 3, 4, 5, 6, 7 };

                decimal suma1 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 1).Sum(b => b.@base).ToString());
                decimal suma1NC = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 1).Sum(b => b.@base).ToString());
                //decimal suma3 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 3).Sum(b => b.@base).ToString());
                //decimal suma4 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 4).Sum(b => b.@base).ToString());
                //decimal suma5 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 5).Sum(b => b.@base).ToString());
                //decimal suma6 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 6).Sum(b => b.@base).ToString());
                //decimal suma7 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 7).Sum(b => b.@base).ToString());
                //decimal otrosGastos = v.validaNum(this[617]) + v.validaNum(this[618]) + v.validaNum(this[619]) + v.validaNum(this[620])
                //    + v.validaNum(this[622]) + v.validaNum(this[623]);
                decimal otrosGastos = v.validaNum(db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 1).Sum(b => b.@base).ToString());
                if (ini.idenConyuge != "")
                    this[794] = (decimal.Round(suma1 - suma1NC - otrosGastos) / 2, 2).ToString();
                else
                    this[794] = "0";
                this[795] = (v.validaNum(this[783]) + v.validaNum(this[791]) + v.validaNum(this[794])).ToString();
                try
                {
                    var exc = db.GTRENTASEXENTAS.Single(a => a.idMovimiento == idMov);
                    this[607] = exc.impLoteria.ToString();
                    this[681] = exc.loteria.ToString();
                    this[608] = exc.impHerencia.ToString();
                    this[682] = exc.herencia.ToString();
                    this[683] = exc.pensiones.ToString();
                    this[684] = exc.rendimientos.ToString();
                    this[170] = exc.ExoBananera.ToString();
                    this[686] = exc.bonificacion.ToString();
                    this[687] = exc.otros.ToString();
                    this[175] = exc.exoneracion1.ToString();
                    this[191] = exc.ExoAgroExp.ToString();
                    decimal val1 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 23).Sum(b => b.@base).ToString());
                    decimal val2 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 24).Sum(b => b.@base).ToString());

                    //this[688] = (val1+val2).ToString();

                }
                catch
                {

                }
                try
                {
                    var exc = db.GTINGRESOSRELDEP.Single(a => a.idMovimiento == idMov);
                    this[685] = (exc.decimoCuarto + exc.decimoTercer + exc.Fondo).ToString();
                }
                catch
                {


                }
                this[689] = (v.validaNum(this[681]) + v.validaNum(this[682]) + v.validaNum(this[683]) + v.validaNum(this[684])
                   + v.validaNum(this[685]) + v.validaNum(this[686]) + v.validaNum(this[687]) + v.validaNum(this[688])).ToString();
                try
                {
                    this[690] = db.GTINGRESOINFORMATIVO.Single(a => a.idMovimiento == idMov).informativo.ToString();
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

                //decimal valorPara832 = vatorTipo - vatorTipoC + v.validaNum(this[612]) + v.validaNum(this[613]) + v.validaNum(this[614])
                //    + v.validaNum(this[615]) + v.validaNum(this[616]) + v.validaNum(this[617]) + v.validaNum(this[618]) + v.validaNum(this[619]) + v.validaNum(this[620])
                //    + v.validaNum(this[622]) + v.validaNum(this[623]) - v.validaNum(this[632]) - v.validaNum(this[633]) - v.validaNum(this[634]) - v.validaNum(this[635])
                //    - v.validaNum(this[636]) - v.validaNum(this[642]) - v.validaNum(this[643]) + v.validaNum(this[759]) - v.validaNum(this[783]) - v.validaNum(this[791]);
                decimal valorPara832 = v.validaNum(this[749]) + v.validaNum(this[759]) - v.validaNum(this[795]);
                if (ini.anio.GetValueOrDefault() < 2022)
                {
                    //decimal sumaBases759mas749menos797menos783menos791 = v.validaNum(this[759]) + v.validaNum(this[749]) - v.validaNum(this[797]) - v.validaNum(this[783]) - v.validaNum(this[791]);
                    this[832] = (valorPara832 - v.validaNum(this[797])).ToString();//((sumaBases759mas749menos797menos783menos791) ).ToString();//- v.validaNum(this[653])
                }
                else
                {
                    //decimal sumaBases759mas749menos791menos783 = v.validaNum(this[759]) + v.validaNum(this[749]) - v.validaNum(this[791]) - v.validaNum(this[783]);
                    this[832] = valorPara832.ToString();//((sumaBases759mas749menos791menos783) ).ToString();//- v.validaNum(this[653])
                }
                if (v.validaNum(this[832]) < 0)
                    this[832] = "0";

                //Regimen popular
                if (ini.regimen == 1)
                {
                    var tablaGeneral = db.GTRIMPEPARAM.Where(a => a.tipo == "general" && a.anio == anio).OrderBy(a => a.limInferior);
                    foreach (var a in tablaGeneral)
                    {
                        if (a.limInferior <= v.validaNum(this[832]) && a.limSuperior >= v.validaNum(this[832]))
                        {
                            this[839] = (decimal.Round((v.validaNum(this[832]) - Convert.ToDecimal(a.limInferior)) * Convert.ToDecimal(a.tipoMarginal) / 100 + Convert.ToDecimal(a.impuesto), 2)).ToString();
                            break;
                        }
                    }
                }
                //RIMPE EMPRENDEDORES
                if (ini.regimen == 3)
                {
                    decimal c8271 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 2).Sum(b => b.@base).ToString());
                    decimal c8272 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 8).Sum(b => b.@base).ToString());


                    decimal nc8271 = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 2).Sum(b => b.@base).ToString());
                    decimal nc8272 = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 8).Sum(b => b.@base).ToString());
                    this[827] = (c8271 + c8272 - nc8271 - nc8272).ToString();
                    var tablaEmprendedores = db.GTRIMPEPARAM.Where(a => a.tipo == "emprendedores" && a.anio == anio).OrderBy(a => a.limInferior);
                    foreach (var a in tablaEmprendedores)
                    {
                        if (a.limInferior <= v.validaNum(this[827]) && a.limSuperior >= v.validaNum(this[827]))
                        {
                            this[827] = (decimal.Round((v.validaNum(this[827]) - Convert.ToDecimal(a.limInferior)) * Convert.ToDecimal(a.tipoMarginal) / 100 + Convert.ToDecimal(a.impuesto), 2)).ToString();
                            break;
                        }
                    }
                }


                string numCargas = this[767];
                decimal valorCanasta = 0;
                decimal sumaGastosPersonales = v.validaNum(this[797]);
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

                this[828] = decimal.Round(gastosPCanastas, 2).ToString();
                if (v.validaNum(this[839]) > v.validaNum(this[828]))
                    this[842] = (v.validaNum(this[839]) - v.validaNum(this[828]) + v.validaNum(this[827])).ToString();
                else
                    this[842] = this[827];
                ///////////////////////////////////////////////////////////////////////////////
                //retencion GRABAR TIPO DE FACTURACION AL MOMENTO DE INGRESAR LA RETENCION GUIANDONOS CON LA FACTURA, ESTO EN INGRESOS DECLARACIÓN DE IVA, EN RENTA YA GRABA EL TIPO DE FACTURACION
                decimal valRet = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli &&
                (a.tipoIngresoAsociado == 1 || a.tipoIngresoAsociado == 2 || a.tipoIngresoAsociado == 3 || a.tipoIngresoAsociado == 4 || a.tipoIngresoAsociado == 5
                 || a.tipoIngresoAsociado == 6 || a.tipoIngresoAsociado == 7 || a.tipoIngresoAsociado == 8 || a.tipoIngresoAsociado == 15 ||
                 a.tipoIngresoAsociado == 20 || a.tipoIngresoAsociado == 21 || a.tipoIngresoAsociado == 22
                  || a.tipoIngresoAsociado == 26 || a.tipoIngresoAsociado == 27 || a.tipoIngresoAsociado == 28 || a.tipoIngresoAsociado == 29 ||
                  a.tipoIngresoAsociado == 30 || a.tipoIngresoAsociado == 31)).Sum(b => b.valorRetRenta).ToString());
                this[845] = valRet.ToString();
                ///////////////////////////////////////////////////////////////////////////////
                ///
                decimal valRetRimpe = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && (a.tipoIngresoAsociado == 2 || a.tipoIngresoAsociado == 8)).Sum(b => b.valorRetRenta).ToString());
                this[1115] = valRetRimpe.ToString();
                //////////////////////////////////////////////////////////
                ///

                decimal valRelInd = v.validaNum(db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).Sum(b => b.valorImpTra).ToString());
                this[846] = valRelInd.ToString();
                decimal aniosAnteriores = v.validaNum(db.GTINICIALANIOSANTERIORES.Where(a => a.idMovimiento == idMov).Sum(b => b.valor).ToString());
                this[850] = aniosAnteriores.ToString();
                this[851] = ini.isdAnterior.ToString();
                decimal exoneracion = v.validaNum(db.GTGASTOSREBAJAS.Where(a => a.idMovimiento == idMov).Sum(b => b.exoneracion).ToString());
                this[852] = exoneracion.ToString();
                this[854] = ini.creditoTributarioAporteP.ToString();
                this[855] = (v.validaNum(this[842]) - v.validaNum(this[843]) - v.validaNum(this[845]) - v.validaNum(this[846]) - v.validaNum(this[847]) - v.validaNum(this[848]) - v.validaNum(this[849]) - v.validaNum(this[1111]) - v.validaNum(this[1112]) - v.validaNum(this[1114]) - v.validaNum(this[850]) - v.validaNum(this[851]) - v.validaNum(this[852]) - v.validaNum(this[854])).ToString();
                decimal v855 = v.validaNum(this[855]);
                if (v855 >= 0)
                {
                    this[856] = "0";
                }
                else
                {
                    this[856] = (v.validaNum(this[855]) * -1).ToString();
                    this[855] = "0";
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
                    this[857] = (decimal.Round(v.validaNum(this[671]) * porBan / 100, 2)).ToString();
                }
                decimal valRetBan = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 13).Sum(b => b.valorRetRenta).ToString());
                this[858] = valRetBan.ToString();
                decimal cas171 = v.validaNum(this[857]) - v.validaNum(this[170]);
                if (cas171 < 0)
                    this[171] = this[858];
                else
                {
                    cas171 = cas171 - v.validaNum(this[858]);
                    if (cas171 >= 0)
                        this[172] = (cas171).ToString();
                    if (cas171 < 0)
                        this[171] = (cas171 * -1).ToString();
                }


                var tablaAgopecuario = db.GTRIMPEPARAM.Where(a => a.tipo == "agropecuario" && a.anio == anio).OrderBy(a => a.limInferior);
                foreach (var a in tablaAgopecuario)
                {
                    if (a.limInferior <= v.validaNum(this[673]) && a.limSuperior >= v.validaNum(this[673]))
                    {
                        this[859] = (decimal.Round((v.validaNum(this[673]) - Convert.ToDecimal(a.limInferior)) * Convert.ToDecimal(a.tipoMarginal) / 100 + v.validaNum(a.impuesto.ToString()), 2)).ToString();
                        break;
                    }
                }
                decimal valRetAgr = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 12).Sum(b => b.valorRetRenta).ToString());
                this[860] = valRetAgr.ToString();
                decimal cas176 = v.validaNum(this[859]) - v.validaNum(this[175]);
                if (cas176 < 0)
                    this[176] = (v.validaNum(this[860]) + v.validaNum(this[174])).ToString();
                else
                {
                    cas176 = cas176 - v.validaNum(this[860]) - v.validaNum(this[174]);
                    if (cas176 >= 0)
                        this[177] = (cas176).ToString();
                    if (cas176 < 0)
                        this[176] = (cas176 * -1).ToString();
                }
                decimal valorIngExp = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 14)).Sum(b => b.@base).ToString());
                decimal valorGasExp = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 14)).Sum(b => b.@base).ToString());

                decimal resExp = valorIngExp - valorGasExp;
                var tablaExp = db.GTRIMPEPARAM.Where(a => a.tipo == "agropecuarioExp" && a.anio == anio).OrderBy(a => a.limInferior);
                foreach (var a in tablaExp)
                {
                    if (a.limInferior <= resExp && a.limSuperior >= resExp)
                    {
                        this[188] = (decimal.Round((resExp - Convert.ToDecimal(a.limInferior)) * Convert.ToDecimal(a.tipoMarginal) / 100 + v.validaNum(a.impuesto.ToString()), 2)).ToString();
                        break;
                    }
                }

                decimal valRetAgroExt = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 14).Sum(b => b.valorRetRenta).ToString());
                this[189] = valRetAgroExt.ToString();

                decimal valRetAgrExt = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 12).Sum(b => b.valorRetRenta).ToString());
                this[860] = valRetAgr.ToString();
                decimal cas192 = v.validaNum(this[188]) - v.validaNum(this[191]);
                if (cas192 < 0)
                    this[192] = (v.validaNum(this[189]) + v.validaNum(this[190])).ToString();
                else
                {
                    cas192 = cas192 - v.validaNum(this[189]) - v.validaNum(this[190]);
                    if (cas192 >= 0)
                        this[193] = (cas192).ToString();
                    if (cas192 < 0)
                        this[192] = (cas192 * -1).ToString();
                }
                this[861] = decimal.Round((v.validaNum(this[675]) - v.validaNum(this[176]) * 0.1m), 2).ToString();
                this[862] = ini.enagenación.ToString();
                this[200] = this[688];
                this[180] = (decimal.Round(v.validaNum(this[200]) * 0.15m, 2)).ToString();

                decimal valRetPro = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.tipoIngresoAsociado == 24).Sum(b => b.valorRetRenta).ToString());
                this[203] = valRetPro.ToString();
                this[204] = (v.validaNum(this[180]) - v.validaNum(this[203])).ToString();
                if (ini.regimen == 2 || ini.regimen == 3)
                {
                    this[127] = "SI";
                    this[128] = db.GTREGIMENPARAM.Single(a => a.sec == ini.regimen).descripcion;
                }
                decimal valorTipoRimpe = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 9)).Sum(b => b.@base).ToString());
                decimal valorTipoRimpeNC = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 9)).Sum(b => b.@base).ToString());
                if ((valorTipoRimpe - valorTipoRimpeNC) > 20000)
                    this[129] = "NO";
                else
                    this[129] = "SI";


                decimal valorTipoRimpe2 = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 9 || a.tipoFacturacion == 8 || a.tipoFacturacion == 2)).Sum(b => b.@base).ToString());
                decimal valorTipoRimpeNC2 = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 9 || a.tipoFacturacion == 8 || a.tipoFacturacion == 2)).Sum(b => b.@base).ToString());
                this[197] = (valorTipoRimpe2 - valorTipoRimpeNC2).ToString();


                this[863] = (v.validaNum(this[172]) + v.validaNum(this[177]) + v.validaNum(this[193]) + v.validaNum(this[861]) - v.validaNum(this[862]) + v.validaNum(this[204]) + v.validaNum(this[206])).ToString();

                if (ini.regimen == 2)
                {
                    var tablaPopulares = db.GTRIMPEPARAM.Where(a => a.tipo == "populares" && a.anio == anio).OrderBy(a => a.limInferior);
                    foreach (var a in tablaPopulares)
                    {
                        if (a.limInferior <= v.validaNum(this[197]) && a.limSuperior >= v.validaNum(this[197]))
                        {
                            this[864] = decimal.Round(((v.validaNum(this[197]) - Convert.ToDecimal(a.limInferior)) * Convert.ToDecimal(a.tipoMarginal) / 100 + v.validaNum(a.impuesto.ToString())), 2).ToString();
                            break;
                        }
                    }
                }
                decimal valRetRimpeEmp = v.validaNum(db.GTINGRESORETE.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && (a.tipoIngresoAsociado == 9)).Sum(b => b.valorRetRenta).ToString());
                this[865] = valRetRimpeEmp.ToString();
                if (v.validaNum(this[865]) >= v.validaNum(this[864]))
                {
                    this[866] = (v.validaNum(this[865]) - v.validaNum(this[864])).ToString();
                }
                else
                {
                    this[867] = (v.validaNum(this[864]) - v.validaNum(this[865])).ToString();
                }
                this[868] = (v.validaNum(this[855]) + v.validaNum(this[867]) - v.validaNum(this[866])).ToString();
                if (v.validaNum(this[868]) < 0)
                    this[868] = "0";
                //if (v.validaNum(this[867]) == 0) {
                //    if (v.validaNum(this[868]) <= 0) {
                //        this[869] = (v.validaNum(this[856]) + v.validaNum(this[866])).ToString();
                //    }
                //}
                if (ini.regimen == 1)
                {
                    this[869] = (v.validaNum(this[856]) + v.validaNum(this[866])).ToString();
                }
                else
                {
                    this[869] = this[856];
                }
                this[897] = ini.interes.ToString();
                this[898] = ini.impuesto.ToString();
                this[899] = ini.multa.ToString();
                this[890] = (v.validaNum(this[897]) + v.validaNum(this[898]) + v.validaNum(this[899])).ToString();


                //multa
                calculoPeriodos();
                if (v.validaNum(this[868]) > 0)
                {
                    this[899] = (decimal.Round(v.validaNum(this[868]) * 0.03m * v.validaNumInt(NumeroPeriodos), 2)).ToString();
                    if (v.validaNum(this[899]) > v.validaNum(this[868]))
                    {
                        this[899] = this[868];
                    }
                }
                decimal sumaMulta = 0;
                if (v.validaNum(this[868]) == 0)
                {

                    sumaMulta = v.validaNum(this[659]) + v.validaNum(this[765]) + v.validaNum(this[671]) + v.validaNum(this[673]) + v.validaNum(this[676]) + v.validaNum(this[6731]) + v.validaNum(this[675]) + v.validaNum(this[651]);
                    this[899] = (decimal.Round((sumaMulta) * 0.001m * v.validaNumInt(NumeroPeriodos), 2)).ToString();
                    decimal valor5porc = v.validaNum(this[899]) * 0.005m;
                    if (valor5porc > sumaMulta)
                    {
                        this[899] = this[868];
                    }

                }

                this[902] = (v.validaNum(this[863]) + v.validaNum(this[868]) - v.validaNum(this[890])).ToString();
                if (v.validaNum(this[902]) < 0)
                {
                    this[902] = "0";
                }
                this[6005] = ini.numEmp.ToString();
            }
        }
        void calculoPeriodos()
        {
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int idMov = ini.sec;
                    int idCli = ini.idCli.GetValueOrDefault();
                    string txtNIdentNat = db.CLIENTES.Single(a => a.codCliente == idCli).numeroIdentificacion;
                    string f = txtNIdentNat.Substring(8, 1);
                    Datos.GTFECHADECLARACIONSRI gt = new Datos.GTFECHADECLARACIONSRI();
                    gt = db.GTFECHADECLARACIONSRI.Single(a => a.digitoVerificador == f);
                    int diaMaximo = v.validaNumInt(gt.resultado);
                    int diaActual = DateTime.Today.Day;
                    int mesActual = DateTime.Today.Month;
                    int anioActual = DateTime.Today.Year;
                    int anioInicial = ini.anio.GetValueOrDefault();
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
                            NumeroPeriodos = "1";
                        }
                        else
                        {
                            if (DateTime.Today.Day > diaMaximo && NumMeses == 12)
                            {
                                NumeroPeriodos = (numMesExtra + 1).ToString();
                            }
                            else
                            {
                                NumeroPeriodos = numMesExtra.ToString();
                            }
                        }
                    }
                    else
                        NumeroPeriodos = "0";

                }
            }
            catch
            {

            }

        }
        private List<int?> act(string casilla, int tipo)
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

    }
}
