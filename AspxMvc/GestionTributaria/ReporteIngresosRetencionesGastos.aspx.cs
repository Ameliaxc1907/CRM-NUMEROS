using OfficeOpenXml;
using OfficeOpenXml.Style;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class ReporteIngresosRetencionesGastos : System.Web.UI.Page
    {
        private readonly Clases.valida v = new Clases.valida();

        private sealed class IngresoGridRow
        {
            public string Mes { get; set; }
            public string Actividad { get; set; }
            public string NumFactura { get; set; }
            public string RazonSocial { get; set; }
            public string Concepto { get; set; }
            public decimal Ventas401 { get; set; }
            public decimal Ventas403 { get; set; }
            public decimal Exportaciones408 { get; set; }
            public decimal Ingresos434 { get; set; }
        }

        private sealed class RetencionGridRow
        {
            public string Mes { get; set; }
            public string Actividad { get; set; }
            public string NumRetencion { get; set; }
            public string NumAutorizacion { get; set; }
            public DateTime? FechaEmision { get; set; }
            public string RucAgente { get; set; }
            public decimal BaseRenta { get; set; }
            public decimal PorcRenta { get; set; }
            public decimal ValorRenta { get; set; }
            public decimal BaseIva { get; set; }
            public decimal PorcIva { get; set; }
            public decimal ValorIva { get; set; }
        }

        private sealed class GastoGridRow
        {
            public string Mes { get; set; }
            public string Actividad { get; set; }
            public string NumFactura { get; set; }
            public string RazonSocial { get; set; }
            public string Concepto { get; set; }
            public decimal Adq500 { get; set; }
            public decimal Adq530 { get; set; }
            public decimal Adq540 { get; set; }
            public decimal Adq502 { get; set; }
            public decimal Adq507 { get; set; }
            public decimal Adq508 { get; set; }
            public decimal Pagos535 { get; set; }
        }

        private sealed class ReporteCompletoDto
        {
            public string NombreCliente { get; set; }
            public string PeriodoDescripcion { get; set; }
            public string Anio { get; set; }
            public List<IngresoGridRow> Ingresos { get; set; }
            public List<RetencionGridRow> Retenciones { get; set; }
            public List<GastoGridRow> Gastos { get; set; }
        }

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            rdgIngresos.NeedDataSource += rdgIngresos_NeedDataSource;
            rdgRetenciones.NeedDataSource += rdgRetenciones_NeedDataSource;
            rdgGastos.NeedDataSource += rdgGastos_NeedDataSource;
            btnExportar.Click += btnExportar_Click;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();

            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            btnImprimir.OnClientClick = "window.print(); return false;";

            if (!IsPostBack)
            {
                int idMov = ResolverIdMovimiento();
                ViewState["IdMovimientoActivo"] = idMov;
                CargarReporte(idMov);
            }
        }

        protected void rdgIngresos_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            var data = ObtenerDatosReporte(ObtenerIdMovimientoActual());
            rdgIngresos.DataSource = data.Ingresos;
            lblTotalIngresos.Text = FormatearTotal(data.Ingresos.Count);
        }

        protected void rdgRetenciones_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            var data = ObtenerDatosReporte(ObtenerIdMovimientoActual());
            rdgRetenciones.DataSource = data.Retenciones;
            lblTotalRetenciones.Text = FormatearTotal(data.Retenciones.Count);
        }

        protected void rdgGastos_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            var data = ObtenerDatosReporte(ObtenerIdMovimientoActual());
            rdgGastos.DataSource = data.Gastos;
            lblTotalGastos.Text = FormatearTotal(data.Gastos.Count);
        }

        protected void btnExportar_Click(object sender, EventArgs e)
        {
            var data = ObtenerDatosReporte(ObtenerIdMovimientoActual());

            using (var package = new ExcelPackage())
            {
                var wsIng = package.Workbook.Worksheets.Add("Ingresos");
                EscribirHojaIngresos(wsIng, data.Ingresos);

                var wsRet = package.Workbook.Worksheets.Add("Retenciones");
                EscribirHojaRetenciones(wsRet, data.Retenciones);

                var wsGas = package.Workbook.Worksheets.Add("Gastos");
                EscribirHojaGastos(wsGas, data.Gastos);

                string nombreArchivo = string.Format("Reporte_IRG_{0}_{1}.xlsx", data.Anio, DateTime.Now.ToString("yyyyMMdd_HHmm"));
                Response.Clear();
                Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                Response.AddHeader("content-disposition", "attachment; filename=" + nombreArchivo);
                Response.BinaryWrite(package.GetAsByteArray());
                Response.Flush();
                Response.End();
            }
        }

        private void CargarReporte(int idMov)
        {
            var data = ObtenerDatosReporte(idMov);

            lblCliente.Text = data.NombreCliente;
            lblMes.Text = data.PeriodoDescripcion;
            lblAnio.Text = data.Anio;

            rdgIngresos.DataSource = data.Ingresos;
            rdgIngresos.DataBind();
            lblTotalIngresos.Text = FormatearTotal(data.Ingresos.Count);

            rdgRetenciones.DataSource = data.Retenciones;
            rdgRetenciones.DataBind();
            lblTotalRetenciones.Text = FormatearTotal(data.Retenciones.Count);

            rdgGastos.DataSource = data.Gastos;
            rdgGastos.DataBind();
            lblTotalGastos.Text = FormatearTotal(data.Gastos.Count);
        }

        private int ResolverIdMovimiento()
        {
            string raw = Request.QueryString["idMov"];
            if (string.IsNullOrWhiteSpace(raw) && Session["idMovimiento"] != null)
                raw = Session["idMovimiento"].ToString();
            return v.validaNumInt(raw);
        }

        private int ObtenerIdMovimientoActual()
        {
            int fromQsOrSession = ResolverIdMovimiento();
            if (fromQsOrSession > 0)
                return fromQsOrSession;

            return ViewState["IdMovimientoActivo"] != null
                ? v.validaNumInt(ViewState["IdMovimientoActivo"].ToString())
                : 0;
        }

        private ReporteCompletoDto ObtenerDatosReporte(int idMov)
        {
            var result = new ReporteCompletoDto
            {
                NombreCliente = "-",
                PeriodoDescripcion = "-",
                Anio = "-",
                Ingresos = new List<IngresoGridRow>(),
                Retenciones = new List<RetencionGridRow>(),
                Gastos = new List<GastoGridRow>()
            };

            if (idMov <= 0)
                return result;

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var ini = db.GTINICIAL.AsNoTracking().SingleOrDefault(a => a.sec == idMov);
                if (ini == null)
                    return result;

                int idCliente = ini.idCli ?? 0;
                int mes = ini.desdeMesNum ?? 0;
                int anio = ini.anio ?? 0;
                bool esSemestral = mes >= 13;

                var cliente = db.CLIENTES.AsNoTracking().SingleOrDefault(a => a.codCliente == idCliente);
                var mesesDic = db.GTPERIODICIDADTIPO.AsNoTracking()
                    .GroupBy(m => m.idPeriodoTipo)
                    .ToDictionary(g => g.Key, g => g.First().descripcion ?? string.Empty);

                var actividadesDic = db.GTACTIVIDADESPARAM.AsNoTracking()
                    .GroupBy(a => a.idActividad)
                    .ToDictionary(g => g.Key, g => g.First().descripcion ?? string.Empty);

                string periodoDesc = ResolverDescripcionPeriodo(ini, mes, mesesDic);
                result.NombreCliente = cliente != null ? (cliente.nombreRazonSocial ?? "-") : "-";
                result.PeriodoDescripcion = string.IsNullOrEmpty(periodoDesc) ? "-" : periodoDesc;
                result.Anio = anio > 0 ? anio.ToString(CultureInfo.InvariantCulture) : "-";

                DateTime fecInicial;
                DateTime fecFinal;
                ObtenerRangoFechas(anio, mes, out fecInicial, out fecFinal);

                var ingresosDb = (esSemestral && anio > 0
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
                    .OrderBy(a => a.fechaEmision)
                    .ThenBy(a => a.sec)
                    .ToList();

                var ncIngDb = (esSemestral && anio > 0
                    ? db.GTNOTASCREDITO.AsNoTracking().Where(a =>
                        a.estado == true &&
                        ((a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCliente) || a.idMovimiento == idMov))
                    : db.GTNOTASCREDITO.AsNoTracking().Where(a =>
                        a.idMovimiento == idMov &&
                        a.estado == true))
                    .OrderBy(a => a.fechaEmision)
                    .ThenBy(a => a.sec)
                    .ToList();

                var retencionesDb = (esSemestral && anio > 0
                    ? db.GTINGRESORETE.AsNoTracking().Where(a =>
                        a.estado == true &&
                        ((a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCliente) || a.idMovimiento == idMov))
                    : db.GTINGRESORETE.AsNoTracking().Where(a =>
                        a.idMovimiento == idMov &&
                        a.estado == true))
                    .OrderBy(a => a.fechaEmision)
                    .ThenBy(a => a.sec)
                    .ToList();

                var comprasDb = (esSemestral && anio > 0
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
                    .OrderBy(a => a.fechaEmision)
                    .ThenBy(a => a.sec)
                    .ToList();

                var ncComprasDb = (esSemestral && anio > 0
                    ? db.GTNOTASCREDITOCOMPRAS.AsNoTracking().Where(a =>
                        a.estado == true &&
                        ((a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCliente) || a.idMovimiento == idMov))
                    : db.GTNOTASCREDITOCOMPRAS.AsNoTracking().Where(a =>
                        a.idMovimiento == idMov &&
                        a.estado == true))
                    .OrderBy(a => a.fechaEmision)
                    .ThenBy(a => a.sec)
                    .ToList();

                // Índice auxiliar de ingresos para resolver actividad en retenciones vinculadas
                var actividadPorFactura = ingresosDb
                    .GroupBy(i => i.sec)
                    .ToDictionary(g => g.Key, g => g.First().tipoFacturacion);

                // 1. Ingresos + Notas de Crédito
                foreach (var item in ingresosDb)
                {
                    var row = CrearIngresoRow(
                        ObtenerNombreMes(item.fechaEmision, mesesDic, periodoDesc),
                        ResolverActividad(item.tipoFacturacion, actividadesDic),
                        FormatearComprobante(item.serie, item.numFactura),
                        item.razonSocial,
                        item.concepto,
                        item.casilla,
                        item.@base ?? 0m,
                        item.tarifa,
                        item.valorAlIva);
                    result.Ingresos.Add(row);
                }

                foreach (var nc in ncIngDb)
                {
                    var row = CrearIngresoRow(
                        ObtenerNombreMes(nc.fechaEmision, mesesDic, periodoDesc),
                        ResolverActividad(nc.tipoFacturacion, actividadesDic),
                        "NC " + FormatearComprobante(nc.serie, nc.numNotaCred ?? nc.numFactura),
                        nc.razonSocial,
                        nc.concepto,
                        MapearCasillaNcVenta(nc.casilla),
                        -(nc.@base ?? 0m),
                        nc.tarifa,
                        nc.valorIva);
                    result.Ingresos.Add(row);
                }

                // 2. Retenciones
                foreach (var ret in retencionesDb)
                {
                    int? idAct = null;
                    if (ret.idFactura.HasValue && actividadPorFactura.ContainsKey(ret.idFactura.Value))
                        idAct = actividadPorFactura[ret.idFactura.Value];
                    else if (ret.tipoIngresoAsociado.HasValue && ret.tipoIngresoAsociado.Value > 0)
                        idAct = ret.tipoIngresoAsociado.Value;

                    string actDesc = ResolverActividad(idAct, actividadesDic);
                    if (string.IsNullOrEmpty(actDesc) && !string.IsNullOrEmpty(ret.razonSocial))
                        actDesc = ret.razonSocial;

                    result.Retenciones.Add(new RetencionGridRow
                    {
                        Mes = ObtenerNombreMes(ret.fechaEmision, mesesDic, periodoDesc),
                        Actividad = actDesc,
                        NumRetencion = FormatearNumeroRetencion(ret.serie, ret.numComprobRetencion, ret.numFactura),
                        NumAutorizacion = ret.numAutorizacion ?? string.Empty,
                        FechaEmision = ret.fechaEmision,
                        RucAgente = ret.ruc ?? string.Empty,
                        BaseRenta = ret.baseRet ?? 0m,
                        PorcRenta = ret.porRete ?? 0m,
                        ValorRenta = ret.valorRetRenta ?? 0m,
                        BaseIva = ret.baseIva ?? 0m,
                        PorcIva = ret.porRetIva ?? 0m,
                        ValorIva = ret.valorRetIva ?? 0m
                    });
                }

                // 3. Gastos / Compras + Notas de Crédito Compras
                foreach (var comp in comprasDb)
                {
                    result.Gastos.Add(CrearGastoRow(
                        ObtenerNombreMes(comp.fechaEmision, mesesDic, periodoDesc),
                        ResolverActividad(comp.tipoFacturacion, actividadesDic),
                        FormatearComprobante(comp.serie, comp.numFactura),
                        comp.razonSocial,
                        comp.concepto,
                        comp.casilla,
                        comp.@base ?? 0m,
                        comp.tarifa,
                        comp.valorAlIva));
                }

                foreach (var ncComp in ncComprasDb)
                {
                    result.Gastos.Add(CrearGastoRow(
                        ObtenerNombreMes(ncComp.fechaEmision, mesesDic, periodoDesc),
                        ResolverActividad(ncComp.tipoFacturacion, actividadesDic),
                        "NC " + FormatearComprobante(ncComp.serie, ncComp.numNotaCred ?? ncComp.numFactura),
                        ncComp.razonSocial,
                        ncComp.concepto,
                        MapearCasillaNcCompra(ncComp.casilla),
                        -(ncComp.@base ?? 0m),
                        ncComp.tarifa,
                        ncComp.valorIva));
                }
            }

            return result;
        }

        private static IngresoGridRow CrearIngresoRow(
            string mes,
            string actividad,
            string numFactura,
            string razonSocial,
            string concepto,
            string casilla,
            decimal montoBase,
            int? tarifa,
            decimal? valorIva)
        {
            var row = new IngresoGridRow
            {
                Mes = mes,
                Actividad = actividad,
                NumFactura = numFactura,
                RazonSocial = razonSocial ?? string.Empty,
                Concepto = concepto ?? string.Empty
            };

            string c = (casilla ?? string.Empty).Trim();
            switch (c)
            {
                case "401":
                case "402":
                case "410":
                case "425":
                    row.Ventas401 = montoBase;
                    break;
                case "403":
                case "404":
                case "405":
                case "406":
                case "407":
                case "431":
                    row.Ventas403 = montoBase;
                    break;
                case "408":
                    row.Exportaciones408 = montoBase;
                    break;
                case "434":
                    row.Ingresos434 = montoBase;
                    break;
                default:
                    if ((tarifa ?? 0) != 0 || (valorIva ?? 0m) != 0m)
                        row.Ventas401 = montoBase;
                    else
                        row.Ventas403 = montoBase;
                    break;
            }

            return row;
        }

        private static GastoGridRow CrearGastoRow(
            string mes,
            string actividad,
            string numFactura,
            string razonSocial,
            string concepto,
            string casilla,
            decimal montoBase,
            int? tarifa,
            decimal? valorIva)
        {
            var row = new GastoGridRow
            {
                Mes = mes,
                Actividad = actividad,
                NumFactura = numFactura,
                RazonSocial = razonSocial ?? string.Empty,
                Concepto = concepto ?? string.Empty
            };

            string c = (casilla ?? string.Empty).Trim();
            switch (c)
            {
                case "500":
                case "501":
                    row.Adq500 = montoBase;
                    break;
                case "530":
                    row.Adq530 = montoBase;
                    break;
                case "540":
                    row.Adq540 = montoBase;
                    break;
                case "502":
                case "503":
                case "505":
                    row.Adq502 = montoBase;
                    break;
                case "507":
                case "504":
                case "517":
                    row.Adq507 = montoBase;
                    break;
                case "508":
                case "531":
                case "532":
                    row.Adq508 = montoBase;
                    break;
                case "535":
                    row.Pagos535 = montoBase;
                    break;
                default:
                    if ((tarifa ?? 0) != 0 || (valorIva ?? 0m) != 0m)
                        row.Adq500 = montoBase;
                    else
                        row.Adq507 = montoBase;
                    break;
            }

            return row;
        }

        private static string MapearCasillaNcVenta(string casillaNc)
        {
            switch ((casillaNc ?? string.Empty).Trim())
            {
                case "411": return "401";
                case "412": return "402";
                case "420": return "410";
                case "435": return "425";
                case "413": return "403";
                case "414": return "404";
                case "415": return "405";
                case "416": return "406";
                case "417": return "407";
                case "418": return "408";
                case "441": return "431";
                case "444": return "434";
                default: return casillaNc;
            }
        }

        private static string MapearCasillaNcCompra(string casillaNc)
        {
            switch ((casillaNc ?? string.Empty).Trim())
            {
                case "510": return "500";
                case "511": return "501";
                case "512": return "502";
                case "513": return "503";
                case "514": return "504";
                case "515": return "505";
                case "517": return "507";
                case "533": return "530";
                case "550": return "540";
                default: return casillaNc;
            }
        }

        private static string ResolverDescripcionPeriodo(Datos.GTINICIAL ini, int mes, Dictionary<int, string> mesesDic)
        {
            if (mes == 13)
                return "PRIMER SEMESTRE";
            if (mes == 14)
                return "SEGUNDO SEMESTRE";
            if (!string.IsNullOrWhiteSpace(ini.desdeMes))
                return ini.desdeMes.Trim();
            return mesesDic.ContainsKey(mes) ? mesesDic[mes] : string.Empty;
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

        private static string ObtenerNombreMes(DateTime? fecha, Dictionary<int, string> mesesDic, string fallbackPeriodo)
        {
            if (fecha.HasValue)
            {
                if (mesesDic.ContainsKey(fecha.Value.Month))
                    return mesesDic[fecha.Value.Month];

                return new CultureInfo("es-ES").DateTimeFormat.GetMonthName(fecha.Value.Month).ToUpperInvariant();
            }

            return fallbackPeriodo ?? string.Empty;
        }

        private static string ResolverActividad(int? idActividad, Dictionary<int, string> actividadesDic)
        {
            if (idActividad.HasValue && actividadesDic.ContainsKey(idActividad.Value))
                return actividadesDic[idActividad.Value];
            return string.Empty;
        }

        private static string FormatearComprobante(string serie, string numero)
        {
            string s = (serie ?? string.Empty).Trim();
            string n = (numero ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(s))
                return n;
            if (string.IsNullOrEmpty(n) || n.Contains("-"))
                return n;
            return s + "-" + n;
        }

        private static string FormatearNumeroRetencion(string serie, string numComprobRetencion, string numFactura)
        {
            string num = !string.IsNullOrWhiteSpace(numComprobRetencion) ? numComprobRetencion : numFactura;
            return FormatearComprobante(serie, num);
        }

        private static string FormatearTotal(int total)
        {
            return string.Format("Total registros: {0}", total);
        }

        private static void EscribirHojaIngresos(ExcelWorksheet ws, List<IngresoGridRow> rows)
        {
            string[] headers = { "Mes", "Actividad", "Nº Factura", "Razón Social", "Concepto", "Ventas 15% (401)", "Ventas 0% (403)", "Exportaciones (408)", "Otros Ing. (434)" };
            EscribirEncabezados(ws, headers);

            for (int i = 0; i < rows.Count; i++)
            {
                int r = i + 2;
                var x = rows[i];
                ws.Cells[r, 1].Value = x.Mes;
                ws.Cells[r, 2].Value = x.Actividad;
                ws.Cells[r, 3].Value = x.NumFactura;
                ws.Cells[r, 4].Value = x.RazonSocial;
                ws.Cells[r, 5].Value = x.Concepto;
                ws.Cells[r, 6].Value = x.Ventas401;
                ws.Cells[r, 7].Value = x.Ventas403;
                ws.Cells[r, 8].Value = x.Exportaciones408;
                ws.Cells[r, 9].Value = x.Ingresos434;
                ws.Cells[r, 6, r, 9].Style.Numberformat.Format = "#,##0.00";
            }

            if (ws.Dimension != null)
                ws.Cells[ws.Dimension.Address].AutoFitColumns();
        }

        private static void EscribirHojaRetenciones(ExcelWorksheet ws, List<RetencionGridRow> rows)
        {
            string[] headers = { "Mes", "Actividad / Emisor", "Nº Retención", "Nº Autorización", "Fecha Emisión", "RUC Agente", "Base Renta", "% Renta", "Valor Renta", "Base IVA", "% IVA", "Valor IVA" };
            EscribirEncabezados(ws, headers);

            for (int i = 0; i < rows.Count; i++)
            {
                int r = i + 2;
                var x = rows[i];
                ws.Cells[r, 1].Value = x.Mes;
                ws.Cells[r, 2].Value = x.Actividad;
                ws.Cells[r, 3].Value = x.NumRetencion;
                ws.Cells[r, 4].Value = x.NumAutorizacion;
                ws.Cells[r, 5].Value = x.FechaEmision.HasValue ? x.FechaEmision.Value.ToString("dd/MM/yyyy") : string.Empty;
                ws.Cells[r, 6].Value = x.RucAgente;
                ws.Cells[r, 7].Value = x.BaseRenta;
                ws.Cells[r, 8].Value = x.PorcRenta;
                ws.Cells[r, 9].Value = x.ValorRenta;
                ws.Cells[r, 10].Value = x.BaseIva;
                ws.Cells[r, 11].Value = x.PorcIva;
                ws.Cells[r, 12].Value = x.ValorIva;
                ws.Cells[r, 7, r, 12].Style.Numberformat.Format = "#,##0.00";
            }

            if (ws.Dimension != null)
                ws.Cells[ws.Dimension.Address].AutoFitColumns();
        }

        private static void EscribirHojaGastos(ExcelWorksheet ws, List<GastoGridRow> rows)
        {
            string[] headers = { "Mes", "Actividad", "Nº Factura", "Razón Social", "Concepto", "Adq. 15% (500)", "Adq. 15% Otros (530)", "Adq. 5%/8% (540)", "Adq. sin CT (502)", "Adq. 0% (507)", "RISE/NV (508)", "Pagos Reemb. (535)" };
            EscribirEncabezados(ws, headers);

            for (int i = 0; i < rows.Count; i++)
            {
                int r = i + 2;
                var x = rows[i];
                ws.Cells[r, 1].Value = x.Mes;
                ws.Cells[r, 2].Value = x.Actividad;
                ws.Cells[r, 3].Value = x.NumFactura;
                ws.Cells[r, 4].Value = x.RazonSocial;
                ws.Cells[r, 5].Value = x.Concepto;
                ws.Cells[r, 6].Value = x.Adq500;
                ws.Cells[r, 7].Value = x.Adq530;
                ws.Cells[r, 8].Value = x.Adq540;
                ws.Cells[r, 9].Value = x.Adq502;
                ws.Cells[r, 10].Value = x.Adq507;
                ws.Cells[r, 11].Value = x.Adq508;
                ws.Cells[r, 12].Value = x.Pagos535;
                ws.Cells[r, 6, r, 12].Style.Numberformat.Format = "#,##0.00";
            }

            if (ws.Dimension != null)
                ws.Cells[ws.Dimension.Address].AutoFitColumns();
        }

        private static void EscribirEncabezados(ExcelWorksheet ws, string[] headers)
        {
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = ws.Cells[1, i + 1];
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Font.Color.SetColor(Color.White);
                cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                cell.Style.Fill.BackgroundColor.SetColor(ColorTranslator.FromHtml("#0D2538"));
            }
        }
    }
}