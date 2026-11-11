using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Servicio de consolidación integral del Análisis de Arrastre IVA (Etapa 6).
    /// Reúne los datos de las 8 hojas metodológicas, evalúa consistencia previa al cierre,
    /// y alimenta la generación de entregables sin realizar cálculos paralelos divergentes.
    /// </summary>
    public class ArrastreIvaConsolidacionService
    {
        private static readonly CultureInfo EcCulture = new CultureInfo("es-EC");

        /// <summary>
        /// Consolida los resultados de las 8 hojas utilizando exclusivamente el motor central
        /// ArrastreIvaCalculatorService y las fuentes persistidas en base de datos.
        /// </summary>
        public static ArrastreConsolidacionDto ConsolidarAnalisis(
            int ordenId,
            int ventaId,
            int servicioId,
            string rucContribuyente,
            string razonSocial,
            bool obligadoContabilidad,
            List<ArrastrePeriodoDto> periodos,
            List<ArrastreComprobanteDto> comprobantes,
            List<ArrastreCuentaMayorDto> mayores,
            List<ArrastreConciliacionPeriodoDto> conciliaciones,
            decimal saldoInicialAdquisiciones,
            decimal saldoInicialRetenciones,
            DateTime fechaCorte)
        {
            var consolidado = new ArrastreConsolidacionDto
            {
                OrdenId = ordenId,
                VentaId = ventaId,
                ServicioId = servicioId,
                RucContribuyente = rucContribuyente ?? string.Empty,
                RazonSocialContribuyente = razonSocial ?? string.Empty,
                ObligadoContabilidad = obligadoContabilidad || servicioId == 66,
                TipoPersona = (servicioId == 66) ? "Persona Jurídica (Empresa)" : "Persona Natural",
                DescripcionServicio = (servicioId == 66) ? "DEVOLUCION DE RETENCIONES IVA - EMPRESAS" : "DEVOLUCION DE RETENCIONES IVA - PERSONAS NATURALES",
                SaldoInicialAdquisiciones = saldoInicialAdquisiciones,
                SaldoInicialRetenciones = saldoInicialRetenciones
            };

            var periodosValidos = periodos != null
                ? periodos.OrderBy(p => p.Anio).ThenBy(p => p.Mes).ToList()
                : new List<ArrastrePeriodoDto>();

            var compsValidos = comprobantes != null
                ? new List<ArrastreComprobanteDto>(comprobantes)
                : new List<ArrastreComprobanteDto>();

            var mayoresValidos = mayores != null
                ? new List<ArrastreCuentaMayorDto>(mayores)
                : new List<ArrastreCuentaMayorDto>();

            var concilValidas = conciliaciones != null
                ? new List<ArrastreConciliacionPeriodoDto>(conciliaciones)
                : new List<ArrastreConciliacionPeriodoDto>();

            // 1. Ejecutar motor central existente (Hoja 3, 5, 7)
            var calc = new ArrastreIvaCalculatorService();
            var calculoResultado = calc.ProcesarCadena(
                periodosValidos,
                compsValidos,
                mayoresValidos,
                concilValidas,
                saldoInicialAdquisiciones,
                saldoInicialRetenciones,
                consolidado.ObligadoContabilidad,
                fechaCorte);

            // 2. Extraer métricas de períodos y declaraciones (Hojas 1, 2, 6, 8)
            consolidado.CantidadPeriodos = periodosValidos.Count;
            if (periodosValidos.Count > 0)
            {
                var pIni = periodosValidos.First();
                var pFin = periodosValidos.Last();
                consolidado.PeriodoDesde = string.Format("{0:D2}/{1}", pIni.Mes, pIni.Anio);
                consolidado.PeriodoHasta = string.Format("{0:D2}/{1}", pFin.Mes, pFin.Anio);
            }
            else
            {
                consolidado.PeriodoDesde = "N/A";
                consolidado.PeriodoHasta = "N/A";
            }

            consolidado.TotalVentasDeclaradas = periodosValidos.Sum(p => p.Dec499);
            consolidado.TotalComprasDeclaradas = periodosValidos.Sum(p => p.Dec564);
            consolidado.TotalCasilla609 = periodosValidos.Sum(p => p.Dec609);

            // 3. Extraer métricas de comprobantes (Hoja 4 y 4.1)
            consolidado.CantidadComprobantesTotal = compsValidos.Count;
            consolidado.TotalRetencionesXml = compsValidos.Where(c => c.ExisteEnXml && c.EstadoAprobacion != EstadoAprobacionComprobante.Rechazado).Sum(c => c.ValorRetenidoXml ?? 0m);
            consolidado.TotalRetencionesSriListado = compsValidos.Where(c => c.ExisteEnLevantamientoSri && c.EstadoAprobacion != EstadoAprobacionComprobante.Rechazado).Sum(c => c.ValorRetenidoSri ?? 0m);

            consolidado.CantidadComprobantesAprobados = compsValidos.Count(c => c.EsSoporteAprobado && !c.AlertaCaducidad5Anios && !string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase));
            consolidado.TotalRetencionesAprobadas = compsValidos.Where(c => c.EsSoporteAprobado && !c.AlertaCaducidad5Anios && !string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase)).Sum(c => c.ValorRetenidoTotal);

            consolidado.CantidadComprobantesPendientes = compsValidos.Count(c => !c.EsSoporteAprobado && !string.Equals(c.EstadoAuditoria, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase) && !string.Equals(c.EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase));
            consolidado.TotalRetencionesPendientes = compsValidos.Where(c => !c.EsSoporteAprobado && !string.Equals(c.EstadoAuditoria, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase) && !string.Equals(c.EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase)).Sum(c => c.ValorRetenidoTotal);

            consolidado.CantidadComprobantesRechazados = compsValidos.Count(c => string.Equals(c.EstadoAuditoria, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase) || string.Equals(c.EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase));
            consolidado.TotalRetencionesRechazadas = compsValidos.Where(c => string.Equals(c.EstadoAuditoria, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase) || string.Equals(c.EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase)).Sum(c => c.ValorRetenidoTotal);

            consolidado.CantidadComprobantesCaducados = compsValidos.Count(c => c.AlertaCaducidad5Anios || string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase));
            consolidado.TotalRetencionesCaducadas = compsValidos.Where(c => c.AlertaCaducidad5Anios || string.Equals(c.EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase)).Sum(c => c.ValorRetenidoTotal);

            consolidado.CantidadComprobantesElegibles = compsValidos.Count(c => string.Equals(c.EstadoElegibilidad, "ELEGIBLE", StringComparison.OrdinalIgnoreCase));
            consolidado.TotalRetencionesElegibles = compsValidos.Where(c => string.Equals(c.EstadoElegibilidad, "ELEGIBLE", StringComparison.OrdinalIgnoreCase)).Sum(c => c.ValorDisponible);

            consolidado.CantidadComprobantesEnMaduracion = compsValidos.Count(c => string.Equals(c.EstadoElegibilidad, "EN_MADURACION", StringComparison.OrdinalIgnoreCase));

            // 4. Extraer saldos finales del motor de arrastre (Hoja 3, 5, 7)
            var resumen = calculoResultado.Resumen;
            var ultPeriodo = periodosValidos.LastOrDefault();
            consolidado.SaldoFinalAdquisiciones615 = ultPeriodo != null ? ultPeriodo.Dec615 : 0;
            consolidado.SaldoFinalRetenciones617 = ultPeriodo != null ? ultPeriodo.Dec617 : 0;
            consolidado.SaldoFinalAuditado = resumen != null ? resumen.SaldoTributarioAuditadoFinCadena : 0;
            consolidado.CreditoElegibleArt69 = resumen != null ? resumen.CreditoElegibleArt69 : 0;

            // 5. Conciliaciones y diferencias (Hoja 2)
            consolidado.ConciliacionesMensuales = calculoResultado.Conciliaciones ?? new List<ArrastreConciliacionPeriodoDto>();
            consolidado.CantidadPeriodosConciliados = calculoResultado.Conciliaciones.Count(c => string.Equals(c.EstadoGlobalPeriodo, EstadoConciliacionEnum.Conciliado, StringComparison.OrdinalIgnoreCase));
            consolidado.CantidadPeriodosConDiferencia = calculoResultado.Conciliaciones.Count(c => c.TieneDiferenciasSinResolver);

            // 6. Expediente documental disponible
            var repo = new ArrastreIvaRepository();
            consolidado.DocumentosExpediente = repo.ObtenerDocumentosExpediente(ordenId, ventaId);

            // 7. Estado de cierre previo
            var cierreActual = repo.ObtenerCierreExpediente(ordenId, ventaId);
            consolidado.EsCerrado = cierreActual != null && cierreActual.EsCerrado;
            consolidado.FechaCierre = cierreActual != null ? cierreActual.FechaCierre : (DateTime?)null;
            consolidado.UsuarioCierre = cierreActual != null ? cierreActual.UsuarioCierreNombre : string.Empty;
            consolidado.ObservacionesCierre = cierreActual != null ? cierreActual.ObservacionesCierre : string.Empty;

            // 8. Validación de consistencia previa al cierre
            EvaluarConsistenciaYBloqueos(consolidado, compsValidos, periodosValidos, calculoResultado.Conciliaciones);

            // 9. Generar hash de control de integridad del consolidado
            consolidado.HashControlExpediente = GenerarHashControlConsolidado(consolidado);

            return consolidado;
        }

        /// <summary>
        /// Evalúa las condiciones para clasificar el estado de cierre en:
        /// - LISTO_PARA_GENERAR: datos suficientes y sin inconsistencias bloqueantes.
        /// - REQUIERE_REVISION: existen diferencias o pendientes que el asesor debe resolver.
        /// - BLOQUEADO: faltan requisitos esenciales que impiden procesar el expediente.
        /// </summary>
        public static void EvaluarConsistenciaYBloqueos(
            ArrastreConsolidacionDto consolidado,
            List<ArrastreComprobanteDto> comprobantes,
            List<ArrastrePeriodoDto> periodos,
            List<ArrastreConciliacionPeriodoDto> conciliaciones)
        {
            if (consolidado == null) return;

            consolidado.AdvertenciasValidacion.Clear();
            consolidado.BloqueosValidacion.Clear();

            // === REGLAS DE BLOQUEO (Impiden cierre formal) ===
            if (consolidado.ServicioId != 66 && consolidado.ServicioId != 67)
            {
                consolidado.BloqueosValidacion.Add(string.Format("Servicio #{0} no autorizado para Análisis de Arrastre IVA (solo 66 y 67).", consolidado.ServicioId));
            }

            if (string.IsNullOrWhiteSpace(consolidado.RucContribuyente) || consolidado.RucContribuyente.Length != 13)
            {
                consolidado.BloqueosValidacion.Add("El RUC del contribuyente es obligatorio y debe tener 13 dígitos numéricos.");
            }

            if (periodos == null || periodos.Count == 0)
            {
                consolidado.BloqueosValidacion.Add("No existen declaraciones Formulario 104 registradas en la orden.");
            }

            if (consolidado.CantidadComprobantesAprobados == 0 && consolidado.TotalCasilla609 > 0)
            {
                consolidado.BloqueosValidacion.Add("Existen retenciones declaradas en Casilla 609 pero ningún comprobante ha sido formalmente APROBADO por el asesor.");
            }

            // === REGLAS DE ADVERTENCIA / REVISIÓN ===
            if (consolidado.CantidadComprobantesPendientes > 0)
            {
                consolidado.BloqueosValidacion.Add(string.Format("Existen {0} comprobante(s) pendiente(s) de aprobación/rechazo por un total de {1:C2}.",
                    consolidado.CantidadComprobantesPendientes, consolidado.TotalRetencionesPendientes));
            }

            if (consolidado.CantidadComprobantesCaducados > 0)
            {
                consolidado.AdvertenciasValidacion.Add(string.Format("Se detectaron {0} comprobante(s) caducado(s) según Art. 69 LRTI ({1:C2}) que fueron excluidos de la devolución.",
                    consolidado.CantidadComprobantesCaducados, consolidado.TotalRetencionesCaducadas));
            }

            if (consolidado.CantidadComprobantesEnMaduracion > 0)
            {
                consolidado.AdvertenciasValidacion.Add(string.Format("Existen {0} comprobante(s) en proceso de maduración (< 6 meses) según criterio del Art. 69 LRTI.",
                    consolidado.CantidadComprobantesEnMaduracion));
            }

            int pendientesVerificacion = comprobantes != null ? comprobantes.Count(c => string.Equals(c.EstadoElegibilidad, "PENDIENTE_VERIFICACION", StringComparison.OrdinalIgnoreCase)) : 0;
            if (pendientesVerificacion > 0)
            {
                consolidado.AdvertenciasValidacion.Add(string.Format("Existen {0} comprobante(s) con período fiscal o fecha por verificar.", pendientesVerificacion));
            }

            if (conciliaciones != null && conciliaciones.Any(c => c.TieneDiferenciasSinResolver))
            {
                int perConDif = conciliaciones.Count(c => c.TieneDiferenciasSinResolver);
                consolidado.BloqueosValidacion.Add(string.Format("Existen {0} período(s) con diferencias entre Formulario 104, mayores contables y listado SRI pendientes de justificación.", perConDif));
            }

            if (consolidado.ObligadoContabilidad && (comprobantes == null || !comprobantes.Any()))
            {
                consolidado.AdvertenciasValidacion.Add("Sujeto obligado a contabilidad sin comprobantes de soporte cargados en el sistema.");
            }

            // Determinar Estado Global de Validación
            if (consolidado.BloqueosValidacion.Count > 0)
            {
                consolidado.EstadoValidacionCierre = "BLOQUEADO";
            }
            else if (consolidado.AdvertenciasValidacion.Count > 0)
            {
                consolidado.EstadoValidacionCierre = "REQUIERE_REVISION";
            }
            else
            {
                consolidado.EstadoValidacionCierre = "LISTO_PARA_GENERAR";
            }
        }

        private static string GenerarHashControlConsolidado(ArrastreConsolidacionDto c)
        {
            if (c == null) return string.Empty;
            string raw = string.Format(CultureInfo.InvariantCulture,
                "{0}|{1}|{2}|{3}|{4:F2}|{5:F2}|{6:F2}|{7:F2}|{8}|{9}",
                c.OrdenId,
                c.VentaId,
                c.RucContribuyente,
                c.CantidadPeriodos,
                c.TotalCasilla609,
                c.TotalRetencionesAprobadas,
                c.SaldoFinalAuditado,
                c.CreditoElegibleArt69,
                c.CantidadComprobantesAprobados,
                c.ObligadoContabilidad);

            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
                var sb = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                    sb.Append(bytes[i].ToString("x2"));
                return sb.ToString();
            }
        }

        public static ArrastreConsolidacionDto ConsolidarAnalisis(int ordenId, int ventaId, bool obligadoContabilidad)
        {
            var repo = new ArrastreIvaRepository();
            int targetId = ArrastreIvaRepository.ResolverOrdenId(ordenId, ventaId);
            if (targetId <= 0) targetId = ordenId > 0 ? ordenId : ventaId;

            var periodos = repo.ObtenerPeriodos(targetId) ?? new List<ArrastrePeriodoDto>();
            var comprobantes = repo.ObtenerComprobantes(targetId) ?? new List<ArrastreComprobanteDto>();
            var mayores = repo.ObtenerMayores(targetId) ?? new List<ArrastreCuentaMayorDto>();
            var conciliaciones = repo.ObtenerConciliaciones(targetId) ?? new List<ArrastreConciliacionPeriodoDto>();

            int servicioId = ArrastreIvaRepository.ObtenerServicioIdDeVenta(ventaId);
            string ruc = string.Empty;
            string razonSocial = string.Empty;

            if (periodos.Count > 0)
            {
                ruc = periodos[0].RucContribuyente ?? string.Empty;
                razonSocial = periodos[0].RazonSocialContribuyente ?? string.Empty;
            }

            if (string.IsNullOrEmpty(ruc))
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        int targetVenta = ventaId > 0 ? ventaId : ArrastreIvaRepository.ObtenerVentaIdDeOrden(targetId);
                        if (targetVenta > 0)
                        {
                            var v = db.GTCLIENTESSERVICIOS.FirstOrDefault(x => x.sec == targetVenta);
                            if (v != null && v.idCliente != null)
                            {
                                if (v.idServicio != null && v.idServicio > 0) servicioId = v.idServicio.Value;
                                var c = db.CLIENTES.FirstOrDefault(cl => cl.codCliente == v.idCliente);
                                if (c != null)
                                {
                                    ruc = c.numeroIdentificacion ?? string.Empty;
                                    razonSocial = c.nombreRazonSocial ?? string.Empty;
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            if (!string.IsNullOrEmpty(ruc) && ruc.Length >= 3 && servicioId == 66)
            {
                int tercerDigito;
                if (int.TryParse(ruc.Substring(2, 1), out tercerDigito))
                {
                    if (tercerDigito == 9) servicioId = 66;
                    else if (tercerDigito < 6) servicioId = 67;
                }
            }
            decimal saldoIni615 = 0m;
            decimal saldoIni617 = 0m;
            if (periodos.Count > 0)
            {
                var primerP = periodos.OrderBy(p => p.Anio).ThenBy(p => p.Mes).First();
                saldoIni615 = primerP.Dec605;
                saldoIni617 = primerP.Dec606;
            }

            DateTime fechaCorte = DateTime.Now;

            return ConsolidarAnalisis(
                ordenId,
                ventaId,
                servicioId,
                ruc,
                razonSocial,
                obligadoContabilidad,
                periodos,
                comprobantes,
                mayores,
                conciliaciones,
                saldoIni615,
                saldoIni617,
                fechaCorte);
        }
    }
}
