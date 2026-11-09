using System;
using System.Collections.Generic;
using System.Linq;

namespace AspxMvc.GestionTributaria
{
    public class ArrastreIvaCalculatorService
    {
        public CalculoCadenaResultado ProcesarCadena(
            List<ArrastrePeriodoDto> periodos,
            List<ArrastreComprobanteDto> comprobantes,
            List<ArrastreCuentaMayorDto> mayores,
            List<ArrastreConciliacionPeriodoDto> conciliacionesExistentes,
            decimal saldoInicialAdquisiciones,
            decimal saldoInicialRetenciones,
            bool obligadoContabilidad,
            DateTime fechaCorteReclamo)
        {
            if (periodos != null && mayores != null && mayores.Count > 0)
            {
                foreach (var p in periodos)
                {
                    // 1. Fila 10: IVA Ventas (Débito Fiscal) -> MAX(Dec, Mayor)
                    var mVta = mayores.FirstOrDefault(m => m.Anio == p.Anio && m.Mes == p.Mes && m.TipoMayor == TipoMayorContable.IvaVentas);
                    if (mVta != null)
                        p.MayorDebitoVentas = mVta.Creditos > 0 ? mVta.Creditos : (mVta.Debitos > 0 ? mVta.Debitos : mVta.SaldoFinal);

                    // 2. Fila 11: IVA Compras (Crédito Adquisiciones) -> MIN(Dec, Mayor)
                    var mCom = mayores.FirstOrDefault(m => m.Anio == p.Anio && m.Mes == p.Mes && m.TipoMayor == TipoMayorContable.IvaCompras);
                    if (mCom != null)
                        p.MayorCreditoCompras = mCom.Debitos > 0 ? mCom.Debitos : (mCom.Creditos > 0 ? mCom.Creditos : mCom.SaldoFinal);

                    // 3. Fila 15: Retenciones en la fuente de IVA efectuadas en este período
                    // PRECISIÓN 1: EXCLUSIVAMENTE cuenta RETENCIONES_IVA (del período), NO CREDITO_RETENCIONES (acumulado)
                    var mRet = mayores.FirstOrDefault(m => m.Anio == p.Anio && m.Mes == p.Mes && m.TipoMayor == TipoMayorContable.RetencionesIva);
                    if (mRet != null)
                        p.MayorRetenciones = mRet.Debitos > 0 ? mRet.Debitos : (mRet.Creditos > 0 ? mRet.Creditos : mRet.SaldoFinal);

                    // 4. Fila 16: Saldo crédito tributario para el próximo mes (Cuentas acumuladas de crédito tributario)
                    // PRECISIÓN 1: CREDITO_RETENCIONES y CREDITO_ADQUISICIONES van al saldo correspondiente de la fila 16
                    var mCredRet = mayores.FirstOrDefault(m => m.Anio == p.Anio && m.Mes == p.Mes && m.TipoMayor == TipoMayorContable.CreditoRetenciones);
                    var mCredAdq = mayores.FirstOrDefault(m => m.Anio == p.Anio && m.Mes == p.Mes && m.TipoMayor == TipoMayorContable.CreditoAdquisiciones);
                    if (mCredRet != null || mCredAdq != null)
                    {
                        decimal saldoAcumulado = (mCredRet != null ? mCredRet.SaldoFinal : 0m) + (mCredAdq != null ? mCredAdq.SaldoFinal : 0m);
                        p.MayorSaldoFinal = saldoAcumulado;
                    }
                }
            }

            var res = ProcesarCadena(periodos, comprobantes, saldoInicialAdquisiciones, saldoInicialRetenciones, obligadoContabilidad, fechaCorteReclamo);
            var concilService = new ArrastreIvaConciliacionService();
            res.Conciliaciones = concilService.ConciliarCadena(res.Periodos, res.Comprobantes, mayores, conciliacionesExistentes);
            return res;
        }

