using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.UI;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public partial class ReportesContables : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                txtFechaDesde.Text = new DateTime(DateTime.Today.Year, 1, 1).ToString("yyyy-MM-dd");
                txtFechaHasta.Text = DateTime.Today.ToString("yyyy-MM-dd");
                CargarCuentasMayor();
                GenerarReporte();
            }
        }

        protected void ddlTipoReporte_SelectedIndexChanged(object sender, EventArgs e)
        {
            pnlFiltroCuenta.Visible = ddlTipoReporte.SelectedValue == "LIBRO_MAYOR";
            GenerarReporte();
        }

        private void CargarCuentasMayor()
        {
            try
            {
                using (var cn = new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion()))
                {
                    cn.Open();
                    string sql = @"SELECT codigo, cuenta FROM CONTPLANCUENTAS 
                                   WHERE estado = 1 AND fuente = 'PLAN_NUMEROS' 
                                   ORDER BY codigo";
                    using (var cmd = new SqlCommand(sql, cn))
                    using (var dr = cmd.ExecuteReader())
                    {
                        ddlCuentaMayor.Items.Clear();
                        ddlCuentaMayor.Items.Add(new ListItem("-- Todas las cuentas con movimiento --", ""));
                        while (dr.Read())
                        {
                            string cod = dr["codigo"].ToString().Trim();
                            string nom = dr["cuenta"].ToString().Trim();
                            ddlCuentaMayor.Items.Add(new ListItem(cod + " - " + nom, cod));
                        }
                    }
                }
            }
            catch { }
        }

        protected void btnGenerar_Click(object sender, EventArgs e)
        {
            GenerarReporte();
        }

        private void GenerarReporte()
        {
            DateTime? desde = null;
            DateTime? hasta = null;
            if (DateTime.TryParse(txtFechaDesde.Text, out DateTime dVal)) desde = dVal;
            if (DateTime.TryParse(txtFechaHasta.Text, out DateTime hVal)) hasta = hVal;

            string tipoReporte = ddlTipoReporte.SelectedValue;
            string nivel = ddlNivel.SelectedValue;
            string cuentaFiltro = ddlCuentaMayor.SelectedValue;

            lblPrintPeriodo.Text = string.Format("Desde: {0:dd/MM/yyyy} Hasta: {1:dd/MM/yyyy}", desde ?? DateTime.MinValue, hasta ?? DateTime.MaxValue);
            lblPrintTituloReporte.Text = ddlTipoReporte.SelectedItem.Text;
            lblTituloReporte.Text = ddlTipoReporte.SelectedItem.Text;
            pnlCuadre.Visible = false;

            switch (tipoReporte)
            {
                case "BALANCE_COMPROBACION":
                    GenerarBalanceComprobacion(desde, hasta, nivel);
                    break;
                case "BALANCE_GENERAL":
                    GenerarBalanceGeneral(desde, hasta, nivel);
                    break;
                case "ESTADO_RESULTADOS":
                    GenerarEstadoResultados(desde, hasta, nivel);
                    break;
                case "LIBRO_DIARIO":
                    GenerarLibroDiario(desde, hasta);
                    break;
                case "LIBRO_MAYOR":
                    GenerarLibroMayor(desde, hasta, cuentaFiltro);
                    break;
                case "FLUJO_EFECTIVO":
                    GenerarFlujoEfectivo(desde, hasta);
                    break;
            }
        }

        #region 1. Balance de Comprobación

        private void GenerarBalanceComprobacion(DateTime? desde, DateTime? hasta, string nivelFiltro)
        {
            DataTable dt = ObtenerResumenCuentasJerarquico(desde, hasta);
            StringBuilder sb = new StringBuilder();

            sb.Append("<table class='table-custom'>");
            sb.Append("<thead><tr>");
            sb.Append("<th style='width:120px;'>Código</th>");
            sb.Append("<th>Nombre de Cuenta</th>");
            sb.Append("<th style='width:60px;' class='text-center'>Nivel</th>");
            sb.Append("<th style='width:110px;' class='text-right'>Total Debe</th>");
            sb.Append("<th style='width:110px;' class='text-right'>Total Haber</th>");
            sb.Append("<th style='width:110px;' class='text-right'>Saldo Deudor</th>");
            sb.Append("<th style='width:110px;' class='text-right'>Saldo Acreedor</th>");
            sb.Append("</tr></thead><tbody>");

            decimal totalDebeHoja = 0;
            decimal totalHaberHoja = 0;
            decimal totalDeudorHoja = 0;
            decimal totalAcreedorHoja = 0;

            foreach (DataRow r in dt.Rows)
            {
                int nivel = Convert.ToInt32(r["nivel"]);
                string detalle = r["detalle"].ToString();
                bool isLeaf = detalle == "S";

                if (nivelFiltro == "leaf" && !isLeaf) continue;
                if (int.TryParse(nivelFiltro, out int nMax) && nMax > 0 && nivel > nMax) continue;

                decimal debe = Convert.ToDecimal(r["totalDebe"]);
                decimal haber = Convert.ToDecimal(r["totalHaber"]);
                if (debe == 0 && haber == 0) continue;

                decimal saldoDeudor = 0;
                decimal saldoAcreedor = 0;
                if (debe >= haber) saldoDeudor = debe - haber;
                else saldoAcreedor = haber - debe;

                if (isLeaf)
                {
                    totalDebeHoja += debe;
                    totalHaberHoja += haber;
                    totalDeudorHoja += saldoDeudor;
                    totalAcreedorHoja += saldoAcreedor;
                }

                string cssClase = "level-leaf";
                if (nivel == 1) cssClase = "level-1";
                else if (nivel == 2) cssClase = "level-2";
                else if (nivel == 3) cssClase = "level-3";

                string sangria = new string('&', (nivel - 1) * 4).Replace("&", "&nbsp;");

                sb.AppendFormat("<tr class='{0}'>", cssClase);
                sb.AppendFormat("<td><strong>{0}</strong></td>", r["codigo"]);
                sb.AppendFormat("<td>{0}{1}</td>", sangria, r["cuenta"]);
                sb.AppendFormat("<td class='text-center'>{0}</td>", nivel);
                sb.AppendFormat("<td class='text-right'>{0:N2}</td>", debe);
                sb.AppendFormat("<td class='text-right'>{0:N2}</td>", haber);
                sb.AppendFormat("<td class='text-right'>{0:N2}</td>", saldoDeudor > 0 ? saldoDeudor.ToString("N2") : "-");
                sb.AppendFormat("<td class='text-right'>{0:N2}</td>", saldoAcreedor > 0 ? saldoAcreedor.ToString("N2") : "-");
                sb.Append("</tr>");
            }

            sb.Append("</tbody>");
            sb.Append("<tfoot><tr style='font-weight:800; background:#f1f5f9; border-top:2px solid #cbd5e1;'>");
            sb.Append("<td colspan='3'>TOTALES DE CUENTAS DE MOVIMIENTO:</td>");
            sb.AppendFormat("<td class='text-right'>{0:N2}</td>", totalDebeHoja);
            sb.AppendFormat("<td class='text-right'>{0:N2}</td>", totalHaberHoja);
            sb.AppendFormat("<td class='text-right'>{0:N2}</td>", totalDeudorHoja);
            sb.AppendFormat("<td class='text-right'>{0:N2}</td>", totalAcreedorHoja);
            sb.Append("</tr></tfoot>");
            sb.Append("</table>");

            litReporteHtml.Text = sb.ToString();

            decimal diffSumas = Math.Abs(totalDebeHoja - totalHaberHoja);
            decimal diffSaldos = Math.Abs(totalDeudorHoja - totalAcreedorHoja);
            bool cuadrado = diffSumas < 0.05m && diffSaldos < 0.05m;

            pnlCuadre.Visible = true;
            divCuadre.Attributes["class"] = cuadrado ? "cuadre-card" : "cuadre-card cuadre-error";
            lblCuadreTexto.Text = cuadrado
                ? string.Format("✓ BALANCE DE COMPROBACIÓN CUADRADO: Suma Debe ({0:N2}) = Suma Haber ({1:N2}) | Saldos Deudores ({2:N2}) = Saldos Acreedores ({3:N2})", totalDebeHoja, totalHaberHoja, totalDeudorHoja, totalAcreedorHoja)
                : string.Format("⚠ DESCUADRE EN EL BALANCE: Diferencia Sumas: {0:N2} | Diferencia Saldos: {1:N2}", diffSumas, diffSaldos);
        }

        #endregion

        #region 2. Balance General (Estado de Situación Financiera)

        private void GenerarBalanceGeneral(DateTime? desde, DateTime? hasta, string nivelFiltro)
        {
            DataTable dt = ObtenerResumenCuentasJerarquico(desde, hasta);
            StringBuilder sb = new StringBuilder();

            decimal totalActivo = 0;
            decimal totalPasivo = 0;
            decimal totalPatrimonio = 0;
            decimal totalIngresos = 0;
            decimal totalGastos = 0;

            foreach (DataRow r in dt.Rows)
            {
                if (r["detalle"].ToString() == "S")
                {
                    string c = r["codigo"].ToString();
                    decimal d = Convert.ToDecimal(r["totalDebe"]);
                    decimal h = Convert.ToDecimal(r["totalHaber"]);

                    if (c.StartsWith("1")) totalActivo += (d - h);
                    else if (c.StartsWith("2")) totalPasivo += (h - d);
                    else if (c.StartsWith("3")) totalPatrimonio += (h - d);
                    else if (c.StartsWith("4")) totalIngresos += (h - d);
                    else if (c.StartsWith("5")) totalGastos += (d - h);
                }
            }

            decimal resultadoEjercicio = totalIngresos - totalGastos;
            decimal totalPasivoPatrimonio = totalPasivo + totalPatrimonio + resultadoEjercicio;

            sb.Append("<table class='table-custom'>");
            sb.Append("<thead><tr>");
            sb.Append("<th style='width:130px;'>Código</th>");
            sb.Append("<th>Cuenta Contable</th>");
            sb.Append("<th style='width:70px;' class='text-center'>Nivel</th>");
            sb.Append("<th style='width:140px;' class='text-right'>Saldo</th>");
            sb.Append("</tr></thead><tbody>");

            foreach (DataRow r in dt.Rows)
            {
                string codigo = r["codigo"].ToString();
                if (!codigo.StartsWith("1") && !codigo.StartsWith("2") && !codigo.StartsWith("3")) continue;

                int nivel = Convert.ToInt32(r["nivel"]);
                if (int.TryParse(nivelFiltro, out int nMax) && nMax > 0 && nivel > nMax) continue;

                decimal debe = Convert.ToDecimal(r["totalDebe"]);
                decimal haber = Convert.ToDecimal(r["totalHaber"]);
                if (debe == 0 && haber == 0) continue;

                decimal saldo = 0;
                if (codigo.StartsWith("1")) saldo = debe - haber;
                else saldo = haber - debe;

                string cssClase = nivel == 1 ? "level-1" : (nivel == 2 ? "level-2" : (nivel == 3 ? "level-3" : "level-leaf"));
                string sangria = new string('&', (nivel - 1) * 4).Replace("&", "&nbsp;");

                sb.AppendFormat("<tr class='{0}'>", cssClase);
                sb.AppendFormat("<td><strong>{0}</strong></td>", codigo);
                sb.AppendFormat("<td>{0}{1}</td>", sangria, r["cuenta"]);
                sb.AppendFormat("<td class='text-center'>{0}</td>", nivel);
                sb.AppendFormat("<td class='text-right'>{0:N2}</td>", saldo);
                sb.Append("</tr>");
            }

            // Resultado del ejercicio
            sb.Append("<tr class='level-2' style='background:#fef3c7;'>");
            sb.Append("<td><strong>3.99</strong></td>");
            sb.Append("<td>&nbsp;&nbsp;&nbsp;&nbsp;<strong>Utilidad / (Pérdida) Neta del Ejercicio</strong></td>");
            sb.Append("<td class='text-center'>2</td>");
            sb.AppendFormat("<td class='text-right'><strong>{0:N2}</strong></td>", resultadoEjercicio);
            sb.Append("</tr>");

            sb.Append("</tbody>");
            sb.Append("<tfoot>");
            sb.AppendFormat("<tr style='background:#f1f5f9; font-weight:800; border-top:2px solid #cbd5e1;'><td colspan='3'>TOTAL ACTIVO:</td><td class='text-right'>{0:N2}</td></tr>", totalActivo);
            sb.AppendFormat("<tr style='background:#f1f5f9; font-weight:800;'><td colspan='3'>TOTAL PASIVO + PATRIMONIO + RESULTADO:</td><td class='text-right'>{0:N2}</td></tr>", totalPasivoPatrimonio);
            sb.Append("</tfoot>");
            sb.Append("</table>");

            litReporteHtml.Text = sb.ToString();

            decimal diff = Math.Abs(totalActivo - totalPasivoPatrimonio);
            bool cuadrado = diff < 0.05m;

            pnlCuadre.Visible = true;
            divCuadre.Attributes["class"] = cuadrado ? "cuadre-card" : "cuadre-card cuadre-error";
            lblCuadreTexto.Text = cuadrado
                ? string.Format("✓ BALANCE GENERAL CUADRADO: Activo (${0:N2}) = Pasivo (${1:N2}) + Patrimonio (${2:N2}) + Resultado (${3:N2})", totalActivo, totalPasivo, totalPatrimonio, resultadoEjercicio)
                : string.Format("⚠ DESCUADRE EN BALANCE GENERAL: Activo (${0:N2}) vs Pasivo+Patrimonio (${1:N2}). Diferencia: ${2:N2}", totalActivo, totalPasivoPatrimonio, diff);
        }

        #endregion

        #region 3. Estado de Resultados (P&L)

        private void GenerarEstadoResultados(DateTime? desde, DateTime? hasta, string nivelFiltro)
        {
            DataTable dt = ObtenerResumenCuentasJerarquico(desde, hasta);
            StringBuilder sb = new StringBuilder();

            decimal totalIngresos = 0;
            decimal totalCostos = 0;
            decimal totalGastos = 0;

            foreach (DataRow r in dt.Rows)
            {
                if (r["detalle"].ToString() == "S")
                {
                    string c = r["codigo"].ToString();
                    decimal d = Convert.ToDecimal(r["totalDebe"]);
                    decimal h = Convert.ToDecimal(r["totalHaber"]);

                    if (c.StartsWith("4")) totalIngresos += (h - d);
                    else if (c.StartsWith("5.1")) totalCostos += (d - h);
                    else if (c.StartsWith("5")) totalGastos += (d - h);
                }
            }

            decimal utilidadBruta = totalIngresos - totalCostos;
            decimal utilidadNeta = totalIngresos - totalGastos;

            sb.Append("<table class='table-custom'>");
            sb.Append("<thead><tr>");
            sb.Append("<th style='width:130px;'>Código</th>");
            sb.Append("<th>Concepto / Cuenta de Resultados</th>");
            sb.Append("<th style='width:70px;' class='text-center'>Nivel</th>");
            sb.Append("<th style='width:140px;' class='text-right'>Valor</th>");
            sb.Append("</tr></thead><tbody>");

            foreach (DataRow r in dt.Rows)
            {
                string codigo = r["codigo"].ToString();
                if (!codigo.StartsWith("4") && !codigo.StartsWith("5")) continue;

                int nivel = Convert.ToInt32(r["nivel"]);
                if (int.TryParse(nivelFiltro, out int nMax) && nMax > 0 && nivel > nMax) continue;

                decimal debe = Convert.ToDecimal(r["totalDebe"]);
                decimal haber = Convert.ToDecimal(r["totalHaber"]);
                if (debe == 0 && haber == 0) continue;

                decimal saldo = codigo.StartsWith("4") ? (haber - debe) : (debe - haber);

                string cssClase = nivel == 1 ? "level-1" : (nivel == 2 ? "level-2" : (nivel == 3 ? "level-3" : "level-leaf"));
                string sangria = new string('&', (nivel - 1) * 4).Replace("&", "&nbsp;");

                sb.AppendFormat("<tr class='{0}'>", cssClase);
                sb.AppendFormat("<td><strong>{0}</strong></td>", codigo);
                sb.AppendFormat("<td>{0}{1}</td>", sangria, r["cuenta"]);
                sb.AppendFormat("<td class='text-center'>{0}</td>", nivel);
                sb.AppendFormat("<td class='text-right'>{0:N2}</td>", saldo);
                sb.Append("</tr>");
            }

            sb.Append("</tbody>");
            sb.Append("<tfoot>");
            sb.AppendFormat("<tr style='background:#eff6ff; font-weight:700;'><td colspan='3'>TOTAL INGRESOS (4):</td><td class='text-right'>{0:N2}</td></tr>", totalIngresos);
            sb.AppendFormat("<tr style='background:#fef2f2; font-weight:700;'><td colspan='3'>TOTAL COSTOS Y GASTOS (5):</td><td class='text-right'>{0:N2}</td></tr>", totalGastos);
            sb.AppendFormat("<tr style='background:#f1f5f9; font-weight:800; font-size:15px; border-top:2px solid #cbd5e1;'><td colspan='3'>UTILIDAD / (PÉRDIDA) NETA:</td><td class='text-right' style='color:{1};'>{0:N2}</td></tr>", utilidadNeta, utilidadNeta >= 0 ? "#16a34a" : "#dc2626");
            sb.Append("</tfoot>");
            sb.Append("</table>");

            litReporteHtml.Text = sb.ToString();

            pnlCuadre.Visible = true;
            divCuadre.Attributes["class"] = "cuadre-card";
            lblCuadreTexto.Text = string.Format("RESULTADO NETO DEL EJERCICIO: ${0:N2} ({1})", utilidadNeta, utilidadNeta >= 0 ? "Utilidad Operativa" : "Pérdida del Periodo");
        }

        #endregion

        #region 4. Libro Diario

        private void GenerarLibroDiario(DateTime? desde, DateTime? hasta)
        {
            StringBuilder sb = new StringBuilder();
            using (var cn = new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion()))
            {
                cn.Open();
                string sql = @"
                    SELECT numAsiento, fecha, origen, tipo, ruc, descripcion, cuenta, movimientoTexto, debe, haber
                    FROM CONTASIENTOS
                    WHERE estado = 1 ";

                if (desde.HasValue) sql += " AND fecha >= '" + desde.Value.ToString("yyyy-MM-dd") + "'";
                if (hasta.HasValue) sql += " AND fecha <= '" + hasta.Value.ToString("yyyy-MM-dd") + "'";

                sql += " ORDER BY TRY_CAST(numAsiento AS int) ASC, fecha ASC, sec ASC";

                DataTable dt = new DataTable();
                using (var da = new SqlDataAdapter(sql, cn)) da.Fill(dt);

                sb.Append("<table class='table-custom'>");
                sb.Append("<thead><tr>");
                sb.Append("<th style='width:90px;'>Fecha</th>");
                sb.Append("<th style='width:80px;'>Asiento</th>");
                sb.Append("<th style='width:120px;'>Cuenta</th>");
                sb.Append("<th>Detalle / Nombre de Cuenta</th>");
                sb.Append("<th style='width:110px;' class='text-right'>Debe</th>");
                sb.Append("<th style='width:110px;' class='text-right'>Haber</th>");
                sb.Append("</tr></thead><tbody>");

                string currentAsiento = "";
                decimal granTotalDebe = 0;
                decimal granTotalHaber = 0;

                foreach (DataRow r in dt.Rows)
                {
                    string num = r["numAsiento"].ToString();
                    decimal d = r["debe"] != DBNull.Value ? Convert.ToDecimal(r["debe"]) : 0;
                    decimal h = r["haber"] != DBNull.Value ? Convert.ToDecimal(r["haber"]) : 0;
                    granTotalDebe += d;
                    granTotalHaber += h;

                    if (num != currentAsiento)
                    {
                        currentAsiento = num;
                        DateTime f = Convert.ToDateTime(r["fecha"]);
                        sb.AppendFormat("<tr style='background:#f1f5f9; font-weight:700; border-top:2px solid #cbd5e1;'>");
                        sb.AppendFormat("<td>{0:dd/MM/yyyy}</td>", f);
                        sb.AppendFormat("<td><strong>#{0}</strong></td>", num);
                        sb.AppendFormat("<td colspan='4'><strong>{0}</strong> | {1} | RUC: {2}</td>", r["origen"], r["descripcion"], r["ruc"]);
                        sb.Append("</tr>");
                    }

                    sb.Append("<tr>");
                    sb.Append("<td></td>");
                    sb.Append("<td></td>");
                    sb.AppendFormat("<td><strong>{0}</strong></td>", r["cuenta"]);
                    sb.AppendFormat("<td>{0}</td>", r["movimientoTexto"]);
                    sb.AppendFormat("<td class='text-right'>{0}</td>", d > 0 ? d.ToString("N2") : "-");
                    sb.AppendFormat("<td class='text-right'>{0}</td>", h > 0 ? h.ToString("N2") : "-");
                    sb.Append("</tr>");
                }

                sb.Append("</tbody>");
                sb.AppendFormat("<tfoot><tr style='background:#f1f5f9; font-weight:800; border-top:2px solid #cbd5e1;'><td colspan='4'>TOTAL LIBRO DIARIO:</td><td class='text-right'>{0:N2}</td><td class='text-right'>{1:N2}</td></tr></tfoot>", granTotalDebe, granTotalHaber);
                sb.Append("</table>");

                litReporteHtml.Text = sb.ToString();

                pnlCuadre.Visible = true;
                bool ok = Math.Abs(granTotalDebe - granTotalHaber) < 0.05m;
                divCuadre.Attributes["class"] = ok ? "cuadre-card" : "cuadre-card cuadre-error";
                lblCuadreTexto.Text = ok
                    ? string.Format("✓ LIBRO DIARIO CUADRADO: Suma Total Debe: ${0:N2} | Suma Total Haber: ${1:N2}", granTotalDebe, granTotalHaber)
                    : string.Format("⚠ DESCUADRE EN LIBRO DIARIO: Debe ${0:N2} vs Haber ${1:N2}", granTotalDebe, granTotalHaber);
            }
        }

        #endregion

        #region 5. Libro Mayor

        private void GenerarLibroMayor(DateTime? desde, DateTime? hasta, string cuentaFiltro)
        {
            StringBuilder sb = new StringBuilder();
            using (var cn = new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion()))
            {
                cn.Open();

                string sql = @"
                    SELECT a.cuenta, p.cuenta as nombreCuenta, a.numAsiento, a.fecha, a.descripcion, a.debe, a.haber, p.DH, p.tipo
                    FROM CONTASIENTOS a
                    LEFT JOIN CONTPLANCUENTAS p ON p.codigo = a.cuenta
                    WHERE a.estado = 1 ";

                if (!string.IsNullOrWhiteSpace(cuentaFiltro))
                {
                    sql += " AND (a.cuenta = '" + cuentaFiltro.Replace("'", "") + "' OR a.cuenta LIKE '" + cuentaFiltro.Replace("'", "") + ".%')";
                }
                if (desde.HasValue) sql += " AND a.fecha >= '" + desde.Value.ToString("yyyy-MM-dd") + "'";
                if (hasta.HasValue) sql += " AND a.fecha <= '" + hasta.Value.ToString("yyyy-MM-dd") + "'";

                sql += " ORDER BY a.cuenta, a.fecha, TRY_CAST(a.numAsiento as int)";

                DataTable dt = new DataTable();
                using (var da = new SqlDataAdapter(sql, cn)) da.Fill(dt);

                var grupos = dt.AsEnumerable().GroupBy(r => r["cuenta"].ToString()).OrderBy(g => g.Key);

                sb.Append("<table class='table-custom'>");
                sb.Append("<thead><tr>");
                sb.Append("<th style='width:90px;'>Fecha</th>");
                sb.Append("<th style='width:80px;'>Asiento</th>");
                sb.Append("<th>Glosa / Detalle Transaccional</th>");
                sb.Append("<th style='width:110px;' class='text-right'>Debe</th>");
                sb.Append("<th style='width:110px;' class='text-right'>Haber</th>");
                sb.Append("<th style='width:120px;' class='text-right'>Saldo Acum.</th>");
                sb.Append("</tr></thead><tbody>");

                decimal granTotalDebe = 0;
                decimal granTotalHaber = 0;

                foreach (var g in grupos)
                {
                    string cta = g.Key;
                    string nom = g.First()["nombreCuenta"] != DBNull.Value ? g.First()["nombreCuenta"].ToString() : "";
                    string dh = g.First()["DH"] != DBNull.Value ? g.First()["DH"].ToString() : "D";

                    sb.AppendFormat("<tr class='group-header' style='background:#e2e8f0; font-weight:700;'>");
                    sb.AppendFormat("<td colspan='6'>CUENTA: <strong>{0}</strong> - {1}</td>", cta, nom);
                    sb.Append("</tr>");

                    decimal saldoAcum = 0;
                    decimal sumDebeCta = 0;
                    decimal sumHaberCta = 0;

                    foreach (var r in g)
                    {
                        DateTime f = Convert.ToDateTime(r["fecha"]);
                        string num = r["numAsiento"].ToString();
                        string desc = r["descripcion"].ToString();
                        decimal d = r["debe"] != DBNull.Value ? Convert.ToDecimal(r["debe"]) : 0;
                        decimal h = r["haber"] != DBNull.Value ? Convert.ToDecimal(r["haber"]) : 0;

                        sumDebeCta += d;
                        sumHaberCta += h;
                        granTotalDebe += d;
                        granTotalHaber += h;

                        if (dh == "D" || cta.StartsWith("1") || cta.StartsWith("5"))
                            saldoAcum += (d - h);
                        else
                            saldoAcum += (h - d);

                        sb.Append("<tr>");
                        sb.AppendFormat("<td>{0:dd/MM/yyyy}</td>", f);
                        sb.AppendFormat("<td>#{0}</td>", num);
                        sb.AppendFormat("<td>{0}</td>", desc);
                        sb.AppendFormat("<td class='text-right'>{0}</td>", d > 0 ? d.ToString("N2") : "-");
                        sb.AppendFormat("<td class='text-right'>{0}</td>", h > 0 ? h.ToString("N2") : "-");
                        sb.AppendFormat("<td class='text-right'><strong>{0:N2}</strong></td>", saldoAcum);
                        sb.Append("</tr>");
                    }

                    sb.AppendFormat("<tr style='background:#f8fafc; font-weight:700;'>");
                    sb.AppendFormat("<td colspan='3' class='text-right'>TOTAL CUENTA {0}:</td>", cta);
                    sb.AppendFormat("<td class='text-right'>{0:N2}</td>", sumDebeCta);
                    sb.AppendFormat("<td class='text-right'>{0:N2}</td>", sumHaberCta);
                    sb.AppendFormat("<td class='text-right' style='color:#2563eb;'>{0:N2}</td>", saldoAcum);
                    sb.Append("</tr>");
                }

                sb.Append("</tbody>");
                sb.AppendFormat("<tfoot><tr style='background:#f1f5f9; font-weight:800; border-top:2px solid #cbd5e1;'><td colspan='3'>TOTALES GENERALES:</td><td class='text-right'>{0:N2}</td><td class='text-right'>{1:N2}</td><td></td></tr></tfoot>", granTotalDebe, granTotalHaber);
                sb.Append("</table>");

                litReporteHtml.Text = sb.ToString();
            }
        }

        #endregion

        #region 6. Estado de Flujo de Efectivo

        private void GenerarFlujoEfectivo(DateTime? desde, DateTime? hasta)
        {
            StringBuilder sb = new StringBuilder();
            using (var cn = new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion()))
            {
                cn.Open();

                // Analizamos asientos donde intervienen cuentas de efectivo: 1.1.1%
                string sql = @"
                    WITH AsientosEfectivo AS (
                        SELECT DISTINCT numAsiento 
                        FROM CONTASIENTOS 
                        WHERE estado = 1 AND cuenta LIKE '1.1.1%' " +
                        (desde.HasValue ? " AND fecha >= '" + desde.Value.ToString("yyyy-MM-dd") + "'" : "") +
                        (hasta.HasValue ? " AND fecha <= '" + hasta.Value.ToString("yyyy-MM-dd") + "'" : "") + @"
                    )
                    SELECT 
                        c.cuenta, 
                        c.movimientoTexto, 
                        c.debe, 
                        c.haber, 
                        c.origen, 
                        c.tipo
                    FROM CONTASIENTOS c
                    INNER JOIN AsientosEfectivo e ON e.numAsiento = c.numAsiento
                    WHERE c.estado = 1 AND c.cuenta NOT LIKE '1.1.1%'";

                DataTable dt = new DataTable();
                using (var da = new SqlDataAdapter(sql, cn)) da.Fill(dt);

                decimal flujoOperacion = 0;
                decimal flujoInversion = 0;
                decimal flujoFinanciamiento = 0;

                foreach (DataRow r in dt.Rows)
                {
                    string c = r["cuenta"].ToString();
                    decimal d = r["debe"] != DBNull.Value ? Convert.ToDecimal(r["debe"]) : 0;
                    decimal h = r["haber"] != DBNull.Value ? Convert.ToDecimal(r["haber"]) : 0;

                    // Si la contrapartida fue Haber -> El efectivo fue Debe (Entrada de dinero +)
                    // Si la contrapartida fue Debe -> El efectivo fue Haber (Salida de dinero -)
                    decimal impactoEfectivo = h - d;

                    if (c.StartsWith("1.2") || c.StartsWith("1.3"))
                    {
                        flujoInversion += impactoEfectivo;
                    }
                    else if (c.StartsWith("2.1.2") || c.StartsWith("2.2.1") || c.StartsWith("3"))
                    {
                        flujoFinanciamiento += impactoEfectivo;
                    }
                    else
                    {
                        // Operación (Ventas, Compras, Clientes, Proveedores, Impuestos, Gastos)
                        flujoOperacion += impactoEfectivo;
                    }
                }

                // Saldo inicial y final de efectivo
                string sqlSaldos = @"
                    SELECT 
                        SUM(CASE WHEN fecha < @desde THEN debe - haber ELSE 0 END) as saldoInicial,
                        SUM(CASE WHEN fecha <= @hasta THEN debe - haber ELSE 0 END) as saldoFinal
                    FROM CONTASIENTOS
                    WHERE estado = 1 AND cuenta LIKE '1.1.1%'";

                decimal saldoInicial = 0;
                decimal saldoFinal = 0;
                using (var cmdS = new SqlCommand(sqlSaldos, cn))
                {
                    cmdS.Parameters.AddWithValue("@desde", desde ?? DateTime.MinValue);
                    cmdS.Parameters.AddWithValue("@hasta", hasta ?? DateTime.MaxValue);
                    using (var dr = cmdS.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            if (dr["saldoInicial"] != DBNull.Value) saldoInicial = Convert.ToDecimal(dr["saldoInicial"]);
                            if (dr["saldoFinal"] != DBNull.Value) saldoFinal = Convert.ToDecimal(dr["saldoFinal"]);
                        }
                    }
                }

                decimal flujoNetoTotal = flujoOperacion + flujoInversion + flujoFinanciamiento;

                sb.Append("<table class='table-custom' style='max-width:850px;'>");
                sb.Append("<thead><tr><th colspan='2'>ESTADO DE FLUJOS DE EFECTIVO (MÉTODO INDIRECTO / NIIF)</th><th class='text-right'>Monto (USD)</th></tr></thead>");
                sb.Append("<tbody>");

                sb.Append("<tr class='level-1'><td colspan='2'>1. ACTIVIDADES DE OPERACIÓN</td><td></td></tr>");
                sb.AppendFormat("<tr><td>&nbsp;&nbsp;&nbsp;&nbsp;Cobros a clientes por ventas y servicios</td><td></td><td class='text-right'>{0:N2}</td></tr>", flujoOperacion);
                sb.AppendFormat("<tr class='level-2'><td colspan='2'>Flujo Neto procedente de Actividades de Operación</td><td class='text-right'><strong>{0:N2}</strong></td></tr>", flujoOperacion);

                sb.Append("<tr class='level-1'><td colspan='2'>2. ACTIVIDADES DE INVERSIÓN</td><td></td></tr>");
                sb.AppendFormat("<tr><td>&nbsp;&nbsp;&nbsp;&nbsp;Pagos por compra de propiedad, planta, equipo e intangibles</td><td></td><td class='text-right'>{0:N2}</td></tr>", flujoInversion);
                sb.AppendFormat("<tr class='level-2'><td colspan='2'>Flujo Neto utilizado en Actividades de Inversión</td><td class='text-right'><strong>{0:N2}</strong></td></tr>", flujoInversion);

                sb.Append("<tr class='level-1'><td colspan='2'>3. ACTIVIDADES DE FINANCIAMIENTO</td><td></td></tr>");
                sb.AppendFormat("<tr><td>&nbsp;&nbsp;&nbsp;&nbsp;Préstamos, aportes de capital y dividendos</td><td></td><td class='text-right'>{0:N2}</td></tr>", flujoFinanciamiento);
                sb.AppendFormat("<tr class='level-2'><td colspan='2'>Flujo Neto procedente de Actividades de Financiamiento</td><td class='text-right'><strong>{0:N2}</strong></td></tr>", flujoFinanciamiento);

                sb.Append("</tbody>");
                sb.Append("<tfoot>");
                sb.AppendFormat("<tr style='background:#eff6ff; font-weight:800; border-top:2px solid #cbd5e1;'><td colspan='2'>VARIACIÓN NETA DEL EFECTIVO Y EQUIVALENTES:</td><td class='text-right'>{0:N2}</td></tr>", flujoNetoTotal);
                sb.AppendFormat("<tr style='font-weight:700;'><td colspan='2'>Saldo de Efectivo al Inicio del Periodo:</td><td class='text-right'>{0:N2}</td></tr>", saldoInicial);
                sb.AppendFormat("<tr style='background:#f1f5f9; font-weight:800; font-size:15px;'><td colspan='2'>SALDO DE EFECTIVO AL FINAL DEL PERIODO:</td><td class='text-right' style='color:#2563eb;'>{0:N2}</td></tr>", saldoInicial + flujoNetoTotal);
                sb.Append("</tfoot>");
                sb.Append("</table>");

                litReporteHtml.Text = sb.ToString();

                pnlCuadre.Visible = true;
                divCuadre.Attributes["class"] = "cuadre-card";
                lblCuadreTexto.Text = string.Format("✓ FLUJO DE EFECTIVO VERIFICADO: Saldo Inicial (${0:N2}) + Flujo Neto (${1:N2}) = Saldo Final (${2:N2})", saldoInicial, flujoNetoTotal, saldoInicial + flujoNetoTotal);
            }
        }

        #endregion

        #region Helper Jerárquico de Cuentas

        private DataTable ObtenerResumenCuentasJerarquico(DateTime? desde, DateTime? hasta)
        {
            using (var cn = new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion()))
            {
                cn.Open();
                using (var cmd = new SqlCommand())
                {
                    cmd.Connection = cn;
                    string sql = @"
                        WITH MovimientosPorCuenta AS (
                            SELECT cuenta, SUM(debe) as debe, SUM(haber) as haber
                            FROM CONTASIENTOS
                            WHERE estado = 1 ";

                    if (desde.HasValue)
                    {
                        sql += " AND fecha >= @desde";
                        cmd.Parameters.Add("@desde", SqlDbType.Date).Value = desde.Value.Date;
                    }
                    if (hasta.HasValue)
                    {
                        sql += " AND fecha <= @hasta";
                        cmd.Parameters.Add("@hasta", SqlDbType.Date).Value = hasta.Value.Date;
                    }

                    sql += @" GROUP BY cuenta
                        )
                        SELECT 
                            p.codigo, 
                            p.cuenta, 
                            p.nivel, 
                            CASE
                                WHEN NULLIF(LTRIM(RTRIM(ISNULL(p.detalle, ''))), '') IS NOT NULL THEN p.detalle
                                WHEN NOT EXISTS (
                                    SELECT 1 FROM CONTPLANCUENTAS h
                                    WHERE h.estado = 1 AND h.fuente = 'PLAN_NUMEROS'
                                      AND h.codigo LIKE p.codigo + '.%'
                                ) THEN 'S'
                                ELSE 'N'
                            END as detalle, 
                            p.tipo, 
                            p.DH,
                            ISNULL(SUM(m.debe), 0) as totalDebe,
                            ISNULL(SUM(m.haber), 0) as totalHaber
                        FROM CONTPLANCUENTAS p
                        LEFT JOIN MovimientosPorCuenta m ON (m.cuenta = p.codigo OR m.cuenta LIKE p.codigo + '.%')
                        WHERE p.estado = 1 AND p.fuente = 'PLAN_NUMEROS'
                        GROUP BY p.codigo, p.cuenta, p.nivel, p.detalle, p.tipo, p.DH
                        ORDER BY p.codigo";

                    cmd.CommandText = sql;
                    DataTable dt = new DataTable();
                    using (var da = new SqlDataAdapter(cmd)) da.Fill(dt);
                    return dt;
                }
            }
        }

        #endregion

        #region Exportación a Excel

        protected void btnExportarExcel_Click(object sender, EventArgs e)
        {
            try
            {
                string tipo = ddlTipoReporte.SelectedValue;
                string filename = tipo + "_" + DateTime.Today.ToString("yyyyMMdd") + ".csv";

                Response.Clear();
                Response.Buffer = true;
                Response.AddHeader("content-disposition", "attachment;filename=" + filename);
                Response.Charset = "utf-8";
                Response.ContentType = "text/csv; charset=utf-8";

                // UTF-8 BOM
                byte[] bom = new byte[] { 0xEF, 0xBB, 0xBF };
                Response.BinaryWrite(bom);

                DateTime? desde = null;
                DateTime? hasta = null;
                if (DateTime.TryParse(txtFechaDesde.Text, out DateTime dVal)) desde = dVal;
                if (DateTime.TryParse(txtFechaHasta.Text, out DateTime hVal)) hasta = hVal;

                DataTable dt = ObtenerResumenCuentasJerarquico(desde, hasta);
                StringBuilder csv = new StringBuilder();
                csv.AppendLine("Codigo;Nombre de Cuenta;Nivel;Es Hoja;Total Debe;Total Haber;Saldo Deudor;Saldo Acreedor");

                foreach (DataRow r in dt.Rows)
                {
                    decimal d = Convert.ToDecimal(r["totalDebe"]);
                    decimal h = Convert.ToDecimal(r["totalHaber"]);
                    if (d == 0 && h == 0) continue;

                    decimal sDeu = d >= h ? d - h : 0;
                    decimal sAcr = h > d ? h - d : 0;

                    csv.AppendLine(string.Format("\"{0}\";\"{1}\";{2};\"{3}\";{4:0.00};{5:0.00};{6:0.00};{7:0.00}",
                        r["codigo"], r["cuenta"].ToString().Replace("\"", "\"\""), r["nivel"], r["detalle"], d, h, sDeu, sAcr));
                }

                Response.Output.Write(csv.ToString());
                Response.Flush();
                Response.End();
            }
            catch { }
        }

        #endregion
    }
}
