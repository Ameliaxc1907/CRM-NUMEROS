using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using AspxMvc.Datos;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Tests
{
    public class EjecutarPruebaVentaRealPnNoObligada
    {
        private const string ConnectionString = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;MultipleActiveResultSets=True;";

        public static void Main()
        {
            Console.WriteLine("================================================================================");
            Console.WriteLine("   CREACIÓN DE VENTA DE PRUEBA Y VALIDACIÓN REAL DE DOCUMENTOS SRI (LOCAL)");
            Console.WriteLine("   Servicio 67: Devolución Retención IVA Personas Naturales No Obligadas");
            Console.WriteLine("   Entorno: SQL Server localhost / JJARA | db_aab800_numerosacesores");
            Console.WriteLine("================================================================================\n");

            // 1. Verificación estricta de entorno
            VerificarEntornoLocal();

            // 2. Verificación de inmutabilidad previa de la Orden 1025
            string sha256Orden1025Inicial = ObtenerSha256Archivo(@"Documentos\OrdenesDevoluciones\1025\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1025.docx");
            Console.WriteLine("Hash SHA-256 Orden 1025 (Inicial): " + sha256Orden1025Inicial);

            // 3. Creación o recuperación de cliente sintético independiente
            int clienteId = AsegurarClienteSintetico();
            Console.WriteLine("Cliente de prueba ID: " + clienteId);

            // 4. Creación o recuperación de Venta independiente en GTCLIENTESSERVICIOS
            int ventaId = ObtenerOCrearVentaPrueba(clienteId);
            Console.WriteLine("Venta nueva ID: " + ventaId);

            // 5. Creación o recuperación de Orden independiente en GTORDENESDEVOLUCIONES
            int ordenId = ObtenerOCrearOrdenPrueba(ventaId);
            Console.WriteLine("Orden nueva ID: " + ordenId);

            // 6. Preparación de datos tributarios persistidos (Períodos F104, Comprobantes Aprobados, Conciliación)
            PrepararDatosTributarios(ordenId, ventaId);
            Console.WriteLine("Datos tributarios sintéticos persistidos exitosamente para Orden #" + ordenId);

            // 7. Consolidación tributaria del análisis
            var repo = new ArrastreIvaRepository();
            var con = ArrastreIvaConsolidacionService.ConsolidarAnalisis(ordenId, ventaId, false);
            Console.WriteLine(string.Format("\n--- Consolidación Orden #{0} ---", ordenId));
            Console.WriteLine("Períodos analizados: " + con.CantidadPeriodos);
            Console.WriteLine("Saldo Final Retenciones (Casilla 617): $" + con.SaldoFinalRetenciones617.ToString("N2"));
            Console.WriteLine("Crédito Elegible Art. 69: $" + con.CreditoElegibleArt69.ToString("N2"));
            Console.WriteLine("Bloqueos de validación: " + con.BloqueosValidacion.Count);
            Console.WriteLine("Estado validación cierre: " + con.EstadoValidacionCierre);
            Console.WriteLine("Es cerrado: " + con.EsCerrado);

            // 8. Generación real de entregables
            GenerarYValidarEntregablesReales(ordenId, ventaId, con);

            // 9. Verificación de inmutabilidad final de la Orden 1025
            string sha256Orden1025Final = ObtenerSha256Archivo(@"Documentos\OrdenesDevoluciones\1025\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1025.docx");
            Console.WriteLine("\nHash SHA-256 Orden 1025 (Final): " + sha256Orden1025Final);
            if (sha256Orden1025Inicial != sha256Orden1025Final)
            {
                throw new InvalidOperationException("ALERTA CRÍTICA: El archivo de la Orden 1025 fue modificado.");
            }
            Console.WriteLine("CONFIRMACIÓN: La Orden 1025 no sufrió ninguna alteración (SHA-256 idéntico).");

            // 10. Confirmación de que la nueva orden continúa ABIERTA
            ConfirmarOrdenAbierta(ordenId);
            Console.WriteLine("CONFIRMACIÓN: La Orden #" + ordenId + " permanece en estado ABIERTO (PROCESAR), sin cierre.");

            Console.WriteLine("\n================================================================================");
            Console.WriteLine("   EJECUCIÓN COMPLETADA CON ÉXITO — TODOS LOS DOCUMENTOS VERIFICADOS");
            Console.WriteLine("================================================================================");
        }

        private static void VerificarEntornoLocal()
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT @@SERVERNAME AS Srv, DB_NAME() AS Db";
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string srv = reader["Srv"].ToString();
                            string db = reader["Db"].ToString();
                            Console.WriteLine(string.Format("Conexión confirmada -> Servidor: {0} | Base de datos: {1}", srv, db));
                            if (!db.Equals("db_aab800_numerosacesores", StringComparison.OrdinalIgnoreCase))
                            {
                                throw new InvalidOperationException("La base de datos debe ser exclusivamente db_aab800_numerosacesores.");
                            }
                        }
                    }
                }
            }
        }

        private static int AsegurarClienteSintetico()
        {
            string ruc = "0999999003001";
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT codCliente FROM dbo.CLIENTES WHERE numeroIdentificacion = @ruc";
                    cmd.Parameters.AddWithValue("@ruc", ruc);
                    object res = cmd.ExecuteScalar();
                    if (res != null && res != DBNull.Value)
                    {
                        return Convert.ToInt32(res);
                    }

                    cmd.Parameters.Clear();
                    cmd.CommandText = @"
                        INSERT INTO dbo.CLIENTES (
                            nombreRazonSocial, numeroIdentificacion, personaNatural,
                            direccion, telefonoConvencional, celular, correo, estado
                        ) VALUES (
                            'TEST_ARRASTRE_IVA_PN_VALIDA', @ruc, 'SI',
                            'Av. 9 de Octubre 100 y Malecon Simon Bolivar, Guayaquil',
                            '042998877', '0987654322', 'test.arrastre.pn@numeros-soft.ec',
                            'A'
                        );
                        SELECT SCOPE_IDENTITY();";
                    cmd.Parameters.AddWithValue("@ruc", ruc);
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        private static int ObtenerOCrearVentaPrueba(int clienteId)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT TOP 1 sec FROM dbo.GTCLIENTESSERVICIOS WHERE idCliente = @clienteId AND idServicio = 67 AND estado IN ('ACTIVO', 'PROCESADO') ORDER BY sec DESC";
                    cmd.Parameters.AddWithValue("@clienteId", clienteId);
                    object res = cmd.ExecuteScalar();
                    if (res != null && res != DBNull.Value) return Convert.ToInt32(res);

                    cmd.Parameters.Clear();
                    cmd.CommandText = @"
                        INSERT INTO dbo.GTCLIENTESSERVICIOS (
                            idCliente, idServicio, ObligadoContabilidadIva,
                            periodicidad, mes, anio, mesHasta, anioHasta,
                            Detalle, FechaVenta, EsVentaDevoluciones, estado,
                            fechaRegistro, tarifaIvaMensual, valor, total,
                            idVendedor1, idUser
                        ) VALUES (
                            @clienteId, 67, 0,
                            2, 1, 2024, 6, 2024,
                            'PRUEBA INTEGRAL ARRASTRE IVA PN NO OBLIGADA - DOCS SRI',
                            GETDATE(), 1, 'ACTIVO',
                            GETDATE(), 0, 3600.00, 3600.00,
                            54, 54
                        );
                        SELECT SCOPE_IDENTITY();";
                    cmd.Parameters.AddWithValue("@clienteId", clienteId);
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        private static int ObtenerOCrearOrdenPrueba(int ventaId)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT TOP 1 Id FROM dbo.GTORDENESDEVOLUCIONES WHERE VentaId = @ventaId AND Estado = 'PROCESAR' ORDER BY Id DESC";
                    cmd.Parameters.AddWithValue("@ventaId", ventaId);
                    object res = cmd.ExecuteScalar();
                    if (res != null && res != DBNull.Value) return Convert.ToInt32(res);

                    cmd.Parameters.Clear();
                    cmd.CommandText = @"
                        INSERT INTO dbo.GTORDENESDEVOLUCIONES (
                            VentaId, Estado, FechaCreacion, CreadoPor,
                            FechaActualizacion, ActualizadoPor,
                            FechaDesde, FechaHasta, ValorSaldoFavorEstimado, ValorRecuperable
                        ) VALUES (
                            @ventaId, 'PROCESAR', GETDATE(), 54,
                            GETDATE(), 54,
                            '2024-01-01', '2024-06-30', 3600.00, 3600.00
                        );
                        SELECT SCOPE_IDENTITY();";
                    cmd.Parameters.AddWithValue("@ventaId", ventaId);
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        private static void PrepararDatosTributarios(int ordenId, int ventaId)
        {
            var repo = new ArrastreIvaRepository();

            // 1. Limpiar datos previos si existieran para esta orden de prueba
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        DELETE FROM dbo.GTArrastreIvaConciliacion WHERE OrdenId = @ordenId;
                        DELETE FROM dbo.GTArrastreIvaMovimientoComprobante WHERE OrdenId = @ordenId;
                        DELETE FROM dbo.GTArrastreIvaComprobante WHERE OrdenId = @ordenId;
                        DELETE FROM dbo.GTArrastreIvaPeriodo WHERE OrdenId = @ordenId;";
                    cmd.Parameters.AddWithValue("@ordenId", ordenId);
                    cmd.ExecuteNonQuery();
                }
            }

            // 2. Períodos F104 (6 meses consecutivos, $600 retenciones por mes)
            var periodos = new List<ArrastrePeriodoDto>();
            decimal saldoAcum = 0;
            for (int m = 1; m <= 6; m++)
            {
                decimal retMes = 600.00m;
                decimal saldoAnt = saldoAcum;
                saldoAcum += retMes;

                periodos.Add(new ArrastrePeriodoDto
                {
                    OrdenId = ordenId,
                    Anio = 2024,
                    Mes = m,
                    NumeroPeriodoSecuencia = m,
                    TipoDeclaracion = "ORIGINAL",
                    NumeroFormularioSRI = "10420240" + m.ToString("D2") + "001",
                    Dec411 = 5000.00m,
                    Dec419 = 5000.00m,
                    Dec482 = 0,
                    Dec499 = 5000.00m,
                    Dec510 = 4000.00m,
                    Dec519 = 4000.00m,
                    Dec563 = 0,
                    Dec564 = 480.00m,
                    Dec601 = 600.00m,
                    Dec602 = 480.00m,
                    Dec605 = 0,
                    Dec606 = 0,
                    Dec609 = retMes,
                    Dec613 = 0,
                    Dec615 = saldoAnt,
                    Dec617 = saldoAcum,
                    Dec620 = 0,
                    RucContribuyente = "0999999003001",
                    RazonSocialContribuyente = "TEST_ARRASTRE_IVA_PN_VALIDA",
                    ArchivoOrigen = string.Format("F104_2024_{0:D2}_TEST.xml", m),
                    EsVersionVigente = true
                });
            }
            repo.GuardarPeriodos(ordenId, periodos, 54);

            // 3. Comprobantes de Retención (6 comprobantes sintéticos aprobados)
            for (int m = 1; m <= 6; m++)
            {
                string sec = m.ToString("D9");
                string clave = string.Format("15{0:D2}20240117900112230012001001{1}123456781", m, sec.Substring(1));
                var comp = new ArrastreComprobanteDto
                {
                    OrdenId = ordenId,
                    ClaveAccesoSRI = clave,
                    RucEmisor = "1790011223001",
                    RazonSocialEmisor = "AGENCIA DE SERVICIOS CORPORATIVOS S.A.",
                    EstablecimientoRetencion = "001",
                    PuntoEmisionRetencion = "001",
                    SecuencialRetencion = sec,
                    FechaEmisionRetencion = new DateTime(2024, m, 15),
                    FechaPagoEfectiva = new DateTime(2024, m, 15),
                    BaseImponible = 5000.00m,
                    ValorRetenidoTotal = 600.00m,
                    PorcentajeRetencion = 100.00m,
                    PeriodoFiscalAnio = 2024,
                    PeriodoFiscalMes = m,
                    EsElectronico = true,
                    OrigenDato = "XML",
                    ExisteEnXml = true,
                    ExisteEnLevantamientoSri = true,
                    ValorRetenidoXml = 600.00m,
                    ValorRetenidoSri = 600.00m,
                    DiferenciaValorSriVsXml = 0m,
                    EstadoAuditoria = "APROBADO",
                    EstadoElegibilidad = "ELEGIBLE",
                    EstadoCaducidad = "VIGENTE",
                    UsuarioCarga = 54,
                    FechaCarga = DateTime.Now
                };
                int compId = repo.AgregarComprobante(ordenId, comp, 54);
                repo.RegistrarConciliacionComprobante(ordenId, compId, EstadoConciliacionComprobante.Conciliado, "Cotejo XML vs SRI exacto.", 54);
                repo.AprobarComprobante(ordenId, compId, 54, "Aprobación técnica de soporte cotejado.");
            }

            // 4. Conciliación sin diferencias
            var concils = new List<ArrastreConciliacionPeriodoDto>();
            for (int m = 1; m <= 6; m++)
            {
                var cp = new ArrastreConciliacionPeriodoDto
                {
                    PeriodoAnio = 2024,
                    PeriodoMes = m,
                    ValidadoPorAsesor = true,
                    FechaValidacion = DateTime.Now,
                    UsuarioValidaId = 54,
                    ObservacionesAsesor = "Conciliado exacto sin diferencias.",
                    Rubros = new List<ArrastreConciliacionRubroDto>
                    {
                        new ArrastreConciliacionRubroDto
                        {
                            TipoMayor = TipoMayorContable.RetencionesIva,
                            ValorDeclarado = 600.00m,
                            ValorLevantadoSri = 600.00m,
                            ValorMayor = 0,
                            DiferenciaDeclaradoVsMayor = 0,
                            DiferenciaDeclaradoVsLevantado = 0,
                            DiferenciaLevantadoVsMayor = 0,
                            EstadoConciliacion = EstadoConciliacionEnum.Conciliado
                        }
                    }
                };
                concils.Add(cp);
            }
            repo.GuardarConciliaciones(ordenId, concils, 54);
        }

        private static void GenerarYValidarEntregablesReales(int ordenId, int ventaId, ArrastreConsolidacionDto con)
        {
            Console.WriteLine("\n--- Generación y Persistencia Real de Entregables ---");

            // A. Asegurar entregables base (Listados Excel, CSV, Reporte Consolidado)
            ArrastreIvaExportService.AsegurarEntregablesPersistidos(ordenId, ventaId, false);

            // B. Parámetros de Solicitud Oficial
            var paramSol = new ArrastreSolicitudParametrosDto
            {
                RucSujetoPasivo = "0999999003001",
                RazonSocial = "TEST_ARRASTRE_IVA_PN_VALIDA",
                NombreRepresentante = "TEST_ARRASTRE_IVA_PN_VALIDA",
                CedulaRepresentante = "0999999003",
                Ciudad = "Guayaquil",
                Direccion = "Av. 9 de Octubre 100 y Malecon Simon Bolivar, Guayaquil",
                CallePrincipal = "Av. 9 de Octubre 100",
                Interseccion = "Malecon Simon Bolivar",
                Telefono = "042998877",
                Celular = "0987654322",
                Email = "test.arrastre.pn@numeros-soft.ec",
                BancoNombre = "BANCO DE GUAYAQUIL",
                BancoTipoCuenta = "CORRIENTE",
                BancoNumeroCuenta = "1055443322",
                FormaReintegro = "ACREDITACION_CUENTA",
                MontoSolicitado = con.CreditoElegibleArt69,
                MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(con.CreditoElegibleArt69),
                FechaPresentacion = DateTime.Today
            };

            string tplSol = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(67, false);
            byte[] bytesSol = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(ordenId, ventaId, paramSol, tplSol, false);
            string fSol = string.Format("Solicitud_Devolucion_SRI_Orden_{0}.docx", ordenId);
            ArrastreIvaRepository.GuardarEntregableFisico(ordenId, fSol, bytesSol);
            Console.WriteLine("Solicitud Oficial DOCX generada y guardada: " + fSol + " (" + bytesSol.Length + " bytes)");

            // C. Parámetros de Carta CD
            var paramCd = new ArrastreCartaCdParametrosDto
            {
                RucSujetoPasivo = "0999999003001",
                RazonSocial = "TEST_ARRASTRE_IVA_PN_VALIDA",
                NombreRepresentante = "TEST_ARRASTRE_IVA_PN_VALIDA",
                CedulaRepresentante = "0999999003",
                Ciudad = "Guayaquil",
                Fecha = DateTime.Today,
                MarcaCd = "Maxell",
                TipoCd = "CD-R",
                SerieCd = "SN-2024-CD1"
            };

            string tplCd = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "baseFormato", "Plantilla_Carta_CD_SRI.docx");
            if (!File.Exists(tplCd)) tplCd = Path.Combine(Directory.GetCurrentDirectory(), "baseFormato", "Plantilla_Carta_CD_SRI.docx");

            byte[] bytesCd = ArrastreIvaExportService.GenerarCartaCdDocx(ordenId, ventaId, paramCd, tplCd, false);
            string fCd = string.Format("Carta_Responsabilidad_CD_Orden_{0}.docx", ordenId);
            ArrastreIvaRepository.GuardarEntregableFisico(ordenId, fCd, bytesCd);
            Console.WriteLine("Carta CD DOCX generada y guardada: " + fCd + " (" + bytesCd.Length + " bytes)");

            // D. Paquete ZIP para CD
            byte[] bytesZip = ArrastreIvaExportService.GenerarPaqueteCdZip(ordenId, ventaId, false);
            string fZip = string.Format("Archivos_CD_Devolucion_IVA_Orden_{0}.zip", ordenId);
            ArrastreIvaRepository.GuardarEntregableFisico(ordenId, fZip, bytesZip);
            Console.WriteLine("Paquete ZIP CD generado y guardado: " + fZip + " (" + (bytesZip != null ? bytesZip.Length : 0) + " bytes)");

            // E. Validar archivos en disco
            string dirEntregables = Path.Combine("Documentos", "OrdenesDevoluciones", ordenId.ToString(), "ENTREGABLES_ARRASTRE");
            Console.WriteLine("\n--- Directorio de entregables físicos: " + dirEntregables + " ---");
            var files = Directory.GetFiles(dirEntregables);
            foreach (var f in files)
            {
                var fi = new FileInfo(f);
                string hashSha = ObtenerSha256Archivo(f);
                string hashMd5 = ObtenerMd5Archivo(f);
                Console.WriteLine(string.Format(" - {0} | {1} bytes | SHA256: {2} | MD5: {3}", fi.Name, fi.Length, hashSha.Substring(0, 16) + "...", hashMd5));
            }

            // F. Inspección OpenXML de Solicitud Oficial
            Console.WriteLine("\n--- Inspección Interna OpenXML: Solicitud Oficial SRI ---");
            ValidarContenidoSolicitudOficial(bytesSol, con);

            // G. Inspección OpenXML de Carta CD
            Console.WriteLine("\n--- Inspección Interna OpenXML: Carta CD SRI ---");
            ValidarContenidoCartaCd(bytesCd, ordenId);
        }

        private static void ValidarContenidoSolicitudOficial(byte[] docxBytes, ArrastreConsolidacionDto con)
        {
            using (var ms = new MemoryStream(docxBytes))
            using (var zip = new ZipArchive(ms))
            {
                var entry = zip.GetEntry("word/document.xml");
                if (entry == null) throw new InvalidOperationException("word/document.xml no encontrado en Solicitud Oficial.");

                using (var reader = new StreamReader(entry.Open(), Encoding.UTF8))
                {
                    string xml = reader.ReadToEnd();

                    // 1. Compareciente
                    AssertCheck("Sol.1 Compareciente es Persona Natural", xml.Contains("TEST_ARRASTRE_IVA_PN_VALIDA") && !xml.Contains("REPRESENTANTE LEGAL"), "Nombre del contribuyente correcto sin texto genérico");

                    // 2. Cédula
                    AssertCheck("Sol.2 Cédula de 10 dígitos", xml.Contains("0999999003") && !xml.Contains("No. _________"), "Cédula 0999999003 presente");

                    // 3. Monto
                    AssertCheck("Sol.3 Monto en cifras y letras", (xml.Contains("3.600,00") || xml.Contains("3600,00")) && xml.Contains("TRES MIL SEISCIENTOS"), "Monto cuantificado $3,600.00 correcto");

                    // 4. Períodos
                    AssertCheck("Sol.4 Períodos fiscales", xml.Contains("Enero") && xml.Contains("Junio") && xml.Contains("2024"), "Períodos Enero a Junio 2024 presentes");

                    // 5. Domicilio
                    AssertCheck("Sol.5 Domicilio y Ciudad", xml.Contains("Av. 9 de Octubre 100") && xml.Contains("Guayaquil"), "Dirección y ciudad completadas");

                    // 6. Banco
                    AssertCheck("Sol.6 Acreditación Bancaria", xml.Contains("BANCO DE GUAYAQUIL") && xml.Contains("1055443322"), "Banco y número de cuenta completados");

                    // 7. Sin MERGEFIELD residuales
                    AssertCheck("Sol.7 Sin MERGEFIELD residuales", !xml.Contains("MERGEFIELD"), "Cero etiquetas MERGEFIELD");
                }
            }
        }

        private static void ValidarContenidoCartaCd(byte[] docxBytes, int ordenId)
        {
            using (var ms = new MemoryStream(docxBytes))
            using (var zip = new ZipArchive(ms))
            {
                var entry = zip.GetEntry("word/document.xml");
                if (entry == null) throw new InvalidOperationException("word/document.xml no encontrado en Carta CD.");

                using (var reader = new StreamReader(entry.Open(), Encoding.UTF8))
                {
                    string xml = reader.ReadToEnd();

                    // 1. Sin texto dummy SEHOLME / HOLGUIN
                    AssertCheck("CartaCd.1 Sin datos dummy del template", !xml.Contains("HOLGUIN") && !xml.Contains("SEHOLME"), "No contiene datos dummy del ejemplo oficial");

                    // 2. Compareciente Persona Natural
                    AssertCheck("CartaCd.2 Compareciente Persona Natural", xml.Contains("TEST_ARRASTRE_IVA_PN_VALIDA") && xml.Contains("0999999003"), "Nombre y cédula presentes en la carta");

                    // 3. RUC y Ciudad
                    AssertCheck("CartaCd.3 RUC y Ciudad Guayaquil", xml.Contains("0999999003001") && xml.Contains("Guayaquil"), "RUC y Guayaquil presentes");

                    // 4. Firma contribuyente
                    AssertCheck("CartaCd.4 Pie de firma", xml.Contains("Contribuyente: TEST_ARRASTRE_IVA_PN_VALIDA"), "Pie de firma adaptado para Persona Natural");

                    // 5. Tabla de archivos e inventario
                    AssertCheck("CartaCd.5 Archivos de esta orden listados", xml.Contains("Orden_" + ordenId), "La tabla contiene los archivos específicos de la orden #" + ordenId);
                }
            }
        }

        private static void ConfirmarOrdenAbierta(int ordenId)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT Estado FROM dbo.GTORDENESDEVOLUCIONES WHERE Id = @ordenId";
                    cmd.Parameters.AddWithValue("@ordenId", ordenId);
                    string estado = cmd.ExecuteScalar()?.ToString();
                    AssertCheck("Orden.Estado Abierto", estado == "PROCESAR", "Estado en BD es PROCESAR (Abierto, no cerrado): " + estado);
                }
            }
        }

        private static string ObtenerSha256Archivo(string ruta)
        {
            if (!File.Exists(ruta)) return "NO_EXISTE";
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(ruta))
            {
                byte[] h = sha.ComputeHash(fs);
                return BitConverter.ToString(h).Replace("-", "").ToUpperInvariant();
            }
        }

        private static string ObtenerMd5Archivo(string ruta)
        {
            if (!File.Exists(ruta)) return "NO_EXISTE";
            using (var md5 = MD5.Create())
            using (var fs = File.OpenRead(ruta))
            {
                byte[] h = md5.ComputeHash(fs);
                return BitConverter.ToString(h).Replace("-", "").ToLowerInvariant();
            }
        }

        private static void AssertCheck(string testName, bool condition, string detail)
        {
            if (condition)
            {
                Console.WriteLine(string.Format(" [PASS] {0}: {1}", testName, detail));
            }
            else
            {
                Console.WriteLine(string.Format(" [FAIL] {0}: {1}", testName, detail));
                throw new Exception("Fallo en verificación: " + testName + " - " + detail);
            }
        }
    }
}
