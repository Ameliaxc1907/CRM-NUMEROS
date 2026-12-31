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
        public int? SecCrmExistente { get; set; }
        public string AccionReconstruccion { get; set; }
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

    public sealed class ContextoDestinoMigracion2027
    {
        public string Servidor { get; set; }
        public string BaseDatos { get; set; }
        public string IdentificadorDestino
        {
            get { return (Servidor ?? string.Empty).Trim().ToUpperInvariant() + "|" + (BaseDatos ?? string.Empty).Trim().ToUpperInvariant(); }
        }
        public bool EsBaseEnsayo { get; set; }
        public string EtiquetaEntorno
        {
            get { return EsBaseEnsayo ? "ENSAYO_CONTROLADO" : "BASE_ACTIVA_NO_ENSAYO"; }
        }
    }

    public enum ClasificacionCredencial2027
    {
        INSERTAR_FASE1,
        OMITIR_IDENTICA,
        CONFLICTO_DIFERENTE,
        EXCLUIDA_OTROS,
        EXCLUIDA_LARGO_GT_50,
        EXCLUIDA_NO_ANSI,
        EXCLUIDA_AMBIGUA,
        EXCLUIDA_INACTIVO,
        EXCLUIDA_SIN_CLIENTE
    }

    public sealed class CredencialSimulada2027
    {
        public string ReferenciaOrigen { get; set; }
        public string Columna { get; set; }
        public string Institucion { get; set; }
        public int? IdClienteCrm { get; set; }
        public string NombreUsuario { get; set; }
        // ESTRICTAMENTE EN MEMORIA para INSERT transaccional; jamas se imprime, exporta ni registra.
        internal string PasswordEnMemoria { get; set; }
        public ClasificacionCredencial2027 Clasificacion { get; set; }
    }

    public sealed class ResumenMantenimiento2027
    {
        public int CasosVencidosActuales { get; set; }
        public int ServiciosVencidosProtegidos { get; set; }
        public int ServiciosVencidosConDependencias { get; set; }
        public int ServiciosVencidosCandidatosCierreLogico { get; set; }
        public int ServiciosNoVencidosSinDepsCandidatos { get; set; }
        public int ServiciosPreviosNoVencidosNoProtegidos { get; set; }
        public int FlujosPendientesNoProtegidosCount { get; set; }
        public int FlujosHuerfanosPendientesCount { get; set; }
        public int FlujosHuerfanosTotalCount { get; set; }
        public int DocsPreviosActivosNoProtegidosCount { get; set; }
        public int PagosPruebaNoProtegidosCount { get; set; }
        public int ServiciosConPagoNoProtegidosCount { get; set; }
        public int ServiciosResidualesFueraAprobCount { get; set; }
        public int TareasPruebaCount { get; set; }
        public int BloqueadoresFkServiciosCount { get; set; }
        public bool HayRetiroPendiente
        {
            get
            {
                return ServiciosVencidosCandidatosCierreLogico > 0
                    || ServiciosNoVencidosSinDepsCandidatos > 0
                    || ServiciosResidualesFueraAprobCount > 0
                    || TareasPruebaCount > 0
                    || FlujosPendientesNoProtegidosCount > 0
                    || FlujosHuerfanosTotalCount > 0
                    || DocsPreviosActivosNoProtegidosCount > 0
                    || PagosPruebaNoProtegidosCount > 0
                    || CredencialesHuerfanasCount > 0;
            }
        }
        public int TotalCandidatosCierreLogico
        {
            get { return ServiciosVencidosCandidatosCierreLogico + ServiciosNoVencidosSinDepsCandidatos; }
        }
        public int Migrados340Count { get; set; }
        public int DocsInactivosHistoricosCount { get; set; }
        public int DocsActivosPreviosCount { get; set; }
        public int PagosHistoricosPreviosCount { get; set; }
        public int CredencialesHuerfanasCount { get; set; }
        public int AbonosProtegidosCount { get; set; }
        public int GTPagoServiciosProtegidosCount { get; set; }
        public int CasosVencidosEstimadosDespues
        {
            get { return CasosVencidosActuales - ServiciosVencidosCandidatosCierreLogico; }
        }
    }

    public sealed class ResumenSimulacionSelectiva2027
    {
        public string Servidor { get; set; }
        public string BaseDatos { get; set; }
        public bool EsBaseEnsayo { get; set; }
        public int TotalHojasExcel { get; set; }
        public int SaldoRangoVentaMaxFila { get; set; }
        public int SaldoRangoPagosMaxFila { get; set; }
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

        public int VentasActualizarExistentesCount { get; set; }
        public decimal VentasActualizarExistentesTotal { get; set; }
        public decimal VentasActualizarExistentesSaldo { get; set; }
        public int VentasYaExistenCorrectasCount { get; set; }
        public int PagosActualizarExistentesCount { get; set; }
        public decimal PagosActualizarExistentesMonto { get; set; }

        public int CredencialesLeidas { get; set; }
        public int CredencialesInsertarFase1 { get; set; }
        public int CredencialesIdenticas { get; set; }
        public int CredencialesConflictos { get; set; }
        public int CredencialesExcluidasOtros { get; set; }
        public int CredencialesExcluidasLargo { get; set; }
        public int CredencialesExcluidasNoAnsi { get; set; }
        public int CredencialesExcluidasAmbiguas { get; set; }
        public int CredencialesExcluidasInactivo { get; set; }
        public int CredencialesExcluidasSinCliente { get; set; }

        public List<VentaSimulada2027> Ventas { get; set; }
        public List<PagoSimulado2027> Pagos { get; set; }
        public List<CredencialSimulada2027> Credenciales { get; set; }
        public ResumenMantenimiento2027 Mantenimiento { get; set; }

        public ResumenSimulacionSelectiva2027()
        {
            Ventas = new List<VentaSimulada2027>();
            Pagos = new List<PagoSimulado2027>();
            Credenciales = new List<CredencialSimulada2027>();
            Mantenimiento = new ResumenMantenimiento2027();
        }

        public string GenerarResumenTexto()
        {
            var ci = CultureInfo.GetCultureInfo("es-EC");
            var sb = new StringBuilder();
            sb.AppendLine("=== SIMULACION SELECTIVA MULTIHOJA 2027 (SOLO LECTURA) ===");
            sb.AppendLine("Servidor: " + (Servidor ?? "(N/D)") + " | BD activa: " + (BaseDatos ?? "(N/D)") +
                " (" + (EsBaseEnsayo ? "ENSAYO" : "ADVERTENCIA: NO ES BASE DE ENSAYO") + ") | Hojas Excel: " + TotalHojasExcel +
                " | Catalogo GTSERVICIOS: " + CatalogoServiciosCrm);
            if (SaldoRangoVentaMaxFila > 0 || SaldoRangoPagosMaxFila > 0)
            {
                sb.AppendLine(string.Format(ci, "Control hoja Saldo: formulas cubren Venta hasta fila {0}, Pagos hasta fila {1} (motor lee rango completo).",
                    SaldoRangoVentaMaxFila, SaldoRangoPagosMaxFila));
            }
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
            sb.AppendLine("Credenciales J-M (dbo.CLIENTEPASSWORD, solo conteos sin valores sensibles):");
            sb.AppendLine(string.Format(ci, "  [+] Altas Fase 1 (patron A, ACTIVO, ANSI, <=50): {0} | Ya identicas: {1} | Conflictos (no sobrescribe): {2}",
                CredencialesInsertarFase1, CredencialesIdenticas, CredencialesConflictos));
            sb.AppendLine(string.Format(ci, "  [-] Excluidas -> Col. N (OTROS): {0} | >50 chars: {1} | No-ANSI: {2} | Ambiguas: {3} | Inactivo: {4} | Sin cliente: {5}",
                CredencialesExcluidasOtros, CredencialesExcluidasLargo, CredencialesExcluidasNoAnsi,
                CredencialesExcluidasAmbiguas, CredencialesExcluidasInactivo, CredencialesExcluidasSinCliente));
            sb.AppendLine("Totalizador Pagos!8395 excluido: " + (PagosExcluidosTotalizador > 0 ? "SI" : "NO DETECTADO"));
            if (Mantenimiento != null)
            {
                sb.AppendLine(string.Format(ci,
                    "Universo operativo completo (solo simulacion): Vencidos={0} -> Cierre logico vencidos={1} + no vencidos/sin fecha sin deps={2} (total={3}) | Bloq. flujos={4} | Protegidos={5} | Vencidos estimados despues={6}.",
                    Mantenimiento.CasosVencidosActuales, Mantenimiento.ServiciosVencidosCandidatosCierreLogico,
                    Mantenimiento.ServiciosNoVencidosSinDepsCandidatos, Mantenimiento.TotalCandidatosCierreLogico,
                    Mantenimiento.ServiciosVencidosConDependencias, Mantenimiento.ServiciosVencidosProtegidos,
                    Mantenimiento.CasosVencidosEstimadosDespues));
                sb.AppendLine(string.Format(ci,
                    "  Trazabilidad historica conservada: Migrados340={0} | PreviosNoVenc={1} | ResidualFueraAprob={15} | TareasPrueba={16} | DocsInact={2} | DocsPrevAct={3} (NoProt={4}) | PagosPrev={5} (NoProt={6}, ServConPagoNoProt={7}) | FlujosPendNoProt={8} | FlujosHuerf={9} (Pend={10}) | BloqsFK={11} | CredHuerf={12} | Abonos={13} | GTPagoServ={14}.",
                    Mantenimiento.Migrados340Count, Mantenimiento.ServiciosPreviosNoVencidosNoProtegidos,
                    Mantenimiento.DocsInactivosHistoricosCount, Mantenimiento.DocsActivosPreviosCount,
                    Mantenimiento.DocsPreviosActivosNoProtegidosCount,
                    Mantenimiento.PagosHistoricosPreviosCount, Mantenimiento.PagosPruebaNoProtegidosCount,
                    Mantenimiento.ServiciosConPagoNoProtegidosCount,
                    Mantenimiento.FlujosPendientesNoProtegidosCount,
                    Mantenimiento.FlujosHuerfanosTotalCount, Mantenimiento.FlujosHuerfanosPendientesCount,
                    Mantenimiento.BloqueadoresFkServiciosCount, Mantenimiento.CredencialesHuerfanasCount,
                    Mantenimiento.AbonosProtegidosCount, Mantenimiento.GTPagoServiciosProtegidosCount,
                    Mantenimiento.ServiciosResidualesFueraAprobCount, Mantenimiento.TareasPruebaCount));
                sb.AppendLine(string.Format(ci,
                    "  Reconciliacion YA_NO_340 (Etapa 3.64): Exactas={0} | Actualizar={1} (Total: ${2:N2}, Saldo: ${3:N2}) | Pagos a integrar={4} (${5:N2}).",
                    VentasYaExistenCorrectasCount, VentasActualizarExistentesCount,
                    VentasActualizarExistentesTotal, VentasActualizarExistentesSaldo,
                    PagosActualizarExistentesCount, PagosActualizarExistentesMonto));
            }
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
        public int CredencialesInsertadas { get; set; }
        public int CredencialesOmitidasExistentes { get; set; }
        public int CredencialesExcluidas { get; set; }
        public decimal TotalVentasInsertadas { get; set; }
        public decimal TotalPagosInsertados { get; set; }
        public decimal SaldoResultanteDocumentos { get; set; }
        public bool ControlLotesActivo { get; set; }
        public int? IdLote { get; set; }
        public string EstadoLote { get; set; }
        public bool VerificacionPostLoteOk { get; set; }
        public string ResumenVerificacionPostLote { get; set; }
        public int RegistrosPropiedadRegistrados { get; set; }
        public int ServiciosCerradosLogicamente { get; set; }
        public int FlujosHuerfanosEliminados { get; set; }
        public int FlujosPendientesCerrados { get; set; }
        public int PagosPruebaEliminados { get; set; }
        public int DocsPruebaInactivados { get; set; }
        public int CredencialesHuerfanasEliminadas { get; set; }
        public int TareasPruebaEliminadas { get; set; }
        public int RegistrosEtapa340Reiniciados { get; set; }
        public int VentasActualizadas { get; set; }
        public int DocsActualizados { get; set; }
        public int PagosActualizados { get; set; }
        public int VentasYaExactasReconocidas { get; set; }
    }

    public sealed class ResultadoRetiroOperativo2027
    {
        public int FlujosHuerfanosEliminados { get; set; }
        public int FlujosPendientesCerrados { get; set; }
        public int PagosPruebaEliminados { get; set; }
        public int DocsPruebaInactivados { get; set; }
        public int CredencialesHuerfanasEliminadas { get; set; }
        public int TareasPruebaEliminadas { get; set; }
        public int RegistrosEtapa340Reiniciados { get; set; }
        public int ServiciosCerradosLogicamente { get; set; }
        public int TotalAfectados
        {
            get
            {
                return FlujosHuerfanosEliminados + FlujosPendientesCerrados + PagosPruebaEliminados
                    + DocsPruebaInactivados + CredencialesHuerfanasEliminadas + TareasPruebaEliminadas
                    + RegistrosEtapa340Reiniciados + ServiciosCerradosLogicamente;
            }
        }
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
        /// Obtiene el servidor y base de datos efectivos desde la conexion activa (sin nombres fijos).
        /// </summary>
        public static ContextoDestinoMigracion2027 ObtenerContextoDestinoActivo(SqlConnection cn, SqlTransaction tx = null)
        {
            using (var cmd = new SqlCommand("SELECT DB_NAME() AS BaseDatos, CAST(SERVERPROPERTY('ServerName') AS nvarchar(256)) AS Servidor;", cn, tx))
            using (var rd = cmd.ExecuteReader())
            {
                if (!rd.Read())
                    throw new InvalidOperationException("No se pudo determinar el destino activo de SQL Server.");
                string db = Convert.ToString(rd["BaseDatos"] ?? string.Empty).Trim();
                string srv = Convert.ToString(rd["Servidor"] ?? string.Empty).Trim();
                return new ContextoDestinoMigracion2027
                {
                    Servidor = srv,
                    BaseDatos = db,
                    EsBaseEnsayo = string.Equals(db, BaseDatosEnsayoPermitida, StringComparison.OrdinalIgnoreCase)
                };
            }
        }

        /// <summary>
        /// Valida que la conexion activa coincida exactamente con el (Servidor, BaseDatos) donde se simulo el plan.
        /// Evita ejecutar un plan generado para una base contra otra si Web.config cambio entre simulacion y confirmacion.
        /// </summary>
        public static ContextoDestinoMigracion2027 ValidarDestinoCoincideConSimulacion(SqlConnection cn, SqlTransaction tx, string servidorEsperado, string baseEsperada)
        {
            var actual = ObtenerContextoDestinoActivo(cn, tx);
            if (string.IsNullOrWhiteSpace(baseEsperada))
                throw new InvalidOperationException("El plan de simulacion no tiene una base de datos de destino verificada.");
            if (!string.Equals(actual.BaseDatos, baseEsperada.Trim(), StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(servidorEsperado) && !string.Equals(actual.Servidor, servidorEsperado.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException(
                    "Destino cambiado desde la simulacion. Simulado en '" + (servidorEsperado ?? "") + "|" + baseEsperada +
                    "', conexion activa actual '" + actual.IdentificadorDestino + "'. Plan invalidado: ejecute una nueva simulacion.");
            }
            return actual;
        }

        /// <summary>
        /// Guarda estricta heredada (solo para el metodo legado EjecutarLoteHabilitadoEnsayo).
        /// </summary>
        public static string ValidarBaseDatosDestinoSegura(SqlConnection cn, SqlTransaction tx = null)
        {
            var ctx = ObtenerContextoDestinoActivo(cn, tx);
            if (!ctx.EsBaseEnsayo)
                throw new InvalidOperationException(
                    "Operacion bloqueada por seguridad. BD actual '" + ctx.BaseDatos +
                    "' no es la copia de ensayo autorizada ('" + BaseDatosEnsayoPermitida + "').");
            return ctx.BaseDatos;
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

        private static bool EsTextoAnsiCompatible(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return true;
            for (int i = 0; i < texto.Length; i++)
            {
                if (texto[i] > 127) return false;
            }
            return true;
        }

        private static string BucketInstitucionCredencial(string institucionRaw)
        {
            string s = (institucionRaw ?? string.Empty).Trim().ToUpperInvariant();
            if (s == "SRI") return "SRI";
            if (s == "IESS") return "IESS";
            if (s.StartsWith("MUNICIPIO", StringComparison.Ordinal)) return "MUNICIPIO";
            if (s.Contains("MINISTERIO") || s.Contains("MRL") || s.Contains("MIN_TRAB")) return "MINISTERIO TRABAJO";
            return "OTROS";
        }

        /// <summary>
        /// Evalua una celda J-M con la regla determinista Fase 1 (Etapa 3.37):
        /// NombreUsuario = numeroIdentificacion, Password = texto completo sin dividir por '/' ni '@'.
        /// </summary>
        private static bool EsPatronACredencial(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return false;
            string t = valor.Trim();
            if (t.IndexOfAny(new[] { ' ', '\t', '\r', '\n' }) >= 0) return false;
            if (Regex.IsMatch(t, @"(?i)\b(usr|user|usuario|pwd|pass|password|clave|contrase|pin|ruc|correo|mail)\s*[:=]")) return false;
            if (t.IndexOf(':') >= 0 || t.IndexOf(';') >= 0 || t.IndexOf('|') >= 0) return false;
            if (Regex.IsMatch(t, @"^\d{10,13}$")) return false;
            return true;
        }

        /// <summary>
        /// Simula (100% solo lectura, OpenXML sin VBA/ActiveX, excluyendo Pagos!8395)
        /// clientes, ventas, pagos, control de Saldo y credenciales J-M (sin exponer valores sensibles).
        /// </summary>
        public static ResumenSimulacionSelectiva2027 SimularVentasYPagosDesdeExcel(string rutaExcel, string connectionString)
        {
            var res = new ResumenSimulacionSelectiva2027();

            // 1. Cargar catalogos CRM (solo lectura)
            var serviciosPorNombre = new Dictionary<string, Tuple<int, string>>(StringComparer.OrdinalIgnoreCase);
            var clientesPorId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var conteoClientesPorId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var identificacionPorCodCliente = new Dictionary<int, string>();
            var ventasEnCrmPorProceso = new Dictionary<string, List<Tuple<int, int?, int?, decimal, DateTime?, decimal, Tuple<bool, bool>>>>(StringComparer.OrdinalIgnoreCase);
            var credencialesExistentes = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            using (var cn = new SqlConnection(connectionString))
            {
                cn.Open();
                var ctx = ObtenerContextoDestinoActivo(cn);
                res.Servidor = ctx.Servidor;
                res.BaseDatos = ctx.BaseDatos;
                res.EsBaseEnsayo = ctx.EsBaseEnsayo;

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
                        int cod = Convert.ToInt32(rd["codCliente"]);
                        string idRaw = Convert.ToString(rd["numeroIdentificacion"] ?? string.Empty).Trim();
                        string idN = NormalizarIdCliente(idRaw);
                        if (!string.IsNullOrEmpty(idN))
                        {
                            int cnt;
                            conteoClientesPorId.TryGetValue(idN, out cnt);
                            conteoClientesPorId[idN] = cnt + 1;
                            if (!clientesPorId.ContainsKey(idN))
                                clientesPorId[idN] = cod;
                        }
                        identificacionPorCodCliente[cod] = idRaw;
                    }
                }

                using (var cmdProc = new SqlCommand(@"
                    SELECT s.sec,
                           LTRIM(RTRIM(s.proceso)) AS procN,
                           s.idCliente,
                           s.idServicio,
                           ISNULL(s.total, 0) AS total,
                           s.FechaVenta,
                           ISNULL((SELECT SUM(p.MontoPagado) FROM dbo.CobranzaPago p INNER JOIN dbo.CobranzaDocumento dp ON dp.IdDocumentoCartera = p.IdDocumentoCartera WHERE dp.IdOrigen = s.sec), 0) AS PagoSum,
                           CASE WHEN s.idServicio IN (60,61,68,69) OR s.sec = 4392 THEN 1 ELSE 0 END AS EsProt,
                           CASE WHEN EXISTS (SELECT 1 FROM dbo.CobranzaDocumento d WHERE d.IdOrigen = s.sec AND d.OrigenDocumento = 'MIGRACION_2027_EXCEL') THEN 1 ELSE 0 END AS Es340
                    FROM dbo.GTCLIENTESSERVICIOS s
                    WHERE s.proceso IS NOT NULL AND LTRIM(RTRIM(s.proceso)) <> ''
                      AND ISNULL(s.estado, '') <> 'ELIMINADO'
                      AND ISNULL(s.estadoEliminado, 'NO') <> 'SI';", cn))
                using (var rd = cmdProc.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        int secRow = Convert.ToInt32(rd[0]);
                        string pKey = Convert.ToString(rd[1]).Trim();
                        int? cli = rd.IsDBNull(2) ? (int?)null : Convert.ToInt32(rd[2]);
                        int? serv = rd.IsDBNull(3) ? (int?)null : Convert.ToInt32(rd[3]);
                        decimal tot = rd.IsDBNull(4) ? 0m : Convert.ToDecimal(rd[4]);
                        DateTime? fVta = rd.IsDBNull(5) ? (DateTime?)null : Convert.ToDateTime(rd[5]).Date;
                        decimal pagSumCrm = rd.IsDBNull(6) ? 0m : Convert.ToDecimal(rd[6]);
                        bool esProt = Convert.ToInt32(rd[7]) == 1;
                        bool es340 = Convert.ToInt32(rd[8]) == 1;
                        List<Tuple<int, int?, int?, decimal, DateTime?, decimal, Tuple<bool, bool>>> lista;
                        if (!ventasEnCrmPorProceso.TryGetValue(pKey, out lista))
                        {
                            lista = new List<Tuple<int, int?, int?, decimal, DateTime?, decimal, Tuple<bool, bool>>>();
                            ventasEnCrmPorProceso[pKey] = lista;
                        }
                        lista.Add(Tuple.Create(secRow, cli, serv, tot, fVta, pagSumCrm, Tuple.Create(esProt, es340)));
                    }
                }

                using (var cmdCred = new SqlCommand("SELECT idCliente, Institucion, [Password] FROM dbo.CLIENTEPASSWORD;", cn))
                using (var rd = cmdCred.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        if (rd.IsDBNull(0)) continue;
                        int idCli = Convert.ToInt32(rd[0]);
                        string bucket = BucketInstitucionCredencial(Convert.ToString(rd[1]));
                        string pwd = Convert.ToString(rd[2] ?? string.Empty).Trim();
                        string key = idCli.ToString(CultureInfo.InvariantCulture) + "|" + bucket;
                        HashSet<string> set;
                        if (!credencialesExistentes.TryGetValue(key, out set))
                        {
                            set = new HashSet<string>(StringComparer.Ordinal);
                            credencialesExistentes[key] = set;
                        }
                        set.Add(pwd);
                    }
                }

                res.Mantenimiento = SimularMantenimientoServiciosVencidos(cn, null);
            }

            // 2. Leer Excel via OpenXML (solo lectura, sin VBA/ActiveX)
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

                var todasHojas = wbPart.Workbook.Sheets.Elements<OpenXmlSheet>().ToList();
                res.TotalHojasExcel = todasHojas.Count;

                Func<string, OpenXmlSheet> findSheet = name => todasHojas
                    .FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));

                // Control de hoja Saldo: detectar truncamiento de rangos en formulas (sin insertar registros).
                var shSaldo = findSheet("Saldo");
                if (shSaldo != null)
                {
                    var wsSaldo = (WorksheetPart)wbPart.GetPartById(shSaldo.Id);
                    using (var reader = OpenXmlReader.Create(wsSaldo))
                    {
                        while (reader.Read())
                        {
                            if (reader.ElementType != typeof(OpenXmlRow) || !reader.IsStartElement) continue;
                            var row = (OpenXmlRow)reader.LoadCurrentElement();
                            int rn = row.RowIndex != null ? Convert.ToInt32(row.RowIndex.Value) : 0;
                            if (rn < 4) continue;
                            if (rn > 6) break;
                            foreach (OpenXmlCell cell in row.Elements<OpenXmlCell>())
                            {
                                if (cell.CellFormula == null || string.IsNullOrEmpty(cell.CellFormula.Text)) continue;
                                string ft = cell.CellFormula.Text;
                                foreach (Match mV in Regex.Matches(ft, @"Venta!\$[A-Z]+\$(\d+)(?::\$[A-Z]+\$(\d+))?", RegexOptions.IgnoreCase))
                                {
                                    int val;
                                    string fin = mV.Groups[2].Success ? mV.Groups[2].Value : mV.Groups[1].Value;
                                    if (int.TryParse(fin, out val) && val > res.SaldoRangoVentaMaxFila)
                                        res.SaldoRangoVentaMaxFila = val;
                                }
                                foreach (Match mP in Regex.Matches(ft, @"Pagos!\$[A-Z]+\$(\d+)(?::\$[A-Z]+\$(\d+))?", RegexOptions.IgnoreCase))
                                {
                                    int val;
                                    string fin = mP.Groups[2].Success ? mP.Groups[2].Value : mP.Groups[1].Value;
                                    if (int.TryParse(fin, out val) && val > res.SaldoRangoPagosMaxFila)
                                        res.SaldoRangoPagosMaxFila = val;
                                }
                            }
                        }
                    }
                }

                // Inicio: A (COD=1), H (ESTADO=8), I (ID=9), J..M (credenciales Fase 1), N (OTROS - solo conteo excluido).
                var shInicio = findSheet("Inicio");
                if (shInicio != null)
                {
                    var ws = (WorksheetPart)wbPart.GetPartById(shInicio.Id);
                    var mapaInst = new Dictionary<int, Tuple<string, string>>
                    {
                        { 10, Tuple.Create("J", "SRI") },
                        { 11, Tuple.Create("K", "IESS") },
                        { 12, Tuple.Create("L", "MUNICIPIO") },
                        { 13, Tuple.Create("M", "MINISTERIO TRABAJO") }
                    };
                    var vistasCredClienteInst = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    using (var reader = OpenXmlReader.Create(ws))
                    {
                        while (reader.Read())
                        {
                            if (reader.ElementType != typeof(OpenXmlRow) || !reader.IsStartElement) continue;
                            var row = (OpenXmlRow)reader.LoadCurrentElement();
                            int rn = row.RowIndex != null ? Convert.ToInt32(row.RowIndex.Value) : 0;
                            if (rn < 4) continue;
                            string cod = string.Empty, nombre = string.Empty, estado = string.Empty, idRaw = string.Empty;
                            var credsFila = new Dictionary<int, string>();
                            string colN = string.Empty;

                            foreach (OpenXmlCell cell in row.Elements<OpenXmlCell>())
                            {
                                int col = ColumnaDesdeReferencia(cell.CellReference);
                                if (col == 1) cod = LeerValorCelda(cell, sharedStrings);
                                else if (col == 2) nombre = LeerValorCelda(cell, sharedStrings);
                                else if (col == 8) estado = LeerValorCelda(cell, sharedStrings);
                                else if (col == 9) idRaw = LeerValorCelda(cell, sharedStrings);
                                else if (col >= 10 && col <= 13) credsFila[col] = LeerValorCelda(cell, sharedStrings);
                                else if (col == 14) colN = LeerValorCelda(cell, sharedStrings);
                            }

                            bool tieneCliente = !string.IsNullOrWhiteSpace(nombre) || !string.IsNullOrWhiteSpace(idRaw);
                            string idN = NormalizarIdCliente(idRaw);
                            int idCli = 0;
                            int matchesCrm = 0;
                            if (!string.IsNullOrEmpty(idN))
                            {
                                conteoClientesPorId.TryGetValue(idN, out matchesCrm);
                                if (matchesCrm == 1) clientesPorId.TryGetValue(idN, out idCli);
                                if (!string.IsNullOrEmpty(cod) && matchesCrm == 1)
                                    codExcelToCliente[cod.Trim()] = idCli;
                            }

                            if (!tieneCliente && credsFila.Count == 0 && string.IsNullOrWhiteSpace(colN)) continue;

                            if (!string.IsNullOrWhiteSpace(colN))
                            {
                                res.CredencialesLeidas++;
                                res.CredencialesExcluidasOtros++;
                                res.Credenciales.Add(new CredencialSimulada2027
                                {
                                    ReferenciaOrigen = "Inicio!N" + rn.ToString(CultureInfo.InvariantCulture),
                                    Columna = "N",
                                    Institucion = "OTROS",
                                    Clasificacion = ClasificacionCredencial2027.EXCLUIDA_OTROS
                                });
                            }

                            bool esActivo = string.Equals((estado ?? string.Empty).Trim(), "ACTIVO", StringComparison.OrdinalIgnoreCase);
                            foreach (var kv in mapaInst)
                            {
                                string valRaw;
                                if (!credsFila.TryGetValue(kv.Key, out valRaw) || string.IsNullOrWhiteSpace(valRaw)) continue;
                                string val = valRaw.Trim();
                                res.CredencialesLeidas++;

                                var csItem = new CredencialSimulada2027
                                {
                                    ReferenciaOrigen = "Inicio!" + kv.Value.Item1 + rn.ToString(CultureInfo.InvariantCulture),
                                    Columna = kv.Value.Item1,
                                    Institucion = kv.Value.Item2,
                                    IdClienteCrm = matchesCrm == 1 ? (int?)idCli : null
                                };

                                if (matchesCrm != 1)
                                {
                                    csItem.Clasificacion = ClasificacionCredencial2027.EXCLUIDA_SIN_CLIENTE;
                                    res.CredencialesExcluidasSinCliente++;
                                }
                                else if (!esActivo)
                                {
                                    csItem.Clasificacion = ClasificacionCredencial2027.EXCLUIDA_INACTIVO;
                                    res.CredencialesExcluidasInactivo++;
                                }
                                else if (val.Length > 50)
                                {
                                    csItem.Clasificacion = ClasificacionCredencial2027.EXCLUIDA_LARGO_GT_50;
                                    res.CredencialesExcluidasLargo++;
                                }
                                else if (!EsTextoAnsiCompatible(val))
                                {
                                    csItem.Clasificacion = ClasificacionCredencial2027.EXCLUIDA_NO_ANSI;
                                    res.CredencialesExcluidasNoAnsi++;
                                }
                                else
                                {
                                    string key = idCli.ToString(CultureInfo.InvariantCulture) + "|" + kv.Value.Item2;
                                    HashSet<string> existentesSet;
                                    if (credencialesExistentes.TryGetValue(key, out existentesSet))
                                    {
                                        if (existentesSet.Contains(val))
                                        {
                                            csItem.Clasificacion = ClasificacionCredencial2027.OMITIR_IDENTICA;
                                            res.CredencialesIdenticas++;
                                        }
                                        else
                                        {
                                            csItem.Clasificacion = ClasificacionCredencial2027.CONFLICTO_DIFERENTE;
                                            res.CredencialesConflictos++;
                                        }
                                    }
                                    else if (!EsPatronACredencial(val))
                                    {
                                        csItem.Clasificacion = ClasificacionCredencial2027.EXCLUIDA_AMBIGUA;
                                        res.CredencialesExcluidasAmbiguas++;
                                    }
                                    else
                                    {
                                        string usrCrm;
                                        identificacionPorCodCliente.TryGetValue(idCli, out usrCrm);
                                        usrCrm = (usrCrm ?? string.Empty).Trim();
                                        if (string.IsNullOrEmpty(usrCrm) || usrCrm.Length > 50 || !EsTextoAnsiCompatible(usrCrm) || !vistasCredClienteInst.Add(key))
                                        {
                                            csItem.Clasificacion = ClasificacionCredencial2027.EXCLUIDA_AMBIGUA;
                                            res.CredencialesExcluidasAmbiguas++;
                                        }
                                        else
                                        {
                                            csItem.NombreUsuario = usrCrm;
                                            csItem.PasswordEnMemoria = val;
                                            csItem.Clasificacion = ClasificacionCredencial2027.INSERTAR_FASE1;
                                            res.CredencialesInsertarFase1++;
                                        }
                                    }
                                }
                                res.Credenciales.Add(csItem);
                            }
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
                List<Tuple<int, int?, int?, decimal, DateTime?, decimal, Tuple<bool, bool>>> crmMatches;
                bool yaExisteEquivalente = false;
                Tuple<int, int?, int?, decimal, DateTime?, decimal, Tuple<bool, bool>> crmExact = null;
                if (!string.IsNullOrEmpty(v.Proceso) && ventasEnCrmPorProceso.TryGetValue(v.Proceso, out crmMatches))
                {
                    // Etapa 3.61/3.64: clave compuesta (proceso + cliente) para evitar falsas colisiones como 2026-4522.
                    // Registros MIGRACION_2027_EXCEL y protegidos (60/61/68/69, sec=4392) siempre bloquean duplicados.
                    crmExact = crmMatches.FirstOrDefault(m => m.Item7.Item2 || m.Item7.Item1)
                        ?? crmMatches.FirstOrDefault(m => v.IdClienteCrm.HasValue && m.Item2.HasValue && m.Item2.Value == v.IdClienteCrm.Value);
                    yaExisteEquivalente = crmExact != null;
                }
                if (yaExisteEquivalente)
                {
                    v.Segmento = SegmentoVenta2027.YA_EXISTENTE_EN_CRM;
                    v.SecCrmExistente = crmExact.Item1;
                    if (crmExact.Item7.Item1)
                    {
                        v.AccionReconstruccion = "CONSERVAR_POR_PROTECCIÓN";
                        v.Motivo = "Coincidencia con servicio protegido (60/61/68/69 o sec=4392); se conserva.";
                    }
                    else if (crmExact.Item7.Item2)
                    {
                        v.AccionReconstruccion = "YA_EXISTE_CORRECTAMENTE";
                        v.Motivo = "Ya migrado en Etapa 3.40 (MIGRACION_2027_EXCEL); no se duplica.";
                    }
                    else
                    {
                        Tuple<int, string> matchYa;
                        if (serviciosPorNombre.TryGetValue(v.ServicioExcel, out matchYa) &&
                            !EsServicioProtegido(matchYa.Item1, crmExact.Item1) &&
                            crmExact.Item3.HasValue && crmExact.Item3.Value == matchYa.Item1)
                        {
                            v.IdServicioCrm = matchYa.Item1;
                            v.ServicioCrm = matchYa.Item2;
                            bool totOk = Math.Abs(crmExact.Item4 - v.TotalExcel) <= 0.01m;
                            bool fecOk = (!v.FechaVenta.HasValue && !crmExact.Item5.HasValue)
                                || (v.FechaVenta.HasValue && crmExact.Item5.HasValue && v.FechaVenta.Value.Date == crmExact.Item5.Value.Date);
                            bool pagOk = Math.Abs(crmExact.Item6 - v.PagosExcel) <= 0.01m;
                            if (totOk && fecOk && pagOk)
                            {
                                v.AccionReconstruccion = "YA_EXISTE_CORRECTAMENTE";
                                v.Motivo = "Coincidencia exacta YA_NO_340 (cliente, servicio, total, fecha y pagos); no se duplica.";
                                res.VentasYaExistenCorrectasCount++;
                            }
                            else
                            {
                                v.AccionReconstruccion = "ACTUALIZAR";
                                v.Motivo = "Coincidencia parcial YA_NO_340 (cliente y servicio exactos); se actualiza/reconstruye desde Excel.";
                                res.VentasActualizarExistentesCount++;
                                res.VentasActualizarExistentesTotal += v.TotalExcel;
                                res.VentasActualizarExistentesSaldo += v.SaldoExcel;

                                List<Tuple<string, decimal>> pagHitsUpd;
                                if (pagosPorProceso.TryGetValue(v.Proceso, out pagHitsUpd) && pagHitsUpd.Count > 0)
                                {
                                    decimal montoUpd = Math.Round(pagHitsUpd.Sum(x => x.Item2), 2, MidpointRounding.AwayFromZero);
                                    string refsUpd = string.Join("+", pagHitsUpd.Select(x => x.Item1));
                                    res.Pagos.Add(new PagoSimulado2027
                                    {
                                        ReferenciaFila = refsUpd,
                                        Proceso = v.Proceso,
                                        CodExcel = v.CodExcel,
                                        IdClienteCrm = v.IdClienteCrm,
                                        IdServicioCrm = matchYa.Item1,
                                        MontoPago = montoUpd,
                                        SegmentoVenta = SegmentoVenta2027.YA_EXISTENTE_EN_CRM,
                                        HabilitadoCobranzaPago = true,
                                        Motivo = "Pago Excel para actualizacion de venta existente YA_NO_340 (sec=" + crmExact.Item1 + ")."
                                    });
                                    res.PagosActualizarExistentesCount++;
                                    res.PagosActualizarExistentesMonto += montoUpd;
                                }
                            }
                        }
                        else
                        {
                            v.AccionReconstruccion = "BLOQUEAR_POR_INCONSISTENCIA";
                            v.Motivo = "YA_NO_340 sin homologacion exacta en Excel (ej. 2026-457/2026-559); bloqueada sin inventar equivalencias.";
                        }
                    }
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
                        v.AccionReconstruccion = "CONSERVAR_POR_PROTECCIÓN";
                        v.Motivo = "Servicio protegido (" + match.Item1 + "); bloqueado hasta confirmacion expresa.";
                        res.VentasProtegidasCount++;
                        res.VentasProtegidasTotal += v.TotalExcel;
                        res.VentasProtegidasPagos += v.PagosExcel;
                        res.VentasProtegidasSaldo += v.SaldoExcel;
                    }
                    else if (!v.IdClienteCrm.HasValue)
                    {
                        v.Segmento = SegmentoVenta2027.PENDIENTE_IDENTIDAD_CLIENTE;
                        v.AccionReconstruccion = "BLOQUEAR_POR_INCONSISTENCIA";
                        v.Motivo = "Sin cliente CRM resuelto (cliente excluido por INACTIVO o sin identificacion confirmada); no ejecutable.";
                        res.VentasPendienteIdentidadCount++;
                        res.VentasPendienteIdentidadTotal += v.TotalExcel;
                        res.VentasPendienteIdentidadPagos += v.PagosExcel;
                        res.VentasPendienteIdentidadSaldo += v.SaldoExcel;
                    }
                    else
                    {
                        v.Segmento = SegmentoVenta2027.HABILITADA_EXACTA;
                        v.AccionReconstruccion = "INSERTAR";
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
                    v.AccionReconstruccion = "BLOQUEAR_POR_INCONSISTENCIA";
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
            return EjecutarLoteHabilitadoCore(simulacion, connectionString, usuarioRegistroId, confirmacionExpresaUi, true);
        }

        /// <summary>
        /// Simula (100% solo lectura, basado en condiciones reales sin IDs fijos)
        /// los servicios historicos vencidos elegibles para cierre logico (GTESTADOPROCESO.idEstadoProc = 1)
        /// y el conteo de credenciales huerfanas (sin leer ni exponer contrasenas).
        /// </summary>
        public static ResumenMantenimiento2027 SimularMantenimientoServiciosVencidos(SqlConnection cn, SqlTransaction tx)
        {
            var m = new ResumenMantenimiento2027();
            using (var cmd = new SqlCommand(@"
                ;WITH Base AS (
                    SELECT S.sec, S.idServicio,
                           CASE WHEN EXISTS (SELECT 1 FROM dbo.CobranzaDocumento d WHERE d.IdOrigen = S.sec AND d.Activo = 1)
                                  OR EXISTS (SELECT 1 FROM dbo.CobranzaPago p WHERE p.IdDocumentoCartera IN (SELECT d2.IdDocumentoCartera FROM dbo.CobranzaDocumento d2 WHERE d2.IdOrigen = S.sec))
                                  OR EXISTS (SELECT 1 FROM dbo.GTFLUJOESTADO f WHERE f.idServicioFlujo = S.sec AND f.estado = 'PENDIENTE' AND ISNULL(f.atendido, 0) = 0)
                                THEN 1 ELSE 0 END AS TieneDepActiva,
                           CASE WHEN S.idServicio IN (60,61,68,69) OR S.sec = 4392 THEN 1 ELSE 0 END AS EsProtegido,
                           CASE WHEN EXISTS (SELECT 1 FROM dbo.CobranzaDocumento dm WHERE dm.IdOrigen = S.sec AND dm.OrigenDocumento = 'MIGRACION_2027_EXCEL') THEN 1 ELSE 0 END AS EsMigrado340
                    FROM dbo.GTCLIENTESSERVICIOS S
                    INNER JOIN dbo.CLIENTES C ON C.codCliente = S.idCliente
                    WHERE ISNULL(S.ESTADO, '') <> 'ELIMINADO'
                      AND ISNULL(S.estadoEliminado, 'NO') <> 'SI'
                      AND ISNULL(S.estadoProceso, 0) <> 1
                      AND (UPPER(ISNULL(S.estadoAprobado, '')) = 'APROBADO' OR UPPER(ISNULL(S.estadoAprobado, '')) LIKE 'PENDIENTE%')
                      AND S.FechaEntrega IS NOT NULL
                      AND CAST(S.FechaEntrega AS date) < CONVERT(date, GETDATE())
                )
                SELECT
                    COUNT(*) AS Actuales,
                    SUM(EsProtegido) AS Protegidos,
                    SUM(CASE WHEN EsProtegido = 0 AND EsMigrado340 = 0 AND TieneDepActiva = 1 THEN 1 ELSE 0 END) AS ConDeps,
                    SUM(CASE WHEN EsProtegido = 0 AND EsMigrado340 = 0 AND TieneDepActiva = 0 THEN 1 ELSE 0 END) AS Candidatos,
                    (SELECT COUNT(*) FROM dbo.CLIENTEPASSWORD p WHERE NOT EXISTS (SELECT 1 FROM dbo.CLIENTES c WHERE c.codCliente = p.idCliente)) AS CredHuerfanas,
                    (SELECT COUNT(*) FROM dbo.CobranzaDocumento dm WHERE dm.OrigenDocumento = 'MIGRACION_2027_EXCEL') AS Migrados340,
                    (SELECT COUNT(*) FROM dbo.CobranzaDocumento di WHERE ISNULL(di.OrigenDocumento,'') <> 'MIGRACION_2027_EXCEL' AND di.Activo = 0) AS DocsInact,
                    (SELECT COUNT(*) FROM dbo.CobranzaDocumento da WHERE ISNULL(da.OrigenDocumento,'') <> 'MIGRACION_2027_EXCEL' AND da.Activo = 1) AS DocsPrevAct,
                    (SELECT COUNT(*) FROM dbo.CobranzaPago pp WHERE ISNULL(pp.MetodoPago,'') <> 'MIGRACION_2027') AS PagosPrev,
                    (SELECT COUNT(*) FROM dbo.ABONOS) AS Abonos,
                    (SELECT COUNT(*) FROM dbo.GTPAGOSERVICIOS) AS GTPago,
                    (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS s2
                      WHERE s2.idServicio NOT IN (60,61,68,69) AND s2.sec <> 4392
                        AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento d3 WHERE d3.IdOrigen = s2.sec AND d3.OrigenDocumento = 'MIGRACION_2027_EXCEL')
                        AND NOT (s2.FechaEntrega IS NOT NULL AND CAST(s2.FechaEntrega AS date) < CONVERT(date, GETDATE())
                                 AND ISNULL(s2.ESTADO,'') <> 'ELIMINADO' AND ISNULL(s2.estadoEliminado,'NO') <> 'SI' AND ISNULL(s2.estadoProceso,0) <> 1)) AS PreviosNoVenc,
                    (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS s4
                      WHERE s4.idServicio NOT IN (60,61,68,69) AND s4.sec <> 4392
                        AND ISNULL(s4.estado,'') <> 'ELIMINADO'
                        AND ISNULL(s4.estadoEliminado,'NO') <> 'SI'
                        AND ISNULL(s4.estadoProceso,0) <> 1
                        AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento d4 WHERE d4.IdOrigen = s4.sec AND d4.OrigenDocumento = 'MIGRACION_2027_EXCEL')
                        AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento d5 WHERE d5.IdOrigen = s4.sec AND d5.Activo = 1)
                        AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaPago p5 WHERE p5.IdDocumentoCartera IN (SELECT d6.IdDocumentoCartera FROM dbo.CobranzaDocumento d6 WHERE d6.IdOrigen = s4.sec))
                        AND NOT EXISTS (SELECT 1 FROM dbo.GTFLUJOESTADO f5 WHERE f5.idServicioFlujo = s4.sec AND f5.estado = 'PENDIENTE' AND ISNULL(f5.atendido,0) = 0)
                        AND NOT (s4.FechaEntrega IS NOT NULL AND CAST(s4.FechaEntrega AS date) < CONVERT(date, GETDATE()))) AS NoVencSinDeps,
                    (SELECT COUNT(*) FROM dbo.GTFLUJOESTADO fp
                      INNER JOIN dbo.GTCLIENTESSERVICIOS sp ON sp.sec = fp.idServicioFlujo
                      WHERE fp.estado = 'PENDIENTE' AND ISNULL(fp.atendido, 0) = 0
                        AND sp.idServicio NOT IN (60,61,68,69) AND sp.sec <> 4392
                        AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento dm2 WHERE dm2.IdOrigen = sp.sec AND dm2.OrigenDocumento = 'MIGRACION_2027_EXCEL')) AS FlujosPendNoProt,
                    (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS sb
                      WHERE sb.idServicio NOT IN (60,61,68,69) AND sb.sec <> 4392
                        AND (EXISTS (SELECT 1 FROM dbo.SC_RenovacionSerie sr WHERE sr.VentaOriginalId = sb.sec)
                             OR EXISTS (SELECT 1 FROM dbo.BajaServicioSolicitud bs WHERE bs.VentaId = sb.sec)
                             OR EXISTS (SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES od WHERE od.VentaId = sb.sec)
                             OR EXISTS (SELECT 1 FROM dbo.ComercialSolicitudCobranza cs WHERE cs.VentaId = sb.sec)
                             OR EXISTS (SELECT 1 FROM dbo.GTANEXOPATRIMONIALDETALLE ap WHERE ap.IdClienteServicio = sb.sec))) AS BloqsFk,
                    (SELECT COUNT(*) FROM dbo.GTFLUJOESTADO fh
                      WHERE fh.estado = 'PENDIENTE' AND ISNULL(fh.atendido, 0) = 0
                        AND NOT EXISTS (SELECT 1 FROM dbo.GTCLIENTESSERVICIOS sh WHERE sh.sec = fh.idServicioFlujo)) AS FlujosHuerfPend,
                    (SELECT COUNT(*) FROM dbo.GTFLUJOESTADO fh2
                      WHERE NOT EXISTS (SELECT 1 FROM dbo.GTCLIENTESSERVICIOS sh2 WHERE sh2.sec = fh2.idServicioFlujo)) AS FlujosHuerfTot,
                    (SELECT COUNT(*) FROM dbo.CobranzaDocumento dnp
                      WHERE dnp.Activo = 1 AND ISNULL(dnp.OrigenDocumento, '') <> 'MIGRACION_2027_EXCEL'
                        AND NOT EXISTS (SELECT 1 FROM dbo.GTCLIENTESSERVICIOS spn WHERE spn.sec = dnp.IdOrigen AND (spn.idServicio IN (60,61,68,69) OR spn.sec = 4392))) AS DocsPrevActNoProt,
                    (SELECT COUNT(*) FROM dbo.CobranzaPago ppn
                      WHERE ISNULL(ppn.MetodoPago, '') <> 'MIGRACION_2027'
                        AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento dpn
                                        INNER JOIN dbo.GTCLIENTESSERVICIOS spn2 ON spn2.sec = dpn.IdOrigen
                                        WHERE dpn.IdDocumentoCartera = ppn.IdDocumentoCartera
                                          AND (spn2.idServicio IN (60,61,68,69) OR spn2.sec = 4392))) AS PagosPruebaNoProt,
                    (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS scp
                      WHERE scp.idServicio NOT IN (60,61,68,69) AND scp.sec <> 4392
                        AND ISNULL(scp.estado, '') <> 'ELIMINADO'
                        AND ISNULL(scp.estadoEliminado, 'NO') <> 'SI'
                        AND ISNULL(scp.estadoProceso, 0) <> 1
                        AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento dm3 WHERE dm3.IdOrigen = scp.sec AND dm3.OrigenDocumento = 'MIGRACION_2027_EXCEL')
                        AND EXISTS (SELECT 1 FROM dbo.CobranzaPago pcp
                                    INNER JOIN dbo.CobranzaDocumento dcp ON dcp.IdDocumentoCartera = pcp.IdDocumentoCartera
                                    WHERE dcp.IdOrigen = scp.sec AND ISNULL(pcp.MetodoPago, '') <> 'MIGRACION_2027')) AS ServConPagoNoProt,
                    (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS srfa
                      WHERE srfa.idServicio NOT IN (60,61,68,69) AND srfa.sec <> 4392
                        AND ISNULL(srfa.estado, '') <> 'ELIMINADO'
                        AND ISNULL(srfa.estadoEliminado, 'NO') <> 'SI'
                        AND ISNULL(srfa.estadoProceso, 0) <> 1
                        AND srfa.FechaEntrega IS NOT NULL
                        AND CAST(srfa.FechaEntrega AS date) < CONVERT(date, GETDATE())
                        AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento dm4 WHERE dm4.IdOrigen = srfa.sec AND dm4.OrigenDocumento = 'MIGRACION_2027_EXCEL')
                        AND NOT (UPPER(ISNULL(srfa.estadoAprobado, '')) = 'APROBADO' OR UPPER(ISNULL(srfa.estadoAprobado, '')) LIKE 'PENDIENTE%')) AS ResidualFueraAprob,
                    (SELECT COUNT(*) FROM dbo.Tarea tp
                      WHERE tp.tar_secuencial IN (24, 25, 35)
                        AND ISNULL(tp.tar_asunto, '') NOT LIKE N'Llamada Renta:%') AS TareasPrueba
                FROM Base;", cn, tx))
            using (var rd = cmd.ExecuteReader())
            {
                if (rd.Read())
                {
                    m.CasosVencidosActuales = rd.IsDBNull(0) ? 0 : rd.GetInt32(0);
                    m.ServiciosVencidosProtegidos = rd.IsDBNull(1) ? 0 : rd.GetInt32(1);
                    m.ServiciosVencidosConDependencias = rd.IsDBNull(2) ? 0 : rd.GetInt32(2);
                    m.ServiciosVencidosCandidatosCierreLogico = rd.IsDBNull(3) ? 0 : rd.GetInt32(3);
                    m.CredencialesHuerfanasCount = rd.IsDBNull(4) ? 0 : rd.GetInt32(4);
                    m.Migrados340Count = rd.IsDBNull(5) ? 0 : rd.GetInt32(5);
                    m.DocsInactivosHistoricosCount = rd.IsDBNull(6) ? 0 : rd.GetInt32(6);
                    m.DocsActivosPreviosCount = rd.IsDBNull(7) ? 0 : rd.GetInt32(7);
                    m.PagosHistoricosPreviosCount = rd.IsDBNull(8) ? 0 : rd.GetInt32(8);
                    m.AbonosProtegidosCount = rd.IsDBNull(9) ? 0 : rd.GetInt32(9);
                    m.GTPagoServiciosProtegidosCount = rd.IsDBNull(10) ? 0 : rd.GetInt32(10);
                    m.ServiciosPreviosNoVencidosNoProtegidos = rd.IsDBNull(11) ? 0 : rd.GetInt32(11);
                    m.ServiciosNoVencidosSinDepsCandidatos = rd.IsDBNull(12) ? 0 : rd.GetInt32(12);
                    m.FlujosPendientesNoProtegidosCount = rd.IsDBNull(13) ? 0 : rd.GetInt32(13);
                    m.BloqueadoresFkServiciosCount = rd.IsDBNull(14) ? 0 : rd.GetInt32(14);
                    m.FlujosHuerfanosPendientesCount = rd.IsDBNull(15) ? 0 : rd.GetInt32(15);
                    m.FlujosHuerfanosTotalCount = rd.IsDBNull(16) ? 0 : rd.GetInt32(16);
                    m.DocsPreviosActivosNoProtegidosCount = rd.IsDBNull(17) ? 0 : rd.GetInt32(17);
                    m.PagosPruebaNoProtegidosCount = rd.IsDBNull(18) ? 0 : rd.GetInt32(18);
                    m.ServiciosConPagoNoProtegidosCount = rd.IsDBNull(19) ? 0 : rd.GetInt32(19);
                    m.ServiciosResidualesFueraAprobCount = rd.IsDBNull(20) ? 0 : rd.GetInt32(20);
                    m.TareasPruebaCount = rd.IsDBNull(21) ? 0 : rd.GetInt32(21);
                }
            }
            return m;
        }

        /// <summary>
        /// Regla reutilizable de cierre logico (GTESTADOPROCESO.idEstadoProc = 1 = FINALIZADO)
        /// para servicios historicos vencidos sin dependencias activas ni protecciones.
        /// Deshabilitada por defecto: exige autorizacion expresa separada.
        /// </summary>
        public static int AplicarCierreLogicoServiciosVencidos(
            SqlConnection cn,
            SqlTransaction tx,
            bool habilitarEjecucionHistorica,
            int? idLote)
        {
            if (!habilitarEjecucionHistorica)
                throw new InvalidOperationException("Cierre logico historico bloqueado: requiere autorizacion expresa independiente.");

            using (var cmd = new SqlCommand(@"
                UPDATE S
                SET S.estadoProceso = 1
                FROM dbo.GTCLIENTESSERVICIOS S
                INNER JOIN dbo.CLIENTES C ON C.codCliente = S.idCliente
                INNER JOIN dbo.GTESTADOPROCESO EP ON EP.idEstadoProc = 1
                WHERE ISNULL(S.ESTADO, '') <> 'ELIMINADO'
                  AND ISNULL(S.estadoEliminado, 'NO') <> 'SI'
                  AND ISNULL(S.estadoProceso, 0) <> 1
                  AND (UPPER(ISNULL(S.estadoAprobado, '')) = 'APROBADO' OR UPPER(ISNULL(S.estadoAprobado, '')) LIKE 'PENDIENTE%')
                  AND S.FechaEntrega IS NOT NULL
                  AND CAST(S.FechaEntrega AS date) < CONVERT(date, GETDATE())
                  AND S.idServicio NOT IN (60,61,68,69)
                  AND S.sec <> 4392
                  AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento dm WHERE dm.IdOrigen = S.sec AND dm.OrigenDocumento = 'MIGRACION_2027_EXCEL')
                  AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento d WHERE d.IdOrigen = S.sec AND d.Activo = 1)
                  AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaPago p WHERE p.IdDocumentoCartera IN (SELECT d2.IdDocumentoCartera FROM dbo.CobranzaDocumento d2 WHERE d2.IdOrigen = S.sec))
                  AND NOT EXISTS (SELECT 1 FROM dbo.GTFLUJOESTADO f WHERE f.idServicioFlujo = S.sec AND f.estado = 'PENDIENTE' AND ISNULL(f.atendido, 0) = 0);", cn, tx))
            {
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Cierre logico (GTESTADOPROCESO.idEstadoProc = 1 = FINALIZADO) para servicios previos
        /// abiertos sin fecha o con fecha futura que no tienen docs activos, pagos, flujos pendientes
        /// ni protecciones (Etapa 3.57: 40 casos identificados).
        /// </summary>
        public static int AplicarCierreLogicoServiciosNoVencidosSinDeps(
            SqlConnection cn,
            SqlTransaction tx,
            bool habilitarEjecucionHistorica,
            int? idLote)
        {
            if (!habilitarEjecucionHistorica)
                throw new InvalidOperationException("Cierre logico historico bloqueado: requiere autorizacion expresa independiente.");

            using (var cmd = new SqlCommand(@"
                UPDATE S
                SET S.estadoProceso = 1
                FROM dbo.GTCLIENTESSERVICIOS S
                INNER JOIN dbo.GTESTADOPROCESO EP ON EP.idEstadoProc = 1
                WHERE S.idServicio NOT IN (60,61,68,69)
                  AND S.sec <> 4392
                  AND ISNULL(S.estado, '') <> 'ELIMINADO'
                  AND ISNULL(S.estadoEliminado, 'NO') <> 'SI'
                  AND ISNULL(S.estadoProceso, 0) <> 1
                  AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento dm WHERE dm.IdOrigen = S.sec AND dm.OrigenDocumento = 'MIGRACION_2027_EXCEL')
                  AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento d WHERE d.IdOrigen = S.sec AND d.Activo = 1)
                  AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaPago p WHERE p.IdDocumentoCartera IN (SELECT d2.IdDocumentoCartera FROM dbo.CobranzaDocumento d2 WHERE d2.IdOrigen = S.sec))
                  AND NOT EXISTS (SELECT 1 FROM dbo.GTFLUJOESTADO f WHERE f.idServicioFlujo = S.sec AND f.estado = 'PENDIENTE' AND ISNULL(f.atendido, 0) = 0)
                  AND NOT (S.FechaEntrega IS NOT NULL AND CAST(S.FechaEntrega AS date) < CONVERT(date, GETDATE()));", cn, tx))
            {
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Retiro coordinado y compatible con FKs del universo operativo de prueba (Etapa 3.59):
        /// 1) Elimina GTFLUJOESTADO huerfanos (sin GTCLIENTESSERVICIOS padre; 0 FKs entrantes).
        /// 2) Cierra flujos pendientes no protegidos (estado='PROCESADO', atendido=1).
        /// 3) Elimina CobranzaPago de prueba no protegidos (0 FKs entrantes; incluye caso A sec=3311/pago=51).
        /// 4) Inactiva CobranzaDocumento previos activos no protegidos (Activo=0; protege GTLiquidacionDevolucionDetalleDeuda).
        /// 5) Elimina CLIENTEPASSWORD huerfanas sin cliente valido (0 FKs entrantes; nunca expone valores).
        /// 6) Opcionalmente reinicia lotes MIGRACION_2027_EXCEL sin FKs externas cuando incluirReinicioMigracionExcel=true.
        /// 7) Cierra logicamente GTCLIENTESSERVICIOS previos no protegidos (estadoProceso=1), incluido caso A tras paso 3.
        /// Bloqueado por defecto hasta autorizacion expresa.
        /// </summary>
        public static int AplicarRetiroUniversoOperativoPrueba(
            SqlConnection cn,
            SqlTransaction tx,
            bool habilitarRetiroPruebaAutorizado,
            int? idLote)
        {
            return AplicarRetiroUniversoOperativoPruebaDetallado(cn, tx, habilitarRetiroPruebaAutorizado, idLote, false).TotalAfectados;
        }

        public static ResultadoRetiroOperativo2027 AplicarRetiroUniversoOperativoPruebaDetallado(
            SqlConnection cn,
            SqlTransaction tx,
            bool habilitarRetiroPruebaAutorizado,
            int? idLote,
            bool incluirReinicioMigracionExcel)
        {
            if (!habilitarRetiroPruebaAutorizado)
                throw new InvalidOperationException("Retiro del universo operativo de prueba bloqueado: requiere autorizacion expresa.");

            var det = new ResultadoRetiroOperativo2027();

            // 1. Caso B: eliminar GTFLUJOESTADO huerfanos sin servicio padre (0 FKs entrantes).
            using (var cmdFh = new SqlCommand(@"
                DELETE F
                FROM dbo.GTFLUJOESTADO F
                WHERE NOT EXISTS (SELECT 1 FROM dbo.GTCLIENTESSERVICIOS S WHERE S.sec = F.idServicioFlujo);", cn, tx))
            {
                det.FlujosHuerfanosEliminados = cmdFh.ExecuteNonQuery();
            }

            // 2. Cerrar flujos pendientes no protegidos (excluye 60/61/68/69, sec=4392 y MIGRACION_2027_EXCEL).
            using (var cmdF = new SqlCommand(@"
                UPDATE F
                SET F.estado = 'PROCESADO', F.atendido = 1
                FROM dbo.GTFLUJOESTADO F
                INNER JOIN dbo.GTCLIENTESSERVICIOS S ON S.sec = F.idServicioFlujo
                WHERE F.estado = 'PENDIENTE' AND ISNULL(F.atendido, 0) = 0
                  AND S.idServicio NOT IN (60,61,68,69) AND S.sec <> 4392
                  AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento dm WHERE dm.IdOrigen = S.sec AND dm.OrigenDocumento = 'MIGRACION_2027_EXCEL');", cn, tx))
            {
                det.FlujosPendientesCerrados = cmdF.ExecuteNonQuery();
            }

            // 3. Caso A + pagos de prueba: eliminar CobranzaPago no protegidos previos (0 FKs entrantes).
            //    Respeta servicios protegidos (60/61/68/69, sec=4392), pagos MIGRACION_2027, ABONOS y GTPAGOSERVICIOS.
            using (var cmdPp = new SqlCommand(@"
                DELETE P
                FROM dbo.CobranzaPago P
                WHERE ISNULL(P.MetodoPago, '') <> 'MIGRACION_2027'
                  AND NOT EXISTS (
                      SELECT 1
                      FROM dbo.CobranzaDocumento D
                      INNER JOIN dbo.GTCLIENTESSERVICIOS SP ON SP.sec = D.IdOrigen
                      WHERE D.IdDocumentoCartera = P.IdDocumentoCartera
                        AND (SP.idServicio IN (60,61,68,69) OR SP.sec = 4392)
                  );", cn, tx))
            {
                det.PagosPruebaEliminados = cmdPp.ExecuteNonQuery();
            }

            // 4. Inactivar CobranzaDocumento previos activos no protegidos (FK-safe para GTLiquidacionDevolucionDetalleDeuda).
            using (var cmdD = new SqlCommand(@"
                UPDATE D
                SET D.Activo = 0
                FROM dbo.CobranzaDocumento D
                WHERE D.Activo = 1
                  AND ISNULL(D.OrigenDocumento, '') <> 'MIGRACION_2027_EXCEL'
                  AND NOT EXISTS (SELECT 1 FROM dbo.GTCLIENTESSERVICIOS SP WHERE SP.sec = D.IdOrigen AND (SP.idServicio IN (60,61,68,69) OR SP.sec = 4392));", cn, tx))
            {
                det.DocsPruebaInactivados = cmdD.ExecuteNonQuery();
            }

            // 5. Caso C: eliminar credenciales huerfanas sin cliente valido en CLIENTES (0 FKs entrantes; nunca expone valores).
            using (var cmdCh = new SqlCommand(@"
                DELETE P
                FROM dbo.CLIENTEPASSWORD P
                WHERE NOT EXISTS (SELECT 1 FROM dbo.CLIENTES C WHERE C.codCliente = P.idCliente);", cn, tx))
            {
                det.CredencialesHuerfanasEliminadas = cmdCh.ExecuteNonQuery();
            }

            // 6. Reinicio opcional de lotes previos MIGRACION_2027_EXCEL sin FKs externas (solo bajo bandera expresa).
            if (incluirReinicioMigracionExcel)
            {
                var secs340 = new List<int>();
                using (var cmdSecs = new SqlCommand(@"
                    SELECT DISTINCT D.IdOrigen
                    FROM dbo.CobranzaDocumento D
                    INNER JOIN dbo.GTCLIENTESSERVICIOS S ON S.sec = D.IdOrigen
                    WHERE D.OrigenDocumento = 'MIGRACION_2027_EXCEL'
                      AND S.idServicio NOT IN (60,61,68,69) AND S.sec <> 4392
                      AND NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionSerie x WHERE x.VentaOriginalId = S.sec)
                      AND NOT EXISTS (SELECT 1 FROM dbo.SC_Renovacion x WHERE x.VentaNuevaId = S.sec)
                      AND NOT EXISTS (SELECT 1 FROM dbo.BajaServicioSolicitud x WHERE x.VentaId = S.sec)
                      AND NOT EXISTS (SELECT 1 FROM dbo.ComercialSolicitudCobranza x WHERE x.VentaId = S.sec)
                      AND NOT EXISTS (SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES x WHERE x.VentaId = S.sec)
                      AND NOT EXISTS (SELECT 1 FROM dbo.GTANEXOPATRIMONIALDETALLE x WHERE x.IdClienteServicio = S.sec)
                      AND NOT EXISTS (SELECT 1 FROM dbo.GTPROYECCIONGASTOS x WHERE x.IdClienteServicio = S.sec)
                      AND NOT EXISTS (SELECT 1 FROM dbo.GTLiquidacionDevolucion x WHERE x.VentaId = S.sec)
                      AND NOT EXISTS (SELECT 1 FROM dbo.GTLiquidacionDevolucionDetalleDeuda x WHERE x.IdDocumentoCartera = D.IdDocumentoCartera)
                      AND NOT EXISTS (SELECT 1 FROM dbo.NominaPeriodo x WHERE x.IdClienteServicio = S.sec)
                      AND NOT EXISTS (SELECT 1 FROM dbo.GTCLIENTESSERVICIOS x WHERE x.CotizacionOrigenId = S.sec)
                      AND NOT EXISTS (SELECT 1 FROM dbo.GTFLUJOESTADO x WHERE x.idServicioFlujo = S.sec);", cn, tx))
                using (var rd = cmdSecs.ExecuteReader())
                {
                    while (rd.Read()) secs340.Add(rd.GetInt32(0));
                }

                if (secs340.Count > 0)
                {
                    using (var cmdDelP = new SqlCommand(@"
                        DELETE P FROM dbo.CobranzaPago P
                        INNER JOIN dbo.CobranzaDocumento D ON D.IdDocumentoCartera = P.IdDocumentoCartera
                        WHERE D.OrigenDocumento = 'MIGRACION_2027_EXCEL' AND P.MetodoPago = 'MIGRACION_2027';", cn, tx))
                        det.RegistrosEtapa340Reiniciados += cmdDelP.ExecuteNonQuery();

                    using (var cmdDelD = new SqlCommand(@"
                        DELETE D FROM dbo.CobranzaDocumento D
                        WHERE D.OrigenDocumento = 'MIGRACION_2027_EXCEL'
                          AND NOT EXISTS (SELECT 1 FROM dbo.GTLiquidacionDevolucionDetalleDeuda x WHERE x.IdDocumentoCartera = D.IdDocumentoCartera);", cn, tx))
                        det.RegistrosEtapa340Reiniciados += cmdDelD.ExecuteNonQuery();

                    using (var cmdDelS = new SqlCommand(@"
                        DELETE S FROM dbo.GTCLIENTESSERVICIOS S
                        WHERE S.sec IN (" + string.Join(",", secs340) + @")
                          AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento D WHERE D.IdOrigen = S.sec);", cn, tx))
                        det.RegistrosEtapa340Reiniciados += cmdDelS.ExecuteNonQuery();
                }
            }

            // 7. Cierre logico de GTCLIENTESSERVICIOS previos no protegidos (incluye caso A sec=3311 tras paso 3
            //    y los 5 servicios vencidos fuera de estadoAprobado APROBADO/PENDIENTE% detectados en Etapa 3.60).
            det.ServiciosCerradosLogicamente =
                AplicarCierreLogicoServiciosVencidos(cn, tx, true, idLote)
                + AplicarCierreLogicoServiciosNoVencidosSinDeps(cn, tx, true, idLote);

            using (var cmdRes = new SqlCommand(@"
                UPDATE S
                SET S.estadoProceso = 1
                FROM dbo.GTCLIENTESSERVICIOS S
                INNER JOIN dbo.GTESTADOPROCESO EP ON EP.idEstadoProc = 1
                WHERE S.idServicio NOT IN (60,61,68,69)
                  AND S.sec <> 4392
                  AND ISNULL(S.estado, '') <> 'ELIMINADO'
                  AND ISNULL(S.estadoEliminado, 'NO') <> 'SI'
                  AND ISNULL(S.estadoProceso, 0) <> 1
                  AND S.FechaEntrega IS NOT NULL
                  AND CAST(S.FechaEntrega AS date) < CONVERT(date, GETDATE())
                  AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento dm WHERE dm.IdOrigen = S.sec AND dm.OrigenDocumento = 'MIGRACION_2027_EXCEL')
                  AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento d WHERE d.IdOrigen = S.sec AND d.Activo = 1)
                  AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaPago p WHERE p.IdDocumentoCartera IN (SELECT d2.IdDocumentoCartera FROM dbo.CobranzaDocumento d2 WHERE d2.IdOrigen = S.sec))
                  AND NOT EXISTS (SELECT 1 FROM dbo.GTFLUJOESTADO f WHERE f.idServicioFlujo = S.sec AND f.estado = 'PENDIENTE' AND ISNULL(f.atendido, 0) = 0)
                  AND NOT (UPPER(ISNULL(S.estadoAprobado, '')) = 'APROBADO' OR UPPER(ISNULL(S.estadoAprobado, '')) LIKE 'PENDIENTE%');", cn, tx))
            {
                det.ServiciosCerradosLogicamente += cmdRes.ExecuteNonQuery();
            }

            // 8. Etapa 3.62: retirar tareas literales de prueba (tar=24, 25, 35) y su vinculo FK exacto
            //    Xperticia360InteraccionTarea.Id=1 (sin tocar tar=33/34 RENTA_SALDO_FAVOR).
            using (var cmdDelX360 = new SqlCommand(@"
                DELETE FROM dbo.Xperticia360InteraccionTarea
                WHERE Id = 1 AND TareaId = 35
                  AND EXISTS (SELECT 1 FROM dbo.Tarea T WHERE T.tar_secuencial = 35 AND T.tar_asunto = N'prueba documento en ventas');", cn, tx))
            {
                det.TareasPruebaEliminadas += cmdDelX360.ExecuteNonQuery();
            }
            using (var cmdDelTar = new SqlCommand(@"
                DELETE FROM dbo.Tarea
                WHERE tar_secuencial IN (24, 25, 35)
                  AND ISNULL(tar_asunto, '') NOT LIKE N'Llamada Renta:%'
                  AND NOT EXISTS (SELECT 1 FROM dbo.Xperticia360InteraccionTarea X WHERE X.TareaId = tar_secuencial);", cn, tx))
            {
                det.TareasPruebaEliminadas += cmdDelTar.ExecuteNonQuery();
            }

            return det;
        }

        public static bool TablasControlLotesDisponibles(SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand(
                "SELECT CASE WHEN OBJECT_ID(N'dbo.MigracionExcelLote', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.MigracionExcelRegistro', N'U') IS NOT NULL THEN 1 ELSE 0 END;",
                cn, tx))
            {
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        private static int CrearCabeceraLote(
            SqlConnection cn,
            SqlTransaction tx,
            string sha256,
            string nombreArchivo,
            string servidor,
            string baseDatos,
            int usuarioId)
        {
            string sha = (sha256 ?? string.Empty).Trim().ToLowerInvariant();
            if (sha.Length != 64) sha = new string('0', 64);
            string nom = string.IsNullOrWhiteSpace(nombreArchivo) ? "excel_migracion.xlsm" : nombreArchivo.Trim();
            if (nom.Length > 200) nom = nom.Substring(0, 200);

            using (var cmd = new SqlCommand(@"
                INSERT INTO dbo.MigracionExcelLote (Sha256Archivo, NombreArchivo, ServidorDestino, BaseDatosDestino, UsuarioId, EstadoLote)
                VALUES (@sha, @nom, @srv, @bd, @usr, 'CONFIRMADO');
                SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
            {
                cmd.Parameters.Add("@sha", SqlDbType.Char, 64).Value = sha;
                cmd.Parameters.Add("@nom", SqlDbType.NVarChar, 200).Value = nom;
                cmd.Parameters.Add("@srv", SqlDbType.NVarChar, 128).Value = servidor ?? string.Empty;
                cmd.Parameters.Add("@bd", SqlDbType.NVarChar, 128).Value = baseDatos ?? string.Empty;
                cmd.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static void RegistrarPropiedadEnLedger(
            SqlConnection cn,
            SqlTransaction tx,
            int idLote,
            string entidad,
            string claveNatural,
            int idRegistroCrm,
            string estadoPropiedad)
        {
            string clave = (claveNatural ?? string.Empty).Trim();
            if (clave.Length > 150) clave = clave.Substring(0, 150);

            using (var cmd = new SqlCommand(@"
                IF EXISTS (SELECT 1 FROM dbo.MigracionExcelRegistro WITH (UPDLOCK, HOLDLOCK) WHERE Entidad = @ent AND IdRegistroCrm = @idCrm)
                    UPDATE dbo.MigracionExcelRegistro
                    SET IdLoteUltimo = @lote, ClaveNatural = @clave, EstadoPropiedad = @est, FechaActualizacionUtc = SYSUTCDATETIME()
                    WHERE Entidad = @ent AND IdRegistroCrm = @idCrm;
                ELSE
                    INSERT INTO dbo.MigracionExcelRegistro (IdLoteUltimo, Entidad, ClaveNatural, IdRegistroCrm, EstadoPropiedad)
                    VALUES (@lote, @ent, @clave, @idCrm, @est);", cn, tx))
            {
                cmd.Parameters.Add("@lote", SqlDbType.Int).Value = idLote;
                cmd.Parameters.Add("@ent", SqlDbType.VarChar, 40).Value = entidad;
                cmd.Parameters.Add("@clave", SqlDbType.NVarChar, 150).Value = clave;
                cmd.Parameters.Add("@idCrm", SqlDbType.Int).Value = idRegistroCrm;
                cmd.Parameters.Add("@est", SqlDbType.VarChar, 30).Value = estadoPropiedad;
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Verificacion automatica post-lote (solo lectura sobre la transaccion activa).
        /// Comprueba duplicados, campos de venta requeridos e integridad de sec=4392.
        /// </summary>
        public static bool VerificarPostLote(SqlConnection cn, SqlTransaction tx, out string resumen, int? protegidosEsperados = null, int? maxSecAntes = null, bool sec4392ExistiaAntes = false)
        {
            int dupDocs;
            int dupPagos;
            int malVendido;
            int protActuales;
            using (var cmd = new SqlCommand(@"
                SELECT
                    (SELECT COUNT(*) FROM (SELECT NumeroDocumento FROM dbo.CobranzaDocumento WHERE OrigenDocumento='MIGRACION_2027_EXCEL' GROUP BY NumeroDocumento HAVING COUNT(*)>1) d),
                    (SELECT COUNT(*) FROM (SELECT Referencia FROM dbo.CobranzaPago WHERE MetodoPago='MIGRACION_2027' GROUP BY Referencia HAVING COUNT(*)>1) p),
                    (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS v WHERE (@maxSec IS NULL OR v.sec > @maxSec) AND EXISTS (SELECT 1 FROM dbo.CobranzaDocumento d WHERE d.IdOrigen=v.sec AND d.OrigenDocumento='MIGRACION_2027_EXCEL') AND (v.vendido <> 1 OR v.vendido IS NULL OR v.lineaServicio IS NULL)),
                    (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS WHERE idServicio IN (60,61,68,69) OR (@chk4392 = 1 AND sec = 4392));", cn, tx))
            {
                cmd.Parameters.Add("@maxSec", SqlDbType.Int).Value = maxSecAntes.HasValue ? (object)maxSecAntes.Value : DBNull.Value;
                cmd.Parameters.Add("@chk4392", SqlDbType.Bit).Value = sec4392ExistiaAntes ? 1 : 0;
                using (var rd = cmd.ExecuteReader())
                {
                    rd.Read();
                    dupDocs = rd.GetInt32(0);
                    dupPagos = rd.GetInt32(1);
                    malVendido = rd.GetInt32(2);
                    protActuales = rd.GetInt32(3);
                }
            }

            bool protOk = protegidosEsperados.HasValue ? (protActuales == protegidosEsperados.Value) : (protActuales > 0);
            bool ok = (dupDocs == 0 && dupPagos == 0 && malVendido == 0 && protOk);
            resumen = string.Format(CultureInfo.InvariantCulture,
                "DupDocs={0}; DupPagos={1}; MalVendidoOLinea={2}; Protegidos={3}/{4}",
                dupDocs, dupPagos, malVendido, protActuales, protegidosEsperados.HasValue ? protegidosEsperados.Value.ToString(CultureInfo.InvariantCulture) : "N/D");
            return ok;
        }

        /// <summary>
        /// Sobrecarga retrocompatible del punto de entrada dinamico UI (sin cierre logico historico).
        /// </summary>
        public static ResultadoEjecucionEnsayo2027 EjecutarLoteHabilitadoDesdeUiConfirmada(
            ResumenSimulacionSelectiva2027 simulacion,
            string connectionString,
            int usuarioRegistroId,
            bool confirmacionExpresaUi,
            string tokenConfirmado)
        {
            return EjecutarLoteHabilitadoDesdeUiConfirmada(simulacion, connectionString, usuarioRegistroId, confirmacionExpresaUi, tokenConfirmado, null, null, false);
        }

        /// <summary>
        /// Sobrecarga retrocompatible con trazabilidad de lote (sin cierre logico historico).
        /// </summary>
        public static ResultadoEjecucionEnsayo2027 EjecutarLoteHabilitadoDesdeUiConfirmada(
            ResumenSimulacionSelectiva2027 simulacion,
            string connectionString,
            int usuarioRegistroId,
            bool confirmacionExpresaUi,
            string tokenConfirmado,
            string sha256Archivo,
            string nombreArchivo)
        {
            return EjecutarLoteHabilitadoDesdeUiConfirmada(simulacion, connectionString, usuarioRegistroId, confirmacionExpresaUi, tokenConfirmado, sha256Archivo, nombreArchivo, false);
        }

        /// <summary>
        /// Punto de entrada unificado definitivo para adminUsers.aspx:
        /// ejecuta en UNA sola transaccion ventas/documentos/pagos, credenciales J-M Fase 1,
        /// cierre logico de servicios vencidos sin dependencias (si el usuario confirmo el plan completo),
        /// registro en ledger y verificacion post-lote.
        /// </summary>
        public static ResultadoEjecucionEnsayo2027 EjecutarLoteHabilitadoDesdeUiConfirmada(
            ResumenSimulacionSelectiva2027 simulacion,
            string connectionString,
            int usuarioRegistroId,
            bool confirmacionExpresaUi,
            string tokenConfirmado,
            string sha256Archivo,
            string nombreArchivo,
            bool incluirMantenimientoAutorizado)
        {
            if (!confirmacionExpresaUi)
                throw new InvalidOperationException("Se requiere confirmacion expresa desde la interfaz antes de ejecutar.");
            if (string.IsNullOrWhiteSpace(tokenConfirmado))
                throw new InvalidOperationException("Token de confirmacion invalido o expirado.");
            return EjecutarLoteHabilitadoCore(simulacion, connectionString, usuarioRegistroId, confirmacionExpresaUi, false, sha256Archivo, nombreArchivo, incluirMantenimientoAutorizado);
        }

        private static ResultadoEjecucionEnsayo2027 EjecutarLoteHabilitadoCore(
            ResumenSimulacionSelectiva2027 simulacion,
            string connectionString,
            int usuarioRegistroId,
            bool confirmacionExpresaUi,
            bool exigirSoloEnsayo,
            string sha256Archivo = null,
            string nombreArchivo = null,
            bool incluirMantenimientoAutorizado = false)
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
                    ContextoDestinoMigracion2027 ctxDestino = exigirSoloEnsayo
                        ? new ContextoDestinoMigracion2027 { Servidor = simulacion.Servidor, BaseDatos = ValidarBaseDatosDestinoSegura(cn, tx) }
                        : ValidarDestinoCoincideConSimulacion(cn, tx, simulacion.Servidor, simulacion.BaseDatos);
                    resultado.BaseDatos = ctxDestino.BaseDatos;

                    int protegidosAntes;
                    int maxSecAntes;
                    bool sec4392ExistiaAntes;
                    using (var cmdProtPre = new SqlCommand(@"
                        SELECT
                            ISNULL(MAX(sec), 0),
                            SUM(CASE WHEN sec = 4392 THEN 1 ELSE 0 END),
                            SUM(CASE WHEN idServicio IN (60,61,68,69) OR sec = 4392 THEN 1 ELSE 0 END)
                        FROM dbo.GTCLIENTESSERVICIOS;", cn, tx))
                    using (var rdPre = cmdProtPre.ExecuteReader())
                    {
                        rdPre.Read();
                        maxSecAntes = rdPre.IsDBNull(0) ? 0 : rdPre.GetInt32(0);
                        sec4392ExistiaAntes = !rdPre.IsDBNull(1) && rdPre.GetInt32(1) > 0;
                        protegidosAntes = rdPre.IsDBNull(2) ? 0 : rdPre.GetInt32(2);
                    }

                    bool usarLedger = TablasControlLotesDisponibles(cn, tx);
                    resultado.ControlLotesActivo = usarLedger;
                    int idLote = 0;
                    if (usarLedger)
                    {
                        idLote = CrearCabeceraLote(cn, tx, sha256Archivo, nombreArchivo, ctxDestino.Servidor, ctxDestino.BaseDatos, usuarioRegistroId);
                        resultado.IdLote = idLote;
                    }

                    var docByProceso = new Dictionary<string, Tuple<int, int, decimal>>(StringComparer.OrdinalIgnoreCase);

                    // Etapa 3.64 (Paso 3a): actualizar ventas YA_NO_340 homologadas (49: 28 reconstr. + 18 act. + 2 fec. + 2026-553)
                    // y reconocer las 91 exactas ANTES del retiro operativo, marcando sus documentos como MIGRACION_2027_EXCEL
                    // para que el Paso 7 no cierre ventas validas del Excel. Nunca toca servicios protegidos ni sec=4392.
                    foreach (var vUpd in simulacion.Ventas.Where(x =>
                        x.Segmento == SegmentoVenta2027.YA_EXISTENTE_EN_CRM &&
                        x.SecCrmExistente.HasValue &&
                        x.IdServicioCrm.HasValue &&
                        x.IdClienteCrm.HasValue &&
                        (x.AccionReconstruccion == "ACTUALIZAR" || x.AccionReconstruccion == "YA_EXISTE_CORRECTAMENTE")))
                    {
                        int secEx = vUpd.SecCrmExistente.Value;
                        if (EsServicioProtegido(vUpd.IdServicioCrm.Value, secEx)) continue;

                        if (vUpd.AccionReconstruccion == "ACTUALIZAR")
                        {
                            using (var cmdUpdV = new SqlCommand(@"
                                UPDATE S
                                SET S.valor = @val, S.iva = 0, S.total = @tot, S.FechaVenta = ISNULL(@fVenta, S.FechaVenta),
                                    S.vendido = 1, S.lineaServicio = GS.linea
                                FROM dbo.GTCLIENTESSERVICIOS S
                                INNER JOIN dbo.GTSERVICIOS GS ON GS.idServicio = @idServ
                                WHERE S.sec = @sec AND S.idCliente = @idCli
                                  AND S.idServicio NOT IN (60,61,68,69) AND S.sec <> 4392;", cn, tx))
                            {
                                cmdUpdV.Parameters.Add("@val", SqlDbType.Decimal).Value = vUpd.TotalExcel;
                                cmdUpdV.Parameters["@val"].Precision = 18; cmdUpdV.Parameters["@val"].Scale = 2;
                                cmdUpdV.Parameters.Add("@tot", SqlDbType.Decimal).Value = vUpd.TotalExcel;
                                cmdUpdV.Parameters["@tot"].Precision = 18; cmdUpdV.Parameters["@tot"].Scale = 2;
                                cmdUpdV.Parameters.Add("@fVenta", SqlDbType.Date).Value = (object)vUpd.FechaVenta ?? DBNull.Value;
                                cmdUpdV.Parameters.Add("@idServ", SqlDbType.Int).Value = vUpd.IdServicioCrm.Value;
                                cmdUpdV.Parameters.Add("@sec", SqlDbType.Int).Value = secEx;
                                cmdUpdV.Parameters.Add("@idCli", SqlDbType.Int).Value = vUpd.IdClienteCrm.Value;
                                if (cmdUpdV.ExecuteNonQuery() > 0) resultado.VentasActualizadas++;
                            }
                        }

                        int docIdEx = 0;
                        using (var cmdFindD = new SqlCommand(@"
                            SELECT TOP 1 IdDocumentoCartera FROM dbo.CobranzaDocumento
                            WHERE IdOrigen = @sec ORDER BY Activo DESC, IdDocumentoCartera DESC;", cn, tx))
                        {
                            cmdFindD.Parameters.Add("@sec", SqlDbType.Int).Value = secEx;
                            object o = cmdFindD.ExecuteScalar();
                            if (o != null && o != DBNull.Value) docIdEx = Convert.ToInt32(o);
                        }

                        if (docIdEx > 0)
                        {
                            using (var cmdUpdDEx = new SqlCommand(@"
                                UPDATE dbo.CobranzaDocumento
                                SET OrigenDocumento = 'MIGRACION_2027_EXCEL', NumeroDocumento = @numDoc,
                                    MontoOriginal = @orig,
                                    SaldoPendiente = CASE WHEN @orig - ISNULL(MontoPagado, 0) < 0 THEN 0 ELSE @orig - ISNULL(MontoPagado, 0) END,
                                    Activo = 1, FechaActualizacion = GETDATE(), UsuarioActualizacion = @usr
                                WHERE IdDocumentoCartera = @idDoc AND IdCliente = @idCli;", cn, tx))
                            {
                                cmdUpdDEx.Parameters.Add("@numDoc", SqlDbType.NVarChar, 100).Value = vUpd.Proceso;
                                cmdUpdDEx.Parameters.Add("@orig", SqlDbType.Decimal).Value = vUpd.TotalExcel;
                                cmdUpdDEx.Parameters["@orig"].Precision = 18; cmdUpdDEx.Parameters["@orig"].Scale = 2;
                                cmdUpdDEx.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioRegistroId;
                                cmdUpdDEx.Parameters.Add("@idDoc", SqlDbType.Int).Value = docIdEx;
                                cmdUpdDEx.Parameters.Add("@idCli", SqlDbType.Int).Value = vUpd.IdClienteCrm.Value;
                                if (cmdUpdDEx.ExecuteNonQuery() > 0) resultado.DocsActualizados++;
                            }
                        }
                        else
                        {
                            using (var cmdInsDEx = new SqlCommand(@"
                                INSERT INTO dbo.CobranzaDocumento
                                    (IdCliente, OrigenDocumento, IdOrigen, NumeroDocumento, FechaEmision, MontoOriginal, MontoPagado, SaldoPendiente, EstadoCobranza, ObservacionGeneral, Activo, FechaRegistro, UsuarioRegistro)
                                VALUES
                                    (@idCli, 'MIGRACION_2027_EXCEL', @sec, @numDoc, @fEmi, @orig, 0, @orig, 'PENDIENTE', 'Reconciliacion YA_NO_340 desde BASE CLIENTES 2026.xlsm', 1, GETDATE(), @usr);
                                SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                            {
                                cmdInsDEx.Parameters.Add("@idCli", SqlDbType.Int).Value = vUpd.IdClienteCrm.Value;
                                cmdInsDEx.Parameters.Add("@sec", SqlDbType.Int).Value = secEx;
                                cmdInsDEx.Parameters.Add("@numDoc", SqlDbType.NVarChar, 100).Value = vUpd.Proceso;
                                cmdInsDEx.Parameters.Add("@fEmi", SqlDbType.Date).Value = (object)vUpd.FechaVenta ?? DBNull.Value;
                                cmdInsDEx.Parameters.Add("@orig", SqlDbType.Decimal).Value = vUpd.TotalExcel;
                                cmdInsDEx.Parameters["@orig"].Precision = 18; cmdInsDEx.Parameters["@orig"].Scale = 2;
                                cmdInsDEx.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioRegistroId;
                                docIdEx = Convert.ToInt32(cmdInsDEx.ExecuteScalar());
                                resultado.DocumentosInsertados++;
                            }
                        }

                        if (docIdEx > 0)
                        {
                            docByProceso[vUpd.Proceso] = Tuple.Create(docIdEx, vUpd.IdClienteCrm.Value, vUpd.TotalExcel);
                            if (usarLedger)
                            {
                                RegistrarPropiedadEnLedger(cn, tx, idLote, "GTCLIENTESSERVICIOS", vUpd.Proceso, secEx, "ACTIVO_FUENTE");
                                RegistrarPropiedadEnLedger(cn, tx, idLote, "CobranzaDocumento", vUpd.Proceso, docIdEx, "ACTIVO_FUENTE");
                                resultado.RegistrosPropiedadRegistrados += 2;
                            }
                        }
                        if (vUpd.AccionReconstruccion == "YA_EXISTE_CORRECTAMENTE")
                            resultado.VentasYaExactasReconocidas++;
                    }

                    // Etapa 3.59/3.62: ejecutar retiro coordinado del universo operativo de prueba dentro de la MISMA transaccion
                    // ANTES de insertar ventas nuevas, documentos, pagos y credenciales validas del Excel.
                    if (incluirMantenimientoAutorizado)
                    {
                        var retiro = AplicarRetiroUniversoOperativoPruebaDetallado(
                            cn, tx, true, usarLedger ? (int?)idLote : null, false);
                        resultado.FlujosHuerfanosEliminados = retiro.FlujosHuerfanosEliminados;
                        resultado.FlujosPendientesCerrados = retiro.FlujosPendientesCerrados;
                        resultado.PagosPruebaEliminados = retiro.PagosPruebaEliminados;
                        resultado.DocsPruebaInactivados = retiro.DocsPruebaInactivados;
                        resultado.CredencialesHuerfanasEliminadas = retiro.CredencialesHuerfanasEliminadas;
                        resultado.TareasPruebaEliminadas = retiro.TareasPruebaEliminadas;
                        resultado.RegistrosEtapa340Reiniciados = retiro.RegistrosEtapa340Reiniciados;
                        resultado.ServiciosCerradosLogicamente = retiro.ServiciosCerradosLogicamente;
                    }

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

                        using (var cmdChk = new SqlCommand(@"
                            SELECT COUNT(1)
                            FROM dbo.GTCLIENTESSERVICIOS
                            WHERE LTRIM(RTRIM(proceso)) = @p
                              AND idCliente = @idCli
                              AND ISNULL(estado, '') <> 'ELIMINADO'
                              AND ISNULL(estadoEliminado, 'NO') <> 'SI';", cn, tx))
                        {
                            cmdChk.Parameters.Add("@p", SqlDbType.VarChar, 50).Value = v.Proceso;
                            cmdChk.Parameters.Add("@idCli", SqlDbType.Int).Value = v.IdClienteCrm.Value;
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
                        if (usarLedger)
                        {
                            RegistrarPropiedadEnLedger(cn, tx, idLote, "GTCLIENTESSERVICIOS", v.Proceso, insertedSec, "ACTIVO_FUENTE");
                            RegistrarPropiedadEnLedger(cn, tx, idLote, "CobranzaDocumento", v.Proceso, insertedDocId, "ACTIVO_FUENTE");
                            resultado.RegistrosPropiedadRegistrados += 2;
                        }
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

                        string refPago = p.Proceso + "-" + p.ReferenciaFila;
                        using (var cmdDupP = new SqlCommand("SELECT COUNT(1) FROM dbo.CobranzaPago WHERE MetodoPago = 'MIGRACION_2027' AND Referencia = @ref;", cn, tx))
                        {
                            cmdDupP.Parameters.Add("@ref", SqlDbType.NVarChar, 120).Value = refPago;
                            if (Convert.ToInt32(cmdDupP.ExecuteScalar()) > 0) continue;
                        }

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
                            cmdInsP.Parameters.Add("@ref", SqlDbType.NVarChar, 120).Value = refPago;
                            cmdInsP.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioRegistroId;
                            cmdInsP.ExecuteNonQuery();
                        }
                        if (p.SegmentoVenta == SegmentoVenta2027.YA_EXISTENTE_EN_CRM)
                            resultado.PagosActualizados++;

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

                    // Credenciales J-M Fase 1 (solo altas deterministas patron A, ANSI, <=50, sin sobrescribir existentes).
                    foreach (var cred in simulacion.Credenciales)
                    {
                        if (cred.Clasificacion != ClasificacionCredencial2027.INSERTAR_FASE1 ||
                            !cred.IdClienteCrm.HasValue ||
                            string.IsNullOrEmpty(cred.NombreUsuario) ||
                            string.IsNullOrEmpty(cred.PasswordEnMemoria))
                        {
                            if (cred.Clasificacion == ClasificacionCredencial2027.OMITIR_IDENTICA ||
                                cred.Clasificacion == ClasificacionCredencial2027.CONFLICTO_DIFERENTE)
                                resultado.CredencialesOmitidasExistentes++;
                            else
                                resultado.CredencialesExcluidas++;
                            continue;
                        }

                        using (var cmdCred = new SqlCommand(@"
                            IF NOT EXISTS (
                                SELECT 1 FROM dbo.CLIENTEPASSWORD WITH (UPDLOCK, HOLDLOCK)
                                WHERE idCliente = @idCli AND UPPER(LTRIM(RTRIM(ISNULL(Institucion,'')))) = UPPER(@inst)
                            )
                            AND DATALENGTH(CONVERT(varchar(max), @usr)) <= 50
                            AND DATALENGTH(CONVERT(varchar(max), @pwd)) <= 50
                            AND CONVERT(varbinary(max), @usr) = CONVERT(varbinary(max), CONVERT(nvarchar(max), CONVERT(varchar(max), @usr)))
                            AND CONVERT(varbinary(max), @pwd) = CONVERT(varbinary(max), CONVERT(nvarchar(max), CONVERT(varchar(max), @pwd)))
                            BEGIN
                                INSERT INTO dbo.CLIENTEPASSWORD (idCliente, Institucion, NombreUsuario, [Password], adicional, DatosAdicionales)
                                VALUES (@idCli, @inst, CONVERT(varchar(50), @usr), CONVERT(varchar(50), @pwd), '', '');
                                SELECT CAST(SCOPE_IDENTITY() AS INT);
                            END
                            ELSE
                                SELECT 0;", cn, tx))
                        {
                            cmdCred.Parameters.Add("@idCli", SqlDbType.Int).Value = cred.IdClienteCrm.Value;
                            cmdCred.Parameters.Add("@inst", SqlDbType.VarChar, 150).Value = cred.Institucion;
                            cmdCred.Parameters.Add("@usr", SqlDbType.NVarChar, -1).Value = cred.NombreUsuario;
                            cmdCred.Parameters.Add("@pwd", SqlDbType.NVarChar, -1).Value = cred.PasswordEnMemoria;
                            int newCredSec = Convert.ToInt32(cmdCred.ExecuteScalar());
                            if (newCredSec > 0)
                            {
                                resultado.CredencialesInsertadas++;
                                if (usarLedger)
                                {
                                    // Solo clave logica idCliente|Institucion — NUNCA usuario ni contrasena.
                                    RegistrarPropiedadEnLedger(cn, tx, idLote, "CLIENTEPASSWORD",
                                        cred.IdClienteCrm.Value.ToString(CultureInfo.InvariantCulture) + "|" + cred.Institucion,
                                        newCredSec, "ACTIVO_FUENTE");
                                    resultado.RegistrosPropiedadRegistrados++;
                                }
                            }
                            else
                                resultado.CredencialesOmitidasExistentes++;
                        }
                    }

                    string resumenVerif;
                    bool verifOk = VerificarPostLote(cn, tx, out resumenVerif, protegidosAntes, maxSecAntes, sec4392ExistiaAntes);
                    resultado.VerificacionPostLoteOk = verifOk;
                    resultado.ResumenVerificacionPostLote = resumenVerif;
                    resultado.EstadoLote = verifOk ? "COMPLETADO" : "VERIFICACION_OBSERVADA";

                    if (usarLedger)
                    {
                        using (var cmdUpdLote = new SqlCommand(@"
                            UPDATE dbo.MigracionExcelLote
                            SET EstadoLote = @est, VentasInsertadas = @vi, DocumentosInsertados = @di,
                                PagosInsertados = @pi, CredencialesInsertadas = @ci, RegistrosDepurados = @rd,
                                ConflictosOmitidos = @co, VerificacionOk = @ok, ResumenVerificacion = @res
                            WHERE IdLote = @idLote;", cn, tx))
                        {
                            cmdUpdLote.Parameters.Add("@est", SqlDbType.VarChar, 30).Value = resultado.EstadoLote;
                            cmdUpdLote.Parameters.Add("@vi", SqlDbType.Int).Value = resultado.VentasInsertadas;
                            cmdUpdLote.Parameters.Add("@di", SqlDbType.Int).Value = resultado.DocumentosInsertados;
                            cmdUpdLote.Parameters.Add("@pi", SqlDbType.Int).Value = resultado.PagosInsertados;
                            cmdUpdLote.Parameters.Add("@ci", SqlDbType.Int).Value = resultado.CredencialesInsertadas;
                            cmdUpdLote.Parameters.Add("@rd", SqlDbType.Int).Value =
                                resultado.ServiciosCerradosLogicamente + resultado.FlujosHuerfanosEliminados
                                + resultado.FlujosPendientesCerrados + resultado.PagosPruebaEliminados
                                + resultado.DocsPruebaInactivados + resultado.CredencialesHuerfanasEliminadas
                                + resultado.TareasPruebaEliminadas + resultado.RegistrosEtapa340Reiniciados;
                            cmdUpdLote.Parameters.Add("@co", SqlDbType.Int).Value = simulacion.CredencialesConflictos;
                            cmdUpdLote.Parameters.Add("@ok", SqlDbType.Bit).Value = verifOk;
                            cmdUpdLote.Parameters.Add("@res", SqlDbType.NVarChar, 500).Value = resumenVerif;
                            cmdUpdLote.Parameters.Add("@idLote", SqlDbType.Int).Value = idLote;
                            cmdUpdLote.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                }
            }
            return resultado;
        }
    }
}
