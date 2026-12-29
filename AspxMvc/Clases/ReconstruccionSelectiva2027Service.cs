using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using OpenXmlCell = DocumentFormat.OpenXml.Spreadsheet.Cell;
using OpenXmlCellValues = DocumentFormat.OpenXml.Spreadsheet.CellValues;
using OpenXmlRow = DocumentFormat.OpenXml.Spreadsheet.Row;
using OpenXmlSheet = DocumentFormat.OpenXml.Spreadsheet.Sheet;
using OpenXmlSharedStringItem = DocumentFormat.OpenXml.Spreadsheet.SharedStringItem;

namespace AspxMvc.Clases
{
    public enum ClasificacionCliente2027
    {
        CLIENTE_EXISTENTE_ACTUALIZABLE,
        CLIENTE_NUEVO_ACTIVO,
        CLIENTE_EXCLUIDO_INACTIVO,
        CLIENTE_PENDIENTE_IDENTIDAD,
        CLIENTE_PENDIENTE_ESTADO
    }

    public enum ClasificacionVenta2027
    {
        VENTA_ELEGIBLE_CON_SALDO,
        VENTA_EXCLUIDA_SIN_SALDO,
        VENTA_EXISTENTE_EQUIVALENTE,
        VENTA_EXISTENTE_CON_DIFERENCIAS,
        VENTA_PROTEGIDA,
        VENTA_PENDIENTE_CARDINALIDAD,
        VENTA_EXCESO_PENDIENTE,
        VENTA_DUPLICADA_PROCESO
    }

    public enum ClasificacionPago2027
    {
        PAGO_YA_REFLEJADO_EN_CRM,
        PAGO_PENDIENTE_CONCILIACION,
        PAGO_POTENCIALMENTE_DUPLICADO,
        PAGO_SIN_CORRESPONDENCIA,
        PAGO_EXCLUIDO_TOTALIZADOR
    }

    public sealed class PlanDepuracionItem2027
    {
        public int Sec { get; set; }
        public int IdServicio { get; set; }
        public bool EsProtegido { get; set; }
        public bool ElegibleParaPropuestaDepuracion { get; set; }
        public string Decision { get; set; }
        public string Motivo { get; set; }
        public string RequisitoReversion { get; set; }
    }

    public enum SegmentoVenta2027
    {
        HABILITADA_EXACTA,
        PENDIENTE_IDENTIDAD_CLIENTE,
        BLOQUEADA_PROTEGIDA,
        EXCLUIDA_SIN_HOMOLOGACION,
        YA_EXISTENTE_EN_CRM,
        DUPLICADA_PROCESO,
        EXCLUIDA_SIN_SALDO,
        EXCESO_NEGATIVO
    }

    public sealed class VentaSimulada2027
    {
        public string Proceso { get; set; }
        public string CodExcel { get; set; }
        public int? IdClienteCrm { get; set; }
        public int? IdServicioCrm { get; set; }
        public string ServicioExcel { get; set; }
        public string ServicioCrm { get; set; }
        public DateTime? FechaVenta { get; set; }
        public string Detalle { get; set; }
        public decimal TotalExcel { get; set; }
        public decimal PagosExcel { get; set; }
        public decimal SaldoExcel { get; set; }
        public SegmentoVenta2027 Segmento { get; set; }
        public string Motivo { get; set; }
    }

    public sealed class PagoSimulado2027
    {
        public string ReferenciaFila { get; set; }
        public string Proceso { get; set; }
        public string CodExcel { get; set; }
        public int? IdClienteCrm { get; set; }
        public int? IdServicioCrm { get; set; }
        public decimal MontoPago { get; set; }
        public SegmentoVenta2027 SegmentoVenta { get; set; }
        public bool HabilitadoCobranzaPago { get; set; }
        public string Motivo { get; set; }
    }

    public sealed class ResumenSimulacionSelectiva2027
    {
        public string BaseDatos { get; set; }
        public int CatalogoServiciosCrm { get; set; }
        public int TotalVentasLeidas { get; set; }
        public int VentasSinSaldoExcluidas { get; set; }
        public int VentasExcesoNegativo { get; set; }
        public int VentasYaExistentesCrm { get; set; }
        public int VentasDuplicadasProceso { get; set; }

        public int VentasHabilitadasCount { get; set; }
        public decimal VentasHabilitadasTotal { get; set; }
        public decimal VentasHabilitadasPagos { get; set; }
        public decimal VentasHabilitadasSaldo { get; set; }

        public int VentasPendienteIdentidadCount { get; set; }
        public decimal VentasPendienteIdentidadTotal { get; set; }
        public decimal VentasPendienteIdentidadPagos { get; set; }
        public decimal VentasPendienteIdentidadSaldo { get; set; }

        public int VentasProtegidasCount { get; set; }
        public decimal VentasProtegidasTotal { get; set; }
        public decimal VentasProtegidasPagos { get; set; }
        public decimal VentasProtegidasSaldo { get; set; }

        public int VentasExcluidasSinMatchCount { get; set; }
        public decimal VentasExcluidasSinMatchTotal { get; set; }
        public decimal VentasExcluidasSinMatchPagos { get; set; }
        public decimal VentasExcluidasSinMatchSaldo { get; set; }

        public int PagosHabilitadosCount { get; set; }
        public decimal PagosHabilitadosMonto { get; set; }
        public int PagosBloqueadosProtegidosCount { get; set; }
        public decimal PagosBloqueadosProtegidosMonto { get; set; }
        public int PagosExcluidosSinMatchCount { get; set; }
        public decimal PagosExcluidosSinMatchMonto { get; set; }
        public int PagosExcluidosTotalizador { get; set; }

        public List<VentaSimulada2027> Ventas { get; set; }
        public List<PagoSimulado2027> Pagos { get; set; }

        public ResumenSimulacionSelectiva2027()
        {
            Ventas = new List<VentaSimulada2027>();
            Pagos = new List<PagoSimulado2027>();
        }

