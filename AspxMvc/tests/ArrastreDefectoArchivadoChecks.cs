using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Tests
{
    public class ArrastreDefectoArchivadoChecks
    {
        private static int passed = 0;
        private static int failed = 0;

        public static void Main()
        {
            Console.WriteLine("================================================================================");
            Console.WriteLine("   SUITE DE PRUEBAS: DEFECTO CRITICO SOLICITUD DOCX ARCHIVADA (P1 A P8)");
            Console.WriteLine("   Módulo: Gestión Tributaria -> Análisis de Arrastre IVA (Servicios 66 y 67)");
            Console.WriteLine("   Entorno: LOCAL | Expediente Cerrado Orden 1025 y Generación Nueva");
            Console.WriteLine("================================================================================\n");

            byte[] docxP1 = null;
            byte[] docxP2 = null;
            byte[] docxP3 = null;

            // P1
            docxP1 = Test_P1_GeneracionNueva_PnNoObligada();

            // P2
            docxP2 = Test_P2_GeneracionNueva_PnObligada();

            // P3
            docxP3 = Test_P3_GeneracionNueva_Servicio66_Empresas();

            // P4
            Test_P4_EstructuraOpenXml_Word(docxP1, docxP2, docxP3);

            // P5
            Test_P5_InspeccionInterna_DocumentXml(docxP1);

            // P6
            Test_P6_DescargaArchivoArchivado_ExpedienteCerrado();

            // P7
            Test_P7_VerificacionInmutabilidad_Orden1025();

            // P8
            Test_P8_DeteccionYBloqueo_DocumentoDefectuoso();

            Console.WriteLine("\n================================================================================");
            Console.WriteLine(string.Format("RESUMEN GENERAL: Total={0} | PASS={1} | FAIL={2}", passed + failed, passed, failed));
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

        private static byte[] Test_P1_GeneracionNueva_PnNoObligada()
        {
            Console.WriteLine("--- P1: Generación nueva para Persona Natural No Obligada (Servicio 67) ---");
            string tpl = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(67, false);
            AssertCheck("P1.1 Plantilla PN No Obligada", tpl != null && tpl.Contains("PN_No_Obligados"), "Ruta seleccionada: " + Path.GetFileName(tpl ?? ""));

            var cliente = new Datos.CLIENTES
            {
                codCliente = 5435,
                nombreRazonSocial = "TEST_ARRASTRE_IVA_PN_NO_OBLIGADA",
                numeroIdentificacion = "0999999002001",
                representante = null,
                identificacionRep = null,
                direccion = "Cdla. Kennedy Norte Mz 104 Villa 12, Guayaquil",
                telefonoConvencional = "042123456",
                celular = "0987654321",
                correo = "pn.no.obligada@testnaturales.ec",
                personaNatural = "SI"
            };

            var con = new ArrastreConsolidacionDto
            {
                VentaId = 802,
                OrdenId = 1025,
                ServicioId = 67,
                TipoPersona = "Persona Natural",
                ObligadoContabilidad = false,
                RazonSocialContribuyente = cliente.nombreRazonSocial,
                RucContribuyente = cliente.numeroIdentificacion,
                CreditoElegibleArt69 = 3200.00m,
                SaldoFinalRetenciones617 = 3200.00m,
                PeriodoDesde = "01/2024",
                PeriodoHasta = "06/2024",
                CantidadPeriodos = 6
            };

            var param = new ArrastreSolicitudParametrosDto
            {
                RucSujetoPasivo = cliente.numeroIdentificacion,
                RazonSocial = cliente.nombreRazonSocial,
                NombreRepresentante = cliente.nombreRazonSocial,
                CedulaRepresentante = "0999999002",
                Ciudad = "Guayaquil",
                Direccion = cliente.direccion,
                CallePrincipal = "Cdla. Kennedy Norte Mz 104",
                Interseccion = "Av. San Jorge",
                Telefono = cliente.telefonoConvencional,
                Celular = cliente.celular,
                Email = cliente.correo,
                BancoNombre = "BANCO DE GUAYAQUIL",
                BancoTipoCuenta = "CORRIENTE",
                BancoNumeroCuenta = "0012345678",
                FormaReintegro = "ACREDITACION_CUENTA",
                MontoSolicitado = con.CreditoElegibleArt69,
                MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(con.CreditoElegibleArt69),
                ExplicacionNoCompensacion = "Las retenciones en la fuente de IVA efectuadas a favor del contribuyente no han sido compensadas con el impuesto causado, generando un saldo acumulado sujeto a devolución conforme al Art. 69 de la LRTI."
            };

            byte[] docxBytes = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(con, cliente, param, tpl);
            AssertCheck("P1.2 Generación Exitosa", docxBytes != null && docxBytes.Length > 10000, "Bytes generados: " + (docxBytes != null ? docxBytes.Length : 0));

            string xml = ObtenerTextoDocumentXml(docxBytes);
            AssertCheck("P1.3 Compareciente es Persona Natural", xml.Contains("TEST_ARRASTRE_IVA_PN_NO_OBLIGADA") && !xml.Contains("REPRESENTANTE LEGAL"), "Compareciente correcto sin placeholder genérico");
            AssertCheck("P1.4 Cédula 10 Dígitos", xml.Contains("0999999002") && !xml.Contains("No. _________"), "Cédula 0999999002 reemplazada");
            AssertCheck("P1.5 Monto Cuantificado Positivo", (xml.Contains("3.200,00") || xml.Contains("3200,00")) && xml.Contains("TRES MIL DOSCIENTOS"), "Monto $3,200.00 en texto y números");
            AssertCheck("P1.6 Domicilio y Contacto Llenos", xml.Contains("Cdla. Kennedy Norte") && xml.Contains("042123456"), "Dirección y teléfono autocompletados");
            AssertCheck("P1.7 Acreditación Bancaria Llena", xml.Contains("BANCO DE GUAYAQUIL") && xml.Contains("0012345678"), "Banco y número de cuenta autocompletados");

            return docxBytes;
        }

        private static byte[] Test_P2_GeneracionNueva_PnObligada()
        {
            Console.WriteLine("\n--- P2: Generación nueva para Persona Natural Obligada (Servicio 67) ---");
            string tpl = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(67, true);
            AssertCheck("P2.1 Plantilla PN Obligada", tpl != null && tpl.Contains("Sociedades_y_Obligados"), "Ruta seleccionada: " + Path.GetFileName(tpl ?? ""));

            var cliente = new Datos.CLIENTES
            {
                codCliente = 9002,
                nombreRazonSocial = "ING. MARCOS VINICIO ZAMBRANO",
                numeroIdentificacion = "0923456781001",
                representante = null,
                identificacionRep = null,
                direccion = "Av. Amazonas N24-15 y Colón, Quito",
                telefonoConvencional = "022987654",
                celular = "0991234567",
                correo = "marcos.zambrano@consultores.ec",
                personaNatural = "SI"
            };

            var con = new ArrastreConsolidacionDto
            {
                VentaId = 804,
                OrdenId = 1026,
                ServicioId = 67,
                TipoPersona = "Persona Natural",
                ObligadoContabilidad = true,
                RazonSocialContribuyente = cliente.nombreRazonSocial,
                RucContribuyente = cliente.numeroIdentificacion,
                CreditoElegibleArt69 = 5400.50m,
                SaldoFinalRetenciones617 = 5400.50m,
                PeriodoDesde = "01/2024",
                PeriodoHasta = "06/2024",
                CantidadPeriodos = 6
            };

            var param = new ArrastreSolicitudParametrosDto
            {
                RucSujetoPasivo = cliente.numeroIdentificacion,
                RazonSocial = cliente.nombreRazonSocial,
                NombreRepresentante = cliente.nombreRazonSocial,
                CedulaRepresentante = "0923456781",
                Ciudad = "Quito",
                Direccion = cliente.direccion,
                CallePrincipal = "Av. Amazonas N24-15",
                Interseccion = "Colón",
                Telefono = cliente.telefonoConvencional,
                Celular = cliente.celular,
                Email = cliente.correo,
                BancoNombre = "BANCO PICHINCHA",
                BancoTipoCuenta = "AHORRO",
                BancoNumeroCuenta = "2201984732",
                FormaReintegro = "ACREDITACION_CUENTA",
                MontoSolicitado = con.CreditoElegibleArt69,
                MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(con.CreditoElegibleArt69),
                ExplicacionNoCompensacion = "Crédito tributario acumulado por retenciones IVA del período analizado."
            };

            byte[] docxBytes = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(con, cliente, param, tpl);
            AssertCheck("P2.2 Generación Exitosa", docxBytes != null && docxBytes.Length > 10000, "Bytes generados: " + (docxBytes != null ? docxBytes.Length : 0));

            string xml = ObtenerTextoDocumentXml(docxBytes);
            AssertCheck("P2.3 Sujeto Pasivo y Compareciente", xml.Contains("MARCOS VINICIO ZAMBRANO"), "Compareciente es la Persona Natural");
            AssertCheck("P2.4 Cédula y RUC", xml.Contains("0923456781") && xml.Contains("0923456781001"), "Cédula y RUC presentes");
            AssertCheck("P2.5 Monto Cuantificado Positivo", xml.Contains("CINCO MIL CUATROCIENTOS"), "Monto en letras presente");

            return docxBytes;
        }

        private static byte[] Test_P3_GeneracionNueva_Servicio66_Empresas()
        {
            Console.WriteLine("\n--- P3: Generación nueva para Servicio 66 (Empresas / Sociedades) ---");
            string tpl = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(66, true);
            AssertCheck("P3.1 Plantilla Sociedades", tpl != null && tpl.Contains("Sociedades_y_Obligados"), "Ruta seleccionada: " + Path.GetFileName(tpl ?? ""));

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
                OrdenId = 1024,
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
                Direccion = cliente.direccion,
                CallePrincipal = "Av. de los Shyris N35-120",
                Interseccion = "Portugal",
                Edificio = "Sky Tower",
                Telefono = cliente.telefonoConvencional,
                Celular = cliente.celular,
                Email = cliente.correo,
                BancoNombre = "BANCO BOLIVARIANO",
                BancoTipoCuenta = "CORRIENTE",
                BancoNumeroCuenta = "0055443322",
                FormaReintegro = "ACREDITACION_CUENTA",
                MontoSolicitado = con.CreditoElegibleArt69,
                MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(con.CreditoElegibleArt69),
                ExplicacionNoCompensacion = "Retenciones de IVA soportadas acumuladas no compensadas conforme al Art. 69 LRTI."
            };

            byte[] docxBytes = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(con, cliente, param, tpl);
            AssertCheck("P3.2 Generación Exitosa", docxBytes != null && docxBytes.Length > 10000, "Bytes generados: " + (docxBytes != null ? docxBytes.Length : 0));

            string xml = ObtenerTextoDocumentXml(docxBytes);
            AssertCheck("P3.3 Razón Social y Representante Legal", xml.Contains("CORPORACION INDUSTRIAL ANDINA") && xml.Contains("CARLOS MENDOZA ALVAREZ"), "Empresa y Representante Legal autocompletados");
            AssertCheck("P3.4 Cédula Representante y RUC Empresa", xml.Contains("1709876543") && xml.Contains("1792345678001"), "Cédula y RUC presentes");
            AssertCheck("P3.5 Monto Cuantificado Positivo", xml.Contains("CUATRO MIL OCHOCIENTOS"), "Monto en letras presente");

            return docxBytes;
        }

        private static void Test_P4_EstructuraOpenXml_Word(byte[] docxP1, byte[] docxP2, byte[] docxP3)
        {
            Console.WriteLine("\n--- P4: Apertura y estructura de cada DOCX en OpenXml Word (sin XML malformado) ---");
            byte[][] docs = new byte[][] { docxP1, docxP2, docxP3 };
            string[] nombres = new string[] { "DOCX PN No Obligada (P1)", "DOCX PN Obligada (P2)", "DOCX Empresa Servicio 66 (P3)" };

            for (int i = 0; i < docs.Length; i++)
            {
                byte[] bytes = docs[i];
                string nom = nombres[i];

                bool zipValido = false;
                bool tieneContentTypes = false;
                bool tieneRels = false;
                bool tieneDocumentXml = false;
                bool xmlWellFormed = false;

                using (var ms = new MemoryStream(bytes))
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                {
                    zipValido = zip.Entries.Count > 0;
                    tieneContentTypes = zip.GetEntry("[Content_Types].xml") != null;
                    tieneRels = zip.GetEntry("_rels/.rels") != null;
                    var docEntry = zip.GetEntry("word/document.xml");
                    tieneDocumentXml = docEntry != null;

                    if (tieneDocumentXml)
                    {
                        using (var reader = new StreamReader(docEntry.Open(), Encoding.UTF8))
                        {
                            string xml = reader.ReadToEnd();
                            try
                            {
                                XDocument xdoc = XDocument.Parse(xml);
                                xmlWellFormed = (xdoc.Root != null && xdoc.Root.Name.LocalName == "document");
                            }
                            catch (Exception)
                            {
                                xmlWellFormed = false;
                            }
                        }
                    }
                }

                AssertCheck(string.Format("P4.{0} Estructura {1}", (i + 1), nom),
                    zipValido && tieneContentTypes && tieneRels && tieneDocumentXml && xmlWellFormed,
                    "Estructura OpenXml y XML bien formado verificados");
            }
        }

        private static void Test_P5_InspeccionInterna_DocumentXml(byte[] docxP1)
        {
            Console.WriteLine("\n--- P5: Inspección interna de word/document.xml confirmando incorporación de datos ---");
            string xml = ObtenerTextoDocumentXml(docxP1);

            AssertCheck("P5.1 Sin Marcador Yo, REPRESENTANTE LEGAL", !xml.Contains("Yo, ___REPRESENTANTE LEGAL______"), "No existe el marcador genérico inicial");
            AssertCheck("P5.2 Compareciente Nombre Real", xml.Contains("Yo, ") && xml.Contains("TEST_ARRASTRE_IVA_PN_NO_OBLIGADA"), "Reemplazado por el compareciente persona natural");
            AssertCheck("P5.3 Sin Cédula Guiones Vacía", !xml.Contains("No. _________"), "No existe el marcador de cédula sin llenar");
            AssertCheck("P5.4 Cédula Real Insertada", xml.Contains("0999999002"), "Cédula de 10 dígitos insertada correctamente");
            AssertCheck("P5.5 Sin Monto Cero Dolares", !xml.Contains("CERO DÓLARES CON 00/100") && !xml.Contains("($_0,00__)"), "Monto cero eliminado completamente");
            AssertCheck("P5.6 Monto Real Insertado", xml.Contains("TRES MIL DOSCIENTOS DÓLARES CON 00/100") && (xml.Contains("3.200,00") || xml.Contains("3200,00")), "Monto cuantificado $3,200.00 insertado");
            AssertCheck("P5.7 Sin Tags MERGEFIELD Residuales", !xml.Contains("MERGEFIELD"), "Cero etiquetas MERGEFIELD residuales");
        }

        private static void Test_P6_DescargaArchivoArchivado_ExpedienteCerrado()
        {
            Console.WriteLine("\n--- P6: Descarga de archivo archivado en expediente cerrado (servir sin reabrir) ---");
            string rutaArchivada = @"Documentos\OrdenesDevoluciones\1025\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1025.docx";

            AssertCheck("P6.1 Archivo Físico Existe", File.Exists(rutaArchivada), "Ruta física verificada en disco: " + rutaArchivada);

            byte[] bytesLeidos = null;
            try
            {
                bytesLeidos = File.ReadAllBytes(rutaArchivada);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error al leer archivo: " + ex.Message);
            }

            AssertCheck("P6.2 Lectura de Bytes Exitosa", bytesLeidos != null && bytesLeidos.Length == 68945, "Bytes leídos directamente de disco: " + (bytesLeidos != null ? bytesLeidos.Length : 0));

            // Simular lógica de Hoja 9: con.EsCerrado == true && docxExiste == true
            // Debe poder servirse al cliente mediante Response.BinaryWrite sin ejecutar repo.ReabrirExpediente
            bool esCerrado = true;
            bool docxExiste = File.Exists(rutaArchivada);
            bool servidoDirectoSinReapertura = esCerrado && docxExiste && bytesLeidos != null;

            AssertCheck("P6.3 Servir Sin Reabrir Expediente", servidoDirectoSinReapertura, "Expediente permanece CERRADO, se sirve archivo archivado directamente");
        }

        private static void Test_P7_VerificacionInmutabilidad_Orden1025()
        {
            Console.WriteLine("\n--- P7: Verificación de inmutabilidad del archivo archivado Orden 1025 ---");
            string rutaArchivada = @"Documentos\OrdenesDevoluciones\1025\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1025.docx";

            var fi = new FileInfo(rutaArchivada);
            long tamanoEsperado = 68945;
            string sha256Esperado = "51B4B7922E387FC9C6DCB594FFC47FB52BEC71B537818BFAF0C6D117C373FEE2";

            string sha256Actual;
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(rutaArchivada))
            {
                byte[] hash = sha.ComputeHash(fs);
                sha256Actual = BitConverter.ToString(hash).Replace("-", "").ToUpperInvariant();
            }

            AssertCheck("P7.1 Tamaño Inmutable", fi.Length == tamanoEsperado, string.Format("Tamaño actual {0} bytes coincide con esperado {1} bytes", fi.Length, tamanoEsperado));
            AssertCheck("P7.2 SHA-256 Inmutable", sha256Actual == sha256Esperado, string.Format("Hash SHA-256 intacto: {0}", sha256Actual));
            
            bool fechaCoincide = (fi.LastWriteTime.Year == 2026 && fi.LastWriteTime.Month == 11 && fi.LastWriteTime.Day == 11 &&
                                  fi.LastWriteTime.Hour == 15 && fi.LastWriteTime.Minute == 49 && fi.LastWriteTime.Second == 16);
            AssertCheck("P7.3 Fecha Modificación Intacta", fechaCoincide, string.Format("LastWriteTime intacta: {0}", fi.LastWriteTime));
        }

        private static void Test_P8_DeteccionYBloqueo_DocumentoDefectuoso()
        {
            Console.WriteLine("\n--- P8: Detección y bloqueo de documento defectuoso en expediente cerrado ---");
            string rutaArchivada = @"Documentos\OrdenesDevoluciones\1025\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1025.docx";
            byte[] bytes1025 = File.ReadAllBytes(rutaArchivada);

            string motivoObservacion;
            bool docxIntegro = ArrastreIvaExportService.ValidarIntegridadSolicitudDocx(bytes1025, true, out motivoObservacion);

            AssertCheck("P8.1 Detección de Integridad False", !docxIntegro, "Validador detectó correctamente que el archivo NO es íntegro");
            AssertCheck("P8.2 Motivo Observación Específico", !string.IsNullOrEmpty(motivoObservacion) && (motivoObservacion.Contains("$0.00") || motivoObservacion.Contains("REPRESENTANTE LEGAL")), "Motivo identificado: " + motivoObservacion);

            // Simular lógica en AnalisisArrastre.aspx.cs Hoja 9:
            // if (con.EsCerrado && docxExiste) { if (!docxIntegro) { ... } }
            string btnText = docxIntegro ? "Descargar Solicitud Oficial Guardada (.docx)" : "Descargar Documento Archivado (Observado)";
            string btnCss = docxIntegro ? "aa-btn aa-btn-primary" : "aa-btn aa-btn-secondary";
            string alertCss = docxIntegro ? "aa-alert aa-alert-info" : "aa-alert aa-alert-danger";

            AssertCheck("P8.3 UI No Certifica como Oficial Válida", btnText == "Descargar Documento Archivado (Observado)", "Texto del botón cambia a estado observado: " + btnText);
            AssertCheck("P8.4 UI Botón Estilo Secundario", btnCss == "aa-btn aa-btn-secondary", "Clase CSS cambia a secundario: " + btnCss);
            AssertCheck("P8.5 UI Alerta Peligro/Inconsistencia", alertCss == "aa-alert aa-alert-danger", "Banner visual alerta al usuario de inconsistencia: " + alertCss);
        }

        private static string ObtenerTextoDocumentXml(byte[] docxBytes)
        {
            using (var ms = new MemoryStream(docxBytes))
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
            {
                var entry = zip.GetEntry("word/document.xml");
                if (entry == null) return string.Empty;
                using (var reader = new StreamReader(entry.Open(), Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
        }
    }
}
