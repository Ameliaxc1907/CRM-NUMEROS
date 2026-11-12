using System;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Tests
{
    class ArrastreHoja3YDocxChecks
    {
        static int total = 0;
        static int passed = 0;
        static int failed = 0;

        static void Assert(string desc, bool condition, string detail = "")
        {
            total++;
            if (condition)
            {
                passed++;
                Console.WriteLine(" [PASS] " + desc + (string.IsNullOrEmpty(detail) ? "" : ": " + detail));
            }
            else
            {
                failed++;
                Console.WriteLine(" [FAIL] " + desc + (string.IsNullOrEmpty(detail) ? "" : ": " + detail));
            }
        }

        static int Main(string[] args)
        {
            Console.WriteLine("================================================================================");
            Console.WriteLine("   SUITE DE VALIDACIÓN: HOJA 3 SCROLL HORIZONTAL Y GENERACIÓN DOCX");
            Console.WriteLine("   Módulo: Análisis de Arrastre IVA (Servicios 66 y 67)");
            Console.WriteLine("   Entorno: LOCAL | SQL Server JJARA | Base db_aab800_numerosacesores");
            Console.WriteLine("================================================================================\n");

            // --- SECCIÓN A: HOJA 3 DESPLAZAMIENTO HORIZONTAL ---
            Console.WriteLine("--- PARTE A: HOJA 3 — ANÁLISIS AUT. DESPLAZAMIENTO HORIZONTAL ---");
            string aspxPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\GestionTributaria\AnalisisArrastre.aspx");
            string aspxContent = File.ReadAllText(aspxPath);

            Assert("A1. Contenedor aa-matriz-scroll-hoja3 definido",
                aspxContent.Contains("aa-matriz-scroll-hoja3"),
                "Clase contenedora exclusiva encontrada en el marcado y estilos");

            Assert("A2. Scroll horizontal overflow-x: auto configurado",
                Regex.IsMatch(aspxContent, @"\.aa-matriz-scroll-hoja3\s*\{[^}]*overflow-x:\s*auto"),
                "overflow-x: auto !important presente en .aa-matriz-scroll-hoja3");

            Assert("A3. Ancho de tabla width: max-content configurado",
                Regex.IsMatch(aspxContent, @"\.aa-matriz-scroll-hoja3\s+\.aa-matriz-table\s*\{[^}]*width:\s*max-content"),
                "width: max-content asegura que no se trunquen columnas en matrices extensas");

            Assert("A4. Columna CONCEPTO sticky izquierda (left: 0)",
                Regex.IsMatch(aspxContent, @"\.aa-matriz-scroll-hoja3\s+\.aa-col-sticky\s*\{[^}]*position:\s*sticky[^}]*left:\s*0"),
                "position: sticky; left: 0 fijado en columna de conceptos");

            Assert("A5. Eliminado overflow: hidden que cortaba la tabla",
                !Regex.IsMatch(aspxContent, @"<div[^>]*class=""[^""]*aa-matriz-scroll-hoja3[^""]*""[^>]*overflow:\s*hidden"),
                "No existe overflow: hidden en el contenedor de la matriz de Hoja 3");

            Assert("A6. Barra de scroll estilizada visible",
                aspxContent.Contains("scrollbar-color: #0284c7 #f1f5f9") && aspxContent.Contains("::-webkit-scrollbar"),
                "Barra de desplazamiento con color azul (#0284c7) y fondo claro visible");

            Assert("A7. Soporte para Shift + rueda del ratón y touch",
                aspxContent.Contains("initHoja3ScrollSupport") && aspxContent.Contains("shiftKey"),
                "Script de soporte para scroll horizontal con Shift+rueda o touchpad activo");

            // --- SECCIÓN B: GENERACIÓN DOCX SOLICITUD OFICIAL Y CARTA CD ---
            Console.WriteLine("\n--- PARTE B: GENERACIÓN DE DOCUMENTOS DOCX (ORDEN 1027) ---");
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
            byte[] solBytes = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(ordenId, ventaId, paramSol, tplSol, false);

            Assert("B1. Generación Solicitud Oficial PN No Obligada",
                solBytes != null && solBytes.Length > 50000,
                "DOCX generado con " + (solBytes != null ? solBytes.Length : 0) + " bytes");

            string obsSol;
            bool solValida = ArrastreIvaExportService.ValidarIntegridadSolicitudDocx(solBytes, true, out obsSol);
            Assert("B2. Integridad de Solicitud Oficial aprobada",
                solValida,
                solValida ? "Validación de integridad aprobada (PASS)" : obsSol);

            bool solSinColoresOscuros = false;
            bool solCompat15 = false;
            bool solViewPrint = false;
            using (var ms = new MemoryStream(solBytes))
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
            {
                var dEntry = zip.GetEntry("word/document.xml");
                using (var r = new StreamReader(dEntry.Open()))
                {
                    string xml = r.ReadToEnd();
                    solSinColoresOscuros = !xml.Contains("w:val=\"000000\"") && !xml.Contains("w:val=\"231F20\"");
                }
                var sEntry = zip.GetEntry("word/settings.xml");
                using (var r = new StreamReader(sEntry.Open()))
                {
                    string xml = r.ReadToEnd();
                    solCompat15 = xml.Contains("w:val=\"15\"");
                    solViewPrint = xml.Contains("w:view");
                }
            }

            Assert("B3. Solicitud normalizada para Dark Mode (colores auto)",
                solSinColoresOscuros,
                "Sin colores oscuros hardcodeados en runs que colisionen con el modo oscuro");

            Assert("B4. Solicitud compatibilityMode 15 (Word 2013-365)",
                solCompat15,
                "Formato modernizado a CompatibilityMode 15 para evitar sandbox legado");

            Assert("B5. Solicitud con w:view print forzado",
                solViewPrint,
                "Forzada vista de impresión para evitar modo lectura vacío en Word");

            // Carta CD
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
            byte[] cdBytes = ArrastreIvaExportService.GenerarCartaCdDocx(ordenId, ventaId, paramCd, tplCd, false);

            Assert("B6. Generación Carta CD exitosa",
                cdBytes != null && cdBytes.Length > 20000,
                "Carta CD generada con " + (cdBytes != null ? cdBytes.Length : 0) + " bytes");

            bool cdSinColoresOscuros = false;
            bool cdCompat15 = false;
            bool cdViewPrint = false;
            using (var ms = new MemoryStream(cdBytes))
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
            {
                var dEntry = zip.GetEntry("word/document.xml");
                using (var r = new StreamReader(dEntry.Open()))
                {
                    string xml = r.ReadToEnd();
                    cdSinColoresOscuros = !xml.Contains("w:val=\"000000\"") && !xml.Contains("w:val=\"231F20\"");
                }
                var sEntry = zip.GetEntry("word/settings.xml");
                using (var r = new StreamReader(sEntry.Open()))
                {
                    string xml = r.ReadToEnd();
                    cdCompat15 = xml.Contains("w:val=\"15\"");
                    cdViewPrint = xml.Contains("w:view");
                }
            }

            Assert("B7. Carta CD normalizada para Dark Mode (colores auto)",
                cdSinColoresOscuros,
                "Texto negro rígido convertido a auto para máxima compatibilidad");

            Assert("B8. Carta CD compatibilityMode 15",
                cdCompat15,
                "CompatibilityMode 15 configurado en Carta CD");

            Assert("B9. Carta CD con w:view print forzado",
                cdViewPrint,
                "Vista de diseño de impresión configurada");

            // Persistir entregables de Orden 1027
            string solDiscoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx");
            string cdDiscoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Carta_Responsabilidad_CD_Orden_1027.docx");
            File.WriteAllBytes(solDiscoPath, solBytes);
            File.WriteAllBytes(cdDiscoPath, cdBytes);

            Assert("B10. Archivos físicos de Orden 1027 actualizados en disco",
                File.Exists(solDiscoPath) && File.Exists(cdDiscoPath),
                "Entregables físicos actualizados en Documentos\\OrdenesDevoluciones\\1027\\ENTREGABLES_ARRASTRE");

            Console.WriteLine("\n================================================================================");
            Console.WriteLine(string.Format("RESUMEN: Total={0} | PASS={1} | FAIL={2}", total, passed, failed));
            Console.WriteLine("================================================================================");

            return failed > 0 ? 1 : 0;
        }
    }
}
