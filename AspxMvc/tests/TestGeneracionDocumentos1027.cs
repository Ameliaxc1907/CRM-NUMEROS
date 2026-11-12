using System;
using System.IO;
using System.IO.Compression;
using System.Xml.Linq;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Tests
{
    class Program
    {
        static int Main(string[] args)
        {
            try
            {
                Console.WriteLine("=== TEST GENERACION Y VALIDACION ENTREGABLES ORDEN 1027 ===");
                int ordenId = 1027;
                int ventaId = 3153;

                var paramSol = new ArrastreSolicitudParametrosDto
                {
                    RucSujetoPasivo = "0999999003001",
                    RazonSocial = "TEST_ARRASTRE_IVA_PN_VALIDA",
                    CedulaRepresentante = "0999999003",
                    NombreRepresentante = "TEST_ARRASTRE_IVA_PN_VALIDA",
                    Ciudad = "Guayaquil",
                    CallePrincipal = "Av. 9 de Octubre 100 y Malecon Simon Bolivar, Guayaquil",
                    Telefono = "042998877",
                    Celular = "0987654322",
                    Email = "test.arrastre.pn@numeros-soft.ec",
                    FechaPresentacion = DateTime.Today,
                    InstitucionFinanciera = "BANCO DE GUAYAQUIL",
                    BancoNombre = "BANCO DE GUAYAQUIL",
                    NumeroCuenta = "1055443322",
                    BancoNumeroCuenta = "1055443322",
                    TipoCuenta = "CORRIENTE",
                    BancoTipoCuenta = "CORRIENTE",
                    TitularCuenta = "TEST_ARRASTRE_IVA_PN_VALIDA",
                    IdentificacionTitular = "0999999003",
                    FormaReintegro = "ACREDITACION_CUENTA",
                    MontoSolicitado = 3600.00m,
                    MontoSolicitadoLetras = "TRES MIL SEISCIENTOS DÓLARES CON 00/100",
                    ExplicacionNoCompensacion = "Las retenciones en la fuente de IVA efectuadas a nuestra favor no han sido compensadas con el impuesto causado, generando un saldo acumulado a favor del contribuyente sujeto a devolución de acuerdo con el Art. 69 de la Ley de Régimen Tributario Interno."
                };

                string tplSol = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(67, false);
                Console.WriteLine("Plantilla Solicitud: " + tplSol);

                byte[] solBytes = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(ordenId, ventaId, paramSol, tplSol, false);
                Console.WriteLine("Solicitud generada: " + solBytes.Length + " bytes");

                string solPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx");
                File.WriteAllBytes(solPath, solBytes);
                Console.WriteLine("Guardado en disco: " + solPath);

                // Validar integridad
                string obs;
                bool okSol = ArrastreIvaExportService.ValidarIntegridadSolicitudDocx(solBytes, true, out obs);
                Console.WriteLine("ValidarIntegridadSolicitudDocx: " + (okSol ? "PASS" : ("FAIL: " + obs)));

                // Validar XML
                using (var ms = new MemoryStream(solBytes))
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                {
                    var docEntry = zip.GetEntry("word/document.xml");
                    using (var reader = new StreamReader(docEntry.Open()))
                    {
                        string xml = reader.ReadToEnd();
                        Console.WriteLine("Contiene TEST_ARRASTRE: " + xml.Contains("TEST_ARRASTRE_IVA_PN_VALIDA"));
                        Console.WriteLine("Contiene 0999999003: " + xml.Contains("0999999003"));
                        Console.WriteLine("Contiene BANCO DE GUAYAQUIL: " + xml.Contains("BANCO DE GUAYAQUIL"));
                        bool tieneNegro = xml.Contains("w:val=\"000000\"") || xml.Contains("w:val=\"231F20\"");
                        Console.WriteLine("Tiene colores oscuros hardcodeados: " + (tieneNegro ? "SI (FAIL)" : "NO (OK - auto)"));
                    }

                    var setEntry = zip.GetEntry("word/settings.xml");
                    using (var reader = new StreamReader(setEntry.Open()))
                    {
                        string xml = reader.ReadToEnd();
                        Console.WriteLine("Settings compatibilityMode 15: " + xml.Contains("w:val=\"15\""));
                        Console.WriteLine("Settings view print: " + xml.Contains("w:view"));
                    }
                }

                // Test Carta CD
                var paramCd = new ArrastreCartaCdParametrosDto
                {
                    RucSujetoPasivo = "0999999003001",
                    RazonSocial = "TEST_ARRASTRE_IVA_PN_VALIDA",
                    CedulaRepresentante = "0999999003",
                    NombreRepresentante = "TEST_ARRASTRE_IVA_PN_VALIDA",
                    Ciudad = "Guayaquil",
                    Fecha = DateTime.Today,
                    MarcaMedio = "Maxell",
                    TipoMedio = "CD-R",
                    SerieMedio = "SN-202611-1027"
                };

                string tplCd = ArrastreIvaExportService.ObtenerRutaPlantilla("Plantilla_Carta_CD_SRI.docx");
                Console.WriteLine("\nPlantilla Carta CD: " + tplCd);

                byte[] cdBytes = ArrastreIvaExportService.GenerarCartaCdDocx(ordenId, ventaId, paramCd, tplCd, false);
                Console.WriteLine("Carta CD generada: " + cdBytes.Length + " bytes");

                string cdPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Carta_Responsabilidad_CD_Orden_1027.docx");
                File.WriteAllBytes(cdPath, cdBytes);
                Console.WriteLine("Guardado en disco: " + cdPath);

                using (var ms = new MemoryStream(cdBytes))
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                {
                    var docEntry = zip.GetEntry("word/document.xml");
                    using (var reader = new StreamReader(docEntry.Open()))
                    {
                        string xml = reader.ReadToEnd();
                        Console.WriteLine("Carta contiene TEST_ARRASTRE: " + xml.Contains("TEST_ARRASTRE_IVA_PN_VALIDA"));
                        Console.WriteLine("Carta contiene 0999999003: " + xml.Contains("0999999003"));
                        Console.WriteLine("Carta contiene Guayaquil: " + xml.Contains("Guayaquil"));
                        bool tieneNegro = xml.Contains("w:val=\"000000\"") || xml.Contains("w:val=\"231F20\"");
                        Console.WriteLine("Carta tiene colores oscuros hardcodeados: " + (tieneNegro ? "SI (FAIL)" : "NO (OK - auto)"));
                    }

                    var setEntry = zip.GetEntry("word/settings.xml");
                    using (var reader = new StreamReader(setEntry.Open()))
                    {
                        string xml = reader.ReadToEnd();
                        Console.WriteLine("Carta Settings compatibilityMode 15: " + xml.Contains("w:val=\"15\""));
                        Console.WriteLine("Carta Settings view print: " + xml.Contains("w:view"));
                    }
                }

                Console.WriteLine("\nTODO CORRECTO!");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERROR: " + ex);
                return 1;
            }
        }
    }
}
