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

        private void ConciliarComprobantesIndividuales(List<ArrastreComprobanteDto> comps)
        {
            if (comps == null || comps.Count == 0) return;

            foreach (var c in comps)
            {
                if (c.ExisteEnXml && c.ExisteEnLevantamientoSri)
                {
                    if (Math.Abs(c.DiferenciaValorSriVsXml) <= ToleranciaCentavo)
                    {
                        c.EstadoConciliacion = EstadoConciliacionComprobante.Conciliado;
                        c.ObservacionConciliacion = "Coincide plenamente en XML y Levantamiento SRI.";
                    }
                    else
                    {
                        c.EstadoConciliacion = EstadoConciliacionComprobante.DiferenciaValor;
                        c.ObservacionConciliacion = string.Format("Diferencia de valor entre XML y SRI: ${0:F2}", c.DiferenciaValorSriVsXml);
                    }
                }
                else if (c.ExisteEnXml && !c.ExisteEnLevantamientoSri)
                {
                    c.EstadoConciliacion = EstadoConciliacionComprobante.NoIncluidoListado;
                    c.ObservacionConciliacion = "Presente en archivo XML del agente, no figura en listado digital del SRI.";
                }
                else if (!c.ExisteEnXml && c.ExisteEnLevantamientoSri)
                {
                    c.EstadoConciliacion = EstadoConciliacionComprobante.SinRespaldo;
                    c.ObservacionConciliacion = "Presente en listado digital del SRI sin comprobante XML o físico de sustento.";
                }
                else
                {
                    if (string.IsNullOrEmpty(c.EstadoConciliacion))
                        c.EstadoConciliacion = EstadoConciliacionComprobante.PendienteRevision;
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

            // 1. Detección de posibles duplicados dentro de la orden
            var clavesAccesoVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var duplicadosClave = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var seriesVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var duplicadosSerie = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var c in comps)
            {
                if (!string.IsNullOrEmpty(c.ClaveAccesoSRI))
                {
                    if (clavesAccesoVistas.Contains(c.ClaveAccesoSRI))
                        duplicadosClave.Add(c.ClaveAccesoSRI);
                    else
                        clavesAccesoVistas.Add(c.ClaveAccesoSRI);
                }

                string serieComp = string.Format("{0}|{1}-{2}-{3}", c.RucEmisor, c.EstablecimientoRetencion, c.PuntoEmisionRetencion, c.SecuencialRetencion);
                if (seriesVistas.Contains(serieComp))
                    duplicadosSerie.Add(serieComp);
                else
                    seriesVistas.Add(serieComp);
            }

            // 2. Cotejo individual Comprobante por Comprobante
            foreach (var c in comps)
            {
                string serieComp = string.Format("{0}|{1}-{2}-{3}", c.RucEmisor, c.EstablecimientoRetencion, c.PuntoEmisionRetencion, c.SecuencialRetencion);
                bool esDuplicado = (!string.IsNullOrEmpty(c.ClaveAccesoSRI) && duplicadosClave.Contains(c.ClaveAccesoSRI)) ||
                                   duplicadosSerie.Contains(serieComp);

                if (esDuplicado)
                {
                    c.EstadoConciliacion = EstadoConciliacionComprobante.PosibleDuplicado;
                    c.ObservacionConciliacion = "Posible duplicado detectado en la orden (misma clave de acceso o serie/secuencial).";
                }
                else if (c.ExisteEnXml && c.ExisteEnLevantamientoSri)
                {
                    if (string.Equals(c.EstadoConciliacion, EstadoConciliacionComprobante.PeriodoPorVerificar, StringComparison.OrdinalIgnoreCase))
                    {
                        // Se mantiene período por verificar si no concuerda
                        c.ObservacionConciliacion = "Período fiscal requiere verificación del asesor (difiere del mes de emisión).";
                    }
                    else if (Math.Abs(c.DiferenciaValorSriVsXml) <= ToleranciaCentavo)
                    {
                        c.EstadoConciliacion = EstadoConciliacionComprobante.Conciliado;
                        c.ObservacionConciliacion = "Coincide plenamente en archivo XML y Listado SRI.";
                    }
                    else
                    {
                        c.EstadoConciliacion = EstadoConciliacionComprobante.DiferenciaValor;
                        c.ObservacionConciliacion = string.Format("Diferencia de valor entre XML y SRI: ${0:F2}", c.DiferenciaValorSriVsXml);
                    }
                }
                else if (c.ExisteEnXml && !c.ExisteEnLevantamientoSri)
                {
                    c.EstadoConciliacion = EstadoConciliacionComprobante.NoIncluidoListado;
                    c.ObservacionConciliacion = "Comprobante XML persistido, no figura en listado digital del SRI.";
                }
                else if (!c.ExisteEnXml && c.ExisteEnLevantamientoSri)
                {
                    c.EstadoConciliacion = EstadoConciliacionComprobante.SinRespaldo;
                    c.ObservacionConciliacion = "Presente en listado SRI sin archivo XML de sustento.";
                }
                else
                {
                    if (string.IsNullOrEmpty(c.EstadoConciliacion))
                    {
                        c.EstadoConciliacion = EstadoConciliacionComprobante.PendienteRevision;
                        c.ObservacionConciliacion = "Pendiente de cotejo técnico documental.";
                    }
                }

                // Registrar persistencia del movimiento de conciliación técnica si la orden es persistente
                if (ordenId > 0 && c.Id > 0)
                {
                    repo.RegistrarConciliacionComprobante(ordenId, c.Id, c.EstadoConciliacion, c.ObservacionConciliacion, usrId);
                }

                // Construir DTO de fila de cotejo
                decimal valXml = c.ExisteEnXml ? c.ValorRetenidoTotal : 0m;
                decimal valSri = c.ExisteEnLevantamientoSri 
                    ? (c.ExisteEnXml ? (c.ValorRetenidoTotal + (c.DiferenciaValorSriVsXml > 0 ? c.DiferenciaValorSriVsXml : 0m)) : c.ValorRetenidoTotal) 
                    : 0m;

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
                    DiferenciaValor = Math.Abs(valXml - valSri),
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

                var mesComps = comps.Where(c => c.PeriodoFiscalAnio == anio && c.PeriodoFiscalMes == mes).ToList();
                var xmlComps = mesComps.Where(c => c.ExisteEnXml).ToList();
                var sriComps = mesComps.Where(c => c.ExisteEnLevantamientoSri).ToList();

                decimal totXml = xmlComps.Sum(c => c.ValorRetenidoTotal);
                decimal totSri = sriComps.Sum(c => c.ValorRetenidoTotal);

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

            resultado.MontoTotalXml = comps.Where(c => c.ExisteEnXml).Sum(c => c.ValorRetenidoTotal);
            resultado.MontoTotalSri = comps.Where(c => c.ExisteEnLevantamientoSri).Sum(c => c.ValorRetenidoTotal);
            resultado.MontoTotalDeclarado104 = resultado.Periodos.Sum(p => p.ValorCasilla609);

            return resultado;
        }
    }
}
