using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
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
                .Where(c => c.EsSoporteAprobado && !c.AlertaCaducidad5Anios && !string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => c.PeriodoFiscalAnio)
                .ThenBy(c => c.PeriodoFiscalMes)
                .ThenBy(c => c.FechaEmisionRetencion)
                .ToList();

            var excluidos = comps
                .Where(c => !c.EsSoporteAprobado || c.AlertaCaducidad5Anios || string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase))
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
                .Where(c => c.EsSoporteAprobado && !c.AlertaCaducidad5Anios && !string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase))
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
                ws.Cells[r, 5].Value = p.SaldoAnteriorAdquisicionesAjustado;
                ws.Cells[r, 6].Value = p.SaldoAnteriorRetencionesAjustado;
                ws.Cells[r, 7].Value = p.SaldoProxAdquisicionesAjustado;
                ws.Cells[r, 8].Value = p.SaldoProxRetencionesAjustado;

                for (int c = 5; c <= 8; c++)
                    ws.Cells[r, c].Style.Numberformat.Format = "$#,##0.00";
                r++;
            }
            ws.Cells[ws.Dimension.Address].AutoFitColumns();
        }

        private static void LlenarHojaCalculoReal(ExcelWorksheet ws, List<ArrastrePeriodoDto> periodos)
        {
            ws.Cells["A1:H1"].Merge = true;
            ws.Cells["A1"].Value = "HOJA 7 — CÁLCULO REAL (RECÁLCULO TRIBUTARIO CON SOPORTES FÍSICOS)";
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(14, 102, 135));
            ws.Cells["A1"].Style.Font.Color.SetColor(Color.White);

            string[] cols = new[]
            {
                "Sec.", "Período", "Casilla 609 Declarada", "Fisico Retenciones Aprobadas",
                "617 Declarado", "617 Auditado", "617 Cálculo Real", "Desviación Contable"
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
                ws.Cells[r, 7].Value = p.SaldoProxRetencionesReal;
                ws.Cells[r, 8].Value = p.SaldoProxRetencionesReal - p.SaldoProxRetencionesAjustado;

                for (int c = 3; c <= 8; c++)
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
                ws.Cells[r, 6].Value = p.RetencionAuditada;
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

            decimal saldoIni615 = periodos.Count > 0 ? periodos[0].Dec605 : 0m;
            decimal saldoIni617 = periodos.Count > 0 ? periodos[0].Dec606 : 0m;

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

        private sealed class FilaMatrizIngresoExcelDef
        {
            public string Tipo { get; set; }
            public string Concepto { get; set; }
            public string CasillaNeto { get; set; }
            public string CasillaImpuesto { get; set; }
            public bool TieneDif { get; set; }
            public bool EsFilaTotal { get; set; }
            public bool EsFilaRet617 { get; set; }
            public Func<ArrastrePeriodoDto, decimal> RecalculadoSelector { get; set; }
        }

        private static List<FilaMatrizIngresoExcelDef> ObtenerDefinicionFilasMatrizIngreso()
        {
            return new List<FilaMatrizIngresoExcelDef>
            {
                // SECCIÓN 1: RESUMEN DE VENTAS Y OTRAS OPERACIONES
                new FilaMatrizIngresoExcelDef { Tipo = "SEC1", Concepto = "RESUMEN DE VENTAS Y OTRAS OPERACIONES DEL PERÍODO QUE DECLARA" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Ventas locales (excluye activos fijos) gravadas tarifa diferente de cero", CasillaNeto = "411", CasillaImpuesto = "421", TieneDif = true, RecalculadoSelector = p => p.BaseDebitoAjustado },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Ventas de activos fijos gravadas tarifa diferente de cero", CasillaNeto = "412", CasillaImpuesto = "422", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("422") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Ventas tarifa 0% sin derecho a crédito tributario", CasillaNeto = "413" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Ventas tarifa 0% con derecho a crédito tributario", CasillaNeto = "415" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Exportaciones de bienes", CasillaNeto = "417" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Exportaciones de servicios y/o derechos", CasillaNeto = "418" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "TOTAL VENTAS Y OTRAS OPERACIONES", CasillaNeto = "419", CasillaImpuesto = "429", EsFilaTotal = true },

                new FilaMatrizIngresoExcelDef { Tipo = "SEP" },

                // SECCIÓN 2: LIQUIDACIÓN DEL IVA EN EL MES
                new FilaMatrizIngresoExcelDef { Tipo = "SEC2", Concepto = "LIQUIDACIÓN DEL IVA EN EL MES" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Total transferencias gravadas tarifa diferente de cero a contado este mes", CasillaImpuesto = "480", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("480") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Total transferencias gravadas tarifa diferente de cero a crédito este mes", CasillaImpuesto = "481", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("481") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Total impuesto generado", CasillaImpuesto = "482", TieneDif = true, RecalculadoSelector = p => p.BaseDebitoAjustado > 0 ? p.BaseDebitoAjustado : p.Dec482 },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Impuesto a liquidar del mes anterior", CasillaImpuesto = "483", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("483") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Impuesto a liquidar en este mes", CasillaImpuesto = "484", TieneDif = true, RecalculadoSelector = p => p.BaseDebitoAjustado > 0 ? p.BaseDebitoAjustado : p.Dec482 },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Impuesto a liquidar en el próximo mes (482-484)", CasillaImpuesto = "485", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("485") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Mes a pagar el monto de IVA diferente de cero por ventas a crédito de este mes", CasillaImpuesto = "486" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "TOTAL IMPUESTO A LIQUIDAR EN ESTE MES (483+484)", CasillaImpuesto = "499", EsFilaTotal = true },

                new FilaMatrizIngresoExcelDef { Tipo = "SEP" },

                // SECCIÓN 3: RESUMEN DE ADQUISICIONES Y PAGOS
                new FilaMatrizIngresoExcelDef { Tipo = "SEC3", Concepto = "RESUMEN DE ADQUISICIONES Y PAGOS DEL PERÍODO QUE DECLARA" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Adquisiciones y pagos (excluye activos fijos) gravados tarifa diferente de cero (con derecho a crédito tributario)", CasillaNeto = "510", CasillaImpuesto = "520", TieneDif = true, RecalculadoSelector = p => p.BaseCreditoAjustado > 0 ? p.BaseCreditoAjustado : p.ObtenerCasilla("520") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Adquisiciones locales de activos fijos gravados tarifa diferente de cero (con derecho a crédito tributario)", CasillaNeto = "511", CasillaImpuesto = "521", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("521") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Adquisiciones y pagos (excluye activos fijos) gravados tarifa diferente de cero (con derecho a crédito tributario tarifa variable)", CasillaNeto = "533", CasillaImpuesto = "534", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("534") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Otras adquisiciones y pagos gravados tarifa diferente de cero (sin derecho a crédito tributario)", CasillaNeto = "512", CasillaImpuesto = "522", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("522") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Importaciones de servicios y/o derechos gravados tarifa diferente de cero", CasillaNeto = "513", CasillaImpuesto = "523", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("523") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Importaciones de bienes (excluye activos fijos) gravados tarifa diferente de cero", CasillaNeto = "514", CasillaImpuesto = "524", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("524") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Importaciones de activos fijos gravados tarifa diferente de cero", CasillaNeto = "515", CasillaImpuesto = "525", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("525") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "IVA generado en la diferencia entre adquisiciones y notas de crédito con distinta tarifa (ajuste en positivo al crédito tributario)", CasillaImpuesto = "526", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("526") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "IVA generado en la diferencia entre adquisiciones y notas de crédito con distinta tarifa (ajuste en negativo al crédito tributario)", CasillaImpuesto = "527", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("527") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Importaciones de bienes (incluye activos fijos) gravados tarifa 0%", CasillaNeto = "516" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Adquisiciones y pagos (incluye activos fijos) gravados tarifa 0%", CasillaNeto = "517" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Adquisiciones realizadas a contribuyentes RISE (hasta diciembre 2021), NEGOCIOS POPULARES (desde enero 2022)", CasillaNeto = "518" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "TOTAL ADQUISICIONES Y PAGOS", CasillaNeto = "519", CasillaImpuesto = "529", EsFilaTotal = true },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Adquisiciones no objeto de IVA", CasillaNeto = "541" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Adquisiciones exentas del pago de IVA", CasillaNeto = "542" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Notas de crédito tarifa 0% por compensar próximo mes", CasillaNeto = "543" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Notas de crédito tarifa diferente de cero por compensar próximo mes", CasillaNeto = "544", CasillaImpuesto = "554", TieneDif = true, RecalculadoSelector = p => p.ObtenerCasilla("554") },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Factor de proporcionalidad para crédito tributario (411+412+415+416+417+418) / 419", CasillaImpuesto = "563", TieneDif = true, RecalculadoSelector = p => p.Dec563 },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Crédito tributario aplicable en este período (de acuerdo al factor de proporcionalidad o a su contabilidad) (520+521+523+524+525+526-527) x 563", CasillaImpuesto = "564", TieneDif = true, EsFilaTotal = true, RecalculadoSelector = p => p.BaseCreditoAjustado },

                new FilaMatrizIngresoExcelDef { Tipo = "SEP" },

                // SECCIÓN 4: RESUMEN IMPOSITIVO
                new FilaMatrizIngresoExcelDef { Tipo = "SEC4", Concepto = "RESUMEN IMPOSITIVO: AGENTE DE PERCEPCIÓN DEL IMPUESTO AL VALOR AGREGADO" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Impuesto causado (si la diferencia de los campos 499-564 es mayor que cero)", CasillaImpuesto = "601", TieneDif = true, RecalculadoSelector = p => p.ImpuestoCausadoAjustado },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Crédito tributario aplicable en este período (si la diferencia de los campos 499-564 es menor que cero)", CasillaImpuesto = "602", TieneDif = true, RecalculadoSelector = p => p.CreditoMesAjustado },
                new FilaMatrizIngresoExcelDef { Tipo = "SUB", Concepto = "(-) Saldo crédito tributario del mes anterior" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Por adquisiciones e importaciones", CasillaImpuesto = "605", TieneDif = true, RecalculadoSelector = p => p.SaldoAnteriorAdquisicionesAjustado },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Por retenciones en la fuente de IVA que le han sido efectuadas", CasillaImpuesto = "606", TieneDif = true, RecalculadoSelector = p => p.SaldoAnteriorRetencionesAjustado },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "(-) Retenciones en la fuente de IVA que le han sido efectuadas en este período", CasillaImpuesto = "609", TieneDif = true, RecalculadoSelector = p => p.RetencionAuditada },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "(+) Ajuste por IVA devuelto e IVA rechazado, ajuste de IVA por procesos de control y otros", CasillaImpuesto = "613", TieneDif = true, RecalculadoSelector = p => p.Dec613 },
                new FilaMatrizIngresoExcelDef { Tipo = "SUB", Concepto = "Saldo crédito tributario para el próximo mes" },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Por adquisiciones e importaciones", CasillaImpuesto = "615", TieneDif = true, RecalculadoSelector = p => p.SaldoProxAdquisicionesAjustado },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "Por retenciones en la fuente de IVA que le han sido efectuadas", CasillaImpuesto = "617", TieneDif = true, EsFilaRet617 = true, RecalculadoSelector = p => p.SaldoProxRetencionesAjustado },
                new FilaMatrizIngresoExcelDef { Tipo = "ROW", Concepto = "SUBTOTAL A PAGAR", CasillaImpuesto = "620", TieneDif = true, EsFilaTotal = true, RecalculadoSelector = p => p.SubtotalPagarAjustado }
            };
        }

        private static void AplicarBordeDelgado(ExcelRange rango, Color color)
        {
            rango.Style.Border.Top.Style = ExcelBorderStyle.Thin;
            rango.Style.Border.Top.Color.SetColor(color);
            rango.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            rango.Style.Border.Bottom.Color.SetColor(color);
            rango.Style.Border.Left.Style = ExcelBorderStyle.Thin;
            rango.Style.Border.Left.Color.SetColor(color);
            rango.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            rango.Style.Border.Right.Color.SetColor(color);
        }

        public static byte[] GenerarMatrizDeclaraciones104Excel(int ordenId, int ventaId)
        {
            return GenerarMatrizDeclaraciones104Excel(ordenId, ventaId, null);
        }

        /// <summary>
        /// Exporta a Excel (.xlsx) la Matriz visual exacta de Hoja 1 (INGRESO) con bloques horizontales por período mensual
        /// (CASILLA | VALOR NETO | CASILLA | IMPUESTO / LIQ | DIF) y conceptos tributarios verticales.
        /// </summary>
        public static byte[] GenerarMatrizDeclaraciones104Excel(int ordenId, int ventaId, List<ArrastrePeriodoDto> periodosVisualizados)
        {
            var repo = new ArrastreIvaRepository();
            int targetId = ordenId > 0 ? ordenId : ventaId;

            List<ArrastrePeriodoDto> periodos;
            if (periodosVisualizados != null && periodosVisualizados.Count > 0)
            {
                periodos = periodosVisualizados
                    .Where(p => p != null)
                    .OrderBy(p => p.Anio)
                    .ThenBy(p => p.Mes)
                    .ToList();
            }
            else
            {
                var vigentes = (repo.ObtenerPeriodos(targetId) ?? new List<ArrastrePeriodoDto>())
                    .Where(p => p != null && p.EsVersionVigente)
                    .OrderBy(p => p.Anio)
                    .ThenBy(p => p.Mes)
                    .ToList();

                if (vigentes.Count == 0)
                    throw new InvalidOperationException("No existen declaraciones Formulario 104 vigentes incorporadas para exportar.");

                for (int i = 0; i < vigentes.Count; i++)
                    vigentes[i].NumeroPeriodoSecuencia = i + 1;

                var comps = repo.ObtenerComprobantes(targetId);
                var mayores = repo.ObtenerMayores(targetId);
                var concils = repo.ObtenerConciliaciones(targetId);
                var oblg = ventaId > 0 ? ArrastreIvaRepository.ObtenerObligacionContable(ventaId) : null;
                bool obligado = oblg ?? true;
                decimal saldoInicialAdq = vigentes[0].Dec605;
                decimal saldoInicialRet = vigentes[0].Dec606;

                var calc = new ArrastreIvaCalculatorService();
                var calcRes = calc.ProcesarCadena(vigentes, comps, mayores, concils, saldoInicialAdq, saldoInicialRet, obligado, DateTime.Today);
                periodos = (calcRes != null && calcRes.Periodos != null && calcRes.Periodos.Count > 0)
                    ? calcRes.Periodos.OrderBy(p => p.Anio).ThenBy(p => p.Mes).ToList()
                    : vigentes;
            }

            if (periodos.Count == 0)
                throw new InvalidOperationException("No existen declaraciones Formulario 104 vigentes incorporadas para exportar.");

            var firstWithMeta = periodos.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.RazonSocialContribuyente) || !string.IsNullOrWhiteSpace(p.RucContribuyente)) ?? periodos[0];
            var ecCulture = new CultureInfo("es-EC");

            using (var package = new ExcelPackage())
            {
                var ws = package.Workbook.Worksheets.Add("Matriz_Ingreso_104");
                ws.View.ShowGridLines = true;

                int totalCols = 1 + (periodos.Count * 5);

                // =====================================================================
                // FILAS 1-2: MEMBRETE COMPACTO DE LA ORDEN Y CONTRIBUYENTE
                // =====================================================================
                ws.Cells[1, 1, 1, totalCols].Merge = true;
                ws.Cells[1, 1].Value = "HOJA 1: INGRESO · MATRIZ MENSUAL FORMULARIO 104 DECLARADO";
                ws.Cells[1, 1].Style.Font.Name = "Calibri";
                ws.Cells[1, 1].Style.Font.Bold = true;
                ws.Cells[1, 1].Style.Font.Size = 12;
                ws.Cells[1, 1].Style.Font.Color.SetColor(Color.White);
                ws.Cells[1, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[1, 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(10, 75, 100));
                ws.Cells[1, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
                ws.Cells[1, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                ws.Cells[1, 1].Style.Indent = 1;
                ws.Row(1).Height = 24;

                string infoOrden = ventaId > 0 ? string.Format("Orden #{0} / Venta #{1}", targetId, ventaId) : string.Format("Orden #{0}", targetId);
                string infoContrib = !string.IsNullOrWhiteSpace(firstWithMeta.RazonSocialContribuyente)
                    ? string.Format("{0} ({1})", firstWithMeta.RazonSocialContribuyente, firstWithMeta.RucContribuyente)
                    : (firstWithMeta.RucContribuyente ?? "N/D");
                ws.Cells[2, 1, 2, totalCols].Merge = true;
                ws.Cells[2, 1].Value = string.Format("{0}   |   Contribuyente: {1}   |   Períodos vigentes: {2}   |   Exportado: {3:yyyy-MM-dd HH:mm}",
                    infoOrden, infoContrib, periodos.Count, DateTime.Now);
                ws.Cells[2, 1].Style.Font.Name = "Calibri";
                ws.Cells[2, 1].Style.Font.Size = 9;
                ws.Cells[2, 1].Style.Font.Color.SetColor(Color.FromArgb(51, 65, 85));
                ws.Cells[2, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[2, 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(248, 250, 252));
                ws.Cells[2, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                ws.Cells[2, 1].Style.Indent = 1;
                ws.Row(2).Height = 18;

                // =====================================================================
                // FILAS 3-5: ENCABEZADOS DE 3 NIVELES IDÉNTICOS A LA MATRIZ WEB
                // =====================================================================
                const int rowMesHdr = 3;
                const int rowFormHdr = 4;
                const int rowSubHdr = 5;

                // Nivel 1: PERÍODO DE ANÁLISIS | AÑO MES (bloques de 5 cols)
                ws.Cells[rowMesHdr, 1].Value = "PERÍODO DE ANÁLISIS";
                ws.Cells[rowMesHdr, 1].Style.Font.Bold = true;
                ws.Cells[rowMesHdr, 1].Style.Font.Size = 10;
                ws.Cells[rowMesHdr, 1].Style.Font.Color.SetColor(Color.White);
                ws.Cells[rowMesHdr, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[rowMesHdr, 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(14, 102, 135));
                ws.Cells[rowMesHdr, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                ws.Cells[rowMesHdr, 1].Style.Indent = 1;
                AplicarBordeDelgado(ws.Cells[rowMesHdr, 1], Color.FromArgb(10, 75, 100));
                ws.Cells[rowMesHdr, 1].Style.Border.Right.Style = ExcelBorderStyle.Medium;
                ws.Cells[rowMesHdr, 1].Style.Border.Right.Color.SetColor(Color.FromArgb(10, 75, 100));

                // Nivel 2: ESTADO / FORMULARIO SRI
                ws.Cells[rowFormHdr, 1].Value = "ESTADO / FORMULARIO SRI";
                ws.Cells[rowFormHdr, 1].Style.Font.Bold = true;
                ws.Cells[rowFormHdr, 1].Style.Font.Size = 9;
                ws.Cells[rowFormHdr, 1].Style.Font.Color.SetColor(Color.FromArgb(71, 85, 105));
                ws.Cells[rowFormHdr, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[rowFormHdr, 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(241, 245, 249));
                ws.Cells[rowFormHdr, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                ws.Cells[rowFormHdr, 1].Style.Indent = 1;
                AplicarBordeDelgado(ws.Cells[rowFormHdr, 1], Color.FromArgb(203, 213, 225));
                ws.Cells[rowFormHdr, 1].Style.Border.Right.Style = ExcelBorderStyle.Medium;
                ws.Cells[rowFormHdr, 1].Style.Border.Right.Color.SetColor(Color.FromArgb(100, 116, 139));

                // Nivel 3: CONCEPTO TRIBUTARIO FORMULARIO 104
                ws.Cells[rowSubHdr, 1].Value = "CONCEPTO TRIBUTARIO FORMULARIO 104";
                ws.Cells[rowSubHdr, 1].Style.Font.Bold = true;
                ws.Cells[rowSubHdr, 1].Style.Font.Size = 9;
                ws.Cells[rowSubHdr, 1].Style.Font.Color.SetColor(Color.FromArgb(51, 65, 85));
                ws.Cells[rowSubHdr, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[rowSubHdr, 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(226, 232, 240));
                ws.Cells[rowSubHdr, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                ws.Cells[rowSubHdr, 1].Style.Indent = 1;
                AplicarBordeDelgado(ws.Cells[rowSubHdr, 1], Color.FromArgb(203, 213, 225));
                ws.Cells[rowSubHdr, 1].Style.Border.Right.Style = ExcelBorderStyle.Medium;
                ws.Cells[rowSubHdr, 1].Style.Border.Right.Color.SetColor(Color.FromArgb(100, 116, 139));

                ws.Row(rowMesHdr).Height = 30;
                ws.Row(rowFormHdr).Height = 20;
                ws.Row(rowSubHdr).Height = 24;

                for (int m = 0; m < periodos.Count; m++)
                {
                    var p = periodos[m];
                    int c1 = 2 + (m * 5);
                    int c5 = c1 + 4;

                    string mesNom = ecCulture.DateTimeFormat.GetMonthName(p.Mes).ToUpperInvariant();
                    ws.Cells[rowMesHdr, c1, rowMesHdr, c5].Merge = true;
                    ws.Cells[rowMesHdr, c1].Value = string.Format("{0}\n{1}", p.Anio, mesNom);
                    ws.Cells[rowMesHdr, c1].Style.Font.Bold = true;
                    ws.Cells[rowMesHdr, c1].Style.Font.Size = 10;
                    ws.Cells[rowMesHdr, c1].Style.Font.Color.SetColor(Color.White);
                    ws.Cells[rowMesHdr, c1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                    ws.Cells[rowMesHdr, c1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(14, 102, 135));
                    ws.Cells[rowMesHdr, c1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[rowMesHdr, c1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    ws.Cells[rowMesHdr, c1].Style.WrapText = true;
                    AplicarBordeDelgado(ws.Cells[rowMesHdr, c1, rowMesHdr, c5], Color.FromArgb(10, 75, 100));
                    ws.Cells[rowMesHdr, c5].Style.Border.Right.Style = ExcelBorderStyle.Medium;
                    ws.Cells[rowMesHdr, c5].Style.Border.Right.Color.SetColor(Color.FromArgb(10, 75, 100));

                    string numForm = string.IsNullOrWhiteSpace(p.NumeroFormularioSRI) ? "Declarado" : p.NumeroFormularioSRI.Trim();
                    string tipo = p.EsPendienteConfirmacion
                        ? "POR CONFIRMAR"
                        : (string.IsNullOrWhiteSpace(p.TipoDeclaracion) ? "ORIGINAL" : p.TipoDeclaracion.Trim().ToUpperInvariant());
                    ws.Cells[rowFormHdr, c1, rowFormHdr, c5].Merge = true;
                    ws.Cells[rowFormHdr, c1].Value = string.Format("Form. {0}  [{1}]", numForm, tipo);
                    ws.Cells[rowFormHdr, c1].Style.Font.Bold = true;
                    ws.Cells[rowFormHdr, c1].Style.Font.Size = 8.5f;
                    ws.Cells[rowFormHdr, c1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[rowFormHdr, c1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    ws.Cells[rowFormHdr, c1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                    if (p.EsPendienteConfirmacion)
                    {
                        ws.Cells[rowFormHdr, c1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(254, 243, 199));
                        ws.Cells[rowFormHdr, c1].Style.Font.Color.SetColor(Color.FromArgb(146, 64, 14));
                    }
                    else if (tipo == "SUSTITUTIVA")
                    {
                        ws.Cells[rowFormHdr, c1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(224, 242, 254));
                        ws.Cells[rowFormHdr, c1].Style.Font.Color.SetColor(Color.FromArgb(3, 105, 161));
                    }
                    else
                    {
                        ws.Cells[rowFormHdr, c1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(248, 250, 252));
                        ws.Cells[rowFormHdr, c1].Style.Font.Color.SetColor(Color.FromArgb(51, 65, 85));
                    }
                    AplicarBordeDelgado(ws.Cells[rowFormHdr, c1, rowFormHdr, c5], Color.FromArgb(203, 213, 225));
                    ws.Cells[rowFormHdr, c5].Style.Border.Right.Style = ExcelBorderStyle.Medium;
                    ws.Cells[rowFormHdr, c5].Style.Border.Right.Color.SetColor(Color.FromArgb(100, 116, 139));

                    var subDefs = new[]
                    {
                        new { Titulo = "CASILLA", Bg = Color.FromArgb(224, 242, 254), Fg = Color.FromArgb(3, 105, 161), Align = ExcelHorizontalAlignment.Center, Brd = Color.FromArgb(203, 213, 225) },
                        new { Titulo = "VALOR NETO", Bg = Color.FromArgb(240, 249, 255), Fg = Color.FromArgb(12, 74, 110), Align = ExcelHorizontalAlignment.Right, Brd = Color.FromArgb(203, 213, 225) },
                        new { Titulo = "CASILLA", Bg = Color.FromArgb(224, 242, 254), Fg = Color.FromArgb(3, 105, 161), Align = ExcelHorizontalAlignment.Center, Brd = Color.FromArgb(203, 213, 225) },
                        new { Titulo = "IMPUESTO / LIQ", Bg = Color.FromArgb(240, 249, 255), Fg = Color.FromArgb(12, 74, 110), Align = ExcelHorizontalAlignment.Right, Brd = Color.FromArgb(203, 213, 225) },
                        new { Titulo = "DIF", Bg = Color.FromArgb(220, 252, 231), Fg = Color.FromArgb(22, 101, 52), Align = ExcelHorizontalAlignment.Right, Brd = Color.FromArgb(187, 247, 208) }
                    };

                    for (int s = 0; s < 5; s++)
                    {
                        var sc = ws.Cells[rowSubHdr, c1 + s];
                        sc.Value = subDefs[s].Titulo;
                        sc.Style.Font.Bold = true;
                        sc.Style.Font.Size = 8.5f;
                        sc.Style.Font.Color.SetColor(subDefs[s].Fg);
                        sc.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        sc.Style.Fill.BackgroundColor.SetColor(subDefs[s].Bg);
                        sc.Style.HorizontalAlignment = subDefs[s].Align;
                        sc.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                        sc.Style.WrapText = true;
                        AplicarBordeDelgado(sc, subDefs[s].Brd);
                    }
                    ws.Cells[rowSubHdr, c5].Style.Border.Right.Style = ExcelBorderStyle.Medium;
                    ws.Cells[rowSubHdr, c5].Style.Border.Right.Color.SetColor(Color.FromArgb(100, 116, 139));
                }

                // =====================================================================
                // FILAS 6..N: CONCEPTOS Y CASILLAS VERTICALES + BLOQUES MENSUALES
                // =====================================================================
                var filasDef = ObtenerDefinicionFilasMatrizIngreso();
                int row = rowSubHdr + 1;
                foreach (var def in filasDef)
                {
                    if (def.Tipo == "SEP")
                    {
                        ws.Cells[row, 1, row, totalCols].Merge = true;
                        ws.Cells[row, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                        ws.Cells[row, 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(241, 245, 249));
                        ws.Row(row).Height = 7;
                        row++;
                        continue;
                    }

                    if (def.Tipo.StartsWith("SEC"))
                    {
                        Color secBg = def.Tipo == "SEC4"
                            ? Color.FromArgb(15, 118, 110)
                            : (def.Tipo == "SEC2" ? Color.FromArgb(3, 105, 161) : Color.FromArgb(2, 132, 199));
                        ws.Cells[row, 1, row, totalCols].Merge = true;
                        ws.Cells[row, 1].Value = def.Concepto;
                        ws.Cells[row, 1].Style.Font.Bold = true;
                        ws.Cells[row, 1].Style.Font.Size = 9.5f;
                        ws.Cells[row, 1].Style.Font.Color.SetColor(Color.White);
                        ws.Cells[row, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                        ws.Cells[row, 1].Style.Fill.BackgroundColor.SetColor(secBg);
                        ws.Cells[row, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                        ws.Cells[row, 1].Style.Indent = 1;
                        AplicarBordeDelgado(ws.Cells[row, 1, row, totalCols], Color.FromArgb(203, 213, 225));
                        ws.Row(row).Height = 22;
                        row++;
                        continue;
                    }

                    if (def.Tipo == "SUB")
                    {
                        ws.Cells[row, 1, row, totalCols].Merge = true;
                        ws.Cells[row, 1].Value = (def.Concepto ?? "").ToUpperInvariant();
                        ws.Cells[row, 1].Style.Font.Bold = true;
                        ws.Cells[row, 1].Style.Font.Size = 8.5f;
                        ws.Cells[row, 1].Style.Font.Color.SetColor(Color.FromArgb(71, 85, 105));
                        ws.Cells[row, 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                        ws.Cells[row, 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(241, 245, 249));
                        ws.Cells[row, 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                        ws.Cells[row, 1].Style.Indent = 1;
                        AplicarBordeDelgado(ws.Cells[row, 1, row, totalCols], Color.FromArgb(203, 213, 225));
                        ws.Row(row).Height = 19;
                        row++;
                        continue;
                    }

                    Color rowBg = def.EsFilaTotal
                        ? Color.FromArgb(254, 249, 195)
                        : (def.EsFilaRet617 ? Color.FromArgb(236, 253, 245) : Color.White);
                    Color rowBorder = def.EsFilaTotal ? Color.FromArgb(234, 179, 8) : Color.FromArgb(226, 232, 240);

                    var cConcepto = ws.Cells[row, 1];
                    cConcepto.Value = def.Concepto;
                    cConcepto.Style.Font.Name = "Calibri";
                    cConcepto.Style.Font.Size = 9;
                    cConcepto.Style.Font.Bold = def.EsFilaTotal || def.EsFilaRet617;
                    cConcepto.Style.Font.Color.SetColor(def.EsFilaRet617 ? Color.FromArgb(6, 95, 70) : Color.FromArgb(15, 23, 42));
                    cConcepto.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    cConcepto.Style.Fill.BackgroundColor.SetColor(rowBg);
                    cConcepto.Style.WrapText = true;
                    cConcepto.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    cConcepto.Style.Indent = 1;
                    AplicarBordeDelgado(cConcepto, rowBorder);
                    cConcepto.Style.Border.Right.Style = ExcelBorderStyle.Medium;
                    cConcepto.Style.Border.Right.Color.SetColor(Color.FromArgb(100, 116, 139));

                    int wrappedLines = Math.Max(1, ((def.Concepto ?? "").Length + 54) / 55);
                    ws.Row(row).Height = Math.Max(20, wrappedLines * 14.5);

                    for (int m = 0; m < periodos.Count; m++)
                    {
                        var p = periodos[m];
                        int c1 = 2 + (m * 5);

                        // 1. Casilla Neto
                        var cellCasN = ws.Cells[row, c1];
                        if (!string.IsNullOrEmpty(def.CasillaNeto))
                        {
                            cellCasN.Value = int.TryParse(def.CasillaNeto, out int nCod) ? (object)nCod : def.CasillaNeto;
                            cellCasN.Style.Font.Name = "Consolas";
                            cellCasN.Style.Font.Size = 9;
                            cellCasN.Style.Font.Bold = true;
                            cellCasN.Style.Font.Color.SetColor(Color.FromArgb(14, 102, 135));
                            cellCasN.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                            cellCasN.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            cellCasN.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            cellCasN.Style.Fill.BackgroundColor.SetColor(def.EsFilaTotal ? rowBg : Color.FromArgb(241, 245, 249));
                            AplicarBordeDelgado(cellCasN, Color.FromArgb(203, 213, 225));
                        }
                        else
                        {
                            cellCasN.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            cellCasN.Style.Fill.BackgroundColor.SetColor(def.EsFilaTotal ? rowBg : Color.FromArgb(248, 250, 252));
                            AplicarBordeDelgado(cellCasN, rowBorder);
                        }

                        // 2. Valor Neto
                        var cellValN = ws.Cells[row, c1 + 1];
                        if (!string.IsNullOrEmpty(def.CasillaNeto))
                        {
                            cellValN.Value = p.ObtenerCasilla(def.CasillaNeto);
                            cellValN.Style.Numberformat.Format = "#,##0.00";
                            cellValN.Style.Font.Size = 9;
                            cellValN.Style.Font.Bold = def.EsFilaTotal;
                            cellValN.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                            cellValN.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            cellValN.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            cellValN.Style.Fill.BackgroundColor.SetColor(rowBg);
                            AplicarBordeDelgado(cellValN, rowBorder);
                        }
                        else
                        {
                            cellValN.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            cellValN.Style.Fill.BackgroundColor.SetColor(def.EsFilaTotal ? rowBg : Color.FromArgb(248, 250, 252));
                            AplicarBordeDelgado(cellValN, rowBorder);
                        }

                        // 3. Casilla Impuesto / Liquidación
                        var cellCasI = ws.Cells[row, c1 + 2];
                        if (!string.IsNullOrEmpty(def.CasillaImpuesto))
                        {
                            cellCasI.Value = int.TryParse(def.CasillaImpuesto, out int iCod) ? (object)iCod : def.CasillaImpuesto;
                            cellCasI.Style.Font.Name = "Consolas";
                            cellCasI.Style.Font.Size = 9;
                            cellCasI.Style.Font.Bold = true;
                            cellCasI.Style.Font.Color.SetColor(Color.FromArgb(14, 102, 135));
                            cellCasI.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                            cellCasI.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            cellCasI.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            cellCasI.Style.Fill.BackgroundColor.SetColor(def.EsFilaTotal ? rowBg : Color.FromArgb(241, 245, 249));
                            AplicarBordeDelgado(cellCasI, Color.FromArgb(203, 213, 225));
                        }
                        else
                        {
                            cellCasI.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            cellCasI.Style.Fill.BackgroundColor.SetColor(def.EsFilaTotal ? rowBg : Color.FromArgb(248, 250, 252));
                            AplicarBordeDelgado(cellCasI, rowBorder);
                        }

                        // 4. Valor Impuesto / Liquidación
                        var cellValI = ws.Cells[row, c1 + 3];
                        if (!string.IsNullOrEmpty(def.CasillaImpuesto))
                        {
                            cellValI.Value = p.ObtenerCasilla(def.CasillaImpuesto);
                            cellValI.Style.Numberformat.Format = def.CasillaImpuesto == "563" ? "0.0000" : "#,##0.00";
                            cellValI.Style.Font.Size = 9;
                            cellValI.Style.Font.Bold = def.EsFilaTotal || def.EsFilaRet617;
                            cellValI.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                            cellValI.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            cellValI.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            cellValI.Style.Fill.BackgroundColor.SetColor(rowBg);
                            AplicarBordeDelgado(cellValI, rowBorder);
                        }
                        else
                        {
                            cellValI.Style.Fill.PatternType = ExcelFillStyle.Solid;
                            cellValI.Style.Fill.BackgroundColor.SetColor(def.EsFilaTotal ? rowBg : Color.FromArgb(248, 250, 252));
                            AplicarBordeDelgado(cellValI, rowBorder);
                        }

                        // 5. DIF
                        var cellDif = ws.Cells[row, c1 + 4];
                        cellDif.Style.Fill.PatternType = ExcelFillStyle.Solid;
                        if (def.TieneDif)
                        {
                            decimal valDec = !string.IsNullOrEmpty(def.CasillaImpuesto) ? p.ObtenerCasilla(def.CasillaImpuesto) : p.ObtenerCasilla(def.CasillaNeto);
                            decimal valRec = def.RecalculadoSelector != null ? def.RecalculadoSelector(p) : valDec;
                            decimal dif = Math.Round(valDec - valRec, 2, MidpointRounding.AwayFromZero);

                            cellDif.Value = Math.Abs(dif) < 0.005m ? 0m : dif;
                            cellDif.Style.Numberformat.Format = "#,##0.00;(#,##0.00);\"—\"";
                            cellDif.Style.Font.Size = 9;
                            cellDif.Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;
                            cellDif.Style.VerticalAlignment = ExcelVerticalAlignment.Center;

                            if (Math.Abs(dif) >= 0.01m)
                            {
                                cellDif.Style.Font.Bold = true;
                                if (dif < 0m)
                                {
                                    cellDif.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(254, 242, 242));
                                    cellDif.Style.Font.Color.SetColor(Color.FromArgb(185, 28, 28));
                                }
                                else
                                {
                                    cellDif.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(255, 251, 235));
                                    cellDif.Style.Font.Color.SetColor(Color.FromArgb(180, 83, 9));
                                }
                            }
                            else
                            {
                                cellDif.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(236, 253, 245));
                                cellDif.Style.Font.Color.SetColor(Color.FromArgb(22, 101, 52));
                            }
                            AplicarBordeDelgado(cellDif, Color.FromArgb(203, 213, 225));
                        }
                        else
                        {
                            cellDif.Style.Fill.BackgroundColor.SetColor(def.EsFilaTotal ? rowBg : Color.FromArgb(248, 250, 252));
                            AplicarBordeDelgado(cellDif, rowBorder);
                        }

                        cellDif.Style.Border.Right.Style = ExcelBorderStyle.Medium;
                        cellDif.Style.Border.Right.Color.SetColor(Color.FromArgb(100, 116, 139));
                    }

                    row++;
                }

                int lastDataRow = row - 1;

                ws.Column(1).Width = 58;
                for (int m = 0; m < periodos.Count; m++)
                {
                    int c1 = 2 + (m * 5);
                    ws.Column(c1 + 0).Width = 8.5;
                    ws.Column(c1 + 1).Width = 14.5;
                    ws.Column(c1 + 2).Width = 8.5;
                    ws.Column(c1 + 3).Width = 15.0;
                    ws.Column(c1 + 4).Width = 13.0;
                }

                // Inmovilizar Columna A (conceptos) y Filas 1-5 (encabezados mensuales)
                ws.View.FreezePanes(6, 2);

                // Filtros en la fila 5 (CONCEPTO TRIBUTARIO FORMULARIO 104 | CASILLA | VALOR NETO | CASILLA | IMPUESTO / LIQ | DIF)
                ws.Cells[rowSubHdr, 1, lastDataRow, totalCols].AutoFilter = true;

                // Orientación horizontal y repetición de columna de conceptos y cabeceras en cada página
                ws.PrinterSettings.Orientation = eOrientation.Landscape;
                ws.PrinterSettings.PaperSize = ePaperSize.A4;
                ws.PrinterSettings.TopMargin = 0.4M;
                ws.PrinterSettings.BottomMargin = 0.4M;
                ws.PrinterSettings.LeftMargin = 0.35M;
                ws.PrinterSettings.RightMargin = 0.35M;
                ws.PrinterSettings.RepeatColumns = ws.Cells["A:A"];
                ws.PrinterSettings.RepeatRows = ws.Cells["1:5"];
                if (periodos.Count <= 3)
                {
                    ws.PrinterSettings.FitToPage = true;
                    ws.PrinterSettings.FitToWidth = 1;
                    ws.PrinterSettings.FitToHeight = 1;
                }
                else
                {
                    ws.PrinterSettings.FitToPage = false;
                    ws.PrinterSettings.Scale = 75;
                }

                return package.GetAsByteArray();
            }
        }

        #endregion

        #region 5. Integración Solicitud SRI, Carta CD, ZIP y Mayores

        public static string ObtenerRutaPlantilla(string nombrePlantilla)
        {
            string relativa = "~/baseFormato/" + nombrePlantilla;
            string fisica = System.Web.Hosting.HostingEnvironment.IsHosted ? System.Web.Hosting.HostingEnvironment.MapPath(relativa) : null;
            if (string.IsNullOrEmpty(fisica) || !File.Exists(fisica) || fisica.IndexOf("System32", StringComparison.OrdinalIgnoreCase) >= 0 || fisica.IndexOf("WindowsPowerShell", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                string devRoot = @"c:\Users\ameli\source\repos\CRM\AspxMvc";
                string baseDir = Directory.Exists(devRoot) ? devRoot : AppDomain.CurrentDomain.BaseDirectory;
                fisica = Path.Combine(baseDir, "baseFormato", nombrePlantilla);
            }
            return fisica;
        }

        public static string CalcularMd5(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return string.Empty;
            using (var md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(bytes);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        public static string ConvertirNumeroALetras(decimal numero)
        {
            if (numero < 0) numero = Math.Abs(numero);
            long entero = (long)Math.Truncate(numero);
            int centavos = (int)Math.Round((numero - entero) * 100);
            string letras = NumeroEnteroALetras(entero);
            if (string.IsNullOrEmpty(letras)) letras = "CERO";
            return string.Format("{0} DÓLARES CON {1:00}/100", letras, centavos);
        }

        private static string NumeroEnteroALetras(long valor)
        {
            if (valor == 0) return "CERO";
            if (valor == 1) return "UN";

            if (valor >= 1000000000)
            {
                long milesMillones = valor / 1000000000;
                long resto = valor % 1000000000;
                return (milesMillones == 1 ? "MIL MILLONES" : NumeroEnteroALetras(milesMillones) + " MIL MILLONES") + (resto > 0 ? " " + NumeroEnteroALetras(resto) : "");
            }
            if (valor >= 1000000)
            {
                long millones = valor / 1000000;
                long resto = valor % 1000000;
                return (millones == 1 ? "UN MILLÓN" : NumeroEnteroALetras(millones) + " MILLONES") + (resto > 0 ? " " + NumeroEnteroALetras(resto) : "");
            }
            if (valor >= 1000)
            {
                long miles = valor / 1000;
                long resto = valor % 1000;
                return (miles == 1 ? "MIL" : NumeroEnteroALetras(miles) + " MIL") + (resto > 0 ? " " + NumeroEnteroALetras(resto) : "");
            }
            if (valor >= 100)
            {
                long centenas = valor / 100;
                long resto = valor % 100;
                string cStr = "";
                switch (centenas)
                {
                    case 1: cStr = resto == 0 ? "CIEN" : "CIENTO"; break;
                    case 2: cStr = "DOSCIENTOS"; break;
                    case 3: cStr = "TRESCIENTOS"; break;
                    case 4: cStr = "CUATROCIENTOS"; break;
                    case 5: cStr = "QUINIENTOS"; break;
                    case 6: cStr = "SEISCIENTOS"; break;
                    case 7: cStr = "SETECIENTOS"; break;
                    case 8: cStr = "OCHOCIENTOS"; break;
                    case 9: cStr = "NOVECIENTOS"; break;
                }
                return cStr + (resto > 0 ? " " + NumeroEnteroALetras(resto) : "");
            }
            if (valor >= 20)
            {
                long decenas = valor / 10;
                long resto = valor % 10;
                string dStr = "";
                switch (decenas)
                {
                    case 2: dStr = resto == 0 ? "VEINTE" : "VEINTI" + UnidadesALetras(resto); return dStr;
                    case 3: dStr = "TREINTA"; break;
                    case 4: dStr = "CUARENTA"; break;
                    case 5: dStr = "CINCUENTA"; break;
                    case 6: dStr = "SESENTA"; break;
                    case 7: dStr = "SETENTA"; break;
                    case 8: dStr = "OCHENTA"; break;
                    case 9: dStr = "NOVENTA"; break;
                }
                return dStr + (resto > 0 ? " Y " + UnidadesALetras(resto) : "");
            }

            switch (valor)
            {
                case 10: return "DIEZ";
                case 11: return "ONCE";
                case 12: return "DOCE";
                case 13: return "TRECE";
                case 14: return "CATORCE";
                case 15: return "QUINCE";
                case 16: return "DIECISÉIS";
                case 17: return "DIECISIETE";
                case 18: return "DIECIOCHO";
                case 19: return "DIECINUEVE";
                default: return UnidadesALetras(valor);
            }
        }

        private static string UnidadesALetras(long u)
        {
            switch (u)
            {
                case 1: return "UN";
                case 2: return "DOS";
                case 3: return "TRES";
                case 4: return "CUATRO";
                case 5: return "CINCO";
                case 6: return "SEIS";
                case 7: return "SIETE";
                case 8: return "OCHO";
                case 9: return "NUEVE";
                default: return "";
            }
        }

        private static void ProcesarCamposMergeXml(XDocument xdoc, XNamespace w, Dictionary<string, string> fieldValues)
        {
            if (xdoc == null || fieldValues == null) return;

            // 1. Campos simples: <w:fldSimple w:instr="MERGEFIELD NOMBRE">
            var fldSimples = xdoc.Descendants(w + "fldSimple").ToList();
            foreach (var fld in fldSimples)
            {
                string instr = (string)fld.Attribute(w + "instr") ?? string.Empty;
                var match = Regex.Match(instr, @"MERGEFIELD\s+([^\s\\]+)", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    string fieldName = match.Groups[1].Value.Trim();
                    string replacement;
                    if (fieldValues.TryGetValue(fieldName, out replacement))
                    {
                        var rPr = fld.Descendants(w + "rPr").FirstOrDefault();
                        var newRun = new XElement(w + "r");
                        if (rPr != null) newRun.Add(new XElement(rPr));
                        var t = new XElement(w + "t", replacement ?? string.Empty);
                        t.SetAttributeValue(XNamespace.Xml + "space", "preserve");
                        newRun.Add(t);
                        fld.ReplaceWith(newRun);
                    }
                }
            }

            // 2. Campos complejos: <w:fldChar begin> ... <w:instrText> MERGEFIELD ... </w:instrText> ... <w:fldChar separate> ... <w:t> ... <w:fldChar end>
            var instrElements = xdoc.Descendants(w + "instrText").ToList();
            foreach (var instr in instrElements)
            {
                string text = instr.Value ?? string.Empty;
                var match = Regex.Match(text, @"MERGEFIELD\s+([^\s\\]+)", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    string fieldName = match.Groups[1].Value.Trim();
                    string replacement;
                    if (fieldValues.TryGetValue(fieldName, out replacement))
                    {
                        var parentRun = instr.Parent;
                        var parentP = parentRun != null ? parentRun.Parent : null;
                        if (parentP != null)
                        {
                            var runs = parentP.Elements(w + "r").ToList();
                            int idxInstr = runs.IndexOf(parentRun);
                            if (idxInstr >= 0)
                            {
                                int idxBegin = -1;
                                for (int i = idxInstr - 1; i >= 0; i--)
                                {
                                    if (runs[i].Elements(w + "fldChar").Any(fc => (string)fc.Attribute(w + "fldCharType") == "begin"))
                                    {
                                        idxBegin = i;
                                        break;
                                    }
                                }

                                int idxSeparate = -1;
                                int idxEnd = -1;
                                for (int i = idxInstr + 1; i < runs.Count; i++)
                                {
                                    if (idxSeparate == -1 && runs[i].Elements(w + "fldChar").Any(fc => (string)fc.Attribute(w + "fldCharType") == "separate"))
                                    {
                                        idxSeparate = i;
                                    }
                                    if (runs[i].Elements(w + "fldChar").Any(fc => (string)fc.Attribute(w + "fldCharType") == "end"))
                                    {
                                        idxEnd = i;
                                        break;
                                    }
                                }

                                if (idxBegin >= 0 && idxEnd > idxBegin)
                                {
                                    XElement rPr = null;
                                    if (idxSeparate >= 0 && idxSeparate < idxEnd)
                                    {
                                        for (int i = idxSeparate + 1; i < idxEnd; i++)
                                        {
                                            rPr = runs[i].Element(w + "rPr");
                                            if (rPr != null) break;
                                        }
                                    }
                                    if (rPr == null && idxInstr >= 0)
                                    {
                                        rPr = runs[idxInstr].Element(w + "rPr");
                                    }

                                    var staticRun = new XElement(w + "r");
                                    if (rPr != null) staticRun.Add(new XElement(rPr));
                                    var t = new XElement(w + "t", replacement ?? string.Empty);
                                    t.SetAttributeValue(XNamespace.Xml + "space", "preserve");
                                    staticRun.Add(t);

                                    runs[idxBegin].ReplaceWith(staticRun);
                                    for (int i = idxBegin + 1; i <= idxEnd; i++)
                                    {
                                        runs[i].Remove();
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private static void AsignarTextoCelda(XElement cell, XNamespace w, string text)
        {
            var p = cell.Element(w + "p");
            if (p == null)
            {
                p = new XElement(w + "p");
                cell.Add(p);
            }

            var pPr = p.Element(w + "pPr");
            var rPr = p.Descendants(w + "rPr").FirstOrDefault();

            p.RemoveNodes();
            if (pPr != null)
            {
                p.Add(new XElement(pPr));
            }

            var r = new XElement(w + "r");
            if (rPr != null)
            {
                r.Add(new XElement(rPr));
            }
            var t = new XElement(w + "t", text ?? string.Empty);
            t.SetAttributeValue(XNamespace.Xml + "space", "preserve");
            r.Add(t);
            p.Add(r);
        }

        public static byte[] GenerarCartaCdDocx(ArrastreConsolidacionDto consolidado, Datos.CLIENTES cliente, ArrastreCartaCdParametrosDto param, List<ArrastreArchivoInventarioDto> archivos, string templatePath = null)
        {
            if (string.IsNullOrEmpty(templatePath))
            {
                templatePath = ObtenerRutaPlantilla("Plantilla_Carta_CD_SRI.docx");
            }
            if (!File.Exists(templatePath))
            {
                throw new FileNotFoundException("No se encontró la plantilla oficial de Carta CD en: " + templatePath);
            }

            byte[] templateBytes = File.ReadAllBytes(templatePath);
            param = param ?? new ArrastreCartaCdParametrosDto();
            archivos = archivos ?? new List<ArrastreArchivoInventarioDto>();
            var seleccionados = archivos.Where(a => a.IncluirEnCd).ToList();

            string representante = !string.IsNullOrEmpty(param.NombreRepresentante) ? param.NombreRepresentante : (cliente != null ? (!string.IsNullOrEmpty(cliente.representante) ? cliente.representante : cliente.nombreRazonSocial) : "REPRESENTANTE LEGAL");
            string cedulaRep = !string.IsNullOrEmpty(param.CedulaRepresentante) ? param.CedulaRepresentante : (cliente != null ? (!string.IsNullOrEmpty(cliente.identificacionRep) ? cliente.identificacionRep : cliente.numeroIdentificacion) : "");
            string razonSocial = !string.IsNullOrEmpty(param.RazonSocial) ? param.RazonSocial : (cliente != null ? cliente.nombreRazonSocial : (consolidado != null ? consolidado.RazonSocialContribuyente : ""));
            string ruc = !string.IsNullOrEmpty(param.RucSujetoPasivo) ? param.RucSujetoPasivo : (cliente != null ? cliente.numeroIdentificacion : (consolidado != null ? consolidado.RucContribuyente : ""));
            string ciudad = !string.IsNullOrEmpty(param.Ciudad) ? param.Ciudad : "Quito";

            bool esPersonaNatural = (consolidado != null && (consolidado.ServicioId == 67 || (consolidado.TipoPersona != null && consolidado.TipoPersona.IndexOf("Natural", StringComparison.OrdinalIgnoreCase) >= 0)))
                || (cliente != null && (cliente.personaNatural == "SI" || cliente.personaNatural == "S"));

            if (esPersonaNatural && string.IsNullOrEmpty(param.CedulaRepresentante) && ruc.Length == 13 && ruc.EndsWith("001"))
            {
                cedulaRep = ruc.Substring(0, 10);
            }

            var fieldValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "NOMBRE", representante },
                { "CEDULA", cedulaRep },
                { "EMPRESA", esPersonaNatural ? string.Empty : razonSocial },
                { "RUC", ruc },
                { "CANTIDAD", seleccionados.Count.ToString() }
            };

            using (var ms = new MemoryStream())
            {
                ms.Write(templateBytes, 0, templateBytes.Length);
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Update, true))
                {
                    var entry = zip.GetEntry("word/document.xml");
                    if (entry != null)
                    {
                        XDocument xdoc;
                        using (var reader = new StreamReader(entry.Open(), Encoding.UTF8))
                        {
                            xdoc = XDocument.Load(reader);
                        }

                        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

                        // 1. Reemplazar campos MERGEFIELD
                        ProcesarCamposMergeXml(xdoc, w, fieldValues);

                        // 2. Reemplazar textos específicos en runs
                        DateTime dtFecha = (param != null && param.Fecha.HasValue) ? param.Fecha.Value : DateTime.Now;
                        string fechaLarga = dtFecha.ToString("dd 'de' MMMM 'de' yyyy", EcCulture);
                        string tramiteTexto = !string.IsNullOrEmpty(param.DescripcionTramite) ? param.DescripcionTramite :
                            string.Format("Devolución de retenciones en la fuente de IVA no compensadas — Períodos {0} a {1}",
                                consolidado != null ? consolidado.PeriodoDesde : "", consolidado != null ? consolidado.PeriodoHasta : "");

                        foreach (var p in xdoc.Descendants(w + "p"))
                        {
                            string pVal = p.Value;
                            if (pVal.IndexOf("Lugar y fecha", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                foreach (var r in p.Elements(w + "r"))
                                {
                                    var t = r.Element(w + "t");
                                    if (t != null)
                                    {
                                        if (t.Value.Trim().Equals("Quito", StringComparison.OrdinalIgnoreCase) || t.Value.Trim().Equals("Guayaquil", StringComparison.OrdinalIgnoreCase))
                                        {
                                            t.Value = "Quito";
                                        }
                                        else if (t.Value.IndexOf("_____") >= 0)
                                        {
                                            t.Value = fechaLarga;
                                        }
                                    }
                                }
                            }
                            else if (pVal.IndexOf("Marca medio", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                foreach (var r in p.Elements(w + "r"))
                                {
                                    var t = r.Element(w + "t");
                                    if (t != null && t.Value.IndexOf("VERBATIM", StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        t.Value = !string.IsNullOrEmpty(param.MarcaMedio) ? param.MarcaMedio : "VERBATIM";
                                    }
                                }
                            }
                            else if (pVal.IndexOf("Tipo medio", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                foreach (var r in p.Elements(w + "r"))
                                {
                                    var t = r.Element(w + "t");
                                    if (t != null && t.Value.Trim() == "CD")
                                    {
                                        t.Value = !string.IsNullOrEmpty(param.TipoMedio) ? param.TipoMedio : "CD-R";
                                    }
                                }
                            }
                            else if (pVal.IndexOf("serie medio magnético", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                foreach (var r in p.Elements(w + "r"))
                                {
                                    var t = r.Element(w + "t");
                                    if (t != null && t.Value.IndexOf("_____") >= 0)
                                    {
                                        t.Value = !string.IsNullOrEmpty(param.SerieMedio) ? (" " + param.SerieMedio) : " S/N";
                                    }
                                }
                            }
                            else if (pVal.IndexOf("trámite o anexo de", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                foreach (var r in p.Elements(w + "r"))
                                {
                                    var t = r.Element(w + "t");
                                    if (t != null && t.Value.IndexOf("_____") >= 0)
                                    {
                                        t.Value = " " + tramiteTexto;
                                    }
                                }
                            }
                            else if (pVal.IndexOf("De conformidad", StringComparison.OrdinalIgnoreCase) >= 0 && pVal.IndexOf("cuyo domicilio es", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                foreach (var r in p.Elements(w + "r"))
                                {
                                    var t = r.Element(w + "t");
                                    if (t != null)
                                    {
                                        if (t.Value.Trim() == "Quito") t.Value = ciudad;
                                        if (esPersonaNatural && t.Value.IndexOf("en calidad de representante legal de", StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            t.Value = " por mis propios derechos, ";
                                        }
                                        if (t.Value.IndexOf("HOLGUIN YEPEZ MARIA IRENE", StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            t.Value = representante;
                                        }
                                        if (t.Value.IndexOf("1710499623", StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            t.Value = cedulaRep;
                                        }
                                        if (t.Value.IndexOf("SEHOLME S.A.", StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            t.Value = esPersonaNatural ? string.Empty : razonSocial;
                                        }
                                        if (t.Value.IndexOf("1792594170001", StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            t.Value = ruc;
                                        }
                                    }
                                }
                            }
                            else if (pVal.IndexOf("Representante legal de", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                foreach (var r in p.Elements(w + "r"))
                                {
                                    var t = r.Element(w + "t");
                                    if (t != null)
                                    {
                                        if (esPersonaNatural && t.Value.IndexOf("Representante legal de", StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            t.Value = "Contribuyente: " + razonSocial;
                                        }
                                        if (t.Value.IndexOf("SEHOLME S.A.", StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            t.Value = razonSocial;
                                        }
                                    }
                                }
                            }
                            else if (pVal.IndexOf("HOLGUIN YEPEZ MARIA IRENE", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                foreach (var r in p.Elements(w + "r"))
                                {
                                    var t = r.Element(w + "t");
                                    if (t != null && t.Value.IndexOf("HOLGUIN YEPEZ MARIA IRENE", StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        t.Value = representante;
                                    }
                                }
                            }
                        }

                        // 3. Poblar tabla de documentos
                        var tbl = xdoc.Descendants(w + "tbl").FirstOrDefault(t => t.Value.IndexOf("MD5", StringComparison.OrdinalIgnoreCase) >= 0);
                        if (tbl != null)
                        {
                            var rows = tbl.Elements(w + "tr").ToList();
                            if (rows.Count >= 3)
                            {
                                var templateRow = new XElement(rows[2]);
                                for (int i = 2; i < rows.Count; i++)
                                {
                                    rows[i].Remove();
                                }

                                foreach (var arch in seleccionados)
                                {
                                    var newRow = new XElement(templateRow);
                                    var cells = newRow.Elements(w + "tc").ToList();
                                    if (cells.Count >= 2)
                                    {
                                        AsignarTextoCelda(cells[0], w, arch.NombreArchivo);
                                        AsignarTextoCelda(cells[1], w, arch.HashMd5);
                                    }
                                    tbl.Add(newRow);
                                }
                            }
                        }

                        // Normalizar colores oscuros a auto para compatibilidad con Dark Mode y Vista Protegida de Word
                        foreach (var colorElem in xdoc.Descendants(w + "color").ToList())
                        {
                            string val = ((string)colorElem.Attribute(w + "val") ?? "").ToUpperInvariant();
                            if (val == "000000" || val == "231F20" || val == "211E1F")
                            {
                                colorElem.SetAttributeValue(w + "val", "auto");
                            }
                        }

                        entry.Delete();
                        var newEntry = zip.CreateEntry("word/document.xml", System.IO.Compression.CompressionLevel.Optimal);
                        using (var writer = new StreamWriter(newEntry.Open(), Encoding.UTF8))
                        {
                            xdoc.Save(writer);
                        }

                        SanitizarCompatibilidadYColoresDocx(zip, w);
                    }
                }
                return ms.ToArray();
            }
        }

        public static string ExtraerCiudadDeDireccion(string direccion, string valorPorDefecto = "Quito")
        {
            if (string.IsNullOrWhiteSpace(direccion)) return valorPorDefecto;
            string d = direccion.ToUpperInvariant();
            if (d.Contains("GUAYAQUIL")) return "Guayaquil";
            if (d.Contains("QUITO")) return "Quito";
            if (d.Contains("CUENCA")) return "Cuenca";
            if (d.Contains("AMBATO")) return "Ambato";
            if (d.Contains("MANTA")) return "Manta";
            if (d.Contains("PORTOVIEJO")) return "Portoviejo";
            if (d.Contains("MACHALA")) return "Machala";
            if (d.Contains("LOJA")) return "Loja";
            if (d.Contains("SANTO DOMINGO")) return "Santo Domingo";
            if (d.Contains("DURAN") || d.Contains("DURÁN")) return "Durán";
            if (d.Contains("SAMBORONDON") || d.Contains("SAMBORONDÓN")) return "Samborondón";
            if (d.Contains("DAULE")) return "Daule";
            if (d.Contains("RIOBAMBA")) return "Riobamba";
            if (d.Contains("IBARRA")) return "Ibarra";
            if (d.Contains("ESMERALDAS")) return "Esmeraldas";
            if (d.Contains("QUEVEDO")) return "Quevedo";
            return valorPorDefecto;
        }

        public static byte[] GenerarSolicitudDevolucionDocx(ArrastreConsolidacionDto consolidado, Datos.CLIENTES cliente, ArrastreSolicitudParametrosDto param, string templatePath = null)
        {
            if (string.IsNullOrEmpty(templatePath))
            {
                templatePath = ObtenerRutaPlantilla("Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx");
            }
            if (!File.Exists(templatePath))
            {
                throw new FileNotFoundException("No se encontró la plantilla oficial de Solicitud de Devolución en: " + templatePath);
            }

            byte[] templateBytes = File.ReadAllBytes(templatePath);
            param = param ?? new ArrastreSolicitudParametrosDto();

            if (cliente == null && consolidado != null)
            {
                int vId = consolidado.VentaId > 0 ? consolidado.VentaId : ArrastreIvaRepository.ObtenerVentaIdDeOrden(consolidado.OrdenId);
                cliente = ArrastreIvaRepository.ObtenerClienteDeVenta(vId);
            }

            bool esPN = (cliente != null && cliente.personaNatural == "SI")
                || (consolidado != null && (consolidado.ServicioId == 67 || (consolidado.TipoPersona != null && consolidado.TipoPersona.IndexOf("Natural", StringComparison.OrdinalIgnoreCase) >= 0)))
                || (templatePath != null && templatePath.IndexOf("PN_No_Obligados", StringComparison.OrdinalIgnoreCase) >= 0);

            string razonSocial = !string.IsNullOrWhiteSpace(param.RazonSocial)
                ? param.RazonSocial
                : (cliente != null ? cliente.nombreRazonSocial : (consolidado != null ? consolidado.RazonSocialContribuyente : ""));

            string ruc = !string.IsNullOrWhiteSpace(param.RucSujetoPasivo)
                ? param.RucSujetoPasivo
                : (cliente != null ? cliente.numeroIdentificacion : (consolidado != null ? consolidado.RucContribuyente : ""));

            string representante;
            string cedulaRep;

            if (esPN)
            {
                representante = !string.IsNullOrWhiteSpace(param.NombreRepresentante)
                    ? param.NombreRepresentante
                    : (!string.IsNullOrWhiteSpace(cliente?.representante) ? cliente.representante : razonSocial);

                cedulaRep = !string.IsNullOrWhiteSpace(param.CedulaRepresentante)
                    ? param.CedulaRepresentante
                    : (!string.IsNullOrWhiteSpace(cliente?.identificacionRep)
                        ? cliente.identificacionRep
                        : (ruc != null && ruc.Length == 13 && ruc.EndsWith("001") ? ruc.Substring(0, 10) : (ruc ?? "")));
            }
            else
            {
                representante = !string.IsNullOrWhiteSpace(param.NombreRepresentante)
                    ? param.NombreRepresentante
                    : (!string.IsNullOrWhiteSpace(cliente?.representante) ? cliente.representante : "");

                cedulaRep = !string.IsNullOrWhiteSpace(param.CedulaRepresentante)
                    ? param.CedulaRepresentante
                    : (!string.IsNullOrWhiteSpace(cliente?.identificacionRep) ? cliente.identificacionRep : "");
            }

            decimal monto = param.MontoSolicitado > 0
                ? param.MontoSolicitado
                : (consolidado != null ? (consolidado.CreditoElegibleArt69 > 0 ? consolidado.CreditoElegibleArt69 : consolidado.SaldoFinalRetenciones617) : 0m);
            string montoLetras = !string.IsNullOrWhiteSpace(param.MontoSolicitadoLetras) ? param.MontoSolicitadoLetras : ConvertirNumeroALetras(monto);
            string montoNumeros = monto.ToString("N2", EcCulture);

            string desdeMes = "Enero";
            string desdeAnio = DateTime.Now.Year.ToString();
            string hastaMes = "Diciembre";
            string hastaAnio = DateTime.Now.Year.ToString();

            if (consolidado != null)
            {
                if (!string.IsNullOrEmpty(consolidado.PeriodoDesde))
                {
                    var partes = consolidado.PeriodoDesde.Split('/');
                    if (partes.Length == 2)
                    {
                        int m, a;
                        if (int.TryParse(partes[0], out m)) desdeMes = EcCulture.DateTimeFormat.GetMonthName(m);
                        if (int.TryParse(partes[1], out a)) desdeAnio = a.ToString();
                    }
                }
                if (!string.IsNullOrEmpty(consolidado.PeriodoHasta))
                {
                    var partes = consolidado.PeriodoHasta.Split('/');
                    if (partes.Length == 2)
                    {
                        int m, a;
                        if (int.TryParse(partes[0], out m)) hastaMes = EcCulture.DateTimeFormat.GetMonthName(m);
                        if (int.TryParse(partes[1], out a)) hastaAnio = a.ToString();
                    }
                }
            }

            if (!string.IsNullOrEmpty(param.PeriodoDesdeMes)) desdeMes = param.PeriodoDesdeMes;
            if (!string.IsNullOrEmpty(param.PeriodoDesdeAnio)) desdeAnio = param.PeriodoDesdeAnio;
            if (!string.IsNullOrEmpty(param.PeriodoHastaMes)) hastaMes = param.PeriodoHastaMes;
            if (!string.IsNullOrEmpty(param.PeriodoHastaAnio)) hastaAnio = param.PeriodoHastaAnio;

            desdeMes = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(desdeMes);
            hastaMes = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(hastaMes);

            string callePrincipal = !string.IsNullOrWhiteSpace(param.CallePrincipal)
                ? param.CallePrincipal
                : (!string.IsNullOrWhiteSpace(param.Direccion) ? param.Direccion : (cliente != null ? (!string.IsNullOrWhiteSpace(cliente.direccion) ? cliente.direccion : cliente.direccionOfi) : ""));

            string ciudad = !string.IsNullOrWhiteSpace(param.Ciudad)
                ? param.Ciudad
                : ExtraerCiudadDeDireccion(callePrincipal, "Quito");

            string parroquia = !string.IsNullOrWhiteSpace(param.Parroquia) ? param.Parroquia : "";
            string sector = !string.IsNullOrWhiteSpace(param.Sector) ? param.Sector : "";
            string interseccion = !string.IsNullOrWhiteSpace(param.Interseccion) ? param.Interseccion : "";
            string casaNo = !string.IsNullOrWhiteSpace(param.CasaNumero) ? param.CasaNumero : "S/N";
            string edificio = !string.IsNullOrWhiteSpace(param.Edificio) ? param.Edificio : "";
            string referencia = !string.IsNullOrWhiteSpace(param.ReferenciaUbicacion)
                ? param.ReferenciaUbicacion
                : (cliente != null ? cliente.referencia : "");

            string telefono = !string.IsNullOrWhiteSpace(param.Telefono)
                ? param.Telefono
                : (cliente != null ? (!string.IsNullOrWhiteSpace(cliente.telefonoConvencional) ? cliente.telefonoConvencional : cliente.celular) : "");

            string celular = !string.IsNullOrWhiteSpace(param.Celular)
                ? param.Celular
                : (cliente != null ? cliente.celular : "");

            string email = !string.IsNullOrWhiteSpace(param.Email)
                ? param.Email
                : (cliente != null ? (!string.IsNullOrWhiteSpace(cliente.correo) ? cliente.correo : cliente.emailOfi) : "");

            var fieldValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "NOMBRE", !string.IsNullOrWhiteSpace(representante) ? representante : "___________________________________" },
                { "CEDULA", !string.IsNullOrWhiteSpace(cedulaRep) ? cedulaRep : "_________________________" },
                { "EMPRESA", !string.IsNullOrWhiteSpace(razonSocial) ? razonSocial : "_________________________" },
                { "RUC", !string.IsNullOrWhiteSpace(ruc) ? ruc : "____________" },
                { "CIUDAD", ciudad },
                { "VALOR_LETRAS", montoLetras },
                { "VALOR_NUMEROS", montoNumeros },
                { "DESDE_MES", desdeMes },
                { "AÑO", desdeAnio },
                { "HASTA_MES", hastaMes },
                { "AÑO1", hastaAnio },
                { "NOTA_DE_CREDITO", param.FormaReintegro == "NOTA_CREDITO" ? "X" : " " },
                { "CORREO", email },
                { "PARROQUIA", parroquia },
                { "SECTOR", sector },
                { "CALLE_PRINCIPAL", callePrincipal },
                { "INTERSECCIÓN", interseccion },
                { "CASA_Nº", casaNo },
                { "EDIFICIO", edificio },
                { "REFERENCIA_DE_UBICACIÓN", referencia },
                { "TELÉFONO", telefono },
                { "CELULAR", celular },
                { "EMAIL", email }
            };

            using (var ms = new MemoryStream())
            {
                ms.Write(templateBytes, 0, templateBytes.Length);
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Update, true))
                {
                    var entry = zip.GetEntry("word/document.xml");
                    if (entry != null)
                    {
                        XDocument xdoc;
                        using (var reader = new StreamReader(entry.Open(), Encoding.UTF8))
                        {
                            xdoc = XDocument.Load(reader);
                        }

                        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

                        // Reemplazar campos MERGEFIELD
                        ProcesarCamposMergeXml(xdoc, w, fieldValues);

                        // Soporte para formato oficial de Persona Natural No Obligada (párrafos estáticos)
                        foreach (var p in xdoc.Descendants(w + "p"))
                        {
                            string pVal = p.Value;
                            if (pVal.IndexOf("Yo,", StringComparison.OrdinalIgnoreCase) >= 0 && pVal.IndexOf("cédula", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                foreach (var r in p.Elements(w + "r"))
                                {
                                    var t = r.Element(w + "t");
                                    if (t != null)
                                    {
                                        if (t.Value.IndexOf("Yo, ___________________________________", StringComparison.OrdinalIgnoreCase) >= 0)
                                            t.Value = "Yo, ___" + representante + "______";
                                        else if (t.Value.IndexOf("(apellidos y nombres completos", StringComparison.OrdinalIgnoreCase) >= 0 || t.Value.Trim() == ")")
                                            t.Value = string.Empty;
                                        else if (t.Value.IndexOf("_________________________", StringComparison.OrdinalIgnoreCase) >= 0)
                                            t.Value = " ___" + cedulaRep + "______";
                                        else if (t.Value.IndexOf("__________________", StringComparison.OrdinalIgnoreCase) >= 0)
                                            t.Value = "__" + ciudad + "_____";
                                    }
                                }
                            }
                            else if (pVal.IndexOf("El valor que estoy solicitando en esta petición", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                foreach (var r in p.Elements(w + "r"))
                                {
                                    var t = r.Element(w + "t");
                                    if (t != null)
                                    {
                                        if (t.Value.IndexOf("____________________________________ dólares americanos ($__________", StringComparison.OrdinalIgnoreCase) >= 0)
                                            t.Value = " _" + montoLetras + "___ dólares americanos ($_" + montoNumeros + "__";
                                        else if (t.Value.IndexOf("desde el mes......……año..............", StringComparison.OrdinalIgnoreCase) >= 0)
                                            t.Value = ", correspondientes a las retenciones que me han sido realizadas desde el mes.." + desdeMes + "…año..." + desdeAnio + ".....";
                                        else if (t.Value.IndexOf("hasta el mes ……………..año...............", StringComparison.OrdinalIgnoreCase) >= 0)
                                            t.Value = "hasta el mes …" + hastaMes + "……..año....." + hastaAnio + "...,";
                                    }
                                }
                            }
                            else if (pVal.IndexOf("Nota de Crédito Desmaterializada", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                foreach (var r in p.Elements(w + "r"))
                                {
                                    var t = r.Element(w + "t");
                                    if (t != null)
                                    {
                                        if (param.FormaReintegro == "NOTA_CREDITO" && t.Value.IndexOf("Nota de Crédito Desmaterializada (___)", StringComparison.OrdinalIgnoreCase) >= 0)
                                            t.Value = t.Value.Replace("(___)", "(_X_)");
                                        else if (param.FormaReintegro == "ACREDITACION_CUENTA" && t.Value.IndexOf("Acreditación en cuenta (___)", StringComparison.OrdinalIgnoreCase) >= 0)
                                            t.Value = t.Value.Replace("(___)", "(_X_)");
                                    }
                                }
                            }
                            else if (pVal.IndexOf("dirección de correo electrónico:", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                foreach (var r in p.Elements(w + "r"))
                                {
                                    var t = r.Element(w + "t");
                                    if (t != null && t.Value.IndexOf("_____________________________________________________", StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        t.Value = t.Value.Replace("_____________________________________________________", "___" + email + "__________");
                                    }
                                }
                            }
                        }

                        // Llenado de tablas comunes (Acreditación, Domicilio, Aclaraciones, Firma)
                        foreach (var tbl in xdoc.Descendants(w + "tbl"))
                        {
                            string tVal = tbl.Value;
                            if (tVal.IndexOf("INFORMACIÓN PARA ACREDITACIÓN EN CUENTA", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                var rows = tbl.Elements(w + "tr").ToList();
                                if (rows.Count >= 5 && param.FormaReintegro == "ACREDITACION_CUENTA")
                                {
                                    var r0 = rows[0].Elements(w + "tc").ToList();
                                    if (r0.Count >= 3 && !string.IsNullOrEmpty(param.InstitucionFinanciera)) AsignarTextoCelda(r0[2], w, param.InstitucionFinanciera);
                                    var r1 = rows[1].Elements(w + "tc").ToList();
                                    if (r1.Count >= 3 && !string.IsNullOrEmpty(param.NumeroCuenta)) AsignarTextoCelda(r1[2], w, param.NumeroCuenta);
                                    var r2 = rows[2].Elements(w + "tc").ToList();
                                    if (r2.Count >= 3)
                                    {
                                        string titular = !string.IsNullOrEmpty(param.TitularCuenta) ? param.TitularCuenta : (!string.IsNullOrEmpty(param.NombreRepresentante) ? param.NombreRepresentante : razonSocial);
                                        if (!string.IsNullOrEmpty(titular)) AsignarTextoCelda(r2[2], w, titular);
                                    }
                                    var r3 = rows[3].Elements(w + "tc").ToList();
                                    if (r3.Count >= 3)
                                    {
                                        string idTitular = !string.IsNullOrEmpty(param.IdentificacionTitular) ? param.IdentificacionTitular : (!string.IsNullOrEmpty(param.CedulaRepresentante) ? param.CedulaRepresentante : ruc);
                                        if (!string.IsNullOrEmpty(idTitular)) AsignarTextoCelda(r3[2], w, idTitular);
                                    }
                                    var r4 = rows[4].Elements(w + "tc").ToList();
                                    if (r4.Count >= 6)
                                    {
                                        bool esAhorro = string.Equals(param.TipoCuenta, "AHORRO", StringComparison.OrdinalIgnoreCase) || string.Equals(param.TipoCuenta, "AHORROS", StringComparison.OrdinalIgnoreCase);
                                        if (esAhorro) AsignarTextoCelda(r4[3], w, "X");
                                        else AsignarTextoCelda(r4[5], w, "X");
                                    }
                                }
                            }
                            else if (tVal.IndexOf("DIRECCIÓN DOMICILIARIA O TRIBUTARIA", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                var rows = tbl.Elements(w + "tr").ToList();
                                if (rows.Count >= 5)
                                {
                                    var r0 = rows[0].Elements(w + "tc").ToList();
                                    if (r0.Count >= 7)
                                    {
                                        if (!string.IsNullOrEmpty(ciudad)) AsignarTextoCelda(r0[2], w, ciudad);
                                        if (!string.IsNullOrEmpty(parroquia)) AsignarTextoCelda(r0[4], w, parroquia);
                                        if (!string.IsNullOrEmpty(param.Barrio)) AsignarTextoCelda(r0[6], w, param.Barrio);
                                    }
                                    var r1 = rows[1].Elements(w + "tc").ToList();
                                    if (r1.Count >= 7)
                                    {
                                        if (!string.IsNullOrEmpty(sector)) AsignarTextoCelda(r1[2], w, sector);
                                        if (!string.IsNullOrEmpty(callePrincipal)) AsignarTextoCelda(r1[4], w, callePrincipal);
                                        if (!string.IsNullOrEmpty(interseccion)) AsignarTextoCelda(r1[6], w, interseccion);
                                    }
                                    var r2 = rows[2].Elements(w + "tc").ToList();
                                    if (r2.Count >= 7)
                                    {
                                        if (!string.IsNullOrEmpty(casaNo)) AsignarTextoCelda(r2[2], w, casaNo);
                                        if (!string.IsNullOrEmpty(edificio)) AsignarTextoCelda(r2[6], w, edificio);
                                    }
                                    var r3 = rows[3].Elements(w + "tc").ToList();
                                    if (r3.Count >= 3)
                                    {
                                        if (!string.IsNullOrEmpty(referencia)) AsignarTextoCelda(r3[2], w, referencia);
                                    }
                                    var r4 = rows[4].Elements(w + "tc").ToList();
                                    if (r4.Count >= 7)
                                    {
                                        if (!string.IsNullOrEmpty(telefono)) AsignarTextoCelda(r4[2], w, telefono);
                                        if (!string.IsNullOrEmpty(celular)) AsignarTextoCelda(r4[4], w, celular);
                                        if (!string.IsNullOrEmpty(email)) AsignarTextoCelda(r4[6], w, email);
                                    }
                                }
                            }
                            else if (tVal.IndexOf("NOMBRE Y APELLIDO", StringComparison.OrdinalIgnoreCase) >= 0 && tVal.IndexOf("aclaraciones", StringComparison.OrdinalIgnoreCase) < 0)
                            {
                                var rows = tbl.Elements(w + "tr").ToList();
                                if (rows.Count >= 2 && !string.IsNullOrEmpty(param.AsesorAclaracionesNombre))
                                {
                                    var r0 = rows[0].Elements(w + "tc").ToList();
                                    if (r0.Count >= 2) AsignarTextoCelda(r0[1], w, param.AsesorAclaracionesNombre);
                                    var r1 = rows[1].Elements(w + "tc").ToList();
                                    if (r1.Count >= 6)
                                    {
                                        if (!string.IsNullOrEmpty(param.AsesorAclaracionesTelefono)) AsignarTextoCelda(r1[1], w, param.AsesorAclaracionesTelefono);
                                        if (!string.IsNullOrEmpty(param.AsesorAclaracionesCelular)) AsignarTextoCelda(r1[3], w, param.AsesorAclaracionesCelular);
                                        if (!string.IsNullOrEmpty(param.AsesorAclaracionesEmail)) AsignarTextoCelda(r1[5], w, param.AsesorAclaracionesEmail);
                                    }
                                }
                            }
                            else if (tVal.IndexOf("Firma de responsabilidad", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                var rows = tbl.Elements(w + "tr").ToList();
                                if (rows.Count >= 5 && !string.IsNullOrEmpty(cedulaRep))
                                {
                                    var r4 = rows[4].Elements(w + "tc").ToList();
                                    if (r4.Count >= 2) AsignarTextoCelda(r4[1], w, cedulaRep);
                                }
                            }
                        }

                        // Reemplazar explicación de presunción si está personalizada
                        if (!string.IsNullOrEmpty(param.ExplicacionNoCompensacion))
                        {
                            foreach (var p in xdoc.Descendants(w + "p"))
                            {
                                if (p.Value.IndexOf("Realizar una explicación de la presunción", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    var runs = p.Elements(w + "r").ToList();
                                    if (runs.Count > 0)
                                    {
                                        var t = runs[0].Element(w + "t");
                                        if (t != null) t.Value = param.ExplicacionNoCompensacion;
                                        for (int i = 1; i < runs.Count; i++)
                                        {
                                            var ot = runs[i].Element(w + "t");
                                            if (ot != null) ot.Value = string.Empty;
                                        }
                                    }
                                }
                            }
                        }

                        // Datos de acreditación en cuenta si aplica
                        if (param.FormaReintegro == "ACREDITACION_CUENTA")
                        {
                            foreach (var p in xdoc.Descendants(w + "p"))
                            {
                                if (p.Value.IndexOf("Acreditación en cuenta", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    foreach (var r in p.Elements(w + "r"))
                                    {
                                        var t = r.Element(w + "t");
                                        if (t != null && t.Value.IndexOf("(___)") >= 0)
                                        {
                                            t.Value = t.Value.Replace("(___)", "( X )");
                                        }
                                    }
                                }
                            }
                        }

                        // Aclaraciones asesor
                        if (!string.IsNullOrEmpty(param.AsesorAclaracionesNombre))
                        {
                            foreach (var p in xdoc.Descendants(w + "p"))
                            {
                                if (p.Value.IndexOf("pedir aclaraciones", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    var nextP = p.ElementsAfterSelf(w + "p").FirstOrDefault();
                                    if (nextP != null && nextP.Value.IndexOf("NOMBRE Y APELLIDO", StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        var t = nextP.Descendants(w + "t").FirstOrDefault();
                                        if (t != null)
                                        {
                                            t.Value = string.Format("Asesor: {0} | Tel: {1} | Cel: {2} | Email: {3}",
                                                param.AsesorAclaracionesNombre,
                                                param.AsesorAclaracionesTelefono ?? "",
                                                param.AsesorAclaracionesCelular ?? "",
                                                param.AsesorAclaracionesEmail ?? "");
                                        }
                                    }
                                }
                            }
                        }

                        // Normalizar colores oscuros a auto para compatibilidad con Dark Mode y Vista Protegida de Word
                        foreach (var colorElem in xdoc.Descendants(w + "color").ToList())
                        {
                            string val = ((string)colorElem.Attribute(w + "val") ?? "").ToUpperInvariant();
                            if (val == "000000" || val == "231F20" || val == "211E1F")
                            {
                                colorElem.SetAttributeValue(w + "val", "auto");
                            }
                        }

                        entry.Delete();
                        var newEntry = zip.CreateEntry("word/document.xml", System.IO.Compression.CompressionLevel.Optimal);
                        using (var writer = new StreamWriter(newEntry.Open(), Encoding.UTF8))
                        {
                            xdoc.Save(writer);
                        }

                        SanitizarCompatibilidadYColoresDocx(zip, w);
                    }
                }
                return ms.ToArray();
            }
        }

        private static void SanitizarCompatibilidadYColoresDocx(ZipArchive zip, XNamespace w)
        {
            try
            {
                // 1. Eliminar recipientData.xml si existe (remanente de combinacion de correspondencia)
                var recipientEntry = zip.GetEntry("word/recipientData.xml");
                if (recipientEntry != null)
                {
                    recipientEntry.Delete();
                }

                // 2. Limpiar relaciones de settings.xml.rels
                var settingsRelsEntry = zip.GetEntry("word/_rels/settings.xml.rels");
                if (settingsRelsEntry != null)
                {
                    XDocument relsDoc;
                    using (var reader = new StreamReader(settingsRelsEntry.Open(), Encoding.UTF8))
                    {
                        relsDoc = XDocument.Load(reader);
                    }
                    XNamespace relNs = "http://schemas.openxmlformats.org/package/2006/relationships";
                    var toRemoveRels = relsDoc.Descendants(relNs + "Relationship")
                        .Where(r => {
                            string target = (string)r.Attribute("Target") ?? "";
                            string type = (string)r.Attribute("Type") ?? "";
                            return target.IndexOf("recipientData", StringComparison.OrdinalIgnoreCase) >= 0
                                || type.IndexOf("mailMerge", StringComparison.OrdinalIgnoreCase) >= 0;
                        }).ToList();

                    if (toRemoveRels.Count > 0)
                    {
                        foreach (var rel in toRemoveRels) rel.Remove();
                        settingsRelsEntry.Delete();
                        var newRelsEntry = zip.CreateEntry("word/_rels/settings.xml.rels", System.IO.Compression.CompressionLevel.Optimal);
                        using (var writer = new StreamWriter(newRelsEntry.Open(), Encoding.UTF8))
                        {
                            relsDoc.Save(writer);
                        }
                    }
                }

                // 3. Sanitizar settings.xml
                var settingsEntry = zip.GetEntry("word/settings.xml");
                if (settingsEntry != null)
                {
                    XDocument sdoc;
                    using (var reader = new StreamReader(settingsEntry.Open(), Encoding.UTF8))
                    {
                        sdoc = XDocument.Load(reader);
                    }
                    bool modificado = false;

                    // Eliminar w:mailMerge para evitar bloqueo o lienzo vacio al abrir en Word
                    var mailMerges = sdoc.Descendants(w + "mailMerge").ToList();
                    if (mailMerges.Count > 0)
                    {
                        foreach (var mm in mailMerges) mm.Remove();
                        modificado = true;
                    }

                    // Establecer compatibilityMode = 15
                    var compatSetting = sdoc.Descendants(w + "compatSetting")
                        .FirstOrDefault(e => (string)e.Attribute(w + "name") == "compatibilityMode");
                    if (compatSetting != null)
                    {
                        if ((string)compatSetting.Attribute(w + "val") != "15")
                        {
                            compatSetting.SetAttributeValue(w + "val", "15");
                            modificado = true;
                        }
                    }
                    else
                    {
                        var compat = sdoc.Descendants(w + "compat").FirstOrDefault();
                        if (compat != null)
                        {
                            compat.Add(new XElement(w + "compatSetting",
                                new XAttribute(w + "name", "compatibilityMode"),
                                new XAttribute(w + "uri", "http://schemas.microsoft.com/office/word"),
                                new XAttribute(w + "val", "15")));
                            modificado = true;
                        }
                    }

                    // Asegurar vista de impresion (print)
                    var viewElem = sdoc.Descendants(w + "view").FirstOrDefault();
                    if (viewElem == null && sdoc.Root != null)
                    {
                        sdoc.Root.AddFirst(new XElement(w + "view", new XAttribute(w + "val", "print")));
                        modificado = true;
                    }
                    else if (viewElem != null && (string)viewElem.Attribute(w + "val") != "print")
                    {
                        viewElem.SetAttributeValue(w + "val", "print");
                        modificado = true;
                    }

                    if (modificado)
                    {
                        settingsEntry.Delete();
                        var newSEntry = zip.CreateEntry("word/settings.xml", System.IO.Compression.CompressionLevel.Optimal);
                        using (var writer = new StreamWriter(newSEntry.Open(), Encoding.UTF8))
                        {
                            sdoc.Save(writer);
                        }
                    }
                }

                // 4. Sanitizar webSettings.xml
                var webEntry = zip.GetEntry("word/webSettings.xml");
                if (webEntry != null)
                {
                    XDocument wdoc;
                    using (var reader = new StreamReader(webEntry.Open(), Encoding.UTF8))
                    {
                        wdoc = XDocument.Load(reader);
                    }
                    var optBrowser = wdoc.Descendants(w + "optimizeForBrowser").ToList();
                    if (optBrowser.Count > 0)
                    {
                        foreach (var opt in optBrowser) opt.Remove();
                        webEntry.Delete();
                        var newWebEntry = zip.CreateEntry("word/webSettings.xml", System.IO.Compression.CompressionLevel.Optimal);
                        using (var writer = new StreamWriter(newWebEntry.Open(), Encoding.UTF8))
                        {
                            wdoc.Save(writer);
                        }
                    }
                }
            }
            catch
            {
                // Manejo tolerante: no interrumpir la exportacion si la estructura de settings es no estandar
            }
        }

        public static bool ValidarIntegridadSolicitudDocx(byte[] docxBytes, bool esPersonaNatural, out string motivoObservacion)
        {
            motivoObservacion = string.Empty;
            if (docxBytes == null || docxBytes.Length < 1000)
            {
                motivoObservacion = "El archivo se encuentra vacío o no contiene una estructura de documento válida.";
                return false;
            }

            try
            {
                using (var ms = new MemoryStream(docxBytes))
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                {
                    var entry = zip.GetEntry("word/document.xml");
                    if (entry == null)
                    {
                        motivoObservacion = "El paquete DOCX no contiene la parte principal word/document.xml.";
                        return false;
                    }

                    using (var reader = new StreamReader(entry.Open(), Encoding.UTF8))
                    {
                        string xml = reader.ReadToEnd();

                        // 1. Detección de monto solicitado no cuantificado o en cero
                        if (xml.IndexOf("CERO DÓLARES CON 00/100", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            xml.IndexOf("($_0,00__)", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            xml.IndexOf("($_0.00__)", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            motivoObservacion = "El documento registra un monto solicitado de $0.00 (sin cuantificación válida).";
                            return false;
                        }

                        // 2. Detección de placeholder genérico REPRESENTANTE LEGAL en el nombre del compareciente en personas naturales
                        if (esPersonaNatural && (xml.IndexOf("Yo, ___REPRESENTANTE LEGAL", StringComparison.OrdinalIgnoreCase) >= 0 || xml.IndexOf("{{REPRESENTANTE_LEGAL}}", StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            motivoObservacion = "El documento para Persona Natural contiene el texto genérico 'REPRESENTANTE LEGAL' en lugar del nombre del contribuyente.";
                            return false;
                        }

                        // 3. Detección de cédula sin reemplazar
                        if (xml.IndexOf("con cédula de ciudadanía, identidad o pasaporte No. _________", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            motivoObservacion = "El documento no registra la cédula o identificación del compareciente.";
                            return false;
                        }

                        // 4. Detección de etiquetas MERGEFIELD sin resolver
                        if (xml.IndexOf("MERGEFIELD", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            motivoObservacion = "El documento contiene etiquetas MERGEFIELD sin resolver.";
                            return false;
                        }
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                motivoObservacion = "Error al auditar el archivo DOCX: " + ex.Message;
                return false;
            }
        }

        public static byte[] GenerarPaqueteCdZip(int ordenId, List<ArrastreArchivoInventarioDto> archivos)
        {
            if (archivos == null || archivos.Count == 0) return null;
            using (var ms = new MemoryStream())
            {
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
                {
                    var nombresUsados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var arch in archivos.Where(a => a.IncluirEnCd))
                    {
                        byte[] contenido = null;
                        if (!string.IsNullOrEmpty(arch.RutaFisica) && File.Exists(arch.RutaFisica))
                        {
                            contenido = File.ReadAllBytes(arch.RutaFisica);
                        }
                        else
                        {
                            contenido = ArrastreIvaRepository.ObtenerEntregableFisico(ordenId, arch.NombreArchivo);
                        }

                        if (contenido != null && contenido.Length > 0)
                        {
                            string entryName = Path.GetFileName(arch.NombreArchivo);
                            if (nombresUsados.Contains(entryName))
                            {
                                entryName = Path.GetFileNameWithoutExtension(entryName) + "_" + Guid.NewGuid().ToString("N").Substring(0, 4) + Path.GetExtension(entryName);
                            }
                            nombresUsados.Add(entryName);

                            var entry = zip.CreateEntry(entryName, System.IO.Compression.CompressionLevel.Optimal);
                            using (var es = entry.Open())
                            {
                                es.Write(contenido, 0, contenido.Length);
                            }
                        }
                    }
                }
                return ms.ToArray();
            }
        }

        public static void AsegurarEntregablesPersistidos(int ordenId, int ventaId, bool aplicarSociedad = true)
        {
            int targetId = ordenId > 0 ? ordenId : ventaId;
            if (targetId <= 0) return;

            string fRep = string.Format("Reporte_Consolidado_Arrastre_IVA_Orden_{0}.xlsx", targetId);
            if (ArrastreIvaRepository.ObtenerEntregableFisico(targetId, fRep) == null)
            {
                byte[] b = GenerarReporteConsolidadoExcel(targetId, ventaId, aplicarSociedad);
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, fRep, b);
            }

            string fRetXls = string.Format("Listado_Oficial_Retenciones_SRI_Orden_{0}.xlsx", targetId);
            if (ArrastreIvaRepository.ObtenerEntregableFisico(targetId, fRetXls) == null)
            {
                byte[] b = GenerarListadoOficialRetencionesExcel(targetId, ventaId);
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, fRetXls, b);
            }

            string fRetCsv = string.Format("Listado_Oficial_Retenciones_SRI_Orden_{0}.csv", targetId);
            if (ArrastreIvaRepository.ObtenerEntregableFisico(targetId, fRetCsv) == null)
            {
                byte[] b = GenerarListadoOficialRetencionesCsv(targetId, ventaId);
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, fRetCsv, b);
            }

            string f104 = string.Format("Declaraciones_104_Orden_{0}.csv", targetId);
            if (ArrastreIvaRepository.ObtenerEntregableFisico(targetId, f104) == null)
            {
                byte[] b = GenerarDeclaraciones104Csv(targetId, ventaId);
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, f104, b);
            }

            string fMayores = string.Format("Mayores_Contables_IVA_Orden_{0}.xlsx", targetId);
            if (ArrastreIvaRepository.ObtenerEntregableFisico(targetId, fMayores) == null)
            {
                byte[] b = GenerarMayoresContablesExcel(targetId, ventaId);
                ArrastreIvaRepository.GuardarEntregableFisico(targetId, fMayores, b);
            }
        }

        public static string ObtenerRutaPlantillaSolicitud(int servicioId, bool? obligadoContabilidad)
        {
            if (servicioId == 66)
            {
                return ObtenerRutaPlantilla("Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx");
            }
            if (servicioId == 67)
            {
                if (obligadoContabilidad == true)
                {
                    return ObtenerRutaPlantilla("Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx");
                }
                if (obligadoContabilidad == false)
                {
                    return ObtenerRutaPlantilla("Plantilla_Solicitud_Devolucion_SRI_PN_No_Obligados.docx");
                }
                return null;
            }
            return null;
        }

        public static byte[] GenerarSolicitudDevolucionDocx(int ordenId, int ventaId, ArrastreSolicitudParametrosDto param, string templatePath = null, bool aplicarSociedad = true)
        {
            var con = ArrastreIvaConsolidacionService.ConsolidarAnalisis(ordenId, ventaId, aplicarSociedad);
            int targetVenta = ventaId > 0 ? ventaId : ArrastreIvaRepository.ObtenerVentaIdDeOrden(ordenId);
            if (string.IsNullOrEmpty(templatePath))
            {
                int servicioId = 66;
                if (targetVenta > 0)
                {
                    int srv = ArrastreIvaRepository.ObtenerServicioIdDeVenta(targetVenta);
                    if (srv > 0) servicioId = srv;
                }
                bool? obligacion = ArrastreIvaRepository.ObtenerObligacionContable(targetVenta);
                templatePath = ObtenerRutaPlantillaSolicitud(servicioId, obligacion);
            }
            Datos.CLIENTES cliente = ArrastreIvaRepository.ObtenerClienteDeVenta(targetVenta);
            return GenerarSolicitudDevolucionDocx(con, cliente, param, templatePath);
        }

        public static byte[] GenerarCartaCdDocx(int ordenId, int ventaId, ArrastreCartaCdParametrosDto param, string templatePath = null, bool aplicarSociedad = true)
        {
            AsegurarEntregablesPersistidos(ordenId, ventaId, aplicarSociedad);
            var con = ArrastreIvaConsolidacionService.ConsolidarAnalisis(ordenId, ventaId, aplicarSociedad);
            var archivos = ArrastreIvaRepository.ObtenerInventarioArchivosCd(ordenId, ventaId, aplicarSociedad);
            int targetVenta = ventaId > 0 ? ventaId : ArrastreIvaRepository.ObtenerVentaIdDeOrden(ordenId);
            Datos.CLIENTES cliente = ArrastreIvaRepository.ObtenerClienteDeVenta(targetVenta);
            return GenerarCartaCdDocx(con, cliente, param, archivos, templatePath);
        }

        public static byte[] GenerarPaqueteCdZip(int ordenId, int ventaId, bool aplicarSociedad = true)
        {
            AsegurarEntregablesPersistidos(ordenId, ventaId, aplicarSociedad);
            var archivos = ArrastreIvaRepository.ObtenerInventarioArchivosCd(ordenId, ventaId, aplicarSociedad);
            return GenerarPaqueteCdZip(ordenId, archivos);
        }

        public static byte[] GenerarMayoresContablesExcel(int ordenId, int ventaId)
        {
            var repo = new ArrastreIvaRepository();
            int targetId = ordenId > 0 ? ordenId : ventaId;
            var mayores = repo.ObtenerMayores(targetId);

            using (var package = new ExcelPackage())
            {
                var ws = package.Workbook.Worksheets.Add("Mayores_Contables_IVA");
                ws.View.ShowGridLines = true;

                ws.Cells["A1:F1"].Merge = true;
                ws.Cells["A1"].Value = "LIBROS MAYORES CONTABLES DE CUENTAS DE IVA — ORDEN #" + targetId;
                ws.Cells["A1"].Style.Font.Bold = true;
                ws.Cells["A1"].Style.Font.Size = 12;
                ws.Cells["A1"].Style.Font.Color.SetColor(Color.White);
                ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(15, 118, 110));
                ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                int row = 3;
                string[] headers = { "Código Cuenta", "Nombre de la Cuenta", "Saldo Inicial", "Total Débitos", "Total Créditos", "Saldo Final" };
                for (int i = 0; i < headers.Length; i++)
                {
                    ws.Cells[row, i + 1].Value = headers[i];
                    ws.Cells[row, i + 1].Style.Font.Bold = true;
                    ws.Cells[row, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                    ws.Cells[row, i + 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(241, 245, 249));
                    ws.Cells[row, i + 1].Style.Font.Color.SetColor(Color.FromArgb(15, 23, 42));
                    ws.Cells[row, i + 1].Style.Border.BorderAround(ExcelBorderStyle.Thin, Color.FromArgb(203, 213, 225));
                }

                row++;
                if (mayores != null && mayores.Count > 0)
                {
                    foreach (var m in mayores)
                    {
                        ws.Cells[row, 1].Value = m.CodigoCuenta;
                        ws.Cells[row, 2].Value = m.NombreCuenta;
                        ws.Cells[row, 3].Value = m.SaldoInicial;
                        ws.Cells[row, 4].Value = m.Debitos;
                        ws.Cells[row, 5].Value = m.Creditos;
                        ws.Cells[row, 6].Value = m.SaldoFinal;
                        for (int c = 3; c <= 6; c++)
                        {
                            ws.Cells[row, c].Style.Numberformat.Format = "$#,##0.00";
                        }
                        for (int c = 1; c <= 6; c++)
                        {
                            ws.Cells[row, c].Style.Border.BorderAround(ExcelBorderStyle.Thin, Color.FromArgb(226, 232, 240));
                        }
                        row++;
                    }
                }
                else
                {
                    ws.Cells[row, 1].Value = "No se registran movimientos en mayores contables para esta orden.";
                    ws.Cells[string.Format("A{0}:F{0}", row)].Merge = true;
                    ws.Cells[row, 1].Style.Font.Italic = true;
                    ws.Cells[row, 1].Style.Font.Color.SetColor(Color.FromArgb(100, 116, 139));
                }

                ws.Cells[ws.Dimension.Address].AutoFitColumns();
                return package.GetAsByteArray();
            }
        }

        public static byte[] GenerarDeclaraciones104Csv(int ordenId, int ventaId)
        {
            var repo = new ArrastreIvaRepository();
            int targetId = ordenId > 0 ? ordenId : ventaId;
            var periodos = repo.ObtenerPeriodos(targetId);

            var sb = new StringBuilder();
            sb.AppendLine("ANIO;MES;FORMULARIO_SRI;FECHA_PRESENTACION;TIPO_DECLARACION;DEC411;DEC419;DEC482;DEC499;DEC510;DEC519;DEC563;DEC564;DEC601;DEC602;DEC605;DEC606;DEC609;DEC615;DEC617");
            if (periodos != null)
            {
                foreach (var p in periodos.OrderBy(x => x.Anio).ThenBy(x => x.Mes))
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture,
                        "{0};{1};{2};{3};{4};{5:F2};{6:F2};{7:F2};{8:F2};{9:F2};{10:F2};{11:F4};{12:F2};{13:F2};{14:F2};{15:F2};{16:F2};{17:F2};{18:F2};{19:F2}",
                        p.Anio,
                        p.Mes,
                        p.NumeroFormularioSRI ?? "",
                        p.FechaPresentacionSRI.HasValue ? p.FechaPresentacionSRI.Value.ToString("yyyy-MM-dd") : "",
                        p.TipoDeclaracion ?? "ORIGINAL",
                        p.Dec411, p.Dec419, p.Dec482, p.Dec499, p.Dec510, p.Dec519,
                        p.Dec563, p.Dec564, p.Dec601, p.Dec602, p.Dec605, p.Dec606,
                        p.Dec609, p.Dec615, p.Dec617);
                    sb.AppendLine();
                }
            }

            byte[] utf8Bytes = Encoding.UTF8.GetBytes(sb.ToString());
            byte[] bom = Encoding.UTF8.GetPreamble();
            byte[] result = new byte[bom.Length + utf8Bytes.Length];
            Buffer.BlockCopy(bom, 0, result, 0, bom.Length);
            Buffer.BlockCopy(utf8Bytes, 0, result, bom.Length, utf8Bytes.Length);
            return result;
        }

        #endregion
    }
}