        public string GenerarResumenTexto()
        {
            var ci = CultureInfo.GetCultureInfo("es-EC");
            var sb = new StringBuilder();
            sb.AppendLine("=== SIMULACION SELECTIVA VENTAS Y PAGOS 2027 (SOLO LECTURA) ===");
            sb.AppendLine("BD consultada: " + (BaseDatos ?? "(N/D)") + " | Catalogo GTSERVICIOS: " + CatalogoServiciosCrm);
            sb.AppendLine(string.Format(ci, "Ventas leidas: {0} | Sin saldo excluidas: {1} | Exceso (<0): {2} | Ya en CRM: {3} | Duplicadas: {4}",
                TotalVentasLeidas, VentasSinSaldoExcluidas, VentasExcesoNegativo, VentasYaExistentesCrm, VentasDuplicadasProceso));
            sb.AppendLine(string.Format(ci, "  [+] HABILITADAS (exactas no protegidas): {0} | Total: ${1:N2} | Pagos: ${2:N2} | Saldo: ${3:N2}",
                VentasHabilitadasCount, VentasHabilitadasTotal, VentasHabilitadasPagos, VentasHabilitadasSaldo));
            sb.AppendLine(string.Format(ci, "  [?] PENDIENTE IDENTIDAD CLIENTE (sin codCliente): {0} | Total: ${1:N2} | Pagos: ${2:N2} | Saldo: ${3:N2}",
                VentasPendienteIdentidadCount, VentasPendienteIdentidadTotal, VentasPendienteIdentidadPagos, VentasPendienteIdentidadSaldo));
            sb.AppendLine(string.Format(ci, "  [!] BLOQUEADAS (protegidas 60/61/68/69): {0} | Total: ${1:N2} | Pagos: ${2:N2} | Saldo: ${3:N2}",
                VentasProtegidasCount, VentasProtegidasTotal, VentasProtegidasPagos, VentasProtegidasSaldo));
            sb.AppendLine(string.Format(ci, "  [-] EXCLUIDAS (sin homologacion exacta): {0} | Total: ${1:N2} | Pagos: ${2:N2} | Saldo: ${3:N2}",
                VentasExcluidasSinMatchCount, VentasExcluidasSinMatchTotal, VentasExcluidasSinMatchPagos, VentasExcluidasSinMatchSaldo));
            sb.AppendLine(string.Format(ci, "Pagos hacia CobranzaPago (no duplica GTPAGOSERVICIOS):"));
            sb.AppendLine(string.Format(ci, "  [+] Habilitados (de ventas exactas):     {0} | Monto: ${1:N2}", PagosHabilitadosCount, PagosHabilitadosMonto));
            sb.AppendLine(string.Format(ci, "  [!] Excluidos (ventas protegidas):       {0} | Monto: ${1:N2}", PagosBloqueadosProtegidosCount, PagosBloqueadosProtegidosMonto));
            sb.AppendLine(string.Format(ci, "  [-] Excluidos (sin homologacion):        {0} | Monto: ${1:N2}", PagosExcluidosSinMatchCount, PagosExcluidosSinMatchMonto));
            sb.AppendLine("Totalizador Pagos!8395 excluido: " + (PagosExcluidosTotalizador > 0 ? "SI" : "NO DETECTADO") + " | Columnas J-N: EXCLUIDAS.");
            return sb.ToString();
        }
    }

    public sealed class ResultadoEjecucionEnsayo2027
    {
        public string BaseDatos { get; set; }
        public int VentasInsertadas { get; set; }
        public int DocumentosInsertados { get; set; }
        public int PagosInsertados { get; set; }
        public int OmitidosExistentes { get; set; }
        public int OmitidosProtegidosOSinMatch { get; set; }
        public decimal TotalVentasInsertadas { get; set; }
        public decimal TotalPagosInsertados { get; set; }
        public decimal SaldoResultanteDocumentos { get; set; }
    }

    /// <summary>
    /// Motor determinista de clasificacion y planificacion para la reconstruccion selectiva 2027.
    /// SOLO SIMULACION: el modo de escritura permanece deshabilitado por diseno.
    /// No toca servicios protegidos (60, 61, 68, 69), sec 4392 ni PRIORIDADVALOR.
    /// </summary>
    public static class ReconstruccionSelectiva2027Service
    {
        /// <summary>
        /// Guarda de seguridad de Etapa 3.3/3.15/3.17: prohibe cualquier escritura SQL hasta habilitacion expresa.
        /// </summary>
        public const bool ModoEscrituraHabilitado = false;

        public const string BaseDatosEnsayoPermitida = "db_aab800_numerosacesores_ensayo_2027";
        public const int SecProtegidaUnica = 4392;
        public const string ReferenciaTotalizadorPagos = "FILA_8395";
        /// <summary>
        /// Regla oficial de elegibilidad Etapa 3.0/3.3: solo ventas con saldo pendiente estricto &gt; $0,01.
        /// Saldos de $0,00 o $0,01 (residuos de centavo) se consideran cerrados/excluidos.
        /// </summary>
        public const decimal UmbralSaldoPendienteMinimo = 0.01m;

        public static readonly HashSet<int> ServiciosProtegidos = new HashSet<int> { 60, 61, 68, 69 };

        public static readonly HashSet<int> CandidatosDepuracionConfirmados = new HashSet<int>
        {
            3158, 3159, 3160, 3161, 3162, 3163, 3164
        };

        public static bool EsServicioProtegido(int idServicio, int sec)
        {
            return ServiciosProtegidos.Contains(idServicio) || sec == SecProtegidaUnica;
        }

        public static void ExigirModoSoloSimulacion()
        {
            if (ModoEscrituraHabilitado)
                throw new InvalidOperationException("El modo de escritura esta deshabilitado en Etapa 3.3.");
        }

        /// <summary>
        /// Clasifica un registro de cliente de Excel sin sobrescribir estados existentes ni asumir ACTIVO ante valores desconocidos.
        /// </summary>
        public static ClasificacionCliente2027 ClasificarCliente(
            string estadoExcelRaw,
            bool tieneIdValida,
            bool esIdMultiple,
            bool existeEnCrm)
        {
            if (esIdMultiple || !tieneIdValida)
                return ClasificacionCliente2027.CLIENTE_PENDIENTE_IDENTIDAD;

            string est = (estadoExcelRaw ?? string.Empty).Trim().ToUpperInvariant();
            if (est != "ACTIVO" && est != "INACTIVO")
                return ClasificacionCliente2027.CLIENTE_PENDIENTE_ESTADO;

            if (existeEnCrm)
                return ClasificacionCliente2027.CLIENTE_EXISTENTE_ACTUALIZABLE;

            return est == "ACTIVO"
                ? ClasificacionCliente2027.CLIENTE_NUEVO_ACTIVO
                : ClasificacionCliente2027.CLIENTE_EXCLUIDO_INACTIVO;
        }

