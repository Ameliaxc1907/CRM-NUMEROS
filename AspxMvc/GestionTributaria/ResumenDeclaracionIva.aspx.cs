using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class ResumenDeclaracionIva : System.Web.UI.Page
    {
        private readonly Clases.valida v = new Clases.valida();

        protected void Page_Load(object sender, EventArgs e)
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();

            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!IsPostBack)
            {
                CargarResumenIva();
            }
        }

        private void CargarResumenIva()
        {
            LimpiarCampos();

            int idMov = ObtenerIdMovimientoActivo();
            if (idMov <= 0)
                return;

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var ini = db.GTINICIAL.AsNoTracking().SingleOrDefault(a => a.sec == idMov);
                if (ini == null)
                    return;

                int idCliente = ini.idCli ?? 0;
                int mes = ini.desdeMesNum ?? 0;
                int anio = ini.anio ?? 0;
                bool esSemestral = mes >= 13;

                var cliente = db.CLIENTES.AsNoTracking().SingleOrDefault(a => a.codCliente == idCliente);
                txtNombre.Text = cliente != null ? (cliente.nombreRazonSocial ?? string.Empty) : string.Empty;
                txtAnio.Text = anio > 0 ? anio.ToString(CultureInfo.InvariantCulture) : string.Empty;
                txtTipo.Text = esSemestral ? "SEMESTRAL" : (mes > 0 ? "MENSUAL" : (ini.tipo ?? string.Empty));
                txtPeriodo.Text = ResolverDescripcionPeriodo(db, ini, mes);

                DateTime fecInicial;
                DateTime fecFinal;
                ObtenerRangoFechas(anio, mes, out fecInicial, out fecFinal);

                var ingresos = (esSemestral && anio > 0
                    ? db.GTINGRESOS.AsNoTracking().Where(a =>
                        a.estado == true &&
                        a.tipo == "IVA" &&
                        (a.anulados == null || a.anulados == false) &&
                        ((a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCliente) || a.idMovimiento == idMov))
                    : db.GTINGRESOS.AsNoTracking().Where(a =>
                        a.idMovimiento == idMov &&
                        a.estado == true &&
                        a.tipo == "IVA" &&
                        (a.anulados == null || a.anulados == false)))
                    .Where(a => a.concepto != "Sin registros")
                    .ToList();

                var notasCredVentas = (esSemestral && anio > 0
                    ? db.GTNOTASCREDITO.AsNoTracking().Where(a =>
                        a.estado == true &&
                        ((a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCliente) || a.idMovimiento == idMov))
                    : db.GTNOTASCREDITO.AsNoTracking().Where(a =>
                        a.idMovimiento == idMov &&
                        a.estado == true))
                    .ToList();

                var retenciones = (esSemestral && anio > 0
                    ? db.GTINGRESORETE.AsNoTracking().Where(a =>
                        a.estado == true &&
                        a.tipo == "IVA" &&
                        ((a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCliente) || a.idMovimiento == idMov))
                    : db.GTINGRESORETE.AsNoTracking().Where(a =>
                        a.idMovimiento == idMov &&
                        a.estado == true &&
                        a.tipo == "IVA"))
                    .ToList();

                var compras = (esSemestral && anio > 0
                    ? db.GTCOMPRAS.AsNoTracking().Where(a =>
                        a.estado == true &&
                        a.tipo == "IVA" &&
                        (a.anulados == null || a.anulados == false) &&
                        ((a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCliente) || a.idMovimiento == idMov))
                    : db.GTCOMPRAS.AsNoTracking().Where(a =>
                        a.idMovimiento == idMov &&
                        a.estado == true &&
                        a.tipo == "IVA" &&
                        (a.anulados == null || a.anulados == false)))
                    .ToList();

                var notasCredCompras = (esSemestral && anio > 0
                    ? db.GTNOTASCREDITOCOMPRAS.AsNoTracking().Where(a =>
                        a.estado == true &&
                        ((a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCliente) || a.idMovimiento == idMov))
                    : db.GTNOTASCREDITOCOMPRAS.AsNoTracking().Where(a =>
                        a.idMovimiento == idMov &&
                        a.estado == true))
                    .ToList();

                // Ventas gravadas (tarifa != 0 o registros importados con IVA > 0) vs tarifa 0%
                decimal ventasBaseGrav = ingresos
                    .Where(a => EsVentaGravada(a.tarifa, a.valorAlIva))
                    .Sum(a => a.@base ?? 0m)
                    - notasCredVentas
                    .Where(a => EsVentaGravada(a.tarifa, a.valorIva))
                    .Sum(a => a.@base ?? 0m);

                decimal ventasIvaGrav = decimal.Round(
                    ingresos.Where(a => EsVentaGravada(a.tarifa, a.valorAlIva)).Sum(a => a.valorAlIva ?? 0m)
                    - notasCredVentas.Where(a => EsVentaGravada(a.tarifa, a.valorIva)).Sum(a => a.valorIva ?? 0m), 2);

                decimal retencionIva = retenciones.Sum(a => a.valorRetIva ?? 0m);

                decimal ventasBaseCero = ingresos
                    .Where(a => !EsVentaGravada(a.tarifa, a.valorAlIva))
                    .Sum(a => a.@base ?? 0m)
                    - notasCredVentas
                    .Where(a => !EsVentaGravada(a.tarifa, a.valorIva))
                    .Sum(a => a.@base ?? 0m);

                txtVentasBase15.Text = FormatearMonto(ventasBaseGrav);
                txtVentasIva15.Text = FormatearMonto(ventasIvaGrav);
                txtVentasRetenciones15.Text = FormatearMonto(retencionIva);

                txtVentasBase0.Text = FormatearMonto(ventasBaseCero);
                txtVentasIva0.Text = FormatearMonto(0m);
                txtVentasRetenciones0.Text = FormatearMonto(0m);

                // Compras desglosadas por tarifa (15%, 8%, 5%, 0%)
                decimal comprasBase15 = SumarBaseComprasPorTarifa(compras, notasCredCompras, 15);
                decimal comprasIva15 = SumarIvaComprasPorTarifa(compras, notasCredCompras, 15);
                decimal comprasBase8 = SumarBaseComprasPorTarifa(compras, notasCredCompras, 8);
                decimal comprasIva8 = SumarIvaComprasPorTarifa(compras, notasCredCompras, 8);
                decimal comprasBase5 = SumarBaseComprasPorTarifa(compras, notasCredCompras, 5);
                decimal comprasIva5 = SumarIvaComprasPorTarifa(compras, notasCredCompras, 5);
                decimal comprasBase0 = SumarBaseComprasPorTarifa(compras, notasCredCompras, 0);

                txtComprasBase15.Text = FormatearMonto(comprasBase15);
                txtComprasIva15.Text = FormatearMonto(comprasIva15);
                txtComprasBase8.Text = FormatearMonto(comprasBase8);
                txtComprasIva8.Text = FormatearMonto(comprasIva8);
                txtComprasBase5.Text = FormatearMonto(comprasBase5);
                txtComprasIva5.Text = FormatearMonto(comprasIva5);
                txtComprasBase0.Text = FormatearMonto(comprasBase0);
                txtComprasIva0.Text = FormatearMonto(0m);

                // Valor consolidado y totales finales (fórmulas existentes de gtReporteIva / DeclaracionIva)
                decimal c483 = CalcularIvaPendienteAnterior(db, ini, idCliente, mes, anio);
                decimal ivaTotal = ingresos.Sum(a => a.valorAlIva ?? 0m);
                decimal ivaNcTotal = notasCredVentas.Sum(a => a.valorIva ?? 0m);
                decimal ivaCred = ingresos.Sum(a => a.valorIva ?? 0m);
                decimal ivaReembolsos = ingresos.Where(a => a.casilla == "434").Sum(a => a.valorAlIva ?? 0m);
                decimal c484 = ivaTotal - ivaNcTotal - ivaCred - ivaReembolsos;
                if (c484 < 0m)
                    c484 = 0m;

                decimal c564 = CalcularCreditoTributarioCompras(ingresos, notasCredVentas, compras, notasCredCompras);

                decimal c605;
                decimal c606;
                ObtenerCreditoTributarioAnterior(db, ini, idCliente, mes, anio, out c605, out c606);

                decimal consolidadoVentas = c484 + c483;
                decimal consolidadoCompras = c564;
                decimal consolidadoRetenciones = retencionIva;
                decimal consolidadoCredTrib = c605 + c606;

                txtConsolidadoIvaVentas.Text = FormatearMonto(consolidadoVentas);
                txtConsolidadoIvaCompras.Text = FormatearMonto(consolidadoCompras);
                txtConsolidadoRetenciones.Text = FormatearMonto(consolidadoRetenciones);
                txtConsolidadoCreditoTributario.Text = FormatearMonto(consolidadoCredTrib);

                decimal diferencia = consolidadoVentas - (consolidadoCredTrib + consolidadoCompras + consolidadoRetenciones);
                if (diferencia > 0m)
                {
                    txtImpuestoAPagar.Text = FormatearMonto(diferencia);
                    txtCreditoTributarioFinal.Text = FormatearMonto(0m);
                }
                else
                {
                    txtImpuestoAPagar.Text = FormatearMonto(0m);
                    txtCreditoTributarioFinal.Text = FormatearMonto(-diferencia);
                }
            }
        }

        private int ObtenerIdMovimientoActivo()
        {
            string raw = Request.QueryString["idMov"];
            if (string.IsNullOrWhiteSpace(raw) && Session["idMovimiento"] != null)
                raw = Session["idMovimiento"].ToString();
            return v.validaNumInt(raw);
        }

        private static bool EsVentaGravada(int? tarifa, decimal? valorIva)
        {
            return (tarifa ?? 0) != 0 || (valorIva ?? 0m) != 0m;
        }

        private static bool EsCompraDeGrupoTarifa(int? tarifa, decimal? valorIva, int grupoTarifa)
        {
            int t = tarifa ?? 0;
            decimal iva = valorIva ?? 0m;

            switch (grupoTarifa)
            {
                case 0:
                    return t == 0 && iva == 0m;
                case 5:
                    return t == 5;
                case 8:
                    return t == 8;
                default: // 15% y tarifas gravadas distintas de 5 y 8 (incluye 12%, 13%, 15% o tarifa=0 con IVA>0)
                    return (t != 0 && t != 5 && t != 8) || (t == 0 && iva != 0m);
            }
        }

        private static decimal SumarBaseComprasPorTarifa(
            List<Datos.GTCOMPRAS> compras,
            List<Datos.GTNOTASCREDITOCOMPRAS> notasCred,
            int grupoTarifa)
        {
            decimal c = compras
                .Where(a => EsCompraDeGrupoTarifa(a.tarifa, a.valorAlIva, grupoTarifa))
                .Sum(a => a.@base ?? 0m);

            decimal nc = notasCred
                .Where(a => EsCompraDeGrupoTarifa(a.tarifa, a.valorIva, grupoTarifa))
                .Sum(a => a.@base ?? 0m);

            return c - nc;
        }

        private static decimal SumarIvaComprasPorTarifa(
            List<Datos.GTCOMPRAS> compras,
            List<Datos.GTNOTASCREDITOCOMPRAS> notasCred,
            int grupoTarifa)
        {
            decimal c = compras
                .Where(a => EsCompraDeGrupoTarifa(a.tarifa, a.valorAlIva, grupoTarifa))
                .Sum(a => a.valorAlIva ?? 0m);

            decimal nc = notasCred
                .Where(a => EsCompraDeGrupoTarifa(a.tarifa, a.valorIva, grupoTarifa))
                .Sum(a => a.valorIva ?? 0m);

            return decimal.Round(c - nc, 2);
        }

        private static decimal CalcularIvaPendienteAnterior(
            Datos.DB_9AE444_facturacionAvEntities db,
            Datos.GTINICIAL ini,
            int idCliente,
            int mes,
            int anio)
        {
            if ((ini.IvaPendiente ?? 0m) > 0m)
                return ini.IvaPendiente ?? 0m;

            if (anio <= 0 || mes <= 0 || mes >= 13)
                return 0m;

            try
            {
                DateTime fecActual = new DateTime(anio, mes, 1);
                DateTime fecResultante = fecActual.AddMonths(-1);
                DateTime fecIniAnt = new DateTime(fecResultante.Year, fecResultante.Month, 1);
                DateTime fecFinAnt = new DateTime(
                    fecResultante.Year,
                    fecResultante.Month,
                    DateTime.DaysInMonth(fecResultante.Year, fecResultante.Month));

                return db.GTINGRESOS.AsNoTracking()
                    .Where(a => a.fechaEmision >= fecIniAnt && a.fechaEmision <= fecFinAnt && a.idCliente == idCliente)
                    .Sum(b => (decimal?)b.valorIva) ?? 0m;
            }
            catch
            {
                return 0m;
            }
        }

        private static decimal CalcularCreditoTributarioCompras(
            List<Datos.GTINGRESOS> ingresos,
            List<Datos.GTNOTASCREDITO> notasCredVentas,
            List<Datos.GTCOMPRAS> compras,
            List<Datos.GTNOTASCREDITOCOMPRAS> notasCredCompras)
        {
            decimal c520 = decimal.Round(
                compras.Where(a => a.casilla == "500").Sum(b => b.valorAlIva ?? 0m)
                - notasCredCompras.Where(a => a.casilla == "510").Sum(b => b.valorIva ?? 0m), 2);
            decimal c521 = decimal.Round(
                compras.Where(a => a.casilla == "501").Sum(b => b.valorAlIva ?? 0m)
                - notasCredCompras.Where(a => a.casilla == "511").Sum(b => b.valorIva ?? 0m), 2);
            decimal c523 = decimal.Round(
                compras.Where(a => a.casilla == "503").Sum(b => b.valorAlIva ?? 0m)
                - notasCredCompras.Where(a => a.casilla == "513").Sum(b => b.valorIva ?? 0m), 2);
            decimal c525 = decimal.Round(
                compras.Where(a => a.casilla == "505").Sum(b => b.valorAlIva ?? 0m)
                - notasCredCompras.Where(a => a.casilla == "515").Sum(b => b.valorIva ?? 0m), 2);
            decimal c534 = decimal.Round(
                compras.Where(a => a.casilla == "530").Sum(b => b.valorAlIva ?? 0m)
                - notasCredCompras.Where(a => a.casilla == "533").Sum(b => b.valorIva ?? 0m), 2);
            decimal c540 = compras.Where(a => a.casilla == "540").Sum(b => b.@base ?? 0m);
            decimal c550 = c540 - notasCredVentas.Where(a => a.casilla == "550").Sum(b => b.@base ?? 0m);
            decimal c560 = decimal.Round(c550 * 0.05m / 100m, 2);

            decimal c411 = SumaCasillaNeta(ingresos, notasCredVentas, "401", "411");
            decimal c412 = SumaCasillaNeta(ingresos, notasCredVentas, "402", "412");
            decimal c420 = SumaCasillaNeta(ingresos, notasCredVentas, "410", "420");
            decimal c435 = SumaCasillaNeta(ingresos, notasCredVentas, "425", "435");
            decimal c413 = SumaCasillaNeta(ingresos, notasCredVentas, "403", "413");
            decimal c414 = SumaCasillaNeta(ingresos, notasCredVentas, "404", "414");
            decimal c415 = SumaCasillaNeta(ingresos, notasCredVentas, "405", "415");
            decimal c416 = SumaCasillaNeta(ingresos, notasCredVentas, "406", "416");
            decimal c417 = SumaCasillaNeta(ingresos, notasCredVentas, "407", "417");
            decimal c418 = SumaCasillaNeta(ingresos, notasCredVentas, "408", "418");

            decimal suma1 = c411 + c412 + c420 + c435 + c415 + c416 + c418;
            decimal c419 = suma1 + c413 + c414 + c417;
            if (c419 == 0m)
                return 0m;

            decimal c563 = decimal.Round(suma1 / c419, 2);
            decimal suma3 = c520 + c521 + c534 + c560 + c523 + c525;
            decimal c564 = decimal.Round(suma3 * c563, 2);
            return c564 < 0m ? 0m : c564;
        }

        private static decimal SumaCasillaNeta(
            List<Datos.GTINGRESOS> ingresos,
            List<Datos.GTNOTASCREDITO> notasCred,
            string casillaIng,
            string casillaNc)
        {
            return ingresos.Where(a => a.casilla == casillaIng).Sum(b => b.@base ?? 0m)
                 - notasCred.Where(a => a.casilla == casillaNc).Sum(b => b.@base ?? 0m);
        }

        private static void ObtenerCreditoTributarioAnterior(
            Datos.DB_9AE444_facturacionAvEntities db,
            Datos.GTINICIAL ini,
            int idCliente,
            int mes,
            int anio,
            out decimal c605,
            out decimal c606)
        {
            c605 = 0m;
            c606 = 0m;

            try
            {
                int mesAnt;
                int anioAnt;

                if (mes >= 13)
                {
                    mesAnt = 0;
                    anioAnt = mes == 13 ? anio - 1 : anio;
                }
                else
                {
                    DateTime fecAnt = new DateTime(anio, mes, 1).AddMonths(-1);
                    mesAnt = fecAnt.Month;
                    anioAnt = fecAnt.Year;
                }

                var decAnt = db.GTDECLARACIONIVA.AsNoTracking()
                    .FirstOrDefault(a => a.mes == mesAnt && a.anio == anioAnt && a.idCliente == idCliente);

                if (decAnt != null)
                {
                    c605 = decAnt.c615 ?? 0m;
                    c606 = decAnt.c617 ?? 0m;
                    return;
                }
            }
            catch
            {
                // Fallback a los saldos iniciales registrados en GTINICIAL
            }

            c605 = ini.ctCompras ?? 0m;
            c606 = (ini.c485Credito ?? 0m) != 0m ? (ini.c485Credito ?? 0m) : (ini.ctRetencion ?? 0m);
        }

        private static string ResolverDescripcionPeriodo(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTINICIAL ini, int mes)
        {
            if (mes == 13)
                return "PRIMER SEMESTRE";
            if (mes == 14)
                return "SEGUNDO SEMESTRE";
            if (!string.IsNullOrWhiteSpace(ini.desdeMes))
                return ini.desdeMes.Trim();

            var periodo = db.GTPERIODICIDADTIPO.AsNoTracking().FirstOrDefault(p => p.idPeriodoTipo == mes);
            return periodo != null ? (periodo.descripcion ?? string.Empty) : string.Empty;
        }

        private static void ObtenerRangoFechas(int anio, int mes, out DateTime fecInicial, out DateTime fecFinal)
        {
            if (anio <= 0)
            {
                fecInicial = DateTime.MinValue;
                fecFinal = DateTime.MaxValue;
                return;
            }

            if (mes == 13)
            {
                fecInicial = new DateTime(anio, 1, 1, 0, 0, 0);
                fecFinal = new DateTime(anio, 6, 30, 23, 59, 59);
            }
            else if (mes == 14)
            {
                fecInicial = new DateTime(anio, 7, 1, 0, 0, 0);
                fecFinal = new DateTime(anio, 12, 31, 23, 59, 59);
            }
            else if (mes >= 1 && mes <= 12)
            {
                fecInicial = new DateTime(anio, mes, 1, 0, 0, 0);
                fecFinal = new DateTime(anio, mes, DateTime.DaysInMonth(anio, mes), 23, 59, 59);
            }
            else
            {
                fecInicial = new DateTime(anio, 1, 1, 0, 0, 0);
                fecFinal = new DateTime(anio, 12, 31, 23, 59, 59);
            }
        }

        private static string FormatearMonto(decimal valor)
        {
            return valor.ToString("N2", CultureInfo.InvariantCulture);
        }

        private void LimpiarCampos()
        {
            txtTipo.Text = string.Empty;
            txtPeriodo.Text = string.Empty;
            txtAnio.Text = string.Empty;
            txtNombre.Text = string.Empty;

            string cero = FormatearMonto(0m);
            txtVentasBase15.Text = cero;
            txtVentasIva15.Text = cero;
            txtVentasRetenciones15.Text = cero;
            txtVentasBase0.Text = cero;
            txtVentasIva0.Text = cero;
            txtVentasRetenciones0.Text = cero;

            txtComprasBase15.Text = cero;
            txtComprasIva15.Text = cero;
            txtComprasBase8.Text = cero;
            txtComprasIva8.Text = cero;
            txtComprasBase5.Text = cero;
            txtComprasIva5.Text = cero;
            txtComprasBase0.Text = cero;
            txtComprasIva0.Text = cero;

            txtConsolidadoIvaVentas.Text = cero;
            txtConsolidadoIvaCompras.Text = cero;
            txtConsolidadoRetenciones.Text = cero;
            txtConsolidadoCreditoTributario.Text = cero;

            txtImpuestoAPagar.Text = cero;
            txtCreditoTributarioFinal.Text = cero;
        }
    }
}