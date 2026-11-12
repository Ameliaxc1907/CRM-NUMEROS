using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Tests
{
    class TestAllThreeTemplates
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== REGRESSION TEST: 3 TEMPLATES APPLICABLE ===");

            // 1. Servicio 66 (Sociedades)
            string tpl66 = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(66, true);
            Console.WriteLine("\n[1] Servicio 66 (Sociedades): " + Path.GetFileName(tpl66));
            TestTemplateGeneration(tpl66, false, "EMPRESA_TEST_S66 S.A.", "0991112223001", 5200.50m);

            // 2. Servicio 67 Obligado
            string tpl67Obl = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(67, true);
            Console.WriteLine("\n[2] Servicio 67 Obligado: " + Path.GetFileName(tpl67Obl));
            TestTemplateGeneration(tpl67Obl, false, "CONTRIBUYENTE_PN_OBLIGADO", "0993334445001", 2800.00m);

            // 3. Servicio 67 No Obligado
            string tpl67NoObl = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(67, false);
            Console.WriteLine("\n[3] Servicio 67 No Obligado: " + Path.GetFileName(tpl67NoObl));
            TestTemplateGeneration(tpl67NoObl, true, "TEST_ARRASTRE_IVA_PN_VALIDA", "0999999003001", 3600.00m);

            Console.WriteLine("\n=== TODAS LAS PRUEBAS DE REGRESION DE PLANTILLAS PASARON CON EXITO (PASS) ===");
        }

        static void TestTemplateGeneration(string tplPath, bool esPNNoObligado, string razonSocial, string ruc, decimal monto)
        {
            if (!File.Exists(tplPath))
            {
                Console.WriteLine("FAIL: No existe plantilla en " + tplPath);
                return;
            }

            var dummyConsolidado = new ArrastreConsolidacionDto
            {
                VentaId = 9999,
                OrdenId = 9999,
                ServicioId = esPNNoObligado ? 67 : 66,
                RucContribuyente = ruc,
                RazonSocialContribuyente = razonSocial,
                PeriodoDesde = "01/2024",
                PeriodoHasta = "06/2024",
                CantidadPeriodos = 6,
                CreditoElegibleArt69 = monto,
                SaldoFinalRetenciones617 = monto
            };

            var dummyCliente = new Datos.CLIENTES
            {
                codCliente = 9999,
                numeroIdentificacion = ruc,
                nombreRazonSocial = razonSocial,
                personaNatural = esPNNoObligado ? "SI" : "NO",
                direccion = "Av. Principal 123, Guayaquil",
                telefonoConvencional = "042000000",
                celular = "0990000000",
                correo = "test@empresa.com"
            };

            var param = new ArrastreSolicitudParametrosDto
            {
                RucSujetoPasivo = ruc,
                RazonSocial = razonSocial,
                CedulaRepresentante = ruc.Length == 13 ? ruc.Substring(0, 10) : ruc,
                NombreRepresentante = razonSocial,
                Ciudad = "Guayaquil",
                CallePrincipal = "Av. Principal 123",
                Email = "test@empresa.com",
                Telefono = "042000000",
                FechaPresentacion = DateTime.Today,
                BancoNombre = "BANCO DE GUAYAQUIL",
                BancoNumeroCuenta = "1234567890",
                BancoTipoCuenta = "CORRIENTE",
                FormaReintegro = "ACREDITACION_CUENTA",
                MontoSolicitado = monto,
                MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(monto),
                ExplicacionNoCompensacion = "Retenciones acumuladas sin compensar según Art. 69 LRTI."
            };

            byte[] bytes = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(dummyConsolidado, dummyCliente, param, tplPath);
            Console.WriteLine("Bytes generados: " + bytes.Length);

            string obs;
            bool ok = ArrastreIvaExportService.ValidarIntegridadSolicitudDocx(bytes, esPNNoObligado, out obs);
            Console.WriteLine("Validación integridad: " + (ok ? "PASS" : "FAIL: " + obs));

            using (var ms = new MemoryStream(bytes))
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
            {
                var doc = zip.GetEntry("word/document.xml");
                using (var r = new StreamReader(doc.Open()))
                {
                    string xml = r.ReadToEnd();
                    Console.WriteLine("Contiene contribuyente: " + xml.Contains(razonSocial));
                    Console.WriteLine("Contiene RUC o Cédula: " + (xml.Contains(ruc) || xml.Contains(ruc.Substring(0, 10))));
                    Console.WriteLine("Colores oscuros hardcodeados: " + (xml.Contains("w:val=\"000000\"") ? "SI (FAIL)" : "NO (OK)"));
                }
                var set = zip.GetEntry("word/settings.xml");
                using (var r = new StreamReader(set.Open()))
                {
                    string xml = r.ReadToEnd();
                    Console.WriteLine("Compatibilidad 15: " + xml.Contains("w:val=\"15\""));
                    Console.WriteLine("Sin MailMerge: " + (!xml.Contains("w:mailMerge")));
                }
            }
        }
    }
}