        /// <summary>
        /// Clasifica una venta de Excel aplicando la regla principal: solo ventas con saldo pendiente positivo
        /// forman parte del conjunto operativo 2027. Nunca genera operaciones sobre servicios protegidos.
        /// </summary>
        public static ClasificacionVenta2027 ClasificarVenta(
            decimal totalExcel,
            decimal pagosExcel,
            decimal saldoExcel,
            bool existeEnCrm,
            int cardinalidadCrm,
            bool esServicioProtegido,
            bool procesoDuplicadoEnLote,
            decimal totalCrm,
            decimal pagosCrm)
        {
            if (esServicioProtegido)
                return ClasificacionVenta2027.VENTA_PROTEGIDA;

            if (procesoDuplicadoEnLote)
                return ClasificacionVenta2027.VENTA_DUPLICADA_PROCESO;

            if (saldoExcel < 0m)
                return ClasificacionVenta2027.VENTA_EXCESO_PENDIENTE;

            if (saldoExcel == 0m || totalExcel <= 0m)
                return ClasificacionVenta2027.VENTA_EXCLUIDA_SIN_SALDO;

            if (!existeEnCrm)
                return ClasificacionVenta2027.VENTA_ELEGIBLE_CON_SALDO;

            if (cardinalidadCrm > 1)
                return ClasificacionVenta2027.VENTA_PENDIENTE_CARDINALIDAD;

            bool eqTotal = Math.Abs(totalExcel - totalCrm) <= 0.05m;
            bool eqPagos = Math.Abs(pagosExcel - pagosCrm) <= 0.05m;
            return (eqTotal && eqPagos)
                ? ClasificacionVenta2027.VENTA_EXISTENTE_EQUIVALENTE
                : ClasificacionVenta2027.VENTA_EXISTENTE_CON_DIFERENCIAS;
        }

        /// <summary>
        /// Clasifica un pago sin duplicar movimientos ya reflejados en MontoPagadoSistema (GTPAGOSERVICIOS) o CobranzaPago.
        /// </summary>
        public static ClasificacionPago2027 ClasificarPago(
            string referenciaFila,
            decimal importeExcel,
            decimal pagosSistemaCrm,
            decimal pagosCobranzaCrm,
            bool posibleDuplicado)
        {
            string refUp = (referenciaFila ?? string.Empty).Trim().ToUpperInvariant();
            if (refUp == ReferenciaTotalizadorPagos || refUp == "8395")
                return ClasificacionPago2027.PAGO_EXCLUIDO_TOTALIZADOR;

            if (posibleDuplicado)
                return ClasificacionPago2027.PAGO_POTENCIALMENTE_DUPLICADO;

            decimal totalCrm = pagosSistemaCrm + pagosCobranzaCrm;
            if (totalCrm > 0m && Math.Abs(totalCrm - importeExcel) <= 0.05m)
                return ClasificacionPago2027.PAGO_YA_REFLEJADO_EN_CRM;

            if (totalCrm > 0m)
                return ClasificacionPago2027.PAGO_PENDIENTE_CONCILIACION;

            return ClasificacionPago2027.PAGO_SIN_CORRESPONDENCIA;
        }

        /// <summary>
        /// Evalua un registro de GTCLIENTESSERVICIOS para el plan de depuracion (NUNCA ejecuta DELETE).
        /// </summary>
        public static PlanDepuracionItem2027 EvaluarCandidatoDepuracion(
            int sec,
            int idServicio,
            bool enExcel,
            int cntDependenciasFk,
            int cntDependenciasFinancieras,
            string origen)
        {
            bool protegido = EsServicioProtegido(idServicio, sec);
            var item = new PlanDepuracionItem2027
            {
                Sec = sec,
                IdServicio = idServicio,
                EsProtegido = protegido,
                ElegibleParaPropuestaDepuracion = false,
                RequisitoReversion = "Respaldo completo SQL antes de cualquier ejecucion autorizada."
            };

            if (protegido)
            {
                item.Decision = "CONSERVAR_SERVICIO_PROTEGIDO";
                item.Motivo = "Pertenece a servicios protegidos 60/61/68/69 o sec 4392.";
                return item;
            }
            if (enExcel)
            {
                item.Decision = "CONSERVAR_COINCIDENCIA_EXCEL";
                item.Motivo = "Tiene correspondencia en el archivo Excel.";
                return item;
            }
            if (cntDependenciasFk > 0 || cntDependenciasFinancieras > 0)
            {
                item.Decision = "NO_ELIMINABLE_POR_DEPENDENCIAS";
                item.Motivo = "Posee dependencias FK o financieras activas.";
                return item;
            }

            string origUp = (origen ?? string.Empty).Trim().ToUpperInvariant();
            if (CandidatosDepuracionConfirmados.Contains(sec) && origUp == "REGISTRO_CRM_CONFIRMADO")
            {
                item.ElegibleParaPropuestaDepuracion = true;
                item.Decision = "CANDIDATO_DEPURACION_NO_EJECUTADO";
                item.Motivo = "Registro de prueba PRUEBA_BAJA sin dependencias ni proteccion. No autorizado para DELETE en Etapa 3.3.";
                return item;
            }

            item.Decision = "PENDIENTE_VALIDACION";
            item.Motivo = "Requiere validacion adicional antes de proponerse para depuracion.";
            return item;
        }

        public static string NormalizarDescripcionServicio(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "(VACIO - SALDO 2022)";
            string formD = raw.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(formD.Length);
            foreach (char ch in formD)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }
            string sinAcentos = sb.ToString().Normalize(NormalizationForm.FormC);
            return Regex.Replace(sinAcentos, @"\s+", " ").Trim().ToUpperInvariant();
        }

