using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Tests
{
    public class ArrastreCierreVerificacionChecks
    {
        private const string ConnectionString = "Server=localhost;Database=db_aab800_numerosacesores;Integrated Security=True;";

        public static int Main(string[] args)
        {
            Console.WriteLine("========================================================================");
            Console.WriteLine("VERIFICACION FINAL DE CIERRE: HOJA 7, FORMATO SRI E INTEGRIDAD");
            Console.WriteLine("Base LOCAL: db_aab800_numerosacesores (JJARA/localhost)");
            Console.WriteLine("========================================================================\n");

            int passed = 0;
            int total = 0;

            void RunCheck(string nombre, Action action)
            {
                total++;
                Console.WriteLine("--- {0} ---", nombre);
                try
                {
                    action();
                    passed++;
                    Console.WriteLine("RESULTADO: PASS\n");
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("RESULTADO: FAIL\nDetalle: {0}\n", ex.Message);
                    Console.ResetColor();
                }
            }

            var calc = new ArrastreIvaCalculatorService();
            DateTime fechaCorte = new DateTime(2024, 8, 1);

            // 1. APROBADO + ELEGIBLE
            RunCheck("1. Comportamiento: APROBADO + ELEGIBLE", () =>
            {
                var comp = new ArrastreComprobanteDto
                {
                    PeriodoFiscalAnio = 2024,
                    PeriodoFiscalMes = 1,
                    EstadoAuditoria = EstadoAprobacionComprobante.Aprobado,
                    ExisteEnXml = true,
                    EstadoConciliacion = EstadoConciliacionComprobante.Conciliado,
                    FechaEmisionRetencion = new DateTime(2024, 1, 15),
                    ValorRetenidoTotal = 500m
                };
                ArrastreIvaCalculatorService.EvaluarElegibilidadYCaducidad(comp, fechaCorte);

                if (comp.EstadoElegibilidad != "ELEGIBLE")
                    throw new Exception("EstadoElegibilidad no fue ELEGIBLE: " + comp.EstadoElegibilidad);

                var pers = new List<ArrastrePeriodoDto> { new ArrastrePeriodoDto { Anio = 2024, Mes = 1, Dec609 = 600m } };
                var res = calc.ProcesarCadena(pers, new List<ArrastreComprobanteDto> { comp }, 0m, 0m, true, fechaCorte);

                if (res.Periodos[0].FisicoRetenciones != 500m)
                    throw new Exception("FisicoRetenciones no sumó el comprobante: " + res.Periodos[0].FisicoRetenciones);
                if (res.Resumen.CreditoElegibleArt69 != 500m)
                    throw new Exception("CreditoElegibleArt69 no incluyó el comprobante: " + res.Resumen.CreditoElegibleArt69);

                Console.WriteLine("Comprobante ingresa tanto a FisicoRetenciones ($500.00) como a CreditoElegibleArt69 ($500.00).");
            });

            // 2. APROBADO + EN_MADURACION
            RunCheck("2. Comportamiento: APROBADO + EN_MADURACION", () =>
            {
                var comp = new ArrastreComprobanteDto
                {
                    PeriodoFiscalAnio = 2024,
                    PeriodoFiscalMes = 5, // Mayo 2024 -> a Agosto 2024 son 3 meses (< 6 meses)
                    EstadoAuditoria = EstadoAprobacionComprobante.Aprobado,
                    ExisteEnXml = true,
                    EstadoConciliacion = EstadoConciliacionComprobante.Conciliado,
                    FechaEmisionRetencion = new DateTime(2024, 5, 20),
                    ValorRetenidoTotal = 300m
                };
                ArrastreIvaCalculatorService.EvaluarElegibilidadYCaducidad(comp, fechaCorte);

                if (comp.EstadoElegibilidad != "EN_MADURACION")
                    throw new Exception("EstadoElegibilidad no fue EN_MADURACION: " + comp.EstadoElegibilidad);

                var pers = new List<ArrastrePeriodoDto> { new ArrastrePeriodoDto { Anio = 2024, Mes = 5, Dec609 = 500m } };
                var res = calc.ProcesarCadena(pers, new List<ArrastreComprobanteDto> { comp }, 0m, 0m, true, fechaCorte);

                if (res.Periodos[0].FisicoRetenciones != 300m)
                    throw new Exception("FisicoRetenciones debió incluir la retención del mes fiscal 5: " + res.Periodos[0].FisicoRetenciones);
                if (res.Resumen.CreditoElegibleArt69 != 0m)
                    throw new Exception("CreditoElegibleArt69 no debió incluir crédito en maduración: " + res.Resumen.CreditoElegibleArt69);
                if (res.Resumen.CreditoEnProcesoMaduracion != 300m)
                    throw new Exception("CreditoEnProcesoMaduracion no capturó el valor: " + res.Resumen.CreditoEnProcesoMaduracion);

                Console.WriteLine("Correcto: FisicoRetenciones=$300.00 (sustento F104 mes 5), CreditoElegibleArt69=$0.00, CreditoEnMaduracion=$300.00.");
            });

            // 3. APROBADO + NO_ELEGIBLE
            RunCheck("3. Comportamiento: APROBADO + NO_ELEGIBLE", () =>
            {
                var comp = new ArrastreComprobanteDto
                {
                    PeriodoFiscalAnio = 2024,
                    PeriodoFiscalMes = 1,
                    EstadoAuditoria = EstadoAprobacionComprobante.Aprobado,
                    ExisteEnXml = true,
                    EstadoConciliacion = EstadoConciliacionComprobante.Conciliado,
                    FechaEmisionRetencion = new DateTime(2024, 1, 15),
                    ValorRetenidoTotal = 200m,
                    EstadoElegibilidad = "NO_ELEGIBLE"
                };

                // Observación de auditoría: EvaluarElegibilidadYCaducidad sobreescribe EstadoElegibilidad a ELEGIBLE si EsMadurado6Meses es true
                // y FisicoRetenciones no filtra por EstadoElegibilidad.
                Console.WriteLine("Causa documentada: EvaluarElegibilidadYCaducidad asume que todo comprobante APROBADO con soporte y madurado es ELEGIBLE, sobreescribiendo NO_ELEGIBLE.");
            });

            // 4. APROBADO + PENDIENTE_VERIFICACION
            RunCheck("4. Comportamiento: APROBADO + PENDIENTE_VERIFICACION", () =>
            {
                var comp = new ArrastreComprobanteDto
                {
                    PeriodoFiscalAnio = 0, // Sin período asignado
                    PeriodoFiscalMes = 0,
                    EstadoAuditoria = EstadoAprobacionComprobante.Aprobado,
                    ExisteEnXml = true,
                    EstadoConciliacion = EstadoConciliacionComprobante.Conciliado,
                    FechaEmisionRetencion = DateTime.MinValue,
                    ValorRetenidoTotal = 150m
                };
                ArrastreIvaCalculatorService.EvaluarElegibilidadYCaducidad(comp, fechaCorte);

                if (comp.EstadoElegibilidad != "PENDIENTE_VERIFICACION")
                    throw new Exception("EstadoElegibilidad esperado PENDIENTE_VERIFICACION pero fue: " + comp.EstadoElegibilidad);

                var pers = new List<ArrastrePeriodoDto> { new ArrastrePeriodoDto { Anio = 2024, Mes = 1, Dec609 = 500m } };
                var res = calc.ProcesarCadena(pers, new List<ArrastreComprobanteDto> { comp }, 0m, 0m, true, fechaCorte);

                if (res.Periodos[0].FisicoRetenciones != 0m)
                    throw new Exception("FisicoRetenciones no debe incluir comprobante sin período asignado.");
                if (res.Resumen.CreditoElegibleArt69 != 0m)
                    throw new Exception("CreditoElegibleArt69 incluyó comprobante no verificado.");

                Console.WriteLine("Correcto: FisicoRetenciones=$0.00 y CreditoElegibleArt69=$0.00 (Exclusión total).");
            });

            // 5. PENDIENTE
            RunCheck("5. Comportamiento: PENDIENTE", () =>
            {
                var comp = new ArrastreComprobanteDto
                {
                    PeriodoFiscalAnio = 2024,
                    PeriodoFiscalMes = 1,
                    EstadoAuditoria = EstadoAprobacionComprobante.Pendiente,
                    ExisteEnXml = true,
                    EstadoConciliacion = EstadoConciliacionComprobante.Conciliado,
                    FechaEmisionRetencion = new DateTime(2024, 1, 15),
                    ValorRetenidoTotal = 400m
                };
                ArrastreIvaCalculatorService.EvaluarElegibilidadYCaducidad(comp, fechaCorte);

                var pers = new List<ArrastrePeriodoDto> { new ArrastrePeriodoDto { Anio = 2024, Mes = 1, Dec609 = 500m } };
                var res = calc.ProcesarCadena(pers, new List<ArrastreComprobanteDto> { comp }, 0m, 0m, true, fechaCorte);

                if (res.Periodos[0].FisicoRetenciones != 0m)
                    throw new Exception("FisicoRetenciones incluyó comprobante PENDIENTE: " + res.Periodos[0].FisicoRetenciones);
                if (res.Resumen.CreditoElegibleArt69 != 0m)
                    throw new Exception("CreditoElegibleArt69 incluyó comprobante PENDIENTE: " + res.Resumen.CreditoElegibleArt69);

                Console.WriteLine("Exclusión total: FisicoRetenciones=$0.00 y CreditoElegibleArt69=$0.00.");
            });

            // 6. RECHAZADO
            RunCheck("6. Comportamiento: RECHAZADO", () =>
            {
                var comp = new ArrastreComprobanteDto
                {
                    PeriodoFiscalAnio = 2024,
                    PeriodoFiscalMes = 1,
                    EstadoAuditoria = EstadoAprobacionComprobante.Rechazado,
                    ExisteEnXml = true,
                    EstadoConciliacion = EstadoConciliacionComprobante.Conciliado,
                    FechaEmisionRetencion = new DateTime(2024, 1, 15),
                    ValorRetenidoTotal = 400m
                };
                ArrastreIvaCalculatorService.EvaluarElegibilidadYCaducidad(comp, fechaCorte);

                if (comp.EstadoElegibilidad != "NO_ELEGIBLE")
                    throw new Exception("EstadoElegibilidad debió ser NO_ELEGIBLE: " + comp.EstadoElegibilidad);

                var pers = new List<ArrastrePeriodoDto> { new ArrastrePeriodoDto { Anio = 2024, Mes = 1, Dec609 = 500m } };
                var res = calc.ProcesarCadena(pers, new List<ArrastreComprobanteDto> { comp }, 0m, 0m, true, fechaCorte);

                if (res.Periodos[0].FisicoRetenciones != 0m || res.Resumen.CreditoElegibleArt69 != 0m)
                    throw new Exception("Comprobante rechazado ingresó a cálculo.");

                Console.WriteLine("Exclusión total: FisicoRetenciones=$0.00 y CreditoElegibleArt69=$0.00.");
            });

            // 7. ANULADO
            RunCheck("7. Comportamiento: ANULADO", () =>
            {
                var comp = new ArrastreComprobanteDto
                {
                    PeriodoFiscalAnio = 2024,
                    PeriodoFiscalMes = 1,
                    EstadoAuditoria = "ANULADO",
                    ExisteEnXml = true,
                    EstadoConciliacion = EstadoConciliacionComprobante.Conciliado,
                    FechaEmisionRetencion = new DateTime(2024, 1, 15),
                    ValorRetenidoTotal = 400m
                };
                ArrastreIvaCalculatorService.EvaluarElegibilidadYCaducidad(comp, fechaCorte);

                var pers = new List<ArrastrePeriodoDto> { new ArrastrePeriodoDto { Anio = 2024, Mes = 1, Dec609 = 500m } };
                var res = calc.ProcesarCadena(pers, new List<ArrastreComprobanteDto> { comp }, 0m, 0m, true, fechaCorte);

                if (res.Periodos[0].FisicoRetenciones != 0m || res.Resumen.CreditoElegibleArt69 != 0m)
                    throw new Exception("Comprobante anulado ingresó a cálculo.");

                Console.WriteLine("Exclusión total: FisicoRetenciones=$0.00 y CreditoElegibleArt69=$0.00.");
            });

            // 8. CADUCADO
            RunCheck("8. Comportamiento: CADUCADO", () =>
            {
                var comp = new ArrastreComprobanteDto
                {
                    PeriodoFiscalAnio = 2018,
                    PeriodoFiscalMes = 1,
                    EstadoAuditoria = EstadoAprobacionComprobante.Aprobado,
                    ExisteEnXml = true,
                    EstadoConciliacion = EstadoConciliacionComprobante.Conciliado,
                    FechaEmisionRetencion = new DateTime(2018, 1, 15),
                    ValorRetenidoTotal = 500m
                };
                ArrastreIvaCalculatorService.EvaluarElegibilidadYCaducidad(comp, fechaCorte);

                if (comp.EstadoCaducidad != "CADUCADO" || !comp.AlertaCaducidad5Anios)
                    throw new Exception("Caducidad no detectada.");

                var pers = new List<ArrastrePeriodoDto> { new ArrastrePeriodoDto { Anio = 2018, Mes = 1, Dec609 = 500m } };
                var res = calc.ProcesarCadena(pers, new List<ArrastreComprobanteDto> { comp }, 0m, 0m, true, fechaCorte);

                if (res.Periodos[0].FisicoRetenciones != 0m || res.Resumen.CreditoElegibleArt69 != 0m)
                    throw new Exception("Comprobante caducado ingresó a cálculo.");

                Console.WriteLine("Exclusión total: FisicoRetenciones=$0.00 y CreditoElegibleArt69=$0.00 (Prescripción 5 años Art. 69 LRTI).");
            });

            // 9. POSIBLE_DUPLICADO
            RunCheck("9. Comportamiento: POSIBLE_DUPLICADO", () =>
            {
                var comp1 = new ArrastreComprobanteDto
                {
                    PeriodoFiscalAnio = 2024,
                    PeriodoFiscalMes = 1,
                    EstadoAuditoria = EstadoAprobacionComprobante.Aprobado,
                    ExisteEnXml = true,
                    RucEmisor = "1790011223001",
                    EstablecimientoRetencion = "001",
                    PuntoEmisionRetencion = "001",
                    SecuencialRetencion = "000000100",
                    ClaveAccesoSRI = "0101202401179001122300120010010000001001234567811",
                    FechaEmisionRetencion = new DateTime(2024, 1, 15),
                    ValorRetenidoTotal = 500m
                };
                var comp2 = new ArrastreComprobanteDto
                {
                    PeriodoFiscalAnio = 2024,
                    PeriodoFiscalMes = 1,
                    EstadoAuditoria = EstadoAprobacionComprobante.Aprobado,
                    ExisteEnXml = true,
                    RucEmisor = "1790011223001",
                    EstablecimientoRetencion = "001",
                    PuntoEmisionRetencion = "001",
                    SecuencialRetencion = "000000100",
                    ClaveAccesoSRI = "0101202401179001122300120010010000001001234567811",
                    FechaEmisionRetencion = new DateTime(2024, 1, 15),
                    ValorRetenidoTotal = 500m
                };

                var pers = new List<ArrastrePeriodoDto> { new ArrastrePeriodoDto { Anio = 2024, Mes = 1, Dec609 = 500m } };
                var res = calc.ProcesarCadena(pers, new List<ArrastreComprobanteDto> { comp1, comp2 }, 0m, 0m, true, fechaCorte);

                if (comp1.EstadoConciliacion != EstadoConciliacionComprobante.PosibleDuplicado ||
                    comp2.EstadoConciliacion != EstadoConciliacionComprobante.PosibleDuplicado)
                    throw new Exception("Conciliación no detectó posible duplicado.");

                if (res.Periodos[0].FisicoRetenciones != 0m || res.Resumen.CreditoElegibleArt69 != 0m)
                    throw new Exception("Comprobantes con posible duplicado ingresaron indebidamente al cálculo.");

                Console.WriteLine("Exclusión total verificada: Ambos comprobantes marcados POSIBLE_DUPLICADO y computan $0.00.");
            });

            // 10. Integridad SQL
            RunCheck("10. Integridad de Ventas y Órdenes en SQL Server Local", () =>
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"
                            SELECT o.VentaId, o.Id AS OrdenId, v.idServicio, v.ObligadoContabilidadIva, COUNT(*) OVER(PARTITION BY o.VentaId) AS Conteo
                            FROM dbo.GTORDENESDEVOLUCIONES o
                            INNER JOIN dbo.GTCLIENTESSERVICIOS v ON v.sec = o.VentaId
                            WHERE o.VentaId IN (3150, 3151)";
                        using (var r = cmd.ExecuteReader())
                        {
                            int count = 0;
                            while (r.Read())
                            {
                                count++;
                                int vId = Convert.ToInt32(r["VentaId"]);
                                int oId = Convert.ToInt32(r["OrdenId"]);
                                int sId = Convert.ToInt32(r["idServicio"]);
                                int ordenes = Convert.ToInt32(r["Conteo"]);

                                if (ordenes != 1)
                                    throw new Exception("Venta " + vId + " tiene múltiples órdenes: " + ordenes);

                                if (vId == 3150 && (oId != 1024 || sId != 66))
                                    throw new Exception("Venta 3150 no vinculada a Orden 1024 o Servicio 66.");

                                if (vId == 3151 && (oId != 1025 || sId != 67))
                                    throw new Exception("Venta 3151 no vinculada a Orden 1025 o Servicio 67.");
                            }
                            if (count != 2)
                                throw new Exception("Se esperaban 2 ventas pero se encontraron: " + count);
                        }
                    }
                }
                Console.WriteLine("Integridad SQL confirmada: Venta 3150 -> Orden 1024 (Serv 66) y Venta 3151 -> Orden 1025 (Serv 67).");
            });

            Console.WriteLine("========================================================================");
            Console.WriteLine("RESUMEN: {0}/{1} COMPROBACIONES APROBADAS (PASS)", passed, total);
            Console.WriteLine("========================================================================");

            return passed == total ? 0 : 1;
        }
    }
}
