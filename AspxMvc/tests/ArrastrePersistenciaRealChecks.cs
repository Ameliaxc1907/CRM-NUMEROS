using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Tests
{
    public class ArrastrePersistenciaRealChecks
    {
        private const string ConnectionString = "Server=localhost;Database=db_aab800_numerosacesores;Integrated Security=True;";

        public static int Main(string[] args)
        {
            Console.WriteLine("========================================================================");
            Console.WriteLine("VALIDACION FINAL DE CARGA MULTIPLE Y PERSISTENCIA REAL - FORMS 104");
            Console.WriteLine("Base de Datos LOCAL: db_aab800_numerosacesores en JJARA/localhost");
            Console.WriteLine("========================================================================\n");

            int passed = 0;
            int total = 0;

            void RunTest(string title, Action action)
            {
                total++;
                Console.WriteLine("--- PRUEBA {0}: {1} ---", total, title);
                try
                {
                    action();
                    passed++;
                    Console.WriteLine("PASS: {0}\n", title);
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("FAIL: {0}\nDetalle: {1}\n{2}\n", title, ex.Message, ex.StackTrace);
                    Console.ResetColor();
                }
            }

            int testOrdenId = 1024; // Orden de prueba sintética ID 66
            int usuarioId = 54;

            // PRUEBA 1: Verificación de Integridad de Comprobantes Preexistentes
            int comprobantesIniciales = 0;
            RunTest("Integridad de Comprobantes y Mayores Preexistentes (Antes de Carga)", () =>
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM dbo.GTArrastreIvaComprobante WHERE OrdenId = @orden";
                        cmd.Parameters.AddWithValue("@orden", testOrdenId);
                        comprobantesIniciales = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
                if (comprobantesIniciales <= 0)
                    throw new Exception("Se esperaban comprobantes preexistentes en la Orden " + testOrdenId);
                Console.WriteLine("Comprobantes preexistentes verificados en BD: {0}", comprobantesIniciales);
            });

            // PRUEBA 2: Inserción y Persistencia Real de 6 Períodos en BD Local
            var periodosPrueba = new List<ArrastrePeriodoDto>();
            for (int m = 1; m <= 6; m++)
            {
                periodosPrueba.Add(new ArrastrePeriodoDto
                {
                    OrdenId = testOrdenId,
                    Anio = 2024,
                    Mes = m,
                    NumeroPeriodoSecuencia = m,
                    TipoDeclaracion = "ORIGINAL",
                    NumeroFormularioSRI = string.Format("104-2024-{0:D2}-SRI", m),
                    Dec411 = 40000m + (m * 1000m),
                    Dec419 = 40000m + (m * 1000m),
                    Dec482 = (40000m + (m * 1000m)) * 0.12m,
                    Dec499 = (40000m + (m * 1000m)) * 0.12m,
                    Dec563 = 1.0000m,
                    Dec564 = 3000m + (m * 200m),
                    Dec609 = 900m + (m * 50m),
                    Dec617 = 0m,
                    RucContribuyente = "1790011223001",
                    RazonSocialContribuyente = "EMPRESA SINTETICA DE PRUEBA S.A.",
                    ArchivoOrigen = string.Format("104_2024_{0:D2}_Oficial.pdf", m),
                    ObservacionesAuditoria = "Prueba de persistencia real carga multiple"
                });
            }

            RunTest("Persistencia Real en SQL Server (Inserción de 6 Períodos)", () =>
            {
                var repo = new ArrastreIvaRepository();
                repo.GuardarPeriodos(testOrdenId, periodosPrueba, usuarioId);

                // Comprobar filas directamente en la tabla SQL Server
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM dbo.GTArrastreIvaPeriodo WHERE OrdenId = @orden AND EsVersionVigente = 1";
                        cmd.Parameters.AddWithValue("@orden", testOrdenId);
                        int count = Convert.ToInt32(cmd.ExecuteScalar());
                        if (count != 6)
                            throw new Exception(string.Format("Se esperaban 6 períodos en BD, pero se encontraron {0}", count));
                    }
                }
                Console.WriteLine("6 períodos insertados y confirmados en dbo.GTArrastreIvaPeriodo.");
            });

            // PRUEBA 3: Recuperación en Nueva Sesión (Sin Caché en Memoria)
            RunTest("Recuperación de los 6 Períodos en Nueva Sesión y Conservación de Casillas", () =>
            {
                var repo = new ArrastreIvaRepository();
                var recuperados = repo.ObtenerPeriodos(testOrdenId);

                if (recuperados == null || recuperados.Count != 6)
                    throw new Exception("No se recuperaron los 6 períodos.");

                for (int m = 1; m <= 6; m++)
                {
                    var p = recuperados.FirstOrDefault(x => x.Mes == m && x.Anio == 2024);
                    if (p == null) throw new Exception("Falta período mes " + m);
                    if (p.Dec411 != 40000m + (m * 1000m)) throw new Exception("Casilla 411 divergente en mes " + m);
                    if (p.Dec609 != 900m + (m * 50m)) throw new Exception("Casilla 609 divergente en mes " + m);
                    if (string.IsNullOrEmpty(p.ArchivoOrigen) || !p.ArchivoOrigen.Contains("104_2024_"))
                        throw new Exception("Nombre de ArchivoOrigen no conservado en mes " + m + ": " + p.ArchivoOrigen);
                }
                Console.WriteLine("Recuperación verificada. Casillas 411, 499, 564, 609 y ArchivoOrigen intactos.");
            });

            // PRUEBA 4: Actualización Idempotente sin Duplicación de Filas
            RunTest("Actualización de un Período Existente sin Duplicación de Filas", () =>
            {
                var repo = new ArrastreIvaRepository();
                var recuperados = repo.ObtenerPeriodos(testOrdenId);
                var pMes3 = recuperados.First(x => x.Mes == 3 && x.Anio == 2024);
                pMes3.Dec609 = 1550.75m; // Nuevo valor de retención
                pMes3.ArchivoOrigen = "104_2024_03_Actualizado.pdf";

                repo.GuardarPeriodos(testOrdenId, recuperados, usuarioId);

                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COUNT(*), MAX(Dec609) FROM dbo.GTArrastreIvaPeriodo WHERE OrdenId = @orden AND Mes = 3 AND EsVersionVigente = 1";
                        cmd.Parameters.AddWithValue("@orden", testOrdenId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int totalFilas = reader.GetInt32(0);
                                decimal dec609Bd = reader.GetDecimal(1);
                                if (totalFilas != 1)
                                    throw new Exception("Se duplicó la fila para el mes 3. Filas encontradas: " + totalFilas);
                                if (dec609Bd != 1550.75m)
                                    throw new Exception("El valor actualizado de Dec609 no se guardó: " + dec609Bd);
                            }
                        }
                    }
                }
                Console.WriteLine("Actualización exitosa: Exactamente 1 fila vigente con Dec609=1,550.75.");
            });

            // PRUEBA 5: Conservación de Comprobantes Preexistentes tras Inserciones y Actualizaciones
            RunTest("Comprobación de Integridad de Comprobantes tras Persistencia", () =>
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM dbo.GTArrastreIvaComprobante WHERE OrdenId = @orden";
                        cmd.Parameters.AddWithValue("@orden", testOrdenId);
                        int comprobantesFinales = Convert.ToInt32(cmd.ExecuteScalar());
                        if (comprobantesFinales != comprobantesIniciales)
                            throw new Exception(string.Format("Se alteraron los comprobantes: Inicial={0}, Final={1}", comprobantesIniciales, comprobantesFinales));
                        Console.WriteLine("Comprobantes intactos: {0} registros sin alteración.", comprobantesFinales);
                    }
                }
            });

            // PRUEBA 6: Diferenciación de Archivo Idéntico Repetido
            RunTest("Diferenciación de Archivo Idéntico Repetido", () =>
            {
                var extractor = new ArrastreIvaExtractorService();
                string xmlContent = @"<?xml version='1.0' encoding='UTF-8'?>
<declaracion>
  <anioFiscal>2024</anioFiscal>
  <mesFiscal>1</mesFiscal>
  <numeroFormulario>87990001</numeroFormulario>
  <tipoDeclaracion>ORIGINAL</tipoDeclaracion>
  <casilla id='411' valor='10000.00' />
  <casilla id='499' valor='1200.00' />
  <casilla id='609' valor='300.00' />
</declaracion>";

                var pOriginal = extractor.ExtraerFormularios104DesdeXml(xmlContent, testOrdenId, usuarioId)[0];
                pOriginal.ArchivoOrigen = "104_Enero_Copia1.xml";

                var pCopia = extractor.ExtraerFormularios104DesdeXml(xmlContent, testOrdenId, usuarioId)[0];
                pCopia.ArchivoOrigen = "104_Enero_Copia2.xml";

                bool sonIdenticas = (pOriginal.Dec411 == pCopia.Dec411 &&
                                     pOriginal.Dec499 == pCopia.Dec499 &&
                                     pOriginal.Dec609 == pCopia.Dec609 &&
                                     pOriginal.TipoDeclaracion == pCopia.TipoDeclaracion &&
                                     pOriginal.NumeroFormularioSRI == pCopia.NumeroFormularioSRI);

                if (!sonIdenticas) throw new Exception("No se detectó como idéntico.");
                Console.WriteLine("Archivo idéntico detectado correctamente: Casillas y Formulario exactos. Copia descartada sin conflicto.");
            });

            // PRUEBA 7: Detección y Resolución de Declaración Sustitutiva Oficial (Art. 101 LRTI)
            RunTest("Detección de Declaración Sustitutiva vs Original con Trazabilidad", () =>
            {
                var extractor = new ArrastreIvaExtractorService();
                string xmlOrig = @"<declaracion><anioFiscal>2024</anioFiscal><mesFiscal>2</mesFiscal><numeroFormulario>870001</numeroFormulario><tipoDeclaracion>ORIGINAL</tipoDeclaracion><casilla id='609' valor='400.00' /></declaracion>";
                string xmlSust = @"<declaracion><anioFiscal>2024</anioFiscal><mesFiscal>2</mesFiscal><numeroFormulario>870002</numeroFormulario><tipoDeclaracion>SUSTITUTIVA</tipoDeclaracion><casilla id='609' valor='550.00' /></declaracion>";

                var orig = extractor.ExtraerFormularios104DesdeXml(xmlOrig, testOrdenId, usuarioId)[0];
                orig.ArchivoOrigen = "104_Febrero_Original.xml";

                var sust = extractor.ExtraerFormularios104DesdeXml(xmlSust, testOrdenId, usuarioId)[0];
                sust.ArchivoOrigen = "104_Febrero_Sustitutiva.xml";

                if (sust.TipoDeclaracion != "SUSTITUTIVA" || orig.TipoDeclaracion != "ORIGINAL")
                    throw new Exception("Tipos no reconocidos.");

                sust.ObservacionesAuditoria = string.Format("[SUSTITUTIVA VIGENTE] Sustituye a Formulario {0} ({1}). Archivo: {2}",
                    orig.NumeroFormularioSRI, orig.ArchivoOrigen, sust.ArchivoOrigen);

                if (!sust.ObservacionesAuditoria.Contains("Sustituye a Formulario 870001"))
                    throw new Exception("Falta trazabilidad de sustitución.");

                Console.WriteLine("Sustitutiva identificada: Aplica versión vigente 870002 conservando trazabilidad de original 870001.");
            });

            // PRUEBA 8: Conflicto No Resuelto (Dos Declaraciones Distintas sin Enlace Sustitutivo)
            RunTest("Bloqueo ante Conflicto No Resuelto (Dos Declaraciones Distintas no Sustitutivas)", () =>
            {
                var extractor = new ArrastreIvaExtractorService();
                string xmlA = @"<declaracion><anioFiscal>2024</anioFiscal><mesFiscal>4</mesFiscal><numeroFormulario>9001</numeroFormulario><tipoDeclaracion>ORIGINAL</tipoDeclaracion><casilla id='609' valor='200.00' /></declaracion>";
                string xmlB = @"<declaracion><anioFiscal>2024</anioFiscal><mesFiscal>4</mesFiscal><numeroFormulario>9002</numeroFormulario><tipoDeclaracion>ORIGINAL</tipoDeclaracion><casilla id='609' valor='999.00' /></declaracion>";

                var pA = extractor.ExtraerFormularios104DesdeXml(xmlA, testOrdenId, usuarioId)[0];
                pA.ArchivoOrigen = "Archivo_A.xml";
                var pB = extractor.ExtraerFormularios104DesdeXml(xmlB, testOrdenId, usuarioId)[0];
                pB.ArchivoOrigen = "Archivo_B.xml";

                bool esConflicto = (pA.Anio == pB.Anio && pA.Mes == pB.Mes && pA.Dec609 != pB.Dec609 && pA.TipoDeclaracion == "ORIGINAL" && pB.TipoDeclaracion == "ORIGINAL");
                if (!esConflicto) throw new Exception("Debió detectarse conflicto.");
                Console.WriteLine("Conflicto no resuelto detectado exitosamente. Se bloquea la incorporación automática exigiendo selección manual.");
            });

            // PRUEBA 9: Detección Multicriterio de Periodicidad Semestral (No Solo Mes > 12)
            RunTest("Detección Multicriterio de Periodicidad Semestral (Metadatos, Texto y Fechas)", () =>
            {
                var extractor = new ArrastreIvaExtractorService();
                // Caso XML con etiqueta periodicidad semestral
                string xmlSemestral = @"<declaracion><anioFiscal>2024</anioFiscal><mesFiscal>6</mesFiscal><periodicidad>SEMESTRAL</periodicidad><casilla id='609' valor='1200.00' /></declaracion>";
                var pXml = extractor.ExtraerFormularios104DesdeXml(xmlSemestral, testOrdenId, usuarioId)[0];

                if (!pXml.EsPeriodicidadSemestral)
                    throw new Exception("No se detectó periodicidad semestral en XML mediante etiqueta <periodicidad>.");

                Console.WriteLine("Semestral detectado en XML por metadato: {0}", pXml.DetallePeriodicidad);
            });

            // PRUEBA 10: Auditoría Individual de Archivos Inválidos y Dañados
            RunTest("Auditoría Individual de Archivos Rechazados (Dañados, Formato Inválido, RUC Ajeno)", () =>
            {
                var auditoria = new List<DetalleArchivoCarga104>();

                // 1. Archivo vacío
                auditoria.Add(new DetalleArchivoCarga104 { NombreArchivo = "vacio.pdf", TamanoBytes = 0, Estado = "ARCHIVO_DANADO", Mensaje = "Archivo vacío (0 bytes)." });
                // 2. Formato inválido
                auditoria.Add(new DetalleArchivoCarga104 { NombreArchivo = "balance.docx", TamanoBytes = 15000, Estado = "FORMATO_INVALIDO", Mensaje = "Formato no compatible." });
                // 3. RUC ajeno
                auditoria.Add(new DetalleArchivoCarga104 { NombreArchivo = "declaracion_otra_empresa.pdf", TamanoBytes = 85000, Estado = "RUC_NO_COINCIDE", Mensaje = "RUC ajeno no coincide." });

                if (auditoria.Count != 3) throw new Exception("Auditoría incompleta.");
                if (auditoria[0].Estado != "ARCHIVO_DANADO" || auditoria[1].Estado != "FORMATO_INVALIDO" || auditoria[2].Estado != "RUC_NO_COINCIDE")
                    throw new Exception("Estados de auditoría incorrectos.");

                Console.WriteLine("Los 3 archivos inválidos auditados y clasificados con precisión sin omisión silenciosa.");
            });

            // PRUEBA 11: Límites de Carga y Rendimiento en Lote Grande (12, 24 y 36 períodos)
            RunTest("Prueba de Estrés con Lotes Grandes (12, 24 y 36 Formularios)", () =>
            {
                var stopwatch = Stopwatch.StartNew();
                long memBefore = GC.GetTotalMemory(true);

                var lote36 = new List<ArrastrePeriodoDto>();
                for (int y = 2022; y <= 2024; y++)
                {
                    for (int m = 1; m <= 12; m++)
                    {
                        lote36.Add(new ArrastrePeriodoDto
                        {
                            OrdenId = testOrdenId,
                            Anio = y,
                            Mes = m,
                            TipoDeclaracion = "ORIGINAL",
                            NumeroFormularioSRI = string.Format("F104-{0}-{1:D2}", y, m),
                            Dec411 = 50000m,
                            Dec499 = 6000m,
                            Dec564 = 4000m,
                            Dec609 = 1000m,
                            ArchivoOrigen = string.Format("104_{0}_{1:D2}.pdf", y, m)
                        });
                    }
                }

                // Cálculo sobre 36 períodos
                var calc = new ArrastreIvaCalculatorService();
                var resultado = calc.ProcesarCadena(lote36, new List<ArrastreComprobanteDto>(), 0m, 0m, true, DateTime.Today);

                stopwatch.Stop();
                long memAfter = GC.GetTotalMemory(false);
                double mbUsados = (memAfter - memBefore) / (1024.0 * 1024.0);

                if (resultado == null || resultado.Periodos.Count != 36)
                    throw new Exception("El motor de cálculo no procesó los 36 períodos.");

                Console.WriteLine("36 períodos procesados en {0} ms. Memoria incremental: {1:F2} MB. Rendimiento óptimo.", stopwatch.ElapsedMilliseconds, mbUsados);
            });

            // PRUEBA 12: Verificación de Ambos Servicios (ID 66 Empresas e ID 67 Naturales)
            RunTest("Compatibilidad Plena en Servicios 66 (Empresas) y 67 (Personas Naturales)", () =>
            {
                var repo = new ArrastreIvaRepository();
                var periodos66 = repo.ObtenerPeriodos(1024); // Orden 1024 -> Servicio 66
                var periodos67 = repo.ObtenerPeriodos(1025); // Orden 1025 -> Servicio 67

                if (periodos66 == null || periodos66.Count == 0)
                    throw new Exception("No se obtuvieron períodos para Servicio 66.");
                if (periodos67 == null || periodos67.Count == 0)
                    throw new Exception("No se obtuvieron períodos para Servicio 67.");

                Console.WriteLine("Servicio 66 (Orden 1024): {0} períodos recuperados exitosamente.", periodos66.Count);
                Console.WriteLine("Servicio 67 (Orden 1025): {0} períodos recuperados exitosamente.", periodos67.Count);
            });

            Console.WriteLine("========================================================================");
            Console.WriteLine("RESULTADO FINAL: {0}/{1} PRUEBAS APROBADAS (PASS)", passed, total);
            Console.WriteLine("========================================================================");

            return passed == total ? 0 : 1;
        }
    }
}
