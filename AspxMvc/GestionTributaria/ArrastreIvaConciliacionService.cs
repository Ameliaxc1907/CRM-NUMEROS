using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AspxMvc.GestionTributaria
{
    public class ArrastreIvaConciliacionService
    {
        private const decimal ToleranciaCentavo = 0.01m;

        /// <summary>
        /// Ejecuta la conciliación tripartita de los 5 rubros contables por cada período:
        /// Declarado (Formulario 104) vs. Levantado SRI (Listado digital) vs. Mayor Contable.
        /// </summary>
        public List<ArrastreConciliacionPeriodoDto> ConciliarCadena(
            List<ArrastrePeriodoDto> periodos,
            List<ArrastreComprobanteDto> comprobantes,
            List<ArrastreCuentaMayorDto> mayores,
            List<ArrastreConciliacionPeriodoDto> conciliacionesExistentes)
        {
            var resultado = new List<ArrastreConciliacionPeriodoDto>();
            if (periodos == null || periodos.Count == 0) return resultado;

            var periodosOrdenados = periodos.OrderBy(p => p.Anio).ThenBy(p => p.Mes).ToList();
            var mayoresList = mayores ?? new List<ArrastreCuentaMayorDto>();
            var compsList = comprobantes ?? new List<ArrastreComprobanteDto>();
            var existList = conciliacionesExistentes ?? new List<ArrastreConciliacionPeriodoDto>();

            // 1. Conciliar comprobantes individuales de retención (XML vs Levantamiento SRI)
            ConciliarComprobantesIndividuales(compsList);

            // 2. Conciliar cada período en los 5 rubros
            foreach (var p in periodosOrdenados)
            {
                var periodoConcil = new ArrastreConciliacionPeriodoDto
                {
                    PeriodoAnio = p.Anio,
                    PeriodoMes = p.Mes,
                    NombrePeriodo = !string.IsNullOrEmpty(p.NombrePeriodo) 
                        ? p.NombrePeriodo 
                        : string.Format("{0} {1}", new CultureInfo("es-EC").DateTimeFormat.GetMonthName(p.Mes), p.Anio)
                };

                // Preservar observaciones y validación previa del asesor si existen
                var prev = existList.FirstOrDefault(e => e.PeriodoAnio == p.Anio && e.PeriodoMes == p.Mes);
                if (prev != null)
                {
                    periodoConcil.ObservacionesAsesor = prev.ObservacionesAsesor;
                    periodoConcil.ValidadoPorAsesor = prev.ValidadoPorAsesor;
                    periodoConcil.FechaValidacion = prev.FechaValidacion;
                    periodoConcil.UsuarioValidaId = prev.UsuarioValidaId;
                }

                // Filtrar comprobantes del período
                var compsMes = compsList.Where(c => c.PeriodoFiscalAnio == p.Anio && c.PeriodoFiscalMes == p.Mes).ToList();
                decimal totalLevantadoRet = compsMes.Sum(c => c.ValorRetenidoTotal);

                // Filtrar mayores del período
                var mayoresMes = mayoresList.Where(m => m.Anio == p.Anio && m.Mes == p.Mes).ToList();

                // -------------------------------------------------------------
                // RUBRO 1: Retenciones en la fuente de IVA efectuadas (Activo)
                // -------------------------------------------------------------
                var mayorRet = mayoresMes.FirstOrDefault(m => m.TipoMayor == TipoMayorContable.RetencionesIva);
                bool mayorRetCargado = mayorRet != null || p.MayorRetenciones.HasValue;
                decimal valDecRet = p.Dec609;
                decimal valMayRet = mayorRet != null 
                    ? (mayorRet.Debitos > 0 ? mayorRet.Debitos : (mayorRet.SaldoFinal != 0 ? mayorRet.SaldoFinal : 0))
                    : (p.MayorRetenciones ?? 0);

                var r1 = new ArrastreConciliacionRubroDto
                {
                    Rubro = "1. Retenciones en la Fuente de IVA",
                    TipoMayor = TipoMayorContable.RetencionesIva,
                    CodigoCuentaContable = mayorRet != null ? mayorRet.CodigoCuenta : "1.1.02 (Estándar)",
                    NombreCuentaContable = mayorRet != null ? mayorRet.NombreCuenta : "Retenciones en la Fuente de IVA",
                    ValorDeclarado = valDecRet,
                    ValorLevantadoSri = totalLevantadoRet,
                    ValorMayor = valMayRet,
                    SaldoInicialMayor = mayorRet?.SaldoInicial ?? 0,
                    DebitosMayor = mayorRet?.Debitos ?? 0,
                    CreditosMayor = mayorRet?.Creditos ?? 0,
                    SaldoFinalMayor = mayorRet?.SaldoFinal ?? 0,
                    DiferenciaDeclaradoVsMayor = Math.Round(valDecRet - valMayRet, 2),
                    DiferenciaDeclaradoVsLevantado = Math.Round(valDecRet - totalLevantadoRet, 2),
                    DiferenciaLevantadoVsMayor = Math.Round(totalLevantadoRet - valMayRet, 2),
                    ArchivoOrigen = mayorRet?.ArchivoOrigen ?? "Mayor Retenciones IVA",
                    MayorCargado = mayorRetCargado,
                    OrigenFuente = mayorRet != null ? "Mayor Contable (" + mayorRet.ArchivoOrigen + ")" : (p.MayorRetenciones.HasValue ? "Mayor Contable" : "PENDIENTE DE CARGA")
                };

                bool r1Ok;
                if (!mayorRetCargado)
                {
                    r1.EstadoConciliacion = EstadoConciliacionEnum.Pendiente;
                    r1Ok = false;
                }
                else
                {
                    r1Ok = Math.Abs(r1.DiferenciaDeclaradoVsMayor) <= ToleranciaCentavo &&
                           Math.Abs(r1.DiferenciaDeclaradoVsLevantado) <= ToleranciaCentavo &&
                           Math.Abs(r1.DiferenciaLevantadoVsMayor) <= ToleranciaCentavo;
                    r1.EstadoConciliacion = r1Ok ? EstadoConciliacionEnum.Conciliado : EstadoConciliacionEnum.ConDiferencias;
                }
                periodoConcil.Rubros.Add(r1);

                // -------------------------------------------------------------
                // RUBRO 2: IVA Ventas (Débito Fiscal)
                // -------------------------------------------------------------
                var mayorVentas = mayoresMes.FirstOrDefault(m => m.TipoMayor == TipoMayorContable.IvaVentas);
                bool mayorVentasCargado = mayorVentas != null || p.MayorDebitoVentas.HasValue;
                decimal valDecVentas = p.Dec499;
                decimal valMayVentas = mayorVentas != null
                    ? (mayorVentas.Creditos > 0 ? mayorVentas.Creditos : (mayorVentas.SaldoFinal != 0 ? mayorVentas.SaldoFinal : 0))
                    : (p.MayorDebitoVentas ?? 0);

                var r2 = new ArrastreConciliacionRubroDto
                {
                    Rubro = "2. IVA Ventas (Débito Fiscal)",
                    TipoMayor = TipoMayorContable.IvaVentas,
                    CodigoCuentaContable = mayorVentas != null ? mayorVentas.CodigoCuenta : "2.1.07 (Estándar)",
                    NombreCuentaContable = mayorVentas != null ? mayorVentas.NombreCuenta : "IVA en Ventas / Débito Fiscal",
                    ValorDeclarado = valDecVentas,
                    ValorLevantadoSri = 0,
                    ValorMayor = valMayVentas,
                    SaldoInicialMayor = mayorVentas?.SaldoInicial ?? 0,
                    DebitosMayor = mayorVentas?.Debitos ?? 0,
                    CreditosMayor = mayorVentas?.Creditos ?? 0,
                    SaldoFinalMayor = mayorVentas?.SaldoFinal ?? 0,
                    DiferenciaDeclaradoVsMayor = Math.Round(valDecVentas - valMayVentas, 2),
                    DiferenciaDeclaradoVsLevantado = 0,
                    DiferenciaLevantadoVsMayor = 0,
                    ArchivoOrigen = mayorVentas?.ArchivoOrigen ?? "Mayor IVA Ventas",
                    MayorCargado = mayorVentasCargado,
                    OrigenFuente = mayorVentas != null ? "Mayor Contable (" + mayorVentas.ArchivoOrigen + ")" : (p.MayorDebitoVentas.HasValue ? "Mayor Contable" : "PENDIENTE DE CARGA")
                };

                bool r2Ok;
                if (!mayorVentasCargado)
                {
                    r2.EstadoConciliacion = EstadoConciliacionEnum.Pendiente;
                    r2Ok = false;
                }
                else
                {
                    r2Ok = Math.Abs(r2.DiferenciaDeclaradoVsMayor) <= ToleranciaCentavo;
                    r2.EstadoConciliacion = r2Ok ? EstadoConciliacionEnum.Conciliado : EstadoConciliacionEnum.ConDiferencias;
                }
                periodoConcil.Rubros.Add(r2);

                // -------------------------------------------------------------
                // RUBRO 3: IVA Compras (Crédito Fiscal Adquisiciones)
                // -------------------------------------------------------------
                var mayorCompras = mayoresMes.FirstOrDefault(m => m.TipoMayor == TipoMayorContable.IvaCompras);
                bool mayorComprasCargado = mayorCompras != null || p.MayorCreditoCompras.HasValue;
                decimal valDecCompras = p.Dec564;
                decimal valMayCompras = mayorCompras != null
                    ? (mayorCompras.Debitos > 0 ? mayorCompras.Debitos : (mayorCompras.SaldoFinal != 0 ? mayorCompras.SaldoFinal : 0))
                    : (p.MayorCreditoCompras ?? 0);

                var r3 = new ArrastreConciliacionRubroDto
                {
                    Rubro = "3. IVA Compras (Crédito Adquisiciones)",
                    TipoMayor = TipoMayorContable.IvaCompras,
                    CodigoCuentaContable = mayorCompras != null ? mayorCompras.CodigoCuenta : "1.1.04 (Estándar)",
                    NombreCuentaContable = mayorCompras != null ? mayorCompras.NombreCuenta : "IVA en Compras / Crédito Fiscal",
                    ValorDeclarado = valDecCompras,
                    ValorLevantadoSri = 0,
                    ValorMayor = valMayCompras,
                    SaldoInicialMayor = mayorCompras?.SaldoInicial ?? 0,
                    DebitosMayor = mayorCompras?.Debitos ?? 0,
                    CreditosMayor = mayorCompras?.Creditos ?? 0,
                    SaldoFinalMayor = mayorCompras?.SaldoFinal ?? 0,
                    DiferenciaDeclaradoVsMayor = Math.Round(valDecCompras - valMayCompras, 2),
                    DiferenciaDeclaradoVsLevantado = 0,
                    DiferenciaLevantadoVsMayor = 0,
                    ArchivoOrigen = mayorCompras?.ArchivoOrigen ?? "Mayor IVA Compras",
                    MayorCargado = mayorComprasCargado,
                    OrigenFuente = mayorCompras != null ? "Mayor Contable (" + mayorCompras.ArchivoOrigen + ")" : (p.MayorCreditoCompras.HasValue ? "Mayor Contable" : "PENDIENTE DE CARGA")
                };

                bool r3Ok;
                if (!mayorComprasCargado)
                {
                    r3.EstadoConciliacion = EstadoConciliacionEnum.Pendiente;
                    r3Ok = false;
                }
                else
                {
                    r3Ok = Math.Abs(r3.DiferenciaDeclaradoVsMayor) <= ToleranciaCentavo;
                    r3.EstadoConciliacion = r3Ok ? EstadoConciliacionEnum.Conciliado : EstadoConciliacionEnum.ConDiferencias;
                }
                periodoConcil.Rubros.Add(r3);

                // -------------------------------------------------------------
                // RUBRO 4: Crédito Tributario por Adquisiciones (Casilla 615 / 605)
                // -------------------------------------------------------------
                var mayorCredAdq = mayoresMes.FirstOrDefault(m => m.TipoMayor == TipoMayorContable.CreditoAdquisiciones);
                bool mayorCredAdqCargado = mayorCredAdq != null;
                decimal valDecCredAdq = p.Dec615 > 0 ? p.Dec615 : (p.SaldoProxAdquisicionesAjustado > 0 ? p.SaldoProxAdquisicionesAjustado : p.Dec605);
                decimal valMayCredAdq = mayorCredAdq != null ? mayorCredAdq.SaldoFinal : 0;

                var r4 = new ArrastreConciliacionRubroDto
                {
                    Rubro = "4. Crédito Tributario Adquisiciones",
                    TipoMayor = TipoMayorContable.CreditoAdquisiciones,
                    CodigoCuentaContable = mayorCredAdq != null ? mayorCredAdq.CodigoCuenta : "1.1.05.01",
                    NombreCuentaContable = mayorCredAdq != null ? mayorCredAdq.NombreCuenta : "Crédito Tributario Adquisiciones",
                    ValorDeclarado = valDecCredAdq,
                    ValorLevantadoSri = 0,
                    ValorMayor = valMayCredAdq,
                    SaldoInicialMayor = mayorCredAdq?.SaldoInicial ?? 0,
                    DebitosMayor = mayorCredAdq?.Debitos ?? 0,
                    CreditosMayor = mayorCredAdq?.Creditos ?? 0,
                    SaldoFinalMayor = mayorCredAdq?.SaldoFinal ?? 0,
                    DiferenciaDeclaradoVsMayor = Math.Round(valDecCredAdq - valMayCredAdq, 2),
                    ArchivoOrigen = mayorCredAdq?.ArchivoOrigen ?? "Mayor Crédito Adquisiciones",
                    MayorCargado = mayorCredAdqCargado,
                    OrigenFuente = mayorCredAdq != null ? "Mayor Contable (" + mayorCredAdq.ArchivoOrigen + ")" : "PENDIENTE DE CARGA"
                };

                bool r4Ok;
                if (!mayorCredAdqCargado)
                {
                    r4.EstadoConciliacion = (valDecCredAdq == 0) ? EstadoConciliacionEnum.Conciliado : EstadoConciliacionEnum.Pendiente;
                    r4Ok = (valDecCredAdq == 0);
                }
                else
                {
                    r4Ok = (valMayCredAdq == 0 && valDecCredAdq == 0) || Math.Abs(r4.DiferenciaDeclaradoVsMayor) <= ToleranciaCentavo;
                    r4.EstadoConciliacion = r4Ok ? EstadoConciliacionEnum.Conciliado : EstadoConciliacionEnum.ConDiferencias;
                }
                periodoConcil.Rubros.Add(r4);

                // -------------------------------------------------------------
                // RUBRO 5: Crédito Tributario por Retenciones (Casilla 617 / 606)
                // -------------------------------------------------------------
                var mayorCredRet = mayoresMes.FirstOrDefault(m => m.TipoMayor == TipoMayorContable.CreditoRetenciones);
                bool mayorCredRetCargado = mayorCredRet != null;
                decimal valDecCredRet = p.Dec617 > 0 ? p.Dec617 : (p.SaldoProxRetencionesAjustado > 0 ? p.SaldoProxRetencionesAjustado : p.Dec606);
                decimal valMayCredRet = mayorCredRet != null ? mayorCredRet.SaldoFinal : 0;

                var r5 = new ArrastreConciliacionRubroDto
                {
                    Rubro = "5. Crédito Tributario Retenciones",
                    TipoMayor = TipoMayorContable.CreditoRetenciones,
                    CodigoCuentaContable = mayorCredRet != null ? mayorCredRet.CodigoCuenta : "1.1.05.02",
                    NombreCuentaContable = mayorCredRet != null ? mayorCredRet.NombreCuenta : "Crédito Tributario Retenciones",
                    ValorDeclarado = valDecCredRet,
                    ValorLevantadoSri = 0,
                    ValorMayor = valMayCredRet,
                    SaldoInicialMayor = mayorCredRet?.SaldoInicial ?? 0,
                    DebitosMayor = mayorCredRet?.Debitos ?? 0,
                    CreditosMayor = mayorCredRet?.Creditos ?? 0,
                    SaldoFinalMayor = mayorCredRet?.SaldoFinal ?? 0,
                    DiferenciaDeclaradoVsMayor = Math.Round(valDecCredRet - valMayCredRet, 2),
                    ArchivoOrigen = mayorCredRet?.ArchivoOrigen ?? "Mayor Crédito Retenciones",
                    MayorCargado = mayorCredRetCargado,
                    OrigenFuente = mayorCredRet != null ? "Mayor Contable (" + mayorCredRet.ArchivoOrigen + ")" : "PENDIENTE DE CARGA"
                };

                bool r5Ok;
                if (!mayorCredRetCargado)
                {
                    r5.EstadoConciliacion = (valDecCredRet == 0) ? EstadoConciliacionEnum.Conciliado : EstadoConciliacionEnum.Pendiente;
                    r5Ok = (valDecCredRet == 0);
                }
                else
                {
                    r5Ok = (valMayCredRet == 0 && valDecCredRet == 0) || Math.Abs(r5.DiferenciaDeclaradoVsMayor) <= ToleranciaCentavo;
                    r5.EstadoConciliacion = r5Ok ? EstadoConciliacionEnum.Conciliado : EstadoConciliacionEnum.ConDiferencias;
                }
                periodoConcil.Rubros.Add(r5);

                // -------------------------------------------------------------
                // ESTADO GLOBAL DEL PERÍODO
                // -------------------------------------------------------------
                bool todosConciliados = r1Ok && r2Ok && r3Ok && r4Ok && r5Ok;
                periodoConcil.TieneDiferenciasSinResolver = !todosConciliados;

                if (todosConciliados)
                {
                    periodoConcil.EstadoGlobalPeriodo = EstadoConciliacionEnum.Conciliado;
                }
                else
                {
                    // Si el asesor validó y documentó la justificación técnica de la diferencia:
                    if (periodoConcil.ValidadoPorAsesor && !string.IsNullOrWhiteSpace(periodoConcil.ObservacionesAsesor))
                    {
                        periodoConcil.EstadoGlobalPeriodo = EstadoConciliacionEnum.Conciliado;
                        periodoConcil.TieneDiferenciasSinResolver = false;
                    }
                    else
                    {
                        periodoConcil.EstadoGlobalPeriodo = EstadoConciliacionEnum.ConDiferencias;
                    }
                }

                resultado.Add(periodoConcil);
            }

            return resultado;
        }

        private void ConciliarComprobantesIndividuales(List<ArrastreComprobanteDto> comps)
        {
            if (comps == null || comps.Count == 0) return;

            foreach (var c in comps)
            {
                if (c.ExisteEnXml && c.ExisteEnLevantamientoSri)
                {
                    if (Math.Abs(c.DiferenciaValorSriVsXml) <= ToleranciaCentavo)
                    {
                        c.EstadoAuditoria = "CONCILIADO";
                        c.ObservacionConciliacion = "Coincide plenamente en XML y Levantamiento SRI.";
                    }
                    else
                    {
                        c.EstadoAuditoria = "DIFERENCIA_VALOR";
                        c.ObservacionConciliacion = string.Format("Diferencia de valor entre XML y SRI: ${0:F2}", c.DiferenciaValorSriVsXml);
                    }
                }
                else if (c.ExisteEnXml)
                {
                    c.ObservacionConciliacion = "Presente en archivo XML del agente.";
                }
                else if (c.ExisteEnLevantamientoSri)
                {
                    c.ObservacionConciliacion = "Presente en archivo de levantamiento digital del SRI.";
                }
            }
        }
    }
}
