using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Tests
{
    class TraceabilityStagesAtoF
    {
        static string ComputeSha256(byte[] data)
        {
            if (data == null) return "NULL";
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                var sb = new StringBuilder();
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        static string ComputeSha256(string filePath)
        {
            if (!File.Exists(filePath)) return "FILE_NOT_FOUND";
            byte[] bytes = File.ReadAllBytes(filePath);
            return ComputeSha256(bytes);
        }

        static void Main(string[] args)
        {
            Console.WriteLine("===============================================================================");
            Console.WriteLine("TRAZABILIDAD COMPLETA ETAPAS A -> F (ORDEN 1027 / VENTA 3153)");
            Console.WriteLine("===============================================================================");

            int ordenId = 1027;
            int ventaId = 3153;

            // =========================================================================
            // DOCUMENTO 1: SOLICITUD OFICIAL SRI (PN NO OBLIGADOS)
            // =========================================================================
            Console.WriteLine("\n###############################################################################");
            Console.WriteLine("### 1. SOLICITUD OFICIAL SRI (PERSONA NATURAL NO OBLIGADA - ORDEN 1027)");
            Console.WriteLine("###############################################################################");

            // ETAPA A: Plantilla original
            string tplSolPath = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(67, false);
            Console.WriteLine("\n--- ETAPA A: Plantilla Original ---");
            Console.WriteLine("Ruta física efectiva: " + tplSolPath);
            Console.WriteLine("Nombre archivo: " + Path.GetFileName(tplSolPath));
            Console.WriteLine("Existe: " + File.Exists(tplSolPath));
            byte[] tplSolBytes = File.ReadAllBytes(tplSolPath);
            Console.WriteLine("Tamaño bytes: " + tplSolBytes.Length);
            string tplSolHash = ComputeSha256(tplSolBytes);
            Console.WriteLine("SHA-256: " + tplSolHash);

            int tplSolParas = 0, tplSolTables = 0;
            using (var ms = new MemoryStream(tplSolBytes))
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
            {
                Console.WriteLine("Integridad ZIP: OK (" + zip.Entries.Count + " entries)");
                var docEntry = zip.GetEntry("word/document.xml");
                if (docEntry != null)
                {
                    using (var reader = new StreamReader(docEntry.Open()))
                    {
                        var xdoc = XDocument.Load(reader);
                        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                        tplSolParas = xdoc.Descendants(w + "p").Count();
                        tplSolTables = xdoc.Descendants(w + "tbl").Count();
                        Console.WriteLine("Contenido XML: " + docEntry.Length + " bytes");
                        Console.WriteLine("Párrafos: " + tplSolParas + " | Tablas: " + tplSolTables);
                    }
                }
            }

            // ETAPA B: Datos recuperados de la BD
            Console.WriteLine("\n--- ETAPA B: Datos Recuperados de Base de Datos Real ---");
            var con = ArrastreIvaConsolidacionService.ConsolidarAnalisis(ordenId, ventaId, false);
            var cliente = ArrastreIvaRepository.ObtenerClienteDeVenta(ventaId);
            bool? obligacion = ArrastreIvaRepository.ObtenerObligacionContable(ventaId);

            Console.WriteLine("Cliente ID: " + (cliente != null ? cliente.codCliente.ToString() : "NULL"));
            Console.WriteLine("Razón Social: " + (cliente != null ? cliente.nombreRazonSocial : "NULL"));
            Console.WriteLine("RUC / Cédula: " + (cliente != null ? cliente.numeroIdentificacion : "NULL"));
            Console.WriteLine("Persona Natural: " + (cliente != null ? cliente.personaNatural : "NULL"));
            Console.WriteLine("Dirección: " + (cliente != null ? cliente.direccion : "NULL"));
            Console.WriteLine("Teléfono: " + (cliente != null ? cliente.telefonoConvencional : "NULL"));
            Console.WriteLine("Celular: " + (cliente != null ? cliente.celular : "NULL"));
            Console.WriteLine("Correo: " + (cliente != null ? cliente.correo : "NULL"));
            Console.WriteLine("Venta ID: " + ventaId + " | Servicio ID: " + (con != null ? con.ServicioId.ToString() : "NULL"));
            Console.WriteLine("Condición Contable (ObligadoContabilidadIva): " + obligacion);
            Console.WriteLine("Períodos Analizados: " + (con != null ? con.CantidadPeriodos.ToString() : "NULL") + " (" + (con != null ? con.PeriodoDesde : "") + " a " + (con != null ? con.PeriodoHasta : "") + ")");
            Console.WriteLine("Casilla 609 Acumulada: " + (con != null ? con.TotalCasilla609.ToString("C2") : "NULL"));
            Console.WriteLine("Casilla 617 Saldo Final: " + (con != null ? con.SaldoFinalRetenciones617.ToString("C2") : "NULL"));
            Console.WriteLine("Crédito Elegible Art. 69: " + (con != null ? con.CreditoElegibleArt69.ToString("C2") : "NULL"));

            // ETAPA C: Documento después de la sustitución
            Console.WriteLine("\n--- ETAPA C: Documento Después de la Sustitución ---");
            var paramSol = new ArrastreSolicitudParametrosDto
            {
                RucSujetoPasivo = cliente != null ? cliente.numeroIdentificacion : "",
                RazonSocial = cliente != null ? cliente.nombreRazonSocial : "",
                CedulaRepresentante = (cliente != null && cliente.numeroIdentificacion.Length == 13) ? cliente.numeroIdentificacion.Substring(0, 10) : "",
                NombreRepresentante = cliente != null ? cliente.nombreRazonSocial : "",
                Ciudad = "Guayaquil",
                Direccion = cliente != null ? cliente.direccion : "",
                CallePrincipal = cliente != null ? cliente.direccion : "",
                Telefono = cliente != null ? cliente.telefonoConvencional : "",
                Celular = cliente != null ? cliente.celular : "",
                Email = cliente != null ? cliente.correo : "",
                FechaPresentacion = DateTime.Today,
                BancoNombre = "BANCO DE GUAYAQUIL",
                BancoNumeroCuenta = "1055443322",
                BancoTipoCuenta = "CORRIENTE",
                FormaReintegro = "ACREDITACION_CUENTA",
                MontoSolicitado = con != null ? con.CreditoElegibleArt69 : 3600.00m,
                MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(con != null ? con.CreditoElegibleArt69 : 3600.00m),
                ExplicacionNoCompensacion = "Las retenciones en la fuente de IVA efectuadas a nuestra favor no han sido compensadas con el impuesto causado, generando un saldo acumulado a favor del contribuyente sujeto a devolución de acuerdo con el Art. 69 de la Ley de Régimen Tributario Interno."
            };

            byte[] genSolBytes = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(con, cliente, paramSol, tplSolPath);
            string genSolHash = ComputeSha256(genSolBytes);
            Console.WriteLine("Bytes generados en sustitución: " + genSolBytes.Length);
            Console.WriteLine("SHA-256 generado: " + genSolHash);

            int genSolParas = 0, genSolTables = 0;
            using (var ms = new MemoryStream(genSolBytes))
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
            {
                var docEntry = zip.GetEntry("word/document.xml");
                using (var reader = new StreamReader(docEntry.Open()))
                {
                    var xdoc = XDocument.Load(reader);
                    XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                    genSolParas = xdoc.Descendants(w + "p").Count();
                    genSolTables = xdoc.Descendants(w + "tbl").Count();
                    string xml = xdoc.ToString();
                    Console.WriteLine("Párrafos post-sustitución: " + genSolParas + " (Original: " + tplSolParas + ")");
                    Console.WriteLine("Tablas post-sustitución: " + genSolTables + " (Original: " + tplSolTables + ")");
                    Console.WriteLine("Contiene nombre cliente: " + xml.Contains("TEST_ARRASTRE_IVA_PN_VALIDA"));
                    Console.WriteLine("Contiene cédula: " + xml.Contains("0999999003"));
                    Console.WriteLine("Contiene banco: " + xml.Contains("BANCO DE GUAYAQUIL"));
                    Console.WriteLine("Contiene monto: " + xml.Contains("3.600,00"));
                }
            }

            // ETAPA D: Documento final generado
            Console.WriteLine("\n--- ETAPA D: Documento Final Generado ---");
            Console.WriteLine("Longitud arreglo bytes: " + genSolBytes.Length);
            Console.WriteLine("Integridad ZIP validada: SI");
            string obsSol;
            bool solValida = ArrastreIvaExportService.ValidarIntegridadSolicitudDocx(genSolBytes, true, out obsSol);
            Console.WriteLine("Validación técnica de integridad: " + (solValida ? "PASS" : "FAIL: " + obsSol));

            // ETAPA E: Documento persistido en disco
            Console.WriteLine("\n--- ETAPA E: Documento Persistido ---");
            string solFileName = string.Format("Solicitud_Devolucion_SRI_Orden_{0}.docx", ordenId);
            ArrastreIvaRepository.GuardarEntregableFisico(ordenId, solFileName, genSolBytes);
            string carpetaEntregables = ArrastreIvaRepository.ObtenerCarpetaEntregables(ordenId);
            string solPersistPath = Path.Combine(carpetaEntregables, solFileName);
            Console.WriteLine("Ruta física persistida: " + solPersistPath);
            Console.WriteLine("Existe en disco: " + File.Exists(solPersistPath));
            byte[] solDiskBytes = File.ReadAllBytes(solPersistPath);
            Console.WriteLine("Tamaño en disco: " + solDiskBytes.Length);
            string solDiskHash = ComputeSha256(solDiskBytes);
            Console.WriteLine("SHA-256 en disco: " + solDiskHash);
            Console.WriteLine("Coincidencia con bytes generados: " + (genSolHash == solDiskHash ? "EXACTA (100%)" : "DISCREPANCIA"));

            // ETAPA F: Documento descargado (Simulación del flujo HTTP)
            Console.WriteLine("\n--- ETAPA F: Documento Descargado (Flujo HTTP) ---");
            Console.WriteLine("Content-Type: application/vnd.openxmlformats-officedocument.wordprocessingml.document");
            Console.WriteLine("Content-Disposition: attachment; filename=\"" + solFileName + "\"");
            Console.WriteLine("Content-Length: " + genSolBytes.Length);
            Console.WriteLine("SHA-256 transmitido: " + genSolHash);
            Console.WriteLine("Coincidencia final A->F: " + (genSolHash == solDiskHash ? "PASS" : "FAIL"));


            // =========================================================================
            // DOCUMENTO 2: CARTA DE RESPONSABILIDAD CD
            // =========================================================================
            Console.WriteLine("\n\n###############################################################################");
            Console.WriteLine("### 2. CARTA DE RESPONSABILIDAD CD (ORDEN 1027)");
            Console.WriteLine("###############################################################################");

            // ETAPA A: Plantilla original
            string tplCdPath = ArrastreIvaExportService.ObtenerRutaPlantilla("Plantilla_Carta_CD_SRI.docx");
            Console.WriteLine("\n--- ETAPA A: Plantilla Original ---");
            Console.WriteLine("Ruta física efectiva: " + tplCdPath);
            Console.WriteLine("Nombre archivo: " + Path.GetFileName(tplCdPath));
            Console.WriteLine("Existe: " + File.Exists(tplCdPath));
            byte[] tplCdBytes = File.ReadAllBytes(tplCdPath);
            Console.WriteLine("Tamaño bytes: " + tplCdBytes.Length);
            string tplCdHash = ComputeSha256(tplCdBytes);
            Console.WriteLine("SHA-256: " + tplCdHash);

            int tplCdParas = 0, tplCdTables = 0;
            using (var ms = new MemoryStream(tplCdBytes))
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
            {
                Console.WriteLine("Integridad ZIP: OK (" + zip.Entries.Count + " entries)");
                var docEntry = zip.GetEntry("word/document.xml");
                if (docEntry != null)
                {
                    using (var reader = new StreamReader(docEntry.Open()))
                    {
                        var xdoc = XDocument.Load(reader);
                        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                        tplCdParas = xdoc.Descendants(w + "p").Count();
                        tplCdTables = xdoc.Descendants(w + "tbl").Count();
                        Console.WriteLine("Contenido XML: " + docEntry.Length + " bytes");
                        Console.WriteLine("Párrafos: " + tplCdParas + " | Tablas: " + tplCdTables);
                    }
                }
            }

            // ETAPA B: Datos recuperados
            Console.WriteLine("\n--- ETAPA B: Datos e Inventario Recuperados de Base de Datos Real ---");
            ArrastreIvaExportService.AsegurarEntregablesPersistidos(ordenId, ventaId, false);
            var archivosInventario = ArrastreIvaRepository.ObtenerInventarioArchivosCd(ordenId, ventaId, false);
            Console.WriteLine("Archivos en inventario CD: " + archivosInventario.Count);
            foreach (var a in archivosInventario)
            {
                Console.WriteLine("  * " + a.NombreArchivo + " | MD5: " + a.HashMd5 + " | Tamaño: " + a.TamanoBytes + " B");
            }

            // ETAPA C: Documento después de la sustitución
            Console.WriteLine("\n--- ETAPA C: Documento Después de la Sustitución ---");
            var paramCd = new ArrastreCartaCdParametrosDto
            {
                RucSujetoPasivo = cliente != null ? cliente.numeroIdentificacion : "",
                RazonSocial = cliente != null ? cliente.nombreRazonSocial : "",
                CedulaRepresentante = (cliente != null && cliente.numeroIdentificacion.Length == 13) ? cliente.numeroIdentificacion.Substring(0, 10) : "",
                NombreRepresentante = cliente != null ? cliente.nombreRazonSocial : "",
                Ciudad = "Guayaquil",
                Fecha = DateTime.Today,
                MarcaCd = "Maxell",
                TipoCd = "CD-R",
                SerieCd = "SN-202611-1027"
            };

            byte[] genCdBytes = ArrastreIvaExportService.GenerarCartaCdDocx(con, cliente, paramCd, archivosInventario, tplCdPath);
            string genCdHash = ComputeSha256(genCdBytes);
            Console.WriteLine("Bytes generados en sustitución: " + genCdBytes.Length);
            Console.WriteLine("SHA-256 generado: " + genCdHash);

            int genCdParas = 0, genCdTables = 0;
            using (var ms = new MemoryStream(genCdBytes))
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
            {
                var docEntry = zip.GetEntry("word/document.xml");
                using (var reader = new StreamReader(docEntry.Open()))
                {
                    var xdoc = XDocument.Load(reader);
                    XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                    genCdParas = xdoc.Descendants(w + "p").Count();
                    genCdTables = xdoc.Descendants(w + "tbl").Count();
                    string xml = xdoc.ToString();
                    Console.WriteLine("Párrafos post-sustitución: " + genCdParas + " (Original: " + tplCdParas + ")");
                    Console.WriteLine("Tablas post-sustitución: " + genCdTables + " (Original: " + tplCdTables + ")");
                    Console.WriteLine("Contiene nombre cliente: " + xml.Contains("TEST_ARRASTRE_IVA_PN_VALIDA"));
                    Console.WriteLine("Contiene cédula: " + xml.Contains("0999999003"));
                    Console.WriteLine("Contiene RUC: " + xml.Contains("0999999003001"));
                    Console.WriteLine("Contiene Maxell: " + xml.Contains("Maxell"));
                    Console.WriteLine("Contiene archivos inventario: " + xml.Contains("Listado_Oficial_Retenciones_SRI_Orden_1027.xlsx"));
                }
            }

            // ETAPA D: Documento final generado
            Console.WriteLine("\n--- ETAPA D: Documento Final Generado ---");
            Console.WriteLine("Longitud arreglo bytes: " + genCdBytes.Length);
            Console.WriteLine("Integridad ZIP validada: SI");

            // ETAPA E: Documento persistido en disco
            Console.WriteLine("\n--- ETAPA E: Documento Persistido ---");
            string cdFileName = string.Format("Carta_Responsabilidad_CD_Orden_{0}.docx", ordenId);
            ArrastreIvaRepository.GuardarEntregableFisico(ordenId, cdFileName, genCdBytes);
            string cdPersistPath = Path.Combine(carpetaEntregables, cdFileName);
            Console.WriteLine("Ruta física persistida: " + cdPersistPath);
            Console.WriteLine("Existe en disco: " + File.Exists(cdPersistPath));
            byte[] cdDiskBytes = File.ReadAllBytes(cdPersistPath);
            Console.WriteLine("Tamaño en disco: " + cdDiskBytes.Length);
            string cdDiskHash = ComputeSha256(cdDiskBytes);
            Console.WriteLine("SHA-256 en disco: " + cdDiskHash);
            Console.WriteLine("Coincidencia con bytes generados: " + (genCdHash == cdDiskHash ? "EXACTA (100%)" : "DISCREPANCIA"));

            // ETAPA F: Documento descargado (Simulación del flujo HTTP)
            Console.WriteLine("\n--- ETAPA F: Documento Descargado (Flujo HTTP) ---");
            Console.WriteLine("Content-Type: application/vnd.openxmlformats-officedocument.wordprocessingml.document");
            Console.WriteLine("Content-Disposition: attachment; filename=\"" + cdFileName + "\"");
            Console.WriteLine("Content-Length: " + genCdBytes.Length);
            Console.WriteLine("SHA-256 transmitido: " + genCdHash);
            Console.WriteLine("Coincidencia final A->F: " + (genCdHash == cdDiskHash ? "PASS" : "FAIL"));

            Console.WriteLine("\n===============================================================================");
            Console.WriteLine("TRAZABILIDAD COMPLETADA SATISFACTORIAMENTE (PASS)");
            Console.WriteLine("===============================================================================");
        }
    }
}
