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
            res.Conciliaciones = concilService.ConciliarCadena(res.Periodos, res.Comprobantes, mayores, conciliacionesExistentes, obligadoContabilidad);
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
            if (periodosOrdenados[0].SaldoInicialManual.HasValue)
            {
                saldoInicialAdquisiciones = 0m;
                saldoInicialRetenciones = periodosOrdenados[0].SaldoInicialManual.Value;
            }
            var comprobantesValidos = comprobantes != null ? comprobantes.ToList() : new List<ArrastreComprobanteDto>();
            ArrastreIvaConciliacionService.ConciliarComprobantesIndividuales(comprobantesValidos);

            // Validar elegibilidad tributaria y caducidad según Art. 69 LRTI
            foreach (var comp in comprobantesValidos)
            {
                EvaluarElegibilidadYCaducidad(comp, fechaCorteReclamo);
            }

            decimal saldoAdqActual = saldoInicialAdquisiciones;
            decimal saldoRetActual = saldoInicialRetenciones;
            decimal saldoAdqReal = saldoInicialAdquisiciones;
            decimal saldoRetReal = saldoInicialRetenciones;

            int periodosConSaldoAFavor = 0;
            decimal totalDebitoAuditado = 0;
            decimal totalComprasAuditado = 0;
            decimal totalRetencionesAuditadas = 0;

            for (int i = 0; i < periodosOrdenados.Count; i++)
            {
                var p = periodosOrdenados[i];
                p.NumeroPeriodoSecuencia = i + 1;

                // La declaración permanece intacta. El arrastre auditado tiene sus propias aperturas.
                p.SaldoAnteriorAdquisicionesAjustado = saldoAdqActual;
                p.SaldoAnteriorRetencionesAjustado = saldoRetActual;

                // 3. Criterio Prudencial de Auditoría (Ajuste Mayor y Físicos)
                if (obligadoContabilidad && p.MayorDebitoVentas.HasValue)
                    p.BaseDebitoAjustado = Math.Max(p.Dec499, p.MayorDebitoVentas.Value);
                else
                    p.BaseDebitoAjustado = p.Dec499;

                if (obligadoContabilidad && p.MayorCreditoCompras.HasValue)
                    p.BaseCreditoAjustado = Math.Min(p.Dec564, p.MayorCreditoCompras.Value);
                else
                    p.BaseCreditoAjustado = p.Dec564;

                // Sumar única y exclusivamente retenciones expresamente APROBADAS y NO CADUCADAS del período
                var compsPeriodo = comprobantesValidos
                    .Where(c => c.PeriodoFiscalAnio == p.Anio && c.PeriodoFiscalMes == p.Mes)
                    .ToList();

                p.TieneLevantamientoFisico = compsPeriodo.Count > 0;

                var retPeriodo = compsPeriodo
                    .Where(c => c.EsSoporteAprobado &&
                                !c.AlertaCaducidad5Anios && 
                                !string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                p.FisicoRetenciones = retPeriodo.Sum(c => c.ValorRetenidoTotal);

                // Retenciones auditadas del período:
                // Si tiene levantamiento documental: el valor físico es estrictamente p.FisicoRetenciones (únicamente aprobados y vigentes).
                // Si NO tiene levantamiento documental: conserva el criterio prudencial de fallback al declarado en Formulario 104 (Dec609).
                decimal valorFisico = p.TieneLevantamientoFisico ? p.FisicoRetenciones : p.Dec609;

                // Si obligado: MIN(Declarado, Mayor, Físico). Si no obligado: MIN(Declarado, Físico)
                decimal retAuditada;
                if (obligadoContabilidad && p.MayorRetenciones.HasValue)
                    retAuditada = Math.Min(p.Dec609, Math.Min(p.MayorRetenciones.Value, valorFisico));
                else
                    retAuditada = Math.Min(p.Dec609, valorFisico);

                p.RetencionAuditada = retAuditada;

                // Cálculo auditado de impuesto causado y crédito mes
                p.ImpuestoCausadoAjustado = Math.Max(0, p.BaseDebitoAjustado - p.BaseCreditoAjustado);
                p.CreditoMesAjustado = Math.Max(0, p.BaseCreditoAjustado - p.BaseDebitoAjustado);

                // Imputación auditada Adquisiciones (Casilla 615 ajustada)
                p.SaldoProxAdquisicionesAjustado = Math.Max(0, saldoAdqActual - p.ImpuestoCausadoAjustado + p.CreditoMesAjustado);
                decimal deficitAdqAuditado = Math.Max(0, p.ImpuestoCausadoAjustado - p.CreditoMesAjustado - saldoAdqActual);

                // Imputación auditada Retenciones (Casilla 617 ajustada con ajuste 613 y levantamiento)
                p.SaldoProxRetencionesAjustado = Math.Max(0, saldoRetActual - deficitAdqAuditado + retAuditada - p.Dec613) + p.AjusteLevantamiento;
                p.SubtotalPagarAjustado = Math.Max(0, deficitAdqAuditado - saldoRetActual - retAuditada + p.Dec613);

                // Determinar retenciones no compensadas del mes
                decimal deficitRestanteAMes = Math.Max(0, deficitAdqAuditado - Math.Max(0, saldoRetActual - p.Dec613));
                p.RetencionesNoCompensadasMes = Math.Max(0, retAuditada - deficitRestanteAMes);

                // Escenario sin ajuste de mayores (Hoja 7), con la misma evidencia aprobada.
                decimal netoReal = p.Dec499 - p.Dec564;
                decimal deficitReal = Math.Max(0, netoReal - saldoAdqReal);
                saldoAdqReal = Math.Max(0, saldoAdqReal - netoReal);
                saldoRetReal = Math.Max(0, saldoRetReal - deficitReal + Math.Min(p.Dec609, valorFisico) - p.Dec613);
                p.SaldoProxRetencionesReal = saldoRetReal;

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
                ComprobantesValidos = comprobantesValidos.Count(c => c.EsSoporteAprobado && !c.AlertaCaducidad5Anios && !string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase)),
                ComprobantesAlertaCaducidad = comprobantesValidos.Count(c => c.AlertaCaducidad5Anios || string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase)),
                TotalMontoCaducado = comprobantesValidos.Where(c => c.AlertaCaducidad5Anios || string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase)).Sum(c => c.ValorRetenidoTotal),
                TotalComprobantesElegibles = comprobantesValidos.Count(c => string.Equals(c.EstadoElegibilidad, "ELEGIBLE", StringComparison.OrdinalIgnoreCase)),
                TotalComprobantesEnMaduracion = comprobantesValidos.Count(c => string.Equals(c.EstadoElegibilidad, "EN_MADURACION", StringComparison.OrdinalIgnoreCase))
            };

            // Crédito documental disponible: suma de lo no consumido en comprobantes aprobados y vigentes
            resumen.CreditoTotalDisponibleDocumental = comprobantesValidos
                .Where(c => c.EsSoporteAprobado && !c.AlertaCaducidad5Anios && !string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase))
                .Sum(c => c.ValorDisponible);

            // Crédito elegible: comprobantes aprobados con maduración >= 6 meses sin compensar
            resumen.CreditoElegibleArt69 = comprobantesValidos
                .Where(c => string.Equals(c.EstadoElegibilidad, "ELEGIBLE", StringComparison.OrdinalIgnoreCase))
                .Sum(c => c.ValorDisponible);

            resumen.CreditoEnProcesoMaduracion = comprobantesValidos
                .Where(c => string.Equals(c.EstadoElegibilidad, "EN_MADURACION", StringComparison.OrdinalIgnoreCase))
                .Sum(c => c.ValorDisponible);

            resumen.CreditoReservadoOrden = comprobantesValidos.Sum(c => c.ValorReservado);
            resumen.CreditoSolicitadoFormal = comprobantesValidos.Sum(c => c.ValorSolicitado);
            resumen.CreditoDevueltoEfectivo = comprobantesValidos.Sum(c => c.ValorDevuelto);
            resumen.CreditoGlosadoDefinitivo = comprobantesValidos.Sum(c => c.ValorRechazado);
            resumen.CreditoPendienteFuturo = Math.Max(0, resumen.CreditoTotalDisponibleDocumental - resumen.CreditoReservadoOrden - resumen.CreditoSolicitadoFormal);

            resultado.Resumen = resumen;
            return resultado;
        }

        /// <summary>
        /// Aplica el consumo de retenciones mediante el método FIFO (First-In, First-Out).
        /// Asigna débitos de impuesto a las retenciones más antiguas primero.
        /// Respeta estrictamente la soberanía del EstadoAuditoria del asesor.
        /// </summary>
        public void AplicarCompensacionFifo(List<ArrastreComprobanteDto> comprobantes, decimal debitoTotalACensurar)
        {
            if (comprobantes == null || debitoTotalACensurar <= 0)
                return;

            var ordenados = comprobantes
                .Where(c => !string.Equals(c.EstadoAuditoria, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase) && !c.AlertaCaducidad5Anios)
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
                // IMPORTANTE: NO sobrescribir EstadoAuditoria (permanece soberano del asesor)
            }
        }

        /// <summary>
        /// Evalúa la elegibilidad tributaria y caducidad de un comprobante de retención conforme al Art. 69 LRTI.
        /// No modifica la decisión soberana del asesor (EstadoAuditoria) ni la clasificación técnica (EstadoConciliacion).
        /// </summary>
        public static void EvaluarElegibilidadYCaducidad(ArrastreComprobanteDto comp, DateTime fechaCorteReclamo)
        {
            if (comp == null) return;

            if (fechaCorteReclamo == DateTime.MinValue)
                fechaCorteReclamo = DateTime.Today;

            // 1. Determinar fecha base para cómputo de antigüedad (pago efectivo o emisión)
            DateTime fechaBase = comp.FechaPagoEfectiva > DateTime.MinValue ? comp.FechaPagoEfectiva : comp.FechaEmisionRetencion;
            if (fechaBase == DateTime.MinValue)
            {
                comp.EstadoCaducidad = "POR_VERIFICAR";
                comp.EstadoElegibilidad = "PENDIENTE_VERIFICACION";
                comp.MotivoExclusionElegibilidad = "Fecha de emisión y fecha de pago no especificadas";
                comp.FundamentoReglaLegal = "Art. 69 LRTI / RCVRDC Art. 50";
                comp.AlertaCaducidad5Anios = false;
                return;
            }

            comp.FechaCalculoAntiguedad = fechaBase;
            DateTime fechaLimite = fechaBase.AddYears(5);
            comp.FechaLimiteLegal = fechaLimite;

            // 2. Evaluación de Caducidad legal (5 años Art. 69 LRTI)
            if (fechaCorteReclamo > fechaLimite)
            {
                comp.AlertaCaducidad5Anios = true;
                comp.EstadoCaducidad = "CADUCADO";
                comp.EstadoElegibilidad = "CADUCADO";
                comp.MotivoExclusionElegibilidad = string.Format("Excedió el plazo de 5 años previsto en el Art. 69 LRTI (Venció: {0:dd/MM/yyyy})", fechaLimite);
                comp.FundamentoReglaLegal = "Art. 69 LRTI (Segundo inciso)";
                return;
            }
            else
            {
                comp.AlertaCaducidad5Anios = false;
                comp.EstadoCaducidad = "VIGENTE";
            }

            // 3. Evaluación de Período Fiscal
            if (comp.PeriodoFiscalAnio <= 0 || comp.PeriodoFiscalMes <= 0)
            {
                comp.EstadoElegibilidad = "PENDIENTE_VERIFICACION";
                comp.MotivoExclusionElegibilidad = "Período fiscal anual o mensual no asignado";
                comp.FundamentoReglaLegal = "RCVRDC Art. 50";
                return;
            }

            // 4. Evaluación de Aprobación Soberana del Asesor
            if (string.Equals(comp.EstadoAuditoria, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase))
            {
                comp.EstadoElegibilidad = "NO_ELEGIBLE";
                comp.MotivoExclusionElegibilidad = "Comprobante rechazado por el asesor tributario";
                comp.FundamentoReglaLegal = "Criterio de Auditoría de la Orden";
                return;
            }

            if (!comp.EsSoporteAprobado)
            {
                comp.EstadoElegibilidad = "PENDIENTE_APROBACION";
                comp.MotivoExclusionElegibilidad = "Pendiente de aprobación formal del asesor";
                comp.FundamentoReglaLegal = "Regla de Seguridad de la Fila 15 (Hoja 3)";
                return;
            }

            // 5. Evaluación de Maduración (Presunción Art. 69 LRTI)
            int mesesDiferencia = DiferenciaEnMeses(comp.PeriodoFiscalAnio, comp.PeriodoFiscalMes, fechaCorteReclamo.Year, fechaCorteReclamo.Month);
            comp.EsMadurado6Meses = (mesesDiferencia >= 6);

            if (comp.EsMadurado6Meses)
            {
                comp.EstadoElegibilidad = "ELEGIBLE";
                comp.MotivoExclusionElegibilidad = string.Empty;
                comp.FundamentoReglaLegal = "Art. 69 LRTI (Aprobado y madurado >= 6 meses)";
            }
            else
            {
                comp.EstadoElegibilidad = "EN_MADURACION";
                comp.MotivoExclusionElegibilidad = string.Format("Crédito tributario en proceso de maduración ({0} de 6 meses transcurridos)", Math.Max(0, mesesDiferencia));
                comp.FundamentoReglaLegal = "Art. 69 LRTI (Criterio prudencial de maduración continua)";
            }
        }

        private static int DiferenciaEnMeses(int anioOrigen, int mesOrigen, int anioCorte, int mesCorte)
        {
            return ((anioCorte - anioOrigen) * 12) + (mesCorte - mesOrigen);
        }
    }
}