        /// <summary>
        /// Ejecuta el recálculo tributario y la auditoría prudencial de la cadena mensual.
        /// Separa estrictamente el fondo de adquisiciones (615) del fondo de retenciones (617).
        /// </summary>
        public CalculoCadenaResultado ProcesarCadena(
            List<ArrastrePeriodoDto> periodos,
            List<ArrastreComprobanteDto> comprobantes,
            decimal saldoInicialAdquisiciones,
            decimal saldoInicialRetenciones,
            bool obligadoContabilidad,
            DateTime fechaCorteReclamo)
        {
            var resultado = new CalculoCadenaResultado();
            if (periodos == null || periodos.Count == 0)
                return resultado;

            // Ordenar cronológicamente
            var periodosOrdenados = periodos.OrderBy(p => p.Anio).ThenBy(p => p.Mes).ToList();
            var comprobantesValidos = comprobantes != null ? comprobantes.ToList() : new List<ArrastreComprobanteDto>();

            // Validar alertas de comprobantes (5 años y maduración 6 meses)
            foreach (var comp in comprobantesValidos)
            {
                // Regla de los 5 años: contada desde la fecha de pago efectiva
                DateTime fechaLimite5Anios = comp.FechaPagoEfectiva.AddYears(5);
                comp.AlertaCaducidad5Anios = (fechaCorteReclamo > fechaLimite5Anios);

                // Regla de los 6 meses individuales: han pasado al menos 6 meses desde el período de origen
                int mesesDiferencia = DiferenciaEnMeses(comp.PeriodoFiscalAnio, comp.PeriodoFiscalMes, fechaCorteReclamo.Year, fechaCorteReclamo.Month);
                comp.EsMadurado6Meses = (mesesDiferencia >= 6);
            }

            decimal saldoAdqActual = saldoInicialAdquisiciones;
            decimal saldoRetActual = saldoInicialRetenciones;

            int periodosConSaldoAFavor = 0;
            decimal totalDebitoAuditado = 0;
            decimal totalComprasAuditado = 0;
            decimal totalRetencionesAuditadas = 0;

            for (int i = 0; i < periodosOrdenados.Count; i++)
            {
                var p = periodosOrdenados[i];
                p.NumeroPeriodoSecuencia = i + 1;

                // 1. Asignar saldos anteriores de apertura
                p.Dec605 = saldoAdqActual;
                p.Dec606 = saldoRetActual;

                // 2. Fórmulas Puras de Formulario 104 (Declaradas en el Formulario)
                decimal decDebitoMes = p.Dec499;
                decimal decCreditoComprasMes = p.Dec564;
                p.Dec601 = Math.Max(0, decDebitoMes - decCreditoComprasMes);
                p.Dec602 = Math.Max(0, decCreditoComprasMes - decDebitoMes);

                // Saldo compras próximo mes Form 104 (Casilla 615)
                p.Dec615 = Math.Max(0, p.Dec605 - p.Dec601 + p.Dec602);
                decimal deficitAdqDec = Math.Max(0, p.Dec601 - p.Dec602 - p.Dec605);

                // Saldo retenciones próximo mes Form 104 (Casilla 617)
                // Fórmula Oficial: MAX(0, Casilla 606 - Déficit_adq + Casilla 609 - Casilla 613)
                p.Dec617 = Math.Max(0, p.Dec606 - deficitAdqDec + p.Dec609 - p.Dec613);

                // Subtotal a pagar Form 104 (Casilla 620)
                p.Dec620 = Math.Max(0, deficitAdqDec - p.Dec606 - p.Dec609 + p.Dec613);

                // 3. Criterio Prudencial de Auditoría (Ajuste Mayor y Físicos)
                if (obligadoContabilidad && p.MayorDebitoVentas.HasValue)
                    p.BaseDebitoAjustado = Math.Max(p.Dec499, p.MayorDebitoVentas.Value);
                else
                    p.BaseDebitoAjustado = p.Dec499;

                if (obligadoContabilidad && p.MayorCreditoCompras.HasValue)
                    p.BaseCreditoAjustado = Math.Min(p.Dec564, p.MayorCreditoCompras.Value);
                else
                    p.BaseCreditoAjustado = p.Dec564;

                // Sumar retenciones físicas del período
                var retPeriodo = comprobantesValidos
                    .Where(c => c.PeriodoFiscalAnio == p.Anio && c.PeriodoFiscalMes == p.Mes && !c.AlertaCaducidad5Anios && c.EstadoAuditoria != EstadoAuditoriaComprobante.Anulado)
                    .ToList();
                p.FisicoRetenciones = retPeriodo.Sum(c => c.ValorRetenidoTotal);

                // Retenciones auditadas del período:
                // Si obligado: MIN(Declarado, Mayor, Físico). Si no obligado: MIN(Declarado, Físico)
                decimal retAuditada;
                if (obligadoContabilidad && p.MayorRetenciones.HasValue)
                    retAuditada = Math.Min(p.Dec609, Math.Min(p.MayorRetenciones.Value, p.FisicoRetenciones > 0 ? p.FisicoRetenciones : p.Dec609));
                else
                    retAuditada = Math.Min(p.Dec609, p.FisicoRetenciones > 0 ? p.FisicoRetenciones : p.Dec609);

                // Cálculo auditado de impuesto causado y crédito mes
                p.ImpuestoCausadoAjustado = Math.Max(0, p.BaseDebitoAjustado - p.BaseCreditoAjustado);
                p.CreditoMesAjustado = Math.Max(0, p.BaseCreditoAjustado - p.BaseDebitoAjustado);

                // Imputación auditada Adquisiciones (Casilla 615 ajustada)
                p.SaldoProxAdquisicionesAjustado = Math.Max(0, p.Dec605 - p.ImpuestoCausadoAjustado + p.CreditoMesAjustado);
                decimal deficitAdqAuditado = Math.Max(0, p.ImpuestoCausadoAjustado - p.CreditoMesAjustado - p.Dec605);

                // Imputación auditada Retenciones (Casilla 617 ajustada con ajuste 613 y levantamiento)
                p.SaldoProxRetencionesAjustado = Math.Max(0, p.Dec606 - deficitAdqAuditado + retAuditada - p.Dec613) + p.AjusteLevantamiento;
                p.SubtotalPagarAjustado = Math.Max(0, deficitAdqAuditado - p.Dec606 - retAuditada + p.Dec613);

                // Determinar retenciones no compensadas del mes
                decimal deficitRestanteAMes = Math.Max(0, deficitAdqAuditado - Math.Max(0, p.Dec606 - p.Dec613));
                p.RetencionesNoCompensadasMes = Math.Max(0, retAuditada - deficitRestanteAMes);

                // Acumuladores
                totalDebitoAuditado += p.BaseDebitoAjustado;
                totalComprasAuditado += p.BaseCreditoAjustado;
                totalRetencionesAuditadas += retAuditada;

                if (p.SaldoProxRetencionesAjustado > 0)
                    periodosConSaldoAFavor++;

                // Trasladar saldos de cierre a apertura del siguiente período
                saldoAdqActual = p.SaldoProxAdquisicionesAjustado;
                saldoRetActual = p.SaldoProxRetencionesAjustado;

                resultado.Periodos.Add(p);
            }

            resultado.Comprobantes = comprobantesValidos;

            // 4. Consolidar Resumen del Trámite
            var resumen = new ArrastreResumenDto
            {
                TotalDebitoFiscalAuditado = totalDebitoAuditado,
                TotalCreditoComprasAuditado = totalComprasAuditado,
                SaldoInicialRetenciones = saldoInicialRetenciones,
                TotalRetencionesRecibidasAuditadas = totalRetencionesAuditadas,
                SaldoTributarioDeclaradoFinCadena = periodosOrdenados.Last().Dec617,
                SaldoTributarioAuditadoFinCadena = periodosOrdenados.Last().SaldoProxRetencionesAjustado,
                CantidadPeriodosConSaldoAFavor = periodosConSaldoAFavor,
                CumplePresuncionSeisMeses = (periodosConSaldoAFavor >= 6),
                TotalComprobantes = comprobantesValidos.Count,
                ComprobantesValidos = comprobantesValidos.Count(c => !c.AlertaCaducidad5Anios && c.EstadoAuditoria != EstadoAuditoriaComprobante.Anulado),
                ComprobantesAlertaCaducidad = comprobantesValidos.Count(c => c.AlertaCaducidad5Anios)
            };

            // Crédito documental disponible: suma de lo no consumido en comprobantes
            resumen.CreditoTotalDisponibleDocumental = comprobantesValidos
                .Where(c => c.EstadoAuditoria != EstadoAuditoriaComprobante.Anulado && !c.AlertaCaducidad5Anios)
                .Sum(c => c.ValorDisponible);

            // Crédito elegible: comprobantes con maduración >= 6 meses sin compensar
            resumen.CreditoElegibleArt69 = comprobantesValidos
                .Where(c => c.EsMadurado6Meses && !c.AlertaCaducidad5Anios && c.EstadoAuditoria != EstadoAuditoriaComprobante.Anulado)
                .Sum(c => c.ValorDisponible);

            resumen.CreditoEnProcesoMaduracion = resumen.CreditoTotalDisponibleDocumental - resumen.CreditoElegibleArt69;
            resumen.CreditoReservadoOrden = comprobantesValidos.Sum(c => c.ValorReservado);
            resumen.CreditoSolicitadoFormal = comprobantesValidos.Sum(c => c.ValorSolicitado);
            resumen.CreditoDevueltoEfectivo = comprobantesValidos.Sum(c => c.ValorDevuelto);
            resumen.CreditoGlosadoDefinitivo = comprobantesValidos.Sum(c => c.ValorRechazado);
            resumen.CreditoPendienteFuturo = resumen.CreditoTotalDisponibleDocumental - resumen.CreditoReservadoOrden - resumen.CreditoSolicitadoFormal;

            resultado.Resumen = resumen;
            return resultado;
        }

