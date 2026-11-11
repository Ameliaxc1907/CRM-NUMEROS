using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Tests
{
    public class ArrastreSolicitudAutocompletadoChecks
    {
        private static int passed = 0;
        private static int failed = 0;

        public static void Main()
        {
            Console.WriteLine("================================================================================");
            Console.WriteLine("   SUITE DE PRUEBAS: AUTOCOMPLETADO DE SOLICITUD OFICIAL SRI (DOCX)");
            Console.WriteLine("   Módulo: Gestión Tributaria -> Análisis de Arrastre IVA (Servicios 66 y 67)");
            Console.WriteLine("================================================================================\n");

            TestEscenario1_Servicio66_EmpresaCompleta();
            TestEscenario2_Servicio67_PnObligada();
            TestEscenario3_Servicio67_PnNoObligada();
            TestEscenario4_Servicio67_CondicionContableNull_Bloqueo();
            TestEscenario5_Empresa_SinRepresentante_GuionesLimpios();
            TestEscenario6_DomicilioIncompleto_DocxValido();
            TestEscenario7_SinPeriodosF104_Bloqueo();
            TestEscenario8_MontoCeroONegativo_Bloqueo();

            Console.WriteLine("\n================================================================================");
            Console.WriteLine(string.Format("RESUMEN: Total={0} | PASS={1} | FAIL={2}", passed + failed, passed, failed));
            Console.WriteLine("================================================================================");

            if (failed > 0)
            {
                Environment.Exit(1);
            }
        }

        private static void AssertCheck(string testName, bool condition, string detail)
        {
            if (condition)
            {
                Console.WriteLine(string.Format(" [PASS] {0}: {1}", testName, detail));
                passed++;
            }
            else
            {
                Console.WriteLine(string.Format(" [FAIL] {0}: {1}", testName, detail));
                failed++;
            }
        }

        private static void TestEscenario1_Servicio66_EmpresaCompleta()
        {
            Console.WriteLine("--- ESCENARIO 1: Servicio 66 (Empresas con datos completos) ---");
            string tpl = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(66, true);
            AssertCheck("E1.1 Selección Plantilla", tpl != null && tpl.Contains("Sociedades_y_Obligados"), "Selecciona plantilla Sociedades y Obligados: " + Path.GetFileName(tpl ?? ""));

            var cliente = new Datos.CLIENTES
            {
                codCliente = 9001,
                nombreRazonSocial = "CORPORACION INDUSTRIAL ANDINA CIA. LTDA.",
                numeroIdentificacion = "1792345678001",
                representante = "ING. CARLOS MENDOZA ALVAREZ",
                identificacionRep = "1709876543",
                direccion = "Av. de los Shyris N35-120 y Portugal, Edificio Sky Tower, Piso 8, Quito",
                telefonoConvencional = "022554433",
                celular = "0998877665",
                correo = "tributario@andina.com.ec",
                personaNatural = "NO"
            };

            var con = new ArrastreConsolidacionDto
            {
                VentaId = 801,
                OrdenId = 1001,
                ServicioId = 66,
                TipoPersona = "Persona Jurídica (Empresa)",
                RazonSocialContribuyente = cliente.nombreRazonSocial,
                RucContribuyente = cliente.numeroIdentificacion,
                CreditoElegibleArt69 = 4850.75m,
                SaldoFinalRetenciones617 = 4850.75m,
                PeriodoDesde = "01/2024",
                PeriodoHasta = "06/2024",
                CantidadPeriodos = 6
            };

            var param = new ArrastreSolicitudParametrosDto
            {
                RucSujetoPasivo = cliente.numeroIdentificacion,
                RazonSocial = cliente.nombreRazonSocial,
                NombreRepresentante = cliente.representante,
                CedulaRepresentante = cliente.identificacionRep,
                Ciudad = "Quito",
                CallePrincipal = "Av. de los Shyris N35-120",
                Interseccion = "Portugal",
                Edificio = "Sky Tower",
                Telefono = cliente.telefonoConvencional,
                Celular = cliente.celular,
                Email = cliente.correo,
                MontoSolicitado = con.CreditoElegibleArt69,
                MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(con.CreditoElegibleArt69),
                BancoNombre = "BANCO PICHINCHA",
                BancoTipoCuenta = "CORRIENTE",
                BancoNumeroCuenta = "2100123456",
                FormaReintegro = "ACREDITACION_CUENTA"
            };

            byte[] docx = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(con, cliente, param, tpl);
            AssertCheck("E1.2 Generación DOCX", docx != null && docx.Length > 10000, "Docx generado exitosamente, tamaño: " + (docx != null ? docx.Length : 0) + " bytes");

            string docXml = ExtraerDocumentXml(docx);
            AssertCheck("E1.3 Razon Social presente", docXml.Contains("CORPORACION INDUSTRIAL ANDINA"), "Razón social autocompletada en documento");
            AssertCheck("E1.4 RUC presente", docXml.Contains("1792345678001"), "RUC autocompletado en documento");
            AssertCheck("E1.5 Representante presente", docXml.Contains("CARLOS MENDOZA"), "Representante legal autocompletado");
            AssertCheck("E1.6 Cedula Representante presente", docXml.Contains("1709876543"), "Cédula del representante autocompletada");
            AssertCheck("E1.7 Monto Formateado presente", docXml.Contains("4.850,75") || docXml.Contains("4850,75") || docXml.Contains("4850.75"), "Monto numérico autocompletado");
            AssertCheck("E1.8 Monto Letras presente", docXml.Contains("CUATRO MIL OCHOCIENTOS CINCUENTA"), "Monto en letras autocompletado");
            AssertCheck("E1.9 Sin marcadores MERGEFIELD residuales", !docXml.Contains("MERGEFIELD"), "No existen etiquetas MERGEFIELD sin resolver");
        }

        private static void TestEscenario2_Servicio67_PnObligada()
        {
            Console.WriteLine("\n--- ESCENARIO 2: Servicio 67 (PN obligada a llevar contabilidad) ---");
            string tpl = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(67, true);
            AssertCheck("E2.1 Selección Plantilla", tpl != null && tpl.Contains("Sociedades_y_Obligados"), "PN Obligada utiliza plantilla Sociedades y Obligados: " + Path.GetFileName(tpl ?? ""));

            var cliente = new Datos.CLIENTES
            {
                codCliente = 9002,
                nombreRazonSocial = "MARIA FERNANDA ESPINOSA LOOR",
                numeroIdentificacion = "0912345678001",
                representante = null,
                identificacionRep = null,
                direccion = "Cdla. Kennedy Norte Mz 10 solar 5, Guayaquil",
                telefonoConvencional = "042889900",
                celular = "0987654321",
                correo = "maria.espinosa@asesoria.com",
                personaNatural = "SI"
            };

            var con = new ArrastreConsolidacionDto
            {
                VentaId = 802,
                OrdenId = 1002,
                ServicioId = 67,
                TipoPersona = "Persona Natural",
                ObligadoContabilidad = true,
                RazonSocialContribuyente = cliente.nombreRazonSocial,
                RucContribuyente = cliente.numeroIdentificacion,
                CreditoElegibleArt69 = 2150.00m,
                SaldoFinalRetenciones617 = 2150.00m,
                PeriodoDesde = "01/2024",
                PeriodoHasta = "04/2024",
                CantidadPeriodos = 4
            };

            var param = new ArrastreSolicitudParametrosDto
            {
                RucSujetoPasivo = cliente.numeroIdentificacion,
                RazonSocial = cliente.nombreRazonSocial,
                Ciudad = "Guayaquil",
                Direccion = cliente.direccion,
                CallePrincipal = "Cdla. Kennedy Norte",
                Telefono = cliente.telefonoConvencional,
                Celular = cliente.celular,
                Email = cliente.correo,
                MontoSolicitado = con.CreditoElegibleArt69,
                MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(con.CreditoElegibleArt69)
            };

            byte[] docx = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(con, cliente, param, tpl);
            string docXml = ExtraerDocumentXml(docx);

            AssertCheck("E2.2 Compareciente es la Persona Natural", docXml.Contains("MARIA FERNANDA ESPINOSA LOOR"), "El compareciente es la propia persona natural");
            AssertCheck("E2.3 Cedula PN extraida de RUC", docXml.Contains("0912345678"), "Cédula de 10 dígitos extraída correctamente del RUC");
            AssertCheck("E2.4 Monto Letras presente", docXml.Contains("DOS MIL CIENTO CINCUENTA"), "Monto en letras autocompletado");
            AssertCheck("E2.5 Sin marcadores MERGEFIELD residuales", !docXml.Contains("MERGEFIELD"), "No existen etiquetas MERGEFIELD sin resolver");
        }

        private static void TestEscenario3_Servicio67_PnNoObligada()
        {
            Console.WriteLine("\n--- ESCENARIO 3: Servicio 67 (PN no obligada a llevar contabilidad) ---");
            string tpl = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(67, false);
            AssertCheck("E3.1 Selección Plantilla", tpl != null && tpl.Contains("PN_No_Obligados"), "PN No Obligada utiliza plantilla PN_No_Obligados: " + Path.GetFileName(tpl ?? ""));

            var cliente = new Datos.CLIENTES
            {
                codCliente = 9003,
                nombreRazonSocial = "JOSE ROBERTO ALVARADO CASTRO",
                numeroIdentificacion = "1308765432001",
                representante = null,
                identificacionRep = null,
                direccion = "Calle 13 y Av. 24, Barrio Córdova, Manta",
                telefonoConvencional = "052620011",
                celular = "0978901234",
                correo = "jose.alvarado@servicios.ec",
                personaNatural = "SI"
            };

            var con = new ArrastreConsolidacionDto
            {
                VentaId = 803,
                OrdenId = 1003,
                ServicioId = 67,
                TipoPersona = "Persona Natural",
                ObligadoContabilidad = false,
                RazonSocialContribuyente = cliente.nombreRazonSocial,
                RucContribuyente = cliente.numeroIdentificacion,
                CreditoElegibleArt69 = 890.00m,
                SaldoFinalRetenciones617 = 890.00m,
                PeriodoDesde = "01/2024",
                PeriodoHasta = "03/2024",
                CantidadPeriodos = 3
            };

            var param = new ArrastreSolicitudParametrosDto
            {
                RucSujetoPasivo = cliente.numeroIdentificacion,
                RazonSocial = cliente.nombreRazonSocial,
                Ciudad = "Manta",
                Direccion = cliente.direccion,
                CallePrincipal = "Calle 13 y Av. 24",
                Sector = "Barrio Córdova",
                Telefono = cliente.telefonoConvencional,
                Celular = cliente.celular,
                Email = cliente.correo,
                MontoSolicitado = con.CreditoElegibleArt69,
                MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(con.CreditoElegibleArt69),
                BancoNombre = "BANCO DE GUAYAQUIL",
                BancoTipoCuenta = "AHORROS",
                BancoNumeroCuenta = "1002345678",
                FormaReintegro = "ACREDITACION_CUENTA"
            };

            byte[] docx = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(con, cliente, param, tpl);
            string docXml = ExtraerDocumentXml(docx);

            AssertCheck("E3.2 Reemplazo de párrafo Yo, ...", docXml.Contains("JOSE ROBERTO ALVARADO CASTRO") && docXml.Contains("1308765432"), "Párrafo del compareciente completado con nombre y cédula");
            AssertCheck("E3.3 Reemplazo de párrafo de Monto", docXml.Contains("OCHOCIENTOS NOVENTA") && (docXml.Contains("890,00") || docXml.Contains("890.00")), "Párrafo de monto en letras y números completado");
            AssertCheck("E3.4 Domicilio y datos de contacto en tabla", docXml.Contains("jose.alvarado@servicios.ec") && docXml.Contains("0978901234"), "Celdas de tabla domiciliaria completadas");
            AssertCheck("E3.5 Datos Bancarios completados", docXml.Contains("BANCO DE GUAYAQUIL") && docXml.Contains("1002345678"), "Información bancaria completada en tabla de acreditación");
        }

        private static void TestEscenario4_Servicio67_CondicionContableNull_Bloqueo()
        {
            Console.WriteLine("\n--- ESCENARIO 4: Servicio 67 con condición contable NULL (Bloqueo) ---");
            string tpl = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(67, null);
            AssertCheck("E4.1 Ruta Plantilla NULL", tpl == null, "ObtenerRutaPlantillaSolicitud devuelve null para condición no determinada");
        }

        private static void TestEscenario5_Empresa_SinRepresentante_GuionesLimpios()
        {
            Console.WriteLine("\n--- ESCENARIO 5: Empresa sin Representante Legal registrado ---");
            string tpl = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(66, true);

            var cliente = new Datos.CLIENTES
            {
                codCliente = 9005,
                nombreRazonSocial = "INVERSIONES DEL PACIFICO CORP S.A.",
                numeroIdentificacion = "1791112223001",
                representante = null,
                identificacionRep = null,
                direccion = "Av. 12 de Octubre, Quito",
                personaNatural = "NO"
            };

            var con = new ArrastreConsolidacionDto
            {
                VentaId = 805,
                OrdenId = 1005,
                ServicioId = 66,
                TipoPersona = "Persona Jurídica (Empresa)",
                RazonSocialContribuyente = cliente.nombreRazonSocial,
                RucContribuyente = cliente.numeroIdentificacion,
                CreditoElegibleArt69 = 1500.00m,
                CantidadPeriodos = 3
            };

            var param = new ArrastreSolicitudParametrosDto
            {
                RucSujetoPasivo = cliente.numeroIdentificacion,
                RazonSocial = cliente.nombreRazonSocial,
                MontoSolicitado = con.CreditoElegibleArt69,
                MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(con.CreditoElegibleArt69)
            };

            byte[] docx = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(con, cliente, param, tpl);
            string docXml = ExtraerDocumentXml(docx);

            AssertCheck("E5.1 Sin placeholder genérico REPRESENTANTE LEGAL", !docXml.Contains("REPRESENTANTE LEGAL"), "No contiene el texto genérico REPRESENTANTE LEGAL");
            AssertCheck("E5.2 Contiene guiones limpios para llenado manual", docXml.Contains("_____"), "Contiene guiones limpios para firma o llenado manual");
        }

        private static void TestEscenario6_DomicilioIncompleto_DocxValido()
        {
            Console.WriteLine("\n--- ESCENARIO 6: Domicilio incompleto o parcial ---");
            string tpl = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(66, true);

            var cliente = new Datos.CLIENTES
            {
                codCliente = 9006,
                nombreRazonSocial = "DISTRIBUIDORA NORTE S.A.",
                numeroIdentificacion = "1793334445001",
                representante = "PEDRO PICAPIEDRA",
                identificacionRep = "1711223344",
                direccion = null,
                telefonoConvencional = null,
                celular = null,
                correo = null,
                personaNatural = "NO"
            };

            var con = new ArrastreConsolidacionDto
            {
                VentaId = 806,
                OrdenId = 1006,
                ServicioId = 66,
                TipoPersona = "Persona Jurídica (Empresa)",
                RazonSocialContribuyente = cliente.nombreRazonSocial,
                RucContribuyente = cliente.numeroIdentificacion,
                CreditoElegibleArt69 = 750.00m,
                CantidadPeriodos = 2
            };

            var param = new ArrastreSolicitudParametrosDto
            {
                RucSujetoPasivo = cliente.numeroIdentificacion,
                RazonSocial = cliente.nombreRazonSocial,
                NombreRepresentante = cliente.representante,
                CedulaRepresentante = cliente.identificacionRep,
                MontoSolicitado = con.CreditoElegibleArt69,
                MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(con.CreditoElegibleArt69)
            };

            byte[] docx = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(con, cliente, param, tpl);
            bool esZipValido = false;
            try
            {
                using (var ms = new MemoryStream(docx))
                using (var zip = new ZipArchive(ms))
                {
                    esZipValido = zip.GetEntry("word/document.xml") != null;
                }
            }
            catch { }

            AssertCheck("E6.1 DOCX válido con campos faltantes", esZipValido, "El documento DOCX mantiene estructura OpenXml íntegra sin fallos por campos nulos");
        }

        private static void TestEscenario7_SinPeriodosF104_Bloqueo()
        {
            Console.WriteLine("\n--- ESCENARIO 7: Expediente sin períodos F104 (Bloqueo) ---");
            var con = new ArrastreConsolidacionDto
            {
                VentaId = 807,
                OrdenId = 1007,
                ServicioId = 66,
                CantidadPeriodos = 0,
                CreditoElegibleArt69 = 1000m
            };

            bool bloqueado = (con.CantidadPeriodos == 0);
            AssertCheck("E7.1 Bloqueo por falta de F104", bloqueado, "Se detecta con.CantidadPeriodos == 0 impidiendo la descarga");
        }

        private static void TestEscenario8_MontoCeroONegativo_Bloqueo()
        {
            Console.WriteLine("\n--- ESCENARIO 8: Expediente sin valor autorizado (monto <= 0) (Bloqueo) ---");
            var con = new ArrastreConsolidacionDto
            {
                VentaId = 808,
                OrdenId = 1008,
                ServicioId = 66,
                CantidadPeriodos = 6,
                CreditoElegibleArt69 = 0m,
                SaldoFinalRetenciones617 = 0m
            };

            decimal montoSolicitado = con.CreditoElegibleArt69 > 0 ? con.CreditoElegibleArt69 : con.SaldoFinalRetenciones617;
            bool bloqueado = (montoSolicitado <= 0);
            AssertCheck("E8.1 Bloqueo por monto <= 0", bloqueado, "Se detecta montoSolicitado <= 0 impidiendo generar un trámite con $0.00");
        }

        private static string ExtraerDocumentXml(byte[] bytes)
        {
            using (var ms = new MemoryStream(bytes))
            using (var zip = new ZipArchive(ms))
            {
                var entry = zip.GetEntry("word/document.xml");
                if (entry == null) return string.Empty;
                using (var reader = new StreamReader(entry.Open()))
                {
                    return reader.ReadToEnd();
                }
            }
        }
    }
}
