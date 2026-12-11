using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AspxMvc.GestionTributaria
{
    public class ArrastreIvaConciliacionService
    {
        private const decimal ToleranciaCentavo = 0.01m;

        public static void ValidarAprobacion(ArrastreComprobanteDto c, string justificacion)
        {
            if (c == null) throw new InvalidOperationException("El comprobante no existe en la orden.");
            if (c.EstadoConciliacion == EstadoConciliacionComprobante.PosibleDuplicado)
                throw new InvalidOperationException("Resuelva el posible duplicado rechazando el registro incorrecto antes de aprobar.");
            if (!c.TieneRespaldo)
                throw new InvalidOperationException("Incorpore el soporte XML, PDF o físico antes de aprobar el comprobante.");
            if (c.ValorRetenidoTotal <= 0 || string.IsNullOrWhiteSpace(c.RucEmisor) || c.RucEmisor.Length != 13 || !c.RucEmisor.All(char.IsDigit))
                throw new InvalidOperationException("Revise el RUC del emisor y el valor retenido; no se pueden aprobar datos incompletos.");
            if (c.PeriodoFiscalAnio <= 0 || c.PeriodoFiscalMes < 1 || c.PeriodoFiscalMes > 12)
                throw new InvalidOperationException("El período fiscal del comprobante no es válido.");
            bool requiereJustificacion =
                c.EstadoAprobacion == EstadoAprobacionComprobante.Rechazado ||
                (c.EstadoConciliacion != EstadoConciliacionComprobante.Conciliado
                 && c.EstadoConciliacion != EstadoConciliacionComprobante.NoIncluidoListado
                 && c.EstadoConciliacion != EstadoConciliacionComprobante.PendienteRevision);
            if (requiereJustificacion && string.IsNullOrWhiteSpace(justificacion))
                throw new InvalidOperationException("Ingrese la justificación técnica antes de aprobar un comprobante con observaciones.");
        }

        public static bool ValidarAprobacionMasiva(ArrastreComprobanteDto c, int anioEsperado, int mesEsperado, out string motivoExclusion)
        {
            motivoExclusion = null;
            if (c == null)
            {
                motivoExclusion = "El comprobante no existe en la orden.";
                return false;
            }
            if (string.Equals(c.EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase)
                || string.Equals(c.EstadoAuditoria, "RECHAZADO", StringComparison.OrdinalIgnoreCase))
            {
                motivoExclusion = "Estado RECHAZADO (no aprobable masivamente).";
                return false;
            }
            if (string.Equals(c.EstadoAuditoria, "ANULADO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(c.EstadoAuditoria, "DESCARTADO", StringComparison.OrdinalIgnoreCase))
            {
                motivoExclusion = "Estado ANULADO/DESCARTADO.";
                return false;
            }
            if (!string.Equals(c.EstadoAprobacion, EstadoAprobacionComprobante.Pendiente, StringComparison.OrdinalIgnoreCase))
            {
                motivoExclusion = string.Format("Estado actual {0} (solo se aprueban PENDIENTE).", c.EstadoAprobacion);
                return false;
            }
            if (anioEsperado > 0 && mesEsperado >= 1 && (c.PeriodoFiscalAnio != anioEsperado || c.PeriodoFiscalMes != mesEsperado))
            {
                motivoExclusion = string.Format("Pertenece a otro período fiscal ({0:D2}/{1}).", c.PeriodoFiscalMes, c.PeriodoFiscalAnio);
                return false;
            }
            if (c.AlertaCaducidad5Anios || string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase))
            {
                motivoExclusion = "Comprobante CADUCADO (> 5 años).";
                return false;
            }
            if (string.Equals(c.EstadoConciliacion, EstadoConciliacionComprobante.PosibleDuplicado, StringComparison.OrdinalIgnoreCase))
            {
                motivoExclusion = "Marcado como POSIBLE_DUPLICADO.";
                return false;
            }
            if (!c.TieneRespaldo)
            {
                motivoExclusion = "Sin respaldo XML, PDF o soporte físico.";
                return false;
            }
            if (c.ValorRetenidoTotal <= 0 || string.IsNullOrWhiteSpace(c.RucEmisor) || c.RucEmisor.Length != 13 || !c.RucEmisor.All(char.IsDigit))
            {
                motivoExclusion = "Datos identificativos incompletos (RUC inválido o valor <= 0).";
                return false;
            }
            if (c.PeriodoFiscalAnio <= 0 || c.PeriodoFiscalMes < 1 || c.PeriodoFiscalMes > 12)
            {
                motivoExclusion = "Período fiscal inválido.";
                return false;
            }
            if (c.EstadoConciliacion != EstadoConciliacionComprobante.Conciliado
                && c.EstadoConciliacion != EstadoConciliacionComprobante.NoIncluidoListado
                && c.EstadoConciliacion != EstadoConciliacionComprobante.PendienteRevision)
            {
                motivoExclusion = string.Format("Inconsistencia de conciliación ({0}) requiere revisión individual.", c.EstadoConciliacion);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Ejecuta la conciliación tripartita de los 5 rubros contables por cada período:
        /// Declarado (Formulario 104) vs. Levantado SRI (Listado digital) vs. Mayor Contable.
        /// </summary>
        public List<ArrastreConciliacionPeriodoDto> ConciliarCadena(
            List<ArrastrePeriodoDto> periodos,
            List<ArrastreComprobanteDto> comprobantes,
            List<ArrastreCuentaMayorDto> mayores,
            List<ArrastreConciliacionPeriodoDto> conciliacionesExistentes,
            bool obligadoContabilidad = true)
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
                decimal totalLevantadoRet = compsMes.Where(c => c.EstadoAprobacion != EstadoAprobacionComprobante.Rechazado).Sum(c => c.ValorRetenidoTotal);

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
                decimal valDecCredAdq = p.Dec615;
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
                decimal valDecCredRet = p.Dec617;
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
                bool retencionesCuadran = Math.Abs(r1.DiferenciaDeclaradoVsLevantado) <= ToleranciaCentavo;
                if (!obligadoContabilidad)
                {
                    foreach (var rubro in periodoConcil.Rubros.Where(r => !r.MayorCargado))
                    {
                        rubro.OrigenFuente = "Mayor opcional";
                        rubro.EstadoConciliacion = EstadoConciliacionEnum.Opcional;
                    }
                    if (!mayorRetCargado && !retencionesCuadran)
                        r1.EstadoConciliacion = EstadoConciliacionEnum.ConDiferencias;
                }

                periodoConcil.HashFuentes = CalcularHashFuentes(p, mayoresMes, compsMes);
                if (prev == null || prev.HashFuentes != periodoConcil.HashFuentes)
                    periodoConcil.ValidadoPorAsesor = false;

                bool todosConciliados = obligadoContabilidad
                    ? r1Ok && r2Ok && r3Ok && r4Ok && r5Ok
                    : retencionesCuadran;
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

        private static string CalcularHashFuentes(ArrastrePeriodoDto p, List<ArrastreCuentaMayorDto> mayores, List<ArrastreComprobanteDto> comps)
        {
            string datos = Newtonsoft.Json.JsonConvert.SerializeObject(new {
                p.SaldoInicialManual, p.DetalleCasillasJson, p.Dec411, p.Dec419, p.Dec482, p.Dec499, p.Dec510, p.Dec519, p.Dec563, p.Dec564,
                p.Dec601, p.Dec602, p.Dec605, p.Dec606, p.Dec609, p.Dec613, p.Dec615, p.Dec617, p.Dec620,
                p.SaldoAnteriorAdquisicionesAjustado, p.SaldoAnteriorRetencionesAjustado,
                Mayores = mayores.OrderBy(m => m.TipoMayor).ThenBy(m => m.CodigoCuenta).Select(m => new {
                    m.TipoMayor, m.CodigoCuenta, m.SaldoInicial, m.Debitos, m.Creditos, m.SaldoFinal }),
                Comprobantes = comps.OrderBy(c => c.Id).Select(c => new {
                    c.Id, c.RucEmisor, c.NumeroComprobanteRetencionFormateado, c.ValorRetenidoTotal,
                    c.ValorRetenidoXml, c.ValorRetenidoSri, c.ValorRetenidoPdf, c.EstadoAuditoria }) });
            using (var sha = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(datos))).Replace("-", "");
        }

        public static void IncorporarFuente(ArrastreComprobanteDto destino, ArrastreComprobanteDto fuente)
        {
            decimal totalAnterior = destino.ValorRetenidoTotal;
            bool teniaXml = destino.ExisteEnXml;
            var anterior = new {
                destino.ValorRetenidoXml, destino.ValorRetenidoSri, destino.ValorRetenidoPdf,
                destino.ExisteEnXml, destino.ExisteEnLevantamientoSri, destino.ExisteEnPdf };

            if (fuente.ExisteEnXml)
            {
                destino.ExisteEnXml = true;
                destino.ValorRetenidoXml = fuente.ValorRetenidoTotal;
                // El XML es la fuente estructurada autoritativa: completa/corrige datos previos de PDF o SRI
                if (!string.IsNullOrWhiteSpace(fuente.RucEmisor)) destino.RucEmisor = fuente.RucEmisor;
                if (!string.IsNullOrWhiteSpace(fuente.RazonSocialEmisor)) destino.RazonSocialEmisor = fuente.RazonSocialEmisor;
                if (!string.IsNullOrWhiteSpace(fuente.EstablecimientoRetencion)) destino.EstablecimientoRetencion = fuente.EstablecimientoRetencion;
                if (!string.IsNullOrWhiteSpace(fuente.PuntoEmisionRetencion)) destino.PuntoEmisionRetencion = fuente.PuntoEmisionRetencion;
                if (!string.IsNullOrWhiteSpace(fuente.SecuencialRetencion)) destino.SecuencialRetencion = fuente.SecuencialRetencion;
                if (fuente.FechaEmisionRetencion > DateTime.MinValue) destino.FechaEmisionRetencion = fuente.FechaEmisionRetencion;
                if (fuente.PeriodoFiscalAnio > 0) destino.PeriodoFiscalAnio = fuente.PeriodoFiscalAnio;
                if (fuente.PeriodoFiscalMes > 0) destino.PeriodoFiscalMes = fuente.PeriodoFiscalMes;
                if (fuente.BaseImponible > 0) destino.BaseImponible = fuente.BaseImponible;
                if (fuente.PorcentajeRetencion > 0) destino.PorcentajeRetencion = fuente.PorcentajeRetencion;
                if (!string.IsNullOrWhiteSpace(fuente.ClaveAccesoSRI)) destino.ClaveAccesoSRI = fuente.ClaveAccesoSRI;
                if (!string.IsNullOrWhiteSpace(fuente.OrigenDato)) destino.OrigenDato = fuente.OrigenDato;
            }
            if (fuente.ExisteEnLevantamientoSri)
            {
                destino.ExisteEnLevantamientoSri = true;
                if (fuente.ValorRetenidoSri.HasValue)
                    destino.ValorRetenidoSri = fuente.ValorRetenidoSri;
                else if (fuente.ValorRetenidoTotal > 0m && !string.Equals(fuente.OrigenDato, "SRI_TXT", StringComparison.OrdinalIgnoreCase))
                    destino.ValorRetenidoSri = fuente.ValorRetenidoTotal;
                // No sobrescribir datos válidos previos; completar únicamente si faltaban
                if (string.IsNullOrWhiteSpace(destino.RucEmisor) && !string.IsNullOrWhiteSpace(fuente.RucEmisor))
                    destino.RucEmisor = fuente.RucEmisor;
                if (string.IsNullOrWhiteSpace(destino.RazonSocialEmisor) && !string.IsNullOrWhiteSpace(fuente.RazonSocialEmisor))
                    destino.RazonSocialEmisor = fuente.RazonSocialEmisor;
                if (string.IsNullOrWhiteSpace(destino.ClaveAccesoSRI) && !string.IsNullOrWhiteSpace(fuente.ClaveAccesoSRI))
                    destino.ClaveAccesoSRI = fuente.ClaveAccesoSRI;
                if (destino.FechaEmisionRetencion <= DateTime.MinValue && fuente.FechaEmisionRetencion > DateTime.MinValue)
                    destino.FechaEmisionRetencion = fuente.FechaEmisionRetencion;
                if (destino.PeriodoFiscalAnio <= 0 && fuente.PeriodoFiscalAnio > 0)
                    destino.PeriodoFiscalAnio = fuente.PeriodoFiscalAnio;
                if (destino.PeriodoFiscalMes <= 0 && fuente.PeriodoFiscalMes > 0)
                    destino.PeriodoFiscalMes = fuente.PeriodoFiscalMes;
            }
            if (fuente.ExisteEnPdf)
            {
                destino.ExisteEnPdf = true;
                if (fuente.ValorRetenidoTotal > 0 || !teniaXml)
                    destino.ValorRetenidoPdf = fuente.ValorRetenidoTotal;
            }

            destino.ValorRetenidoTotal = destino.ValorRetenidoXml ?? destino.ValorRetenidoPdf ?? destino.ValorRetenidoSri ?? fuente.ValorRetenidoTotal;
            if (string.IsNullOrWhiteSpace(destino.OrigenDato)) destino.OrigenDato = fuente.OrigenDato;
            if (!string.IsNullOrWhiteSpace(fuente.ObservacionesAuditoria) &&
                !(destino.ObservacionesAuditoria ?? "").Contains(fuente.ObservacionesAuditoria))
                destino.ObservacionesAuditoria = string.IsNullOrEmpty(destino.ObservacionesAuditoria)
                    ? fuente.ObservacionesAuditoria : destino.ObservacionesAuditoria + " | " + fuente.ObservacionesAuditoria;

            var actual = new {
                destino.ValorRetenidoXml, destino.ValorRetenidoSri, destino.ValorRetenidoPdf,
                destino.ExisteEnXml, destino.ExisteEnLevantamientoSri, destino.ExisteEnPdf };
            if (!anterior.Equals(actual))
            {
                destino.ConciliacionValidadaManualmente = false;
                // Conservar aprobaciones/rechazos previos si no cambió el valor retenido principal
                if (destino.EsAprobado && Math.Abs(destino.ValorRetenidoTotal - totalAnterior) > ToleranciaCentavo)
                    destino.EstadoAuditoria = EstadoAprobacionComprobante.Pendiente;
            }
            ConciliarComprobantesIndividuales(new List<ArrastreComprobanteDto> { destino });
        }

        public static void ConciliarComprobantesIndividuales(List<ArrastreComprobanteDto> comps)
        {
            if (comps == null || comps.Count == 0) return;

            var activos = comps.Where(c => c.EstadoAprobacion != EstadoAprobacionComprobante.Rechazado).ToList();
            Func<ArrastreComprobanteDto, string> firmaDetalle = c => string.Format(
                CultureInfo.InvariantCulture, "{0:0.00}|{1:0.00}|{2:0.00}",
                c.BaseImponible, c.PorcentajeRetencion, c.ValorRetenidoTotal);

            // Caso A vs Caso B: solo marcar POSIBLE_DUPLICADO cuando comparten identificador Y también tienen detalle idéntico
            var seriesDuplicadas = new HashSet<string>(activos
                .GroupBy(c => c.RucEmisor + "|" + c.NumeroComprobanteRetencionFormateado + "|" + firmaDetalle(c))
                .Where(g => g.Count() > 1).Select(g => g.Key));
            var clavesDuplicadas = new HashSet<string>(activos.Where(c => !string.IsNullOrWhiteSpace(c.ClaveAccesoSRI))
                .GroupBy(c => c.ClaveAccesoSRI + "|" + firmaDetalle(c)).Where(g => g.Count() > 1).Select(g => g.Key));
            foreach (var c in comps)
            {
                if (c.EstadoAprobacion == EstadoAprobacionComprobante.Rechazado) continue;
                string detFirma = firmaDetalle(c);
                if (seriesDuplicadas.Contains(c.RucEmisor + "|" + c.NumeroComprobanteRetencionFormateado + "|" + detFirma) ||
                    (!string.IsNullOrWhiteSpace(c.ClaveAccesoSRI) && clavesDuplicadas.Contains(c.ClaveAccesoSRI + "|" + detFirma)))
                {
                    c.EstadoConciliacion = EstadoConciliacionComprobante.PosibleDuplicado;
                    c.ObservacionConciliacion = "Misma clave/número y detalle económico idéntico en varios registros activos. Revise y rechace el duplicado antes de aprobar.";
                    continue;
                }
                if (c.ConciliacionValidadaManualmente) continue;
                if (c.EstadoConciliacion == EstadoConciliacionComprobante.PeriodoPorVerificar) continue;
                var valores = new[] { c.ValorRetenidoXml, c.ValorRetenidoSri, c.ValorRetenidoPdf }
                    .Where(v => v.HasValue).Select(v => v.Value).ToList();
                c.DiferenciaValorSriVsXml = valores.Count > 1 ? valores.Max() - valores.Min() : 0m;
                if (c.DiferenciaValorSriVsXml > ToleranciaCentavo)
                {
                    c.EstadoConciliacion = EstadoConciliacionComprobante.DiferenciaValor;
                    c.ObservacionConciliacion = string.Format("Diferencia entre fuentes XML/SRI/PDF: {0:N2}.", c.DiferenciaValorSriVsXml);
                }
                else if (c.TieneRespaldo && c.ExisteEnLevantamientoSri)
                {
                    c.EstadoConciliacion = EstadoConciliacionComprobante.Conciliado;
                    c.ObservacionConciliacion = !c.ValorRetenidoSri.HasValue && string.Equals(c.OrigenDato, "SRI_TXT", StringComparison.OrdinalIgnoreCase)
                        ? "Listado TXT SRI enlazado y complementado con XML/PDF de sustento."
                        : (c.ValorRetenidoSri.HasValue ? "Importes de las fuentes registradas coinciden." : "Comprobante conciliado con listado TXT SRI (importes económicos provistos por XML/PDF).");
                }
                else if (c.TieneRespaldo)
                {
                    c.EstadoConciliacion = EstadoConciliacionComprobante.NoIncluidoListado;
                    c.ObservacionConciliacion = "Tiene soporte XML/PDF/físico, pendiente de cotejo con listado SRI o justificación del asesor.";
                }
                else if (c.ExisteEnLevantamientoSri)
                {
                    c.EstadoConciliacion = EstadoConciliacionComprobante.SinRespaldo;
                    c.ObservacionConciliacion = !c.ValorRetenidoSri.HasValue && string.Equals(c.OrigenDato, "SRI_TXT", StringComparison.OrdinalIgnoreCase)
                        ? "Listado TXT SRI incorporado (importes no disponibles en TXT; cargar XML/PDF de sustento)."
                        : "Listado SRI sin comprobante XML, PDF o físico de sustento.";
                }
                else
                {
                    c.EstadoConciliacion = EstadoConciliacionComprobante.PendienteRevision;
                    c.ObservacionConciliacion = "El origen anterior no fue registrado. Incorpore nuevamente sus fuentes para revisarlo.";
                }
            }
        }

        /// <summary>
        /// Ejecuta el cotejo y conciliación tripartita exhaustiva: XML vs. Listado SRI vs. Formulario 104 (Casilla 609).
        /// Identifica coincidencias, diferencias de valor, omisiones, posibles duplicados y registra trazabilidad.
        /// </summary>
        public ResultadoConciliacionMultiFuenteDto ConciliarMultiFuente(
            int ordenId,
            List<ArrastrePeriodoDto> periodos,
            List<ArrastreComprobanteDto> comprobantes,
            int usuarioId)
        {
            var resultado = new ResultadoConciliacionMultiFuenteDto();
            resultado.OrdenId = ordenId;

            var comps = comprobantes ?? new List<ArrastreComprobanteDto>();
            var periods = periodos ?? new List<ArrastrePeriodoDto>();
            var repo = new ArrastreIvaRepository();
            int usrId = usuarioId > 0 ? usuarioId : 54;

            var estadosPrevios = comps.ToDictionary(c => c, c => c.EstadoConciliacion + "|" + c.ObservacionConciliacion);
            ConciliarComprobantesIndividuales(comps);
            foreach (var c in comps)
            {
                // Registrar persistencia del movimiento de conciliación técnica si la orden es persistente
                if (usuarioId > 0 && ordenId > 0 && c.Id > 0 &&
                    estadosPrevios[c] != c.EstadoConciliacion + "|" + c.ObservacionConciliacion)
                {
                    repo.RegistrarConciliacionComprobante(ordenId, c.Id, c.EstadoConciliacion, c.ObservacionConciliacion, usrId);
                }

                // Construir DTO de fila de cotejo
                decimal valXml = c.ValorRetenidoXml ?? 0m;
                decimal valSri = c.ValorRetenidoSri ?? 0m;

                var cotejoDto = new ArrastreCotejoComprobanteDto
                {
                    ComprobanteId = c.Id,
                    ClaveAcceso = c.ClaveAccesoSRI,
                    RucEmisor = c.RucEmisor,
                    RazonSocialEmisor = c.RazonSocialEmisor,
                    NumeroComprobante = c.NumeroComprobanteRetencionFormateado,
                    FechaEmision = c.FechaEmisionRetencion,
                    PeriodoFiscalAnio = c.PeriodoFiscalAnio,
                    PeriodoFiscalMes = c.PeriodoFiscalMes,
                    ValorXml = valXml,
                    ValorSri = valSri,
                    DiferenciaValor = c.DiferenciaValorSriVsXml,
                    ExisteEnXml = c.ExisteEnXml,
                    ExisteEnSri = c.ExisteEnLevantamientoSri,
                    EstadoConciliacion = c.EstadoConciliacion,
                    EstadoAprobacion = c.EstadoAuditoria, // CP15: EstadoAuditoria permanece intacto
                    Observaciones = c.ObservacionConciliacion
                };

                resultado.Cotejos.Add(cotejoDto);
            }

            // 3. Conciliación Tripartita Mensual con Formulario 104 (Casilla 609)
            var periodosKeys = new HashSet<string>();
            foreach (var p in periods)
            {
                periodosKeys.Add(string.Format("{0}-{1}", p.Anio, p.Mes));
            }
            foreach (var c in comps)
            {
                if (c.PeriodoFiscalAnio > 0 && c.PeriodoFiscalMes > 0)
                    periodosKeys.Add(string.Format("{0}-{1}", c.PeriodoFiscalAnio, c.PeriodoFiscalMes));
            }

            var periodosKeysOrdenadas = periodosKeys.Select(k => {
                var parts = k.Split('-');
                return new { Anio = int.Parse(parts[0]), Mes = int.Parse(parts[1]) };
            }).OrderBy(x => x.Anio).ThenBy(x => x.Mes).ToList();

            foreach (var pk in periodosKeysOrdenadas)
            {
                int anio = pk.Anio;
                int mes = pk.Mes;

                var p = periods.FirstOrDefault(x => x.Anio == anio && x.Mes == mes);
                decimal val609 = p != null ? p.Dec609 : 0m;
                bool form104Cargado = p != null && (p.Dec609 > 0 || p.Dec499 > 0 || p.Dec564 > 0 || !string.IsNullOrEmpty(p.NumeroFormularioSRI));

                var mesComps = comps.Where(c => c.PeriodoFiscalAnio == anio && c.PeriodoFiscalMes == mes && c.EstadoAprobacion != EstadoAprobacionComprobante.Rechazado).ToList();
                var xmlComps = mesComps.Where(c => c.ExisteEnXml).ToList();
                var sriComps = mesComps.Where(c => c.ExisteEnLevantamientoSri).ToList();

                decimal totXml = xmlComps.Sum(c => c.ValorRetenidoXml ?? 0m);
                decimal totSri = sriComps.Sum(c => c.ValorRetenidoSri ?? 0m);

                decimal difXml104 = Math.Round(totXml - val609, 2);
                decimal difSri104 = Math.Round(totSri - val609, 2);
                decimal difXmlSri = Math.Round(totXml - totSri, 2);

                string estadoPeriodo;
                string obsPeriodo;

                if (!form104Cargado)
                {
                    estadoPeriodo = "PENDIENTE_FORM104";
                    obsPeriodo = "Declaración Formulario 104 no cargada en el sistema para este período.";
                }
                else if (Math.Abs(difXml104) <= ToleranciaCentavo && Math.Abs(difSri104) <= ToleranciaCentavo && Math.Abs(difXmlSri) <= ToleranciaCentavo)
                {
                    estadoPeriodo = "CONCILIADO";
                    obsPeriodo = "Conciliación exacta en Casilla 609, XML y Listado SRI.";
                }
                else
                {
                    estadoPeriodo = "CON_DIFERENCIAS";
                    obsPeriodo = string.Format("Diferencias: XML vs 104: ${0:F2} | SRI vs 104: ${1:F2} | XML vs SRI: ${2:F2}", difXml104, difSri104, difXmlSri);
                }

                string nombreMes = new CultureInfo("es-EC").DateTimeFormat.GetMonthName(mes);
                string nombrePer = string.Format("{0} {1}", char.ToUpper(nombreMes[0]) + nombreMes.Substring(1), anio);

                var perDto = new ArrastreConciliacionTripartitaPeriodoDto
                {
                    Anio = anio,
                    Mes = mes,
                    NombrePeriodo = nombrePer,
                    ValorCasilla609 = val609,
                    Formulario104Cargado = form104Cargado,
                    TotalRetencionesXml = totXml,
                    CantidadComprobantesXml = xmlComps.Count,
                    TotalAprobadoFisico = mesComps.Where(c => c.EsAprobado).Sum(c => c.ValorRetenidoTotal),
                    TotalRetencionesSri = totSri,
                    CantidadComprobantesSri = sriComps.Count,
                    DiferenciaXmlVs104 = difXml104,
                    DiferenciaSriVs104 = difSri104,
                    DiferenciaXmlVsSri = difXmlSri,
                    TotalComprobantesConciliados = mesComps.Count(c => c.EstadoConciliacion == EstadoConciliacionComprobante.Conciliado),
                    TotalComprobantesConDiferencia = mesComps.Count(c => c.EstadoConciliacion == EstadoConciliacionComprobante.DiferenciaValor),
                    TotalComprobantesSinRespaldo = mesComps.Count(c => c.EstadoConciliacion == EstadoConciliacionComprobante.SinRespaldo),
                    TotalComprobantesNoIncluidosListado = mesComps.Count(c => c.EstadoConciliacion == EstadoConciliacionComprobante.NoIncluidoListado),
                    TotalComprobantesPosibleDuplicado = mesComps.Count(c => c.EstadoConciliacion == EstadoConciliacionComprobante.PosibleDuplicado),
                    TotalComprobantesPendientes = mesComps.Count(c => c.EstadoConciliacion == EstadoConciliacionComprobante.PendienteRevision || c.EstadoConciliacion == EstadoConciliacionComprobante.PeriodoPorVerificar),
                    EstadoConciliacionPeriodo = estadoPeriodo,
                    Observaciones = obsPeriodo
                };

                resultado.Periodos.Add(perDto);
            }

            // 4. Totales y métricas globales
            resultado.TotalXml = comps.Count(c => c.ExisteEnXml);
            resultado.TotalSri = comps.Count(c => c.ExisteEnLevantamientoSri);
            resultado.TotalConciliados = comps.Count(c => c.EstadoConciliacion == EstadoConciliacionComprobante.Conciliado);
            resultado.TotalConDiferencias = comps.Count(c => c.EstadoConciliacion == EstadoConciliacionComprobante.DiferenciaValor);
            resultado.TotalSinRespaldo = comps.Count(c => c.EstadoConciliacion == EstadoConciliacionComprobante.SinRespaldo);
            resultado.TotalNoIncluidosListado = comps.Count(c => c.EstadoConciliacion == EstadoConciliacionComprobante.NoIncluidoListado);
            resultado.TotalPosiblesDuplicados = comps.Count(c => c.EstadoConciliacion == EstadoConciliacionComprobante.PosibleDuplicado);
            resultado.TotalPendientesRevision = comps.Count(c => c.EstadoConciliacion == EstadoConciliacionComprobante.PendienteRevision || c.EstadoConciliacion == EstadoConciliacionComprobante.PeriodoPorVerificar);

            resultado.MontoTotalXml = comps.Where(c => c.ExisteEnXml && c.EstadoAprobacion != EstadoAprobacionComprobante.Rechazado).Sum(c => c.ValorRetenidoXml ?? 0m);
            resultado.MontoTotalSri = comps.Where(c => c.ExisteEnLevantamientoSri && c.EstadoAprobacion != EstadoAprobacionComprobante.Rechazado).Sum(c => c.ValorRetenidoSri ?? 0m);
            resultado.MontoTotalDeclarado104 = resultado.Periodos.Sum(p => p.ValorCasilla609);

            return resultado;
        }
    }
}
