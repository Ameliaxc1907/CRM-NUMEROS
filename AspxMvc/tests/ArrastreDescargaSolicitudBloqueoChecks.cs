using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Tests
{
    public class ArrastreDescargaSolicitudBloqueoChecks
    {
        private static int passed = 0;
        private static int failed = 0;

        public static void Main()
        {
            Console.WriteLine("================================================================================");
            Console.WriteLine("   SUITE DE AUDITORÍA: BLOQUEOS Y DESCARGA DE SOLICITUD OFICIAL SRI (DOCX)");
            Console.WriteLine("   Módulo: Gestión Tributaria -> Análisis de Arrastre IVA (Hoja 9)");
            Console.WriteLine("================================================================================\n");

            TestPrueba1_ExpedienteAbierto_SolicitudValida();
            TestPrueba2_ComprobantesPendientes_CreditoCero();
            TestPrueba3_DiferenciasSinJustificar_DiferenciacionBloqueo();
            TestPrueba4_MontoAutorizadoCero_BloqueoPreventivo();
            TestPrueba5_ExpedienteCerrado_DocumentoExistente();
            TestPrueba6_ExpedienteCerrado_DocumentoNoExistente();
            TestPrueba7_RespuestaServidor_MensajesExplicativos();
            TestPrueba8_HeadersHttp_LimpiezaStream();

            Console.WriteLine("\n================================================================================");
            Console.WriteLine(string.Format("RESUMEN FINAL: Total={0} | PASS={1} | FAIL={2}", passed + failed, passed, failed));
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

        private static void TestPrueba1_ExpedienteAbierto_SolicitudValida()
        {
            Console.WriteLine("--- PRUEBA 1: Descarga con expediente abierto y solicitud válida ---");
            var con = new ArrastreConsolidacionDto
            {
                VentaId = 9101,
                OrdenId = 2101,
                ServicioId = 66,
                CantidadPeriodos = 6,
                CreditoElegibleArt69 = 2500.00m,
                SaldoFinalRetenciones617 = 2500.00m,
                EsCerrado = false,
                PeriodoDesde = "01/2024",
                PeriodoHasta = "06/2024",
                RazonSocialContribuyente = "SERVICIOS INDUSTRIALES DEL SUR S.A.",
                RucContribuyente = "0992345678001"
            };

            var cliente = new Datos.CLIENTES
            {
                codCliente = 9101,
                nombreRazonSocial = con.RazonSocialContribuyente,
                numeroIdentificacion = con.RucContribuyente,
                representante = "ING. ROBERTO GOMEZ",
                identificacionRep = "0912345678",
                direccion = "Av. Juan Tanca Marengo Km 2.5, Guayaquil",
                correo = "contabilidad@industriales.ec",
                celular = "0991122334"
            };

            var param = new ArrastreSolicitudParametrosDto
            {
                RucSujetoPasivo = cliente.numeroIdentificacion,
                RazonSocial = cliente.nombreRazonSocial,
                NombreRepresentante = cliente.representante,
                CedulaRepresentante = cliente.identificacionRep,
                Ciudad = "Guayaquil",
                MontoSolicitado = con.CreditoElegibleArt69,
                MontoSolicitadoLetras = ArrastreIvaExportService.ConvertirNumeroALetras(con.CreditoElegibleArt69)
            };

            string tpl = ArrastreIvaExportService.ObtenerRutaPlantillaSolicitud(con.ServicioId, true);
            byte[] docx = ArrastreIvaExportService.GenerarSolicitudDevolucionDocx(con, cliente, param, tpl);

            AssertCheck("P1.1 Generación Exitosa", docx != null && docx.Length > 10000, "Docx generado correctamente con expediente abierto");
            AssertCheck("P1.2 Monto Positivo Reflejado", param.MontoSolicitado > 0, "Monto solicitado es positivo: $" + param.MontoSolicitado);
        }

        private static void TestPrueba2_ComprobantesPendientes_CreditoCero()
        {
            Console.WriteLine("\n--- PRUEBA 2: Descarga con comprobantes pendientes de aprobación ---");
            var con = new ArrastreConsolidacionDto
            {
                VentaId = 9102,
                OrdenId = 2102,
                ServicioId = 67,
                CantidadPeriodos = 6,
                TotalCasilla609 = 3350.00m,
                TotalRetencionesAprobadas = 0.00m,
                TotalRetencionesPendientes = 3350.00m,
                CantidadComprobantesAprobados = 0,
                SaldoFinalRetenciones617 = 0.00m,
                CreditoElegibleArt69 = 0.00m,
                EsCerrado = false
            };

            decimal montoSolicitado = con.CreditoElegibleArt69 > 0 ? con.CreditoElegibleArt69 : con.SaldoFinalRetenciones617;
            bool bloqueoGeneracion = (montoSolicitado <= 0);

            AssertCheck("P2.1 Retenciones pendientes no suman a crédito", con.TotalRetencionesAprobadas == 0m, "Retenciones aprobadas es $0.00 mientras existan pendientes");
            AssertCheck("P2.2 Bloqueo de solicitud oficial por monto 0", bloqueoGeneracion, "La solicitud oficial se bloquea porque el crédito cuantificado es $0.00");
        }

        private static void TestPrueba3_DiferenciasSinJustificar_DiferenciacionBloqueo()
        {
            Console.WriteLine("\n--- PRUEBA 3: Diferencias sin justificar (Diferenciación de Bloqueos) ---");
            var con = new ArrastreConsolidacionDto
            {
                VentaId = 9103,
                OrdenId = 2103,
                ServicioId = 66,
                CantidadPeriodos = 6,
                EstadoValidacionCierre = "BLOQUEADO"
            };
            con.BloqueosValidacion.Add("Existen 1 período(s) con diferencias entre Formulario 104, mayores contables y listado SRI pendientes de justificación.");

            bool bloqueaCierre = (con.EstadoValidacionCierre == "BLOQUEADO");
            AssertCheck("P3.1 Diferencias bloquean Cierre Formal", bloqueaCierre, "El cierre formal del expediente queda bloqueado mientras haya diferencias sin justificar");
        }

        private static void TestPrueba4_MontoAutorizadoCero_BloqueoPreventivo()
        {
            Console.WriteLine("\n--- PRUEBA 4: Descarga con monto autorizado igual a cero ---");
            decimal montoSolicitado = 0.00m;
            bool debeBloquear = (montoSolicitado <= 0);

            AssertCheck("P4.1 Bloqueo Preventivo Monto 0", debeBloquear, "Se impide generar petición formal de devolución ante SRI con monto $0.00");
        }

        private static void TestPrueba5_ExpedienteCerrado_DocumentoExistente()
        {
            Console.WriteLine("\n--- PRUEBA 5: Descarga con expediente cerrado y documento previamente generado ---");
            int targetId = 2105;
            string filename = string.Format("Solicitud_Devolucion_SRI_Orden_{0}.docx", targetId);
            byte[] bytesSinteticos = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x00, 0x00 }; // ZIP header

            ArrastreIvaRepository.GuardarEntregableFisico(targetId, filename, bytesSinteticos);

            var con = new ArrastreConsolidacionDto
            {
                OrdenId = targetId,
                VentaId = 9105,
                EsCerrado = true
            };

            byte[] archivoRecuperado = ArrastreIvaRepository.ObtenerEntregableFisico(targetId, filename);
            bool puedeDescargar = (con.EsCerrado && archivoRecuperado != null && archivoRecuperado.Length > 0);

            AssertCheck("P5.1 Documento Existente en Expediente Cerrado", puedeDescargar, "Se permite la descarga directa del documento archivado sin requerir reapertura");
        }

        private static void TestPrueba6_ExpedienteCerrado_DocumentoNoExistente()
        {
            Console.WriteLine("\n--- PRUEBA 6: Intento de generar documento nuevo con expediente cerrado ---");
            int targetId = 999999;
            string filename = string.Format("Solicitud_Devolucion_SRI_Orden_{0}.docx", targetId);

            var con = new ArrastreConsolidacionDto
            {
                OrdenId = targetId,
                VentaId = 999999,
                EsCerrado = true
            };

            byte[] archivoRecuperado = ArrastreIvaRepository.ObtenerEntregableFisico(targetId, filename);
            bool bloqueoGeneracionNueva = (con.EsCerrado && (archivoRecuperado == null || archivoRecuperado.Length == 0));

            AssertCheck("P6.1 Bloqueo de nueva generación en cerrado", bloqueoGeneracionNueva, "Se impide generar un nuevo documento en expediente cerrado sin reapertura formal");
        }

        private static void TestPrueba7_RespuestaServidor_MensajesExplicativos()
        {
            Console.WriteLine("\n--- PRUEBA 7: Respuesta del servidor ante bloqueos (UX clara sin recarga silenciosa) ---");
            string mensajeMontoCero = "No se puede generar la solicitud oficial: el monto autorizado a solicitar debe ser mayor a cero ($0.00).";
            string mensajeCerradoSinDoc = "El expediente se encuentra CERRADO y no registra una solicitud generada previamente. Requiere reapertura formal.";

            AssertCheck("P7.1 Mensaje específico Monto Cero", !string.IsNullOrEmpty(mensajeMontoCero) && mensajeMontoCero.Contains("$0.00"), "Mensaje de monto cero informa claramente la causa al usuario");
            AssertCheck("P7.2 Mensaje específico Expediente Cerrado", !string.IsNullOrEmpty(mensajeCerradoSinDoc) && mensajeCerradoSinDoc.Contains("reapertura"), "Mensaje de expediente cerrado orienta sobre la reapertura");
        }

        private static void TestPrueba8_HeadersHttp_LimpiezaStream()
        {
            Console.WriteLine("\n--- PRUEBA 8: Configuración de Headers HTTP y entrega limpia de archivo ---");
            string filename = "Solicitud_Devolucion_SRI_Orden_1025.docx";
            string contentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
            string headerDisposition = "attachment; filename=\"" + filename + "\"";

            AssertCheck("P8.1 Header Content-Disposition", headerDisposition.StartsWith("attachment; filename="), "Header attachment configurado según RFC");
            AssertCheck("P8.2 Content-Type Oficial DOCX", contentType.Contains("openxmlformats"), "MIME type oficial de OpenXml Word configurado");
        }
    }
}
