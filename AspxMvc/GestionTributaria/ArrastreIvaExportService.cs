using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Servicio de generación y exportación de entregables del Análisis de Arrastre IVA (Etapa 6).
    /// Genera:
    /// 1. Listado oficial de retenciones SRI (Excel y CSV).
    /// 2. Reporte consolidado integral de las 8 hojas del Análisis de Arrastre.
    /// 3. Carátula y borrador técnico de solicitud de devolución.
    /// </summary>
    public class ArrastreIvaExportService
    {
        private static readonly CultureInfo EcCulture = new CultureInfo("es-EC");

        #region 1. Listado Oficial de Retenciones SRI

        /// <summary>
        /// Genera el archivo Excel del Listado Oficial de Retenciones en Ventas.
        /// Cumple la estructura oficial técnica exigida para soporte de solicitudes de devolución.
        /// Filtra estricta y soberanamente comprobantes APROBADOS y NO CADUCADOS.
        /// Incluye una hoja de control con los comprobantes excluidos y su fundamento legal.
        /// </summary>
        public byte[] GenerarListadoOficialRetencionesExcel(ArrastreConsolidacionDto consolidado, List<ArrastreComprobanteDto> comprobantes)
        {
            if (consolidado == null) throw new ArgumentNullException("consolidado");
            var comps = comprobantes ?? new List<ArrastreComprobanteDto>();

            var aprobadosVigentes = comps
                .Where(c => c.EsAprobado && !c.AlertaCaducidad5Anios && !string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => c.PeriodoFiscalAnio)
                .ThenBy(c => c.PeriodoFiscalMes)
                .ThenBy(c => c.FechaEmisionRetencion)
                .ToList();

            var excluidos = comps
                .Where(c => !c.EsAprobado || c.AlertaCaducidad5Anios || string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase))
                .ToList();

            using (var package = new ExcelPackage())
            {
                // Hoja 1: Retenciones Válidas Aprobadas
                var ws = package.Workbook.Worksheets.Add("Retenciones_Sustento_SRI");
                ws.View.ShowGridLines = true;

                // Títulos institucionales
                ws.Cells["A1:L1"].Merge = true;
                ws.Cells["A1"].Value = "LISTADO OFICIAL DE RETENCIONES EN LA FUENTE DE IVA (SOPORTE DE DEVOLUCIÓN)";
                ws.Cells["A1"].Style.Font.Bold = true;
                ws.Cells["A1"].Style.Font.Size = 13;
                ws.Cells["A1"].Style.Font.Color.SetColor(Color.White);
                ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(14, 102, 135));
                ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                ws.Cells["A2"].Value = "CONTRIBUYENTE:";
                ws.Cells["B2:E2"].Merge = true;
                ws.Cells["B2"].Value = consolidado.RazonSocialContribuyente;
                ws.Cells["F2"].Value = "RUC:";
                ws.Cells["G2:H2"].Merge = true;
                ws.Cells["G2"].Value = consolidado.RucContribuyente;
                ws.Cells["I2"].Value = "PERÍODO:";
                ws.Cells["J2:L2"].Merge = true;
                ws.Cells["J2"].Value = string.Format("{0} a {1}", consolidado.PeriodoDesde, consolidado.PeriodoHasta);

                ws.Cells["A3"].Value = "ORDEN:";
                ws.Cells["B3:E3"].Merge = true;
                ws.Cells["B3"].Value = string.Format("Venta #{0} / Orden #{1}", consolidado.VentaId, consolidado.OrdenId);
                ws.Cells["F3"].Value = "TOTAL RETENIDO:";
                ws.Cells["G3:H3"].Merge = true;
                ws.Cells["G3"].Value = aprobadosVigentes.Sum(c => c.ValorRetenidoTotal);
                ws.Cells["G3"].Style.Numberformat.Format = "$#,##0.00";
                ws.Cells["G3"].Style.Font.Bold = true;
                ws.Cells["I3"].Value = "COMPROBANTES:";
                ws.Cells["J3:L3"].Merge = true;
                ws.Cells["J3"].Value = aprobadosVigentes.Count;

                using (var rngMeta = ws.Cells["A2:L3"])
                {
                    rngMeta.Style.Font.Size = 9;
                    rngMeta.Style.Font.Bold = false;
                }

                // Encabezados de tabla oficial
                string[] headers = new[]
                {
                    "No.", "RUC Agente", "Razón Social Agente", "Tipo Comp.",
                    "Factura Afectada", "No. Retención", "No. Autorización / Clave Acceso",
                    "Fecha Emisión", "Período Fiscal", "Base Imponible",
                    "% Ret.", "Valor Retenido IVA"
                };

                int startRow = 5;
                for (int c = 0; c < headers.Length; c++)
                {
                    var cell = ws.Cells[startRow, c + 1];
                    cell.Value = headers[c];
                    cell.Style.Font.Bold = true;
                    cell.Style.Font.Size = 9;
                    cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    cell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(2, 132, 199));
                    cell.Style.Font.Color.SetColor(Color.White);
                    cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, Color.FromArgb(186, 230, 253));
                    cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                }

                int currRow = startRow + 1;
                for (int i = 0; i < aprobadosVigentes.Count; i++)
                {
                    var item = aprobadosVigentes[i];
                    ws.Cells[currRow, 1].Value = i + 1;
                    ws.Cells[currRow, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[currRow, 2].Value = item.RucEmisor;
                    ws.Cells[currRow, 3].Value = item.RazonSocialEmisor;
                    ws.Cells[currRow, 4].Value = item.TipoComprobanteRetenido ?? "01";
                    ws.Cells[currRow, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[currRow, 5].Value = item.NumeroFacturaFormateado;
                    ws.Cells[currRow, 6].Value = item.NumeroComprobanteRetencionFormateado;
                    ws.Cells[currRow, 7].Value = item.NumeroAutorizacionSRI ?? item.NumeroAutorizacionFisica;
                    ws.Cells[currRow, 8].Value = item.FechaEmisionRetencion.ToString("dd/MM/yyyy");
                    ws.Cells[currRow, 8].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[currRow, 9].Value = string.Format("{0:D2}/{1}", item.PeriodoFiscalMes, item.PeriodoFiscalAnio);
                    ws.Cells[currRow, 9].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[currRow, 10].Value = item.BaseImponible;
                    ws.Cells[currRow, 10].Style.Numberformat.Format = "#,##0.00";
                    ws.Cells[currRow, 11].Value = item.PorcentajeRetencion;
                    ws.Cells[currRow, 11].Style.Numberformat.Format = "0.00\\%";
                    ws.Cells[currRow, 11].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                    ws.Cells[currRow, 12].Value = item.ValorRetenidoTotal;
                    ws.Cells[currRow, 12].Style.Numberformat.Format = "$#,##0.00";

                    using (var rRow = ws.Cells[currRow, 1, currRow, 12])
                    {
                        rRow.Style.Font.Size = 9;
                        rRow.Style.Border.BorderAround(ExcelBorderStyle.Hair, Color.FromArgb(226, 232, 240));
                    }
                    currRow++;
                }

                // Fila de Total
                if (aprobadosVigentes.Count > 0)
                {
                    ws.Cells[currRow, 1, currRow, 9].Merge = true;
                    ws.Cells[currRow, 1].Value = "TOTALES DE RETENCIONES APROBADAS Y VIGENTES:";
                    ws.Cells[currRow, 1].Style.Font.Bold = true;
                    ws.Cells[currRow, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

                    ws.Cells[currRow, 10].Formula = string.Format("SUM(J{0}:J{1})", startRow + 1, currRow - 1);
                    ws.Cells[currRow, 10].Style.Numberformat.Format = "#,##0.00";
                    ws.Cells[currRow, 10].Style.Font.Bold = true;

                    ws.Cells[currRow, 12].Formula = string.Format("SUM(L{0}:L{1})", startRow + 1, currRow - 1);
                    ws.Cells[currRow, 12].Style.Numberformat.Format = "$#,##0.00";
                    ws.Cells[currRow, 12].Style.Font.Bold = true;

                    using (var rTotal = ws.Cells[currRow, 1, currRow, 12])
                    {
                        rTotal.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        rTotal.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(241, 245, 249));
                        rTotal.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                        rTotal.Style.Border.Bottom.Style = ExcelBorderStyle.Double;
                    }
                }

                ws.Cells[ws.Dimension.Address].AutoFitColumns();

                // Hoja 2: Comprobantes Excluidos y Auditoría
                var wsEx = package.Workbook.Worksheets.Add("Comprobantes_Excluidos_Control");
                wsEx.View.ShowGridLines = true;

                wsEx.Cells["A1:H1"].Merge = true;
                wsEx.Cells["A1"].Value = "REGISTRO DE COMPROBANTES EXCLUIDOS DE LA SOLICITUD (ART. 69 LRTI / AUDITORÍA)";
                wsEx.Cells["A1"].Style.Font.Bold = true;
                wsEx.Cells["A1"].Style.Font.Size = 11;
                wsEx.Cells["A1"].Style.Font.Color.SetColor(Color.White);
                wsEx.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                wsEx.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(185, 28, 28));
                wsEx.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                string[] exHeaders = new[]
                {
                    "No.", "RUC Agente", "No. Retención", "Fecha Emisión", "Monto Retenido",
                    "Estado Auditoría", "Estado Caducidad", "Motivo Legal de Exclusión"
                };

                for (int c = 0; c < exHeaders.Length; c++)
                {
                    var cell = wsEx.Cells[3, c + 1];
                    cell.Value = exHeaders[c];
                    cell.Style.Font.Bold = true;
                    cell.Style.Font.Size = 9;
                    cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    cell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(254, 226, 226));
                    cell.Style.Font.Color.SetColor(Color.FromArgb(153, 27, 27));
                    cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, Color.FromArgb(252, 165, 165));
                }

                int exRow = 4;
                for (int i = 0; i < excluidos.Count; i++)
                {
                    var item = excluidos[i];
                    wsEx.Cells[exRow, 1].Value = i + 1;
                    wsEx.Cells[exRow, 2].Value = item.RucEmisor;
                    wsEx.Cells[exRow, 3].Value = item.NumeroComprobanteRetencionFormateado;
                    wsEx.Cells[exRow, 4].Value = item.FechaEmisionRetencion.ToString("dd/MM/yyyy");
                    wsEx.Cells[exRow, 5].Value = item.ValorRetenidoTotal;
                    wsEx.Cells[exRow, 5].Style.Numberformat.Format = "$#,##0.00";
                    wsEx.Cells[exRow, 6].Value = item.EstadoAuditoria ?? "PENDIENTE";
                    wsEx.Cells[exRow, 7].Value = item.EstadoCaducidad ?? "VIGENTE";
                    wsEx.Cells[exRow, 8].Value = !string.IsNullOrEmpty(item.MotivoExclusionElegibilidad)
                        ? item.MotivoExclusionElegibilidad
                        : (item.AlertaCaducidad5Anios ? "Caducado según Art. 69 LRTI (> 5 años)" : "Pendiente de aprobación formal del asesor");

                    using (var r = wsEx.Cells[exRow, 1, exRow, 8])
                    {
                        r.Style.Font.Size = 9;
                        r.Style.Border.BorderAround(ExcelBorderStyle.Hair, Color.FromArgb(226, 232, 240));
                    }
                    exRow++;
                }

                wsEx.Cells[wsEx.Dimension.Address].AutoFitColumns();

                return package.GetAsByteArray();
            }
        }

        /// <summary>
        /// Genera el archivo CSV oficial delimitado por punto y coma (;) con codificación UTF-8 con BOM.
        /// Cumple las directrices técnicas del SRI para anexos magnéticos de retenciones.
        /// </summary>
        public byte[] GenerarListadoOficialRetencionesCsv(ArrastreConsolidacionDto consolidado, List<ArrastreComprobanteDto> comprobantes)
        {
            if (consolidado == null) throw new ArgumentNullException("consolidado");
            var comps = comprobantes ?? new List<ArrastreComprobanteDto>();

            var aprobadosVigentes = comps
                .Where(c => c.EsAprobado && !c.AlertaCaducidad5Anios && !string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => c.PeriodoFiscalAnio)
                .ThenBy(c => c.PeriodoFiscalMes)
                .ThenBy(c => c.FechaEmisionRetencion)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("RUC_AGENTE_RETENCION;RAZON_SOCIAL_AGENTE;TIPO_COMPROBANTE;NUMERO_DOCUMENTO_RETENIDO;NUMERO_AUTORIZACION;ESTABLECIMIENTO_RETENCION;PUNTO_EMISION_RETENCION;SECUENCIAL_RETENCION;FECHA_EMISION;EJERCICIO_FISCAL;BASE_IMPONIBLE;PORCENTAJE_RETENCION;VALOR_RETENIDO_IVA;ESTADO_AUDITORIA");

            foreach (var c in aprobadosVigentes)
            {
                sb.AppendFormat(CultureInfo.InvariantCulture,
                    "{0};{1};{2};{3};{4};{5};{6};{7};{8:dd/MM/yyyy};{9:D2}/{10};{11:F2};{12:F2};{13:F2};{14}\r\n",
                    c.RucEmisor,
                    (c.RazonSocialEmisor ?? "").Replace(";", " ").Trim(),
                    c.TipoComprobanteRetenido ?? "01",
                    c.NumeroFacturaFormateado,
                    c.NumeroAutorizacionSRI ?? c.NumeroAutorizacionFisica,
                    c.EstablecimientoRetencion ?? "001",
                    c.PuntoEmisionRetencion ?? "001",
                    c.SecuencialRetencion ?? "000000001",
                    c.FechaEmisionRetencion,
                    c.PeriodoFiscalMes,
                    c.PeriodoFiscalAnio,
                    c.BaseImponible,
                    c.PorcentajeRetencion,
                    c.ValorRetenidoTotal,
                    c.EstadoAuditoria ?? "APROBADO");
            }

            // Codificar con UTF-8 BOM para compatibilidad con Excel en Windows
            var enc = new UTF8Encoding(true);
            byte[] preamble = enc.GetPreamble();
            byte[] body = enc.GetBytes(sb.ToString());
            byte[] result = new byte[preamble.Length + body.Length];
            Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
            Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);
            return result;
        }

        #endregion

        #region 2. Reporte Consolidado Arrastre 8 Hojas

        /// <summary>
        /// Genera el reporte Excel integral que reúne las 8 hojas del Análisis de Arrastre IVA:
        /// 0. Resumen Ejecutivo y Control del Expediente.
        /// 1. Ingreso (Formulario 104 declarados por período).
        /// 2. Diferencias (Comparativa mensual de casillas clave).
        /// 3. Análisis Aut. (Validación Declarado vs Mayor vs Físico).
        /// 4. Levantamiento (Detalle de retenciones físicas y electrónicas Hoja 4.1).
        /// 5. Resumen (Cadena de arrastre, créditos iniciales y valores recuperables).
        /// 6. Tablas (Evolución secuencial de débitos y créditos).
        /// 7. Cálculo Real (Recálculo tributario y crédito resultante).
        /// 8. Dec. Recalculada (Líneas de la declaración rectificada).
        /// </summary>
        public byte[] GenerarReporteConsolidadoExcel(
            ArrastreConsolidacionDto consolidado,
            List<ArrastrePeriodoDto> periodos,
            List<ArrastreComprobanteDto> comprobantes,
            CalculoCadenaResultado calculo,
            List<ArrastreConciliacionPeriodoDto> conciliaciones)
        {
            if (consolidado == null) throw new ArgumentNullException("consolidado");
            var pers = periodos != null ? periodos.OrderBy(p => p.Anio).ThenBy(p => p.Mes).ToList() : new List<ArrastrePeriodoDto>();
            var comps = comprobantes ?? new List<ArrastreComprobanteDto>();
            var res = calculo != null ? calculo.Resumen : new ArrastreResumenDto();

            using (var package = new ExcelPackage())
            {
                // ==========================================
                // HOJA 0: Consolidado_Expediente
                // ==========================================
                var ws0 = package.Workbook.Worksheets.Add("0_Expediente_Consolidado");
                ws0.View.ShowGridLines = true;

                ws0.Cells["A1:H1"].Merge = true;
                ws0.Cells["A1"].Value = "CRM NÚMEROS — EXPEDIENTE CONSOLIDADO DE ANÁLISIS DE ARRASTRE IVA";
                ws0.Cells["A1"].Style.Font.Bold = true;
                ws0.Cells["A1"].Style.Font.Size = 13;
                ws0.Cells["A1"].Style.Font.Color.SetColor(Color.White);
                ws0.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws0.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(14, 102, 135));
                ws0.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                ws0.Cells["A3"].Value = "Venta / Trámite:";
                ws0.Cells["B3"].Value = consolidado.VentaId;
                ws0.Cells["C3"].Value = "Orden Devolución:";
                ws0.Cells["D3"].Value = consolidado.OrdenId;
                ws0.Cells["E3"].Value = "Servicio Autorizado:";
                ws0.Cells["F3:H3"].Merge = true;
                ws0.Cells["F3"].Value = string.Format("#{0} - {1}", consolidado.ServicioId, consolidado.DescripcionServicio);

                ws0.Cells["A4"].Value = "Contribuyente:";
                ws0.Cells["B4:D4"].Merge = true;
                ws0.Cells["B4"].Value = consolidado.RazonSocialContribuyente;
                ws0.Cells["E4"].Value = "RUC:";
                ws0.Cells["F4:H4"].Merge = true;
                ws0.Cells["F4"].Value = consolidado.RucContribuyente;

                ws0.Cells["A5"].Value = "Tipo Sujeto:";
                ws0.Cells["B5:D5"].Merge = true;
                ws0.Cells["B5"].Value = consolidado.TipoPersona;
                ws0.Cells["E5"].Value = "Obligado Contabilidad:";
                ws0.Cells["F5:H5"].Merge = true;
                ws0.Cells["F5"].Value = consolidado.ObligadoContabilidad ? "SÍ" : "NO";

                ws0.Cells["A6"].Value = "Período Solicitado:";
                ws0.Cells["B6:D6"].Merge = true;
                ws0.Cells["B6"].Value = string.Format("{0} a {1} ({2} meses)", consolidado.PeriodoDesde, consolidado.PeriodoHasta, consolidado.CantidadPeriodos);
                ws0.Cells["E6"].Value = "Estado de Cierre:";
                ws0.Cells["F6:H6"].Merge = true;
                ws0.Cells["F6"].Value = consolidado.EsCerrado ? "CERRADO / REVISADO" : "EN PROCESO DE AUDITORÍA";
                ws0.Cells["F6"].Style.Font.Bold = true;

                using (var rEnc = ws0.Cells["A3:H6"])
                {
                    rEnc.Style.Font.Size = 9;
                    rEnc.Style.Border.BorderAround(ExcelBorderStyle.Thin, Color.FromArgb(203, 213, 225));
                }

                // KPIs Consolidados
                ws0.Cells["A8:H8"].Merge = true;
                ws0.Cells["A8"].Value = "RESUMEN DE RESULTADOS TRIBUTARIOS Y AUDITORÍA DE FONDOS";
                ws0.Cells["A8"].Style.Font.Bold = true;
                ws0.Cells["A8"].Style.Font.Size = 10;
                ws0.Cells["A8"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws0.Cells["A8"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(226, 232, 240));

                ws0.Cells["A9"].Value = "Total Ventas Declaradas:";
                ws0.Cells["B9"].Value = consolidado.TotalVentasDeclaradas;
                ws0.Cells["B9"].Style.Numberformat.Format = "$#,##0.00";
                ws0.Cells["C9"].Value = "Total Compras Declaradas:";
                ws0.Cells["D9"].Value = consolidado.TotalComprasDeclaradas;
                ws0.Cells["D9"].Style.Numberformat.Format = "$#,##0.00";

                ws0.Cells["A10"].Value = "Total Retenciones Declaradas (Casilla 609):";
                ws0.Cells["B10"].Value = consolidado.TotalCasilla609;
                ws0.Cells["B10"].Style.Numberformat.Format = "$#,##0.00";
                ws0.Cells["C10"].Value = "Total Retenciones Aprobadas (Fila 15):";
                ws0.Cells["D10"].Value = consolidado.TotalRetencionesAprobadas;
                ws0.Cells["D10"].Style.Numberformat.Format = "$#,##0.00";

                ws0.Cells["A11"].Value = "Saldo Fondo Adquisiciones Final (615):";
                ws0.Cells["B11"].Value = consolidado.SaldoFinalAdquisiciones615;
                ws0.Cells["B11"].Style.Numberformat.Format = "$#,##0.00";
                ws0.Cells["C11"].Value = "Saldo Fondo Retenciones Final (617):";
                ws0.Cells["D11"].Value = consolidado.SaldoFinalRetenciones617;
                ws0.Cells["D11"].Style.Numberformat.Format = "$#,##0.00";

                ws0.Cells["A12"].Value = "Saldo Total Tributario Auditado (Fin Cadena):";
                ws0.Cells["B12"].Value = consolidado.SaldoFinalAuditado;
                ws0.Cells["B12"].Style.Numberformat.Format = "$#,##0.00";
                ws0.Cells["B12"].Style.Font.Bold = true;

                ws0.Cells["C12"].Value = "Crédito Tributario Elegible Devolución (Art. 69 LRTI):";
                ws0.Cells["D12"].Value = consolidado.CreditoElegibleArt69;
                ws0.Cells["D12"].Style.Numberformat.Format = "$#,##0.00";
                ws0.Cells["D12"].Style.Font.Bold = true;
                ws0.Cells["D12"].Style.Font.Color.SetColor(Color.FromArgb(21, 128, 61));

                // Control y Hash de Cierre
                ws0.Cells["A14:H14"].Merge = true;
                ws0.Cells["A14"].Value = "TRAZABILIDAD Y CONSTANCIA DE CONTROL";
                ws0.Cells["A14"].Style.Font.Bold = true;
                ws0.Cells["A14"].Style.Font.Size = 10;
                ws0.Cells["A14"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws0.Cells["A14"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(226, 232, 240));

                ws0.Cells["A15"].Value = "Estado Validación:";
                ws0.Cells["B15"].Value = consolidado.EstadoValidacionCierre;
                ws0.Cells["C15"].Value = "Hash de Control:";
                ws0.Cells["D15:H15"].Merge = true;
                ws0.Cells["D15"].Value = consolidado.HashControlExpediente;

                ws0.Cells["A16"].Value = "Fecha Emisión Reporte:";
                ws0.Cells["B16"].Value = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
                ws0.Cells["C16"].Value = "Observaciones Cierre:";
                ws0.Cells["D16:H16"].Merge = true;
                ws0.Cells["D16"].Value = !string.IsNullOrEmpty(consolidado.ObservacionesCierre) ? consolidado.ObservacionesCierre : "Expediente generado formalmente desde CRM Números.";

                ws0.Cells[ws0.Dimension.Address].AutoFitColumns();

                // ==========================================
                // HOJA 1: Ingreso
                // ==========================================
                var ws1 = package.Workbook.Worksheets.Add("1_Ingreso");
                ws1.View.ShowGridLines = true;
                LlenarHojaIngreso(ws1, pers);

                // ==========================================
                // HOJA 2: Diferencias
                // ==========================================
                var ws2 = package.Workbook.Worksheets.Add("2_Diferencias");
                ws2.View.ShowGridLines = true;
                LlenarHojaDiferencias(ws2, pers);

                // ==========================================
                // HOJA 3: Analisis_Aut
                // ==========================================
                var ws3 = package.Workbook.Worksheets.Add("3_Analisis_Aut");
                ws3.View.ShowGridLines = true;
                LlenarHojaAnalisisAut(ws3, pers, consolidado.ObligadoContabilidad);

                // ==========================================
                // HOJA 4: Levantamiento (Hoja 4.1 Retenciones)
                // ==========================================
                var ws4 = package.Workbook.Worksheets.Add("4_Levantamiento");
                ws4.View.ShowGridLines = true;
                LlenarHojaLevantamiento(ws4, comps);

                // ==========================================
                // HOJA 5: Resumen
                // ==========================================
                var ws5 = package.Workbook.Worksheets.Add("5_Resumen");
                ws5.View.ShowGridLines = true;
                LlenarHojaResumen(ws5, res, consolidado);

                // ==========================================
                // HOJA 6: Tablas
                // ==========================================
                var ws6 = package.Workbook.Worksheets.Add("6_Tablas");
                ws6.View.ShowGridLines = true;
                LlenarHojaTablas(ws6, pers);

                // ==========================================
                // HOJA 7: Calculo_Real
                // ==========================================
                var ws7 = package.Workbook.Worksheets.Add("7_Calculo_Real");
                ws7.View.ShowGridLines = true;
                LlenarHojaCalculoReal(ws7, pers);

                // ==========================================
                // HOJA 8: Dec_Recalculada
                // ==========================================
                var ws8 = package.Workbook.Worksheets.Add("8_Dec_Recalculada");
                ws8.View.ShowGridLines = true;
                LlenarHojaDecRecalculada(ws8, pers);

                return package.GetAsByteArray();
            }
        }

        #endregion

        #region 3. Borrador Técnico de Solicitud de Devolución

        /// <summary>
        /// Genera el borrador técnico interno de la solicitud de devolución.
        /// Reúne los datos requeridos para sustentar el reclamo formal de pago en exceso o crédito tributario:
        /// - Identificación formal del contribuyente.
        /// - Período fiscal del reclamo.
        /// - Valores declarados vs valores auditados.
        /// - Desglose de retenciones elegibles aprobadas.
        /// - Constancia explícita de "BORRADOR INTERNO - PARA REVISIÓN DEL ASESOR".
        /// </summary>
        public byte[] GenerarBorradorSolicitudExcel(ArrastreConsolidacionDto consolidado, List<ArrastreComprobanteDto> comprobantesElegibles)
        {
            if (consolidado == null) throw new ArgumentNullException("consolidado");
            var elegibles = comprobantesElegibles ?? new List<ArrastreComprobanteDto>();

            using (var package = new ExcelPackage())
            {
                var ws = package.Workbook.Worksheets.Add("Borrador_Solicitud_Devolucion");
                ws.View.ShowGridLines = true;

                ws.Cells["A1:H1"].Merge = true;
                ws.Cells["A1"].Value = "SOLICITUD DE DEVOLUCIÓN DE RETENCIONES EN LA FUENTE DE IVA (BORRADOR INTERNO)";
                ws.Cells["A1"].Style.Font.Bold = true;
                ws.Cells["A1"].Style.Font.Size = 12;
                ws.Cells["A1"].Style.Font.Color.SetColor(Color.White);
                ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(15, 118, 110));
                ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                ws.Cells["A2:H2"].Merge = true;
                ws.Cells["A2"].Value = "DOCUMENTO DE REVISIÓN PREVIA DEL ASESOR — NO CONSTITUYE PRESENTACIÓN ANTE EL SRI";
                ws.Cells["A2"].Style.Font.Italic = true;
                ws.Cells["A2"].Style.Font.Size = 8;
                ws.Cells["A2"].Style.Font.Color.SetColor(Color.FromArgb(180, 83, 9));
                ws.Cells["A2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                // Datos de Carátula
                ws.Cells["A4"].Value = "RUC Contribuyente:";
                ws.Cells["B4:D4"].Merge = true;
                ws.Cells["B4"].Value = consolidado.RucContribuyente;

                ws.Cells["A5"].Value = "Razón Social / Nombre:";
                ws.Cells["B5:D5"].Merge = true;
                ws.Cells["B5"].Value = consolidado.RazonSocialContribuyente;

                ws.Cells["A6"].Value = "Tipo de Sujeto:";
                ws.Cells["B6:D6"].Merge = true;
                ws.Cells["B6"].Value = consolidado.TipoPersona;

                ws.Cells["A7"].Value = "Período Solicitado:";
                ws.Cells["B7:D7"].Merge = true;
                ws.Cells["B7"].Value = string.Format("{0} a {1}", consolidado.PeriodoDesde, consolidado.PeriodoHasta);

                ws.Cells["E4"].Value = "Orden CRM:";
                ws.Cells["F4"].Value = consolidado.OrdenId;
                ws.Cells["E5"].Value = "Servicio:";
                ws.Cells["F5:H5"].Merge = true;
                ws.Cells["F5"].Value = consolidado.DescripcionServicio;

                ws.Cells["E6"].Value = "Monto Total Reclamado:";
                ws.Cells["F6:H6"].Merge = true;
                ws.Cells["F6"].Value = consolidado.CreditoElegibleArt69;
                ws.Cells["F6"].Style.Numberformat.Format = "$#,##0.00";
                ws.Cells["F6"].Style.Font.Bold = true;
                ws.Cells["F6"].Style.Font.Color.SetColor(Color.FromArgb(21, 128, 61));

                ws.Cells["E7"].Value = "Comprobantes Elegibles:";
                ws.Cells["F7:H7"].Merge = true;
                ws.Cells["F7"].Value = elegibles.Count;

                using (var r = ws.Cells["A4:H7"])
                {
                    r.Style.Font.Size = 9;
                    r.Style.Border.BorderAround(ExcelBorderStyle.Thin, Color.FromArgb(203, 213, 225));
                }

                // Detalle de comprobantes elegibles de soporte
                ws.Cells["A9:H9"].Merge = true;
                ws.Cells["A9"].Value = "DETALLE DE RETENCIONES ELEGIBLES PARA EL RECLAMO FORMAL (ART. 69 LRTI)";
                ws.Cells["A9"].Style.Font.Bold = true;
                ws.Cells["A9"].Style.Font.Size = 9;
                ws.Cells["A9"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells["A9"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(241, 245, 249));

                string[] titulos = new[]
                {
                    "No.", "RUC Agente", "Razón Social", "No. Retención",
                    "Fecha Emisión", "Período Fiscal", "Base Imponible", "Valor Retenido IVA"
                };

                for (int c = 0; c < titulos.Length; c++)
                {
                    var cell = ws.Cells[10, c + 1];
                    cell.Value = titulos[c];
                    cell.Style.Font.Bold = true;
                    cell.Style.Font.Size = 9;
                    cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    cell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(15, 118, 110));
                    cell.Style.Font.Color.SetColor(Color.White);
                }

                int fila = 11;
                for (int i = 0; i < elegibles.Count; i++)
                {
                    var c = elegibles[i];
                    ws.Cells[fila, 1].Value = i + 1;
                    ws.Cells[fila, 2].Value = c.RucEmisor;
                    ws.Cells[fila, 3].Value = c.RazonSocialEmisor;
                    ws.Cells[fila, 4].Value = c.NumeroComprobanteRetencionFormateado;
                    ws.Cells[fila, 5].Value = c.FechaEmisionRetencion.ToString("dd/MM/yyyy");
                    ws.Cells[fila, 6].Value = string.Format("{0:D2}/{1}", c.PeriodoFiscalMes, c.PeriodoFiscalAnio);
                    ws.Cells[fila, 7].Value = c.BaseImponible;
                    ws.Cells[fila, 7].Style.Numberformat.Format = "#,##0.00";
                    ws.Cells[fila, 8].Value = c.ValorRetenidoTotal;
                    ws.Cells[fila, 8].Style.Numberformat.Format = "$#,##0.00";

                    using (var rFila = ws.Cells[fila, 1, fila, 8])
                    {
                        rFila.Style.Font.Size = 9;
                        rFila.Style.Border.BorderAround(ExcelBorderStyle.Hair, Color.FromArgb(226, 232, 240));
                    }
                    fila++;
                }

                if (elegibles.Count > 0)
                {
                    ws.Cells[fila, 1, fila, 7].Merge = true;
                    ws.Cells[fila, 1].Value = "TOTAL RECLAMO DEVOLUCIÓN:";
                    ws.Cells[fila, 1].Style.Font.Bold = true;
                    ws.Cells[fila, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

                    ws.Cells[fila, 8].Formula = string.Format("SUM(H11:H{0})", fila - 1);
                    ws.Cells[fila, 8].Style.Numberformat.Format = "$#,##0.00";
                    ws.Cells[fila, 8].Style.Font.Bold = true;

                    using (var rTot = ws.Cells[fila, 1, fila, 8])
                    {
                        rTot.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        rTot.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(241, 245, 249));
                        rTot.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                        rTot.Style.Border.Bottom.Style = ExcelBorderStyle.Double;
                    }
                }

                ws.Cells[ws.Dimension.Address].AutoFitColumns();
                return package.GetAsByteArray();
            }
        }

        #endregion

        #region Métodos Auxiliares de Poblado de las 8 Hojas

        private static void LlenarHojaIngreso(ExcelWorksheet ws, List<ArrastrePeriodoDto> periodos)
        {
            ws.Cells["A1:L1"].Merge = true;
            ws.Cells["A1"].Value = "HOJA 1 — INGRESO (DECLARACIONES FORMULARIO 104 DECLARADAS)";
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(14, 102, 135));
            ws.Cells["A1"].Style.Font.Color.SetColor(Color.White);

            string[] cols = new[]
            {
                "Sec.", "Año", "Mes", "Periodo", "499 Débito", "564 Crédito Compras",
                "601 Imp. Causado", "602 Crédito Mes", "605 Crédito Ant. Adq", "606 Crédito Ant. Ret",
                "609 Retenciones", "617 Saldo Ret. Prox. Mes"
            };

            for (int i = 0; i < cols.Length; i++)
            {
                ws.Cells[3, i + 1].Value = cols[i];
                ws.Cells[3, i + 1].Style.Font.Bold = true;
                ws.Cells[3, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[3, i + 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(226, 232, 240));
            }

            int r = 4;
            foreach (var p in periodos)
            {
                ws.Cells[r, 1].Value = p.NumeroPeriodoSecuencia;
                ws.Cells[r, 2].Value = p.Anio;
                ws.Cells[r, 3].Value = p.Mes;
                ws.Cells[r, 4].Value = p.NombrePeriodo;
                ws.Cells[r, 5].Value = p.Dec499;
                ws.Cells[r, 6].Value = p.Dec564;
                ws.Cells[r, 7].Value = p.Dec601;
                ws.Cells[r, 8].Value = p.Dec602;
                ws.Cells[r, 9].Value = p.Dec605;
                ws.Cells[r, 10].Value = p.Dec606;
                ws.Cells[r, 11].Value = p.Dec609;
                ws.Cells[r, 12].Value = p.Dec617;

                for (int c = 5; c <= 12; c++)
                    ws.Cells[r, c].Style.Numberformat.Format = "$#,##0.00";

                r++;
            }
            ws.Cells[ws.Dimension.Address].AutoFitColumns();
        }

        private static void LlenarHojaDiferencias(ExcelWorksheet ws, List<ArrastrePeriodoDto> periodos)
        {
            ws.Cells["A1:H1"].Merge = true;
            ws.Cells["A1"].Value = "HOJA 2 — DIFERENCIAS (DECLARADO VS AUDITADO POR CASILLA)";
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(14, 102, 135));
            ws.Cells["A1"].Style.Font.Color.SetColor(Color.White);

            string[] cols = new[]
            {
                "Sec.", "Período", "Casilla 499 (Ventas)", "Casilla 564 (Compras)",
                "Casilla 609 (Retenciones)", "Fisico Retenciones", "Dif. Retenciones (Fis - Dec)", "Estado"
            };

            for (int i = 0; i < cols.Length; i++)
            {
                ws.Cells[3, i + 1].Value = cols[i];
                ws.Cells[3, i + 1].Style.Font.Bold = true;
                ws.Cells[3, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[3, i + 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(226, 232, 240));
            }

            int r = 4;
            foreach (var p in periodos)
            {
                decimal difRet = p.FisicoRetenciones - p.Dec609;
                ws.Cells[r, 1].Value = p.NumeroPeriodoSecuencia;
                ws.Cells[r, 2].Value = p.NombrePeriodo;
                ws.Cells[r, 3].Value = p.Dec499;
                ws.Cells[r, 4].Value = p.Dec564;
                ws.Cells[r, 5].Value = p.Dec609;
                ws.Cells[r, 6].Value = p.FisicoRetenciones;
                ws.Cells[r, 7].Value = difRet;
                ws.Cells[r, 8].Value = Math.Abs(difRet) < 0.01m ? "CONCILIADO" : "CON_DIFERENCIAS";

                for (int c = 3; c <= 7; c++)
                    ws.Cells[r, c].Style.Numberformat.Format = "$#,##0.00";

                r++;
            }
            ws.Cells[ws.Dimension.Address].AutoFitColumns();
        }

        private static void LlenarHojaAnalisisAut(ExcelWorksheet ws, List<ArrastrePeriodoDto> periodos, bool obligadoConta)
        {
            ws.Cells["A1:J1"].Merge = true;
            ws.Cells["A1"].Value = "HOJA 3 — ANÁLISIS AUTOMÁTICO (CRITERIO PRUDENCIAL DE AUDITORÍA)";
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(14, 102, 135));
            ws.Cells["A1"].Style.Font.Color.SetColor(Color.White);

            string[] cols = new[]
            {
                "Sec.", "Período", "Ventas Dec.", "Ventas Mayor", "Ventas Auditadas",
                "Compras Dec.", "Compras Mayor", "Compras Auditadas", "Ret. Físicas Aprobadas", "Ret. Auditadas"
            };

            for (int i = 0; i < cols.Length; i++)
            {
                ws.Cells[3, i + 1].Value = cols[i];
                ws.Cells[3, i + 1].Style.Font.Bold = true;
                ws.Cells[3, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[3, i + 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(226, 232, 240));
            }

            int r = 4;
            foreach (var p in periodos)
            {
                ws.Cells[r, 1].Value = p.NumeroPeriodoSecuencia;
                ws.Cells[r, 2].Value = p.NombrePeriodo;
                ws.Cells[r, 3].Value = p.Dec499;
                ws.Cells[r, 4].Value = p.MayorDebitoVentas.HasValue ? (object)p.MayorDebitoVentas.Value : "N/A";
                ws.Cells[r, 5].Value = p.BaseDebitoAjustado;

                ws.Cells[r, 6].Value = p.Dec564;
                ws.Cells[r, 7].Value = p.MayorCreditoCompras.HasValue ? (object)p.MayorCreditoCompras.Value : "N/A";
                ws.Cells[r, 8].Value = p.BaseCreditoAjustado;

                ws.Cells[r, 9].Value = p.FisicoRetenciones;
                ws.Cells[r, 10].Value = p.SaldoProxRetencionesAjustado;

                ws.Cells[r, 3].Style.Numberformat.Format = "$#,##0.00";
                ws.Cells[r, 5].Style.Numberformat.Format = "$#,##0.00";
                ws.Cells[r, 6].Style.Numberformat.Format = "$#,##0.00";
                ws.Cells[r, 8].Style.Numberformat.Format = "$#,##0.00";
                ws.Cells[r, 9].Style.Numberformat.Format = "$#,##0.00";
                ws.Cells[r, 10].Style.Numberformat.Format = "$#,##0.00";

                r++;
            }
            ws.Cells[ws.Dimension.Address].AutoFitColumns();
        }

        private static void LlenarHojaLevantamiento(ExcelWorksheet ws, List<ArrastreComprobanteDto> comps)
        {
            ws.Cells["A1:K1"].Merge = true;
            ws.Cells["A1"].Value = "HOJA 4 — LEVANTAMIENTO (COMPROBANTES DE RETENCIÓN HOJA 4.1)";
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(14, 102, 135));
            ws.Cells["A1"].Style.Font.Color.SetColor(Color.White);

            string[] cols = new[]
            {
                "No.", "RUC Agente", "Razón Social", "No. Retención", "Fecha Emisión",
                "Período", "Base Imponible", "Valor Retenido", "Conciliación SRI", "Aprobación Asesor", "Caducidad Art. 69"
            };

            for (int i = 0; i < cols.Length; i++)
            {
                ws.Cells[3, i + 1].Value = cols[i];
                ws.Cells[3, i + 1].Style.Font.Bold = true;
                ws.Cells[3, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[3, i + 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(226, 232, 240));
            }

            int r = 4;
            for (int i = 0; i < comps.Count; i++)
            {
                var c = comps[i];
                ws.Cells[r, 1].Value = i + 1;
                ws.Cells[r, 2].Value = c.RucEmisor;
                ws.Cells[r, 3].Value = c.RazonSocialEmisor;
                ws.Cells[r, 4].Value = c.NumeroComprobanteRetencionFormateado;
                ws.Cells[r, 5].Value = c.FechaEmisionRetencion.ToString("dd/MM/yyyy");
                ws.Cells[r, 6].Value = string.Format("{0:D2}/{1}", c.PeriodoFiscalMes, c.PeriodoFiscalAnio);
                ws.Cells[r, 7].Value = c.BaseImponible;
                ws.Cells[r, 7].Style.Numberformat.Format = "#,##0.00";
                ws.Cells[r, 8].Value = c.ValorRetenidoTotal;
                ws.Cells[r, 8].Style.Numberformat.Format = "$#,##0.00";
                ws.Cells[r, 9].Value = c.EstadoConciliacion ?? "SIN_COTEJO";
                ws.Cells[r, 10].Value = c.EstadoAuditoria ?? "PENDIENTE";
                ws.Cells[r, 11].Value = c.EstadoCaducidad ?? "VIGENTE";
                r++;
            }
            ws.Cells[ws.Dimension.Address].AutoFitColumns();
        }

        private static void LlenarHojaResumen(ExcelWorksheet ws, ArrastreResumenDto res, ArrastreConsolidacionDto con)
        {
            ws.Cells["A1:F1"].Merge = true;
            ws.Cells["A1"].Value = "HOJA 5 — RESUMEN DE APLICACIÓN DEL CRÉDITO TRIBUTARIO";
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(14, 102, 135));
            ws.Cells["A1"].Style.Font.Color.SetColor(Color.White);

            ws.Cells["A3"].Value = "Total Débito IVA Generado (Cadena):";
            ws.Cells["B3"].Value = res.TotalDebitoFiscalAuditado;
            ws.Cells["A4"].Value = "Total Crédito Compras Auditado:";
            ws.Cells["B4"].Value = res.TotalCreditoComprasAuditado;
            ws.Cells["A5"].Value = "Total Retenciones Aprobadas y Vigentes:";
            ws.Cells["B5"].Value = res.TotalRetencionesRecibidasAuditadas;
            ws.Cells["A6"].Value = "Saldo Fondo Adquisiciones Mes Final (615):";
            ws.Cells["B6"].Value = con != null ? con.SaldoFinalAdquisiciones615 : 0m;
            ws.Cells["A7"].Value = "Saldo Fondo Retenciones Mes Final (617):";
            ws.Cells["B7"].Value = con != null ? con.SaldoFinalRetenciones617 : 0m;
            ws.Cells["A8"].Value = "Saldo Total Tributario Auditado (Fin Cadena):";
            ws.Cells["B8"].Value = res.SaldoTributarioAuditadoFinCadena;
            ws.Cells["A9"].Value = "Crédito Tributario Elegible Devolución (Art. 69):";
            ws.Cells["B9"].Value = res.CreditoElegibleArt69;

            for (int r = 3; r <= 9; r++)
            {
                ws.Cells[r, 2].Style.Numberformat.Format = "$#,##0.00";
                ws.Cells[r, 2].Style.Font.Bold = (r >= 8);
            }
            ws.Cells[ws.Dimension.Address].AutoFitColumns();
        }

        private static void LlenarHojaTablas(ExcelWorksheet ws, List<ArrastrePeriodoDto> periodos)
        {
            ws.Cells["A1:H1"].Merge = true;
            ws.Cells["A1"].Value = "HOJA 6 — TABLAS (SECUENCIA MENSUAL DE ARRASTRE)";
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(14, 102, 135));
            ws.Cells["A1"].Style.Font.Color.SetColor(Color.White);

            string[] cols = new[]
            {
                "Sec.", "Año", "Mes", "Periodo", "605 Saldo Adq. Ant.", "606 Saldo Ret. Ant.",
                "615 Saldo Adq. Prox.", "617 Saldo Ret. Prox."
            };

            for (int i = 0; i < cols.Length; i++)
            {
                ws.Cells[3, i + 1].Value = cols[i];
                ws.Cells[3, i + 1].Style.Font.Bold = true;
                ws.Cells[3, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[3, i + 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(226, 232, 240));
            }

            int r = 4;
            foreach (var p in periodos)
            {
                ws.Cells[r, 1].Value = p.NumeroPeriodoSecuencia;
                ws.Cells[r, 2].Value = p.Anio;
                ws.Cells[r, 3].Value = p.Mes;
                ws.Cells[r, 4].Value = p.NombrePeriodo;
                ws.Cells[r, 5].Value = p.Dec605;
                ws.Cells[r, 6].Value = p.Dec606;
                ws.Cells[r, 7].Value = p.Dec615;
                ws.Cells[r, 8].Value = p.Dec617;

                for (int c = 5; c <= 8; c++)
                    ws.Cells[r, c].Style.Numberformat.Format = "$#,##0.00";
                r++;
            }
            ws.Cells[ws.Dimension.Address].AutoFitColumns();
        }

        private static void LlenarHojaCalculoReal(ExcelWorksheet ws, List<ArrastrePeriodoDto> periodos)
        {
            ws.Cells["A1:G1"].Merge = true;
            ws.Cells["A1"].Value = "HOJA 7 — CÁLCULO REAL (RECÁLCULO TRIBUTARIO CON SOPORTES FÍSICOS)";
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(14, 102, 135));
            ws.Cells["A1"].Style.Font.Color.SetColor(Color.White);

            string[] cols = new[]
            {
                "Sec.", "Período", "Casilla 609 Declarada", "Fisico Retenciones Aprobadas",
                "617 Declarado", "617 Auditado", "Desviación Contable"
            };

            for (int i = 0; i < cols.Length; i++)
            {
                ws.Cells[3, i + 1].Value = cols[i];
                ws.Cells[3, i + 1].Style.Font.Bold = true;
                ws.Cells[3, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[3, i + 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(226, 232, 240));
            }

            int r = 4;
            foreach (var p in periodos)
            {
                ws.Cells[r, 1].Value = p.NumeroPeriodoSecuencia;
                ws.Cells[r, 2].Value = p.NombrePeriodo;
                ws.Cells[r, 3].Value = p.Dec609;
                ws.Cells[r, 4].Value = p.FisicoRetenciones;
                ws.Cells[r, 5].Value = p.Dec617;
                ws.Cells[r, 6].Value = p.SaldoProxRetencionesAjustado;
                ws.Cells[r, 7].Value = p.SaldoProxRetencionesAjustado - p.Dec617;

                for (int c = 3; c <= 7; c++)
                    ws.Cells[r, c].Style.Numberformat.Format = "$#,##0.00";
                r++;
            }
            ws.Cells[ws.Dimension.Address].AutoFitColumns();
        }

        private static void LlenarHojaDecRecalculada(ExcelWorksheet ws, List<ArrastrePeriodoDto> periodos)
        {
            ws.Cells["A1:H1"].Merge = true;
            ws.Cells["A1"].Value = "HOJA 8 — DECLARACIÓN RECALCULADA (PROYECCIÓN PARA SUSTITUTIVAS)";
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(14, 102, 135));
            ws.Cells["A1"].Style.Font.Color.SetColor(Color.White);

            string[] cols = new[]
            {
                "Sec.", "Período", "Casilla 499 Recalculada", "Casilla 564 Recalculada",
                "Casilla 601 Imp. Causado", "Casilla 609 Ret. Validadas", "Casilla 617 Saldo Próximo", "Casilla 620 A Pagar"
            };

            for (int i = 0; i < cols.Length; i++)
            {
                ws.Cells[3, i + 1].Value = cols[i];
                ws.Cells[3, i + 1].Style.Font.Bold = true;
                ws.Cells[3, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[3, i + 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(226, 232, 240));
            }

            int r = 4;
            foreach (var p in periodos)
            {
                ws.Cells[r, 1].Value = p.NumeroPeriodoSecuencia;
                ws.Cells[r, 2].Value = p.NombrePeriodo;
                ws.Cells[r, 3].Value = p.BaseDebitoAjustado;
                ws.Cells[r, 4].Value = p.BaseCreditoAjustado;
                ws.Cells[r, 5].Value = Math.Max(0, p.BaseDebitoAjustado - p.BaseCreditoAjustado);
                ws.Cells[r, 6].Value = p.FisicoRetenciones;
                ws.Cells[r, 7].Value = p.SaldoProxRetencionesAjustado;
                ws.Cells[r, 8].Value = p.SubtotalPagarAjustado;

                for (int c = 3; c <= 8; c++)
                    ws.Cells[r, c].Style.Numberformat.Format = "$#,##0.00";
                r++;
            }
            ws.Cells[ws.Dimension.Address].AutoFitColumns();
        }

        #endregion

        #region Métodos Estáticos de Conveniencia por Orden/Venta

        public static byte[] GenerarListadoOficialRetencionesExcel(int ordenId, int ventaId)
        {
            var repo = new ArrastreIvaRepository();
            int targetId = ordenId > 0 ? ordenId : ventaId;
            var con = ArrastreIvaConsolidacionService.ConsolidarAnalisis(ordenId, ventaId, false);
            var comprobantes = repo.ObtenerComprobantes(targetId) ?? new List<ArrastreComprobanteDto>();
            var export = new ArrastreIvaExportService();
            return export.GenerarListadoOficialRetencionesExcel(con, comprobantes);
        }

        public static byte[] GenerarListadoOficialRetencionesCsv(int ordenId, int ventaId)
        {
            var repo = new ArrastreIvaRepository();
            int targetId = ordenId > 0 ? ordenId : ventaId;
            var con = ArrastreIvaConsolidacionService.ConsolidarAnalisis(ordenId, ventaId, false);
            var comprobantes = repo.ObtenerComprobantes(targetId) ?? new List<ArrastreComprobanteDto>();
            var export = new ArrastreIvaExportService();
            return export.GenerarListadoOficialRetencionesCsv(con, comprobantes);
        }

        public static byte[] GenerarReporteConsolidadoExcel(int ordenId, int ventaId, bool aplicarCriterioSociedad)
        {
            var repo = new ArrastreIvaRepository();
            int targetId = ordenId > 0 ? ordenId : ventaId;
            var con = ArrastreIvaConsolidacionService.ConsolidarAnalisis(ordenId, ventaId, aplicarCriterioSociedad);
            var periodos = repo.ObtenerPeriodos(targetId) ?? new List<ArrastrePeriodoDto>();
            var comprobantes = repo.ObtenerComprobantes(targetId) ?? new List<ArrastreComprobanteDto>();
            var mayores = repo.ObtenerMayores(targetId) ?? new List<ArrastreCuentaMayorDto>();
            var conciliaciones = repo.ObtenerConciliaciones(targetId) ?? new List<ArrastreConciliacionPeriodoDto>();

            decimal saldoIni615 = periodos.Count > 0 ? periodos[0].Dec615 : 0m;
            decimal saldoIni617 = periodos.Count > 0 ? periodos[0].Dec617 : 0m;

            var calcService = new ArrastreIvaCalculatorService();
            var calc = calcService.ProcesarCadena(
                periodos,
                comprobantes,
                mayores,
                conciliaciones,
                saldoIni615,
                saldoIni617,
                aplicarCriterioSociedad,
                DateTime.Now);

            var export = new ArrastreIvaExportService();
            return export.GenerarReporteConsolidadoExcel(con, periodos, comprobantes, calc, conciliaciones);
        }

        public static byte[] GenerarBorradorSolicitudExcel(int ordenId, int ventaId, bool aplicarCriterioSociedad)
        {
            var repo = new ArrastreIvaRepository();
            int targetId = ordenId > 0 ? ordenId : ventaId;
            var con = ArrastreIvaConsolidacionService.ConsolidarAnalisis(ordenId, ventaId, aplicarCriterioSociedad);
            var comprobantes = repo.ObtenerComprobantes(targetId) ?? new List<ArrastreComprobanteDto>();
            var export = new ArrastreIvaExportService();
            return export.GenerarBorradorSolicitudExcel(con, comprobantes);
        }

        #endregion
    }
}
