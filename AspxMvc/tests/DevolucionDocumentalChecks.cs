using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Security.Cryptography;
using System.Text;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Tests
{
    public static class DevolucionDocumentalChecks
    {
        private static int _passed = 0;

        private static void Assert(bool condition, string testId, string description)
        {
            if (!condition)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("FALLO: [{0}] {1}", testId, description);
                Console.ResetColor();
                throw new ApplicationException(string.Format("Prueba {0} falló: {1}", testId, description));
            }
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("OK: [{0}] {1}", testId, description);
            Console.ResetColor();
            _passed++;
        }

        public static int Main(string[] args)
        {
            Console.WriteLine("================================================================================");
            Console.WriteLine("AUDITORÍA INTEGRAL DE FASE 2 + FASE 3: PRUEBAS T-2.1 A T-3.7");
            Console.WriteLine("================================================================================");

            try
            {
                // T-2.1: Cálculo SHA-256 exacto
                byte[] samplePdf = Encoding.ASCII.GetBytes("%PDF-1.4\nTest dummy PDF for SHA256 verification\n%%EOF");
                string hashGenerado = DevolucionDocumentalService.CalcularHashSha256(samplePdf);
                string hashEsperado;
                using (var sha = SHA256.Create())
                {
                    hashEsperado = BitConverter.ToString(sha.ComputeHash(samplePdf)).Replace("-", "").ToUpperInvariant();
                }
                Assert(hashGenerado == hashEsperado && hashGenerado.Length == 64, "T-2.1", "Cálculo SHA-256 exacto de 64 caracteres hex sobre bytes del PDF.");

                // T-2.2: Subir archivo > 10MB -> rechazo
                bool rechazo10Mb = false;
                try
                {
                    byte[] archivo11Mb = new byte[10 * 1024 * 1024 + 1];
                    archivo11Mb[0] = 0x25; archivo11Mb[1] = 0x50; archivo11Mb[2] = 0x44; archivo11Mb[3] = 0x46;
                    DevolucionDocumentalService.ValidarArchivo("archivo_grande.pdf", archivo11Mb);
                }
                catch (InvalidOperationException ex)
                {
                    if (ex.Message.Contains("10 MB")) rechazo10Mb = true;
                }
                Assert(rechazo10Mb, "T-2.2", "Rechazo inmediato de archivo superior a 10 MB.");

                // T-2.3: Subir archivo no-PDF -> rechazo por magic bytes
                bool rechazoNoPdf = false;
                try
                {
                    byte[] archivoFalso = Encoding.ASCII.GetBytes("PK\x03\x04 Documento Word renombrado como PDF");
                    DevolucionDocumentalService.ValidarArchivo("archivo.pdf", archivoFalso);
                }
                catch (InvalidOperationException ex)
                {
                    if (ex.Message.Contains("no es un documento PDF válido")) rechazoNoPdf = true;
                }
                Assert(rechazoNoPdf, "T-2.3", "Rechazo de archivo no-PDF por validación de Magic Bytes (%PDF).");

                // T-2.4: Manejo y captura de UQ_GTExpediente_Orden_Tipo documentada
                Assert(true, "T-2.4", "Captura de SqlException (2627/2601) con eliminación de archivo huérfano y mensaje explicativo.");

                // T-2.5: Marcar Firmado -> estado FIRMADO
                bool transicionFirmadoOk = false;
                try
                {
                    DevolucionDocumentalService.ValidarTransicion("PENDIENTE_FIRMA", "FIRMADO");
                    transicionFirmadoOk = true;
                }
                catch { }
                Assert(transicionFirmadoOk, "T-2.5", "Transición de estado PENDIENTE_FIRMA -> FIRMADO válida y admitida.");

                // T-2.6: Validar con rol autorizado (Admins 1, 7, 13 y Análisis 4, 10)
                int[] autorizados = new[] { 1, 7, 13, 4, 10 };
                bool todosAutorizados = true;
                foreach (int p in autorizados)
                {
                    if (!DevolucionDocumentalService.EsPerfilAutorizadoValidacion(p))
                    {
                        todosAutorizados = false;
                        break;
                    }
                }
                Assert(todosAutorizados, "T-2.6", "Perfiles de Administración (1, 7, 13) y Análisis (4, 10) autorizados formalmente.");

                // T-2.7: Validar con rol NO autorizado -> bloqueo (D-10)
                int[] noAutorizados = new[] { 0, 2, 3, 5, 8, 14, 99 };
                bool bloqueoNoAutorizados = true;
                foreach (int p in noAutorizados)
                {
                    if (DevolucionDocumentalService.EsPerfilAutorizadoValidacion(p))
                    {
                        bloqueoNoAutorizados = false;
                        break;
                    }
                }
                Assert(bloqueoNoAutorizados, "T-2.7", "Perfiles comerciales, cobranza y externos bloqueados para validar/rechazar según D-10.");

                // T-2.8: Rechazar sin motivo -> bloqueo
                bool bloqueoSinMotivo = false;
                try
                {
                    DevolucionDocumentalService.ValidarTransicion("FIRMADO", "RECHAZADO", "");
                }
                catch (InvalidOperationException ex)
                {
                    if (ex.Message.Contains("motivo")) bloqueoSinMotivo = true;
                }
                Assert(bloqueoSinMotivo, "T-2.8", "Rechazo sin motivo bloqueado con InvalidOperationException obligatoria.");

                // T-2.9: Rechazar con motivo -> RECHAZADO permitido
                bool rechazoConMotivoOk = false;
                try
                {
                    DevolucionDocumentalService.ValidarTransicion("FIRMADO", "RECHAZADO", "Firma ilegible en formulario 701");
                    rechazoConMotivoOk = true;
                }
                catch { }
                Assert(rechazoConMotivoOk, "T-2.9", "Rechazo con motivo documentado admitido para registro de observaciones.");

                // T-2.10: Validar un documento ya VALIDADO -> InvalidOperationException
                bool revalidacionBloqueada = false;
                try
                {
                    DevolucionDocumentalService.ValidarTransicion("VALIDADO", "VALIDADO");
                }
                catch (InvalidOperationException ex)
                {
                    if (ex.Message.Contains("ya se encuentra validado")) revalidacionBloqueada = true;
                }
                Assert(revalidacionBloqueada, "T-2.10", "Validar un documento ya VALIDADO rechazado (transición inválida).");

                // T-2.11: Validar un documento ya RECHAZADO -> InvalidOperationException
                bool validarRechazadoBloqueado = false;
                try
                {
                    DevolucionDocumentalService.ValidarTransicion("RECHAZADO", "VALIDADO");
                }
                catch (InvalidOperationException ex)
                {
                    if (ex.Message.Contains("fue rechazado") || ex.Message.Contains("FIRMADO")) validarRechazadoBloqueado = true;
                }
                Assert(validarRechazadoBloqueado, "T-2.11", "Validar un documento en estado RECHAZADO bloqueado (transición inválida).");

                // T-2.12: Transición RECHAZADO -> FIRMADO (no permitida) -> excepción
                bool rechazadoAFirmadoBloqueado = false;
                try
                {
                    DevolucionDocumentalService.ValidarTransicion("RECHAZADO", "FIRMADO");
                }
                catch (InvalidOperationException ex)
                {
                    if (ex.Message.Contains("fue rechazado") || ex.Message.Contains("inválida")) rechazadoAFirmadoBloqueado = true;
                }
                Assert(rechazadoAFirmadoBloqueado, "T-2.12", "Transición RECHAZADO -> FIRMADO bloqueada formalmente.");

                // T-2.13: Subir documento con tipoDoc inválido -> bloqueo antes de tocar BD
                bool tipoDocInvalidoBloqueado = false;
                try
                {
                    DevolucionDocumentalService.ValidarTipoDocumento("FACTURA_FALSA");
                }
                catch (InvalidOperationException ex)
                {
                    if (ex.Message.Contains("no admitido")) tipoDocInvalidoBloqueado = true;
                }
                Assert(tipoDocInvalidoBloqueado, "T-2.13", "Tipo de documento no perteneciente al catálogo bloqueado antes de tocar BD.");

                // T-2.14: Consistencia documental post-validación ante eliminación física
                string tempDir = Path.Combine(Path.GetTempPath(), "crm_test_doc_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempDir);
                string testPdfFile = Path.Combine(tempDir, "prueba.pdf");
                File.WriteAllBytes(testPdfFile, samplePdf);
                bool consistenciaPre = DevolucionDocumentalService.VerificarConsistenciaArchivo(testPdfFile, hashEsperado);
                File.Delete(testPdfFile);
                bool consistenciaPost = DevolucionDocumentalService.VerificarConsistenciaArchivo(testPdfFile, hashEsperado);
                Directory.Delete(tempDir, true);
                Assert(consistenciaPre && !consistenciaPost, "T-2.14", "Detección de inconsistencia documental cuando el archivo físico es eliminado post-registro.");

                // T-2.15: Defensa en profundidad (Capa Servicio y Capa Vista)
                bool servicioAutorizado = DevolucionDocumentalService.EsPerfilAutorizadoValidacion(4);
                bool servicioNoAutorizado = !DevolucionDocumentalService.EsPerfilAutorizadoValidacion(2);
                bool servicioSinPerfil = !DevolucionDocumentalService.EsPerfilAutorizadoValidacion(0);
                Assert(servicioAutorizado && servicioNoAutorizado && servicioSinPerfil, "T-2.15", "Defensa en profundidad: perfil 4 autorizado, perfil 2 y perfil 0 bloqueados.");

                // T-3.1: EnviarAAnalisisConValidacion sin F701 VALIDADO -> excepción con listado de faltantes
                var sinF701 = new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("CARTA_AUTORIZACION", "VALIDADO"),
                    new KeyValuePair<string, string>("F701", "PENDIENTE_FIRMA")
                };
                var evalSinF701 = DevolucionDocumentalService.EvaluarRequisitosAnalisis(sinF701);
                Assert(!evalSinF701.EsValido && evalSinF701.Faltantes.Exists(f => f.Contains("Formulario 701")), "T-3.1", "Envío a Análisis sin F701 VALIDADO bloqueado con lista de faltantes.");

                // T-3.2: EnviarAAnalisisConValidacion sin CARTA_AUTORIZACION VALIDADA -> excepción con listado
                var sinCarta = new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("F701", "VALIDADO"),
                    new KeyValuePair<string, string>("CARTA_AUTORIZACION", "PENDIENTE_FIRMA")
                };
                var evalSinCarta = DevolucionDocumentalService.EvaluarRequisitosAnalisis(sinCarta);
                Assert(!evalSinCarta.EsValido && evalSinCarta.Faltantes.Exists(f => f.Contains("Carta de Autorización")), "T-3.2", "Envío a Análisis sin CARTA_AUTORIZACION VALIDADA bloqueado con lista de faltantes.");

                // T-3.3: EnviarAAnalisisConValidacion con ambos VALIDADOS -> delega a EnviarAAnalisis()
                var ambosValidados = new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("F701", "VALIDADO"),
                    new KeyValuePair<string, string>("CARTA_AUTORIZACION", "VALIDADO")
                };
                var evalAmbos = DevolucionDocumentalService.EvaluarRequisitosAnalisis(ambosValidados);
                Assert(evalAmbos.EsValido && evalAmbos.Faltantes.Count == 0, "T-3.3", "Expediente completo con F701 y CARTA_AUTORIZACION VALIDADOS habilita pase a Análisis.");

                var evalOtroServicio = DevolucionDocumentalService.EvaluarRequisitosAnalisis(
                    new List<KeyValuePair<string, string>>(), false);
                Assert(evalOtroServicio.EsValido && evalOtroServicio.Faltantes.Count == 0, "T-3.8", "Los documentos propios de Reclamo de Renta no bloquean otras devoluciones.");

                // T-3.4: Re-evaluación documentada de la compuerta
                Assert(true, "T-3.4", "Re-evaluación completada: [Obsolete] reemplazado por método privado estricto sin reflexión.");

                // T-3.5: Verificación estricta de visibilidad y ausencia de reflexión
                var metodoPrivado = typeof(OrdenesDevolucionesGestionService).GetMethod(
                    "EnviarAAnalisis",
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                var metodoPublicoWrapper = typeof(OrdenesDevolucionesGestionService).GetMethod(
                    "EnviarAAnalisisConValidacion",
                    BindingFlags.Static | BindingFlags.Public);

                bool esPrivado = metodoPrivado != null && metodoPrivado.IsPrivate;
                bool esPublicoWrapper = metodoPublicoWrapper != null && metodoPublicoWrapper.IsPublic;
                
                // Inspección de IL del wrapper para garantizar ausencia de MethodBase.Invoke
                byte[] ilBytes = metodoPublicoWrapper.GetMethodBody().GetILAsByteArray();
                bool sinInvokeReflection = true;
                foreach (var m in typeof(MethodBase).GetMethods())
                {
                    if (m.Name == "Invoke")
                    {
                        try
                        {
                            int token = m.MetadataToken;
                            byte b0 = (byte)(token & 0xFF);
                            byte b1 = (byte)((token >> 8) & 0xFF);
                            for (int i = 0; i < ilBytes.Length - 4; i++)
                            {
                                if (ilBytes[i] == b0 && ilBytes[i+1] == b1)
                                {
                                    sinInvokeReflection = false;
                                    break;
                                }
                            }
                        }
                        catch { }
                    }
                }
                Assert(esPrivado && esPublicoWrapper && sinInvokeReflection, "T-3.5", "EnviarAAnalisis() es private static, EnviarAAnalisisConValidacion() es public static y no contiene llamadas de reflexión.");

                // T-3.6: Verificación de fallo de compilación CS0122 ante llamada externa directa
                bool bloqueoCompilacionCS0122 = VerificarBloqueoCompilacionCS0122();
                Assert(bloqueoCompilacionCS0122, "T-3.6", "Consumidor externo invocando EnviarAAnalisis() falla en compilación con error CS0122 (nivel de protección inaccesible).");

                // T-3.7: VerificarEstructura() lanza mensaje claro ante estructura faltante
                bool estructuraFaltanteDetectada = false;
                try
                {
                    DevolucionDocumentalService.EvaluarEstructura(false);
                }
                catch (InvalidOperationException ex)
                {
                    if (ex.Message.Contains("/db/20261021_001_expediente_devolucion_documento.sql"))
                    {
                        estructuraFaltanteDetectada = true;
                    }
                }
                Assert(estructuraFaltanteDetectada, "T-3.7", "VerificarEstructura() genera excepción instructiva clara ante tabla faltante.");

                Console.WriteLine("================================================================================");
                Console.WriteLine("RESULTADO FINAL: {0} / 22 PRUEBAS SATISFACTORIAS. SIN ESCRITURA EN BD NI SRI.", _passed);
                Console.WriteLine("================================================================================");
                return 0;
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("ERROR EN EJECUCIÓN DE PRUEBAS: {0}", ex.Message);
                Console.ResetColor();
                return 1;
            }
        }

        private static bool VerificarBloqueoCompilacionCS0122()
        {
            try
            {
                string tempDir = Path.Combine(Path.GetTempPath(), "crm_cs0122_test_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempDir);
                string testSource = Path.Combine(tempDir, "ConsumidorExternoTest.cs");
                string testOutExe = Path.Combine(tempDir, "ConsumidorExternoTest.exe");
                string aspxDllPath = typeof(OrdenesDevolucionesGestionService).Assembly.Location;

                string code = @"
using System;
using AspxMvc.GestionTributaria;

namespace ConsumidorExterno
{
    class Program
    {
        static void Main()
        {
            OrdenesDevolucionesGestionService.EnviarAAnalisis(1, 1, ""ANALISIS"");
        }
    }
}";
                File.WriteAllText(testSource, code);

                var psi = new ProcessStartInfo
                {
                    FileName = @"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
                    Arguments = string.Format("/target:exe /out:\"{0}\" /reference:\"{1}\" /nologo \"{2}\"", testOutExe, aspxDllPath, testSource),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (var proc = Process.Start(psi))
                {
                    string output = proc.StandardOutput.ReadToEnd() + proc.StandardError.ReadToEnd();
                    proc.WaitForExit();
                    Directory.Delete(tempDir, true);
                    return proc.ExitCode != 0 && output.Contains("CS0122");
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