        /// <summary>
        /// Aplica el consumo de retenciones mediante el método FIFO (First-In, First-Out).
        /// Asigna débitos de impuesto a las retenciones más antiguas primero.
        /// </summary>
        public void AplicarCompensacionFifo(List<ArrastreComprobanteDto> comprobantes, decimal debitoTotalACensurar)
        {
            if (comprobantes == null || debitoTotalACensurar <= 0)
                return;

            var ordenados = comprobantes
                .Where(c => c.EstadoAuditoria != EstadoAuditoriaComprobante.Anulado)
                .OrderBy(c => c.PeriodoFiscalAnio)
                .ThenBy(c => c.PeriodoFiscalMes)
                .ThenBy(c => c.FechaEmisionRetencion)
                .ToList();

            decimal debitoPendiente = debitoTotalACensurar;

            foreach (var comp in ordenados)
            {
                if (debitoPendiente <= 0)
                    break;

                decimal disponibleEnComprobante = comp.ValorDisponible;
                if (disponibleEnComprobante <= 0)
                    continue;

                if (disponibleEnComprobante <= debitoPendiente)
                {
                    comp.ValorCompensado += disponibleEnComprobante;
                    debitoPendiente -= disponibleEnComprobante;
                }
                else
                {
                    comp.ValorCompensado += debitoPendiente;
                    debitoPendiente = 0;
                }

                if (comp.ValorDisponible == 0)
                    comp.EstadoAuditoria = EstadoAuditoriaComprobante.Compensado;
                else
                    comp.EstadoAuditoria = EstadoAuditoriaComprobante.Validado;
            }
        }

        private static int DiferenciaEnMeses(int anioOrigen, int mesOrigen, int anioCorte, int mesCorte)
        {
            return ((anioCorte - anioOrigen) * 12) + (mesCorte - mesOrigen);
        }
    }
}