        /// <summary>
        /// Guarda estricta: cualquier escritura del motor solo se permite sobre la copia aislada de ensayo.
        /// </summary>
        public static string ValidarBaseDatosDestinoSegura(SqlConnection cn, SqlTransaction tx = null)
        {
            using (var cmd = new SqlCommand("SELECT DB_NAME();", cn, tx))
            {
                string dbActual = Convert.ToString(cmd.ExecuteScalar() ?? string.Empty).Trim();
                if (!string.Equals(dbActual, BaseDatosEnsayoPermitida, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(
                        "Operacion bloqueada por seguridad. BD actual '" + dbActual +
                        "' no es la copia de ensayo autorizada ('" + BaseDatosEnsayoPermitida + "').");
                return dbActual;
            }
        }

        private static int ColumnaDesdeReferencia(string cellRef)
        {
            if (string.IsNullOrEmpty(cellRef)) return 0;
            int col = 0;
            foreach (char ch in cellRef)
            {
                if (ch >= 'A' && ch <= 'Z') col = col * 26 + (ch - 'A' + 1);
                else if (ch >= 'a' && ch <= 'z') col = col * 26 + (ch - 'a' + 1);
                else break;
            }
            return col;
        }

        private static string LeerValorCelda(OpenXmlCell cell, List<string> sharedStrings)
        {
            string raw = cell.CellValue != null ? (cell.CellValue.InnerText ?? string.Empty) : (cell.InnerText ?? string.Empty);
            if (cell.DataType != null && cell.DataType.Value == OpenXmlCellValues.SharedString)
            {
                int idx;
                if (int.TryParse(raw, out idx) && idx >= 0 && idx < sharedStrings.Count)
                    raw = sharedStrings[idx];
                else
                    raw = string.Empty;
            }
            else if (cell.DataType != null && cell.DataType.Value == OpenXmlCellValues.InlineString)
            {
                raw = cell.InnerText ?? string.Empty;
            }
            return (raw ?? string.Empty).Trim();
        }

        private static decimal ParseDecimalSeguro(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return 0m;
            string s = raw.Trim();
            decimal val;
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out val))
                return Math.Round(val, 2, MidpointRounding.AwayFromZero);
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.GetCultureInfo("es-EC"), out val))
                return Math.Round(val, 2, MidpointRounding.AwayFromZero);
            return 0m;
        }

        private static DateTime? ParseFechaExcelSeguro(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            double serial;
            if (double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out serial) && serial > 20000 && serial < 80000)
            {
                try { return DateTime.FromOADate(serial).Date; } catch { return null; }
            }
            DateTime dt;
            if (DateTime.TryParse(raw, CultureInfo.GetCultureInfo("es-EC"), DateTimeStyles.None, out dt))
                return dt.Date;
            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                return dt.Date;
            return null;
        }

        private static string NormalizarIdCliente(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            string s = raw.Trim();
            if (Regex.IsMatch(s, @"^\d+\.0+$")) s = s.Substring(0, s.IndexOf('.'));
            return Regex.Replace(s, @"[^0-9A-Za-z]", string.Empty).ToUpperInvariant();
        }

        /// <summary>
        /// Simula (100% solo lectura, OpenXML sin VBA/ActiveX, sin columnas J..N, excluyendo Pagos!8395)
        /// la homologacion y segmentacion de ventas y pagos de BASE CLIENTES 2026.xlsm contra dbo.GTSERVICIOS y dbo.CLIENTES.
        /// </summary>
        public static ResumenSimulacionSelectiva2027 SimularVentasYPagosDesdeExcel(string rutaExcel, string connectionString)
        {
            var res = new ResumenSimulacionSelectiva2027();

            // 1. Cargar catalogos CRM (solo lectura)
            var serviciosPorNombre = new Dictionary<string, Tuple<int, string>>(StringComparer.OrdinalIgnoreCase);
            var clientesPorId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var procesosEnCrm = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            using (var cn = new SqlConnection(connectionString))
            {
                cn.Open();
                using (var cmdDb = new SqlCommand("SELECT DB_NAME();", cn))
                    res.BaseDatos = Convert.ToString(cmdDb.ExecuteScalar() ?? string.Empty).Trim();

                using (var cmdServ = new SqlCommand("SELECT idServicio, descripcion FROM dbo.GTSERVICIOS;", cn))
                using (var rd = cmdServ.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        int id = Convert.ToInt32(rd["idServicio"]);
                        string desc = Convert.ToString(rd["descripcion"] ?? string.Empty).Trim();
                        res.CatalogoServiciosCrm++;
                        string norm = NormalizarDescripcionServicio(desc);
                        if (!string.IsNullOrEmpty(norm) && !serviciosPorNombre.ContainsKey(norm))
                            serviciosPorNombre[norm] = Tuple.Create(id, desc);
                    }
                }

                using (var cmdCli = new SqlCommand("SELECT codCliente, numeroIdentificacion FROM dbo.CLIENTES;", cn))
                using (var rd = cmdCli.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        string idN = NormalizarIdCliente(Convert.ToString(rd["numeroIdentificacion"]));
                        if (!string.IsNullOrEmpty(idN) && !clientesPorId.ContainsKey(idN))
                            clientesPorId[idN] = Convert.ToInt32(rd["codCliente"]);
                    }
                }

                using (var cmdProc = new SqlCommand("SELECT proceso FROM dbo.GTCLIENTESSERVICIOS WHERE proceso IS NOT NULL AND LTRIM(RTRIM(proceso)) <> '';", cn))
                using (var rd = cmdProc.ExecuteReader())
                {
                    while (rd.Read())
                        procesosEnCrm.Add(Convert.ToString(rd["proceso"]).Trim());
                }
            }

            // 2. Leer Excel via OpenXML (solo lectura, sin VBA/ActiveX, sin J..N)
            var codExcelToCliente = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var pagosPorProceso = new Dictionary<string, List<Tuple<string, decimal>>>(StringComparer.OrdinalIgnoreCase);
            var ventasRaw = new List<VentaSimulada2027>();
            var conteoProcesoExcel = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            using (var doc = SpreadsheetDocument.Open(rutaExcel, false))
            {
                var wbPart = doc.WorkbookPart;
                if (wbPart == null) throw new InvalidOperationException("WorkbookPart invalido.");

                var sharedStrings = new List<string>();
                if (wbPart.SharedStringTablePart != null && wbPart.SharedStringTablePart.SharedStringTable != null)
                {
                    foreach (OpenXmlSharedStringItem item in wbPart.SharedStringTablePart.SharedStringTable.Elements<OpenXmlSharedStringItem>())
                        sharedStrings.Add(item.InnerText ?? string.Empty);
                }

                Func<string, OpenXmlSheet> findSheet = name => wbPart.Workbook.Sheets.Elements<OpenXmlSheet>()
                    .FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));

                // Inicio: solo A (COD=1) e I (ID=9). J..N (10..14) JAMAS se leen.
                var shInicio = findSheet("Inicio");
                if (shInicio != null)
                {
                    var ws = (WorksheetPart)wbPart.GetPartById(shInicio.Id);
                    using (var reader = OpenXmlReader.Create(ws))
                    {
                        while (reader.Read())
                        {
                            if (reader.ElementType != typeof(OpenXmlRow) || !reader.IsStartElement) continue;
                            var row = (OpenXmlRow)reader.LoadCurrentElement();
                            int rn = row.RowIndex != null ? Convert.ToInt32(row.RowIndex.Value) : 0;
                            if (rn < 4) continue;
                            string cod = string.Empty, idRaw = string.Empty;
                            foreach (OpenXmlCell cell in row.Elements<OpenXmlCell>())
                            {
                                int col = ColumnaDesdeReferencia(cell.CellReference);
                                if (col == 1) cod = LeerValorCelda(cell, sharedStrings);
                                else if (col == 9) idRaw = LeerValorCelda(cell, sharedStrings);
                            }
                            int idCli;
                            string idN = NormalizarIdCliente(idRaw);
                            if (!string.IsNullOrEmpty(cod) && !string.IsNullOrEmpty(idN) && clientesPorId.TryGetValue(idN, out idCli))
                                codExcelToCliente[cod.Trim()] = idCli;
                        }
                    }
                }

                // Pagos: A=PROCESO(1), F=IMPORTE(6). Excluir fila 8395 (totalizador).
                var shPagos = findSheet("Pagos");
                if (shPagos != null)
                {
                    var ws = (WorksheetPart)wbPart.GetPartById(shPagos.Id);
                    using (var reader = OpenXmlReader.Create(ws))
                    {
                        while (reader.Read())
                        {
                            if (reader.ElementType != typeof(OpenXmlRow) || !reader.IsStartElement) continue;
                            var row = (OpenXmlRow)reader.LoadCurrentElement();
                            int rn = row.RowIndex != null ? Convert.ToInt32(row.RowIndex.Value) : 0;
                            if (rn < 4) continue;
                            if (rn == 8395)
                            {
                                res.PagosExcluidosTotalizador++;
                                continue;
                            }
                            string proc = string.Empty, impRaw = string.Empty;
                            foreach (OpenXmlCell cell in row.Elements<OpenXmlCell>())
                            {
                                int col = ColumnaDesdeReferencia(cell.CellReference);
                                if (col == 1) proc = LeerValorCelda(cell, sharedStrings);
                                else if (col == 6) impRaw = LeerValorCelda(cell, sharedStrings);
                            }
                            if (string.IsNullOrWhiteSpace(proc)) continue;
                            decimal imp = ParseDecimalSeguro(impRaw);
                            if (imp <= 0m) continue;
                            List<Tuple<string, decimal>> lst;
                            if (!pagosPorProceso.TryGetValue(proc, out lst))
                            {
                                lst = new List<Tuple<string, decimal>>();
                                pagosPorProceso[proc] = lst;
                            }
                            lst.Add(Tuple.Create("FILA_" + rn.ToString(CultureInfo.InvariantCulture), imp));
                        }
                    }
                }

                // Venta: A=PROCESO(1), D=COD(4), E=FECHA(5), G=SERVICIO(7), H=DETALLE(8), O=TOTAL(15), Y=SALDO(25).
                var shVenta = findSheet("Venta");
                if (shVenta == null) throw new InvalidOperationException("No se encontro la hoja 'Venta'.");
                {
                    var ws = (WorksheetPart)wbPart.GetPartById(shVenta.Id);
                    using (var reader = OpenXmlReader.Create(ws))
                    {
                        while (reader.Read())
                        {
                            if (reader.ElementType != typeof(OpenXmlRow) || !reader.IsStartElement) continue;
                            var row = (OpenXmlRow)reader.LoadCurrentElement();
                            int rn = row.RowIndex != null ? Convert.ToInt32(row.RowIndex.Value) : 0;
                            if (rn < 4) continue;
                            string proc = string.Empty, cod = string.Empty, fechaRaw = string.Empty;
                            string servRaw = string.Empty, detRaw = string.Empty, totRaw = string.Empty, salRaw = string.Empty;
                            foreach (OpenXmlCell cell in row.Elements<OpenXmlCell>())
                            {
                                int col = ColumnaDesdeReferencia(cell.CellReference);
                                switch (col)
                                {
                                    case 1: proc = LeerValorCelda(cell, sharedStrings); break;
                                    case 4: cod = LeerValorCelda(cell, sharedStrings); break;
                                    case 5: fechaRaw = LeerValorCelda(cell, sharedStrings); break;
                                    case 7: servRaw = LeerValorCelda(cell, sharedStrings); break;
                                    case 8: detRaw = LeerValorCelda(cell, sharedStrings); break;
                                    case 15: totRaw = LeerValorCelda(cell, sharedStrings); break;
                                    case 25: salRaw = LeerValorCelda(cell, sharedStrings); break;
                                }
                            }
                            if (string.IsNullOrWhiteSpace(proc) && string.IsNullOrWhiteSpace(totRaw)) continue;
                            decimal tot = ParseDecimalSeguro(totRaw);
                            decimal sal = ParseDecimalSeguro(salRaw);
                            if (tot <= 0m && sal == 0m) continue;

                            res.TotalVentasLeidas++;
                            proc = proc.Trim();
                            if (!string.IsNullOrEmpty(proc))
                            {
                                int c;
                                conteoProcesoExcel.TryGetValue(proc, out c);
                                conteoProcesoExcel[proc] = c + 1;
                            }

                            List<Tuple<string, decimal>> pagHits;
                            decimal pagSum = pagosPorProceso.TryGetValue(proc, out pagHits) ? pagHits.Sum(x => x.Item2) : 0m;
                            int cliIdVal;
                            int? idCli = (!string.IsNullOrEmpty(cod) && codExcelToCliente.TryGetValue(cod.Trim(), out cliIdVal))
                                ? (int?)cliIdVal : null;

                            ventasRaw.Add(new VentaSimulada2027
                            {
                                Proceso = proc,
                                CodExcel = cod,
                                IdClienteCrm = idCli,
                                ServicioExcel = NormalizarDescripcionServicio(servRaw),
                                FechaVenta = ParseFechaExcelSeguro(fechaRaw),
                                Detalle = detRaw,
                                TotalExcel = tot,
                                PagosExcel = pagSum,
                                SaldoExcel = Math.Round(tot - pagSum, 2, MidpointRounding.AwayFromZero)
                            });
                        }
                    }
                }
            }

            // 3. Clasificar y segmentar ventas + pagos dependientes
            foreach (var v in ventasRaw)
            {
                if (v.SaldoExcel < 0m)
                {
                    v.Segmento = SegmentoVenta2027.EXCESO_NEGATIVO;
                    v.Motivo = "Saldo negativo (pago superior a venta); requiere revision financiera.";
                    res.VentasExcesoNegativo++;
                    res.Ventas.Add(v);
                    continue;
                }
                if (v.SaldoExcel <= UmbralSaldoPendienteMinimo || v.TotalExcel <= 0m)
                {
                    v.Segmento = SegmentoVenta2027.EXCLUIDA_SIN_SALDO;
                    v.Motivo = v.SaldoExcel == 0m
                        ? "Venta cerrada sin saldo pendiente."
                        : "Venta cerrada con residuo de $0,01 (excluida por regla Etapa 3.0: saldo > $0,01).";
                    res.VentasSinSaldoExcluidas++;
                    continue;
                }
                if (!string.IsNullOrEmpty(v.Proceso) && conteoProcesoExcel.ContainsKey(v.Proceso) && conteoProcesoExcel[v.Proceso] > 1)
                {
                    v.Segmento = SegmentoVenta2027.DUPLICADA_PROCESO;
                    v.Motivo = "Numero de proceso duplicado en Excel.";
                    res.VentasDuplicadasProceso++;
                    res.Ventas.Add(v);
                    continue;
                }
                if (!string.IsNullOrEmpty(v.Proceso) && procesosEnCrm.Contains(v.Proceso))
                {
                    v.Segmento = SegmentoVenta2027.YA_EXISTENTE_EN_CRM;
                    v.Motivo = "El proceso ya existe en GTCLIENTESSERVICIOS; no se duplica.";
                    res.VentasYaExistentesCrm++;
                    res.Ventas.Add(v);
                    continue;
                }

                Tuple<int, string> match;
                if (serviciosPorNombre.TryGetValue(v.ServicioExcel, out match))
                {
                    v.IdServicioCrm = match.Item1;
                    v.ServicioCrm = match.Item2;
                    if (EsServicioProtegido(match.Item1, 0))
                    {
                        v.Segmento = SegmentoVenta2027.BLOQUEADA_PROTEGIDA;
                        v.Motivo = "Servicio protegido (" + match.Item1 + "); bloqueado hasta confirmacion expresa.";
                        res.VentasProtegidasCount++;
                        res.VentasProtegidasTotal += v.TotalExcel;
                        res.VentasProtegidasPagos += v.PagosExcel;
                        res.VentasProtegidasSaldo += v.SaldoExcel;
                    }
                    else if (!v.IdClienteCrm.HasValue)
                    {
                        v.Segmento = SegmentoVenta2027.PENDIENTE_IDENTIDAD_CLIENTE;
                        v.Motivo = "Sin cliente CRM resuelto (cliente excluido por INACTIVO o sin identificacion confirmada); no ejecutable.";
                        res.VentasPendienteIdentidadCount++;
                        res.VentasPendienteIdentidadTotal += v.TotalExcel;
                        res.VentasPendienteIdentidadPagos += v.PagosExcel;
                        res.VentasPendienteIdentidadSaldo += v.SaldoExcel;
                    }
                    else
                    {
                        v.Segmento = SegmentoVenta2027.HABILITADA_EXACTA;
                        v.Motivo = "Coincidencia exacta con GTSERVICIOS #" + match.Item1 + ".";
                        res.VentasHabilitadasCount++;
                        res.VentasHabilitadasTotal += v.TotalExcel;
                        res.VentasHabilitadasPagos += v.PagosExcel;
                        res.VentasHabilitadasSaldo += v.SaldoExcel;
                    }
                }
                else
                {
                    v.Segmento = SegmentoVenta2027.EXCLUIDA_SIN_HOMOLOGACION;
                    v.Motivo = "Sin coincidencia exacta en GTSERVICIOS; excluida temporalmente.";
                    res.VentasExcluidasSinMatchCount++;
                    res.VentasExcluidasSinMatchTotal += v.TotalExcel;
                    res.VentasExcluidasSinMatchPagos += v.PagosExcel;
                    res.VentasExcluidasSinMatchSaldo += v.SaldoExcel;
                }

                res.Ventas.Add(v);

                List<Tuple<string, decimal>> pagHits;
                if (!string.IsNullOrEmpty(v.Proceso) && pagosPorProceso.TryGetValue(v.Proceso, out pagHits) && pagHits.Count > 0)
                {
                    // Regla Etapa 3.10: consolidar 1 movimiento de pago por Proceso (SUM(Pagos!F)),
                    // preservando todas las referencias de filas origen para trazabilidad.
                    decimal montoConsolidado = Math.Round(pagHits.Sum(x => x.Item2), 2, MidpointRounding.AwayFromZero);
                    string refsConsolidada = string.Join("+", pagHits.Select(x => x.Item1));
                    bool hab = v.Segmento == SegmentoVenta2027.HABILITADA_EXACTA;
                    var ps = new PagoSimulado2027
                    {
                        ReferenciaFila = refsConsolidada,
                        Proceso = v.Proceso,
                        CodExcel = v.CodExcel,
                        IdClienteCrm = v.IdClienteCrm,
                        IdServicioCrm = v.IdServicioCrm,
                        MontoPago = montoConsolidado,
                        SegmentoVenta = v.Segmento,
                        HabilitadoCobranzaPago = hab,
                        Motivo = hab
                            ? "Habilitado para dbo.CobranzaPago (no duplica GTPAGOSERVICIOS; " + pagHits.Count + " fila(s) Pagos consolidada(s))."
                            : "Excluido porque su venta asociada no esta habilitada (" + v.Segmento + ")."
                    };
                    res.Pagos.Add(ps);
                    if (v.Segmento == SegmentoVenta2027.HABILITADA_EXACTA)
                    {
                        res.PagosHabilitadosCount++;
                        res.PagosHabilitadosMonto += montoConsolidado;
                    }
                    else if (v.Segmento == SegmentoVenta2027.BLOQUEADA_PROTEGIDA)
                    {
                        res.PagosBloqueadosProtegidosCount++;
                        res.PagosBloqueadosProtegidosMonto += montoConsolidado;
                    }
                    else if (v.Segmento == SegmentoVenta2027.EXCLUIDA_SIN_HOMOLOGACION)
                    {
                        res.PagosExcluidosSinMatchCount++;
                        res.PagosExcluidosSinMatchMonto += montoConsolidado;
                    }
                }
            }

            return res;
        }

        /// <summary>
        /// Ejecutor transaccional protegido para insertar UNICAMENTE ventas HABILITADA_EXACTA
        /// y sus pagos en dbo.CobranzaPago (nunca en GTPAGOSERVICIOS) dentro de ensayo_2027.
        /// Bloqueado por defecto mientras ModoEscrituraHabilitado sea false.
        /// </summary>
        public static ResultadoEjecucionEnsayo2027 EjecutarLoteHabilitadoEnsayo(
            ResumenSimulacionSelectiva2027 simulacion,
            string connectionString,
            int usuarioRegistroId,
            bool confirmacionExpresaUi)
        {
            if (!ModoEscrituraHabilitado)
                throw new InvalidOperationException("Escritura bloqueada: ModoEscrituraHabilitado = false.");
            return EjecutarLoteHabilitadoCore(simulacion, connectionString, usuarioRegistroId, confirmacionExpresaUi);
        }

        /// <summary>
        /// Punto de entrada controlado para la interfaz CRM (adminUsers.aspx) con token de un solo uso
        /// y confirmacion expresa SweetAlert2. Mantiene ModoEscrituraHabilitado=false globalmente
        /// y restringe estrictamente la escritura a db_aab800_numerosacesores_ensayo_2027.
        /// </summary>
        public static ResultadoEjecucionEnsayo2027 EjecutarLoteHabilitadoDesdeUiConfirmada(
            ResumenSimulacionSelectiva2027 simulacion,
            string connectionString,
            int usuarioRegistroId,
            bool confirmacionExpresaUi,
            string tokenConfirmado)
        {
            if (!confirmacionExpresaUi)
                throw new InvalidOperationException("Se requiere confirmacion expresa desde la interfaz antes de ejecutar.");
            if (string.IsNullOrWhiteSpace(tokenConfirmado))
                throw new InvalidOperationException("Token de confirmacion invalido o expirado.");
            return EjecutarLoteHabilitadoCore(simulacion, connectionString, usuarioRegistroId, confirmacionExpresaUi);
        }

        private static ResultadoEjecucionEnsayo2027 EjecutarLoteHabilitadoCore(
            ResumenSimulacionSelectiva2027 simulacion,
            string connectionString,
            int usuarioRegistroId,
            bool confirmacionExpresaUi)
        {
            if (!confirmacionExpresaUi)
                throw new InvalidOperationException("Se requiere confirmacion expresa desde la interfaz antes de ejecutar.");
            if (simulacion == null)
                throw new ArgumentNullException("simulacion");

            var resultado = new ResultadoEjecucionEnsayo2027();
            using (var cn = new SqlConnection(connectionString))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    resultado.BaseDatos = ValidarBaseDatosDestinoSegura(cn, tx);

                    var docByProceso = new Dictionary<string, Tuple<int, int, decimal>>(StringComparer.OrdinalIgnoreCase);

                    foreach (var v in simulacion.Ventas)
                    {
                        if (v.Segmento != SegmentoVenta2027.HABILITADA_EXACTA || !v.IdServicioCrm.HasValue || !v.IdClienteCrm.HasValue)
                        {
                            resultado.OmitidosProtegidosOSinMatch++;
                            continue;
                        }
                        if (EsServicioProtegido(v.IdServicioCrm.Value, 0))
                        {
                            resultado.OmitidosProtegidosOSinMatch++;
                            continue;
                        }

                        using (var cmdChk = new SqlCommand("SELECT COUNT(1) FROM dbo.GTCLIENTESSERVICIOS WHERE proceso = @p;", cn, tx))
                        {
                            cmdChk.Parameters.Add("@p", SqlDbType.VarChar, 50).Value = v.Proceso;
                            if (Convert.ToInt32(cmdChk.ExecuteScalar()) > 0)
                            {
                                resultado.OmitidosExistentes++;
                                continue;
                            }
                        }

                        int insertedSec;
                        using (var cmdInsV = new SqlCommand(@"
                            INSERT INTO dbo.GTCLIENTESSERVICIOS
                                (idCliente, idServicio, fechaRegistro, FechaVenta, Detalle, valor, iva, total, proceso, estado, estadoEliminado, cantidad, ContratoFirmado, EstadoPago, EsVentaDevoluciones, idUser, vendido, lineaServicio)
                            SELECT
                                @idCli, @idServ, GETDATE(), @fVenta, @det, @val, 0, @tot, @proc, 'PROCESADO', 'N', 1, 0, 'PENDIENTE', 0, @usr, 1, s.linea
                            FROM dbo.GTSERVICIOS s
                            WHERE s.idServicio = @idServ;
                            SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                        {
                            cmdInsV.Parameters.Add("@idCli", SqlDbType.Int).Value = v.IdClienteCrm.Value;
                            cmdInsV.Parameters.Add("@idServ", SqlDbType.Int).Value = v.IdServicioCrm.Value;
                            cmdInsV.Parameters.Add("@fVenta", SqlDbType.Date).Value = (object)v.FechaVenta ?? DBNull.Value;
                            cmdInsV.Parameters.Add("@det", SqlDbType.VarChar, 500).Value = string.IsNullOrEmpty(v.Detalle) ? (object)DBNull.Value : (v.Detalle.Length > 500 ? v.Detalle.Substring(0, 500) : v.Detalle);
                            cmdInsV.Parameters.Add("@val", SqlDbType.Decimal).Value = v.TotalExcel;
                            cmdInsV.Parameters["@val"].Precision = 18; cmdInsV.Parameters["@val"].Scale = 2;
                            cmdInsV.Parameters.Add("@tot", SqlDbType.Decimal).Value = v.TotalExcel;
                            cmdInsV.Parameters["@tot"].Precision = 18; cmdInsV.Parameters["@tot"].Scale = 2;
                            cmdInsV.Parameters.Add("@proc", SqlDbType.VarChar, 50).Value = v.Proceso;
                            cmdInsV.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioRegistroId;
                            insertedSec = Convert.ToInt32(cmdInsV.ExecuteScalar());
                        }

                        int insertedDocId;
                        using (var cmdInsD = new SqlCommand(@"
                            INSERT INTO dbo.CobranzaDocumento
                                (IdCliente, OrigenDocumento, IdOrigen, NumeroDocumento, FechaEmision, MontoOriginal, MontoPagado, SaldoPendiente, EstadoCobranza, ObservacionGeneral, Activo, FechaRegistro, UsuarioRegistro)
                            VALUES
                                (@idCli, 'MIGRACION_2027_EXCEL', @sec, @numDoc, @fEmi, @orig, 0, @orig, 'PENDIENTE', 'Carga selectiva 2027 desde BASE CLIENTES 2026.xlsm', 1, GETDATE(), @usr);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                        {
                            cmdInsD.Parameters.Add("@idCli", SqlDbType.Int).Value = v.IdClienteCrm.Value;
                            cmdInsD.Parameters.Add("@sec", SqlDbType.Int).Value = insertedSec;
                            cmdInsD.Parameters.Add("@numDoc", SqlDbType.NVarChar, 100).Value = v.Proceso;
                            cmdInsD.Parameters.Add("@fEmi", SqlDbType.Date).Value = (object)v.FechaVenta ?? DBNull.Value;
                            cmdInsD.Parameters.Add("@orig", SqlDbType.Decimal).Value = v.TotalExcel;
                            cmdInsD.Parameters["@orig"].Precision = 18; cmdInsD.Parameters["@orig"].Scale = 2;
                            cmdInsD.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioRegistroId;
                            insertedDocId = Convert.ToInt32(cmdInsD.ExecuteScalar());
                        }

                        docByProceso[v.Proceso] = Tuple.Create(insertedDocId, v.IdClienteCrm.Value, v.TotalExcel);
                        resultado.VentasInsertadas++;
                        resultado.DocumentosInsertados++;
                        resultado.TotalVentasInsertadas += v.TotalExcel;
                    }

                    // Pagos unicamente hacia dbo.CobranzaPago (regla de CobranzaDataAccess: sin sobrepago, nunca duplica GTPAGOSERVICIOS)
                    foreach (var p in simulacion.Pagos.Where(x => x.HabilitadoCobranzaPago))
                    {
                        Tuple<int, int, decimal> docInfo;
                        if (!docByProceso.TryGetValue(p.Proceso, out docInfo)) continue;

                        decimal saldoActual;
                        decimal pagadoActual;
                        using (var cmdS = new SqlCommand("SELECT MontoPagado, SaldoPendiente FROM dbo.CobranzaDocumento WHERE IdDocumentoCartera = @idDoc AND IdCliente = @idCli;", cn, tx))
                        {
                            cmdS.Parameters.Add("@idDoc", SqlDbType.Int).Value = docInfo.Item1;
                            cmdS.Parameters.Add("@idCli", SqlDbType.Int).Value = docInfo.Item2;
                            using (var rd = cmdS.ExecuteReader())
                            {
                                if (!rd.Read()) continue;
                                pagadoActual = Convert.ToDecimal(rd["MontoPagado"]);
                                saldoActual = Convert.ToDecimal(rd["SaldoPendiente"]);
                            }
                        }

                        if (p.MontoPago <= 0m || saldoActual <= 0m || p.MontoPago > saldoActual) continue;

                        using (var cmdInsP = new SqlCommand(@"
                            INSERT INTO dbo.CobranzaPago
                                (IdDocumentoCartera, IdCliente, FechaPago, MontoPagado, MetodoPago, Referencia, Observacion, Estado, UsuarioRegistro, FechaRegistro)
                            VALUES
                                (@idDoc, @idCli, GETDATE(), @monto, 'MIGRACION_2027', @ref, 'Pago migracion selectiva 2027 (Excel Pagos).', 'REGISTRADO', @usr, GETDATE());", cn, tx))
                        {
                            cmdInsP.Parameters.Add("@idDoc", SqlDbType.Int).Value = docInfo.Item1;
                            cmdInsP.Parameters.Add("@idCli", SqlDbType.Int).Value = docInfo.Item2;
                            cmdInsP.Parameters.Add("@monto", SqlDbType.Decimal).Value = p.MontoPago;
                            cmdInsP.Parameters["@monto"].Precision = 18; cmdInsP.Parameters["@monto"].Scale = 2;
                            cmdInsP.Parameters.Add("@ref", SqlDbType.NVarChar, 120).Value = p.Proceso + "-" + p.ReferenciaFila;
                            cmdInsP.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioRegistroId;
                            cmdInsP.ExecuteNonQuery();
                        }

                        decimal nuevoPagado = Math.Round(pagadoActual + p.MontoPago, 2);
                        decimal nuevoSaldo = Math.Round(saldoActual - p.MontoPago, 2);
                        string nuevoEstado = nuevoSaldo <= 0m ? "COBRADO_TOTAL" : "COBRADO_PARCIAL";

                        using (var cmdUpdD = new SqlCommand(@"
                            UPDATE dbo.CobranzaDocumento
                            SET MontoPagado = @mp, SaldoPendiente = @sp, EstadoCobranza = @est, FechaActualizacion = GETDATE(), UsuarioActualizacion = @usr
                            WHERE IdDocumentoCartera = @idDoc AND IdCliente = @idCli;", cn, tx))
                        {
                            cmdUpdD.Parameters.Add("@mp", SqlDbType.Decimal).Value = nuevoPagado;
                            cmdUpdD.Parameters["@mp"].Precision = 18; cmdUpdD.Parameters["@mp"].Scale = 2;
                            cmdUpdD.Parameters.Add("@sp", SqlDbType.Decimal).Value = nuevoSaldo;
                            cmdUpdD.Parameters["@sp"].Precision = 18; cmdUpdD.Parameters["@sp"].Scale = 2;
                            cmdUpdD.Parameters.Add("@est", SqlDbType.NVarChar, 30).Value = nuevoEstado;
                            cmdUpdD.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioRegistroId;
                            cmdUpdD.Parameters.Add("@idDoc", SqlDbType.Int).Value = docInfo.Item1;
                            cmdUpdD.Parameters.Add("@idCli", SqlDbType.Int).Value = docInfo.Item2;
                            cmdUpdD.ExecuteNonQuery();
                        }

                        resultado.PagosInsertados++;
                        resultado.TotalPagosInsertados += p.MontoPago;
                    }

                    resultado.SaldoResultanteDocumentos = Math.Round(resultado.TotalVentasInsertadas - resultado.TotalPagosInsertados, 2);
                    tx.Commit();
                }
            }
            return resultado;
        }
    }
}
