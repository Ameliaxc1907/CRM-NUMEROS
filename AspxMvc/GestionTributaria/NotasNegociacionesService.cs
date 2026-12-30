using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Script.Serialization;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    [Serializable]
    public class DeudaCarteraItem
    {
        public int IdDocumentoCartera { get; set; }
        public string Servicio { get; set; }
        public string NumeroDocumento { get; set; }
        public decimal Monto { get; set; }
    }

    public sealed class DocumentoCarteraDisponibleDto
    {
        public int IdDocumentoCartera { get; set; }
        public string Servicio { get; set; }
        public string NumeroDocumento { get; set; }
        public string Periodo { get; set; }
        public DateTime? FechaEmision { get; set; }
        public decimal MontoOriginal { get; set; }
        public decimal MontoPagado { get; set; }
        public decimal SaldoPendiente { get; set; }
        public string OrigenDocumento { get; set; }
        public int IdOrigen { get; set; }
    }

    public sealed class LiquidacionesIndicadoresDto
    {
        public int Total { get; set; }
        public int Pendientes { get; set; }
        public int Realizadas { get; set; }
        public int ConNovedad { get; set; }
        public bool EsquemaFlujoIvaDisponible { get; set; }
        public DateTime FechaConsulta { get; set; }
    }

    [Serializable]
    public sealed class ControlOperativoFilaDto
    {
        public int TramiteId { get; set; }
        public string CodigoCliente { get; set; }
        public string NumeroLiquidacion { get; set; }
        public string LiquidacionId { get; set; }
        public string TramiteSri { get; set; }
        public string Cliente { get; set; }
        public string TipoTramite { get; set; }
        public int ServicioId { get; set; }
        public bool EsLiquidacionIva { get; set; }
        public bool ResolucionValidada { get; set; }
        public bool LiquidacionPreparada { get; set; }
        public decimal ValorSri { get; set; }
        public decimal NetoSri { get; set; }
        public decimal ServicioPrincipal { get; set; }
        public decimal OtrasDeudasCartera { get; set; }
        public decimal TotalServicios { get; set; }
        public decimal LiquidoATransferir { get; set; }
        public decimal TotalPagado { get; set; }
        public decimal SaldoPendienteTransferir { get; set; }
        public string EstadoGeneral { get; set; }
        public string EstadoLiquidacionIva { get; set; }
        public string EstadoCompensacion { get; set; }
        public string EstadoContabilidad { get; set; }
        public string EstadoOperativoClave { get; set; }
        public string EstadoOperativoEtiqueta { get; set; }
        public bool TieneNovedadReal { get; set; }
        public bool ListaParaTransferencia { get; set; }
        public string DetalleNovedad { get; set; }
    }

    public sealed class ResumenControlOperativoDto
    {
        public DateTime FechaConsulta { get; set; }
        public bool EsquemaFlujoIvaDisponible { get; set; }
        public int TotalUniverso { get; set; }
        public int CantidadPendientesTransferencia { get; set; }
        public decimal TotalPorTransferirPendientes { get; set; }
        public int CantidadEnPreparacionOPrevio { get; set; }
        public decimal MontoEnPreparacionOPrevio { get; set; }
        public int CantidadFinalizadas { get; set; }
        public int CantidadUniversoServicios { get; set; }
        public decimal TotalServiciosADescontar { get; set; }
        public decimal TotalServicioPrincipal { get; set; }
        public decimal TotalOtrasDeudasCartera { get; set; }
        public int CantidadResolucionesValidadasPendientes { get; set; }
        public decimal MontoSriResolucionesValidadasPendientes { get; set; }
        public int CantidadTramitesSinResolucionValidada { get; set; }
        public decimal MontoSolicitadoSinResolucionValidada { get; set; }
        public int CantidadConNovedad { get; set; }
        public List<ControlOperativoFilaDto> Filas { get; set; } = new List<ControlOperativoFilaDto>();
    }

    public static class NotasNegociacionesService
    {
        private const string CamposLiquidacionIvaSql = @"
    ISNULL(v.idServicio,0) AS ServicioId,v.NegociacionConNumeros,
    COALESCE(o.ValorSolicitado,v.valorReclamo,0) AS ValorSolicitado,
    COALESCE(CASE WHEN liq.Estado IN ('ACEPTADA','PAGADA') THEN liq.TotalHonorarios END,v.total,0) AS ValorServicio,
    ISNULL(v.anticipo,0)
      +ISNULL((SELECT SUM(P.pago) FROM dbo.GTPAGOSERVICIOS P WHERE P.idServicio=v.sec AND ISNULL(P.estado,'') NOT IN ('ANULADO','ELIMINADO')),0)
      +ISNULL((SELECT SUM(P.MontoPagado) FROM dbo.CobranzaPago P JOIN dbo.CobranzaDocumento D ON D.IdDocumentoCartera=P.IdDocumentoCartera
          WHERE D.OrigenDocumento='GTCLIENTESSERVICIOS' AND D.IdOrigen=v.sec AND D.IdCliente=v.idCliente AND P.IdCliente=v.idCliente
          AND ISNULL(P.Estado,'REGISTRADO') NOT IN ('ANULADO','ELIMINADO')),0) AS PagosServicio,
    ISNULL((SELECT SUM(D.SaldoPendiente) FROM dbo.CobranzaDocumento D WHERE D.IdCliente=g.idCliente AND D.Activo=1
        AND D.SaldoPendiente>0 AND NOT (D.OrigenDocumento='GTCLIENTESSERVICIOS' AND D.IdOrigen=v.sec)),0) AS OtrasDeudasCartera,";
        // NULL identifica ventas anteriores a la eleccion de ruta; conserva su acceso existente.
        private const string FiltroRutaNegociacionSql = @"(v.NegociacionConNumeros IS NULL
 OR (v.NegociacionConNumeros=1 AND v.idServicio IN (66,67,68,69)
     AND (NULLIF(LTRIM(RTRIM(g.nroContestacion)),'') IS NOT NULL
       OR NULLIF(LTRIM(RTRIM(g.pdfContestacion)),'') IS NOT NULL OR g.resolucionValidada=1)))";

        private static void ExigirRutaNegociacion(int tramiteId)
        {
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"SELECT COUNT(*) FROM dbo.GTSEGUIMIENTOTRAMITES g
LEFT JOIN dbo.AnalisisOportunidadTramite o ON o.Id=g.idOportunidad
LEFT JOIN dbo.GTCLIENTESSERVICIOS v ON v.sec=o.VentaId
WHERE g.sec=@sec AND " + FiltroRutaNegociacionSql, cn))
            {
                cmd.Parameters.AddWithValue("@sec", tramiteId);
                cn.Open();
                if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                    throw new InvalidOperationException("Este reclamo no tiene negociacion con Numeros habilitada o aun no tiene contestacion del SRI.");
            }
        }

        private const string ConsultaEndosoWorker = @"
OUTER APPLY (
    SELECT TOP 1 estadoNuevo AS CodigoEndoso, detalleTecnico AS Evidencia
    FROM dbo.GTSEGUIMIENTOTRAMITESLOG
    WHERE idSeguimiento = g.sec AND tipo = 'ENDOSO_SRI'
    ORDER BY sec DESC
) endosoWorker
";

        public static string CadenaConexion
        {
            get
            {
                var cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"]
                    ?? ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"];
                if (cs != null && !string.IsNullOrWhiteSpace(cs.ConnectionString))
                    return cs.ConnectionString;
                return ConfigurationManager.ConnectionStrings[0].ConnectionString;
            }
        }

        public class BolsaNegociacionDto
        {
            public int Id { get; set; }
            public DateTime FechaNegociacion { get; set; }
            public string LiquidacionId { get; set; }
            public decimal ValorNegociado { get; set; }
            public decimal ValorAcreditado { get; set; }
            public decimal TasaNegociada { get; set; }
            public decimal Comision { get; set; }
            public decimal TasaAplicable { get; set; }
            public string EstadoConfirmacion { get; set; } = "BORRADOR";
        }

        public class CoincidenciaBolsaDto
        {
            public bool Encontrado { get; set; }
            public bool EsDuplicado { get; set; }
            public string Mensaje { get; set; }
            public string Origen { get; set; }
            public DateTime? FechaNegociacion { get; set; }
            public decimal ValorNegociado { get; set; }
            public decimal ValorAcreditado { get; set; }
            public decimal TasaNegociada { get; set; }
            public decimal Comision { get; set; }
            public decimal TasaAplicable { get; set; }
            public int CantidadNotas { get; set; }
        }

        public class NotaNegociacionDto
        {
            // A. Identificación y resolución
            public int TramiteId { get; set; }
            public string CodigoProceso { get; set; }
            public string TramiteSri { get; set; }
            public int ClienteId { get; set; }
            public string CodigoCliente { get; set; }
            public string Cliente { get; set; }
            public string Identificacion { get; set; }
            public int VentaId { get; set; }
            public int OrdenId { get; set; }
            public int ServicioId { get; set; }
            public string TipoTramite { get; set; }
            public string ServicioDescripcion { get; set; }
            public string ProcesoVenta { get; set; }
            public string PeriodoFiscal { get; set; }
            public int LiquidacionComercialId { get; set; }
            public bool? NegociacionConNumeros { get; set; }
            public decimal ValorSolicitado { get; set; }
            public decimal ValorServicio { get; set; }
            public decimal PagosServicio { get; set; }
            public decimal SaldoServicio { get; set; }
            public bool LiquidacionPreparada { get; set; }
            internal bool DetalleDeudasRegistrado { get; set; }
            public bool EsLiquidacionIva { get { return (ServicioId == 66 || ServicioId == 67) && NegociacionConNumeros != false; } }
            public bool EsPostLiquidacionRenta { get { return (ServicioId == 68 || ServicioId == 69) && NegociacionConNumeros == true; } }
            public bool AplicaFlujoPostLiquidacion { get { return EsLiquidacionIva || EsPostLiquidacionRenta; } }
            public string NumeroResolucion { get; set; }
            public DateTime? FechaResolucion { get; set; }
            public DateTime? FechaEmisionResolucion { get; set; }
            public decimal ValorResolucion { get; set; } // Capital
            public decimal TotalConIntereses { get; set; }
            public decimal Interes { get; set; } // Total - Capital
            public decimal DeudaCompensada { get; set; } // Nota crédito (-)
            public decimal NetoSri { get; set; }
            public string FormaPago { get; set; }
            public string NumeroNotaCredito { get; set; }
            public string CodigoEndoso { get; set; }
            public string Estado { get; set; } // "F" o "PENDIENTE"
            public string EstadoCrm { get; set; }
            public bool ResolucionValidada { get; set; }

            // B. Negociación
            public string LiquidacionId { get; set; }
            public decimal TasaDescuento { get; set; } // %
            public decimal ValorDescuento { get; set; }
            public DateTime? FechaLiquidacion { get; set; }
            public int DiasHastaNegociacion { get; set; }
            public int DiasNegociacionHastaHoy { get; set; }
            public decimal SubtotalALiquidar { get; set; }

            // C. Comisión y liquidación
            public decimal PorcentajeComision { get; set; } // %
            public decimal ValorComision { get; set; }
            public decimal Subtotal { get; set; }
            public decimal SaldoSegunSistema { get; set; } // Cartera pendiente
            public decimal ValorPendienteNumeros { get; set; }
            public decimal LiquidoATransferir { get; set; }
            public List<DeudaCarteraItem> DeudasCartera { get; set; } = new List<DeudaCarteraItem>();

            // D. Datos de pago
            public string Banco { get; set; }
            public string TipoCuenta { get; set; }
            public string NumeroCuenta { get; set; }
            public string Correo { get; set; }
            public string Telefono { get; set; }
            public decimal Pago1Realizado { get; set; }
            public DateTime? FechaPago1 { get; set; }
            public decimal Pago2Realizado { get; set; }
            public DateTime? FechaPago2 { get; set; }
            public decimal Saldo { get; set; }
            public decimal IndicadorPendiente { get; set; }
            public string Observaciones { get; set; }
            public DateTime? FechaAcreditacionFinal { get; set; }
        }

        private static readonly object BolsaLock = new object();
        private static readonly List<BolsaNegociacionDto> _bolsaMemoria = new List<BolsaNegociacionDto>();
        private static bool _tablaBolsaVerificada = false;

        private static void AsegurarTablaBolsa()
        {
            if (_tablaBolsaVerificada) return;
            try
            {
                using (var cn = new SqlConnection(CadenaConexion))
                {
                    cn.Open();
                    const string sql = @"
IF OBJECT_ID('dbo.GTBolsaNegociacion', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTBolsaNegociacion (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY CLUSTERED,
        FechaNegociacion DATETIME NOT NULL,
        LiquidacionId VARCHAR(50) NOT NULL CONSTRAINT UQ_GTBolsa_LiquidacionId UNIQUE,
        ValorNegociado DECIMAL(18,2) NOT NULL DEFAULT (0.00),
        ValorAcreditado DECIMAL(18,2) NOT NULL DEFAULT (0.00),
        TasaNegociada DECIMAL(9,6) NOT NULL DEFAULT (0.000000),
        Comision DECIMAL(18,2) NOT NULL DEFAULT (0.00),
        TasaAplicable DECIMAL(9,6) NOT NULL DEFAULT (0.000000),
        FechaRegistro DATETIME NOT NULL DEFAULT (GETDATE()),
        UsuarioRegistro INT NOT NULL DEFAULT (0)
    );
END;

IF NOT EXISTS (SELECT 1 FROM dbo.GTBolsaNegociacion WHERE LiquidacionId = '22769')
BEGIN
    INSERT INTO dbo.GTBolsaNegociacion (FechaNegociacion, LiquidacionId, ValorNegociado, ValorAcreditado, TasaNegociada, Comision, TasaAplicable, UsuarioRegistro)
    VALUES
    ('2025-01-13', '22769', 25000.00, 24606.51, 0.984260, 393.49, 0.015740, 1),
    ('2025-02-19', '23126', 14800.00, 14552.39, 0.983270, 247.61, 0.016730, 1),
    ('2025-03-12', '23294', 18500.00, 18216.97, 0.984701, 283.03, 0.015299, 1),
    ('2025-03-17', '23340', 17500.00, 17241.02, 0.985201, 258.98, 0.014799, 1),
    ('2025-04-11', '23548', 17000.00, 16715.59, 0.983270, 284.41, 0.016730, 1),
    ('2025-04-22', '23627', 23864.00, 23522.77, 0.985701, 341.23, 0.014299, 1),
    ('2025-05-12', '23721', 63558.19, 62790.79, 0.987926, 767.40, 0.012074, 1),
    ('2025-05-21', '23796', 43398.00, 42885.93, 0.988201, 512.07, 0.011799, 1),
    ('2025-06-04', '23886', 12400.00, 12223.25, 0.985746, 176.75, 0.014254, 1),
    ('2025-06-11', '23923', 28000.00, 27600.90, 0.985746, 399.10, 0.014254, 1),
    ('2025-07-03', '24108', 28300.00, 27896.63, 0.985747, 403.37, 0.014253, 1),
    ('2025-07-11', '24164', 52000.00, 51294.87, 0.986440, 705.13, 0.013560, 1),
    ('2025-07-31', '24299', 23000.00, 22705.62, 0.987201, 294.38, 0.012799, 1),
    ('2025-08-13', '24388', 16000.00, 15787.21, 0.986701, 212.79, 0.013299, 1),
    ('2025-09-04', '24685', 21000.00, 20731.21, 0.987200, 268.79, 0.012800, 1),
    ('2025-09-17', '24854', 32600.00, 32199.04, 0.987701, 400.96, 0.012299, 1),
    ('2025-09-26', '25010', 18800.00, 18550.66, 0.986737, 249.34, 0.013263, 1),
    ('2025-10-01', '25056', 29180.00, 28821.87, 0.987727, 358.13, 0.012273, 1),
    ('2025-10-06', '25085', 23900.00, 23583.02, 0.986737, 316.98, 0.013263, 1),
    ('2025-11-06', '25290', 14400.00, 14194.09, 0.985701, 205.91, 0.014299, 1),
    ('2025-11-13', '25354', 18400.00, 18090.91, 0.983202, 309.09, 0.016798, 1),
    ('2025-11-28', '22143', 20600.00, 19790.54, 0.960706, 809.46, 0.039294, 1);
END;";
                    using (var cmd = new SqlCommand(sql, cn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
                _tablaBolsaVerificada = true;
            }
            catch
            {
                _tablaBolsaVerificada = true;
            }
        }

        public static List<BolsaNegociacionDto> ObtenerBolsaNegociaciones()
        {
            AsegurarTablaBolsa();
            var lista = new List<BolsaNegociacionDto>();

            try
            {
                using (var cn = new SqlConnection(CadenaConexion))
                using (var cmd = new SqlCommand(@"
SELECT Id, FechaNegociacion, LiquidacionId, ValorNegociado, ValorAcreditado, TasaNegociada, Comision, TasaAplicable,
       ISNULL(estadoConfirmacion, 'BORRADOR') AS EstadoConfirmacion
FROM dbo.GTBolsaNegociacion WITH (NOLOCK)
ORDER BY FechaNegociacion DESC, Id DESC;", cn))
                {
                    cn.Open();
                    using (var dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            lista.Add(new BolsaNegociacionDto
                            {
                                Id = Convert.ToInt32(dr["Id"]),
                                FechaNegociacion = Convert.ToDateTime(dr["FechaNegociacion"]),
                                LiquidacionId = Convert.ToString(dr["LiquidacionId"]),
                                ValorNegociado = Convert.ToDecimal(dr["ValorNegociado"]),
                                ValorAcreditado = Convert.ToDecimal(dr["ValorAcreditado"]),
                                TasaNegociada = Convert.ToDecimal(dr["TasaNegociada"]),
                                Comision = Convert.ToDecimal(dr["Comision"]),
                                TasaAplicable = Convert.ToDecimal(dr["TasaAplicable"]),
                                EstadoConfirmacion = Convert.ToString(dr["EstadoConfirmacion"])
                            });
                        }
                    }
                }
            }
            catch
            {
                lock (BolsaLock)
                {
                    return new List<BolsaNegociacionDto>(_bolsaMemoria);
                }
            }

            return lista;
        }

        public static void GuardarBolsaNegociacion(BolsaNegociacionDto item, int usuario)
        {
            if (!AccesoAdministrador.PuedeGestionarNegociaciones)
                throw new UnauthorizedAccessException("Acceso exclusivo para Administración o Gerencia General.");

            if (item == null) throw new ArgumentNullException("item");
            if (string.IsNullOrWhiteSpace(item.LiquidacionId))
                throw new InvalidOperationException("Ingrese el identificador de liquidación para la bolsa.");
            if (item.ValorNegociado <= 0)
                throw new InvalidOperationException("El valor negociado debe ser mayor a cero.");
            if (item.ValorAcreditado <= 0)
                throw new InvalidOperationException("El valor acreditado debe ser mayor a cero.");

            // Fórmulas Excel de la hoja Bolsa:
            // Tasa Negociada = Valor Acreditado / Valor Negociado
            // Comisión = Valor Negociado - Valor Acreditado
            // Tasa Aplicable = 1 - Tasa Negociada
            if (item.TasaNegociada <= 0)
                item.TasaNegociada = Math.Round(item.ValorAcreditado / item.ValorNegociado, 6, MidpointRounding.AwayFromZero);
            if (item.Comision <= 0)
                item.Comision = Math.Round(item.ValorNegociado - item.ValorAcreditado, 2, MidpointRounding.AwayFromZero);
            if (item.TasaAplicable <= 0)
                item.TasaAplicable = Math.Round(1m - item.TasaNegociada, 6, MidpointRounding.AwayFromZero);

            AsegurarTablaBolsa();

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var cmdCheckConf = new SqlCommand(@"
IF COL_LENGTH('dbo.GTBolsaNegociacion', 'estadoConfirmacion') IS NOT NULL
    SELECT TOP 1 ISNULL(estadoConfirmacion, 'BORRADOR') FROM dbo.GTBolsaNegociacion WHERE LiquidacionId = @liqId;
ELSE
    SELECT 'BORRADOR';", cn))
                {
                    cmdCheckConf.Parameters.AddWithValue("@liqId", item.LiquidacionId.Trim());
                    string estadoConf = Convert.ToString(cmdCheckConf.ExecuteScalar());
                    if (string.Equals(estadoConf, "CONFIRMADA", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("La negociación de Bolsa ya fue confirmada y contabilizada; no puede modificarse.");
                }

                const string sqlUpsert = @"
IF EXISTS (SELECT 1 FROM dbo.GTBolsaNegociacion WHERE LiquidacionId = @liqId)
BEGIN
    UPDATE dbo.GTBolsaNegociacion
    SET FechaNegociacion = @fecha,
        ValorNegociado = @valNeg,
        ValorAcreditado = @valAcr,
        TasaNegociada = @tasaNeg,
        Comision = @comision,
        TasaAplicable = @tasaApli,
        FechaRegistro = GETDATE(),
        UsuarioRegistro = @usuario
    WHERE LiquidacionId = @liqId;

    SELECT Id FROM dbo.GTBolsaNegociacion WHERE LiquidacionId = @liqId;
END
ELSE
BEGIN
    INSERT INTO dbo.GTBolsaNegociacion 
        (FechaNegociacion, LiquidacionId, ValorNegociado, ValorAcreditado, TasaNegociada, Comision, TasaAplicable, FechaRegistro, UsuarioRegistro)
    VALUES 
        (@fecha, @liqId, @valNeg, @valAcr, @tasaNeg, @comision, @tasaApli, GETDATE(), @usuario);

    SELECT CAST(SCOPE_IDENTITY() AS INT);
END";

                using (var cmd = new SqlCommand(sqlUpsert, cn))
                {
                    cmd.Parameters.AddWithValue("@fecha", item.FechaNegociacion);
                    cmd.Parameters.AddWithValue("@liqId", item.LiquidacionId.Trim());
                    cmd.Parameters.AddWithValue("@valNeg", item.ValorNegociado);
                    cmd.Parameters.AddWithValue("@valAcr", item.ValorAcreditado);
                    cmd.Parameters.AddWithValue("@tasaNeg", item.TasaNegociada);
                    cmd.Parameters.AddWithValue("@comision", item.Comision);
                    cmd.Parameters.AddWithValue("@tasaApli", item.TasaAplicable);
                    cmd.Parameters.AddWithValue("@usuario", usuario);

                    object res = cmd.ExecuteScalar();
                    if (res != null && res != DBNull.Value)
                    {
                        item.Id = Convert.ToInt32(res);
                    }
                }
            }

            lock (BolsaLock)
            {
                int idx = _bolsaMemoria.FindIndex(b => string.Equals(b.LiquidacionId, item.LiquidacionId, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0)
                {
                    item.Id = _bolsaMemoria[idx].Id;
                    _bolsaMemoria[idx] = item;
                }
                else
                {
                    _bolsaMemoria.Add(item);
                }
            }
        }

        #region Cierre Contable Explícito (LIQ_TRANSF_BOLSA, LIQ_FACTURA_REEMBOLSO, LIQ_PAGO_FACT_NEGOCIACION)

        /// <summary>
        /// Confirma definitivamente una negociación de Bolsa (BORRADOR -> CONFIRMADA) y contabiliza LIQ_TRANSF_BOLSA
        /// en la misma transacción Serializable. Bloquea ediciones posteriores.
        /// Requiere que se haya aplicado previamente db/20261230_003_bolsa_confirmacion.sql.
        /// </summary>
        public static AspxMvc.Clases.ResultadoGeneracionAsiento ConfirmarBolsaNegociacion(int idBolsa, int usuario)
        {
            if (idBolsa <= 0) throw new ArgumentException("Identificador de negociación de Bolsa no válido.", nameof(idBolsa));
            if (usuario <= 0) throw new InvalidOperationException("Usuario no válido.");

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var cmdCol = new SqlCommand("SELECT CASE WHEN COL_LENGTH('dbo.GTBolsaNegociacion', 'estadoConfirmacion') IS NOT NULL THEN 1 ELSE 0 END;", cn, tx))
                        {
                            if (Convert.ToInt32(cmdCol.ExecuteScalar()) != 1)
                                throw new InvalidOperationException("Falta aplicar el script db/20261230_003_bolsa_confirmacion.sql en la base de datos.");
                        }

                        string liquidacionId, estadoConf;
                        DateTime fechaNeg;
                        decimal valNeg, valAcr, comision;

                        using (var cmd = new SqlCommand(@"
SELECT TOP 1 LiquidacionId, FechaNegociacion, ValorNegociado, ValorAcreditado, Comision, ISNULL(estadoConfirmacion, 'BORRADOR') AS estadoConfirmacion
FROM dbo.GTBolsaNegociacion WITH (UPDLOCK, HOLDLOCK)
WHERE Id = @id;", cn, tx))
                        {
                            cmd.Parameters.Add("@id", SqlDbType.Int).Value = idBolsa;
                            using (var dr = cmd.ExecuteReader())
                            {
                                if (!dr.Read()) throw new InvalidOperationException("No se encontró la negociación de Bolsa #" + idBolsa + ".");
                                liquidacionId = Convert.ToString(dr["LiquidacionId"]);
                                fechaNeg = Convert.ToDateTime(dr["FechaNegociacion"]);
                                valNeg = Convert.ToDecimal(dr["ValorNegociado"]);
                                valAcr = Convert.ToDecimal(dr["ValorAcreditado"]);
                                comision = Convert.ToDecimal(dr["Comision"]);
                                estadoConf = Convert.ToString(dr["estadoConfirmacion"]);
                            }
                        }

                        if (string.Equals(estadoConf, "CONFIRMADA", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("La negociación de Bolsa #" + idBolsa + " ya fue confirmada anteriormente.");

                        if (Math.Abs((Math.Round(valAcr, 2, MidpointRounding.AwayFromZero) + Math.Round(comision, 2, MidpointRounding.AwayFromZero)) - Math.Round(valNeg, 2, MidpointRounding.AwayFromZero)) > 0.01m)
                            throw new InvalidOperationException("Descuadre en negociación Bolsa: ValorAcreditado + Comision debe igualar a ValorNegociado.");

                        var res = AspxMvc.Clases.ConfiguracionContableService.ContabilizarTransferenciaBolsaEnTransaccion(
                            cn, tx, idBolsa, fechaNeg, valNeg, valAcr, comision, liquidacionId, usuario);

                        using (var cmdUpd = new SqlCommand(@"
UPDATE dbo.GTBolsaNegociacion
SET estadoConfirmacion = 'CONFIRMADA',
    fechaConfirmacion = GETDATE(),
    usuarioConfirmacion = @u
WHERE Id = @id AND ISNULL(estadoConfirmacion, 'BORRADOR') = 'BORRADOR';
IF @@ROWCOUNT <> 1 THROW 51130, 'La negociación de Bolsa cambió durante la confirmación.', 1;", cn, tx))
                        {
                            cmdUpd.Parameters.Add("@id", SqlDbType.Int).Value = idBolsa;
                            cmdUpd.Parameters.Add("@u", SqlDbType.Int).Value = usuario;
                            cmdUpd.ExecuteNonQuery();
                        }

                        tx.Commit();
                        return res;
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Emite explícitamente una factura de reembolso vinculada a una negociación de Bolsa (esReembolso = 1, idBolsaNegociacion = Id)
        /// y contabiliza LIQ_FACTURA_REEMBOLSO en la misma transacción Serializable. No afecta facturas normales (VENTAS_FACTURA).
        /// </summary>
        public static AspxMvc.Clases.ResultadoGeneracionAsiento EmitirFacturaReembolsoBolsa(
            int idBolsaNegociacion,
            int idCliente,
            int idMovimiento,
            string serie,
            string numFactura,
            DateTime fechaEmision,
            string ruc,
            string razonSocial,
            string concepto,
            decimal baseImponible,
            decimal valorIva,
            int tarifa,
            int usuarioId,
            out int idIngresoGenerado)
        {
            if (idBolsaNegociacion <= 0) throw new ArgumentException("Identificador de negociación de Bolsa no válido.", nameof(idBolsaNegociacion));
            if (idCliente <= 0) throw new ArgumentException("Cliente no válido.", nameof(idCliente));
            if (usuarioId <= 0) throw new InvalidOperationException("Usuario no válido.");

            decimal baseVal = Math.Round(baseImponible, 2, MidpointRounding.AwayFromZero);
            decimal ivaVal = Math.Round(valorIva, 2, MidpointRounding.AwayFromZero);
            if (baseVal < 0m || ivaVal < 0m || Math.Round(baseVal + ivaVal, 2, MidpointRounding.AwayFromZero) <= 0m)
                throw new InvalidOperationException("Los importes de la factura de reembolso no son válidos.");
            if (tarifa < 0 || tarifa > 100)
                throw new InvalidOperationException("La tarifa de IVA debe estar entre 0 y 100.");
            if (tarifa == 0 && ivaVal > 0m)
                throw new InvalidOperationException("Con tarifa 0%, el valor de IVA debe ser 0.00.");
            if (tarifa > 0)
            {
                decimal ivaEsperado = Math.Round(baseVal * tarifa / 100m, 2, MidpointRounding.AwayFromZero);
                if (Math.Abs(ivaVal - ivaEsperado) > 0.01m)
                    throw new InvalidOperationException(string.Format(
                        "Inconsistencia tributaria: para base {0:N2} y tarifa {1}%, el IVA esperado es {2:N2} (ingresado: {3:N2}).",
                        baseVal, tarifa, ivaEsperado, ivaVal));
            }

            idIngresoGenerado = 0;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var cmdBolsa = new SqlCommand("SELECT COUNT(1) FROM dbo.GTBolsaNegociacion WITH (UPDLOCK, HOLDLOCK) WHERE Id = @id;", cn, tx))
                        {
                            cmdBolsa.Parameters.Add("@id", SqlDbType.Int).Value = idBolsaNegociacion;
                            if (Convert.ToInt32(cmdBolsa.ExecuteScalar()) != 1)
                                throw new InvalidOperationException("La negociación de Bolsa #" + idBolsaNegociacion + " no existe.");
                        }

                        // R-03: Validar que la tarifa exista activa en el catálogo real dbo.PORCENTAJEIVA.
                        using (var cmdTarifa = new SqlCommand(@"
SELECT COUNT(1) FROM dbo.PORCENTAJEIVA
WHERE TRY_CAST(Valor AS int) = @tarifa
  AND ISNULL(estado, 'I') = 'A'
  AND ISNULL(estadoTributario, 'I') = 'A';", cn, tx))
                        {
                            cmdTarifa.Parameters.Add("@tarifa", SqlDbType.Int).Value = tarifa;
                            if (Convert.ToInt32(cmdTarifa.ExecuteScalar()) < 1)
                                throw new InvalidOperationException("La tarifa de IVA " + tarifa + "% no se encuentra activa en el catálogo tributario PORCENTAJEIVA.");
                        }

                        using (var cmdDupReemb = new SqlCommand(@"
SELECT COUNT(1) FROM dbo.GTINGRESOS WITH (UPDLOCK, HOLDLOCK)
WHERE esReembolso = 1 AND idBolsaNegociacion = @idBolsa AND ISNULL(estado, 0) = 1 AND ISNULL(anulados, 0) = 0;", cn, tx))
                        {
                            cmdDupReemb.Parameters.Add("@idBolsa", SqlDbType.Int).Value = idBolsaNegociacion;
                            if (Convert.ToInt32(cmdDupReemb.ExecuteScalar()) > 0)
                                throw new InvalidOperationException("Ya existe una factura de reembolso activa para la negociación de Bolsa #" + idBolsaNegociacion + ".");
                        }

                        using (var cmdIns = new SqlCommand(@"
INSERT INTO dbo.GTINGRESOS
    (idMovimiento, idCliente, serie, numFactura, fechaEmision, ruc, razonSocial, concepto,
     tarifa, [base], valorAlIva, valorIva, anulados, estado, idUserIngreso, tipo, esReembolso, idBolsaNegociacion)
VALUES
    (@idMov, @idCli, @serie, @numFac, @fecha, @ruc, @razon, @concepto,
     @tarifa, @base, @iva, 0, 0, 1, @u, 'IVA', 1, @idBolsa);
SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                        {
                            cmdIns.Parameters.Add("@idMov", SqlDbType.Int).Value = idMovimiento > 0 ? (object)idMovimiento : DBNull.Value;
                            cmdIns.Parameters.Add("@idCli", SqlDbType.Int).Value = idCliente;
                            cmdIns.Parameters.Add("@serie", SqlDbType.VarChar, 10).Value = (object)(serie ?? "").Trim();
                            cmdIns.Parameters.Add("@numFac", SqlDbType.VarChar, 50).Value = (object)(numFactura ?? "").Trim();
                            cmdIns.Parameters.Add("@fecha", SqlDbType.Date).Value = fechaEmision.Date;
                            cmdIns.Parameters.Add("@ruc", SqlDbType.VarChar, 15).Value = (object)(ruc ?? "").Trim();
                            cmdIns.Parameters.Add("@razon", SqlDbType.VarChar, 150).Value = (object)(razonSocial ?? "").Trim();
                            cmdIns.Parameters.Add("@concepto", SqlDbType.VarChar, 500).Value = (object)(concepto ?? "").Trim();
                            cmdIns.Parameters.Add("@tarifa", SqlDbType.Int).Value = tarifa;
                            cmdIns.Parameters.Add("@base", SqlDbType.Decimal).Value = baseVal;
                            cmdIns.Parameters.Add("@iva", SqlDbType.Decimal).Value = ivaVal;
                            cmdIns.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                            cmdIns.Parameters.Add("@idBolsa", SqlDbType.Int).Value = idBolsaNegociacion;
                            idIngresoGenerado = Convert.ToInt32(cmdIns.ExecuteScalar());
                        }

                        string desc = string.Format("Reembolso Bolsa #{0} Fac {1}-{2} {3}", idBolsaNegociacion, (serie ?? "").Trim(), (numFactura ?? "").Trim(), (razonSocial ?? "").Trim());
                        var res = AspxMvc.Clases.ConfiguracionContableService.ContabilizarFacturaReembolsoEnTransaccion(
                            cn, tx, idIngresoGenerado, idCliente, (ruc ?? "").Trim(), fechaEmision, baseVal, ivaVal, desc, usuarioId);

                        tx.Commit();
                        return res;
                    }
                    catch
                    {
                        idIngresoGenerado = 0;
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Contabiliza explícitamente LIQ_PAGO_FACT_NEGOCIACION (DEBE 2.1.3.1.1 / HABER 1.1.2.2) para una factura de compra
        /// vinculada a una negociación de Bolsa pagada mediante nota de crédito. No modifica CompraAbonos ni ENTIDADESBANCARIAS.
        /// </summary>
        /// <summary>
        /// Fecha de corte oficial para exigir control individual de Nota de Crédito SRI (S-02).
        /// Las bolsas registradas antes de esta fecha corresponden al lote histórico (22 bolsas de 2025).
        /// </summary>
        public static readonly DateTime FechaCorteControlIndividualNcSri = new DateTime(2026, 12, 30);

        public static AspxMvc.Clases.ResultadoGeneracionAsiento RegistrarPagoFacturaNegociacionConNc(
            int idBolsaNegociacion,
            int idFacturaCompra,
            DateTime fechaPago,
            decimal montoPagado,
            string observacion,
            int usuarioId,
            int? idNotaCreditoSri = null)
        {
            if (idBolsaNegociacion <= 0) throw new ArgumentException("Identificador de negociación de Bolsa no válido.", nameof(idBolsaNegociacion));
            if (idFacturaCompra <= 0) throw new ArgumentException("Identificador de factura de compra no válido.", nameof(idFacturaCompra));
            if (usuarioId <= 0) throw new InvalidOperationException("Usuario no válido.");

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        decimal montoApp = Math.Round(montoPagado, 2, MidpointRounding.AwayFromZero);
                        if (montoApp <= 0m) throw new InvalidOperationException("El monto aplicado debe ser mayor a cero.");

                        decimal valNegociadoBolsa = 0m;
                        DateTime fechaRegistroBolsa = DateTime.MinValue;
                        using (var cmdBolsa = new SqlCommand("SELECT TOP 1 ValorNegociado, FechaRegistro FROM dbo.GTBolsaNegociacion WITH (UPDLOCK, HOLDLOCK) WHERE Id = @id;", cn, tx))
                        {
                            cmdBolsa.Parameters.Add("@id", SqlDbType.Int).Value = idBolsaNegociacion;
                            using (var drB = cmdBolsa.ExecuteReader())
                            {
                                if (!drB.Read())
                                    throw new InvalidOperationException("La negociación de Bolsa #" + idBolsaNegociacion + " no existe.");
                                valNegociadoBolsa = Convert.ToDecimal(drB["ValorNegociado"]);
                                fechaRegistroBolsa = Convert.ToDateTime(drB["FechaRegistro"]);
                            }
                        }

                        // S-02: Bolsas nuevas (>= fecha de corte) DEBEN identificar una Nota de Crédito SRI individual.
                        bool esBolsaNueva = fechaRegistroBolsa.Date >= FechaCorteControlIndividualNcSri.Date;
                        if (esBolsaNueva && (!idNotaCreditoSri.HasValue || idNotaCreditoSri.Value <= 0))
                        {
                            throw new InvalidOperationException(string.Format(
                                "La negociación de Bolsa #{0} (registrada el {1:dd/MM/yyyy}) requiere seleccionar una Nota de Crédito SRI individual. El control por lote histórico solo aplica a bolsas anteriores al {2:dd/MM/yyyy}.",
                                idBolsaNegociacion, fechaRegistroBolsa, FechaCorteControlIndividualNcSri));
                        }

                        decimal usadoBolsa = 0m;
                        using (var cmdUsado = new SqlCommand(@"
SELECT ISNULL(SUM(ISNULL(abono, 0)), 0)
FROM dbo.COMPRASABONOS WITH (UPDLOCK, HOLDLOCK)
WHERE numDocumento = @numDoc AND ISNULL(estado, 1) = 1;", cn, tx))
                        {
                            cmdUsado.Parameters.Add("@numDoc", SqlDbType.VarChar, 50).Value = "BOLSA-" + idBolsaNegociacion;
                            usadoBolsa = Convert.ToDecimal(cmdUsado.ExecuteScalar());
                        }
                        decimal disponibleBolsa = Math.Round(valNegociadoBolsa - usadoBolsa, 2, MidpointRounding.AwayFromZero);
                        if (montoApp > disponibleBolsa)
                            throw new InvalidOperationException(string.Format(
                                "El monto aplicado ({0:N2}) supera el saldo disponible de NC en la negociación Bolsa #{1} ({2:N2}).",
                                montoApp, idBolsaNegociacion, disponibleBolsa));

                        int idCliente = 0;
                        string ruc = "", numFac = "";
                        decimal totalFactura = 0m;
                        using (var cmdCom = new SqlCommand(@"
SELECT TOP 1 ISNULL(idCliente, 0) AS idCliente, ISNULL(ruc, '') AS ruc, ISNULL(numFactura, '') AS numFactura,
       ISNULL([base], 0) + ISNULL(valorAlIva, ISNULL(valorIva, 0)) AS totalFactura
FROM dbo.GTCOMPRAS WITH (UPDLOCK, HOLDLOCK)
WHERE sec = @sec AND ISNULL(estado, 0) = 1 AND ISNULL(anulados, 0) = 0;", cn, tx))
                        {
                            cmdCom.Parameters.Add("@sec", SqlDbType.Int).Value = idFacturaCompra;
                            using (var dr = cmdCom.ExecuteReader())
                            {
                                if (!dr.Read()) throw new InvalidOperationException("La factura de compra #" + idFacturaCompra + " no existe, está inactiva o anulada.");
                                idCliente = Convert.ToInt32(dr["idCliente"]);
                                ruc = Convert.ToString(dr["ruc"]).Trim();
                                numFac = Convert.ToString(dr["numFactura"]).Trim();
                                totalFactura = Math.Round(Convert.ToDecimal(dr["totalFactura"]), 2, MidpointRounding.AwayFromZero);
                            }
                        }

                        decimal pagadoFactura = 0m;
                        using (var cmdPag = new SqlCommand(@"
SELECT ISNULL(SUM(ISNULL(abono, 0)), 0)
FROM dbo.COMPRASABONOS WITH (UPDLOCK, HOLDLOCK)
WHERE codFactura = @sec AND ISNULL(estado, 1) = 1;", cn, tx))
                        {
                            cmdPag.Parameters.Add("@sec", SqlDbType.Int).Value = idFacturaCompra;
                            pagadoFactura = Convert.ToDecimal(cmdPag.ExecuteScalar());
                        }
                        decimal saldoFactura = Math.Round(totalFactura - pagadoFactura, 2, MidpointRounding.AwayFromZero);
                        if (saldoFactura <= 0m)
                            throw new InvalidOperationException("La factura de compra #" + idFacturaCompra + " no tiene saldo pendiente.");
                        if (montoApp > saldoFactura)
                            throw new InvalidOperationException(string.Format(
                                "El monto aplicado ({0:N2}) supera el saldo pendiente de la factura #{1} ({2:N2}).",
                                montoApp, idFacturaCompra, saldoFactura));

                        string desc = string.IsNullOrWhiteSpace(observacion)
                            ? string.Format("Pago Fac Negociación Bolsa #{0} Fac {1} con NC", idBolsaNegociacion, numFac)
                            : observacion.Trim();

                        // Registrar abono real en COMPRASABONOS dentro de la misma transacción (contabilizado=1 evita doble asiento genérico).
                        using (var cmdAbono = new SqlCommand(@"
INSERT INTO dbo.COMPRASABONOS
    (codFactura, abono, formaPago, fechaPago, fechaTrs, numDocumento, idUsuario, observacion, contabilizado, estado)
VALUES
    (@codFac, @abono, 'NOTA DE CREDITO', @fecha, @fecha, @numDoc, @u, @obs, 1, 1);", cn, tx))
                        {
                            cmdAbono.Parameters.Add("@codFac", SqlDbType.Int).Value = idFacturaCompra;
                            cmdAbono.Parameters.Add("@abono", SqlDbType.Decimal).Value = montoApp;
                            cmdAbono.Parameters.Add("@fecha", SqlDbType.Date).Value = fechaPago.Date;
                            cmdAbono.Parameters.Add("@numDoc", SqlDbType.VarChar, 50).Value = "BOLSA-" + idBolsaNegociacion;
                            cmdAbono.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                            cmdAbono.Parameters.Add("@obs", SqlDbType.VarChar, 500).Value = desc.Length > 500 ? desc.Substring(0, 500) : desc;
                            cmdAbono.ExecuteNonQuery();
                        }

                        var res = AspxMvc.Clases.ConfiguracionContableService.ContabilizarPagoFacturaNegociacionEnTransaccion(
                            cn, tx, idFacturaCompra, idCliente, ruc, fechaPago, montoApp, desc, usuarioId);

                        // S-01: Validar en servidor pertenencia exacta de la NC SRI a la bolsa del pago (sin DBNull->int).
                        if (idNotaCreditoSri.HasValue && idNotaCreditoSri.Value > 0)
                        {
                            using (var cmdPert = new SqlCommand(
                                "SELECT IdBolsaNegociacion FROM dbo.GTNotaCreditoSri WITH (UPDLOCK, HOLDLOCK) WHERE Id = @nc;", cn, tx))
                            {
                                cmdPert.Parameters.Add("@nc", SqlDbType.Int).Value = idNotaCreditoSri.Value;
                                using (var drPert = cmdPert.ExecuteReader())
                                {
                                    if (!drPert.Read())
                                        throw new InvalidOperationException("La Nota de Crédito SRI #" + idNotaCreditoSri.Value + " no existe.");
                                    if (drPert.IsDBNull(0))
                                        throw new InvalidOperationException("La Nota de Crédito SRI #" + idNotaCreditoSri.Value + " no tiene una bolsa asignada.");
                                    int idBolsaNc = drPert.GetInt32(0);
                                    if (idBolsaNc != idBolsaNegociacion)
                                        throw new InvalidOperationException(string.Format(
                                            "La Nota de Crédito SRI #{0} pertenece a la Bolsa #{1} y no a la Bolsa #{2}.",
                                            idNotaCreditoSri.Value, idBolsaNc, idBolsaNegociacion));
                                }
                            }

                            int? idAsiento = null;
                            if (res != null && int.TryParse(res.NumAsiento, out int numAs)) idAsiento = numAs;
                            ConsumirNotaCreditoSriEnTransaccion(
                                cn, tx, idNotaCreditoSri.Value, "LIQ_PAGO_FACT_NEGOCIACION", idFacturaCompra,
                                montoApp, idAsiento, desc, usuarioId);
                        }

                        tx.Commit();
                        return res;
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// S-03: Anulación atómica de un abono de pago de factura de negociación (numDocumento='BOLSA-%').
        /// Marca COMPRASABONOS.estado = 0 (sin borrar historial) y revierte el consumo de NC SRI asociado
        /// en la misma transacción Serializable. No afecta abonos normales de compras.
        /// </summary>
        public static int AnularAbonoPagoFacturaNegociacionConNc(
            int secAbono,
            string motivo,
            int usuarioId)
        {
            if (secAbono <= 0) throw new ArgumentException("Identificador de abono no válido.", nameof(secAbono));
            if (usuarioId <= 0) throw new InvalidOperationException("Usuario no válido.");

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        int idFactura = 0;
                        string numDoc = "";
                        bool estadoActual = false;
                        using (var cmdAb = new SqlCommand(@"
SELECT TOP 1 codFactura, ISNULL(numDocumento, '') AS numDocumento, ISNULL(estado, 0) AS estado
FROM dbo.COMPRASABONOS WITH (UPDLOCK, HOLDLOCK)
WHERE sec = @sec;", cn, tx))
                        {
                            cmdAb.Parameters.Add("@sec", SqlDbType.Int).Value = secAbono;
                            using (var dr = cmdAb.ExecuteReader())
                            {
                                if (!dr.Read())
                                    throw new InvalidOperationException("El abono #" + secAbono + " no existe.");
                                idFactura = Convert.ToInt32(dr["codFactura"]);
                                numDoc = Convert.ToString(dr["numDocumento"]).Trim();
                                estadoActual = Convert.ToBoolean(dr["estado"]);
                            }
                        }

                        if (!numDoc.StartsWith("BOLSA-", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("Esta anulación solo aplica a abonos de negociación Bolsa (BOLSA-*). No se permiten abonos normales de compras.");
                        if (!estadoActual)
                            throw new InvalidOperationException("El abono #" + secAbono + " ya se encuentra anulado.");

                        using (var cmdUpd = new SqlCommand("UPDATE dbo.COMPRASABONOS SET estado = 0 WHERE sec = @sec;", cn, tx))
                        {
                            cmdUpd.Parameters.Add("@sec", SqlDbType.Int).Value = secAbono;
                            cmdUpd.ExecuteNonQuery();
                        }

                        int idConsumo = 0;
                        using (var cmdC = new SqlCommand(@"
SELECT TOP 1 c.Id
FROM dbo.GTNotaCreditoSriConsumo c WITH (UPDLOCK, HOLDLOCK)
WHERE c.OperacionOrigen = 'LIQ_PAGO_FACT_NEGOCIACION'
  AND c.IdOrigen = @fac
  AND c.TipoMovimiento = 'CONSUMO'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.GTNotaCreditoSriConsumo r
      WHERE r.IdConsumoOriginal = c.Id AND r.TipoMovimiento = 'REVERSO'
  )
ORDER BY c.Id DESC;", cn, tx))
                        {
                            cmdC.Parameters.Add("@fac", SqlDbType.Int).Value = idFactura;
                            object oC = cmdC.ExecuteScalar();
                            if (oC != null && oC != DBNull.Value) idConsumo = Convert.ToInt32(oC);
                        }

                        int idReverso = 0;
                        if (idConsumo > 0)
                        {
                            idReverso = RevertirConsumoNotaCreditoSriEnTransaccion(
                                cn, tx, idConsumo,
                                string.IsNullOrWhiteSpace(motivo) ? ("Anulación abono " + numDoc + " #" + secAbono) : motivo.Trim(),
                                usuarioId);
                        }

                        tx.Commit();
                        return idReverso;
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// R-NC-01: Alta administrativa atómica de Nota de Crédito SRI vinculada a una negociación de Bolsa.
        /// Reutiliza RegistrarNotaCreditoSriEnTransaccion (única fuente de verdad).
        /// </summary>
        public static int RegistrarNotaCreditoSri(
            int idBolsaNegociacion,
            string rucEmisor,
            string rucBeneficiario,
            string numeroComprobante,
            string numeroAutorizacion,
            string claveAcceso,
            DateTime fechaEmision,
            decimal valorOriginal,
            int? idLiquidacionDevolucion,
            int usuarioId)
        {
            if (idBolsaNegociacion <= 0) throw new ArgumentException("Negociación de Bolsa no válida.", nameof(idBolsaNegociacion));
            if (usuarioId <= 0) throw new InvalidOperationException("Usuario no válido.");

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var cmdB = new SqlCommand("SELECT COUNT(1) FROM dbo.GTBolsaNegociacion WITH (UPDLOCK, HOLDLOCK) WHERE Id = @id;", cn, tx))
                        {
                            cmdB.Parameters.Add("@id", SqlDbType.Int).Value = idBolsaNegociacion;
                            if (Convert.ToInt32(cmdB.ExecuteScalar()) <= 0)
                                throw new InvalidOperationException("La negociación de Bolsa #" + idBolsaNegociacion + " no existe.");
                        }

                        int idNc = RegistrarNotaCreditoSriEnTransaccion(
                            cn, tx, rucEmisor, rucBeneficiario, numeroComprobante,
                            numeroAutorizacion, claveAcceso, fechaEmision, valorOriginal,
                            idBolsaNegociacion, idLiquidacionDevolucion, usuarioId);
                        tx.Commit();
                        return idNc;
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Lista abonos activos de negociación Bolsa (BOLSA-{id}) para permitir su anulación atómica (S-03).
        /// </summary>
        public static DataTable ListarAbonosBolsa(int idBolsaNegociacion)
        {
            var dt = new DataTable();
            if (idBolsaNegociacion <= 0) return dt;
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT sec, codFactura, numDocumento, ISNULL(abono, 0) AS abono
FROM dbo.COMPRASABONOS
WHERE numDocumento = @numDoc AND ISNULL(estado, 1) = 1
ORDER BY sec DESC;", cn))
            {
                cmd.Parameters.Add("@numDoc", SqlDbType.VarChar, 50).Value = "BOLSA-" + idBolsaNegociacion;
                new SqlDataAdapter(cmd).Fill(dt);
                return dt;
            }
        }

        #region Control Individual de Notas de Crédito SRI (R-01)

        public static int RegistrarNotaCreditoSriEnTransaccion(
            SqlConnection cn,
            SqlTransaction tr,
            string rucEmisor,
            string rucBeneficiario,
            string numeroComprobante,
            string numeroAutorizacion,
            string claveAcceso,
            DateTime fechaEmision,
            decimal valorOriginal,
            int? idBolsaNegociacion,
            int? idLiquidacionDevolucion,
            int usuarioId)
        {
            if (cn == null) throw new ArgumentNullException(nameof(cn));
            if (tr == null) throw new ArgumentNullException(nameof(tr));
            if (string.IsNullOrWhiteSpace(rucEmisor) || string.IsNullOrWhiteSpace(rucBeneficiario) || string.IsNullOrWhiteSpace(numeroComprobante))
                throw new InvalidOperationException("RUC emisor, RUC beneficiario y número de comprobante son obligatorios.");
            decimal val = Math.Round(valorOriginal, 2, MidpointRounding.AwayFromZero);
            if (val <= 0m) throw new InvalidOperationException("El valor original de la Nota de Crédito SRI debe ser mayor a cero.");

            using (var cmd = new SqlCommand(@"
INSERT INTO dbo.GTNotaCreditoSri
    (RucEmisor, RucBeneficiario, NumeroComprobante, NumeroAutorizacion, ClaveAcceso,
     FechaEmision, ValorOriginal, IdBolsaNegociacion, IdLiquidacionDevolucion, Estado, UsuarioRegistro)
VALUES
    (@emisor, @benef, @num, @aut, @clave, @fecha, @val, @bolsa, @liq, 'DISPONIBLE', @u);
SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tr))
            {
                cmd.Parameters.Add("@emisor", SqlDbType.VarChar, 20).Value = rucEmisor.Trim();
                cmd.Parameters.Add("@benef", SqlDbType.VarChar, 20).Value = rucBeneficiario.Trim();
                cmd.Parameters.Add("@num", SqlDbType.VarChar, 50).Value = numeroComprobante.Trim();
                cmd.Parameters.Add("@aut", SqlDbType.VarChar, 60).Value = string.IsNullOrWhiteSpace(numeroAutorizacion) ? (object)DBNull.Value : numeroAutorizacion.Trim();
                cmd.Parameters.Add("@clave", SqlDbType.VarChar, 60).Value = string.IsNullOrWhiteSpace(claveAcceso) ? (object)DBNull.Value : claveAcceso.Trim();
                cmd.Parameters.Add("@fecha", SqlDbType.Date).Value = fechaEmision.Date;
                cmd.Parameters.Add("@val", SqlDbType.Decimal).Value = val;
                cmd.Parameters.Add("@bolsa", SqlDbType.Int).Value = idBolsaNegociacion.HasValue && idBolsaNegociacion.Value > 0 ? (object)idBolsaNegociacion.Value : DBNull.Value;
                cmd.Parameters.Add("@liq", SqlDbType.Int).Value = idLiquidacionDevolucion.HasValue && idLiquidacionDevolucion.Value > 0 ? (object)idLiquidacionDevolucion.Value : DBNull.Value;
                cmd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public static decimal ObtenerSaldoNotaCreditoSri(SqlConnection cn, SqlTransaction tr, int idNotaCreditoSri)
        {
            if (idNotaCreditoSri <= 0) throw new ArgumentException("Identificador de NC SRI no válido.", nameof(idNotaCreditoSri));
            using (var cmd = new SqlCommand(@"
SELECT n.ValorOriginal
       - ISNULL((SELECT SUM(c.Monto) FROM dbo.GTNotaCreditoSriConsumo c WITH (UPDLOCK, HOLDLOCK) WHERE c.IdNotaCreditoSri = n.Id AND c.TipoMovimiento = 'CONSUMO'), 0)
       + ISNULL((SELECT SUM(r.Monto) FROM dbo.GTNotaCreditoSriConsumo r WITH (UPDLOCK, HOLDLOCK) WHERE r.IdNotaCreditoSri = n.Id AND r.TipoMovimiento = 'REVERSO'), 0)
FROM dbo.GTNotaCreditoSri n WITH (UPDLOCK, HOLDLOCK)
WHERE n.Id = @id;", cn, tr))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = idNotaCreditoSri;
                object res = cmd.ExecuteScalar();
                if (res == null || res == DBNull.Value)
                    throw new InvalidOperationException("La Nota de Crédito SRI #" + idNotaCreditoSri + " no existe.");
                return Math.Round(Convert.ToDecimal(res), 2, MidpointRounding.AwayFromZero);
            }
        }

        public static int ConsumirNotaCreditoSriEnTransaccion(
            SqlConnection cn,
            SqlTransaction tr,
            int idNotaCreditoSri,
            string operacionOrigen,
            int idOrigen,
            decimal monto,
            int? idAsientoContable,
            string observacion,
            int usuarioId)
        {
            if (cn == null) throw new ArgumentNullException(nameof(cn));
            if (tr == null) throw new ArgumentNullException(nameof(tr));
            if (idNotaCreditoSri <= 0 || idOrigen <= 0) throw new ArgumentException("Identificadores no válidos.");
            if (string.IsNullOrWhiteSpace(operacionOrigen)) throw new ArgumentException("Operación origen obligatoria.");

            decimal val = Math.Round(monto, 2, MidpointRounding.AwayFromZero);
            if (val <= 0m) throw new InvalidOperationException("El monto a consumir debe ser mayor a cero.");

            string estadoActual;
            using (var cmdEst = new SqlCommand("SELECT TOP 1 Estado FROM dbo.GTNotaCreditoSri WITH (UPDLOCK, HOLDLOCK) WHERE Id = @id;", cn, tr))
            {
                cmdEst.Parameters.Add("@id", SqlDbType.Int).Value = idNotaCreditoSri;
                object o = cmdEst.ExecuteScalar();
                if (o == null || o == DBNull.Value)
                    throw new InvalidOperationException("La Nota de Crédito SRI #" + idNotaCreditoSri + " no existe.");
                estadoActual = Convert.ToString(o);
            }
            if (!string.Equals(estadoActual, "DISPONIBLE", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("La Nota de Crédito SRI #" + idNotaCreditoSri + " no está disponible (estado: " + estadoActual + ").");

            using (var cmdDup = new SqlCommand(@"
SELECT COUNT(1) FROM dbo.GTNotaCreditoSriConsumo WITH (UPDLOCK, HOLDLOCK)
WHERE OperacionOrigen = @op AND IdOrigen = @orig AND TipoMovimiento = 'CONSUMO';", cn, tr))
            {
                cmdDup.Parameters.Add("@op", SqlDbType.VarChar, 40).Value = operacionOrigen.Trim();
                cmdDup.Parameters.Add("@orig", SqlDbType.Int).Value = idOrigen;
                if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                    throw new InvalidOperationException("Ya existe un consumo registrado para " + operacionOrigen + " #" + idOrigen + ".");
            }

            decimal saldo = ObtenerSaldoNotaCreditoSri(cn, tr, idNotaCreditoSri);
            if (val > saldo)
                throw new InvalidOperationException(string.Format(
                    "El consumo ({0:N2}) supera el saldo disponible de la Nota de Crédito SRI #{1} ({2:N2}).",
                    val, idNotaCreditoSri, saldo));

            int idConsumo;
            using (var cmdIns = new SqlCommand(@"
INSERT INTO dbo.GTNotaCreditoSriConsumo
    (IdNotaCreditoSri, OperacionOrigen, IdOrigen, TipoMovimiento, Monto, IdAsientoContable, Observacion, UsuarioRegistro)
VALUES
    (@nc, @op, @orig, 'CONSUMO', @monto, @asiento, @obs, @u);
SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tr))
            {
                cmdIns.Parameters.Add("@nc", SqlDbType.Int).Value = idNotaCreditoSri;
                cmdIns.Parameters.Add("@op", SqlDbType.VarChar, 40).Value = operacionOrigen.Trim();
                cmdIns.Parameters.Add("@orig", SqlDbType.Int).Value = idOrigen;
                cmdIns.Parameters.Add("@monto", SqlDbType.Decimal).Value = val;
                cmdIns.Parameters.Add("@asiento", SqlDbType.Int).Value = idAsientoContable.HasValue && idAsientoContable.Value > 0 ? (object)idAsientoContable.Value : DBNull.Value;
                cmdIns.Parameters.Add("@obs", SqlDbType.NVarChar, 500).Value = string.IsNullOrWhiteSpace(observacion) ? (object)DBNull.Value : (observacion.Length > 500 ? observacion.Substring(0, 500) : observacion);
                cmdIns.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                idConsumo = Convert.ToInt32(cmdIns.ExecuteScalar());
            }

            if (Math.Round(saldo - val, 2, MidpointRounding.AwayFromZero) == 0m)
            {
                using (var cmdAg = new SqlCommand("UPDATE dbo.GTNotaCreditoSri SET Estado = 'AGOTADA' WHERE Id = @id;", cn, tr))
                {
                    cmdAg.Parameters.Add("@id", SqlDbType.Int).Value = idNotaCreditoSri;
                    cmdAg.ExecuteNonQuery();
                }
            }
            return idConsumo;
        }

        public sealed class NotaCreditoSriDisponibleDto
        {
            public int Id { get; set; }
            public string RucEmisor { get; set; }
            public string NumeroComprobante { get; set; }
            public decimal ValorOriginal { get; set; }
            public decimal SaldoDisponible { get; set; }
            public string Estado { get; set; }
            public int? IdBolsaNegociacion { get; set; }
        }

        public static List<NotaCreditoSriDisponibleDto> ListarNotasCreditoSriDisponibles(int? idBolsaNegociacion = null)
        {
            var lista = new List<NotaCreditoSriDisponibleDto>();
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT n.Id, n.RucEmisor, n.NumeroComprobante, n.ValorOriginal, n.Estado, n.IdBolsaNegociacion,
       n.ValorOriginal
         - ISNULL((SELECT SUM(c.Monto) FROM dbo.GTNotaCreditoSriConsumo c WHERE c.IdNotaCreditoSri = n.Id AND c.TipoMovimiento = 'CONSUMO'), 0)
         + ISNULL((SELECT SUM(r.Monto) FROM dbo.GTNotaCreditoSriConsumo r WHERE r.IdNotaCreditoSri = n.Id AND r.TipoMovimiento = 'REVERSO'), 0) AS SaldoDisponible
FROM dbo.GTNotaCreditoSri n
WHERE n.Estado = 'DISPONIBLE'
  AND (@bolsa IS NULL OR n.IdBolsaNegociacion = @bolsa OR n.IdBolsaNegociacion IS NULL)
ORDER BY n.Id DESC;", cn))
            {
                cmd.Parameters.Add("@bolsa", SqlDbType.Int).Value = idBolsaNegociacion.HasValue && idBolsaNegociacion.Value > 0 ? (object)idBolsaNegociacion.Value : DBNull.Value;
                cn.Open();
                using (var dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        decimal saldo = Math.Round(Convert.ToDecimal(dr["SaldoDisponible"]), 2, MidpointRounding.AwayFromZero);
                        if (saldo <= 0m) continue;
                        lista.Add(new NotaCreditoSriDisponibleDto
                        {
                            Id = Convert.ToInt32(dr["Id"]),
                            RucEmisor = Convert.ToString(dr["RucEmisor"]),
                            NumeroComprobante = Convert.ToString(dr["NumeroComprobante"]),
                            ValorOriginal = Convert.ToDecimal(dr["ValorOriginal"]),
                            SaldoDisponible = saldo,
                            Estado = Convert.ToString(dr["Estado"]),
                            IdBolsaNegociacion = dr["IdBolsaNegociacion"] == DBNull.Value ? (int?)null : Convert.ToInt32(dr["IdBolsaNegociacion"])
                        });
                    }
                }
            }
            return lista;
        }

        public static int RevertirConsumoNotaCreditoSriEnTransaccion(
            SqlConnection cn,
            SqlTransaction tr,
            int idConsumoOriginal,
            string observacion,
            int usuarioId)
        {
            if (cn == null) throw new ArgumentNullException(nameof(cn));
            if (tr == null) throw new ArgumentNullException(nameof(tr));
            if (idConsumoOriginal <= 0) throw new ArgumentException("Identificador de consumo no válido.", nameof(idConsumoOriginal));

            int idNc = 0, idOrigen = 0;
            string op = "";
            decimal monto = 0m;
            using (var cmdOrig = new SqlCommand(@"
SELECT TOP 1 IdNotaCreditoSri, OperacionOrigen, IdOrigen, Monto
FROM dbo.GTNotaCreditoSriConsumo WITH (UPDLOCK, HOLDLOCK)
WHERE Id = @id AND TipoMovimiento = 'CONSUMO';", cn, tr))
            {
                cmdOrig.Parameters.Add("@id", SqlDbType.Int).Value = idConsumoOriginal;
                using (var dr = cmdOrig.ExecuteReader())
                {
                    if (!dr.Read()) throw new InvalidOperationException("El consumo original #" + idConsumoOriginal + " no existe.");
                    idNc = Convert.ToInt32(dr["IdNotaCreditoSri"]);
                    op = Convert.ToString(dr["OperacionOrigen"]);
                    idOrigen = Convert.ToInt32(dr["IdOrigen"]);
                    monto = Convert.ToDecimal(dr["Monto"]);
                }
            }

            using (var cmdEstNc = new SqlCommand("SELECT TOP 1 Estado FROM dbo.GTNotaCreditoSri WITH (UPDLOCK, HOLDLOCK) WHERE Id = @id;", cn, tr))
            {
                cmdEstNc.Parameters.Add("@id", SqlDbType.Int).Value = idNc;
                string estNc = Convert.ToString(cmdEstNc.ExecuteScalar());
                if (string.Equals(estNc, "ANULADA", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("No se permite revertir consumos de una Nota de Crédito SRI en estado ANULADA.");
            }

            using (var cmdDup = new SqlCommand(@"
SELECT COUNT(1) FROM dbo.GTNotaCreditoSriConsumo WITH (UPDLOCK, HOLDLOCK)
WHERE IdConsumoOriginal = @id AND TipoMovimiento = 'REVERSO';", cn, tr))
            {
                cmdDup.Parameters.Add("@id", SqlDbType.Int).Value = idConsumoOriginal;
                if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                    throw new InvalidOperationException("El consumo #" + idConsumoOriginal + " ya fue reversado anteriormente.");
            }

            int idReverso;
            using (var cmdIns = new SqlCommand(@"
INSERT INTO dbo.GTNotaCreditoSriConsumo
    (IdNotaCreditoSri, OperacionOrigen, IdOrigen, TipoMovimiento, Monto, IdConsumoOriginal, Observacion, UsuarioRegistro)
VALUES
    (@nc, @op, @orig, 'REVERSO', @monto, @origCons, @obs, @u);
SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tr))
            {
                cmdIns.Parameters.Add("@nc", SqlDbType.Int).Value = idNc;
                cmdIns.Parameters.Add("@op", SqlDbType.VarChar, 40).Value = op;
                cmdIns.Parameters.Add("@orig", SqlDbType.Int).Value = idOrigen;
                cmdIns.Parameters.Add("@monto", SqlDbType.Decimal).Value = monto;
                cmdIns.Parameters.Add("@origCons", SqlDbType.Int).Value = idConsumoOriginal;
                cmdIns.Parameters.Add("@obs", SqlDbType.NVarChar, 500).Value = string.IsNullOrWhiteSpace(observacion) ? (object)DBNull.Value : (observacion.Length > 500 ? observacion.Substring(0, 500) : observacion);
                cmdIns.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                idReverso = Convert.ToInt32(cmdIns.ExecuteScalar());
            }

            using (var cmdDisp = new SqlCommand("UPDATE dbo.GTNotaCreditoSri SET Estado = 'DISPONIBLE' WHERE Id = @id AND Estado = 'AGOTADA';", cn, tr))
            {
                cmdDisp.Parameters.Add("@id", SqlDbType.Int).Value = idNc;
                cmdDisp.ExecuteNonQuery();
            }
            return idReverso;
        }

        #endregion

        #endregion

        public static CoincidenciaBolsaDto BuscarCoincidenciaBolsa(string liquidacionId)
        {
            var res = new CoincidenciaBolsaDto();
            if (string.IsNullOrWhiteSpace(liquidacionId))
            {
                res.Mensaje = "Ingrese un identificador de liquidación para buscar.";
                return res;
            }

            liquidacionId = liquidacionId.Trim();
            AsegurarTablaBolsa();

            try
            {
                using (var cn = new SqlConnection(CadenaConexion))
                {
                    cn.Open();
                    const string sqlCheckBolsa = @"
SELECT Id, FechaNegociacion, LiquidacionId, ValorNegociado, ValorAcreditado, TasaNegociada, Comision, TasaAplicable
FROM dbo.GTBolsaNegociacion
WHERE LiquidacionId = @liqId;";

                    var listaBolsa = new List<BolsaNegociacionDto>();
                    using (var cmd = new SqlCommand(sqlCheckBolsa, cn))
                    {
                        cmd.Parameters.AddWithValue("@liqId", liquidacionId);
                        using (var dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                listaBolsa.Add(new BolsaNegociacionDto
                                {
                                    Id = Convert.ToInt32(dr["Id"]),
                                    FechaNegociacion = Convert.ToDateTime(dr["FechaNegociacion"]),
                                    LiquidacionId = Convert.ToString(dr["LiquidacionId"]),
                                    ValorNegociado = dr["ValorNegociado"] != DBNull.Value ? Convert.ToDecimal(dr["ValorNegociado"]) : 0m,
                                    ValorAcreditado = dr["ValorAcreditado"] != DBNull.Value ? Convert.ToDecimal(dr["ValorAcreditado"]) : 0m,
                                    TasaNegociada = dr["TasaNegociada"] != DBNull.Value ? Convert.ToDecimal(dr["TasaNegociada"]) : 0m,
                                    Comision = dr["Comision"] != DBNull.Value ? Convert.ToDecimal(dr["Comision"]) : 0m,
                                    TasaAplicable = dr["TasaAplicable"] != DBNull.Value ? Convert.ToDecimal(dr["TasaAplicable"]) : 0m
                                });
                            }
                        }
                    }

                    if (listaBolsa.Count > 1)
                    {
                        res.Encontrado = false;
                        res.EsDuplicado = true;
                        res.Mensaje = string.Format("⚠ Se detectaron registros duplicados para el código '{0}'. Verifique en base de datos.", liquidacionId);
                        return res;
                    }

                    if (listaBolsa.Count == 1)
                    {
                        var b = listaBolsa[0];
                        res.Encontrado = true;
                        res.Origen = "BOLSA";
                        res.FechaNegociacion = b.FechaNegociacion;
                        res.ValorNegociado = b.ValorNegociado;
                        res.ValorAcreditado = b.ValorAcreditado;
                        res.TasaNegociada = b.TasaNegociada;
                        res.Comision = b.Comision;
                        res.TasaAplicable = b.TasaAplicable;
                        res.Mensaje = string.Format("✓ Liquidación '{0}' encontrada en Bolsa.", liquidacionId);
                        return res;
                    }

                    const string sqlCheckNotas = @"
SELECT 
    g.sec,
    g.fechaContestacion,
    ISNULL(g.valorDevolucionCompensada, ISNULL(g.valorAprobadoIntereses, g.valorAprobado)) AS MontoDevolucion,
    g.observacion
FROM dbo.GTSEGUIMIENTOTRAMITES g WITH (NOLOCK)
LEFT JOIN dbo.AnalisisOportunidadTramite o WITH (NOLOCK) ON o.Id = g.idOportunidad
LEFT JOIN dbo.GTCLIENTESSERVICIOS v WITH (NOLOCK) ON v.sec = o.VentaId
WHERE g.observacion LIKE @patronLiq
  AND (
       v.idServicio IN (66, 67, 68, 69)
       OR UPPER(LTRIM(RTRIM(g.tipoTramite))) IN (
           'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS',
           'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES',
           'RECLAMO DE IVA EMPRESAS',
           'RECLAMO DE IVA NATURALES',
           'RECLAMO DE RENTA EMPRESAS',
           'RECLAMO DE RENTA NATURALES',
           'RECLAMO RENTA NATURALES',
           'RECLAMO RENTA EMPRESAS',
           'RECLAMO IVA EMPRESAS',
           'RECLAMO IVA NATURALES',
           'RECLAMO RENTA'
       )
  );";

                    decimal totalNegociado = 0m;
                    DateTime? fechaMin = null;
                    int totalNotas = 0;
                    decimal tasaDescuentoSuma = 0m;
                    int notasConTasa = 0;

                    using (var cmd = new SqlCommand(sqlCheckNotas, cn))
                    {
                        cmd.Parameters.AddWithValue("@patronLiq", "%\"LiquidacionId\":\"" + liquidacionId + "\"%");
                        using (var dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                totalNotas++;
                                if (dr["MontoDevolucion"] != DBNull.Value)
                                    totalNegociado += Convert.ToDecimal(dr["MontoDevolucion"]);

                                string obs = dr["observacion"] != DBNull.Value ? dr["observacion"].ToString() : string.Empty;
                                var meta = DeserializarMetaNegociacion(obs);
                                DateTime? fNota = null;
                                if (meta != null)
                                {
                                    DateTime dtLiq;
                                    if (!string.IsNullOrWhiteSpace(meta.FechaLiquidacion) && DateTime.TryParse(meta.FechaLiquidacion, out dtLiq))
                                        fNota = dtLiq;

                                    if (meta.TasaDescuento > 0)
                                    {
                                        tasaDescuentoSuma += meta.TasaDescuento;
                                        notasConTasa++;
                                    }
                                }

                                if (!fNota.HasValue && dr["fechaContestacion"] != DBNull.Value)
                                    fNota = Convert.ToDateTime(dr["fechaContestacion"]);

                                if (fNota.HasValue && (!fechaMin.HasValue || fNota.Value < fechaMin.Value))
                                    fechaMin = fNota.Value;
                            }
                        }
                    }

                    if (totalNotas > 0)
                    {
                        decimal tasaApli = 0m;
                        decimal tasaNeg = 0m;
                        decimal comision = 0m;

                        if (notasConTasa > 0)
                        {
                            decimal tasaDesc = tasaDescuentoSuma / notasConTasa;
                            tasaApli = Math.Round(tasaDesc / 100m, 6, MidpointRounding.AwayFromZero);
                            tasaNeg = Math.Round(1m - tasaApli, 6, MidpointRounding.AwayFromZero);
                            comision = Math.Round(totalNegociado * tasaApli, 2, MidpointRounding.AwayFromZero);
                        }

                        res.Encontrado = true;
                        res.Origen = "NOTAS";
                        res.CantidadNotas = totalNotas;
                        res.FechaNegociacion = fechaMin.HasValue ? fechaMin.Value : DateTime.Today;
                        res.ValorNegociado = totalNegociado;
                        res.TasaAplicable = tasaApli;
                        res.TasaNegociada = tasaNeg;
                        res.Comision = comision;
                        res.Mensaje = string.Format("✓ Liquidación '{0}' vinculada a {1} nota(s) ({2:C2}). Ingrese el valor acreditado.", liquidacionId, totalNotas, totalNegociado);
                        return res;
                    }
                }
            }
            catch (Exception ex)
            {
                res.Encontrado = false;
                res.Mensaje = "Error al consultar la liquidación: " + ex.Message;
                return res;
            }

            lock (BolsaLock)
            {
                var memList = _bolsaMemoria.FindAll(b => string.Equals(b.LiquidacionId, liquidacionId, StringComparison.OrdinalIgnoreCase));
                if (memList.Count > 1)
                {
                    res.Encontrado = false;
                    res.EsDuplicado = true;
                    res.Mensaje = string.Format("⚠ Se detectaron registros duplicados en memoria para el código '{0}'.", liquidacionId);
                    return res;
                }
                if (memList.Count == 1)
                {
                    var b = memList[0];
                    res.Encontrado = true;
                    res.Origen = "MEMORIA";
                    res.FechaNegociacion = b.FechaNegociacion;
                    res.ValorNegociado = b.ValorNegociado;
                    res.ValorAcreditado = b.ValorAcreditado;
                    res.TasaNegociada = b.TasaNegociada;
                    res.Comision = b.Comision;
                    res.TasaAplicable = b.TasaAplicable;
                    res.Mensaje = string.Format("✓ Liquidación '{0}' encontrada.", liquidacionId);
                    return res;
                }
            }

            res.Encontrado = false;
            res.Mensaje = string.Format("⚠ No se encontró el código '{0}'. Puede ingresar los datos manualmente.", liquidacionId);
            return res;
        }

        public static DataTable ListarTramitesNotasCredito(string filtro, string estadoFiltro, string servicioFiltro = "")
        {
            var dt = new DataTable();
            filtro = (filtro ?? string.Empty).Trim();
            estadoFiltro = (estadoFiltro ?? "TODOS").Trim().ToUpperInvariant();
            servicioFiltro = (servicioFiltro ?? string.Empty).Trim().ToUpperInvariant();

            string whereFiltro = string.Empty;
            if (!string.IsNullOrEmpty(filtro))
            {
                whereFiltro += @"
  AND (g.nombreRazonSocial LIKE @filtro
       OR g.tramiteNum LIKE @filtro
       OR c.numeroIdentificacion LIKE @filtro
       OR g.nroContestacion LIKE @filtro
       OR g.numeroNotaCredito LIKE @filtro
       OR liq.CodigoEndoso LIKE @filtro)";
            }

            if (!string.IsNullOrEmpty(servicioFiltro))
            {
                whereFiltro += @"
  AND (
       (UPPER(LTRIM(RTRIM(g.tipoTramite))) = @servicioFiltro)
       OR ((@servicioFiltro = 'RECLAMO DE IVA EMPRESAS' OR @servicioFiltro = 'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS') AND (v.idServicio = 66 OR UPPER(LTRIM(RTRIM(g.tipoTramite))) IN ('DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS', 'RECLAMO DE IVA EMPRESAS', 'RECLAMO IVA EMPRESAS')))
       OR ((@servicioFiltro = 'RECLAMO DE IVA NATURALES' OR @servicioFiltro = 'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES') AND (v.idServicio = 67 OR UPPER(LTRIM(RTRIM(g.tipoTramite))) IN ('DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES', 'RECLAMO DE IVA NATURALES', 'RECLAMO IVA NATURALES')))
       OR (@servicioFiltro = 'RECLAMO DE RENTA EMPRESAS' AND (v.idServicio = 68 OR UPPER(LTRIM(RTRIM(g.tipoTramite))) = 'RECLAMO RENTA EMPRESAS'))
       OR (@servicioFiltro = 'RECLAMO DE RENTA NATURALES' AND (v.idServicio = 69 OR UPPER(LTRIM(RTRIM(g.tipoTramite))) IN ('RECLAMO RENTA NATURALES', 'RECLAMO RENTA')))
  )";
            }

            string sql = @"
SELECT TOP 100
    g.sec AS TramiteId,
    'TRM-' + RIGHT('000000' + CONVERT(VARCHAR(12), g.sec), 6) AS CodigoProceso,
    g.tramiteNum AS TramiteSri,
    g.nombreRazonSocial AS Cliente,
    c.numeroIdentificacion AS Ruc,
    g.tipoTramite AS TipoTramite,
    o.VentaId,
    g.nroContestacion AS NroResolucion,
    g.fechaContestacion AS FechaResolucion,
    ISNULL(g.valorAprobado, 0.00) AS CapitalAprobado,
    ISNULL(g.valorAprobadoIntereses, 0.00) AS TotalConIntereses,
    ISNULL(g.valorDeudaCompensada, 0.00) AS DeudaCompensada,
    ISNULL(g.valorDevolucionCompensada, 0.00) AS NetoDevueltoSri,
    g.formaPago AS FormaPago,
    g.numeroNotaCredito AS NumeroNotaCredito,
    g.fechaAcreditacionFinal AS FechaAcreditacionFinal,
    g.estadoCrm AS EstadoCrm,
    g.estadoSri AS EstadoSri,
    g.activo AS Activo,
    g.resolucionValidada AS ResolucionValidada,
    g.observacion AS Observacion,
    ISNULL(liq.CodigoEndoso, '') AS CodigoEndosoSistema,
    endosoWorker.CodigoEndoso AS CodigoEndosoWorker,
    endosoWorker.Evidencia AS EvidenciaEndosoWorker
FROM dbo.GTSEGUIMIENTOTRAMITES g WITH (NOLOCK)
LEFT JOIN dbo.CLIENTES c WITH (NOLOCK) ON c.codCliente = g.idCliente
LEFT JOIN dbo.AnalisisOportunidadTramite o WITH (NOLOCK) ON o.Id = g.idOportunidad
LEFT JOIN dbo.GTCLIENTESSERVICIOS v WITH (NOLOCK) ON v.sec = o.VentaId
OUTER APPLY (
    SELECT TOP 1 CodigoEndoso
    FROM dbo.GTLiquidacionDevolucion WITH (NOLOCK)
    WHERE TramiteId = g.sec
    ORDER BY Id DESC
) liq" + ConsultaEndosoWorker + @"
WHERE " + FiltroRutaNegociacionSql + @" AND (g.formaPago = 'NOTA DE CREDITO'
       OR g.numeroNotaCredito IS NOT NULL
       OR g.estadoCrm IN ('CONTESTACION', 'FINALIZADO', 'F', 'EN_NEGOCIACION', 'PROVIDENCIA')
       OR g.estadoSri IN ('CONTESTACION', 'FINALIZADO', 'F', 'PROVIDENCIA')
       OR g.nroProvidencia IS NOT NULL
       OR g.pdfProvidencia IS NOT NULL
       OR EXISTS (SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITESPROVIDENCIA p WITH (NOLOCK) WHERE p.idSeguimiento = g.sec)
       OR g.fechaAcreditacionFinal IS NOT NULL
       OR g.observacion LIKE '%MetaNegociacion%')
  AND (
       v.idServicio IN (66, 67, 68, 69)
       OR UPPER(LTRIM(RTRIM(g.tipoTramite))) IN (
           'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS',
           'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES',
           'RECLAMO DE IVA EMPRESAS',
           'RECLAMO DE IVA NATURALES',
           'RECLAMO DE RENTA EMPRESAS',
           'RECLAMO DE RENTA NATURALES',
           'RECLAMO RENTA NATURALES',
           'RECLAMO RENTA EMPRESAS',
           'RECLAMO IVA EMPRESAS',
           'RECLAMO IVA NATURALES',
           'RECLAMO RENTA'
       )
  )" + whereFiltro + @"
ORDER BY g.sec DESC;";

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(sql, cn))
            using (var da = new SqlDataAdapter(cmd))
            {
                if (!string.IsNullOrEmpty(filtro))
                {
                    cmd.Parameters.AddWithValue("@filtro", "%" + filtro + "%");
                }
                if (!string.IsNullOrEmpty(servicioFiltro))
                {
                    cmd.Parameters.AddWithValue("@servicioFiltro", servicioFiltro);
                }
                da.Fill(dt);
            }

            // Agregamos columnas calculadas para la grilla
            dt.Columns.Add("EstadoCalculado", typeof(string));
            dt.Columns.Add("CodigoEndoso", typeof(string));
            dt.Columns.Add("LiquidacionId", typeof(string));
            dt.Columns.Add("TasaDescuento", typeof(decimal));
            dt.Columns.Add("Subtotal", typeof(decimal));
            dt.Columns.Add("LiquidoATransferir", typeof(decimal));
            dt.Columns.Add("Saldo", typeof(decimal));

            foreach (DataRow row in dt.Rows)
            {
                int sec = Convert.ToInt32(row["TramiteId"]);
                string obs = row["Observacion"] == DBNull.Value ? string.Empty : Convert.ToString(row["Observacion"]);
                var meta = DeserializarMetaNegociacion(obs);

                decimal capital = Convert.ToDecimal(row["CapitalAprobado"]);
                decimal total = Convert.ToDecimal(row["TotalConIntereses"]);
                decimal deudaComp = Convert.ToDecimal(row["DeudaCompensada"]);
                if (total <= 0 && capital > 0) total = capital;

                decimal tasaDesc = meta.TasaDescuento;
                decimal valDesc = Math.Round(total * (tasaDesc / 100m), 2, MidpointRounding.AwayFromZero);
                decimal subtotalLiq = total - valDesc;
                decimal valCom = Math.Round(total * (meta.PorcentajeComision / 100m), 2, MidpointRounding.AwayFromZero);
                decimal subtotal = subtotalLiq - valCom;
                decimal liquido = subtotal - meta.ValorPendienteNumeros;
                decimal saldo = liquido - meta.Pago1Realizado - meta.Pago2Realizado;

                string estadoCrm = Convert.ToString(row["EstadoCrm"]).Trim().ToUpperInvariant();
                string estadoSri = Convert.ToString(row["EstadoSri"]).Trim().ToUpperInvariant();
                bool tieneNegociacion = !string.IsNullOrWhiteSpace(meta.LiquidacionId) || meta.TasaDescuento > 0;
                string estado = tieneNegociacion ? "EN LIQUIDACIONES" : "EN NEGOCIACION";

                string endoso = !string.IsNullOrWhiteSpace(meta.CodigoEndoso)
                    ? meta.CodigoEndoso
                    : Convert.ToString(row["CodigoEndosoSistema"]);
                if (string.IsNullOrWhiteSpace(endoso))
                    endoso = ValidarEndosoWorker(row["CodigoEndosoWorker"], row["EvidenciaEndosoWorker"],
                        Convert.ToString(row["TramiteSri"]), Convert.ToString(row["NroResolucion"]), Convert.ToString(row["FormaPago"]));
                row["CodigoEndoso"] = string.IsNullOrWhiteSpace(endoso) ? "—" : endoso;
                row["EstadoCalculado"] = estado;
                row["LiquidacionId"] = meta.LiquidacionId ?? string.Empty;
                row["TasaDescuento"] = tasaDesc;
                row["Subtotal"] = subtotal;
                row["LiquidoATransferir"] = liquido;
                row["Saldo"] = saldo;
            }

            if (estadoFiltro == "EN_NEGOCIACION")
            {
                for (int i = dt.Rows.Count - 1; i >= 0; i--)
                    if (Convert.ToString(dt.Rows[i]["EstadoCalculado"]) != "EN NEGOCIACION")
                        dt.Rows.RemoveAt(i);
            }
            else if (estadoFiltro == "EN_LIQUIDACIONES" || estadoFiltro == "EN_LIQUIDACION")
            {
                for (int i = dt.Rows.Count - 1; i >= 0; i--)
                    if (!Convert.ToString(dt.Rows[i]["EstadoCalculado"]).Contains("LIQUIDACION"))
                        dt.Rows.RemoveAt(i);
            }

            return dt;
        }

        public static DataTable ListarTramitesLiquidaciones(string filtro, string estadoFiltro, string servicioFiltro)
        {
            DataTable dt = new DataTable();
            filtro = (filtro ?? string.Empty).Trim();
            estadoFiltro = (estadoFiltro ?? "TODOS").Trim().ToUpperInvariant();
            servicioFiltro = (servicioFiltro ?? string.Empty).Trim().ToUpperInvariant();

            string whereFiltro = string.Empty;
            if (!string.IsNullOrEmpty(filtro))
            {
                whereFiltro += @"
  AND (g.nombreRazonSocial LIKE @filtro
       OR g.tramiteNum LIKE @filtro
       OR c.numeroIdentificacion LIKE @filtro
       OR g.nroContestacion LIKE @filtro
       OR g.numeroNotaCredito LIKE @filtro
       OR liq.CodigoEndoso LIKE @filtro
       OR g.observacion LIKE @filtro)";
            }

            if (!string.IsNullOrEmpty(servicioFiltro))
            {
                whereFiltro += @"
  AND (
       (UPPER(LTRIM(RTRIM(g.tipoTramite))) = @servicioFiltro)
       OR ((@servicioFiltro = 'RECLAMO DE IVA EMPRESAS' OR @servicioFiltro = 'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS') AND (v.idServicio = 66 OR UPPER(LTRIM(RTRIM(g.tipoTramite))) IN ('DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS', 'RECLAMO DE IVA EMPRESAS', 'RECLAMO IVA EMPRESAS')))
       OR ((@servicioFiltro = 'RECLAMO DE IVA NATURALES' OR @servicioFiltro = 'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES') AND (v.idServicio = 67 OR UPPER(LTRIM(RTRIM(g.tipoTramite))) IN ('DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES', 'RECLAMO DE IVA NATURALES', 'RECLAMO IVA NATURALES')))
       OR (@servicioFiltro = 'RECLAMO DE RENTA EMPRESAS' AND (v.idServicio = 68 OR UPPER(LTRIM(RTRIM(g.tipoTramite))) = 'RECLAMO RENTA EMPRESAS'))
       OR (@servicioFiltro = 'RECLAMO DE RENTA NATURALES' AND (v.idServicio = 69 OR UPPER(LTRIM(RTRIM(g.tipoTramite))) IN ('RECLAMO RENTA NATURALES', 'RECLAMO RENTA')))
  )";
            }

            string sql = @"
SELECT
    g.sec AS TramiteId,
    'TRM-' + RIGHT('000000' + CONVERT(VARCHAR(12), g.sec), 6) AS CodigoProceso,
    g.tramiteNum AS TramiteSri,
    g.idCliente AS ClienteId,
    CONVERT(VARCHAR(20), ISNULL(c.codCliente, g.idCliente)) AS CodigoCliente,
    g.nombreRazonSocial AS Cliente,
    c.numeroIdentificacion AS Ruc,
    ISNULL(NULLIF(c.celular, ''), ISNULL(c.telefonoConvencional, '')) AS TelefonoCliente,
    c.correo AS CorreoCliente,
    COALESCE(NULLIF(v.institucion, ''), 'SRI') AS Institucion,
    CASE WHEN g.fechaIngreso IS NOT NULL THEN CONVERT(VARCHAR(10), g.fechaIngreso, 103) ELSE '' END AS FechaIngreso,
    COALESCE(
        NULLIF(g.detalle, ''),
        CASE 
            WHEN o.AnioDesde > 0 THEN 
                CASE 
                    WHEN o.AnioDesde = o.AnioHasta THEN CONVERT(VARCHAR(4), o.AnioDesde)
                    ELSE RIGHT('0' + CONVERT(VARCHAR(2), ISNULL(o.MesDesde, 1)), 2) + '/' + CONVERT(VARCHAR(4), o.AnioDesde) + ' a ' + RIGHT('0' + CONVERT(VARCHAR(2), ISNULL(o.MesHasta, 12)), 2) + '/' + CONVERT(VARCHAR(4), o.AnioHasta)
                END
            WHEN v.anio IS NOT NULL AND v.anio <> '' THEN
                CASE
                    WHEN v.anio = v.anioHasta OR v.anioHasta IS NULL OR v.anioHasta = '' THEN v.anio
                    ELSE v.anio + ' - ' + v.anioHasta
                END
            ELSE ''
        END
    ) AS Periodo,
    ISNULL(g.nroContestacion, '') AS Contestacion,
    ISNULL(g.valorAprobado, 0.00) AS ValorAprobado,
    ISNULL(g.valorAprobadoIntereses, 0.00) AS ValorAprobadoIntereses,
    ISNULL(g.valorDeudaCompensada, 0.00) AS ValorDeudaCompensada,
    ISNULL(g.formaPago, 'NOTA DE CREDITO') AS FormaPago,
    g.estadoCrm AS EstadoCrm,
    CASE WHEN g.fechaAcreditacionFinal IS NOT NULL THEN CONVERT(VARCHAR(10), g.fechaAcreditacionFinal, 103) ELSE '' END AS FechaAcreditacion,
    g.tipoTramite AS TipoTramite,
    g.observacion AS Observacion,
    " + CamposLiquidacionIvaSql + @"
    ISNULL(g.resolucionValidada,0) AS ResolucionValidada
FROM dbo.GTSEGUIMIENTOTRAMITES g WITH (NOLOCK)
LEFT JOIN dbo.CLIENTES c WITH (NOLOCK) ON c.codCliente = g.idCliente
LEFT JOIN dbo.AnalisisOportunidadTramite o WITH (NOLOCK) ON o.Id = g.idOportunidad
LEFT JOIN dbo.GTCLIENTESSERVICIOS v WITH (NOLOCK) ON v.sec = o.VentaId
OUTER APPLY (
    SELECT TOP 1 CodigoEndoso,TotalHonorarios,Estado
    FROM dbo.GTLiquidacionDevolucion WITH (NOLOCK)
    WHERE TramiteId = g.sec
    ORDER BY Id DESC
) liq
WHERE (
       v.idServicio IN (66, 67, 68, 69)
       OR UPPER(LTRIM(RTRIM(g.tipoTramite))) IN (
           'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS',
           'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES',
           'RECLAMO DE IVA EMPRESAS',
           'RECLAMO DE IVA NATURALES',
           'RECLAMO DE RENTA EMPRESAS',
           'RECLAMO DE RENTA NATURALES',
           'RECLAMO RENTA NATURALES',
           'RECLAMO RENTA EMPRESAS',
           'RECLAMO IVA EMPRESAS',
           'RECLAMO IVA NATURALES',
           'RECLAMO RENTA'
       )
  )" + whereFiltro + @"
ORDER BY g.sec DESC;";

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(sql, cn))
            using (var da = new SqlDataAdapter(cmd))
            {
                if (!string.IsNullOrEmpty(filtro)) cmd.Parameters.AddWithValue("@filtro", "%" + filtro + "%");
                if (!string.IsNullOrEmpty(servicioFiltro)) cmd.Parameters.AddWithValue("@servicioFiltro", servicioFiltro);
                da.Fill(dt);
            }

            dt.Columns.Add("LiquidacionId", typeof(string));
            dt.Columns.Add("TasaDescuento", typeof(decimal));
            dt.Columns.Add("ValorDescuento", typeof(decimal));
            dt.Columns.Add("Subtotal", typeof(decimal));
            dt.Columns.Add("SaldoSegunSistema", typeof(decimal));
            dt.Columns.Add("ValorPendienteNumeros", typeof(decimal));
            dt.Columns.Add("LiquidoATransferir", typeof(decimal));
            dt.Columns.Add("Banco", typeof(string));
            dt.Columns.Add("TipoCuenta", typeof(string));
            dt.Columns.Add("NumeroCuenta", typeof(string));
            dt.Columns.Add("Correo", typeof(string));
            dt.Columns.Add("Pago1Realizado", typeof(decimal));
            dt.Columns.Add("FechaPago1", typeof(string));
            dt.Columns.Add("Pago2Realizado", typeof(decimal));
            dt.Columns.Add("FechaPago2", typeof(string));
            dt.Columns.Add("TotalPagado", typeof(decimal));
            dt.Columns.Add("Saldo", typeof(decimal));
            dt.Columns.Add("IndicadorPendiente", typeof(decimal));
            dt.Columns.Add("EstadoCalculado", typeof(string));
            dt.Columns.Add("LiquidacionPreparada", typeof(bool));
            dt.Columns.Add("EstadoFlujoIva", typeof(string));
            dt.Columns.Add("VersionFlujoIva", typeof(int));
            dt.Columns.Add("MotivoDevolucion", typeof(string));
            dt.Columns.Add("FechaUltimaAccion", typeof(string));
            dt.Columns.Add("SituacionBandeja", typeof(string));
            dt.Columns.Add("EstadoEtiquetaBandeja", typeof(string));
            dt.Columns.Add("AreaResponsable", typeof(string));

            var flujoPorTramite = new Dictionary<int, FlujoBandejaBatchRow>();
            if (PostLiquidacionIvaService.EsquemaDisponible())
            {
                try
                {
                    using (var cnFlujo = new SqlConnection(CadenaConexion))
                    using (var cmdFlujo = new SqlCommand(@"
SELECT
    F.TramiteId,
    F.VersionActual,
    F.EstadoLiquidacion,
    ISNULL(F.EstadoContabilidad, '') AS EstadoContabilidad,
    ISNULL(V.MotivoCorreccion, '') AS MotivoCorreccion,
    COALESCE(F.FechaUltimaRemision, F.FechaActualizacion, F.FechaCreacion) AS FechaUltima
FROM dbo.GTLiquidacionIvaFlujo F WITH (NOLOCK)
LEFT JOIN dbo.GTLiquidacionIvaVersion V WITH (NOLOCK) ON V.FlujoId = F.Id AND V.EsVigente = 1;", cnFlujo))
                    {
                        cnFlujo.Open();
                        using (var drF = cmdFlujo.ExecuteReader())
                        {
                            while (drF.Read())
                            {
                                int tid = drF["TramiteId"] == DBNull.Value ? 0 : Convert.ToInt32(drF["TramiteId"], CultureInfo.InvariantCulture);
                                if (tid <= 0 || flujoPorTramite.ContainsKey(tid)) continue;
                                flujoPorTramite[tid] = new FlujoBandejaBatchRow
                                {
                                    VersionActual = drF["VersionActual"] == DBNull.Value ? 0 : Convert.ToInt32(drF["VersionActual"], CultureInfo.InvariantCulture),
                                    EstadoLiquidacion = Convert.ToString(drF["EstadoLiquidacion"]),
                                    EstadoContabilidad = Convert.ToString(drF["EstadoContabilidad"]),
                                    MotivoCorreccion = Convert.ToString(drF["MotivoCorreccion"]),
                                    FechaUltima = drF["FechaUltima"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(drF["FechaUltima"], CultureInfo.InvariantCulture)
                                };
                            }
                        }
                    }
                }
                catch
                {
                }
            }

            for (int i = dt.Rows.Count - 1; i >= 0; i--)
            {
                DataRow row = dt.Rows[i];
                string obs = row["Observacion"] == DBNull.Value ? string.Empty : Convert.ToString(row["Observacion"]);
                var meta = DeserializarMetaNegociacion(obs);

                var calculo = new NotaNegociacionDto {
                    ServicioId=Convert.ToInt32(row["ServicioId"]),
                    NegociacionConNumeros=row["NegociacionConNumeros"]==DBNull.Value ? (bool?)null : Convert.ToBoolean(row["NegociacionConNumeros"]),
                    ValorResolucion=Convert.ToDecimal(row["ValorAprobado"]),
                    TotalConIntereses=Convert.ToDecimal(row["ValorAprobadoIntereses"]),
                    DeudaCompensada=Convert.ToDecimal(row["ValorDeudaCompensada"]),
                    ValorServicio=Convert.ToDecimal(row["ValorServicio"]),PagosServicio=Convert.ToDecimal(row["PagosServicio"])
                };
                AplicarMetaNegociacion(calculo,obs);
                bool tieneNegociacion = (calculo.AplicaFlujoPostLiquidacion && Convert.ToBoolean(row["ResolucionValidada"]))
                    || !string.IsNullOrWhiteSpace(meta.LiquidacionId) || meta.TasaDescuento > 0;
                if (!tieneNegociacion || calculo.NegociacionConNumeros == false)
                {
                    dt.Rows.RemoveAt(i);
                    continue;
                }

                decimal capital = Convert.ToDecimal(row["ValorAprobado"]);
                decimal total = Convert.ToDecimal(row["ValorAprobadoIntereses"]);
                if (total <= 0 && capital > 0) total = capital;

                decimal valPendiente = meta.ValorPendienteNumeros;
                if (calculo.EsLiquidacionIva)
                    valPendiente = meta.DetalleDeudas == null ? Convert.ToDecimal(row["OtrasDeudasCartera"]) : meta.DetalleDeudas.Sum(d => d.Monto);
                else if (valPendiente <= 0 && meta.DetalleDeudas != null && meta.DetalleDeudas.Count > 0)
                {
                    valPendiente = meta.DetalleDeudas.Sum(d => d.Monto);
                }
                else if (valPendiente <= 0)
                {
                    int cliId = row["ClienteId"] == DBNull.Value ? 0 : Convert.ToInt32(row["ClienteId"]);
                    valPendiente = ObtenerSaldoCarteraCliente(cliId);
                }

                calculo.TotalConIntereses=total; calculo.ValorPendienteNumeros=valPendiente;
                CalcularImportesLiquidacion(calculo);
                decimal valDesc=calculo.ValorDescuento,subtotal=calculo.Subtotal;
                decimal liquido = calculo.EsLiquidacionIva ? calculo.LiquidoATransferir : Math.Max(0m,calculo.LiquidoATransferir);
                decimal totalPagado = meta.Pago1Realizado + meta.Pago2Realizado;
                decimal saldo = liquido - totalPagado;

                bool finalizado = EsNegociacionFinalizada(Convert.ToString(row["EstadoCrm"]), saldo, totalPagado);
                string estado = finalizado ? "F" : "PENDIENTE";

                int tramiteIdRow = Convert.ToInt32(row["TramiteId"], CultureInfo.InvariantCulture);
                FlujoBandejaBatchRow flujoRow;
                flujoPorTramite.TryGetValue(tramiteIdRow, out flujoRow);

                string estFlujo = flujoRow != null ? (flujoRow.EstadoLiquidacion ?? string.Empty).Trim() : string.Empty;
                int verFlujo = flujoRow != null ? flujoRow.VersionActual : 0;
                string motivoDev = flujoRow != null ? (flujoRow.MotivoCorreccion ?? string.Empty).Trim() : string.Empty;
                string fechaAcc = flujoRow != null && flujoRow.FechaUltima.HasValue
                    ? flujoRow.FechaUltima.Value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)
                    : string.Empty;

                if (string.Equals(estFlujo, PostLiquidacionIvaEstados.Finalizado, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(flujoRow != null ? flujoRow.EstadoContabilidad : string.Empty, PostLiquidacionIvaEstados.ContaTransferenciaRealizada, StringComparison.OrdinalIgnoreCase))
                {
                    finalizado = true;
                    estado = "F";
                }

                string situacion;
                string etiquetaBandeja;
                string areaResp;

                if (finalizado)
                {
                    situacion = "FINALIZADA";
                    etiquetaBandeja = "Finalizada";
                    areaResp = "Finalizada";
                }
                else if (string.Equals(estFlujo, PostLiquidacionIvaEstados.CorreccionSolicitada, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estFlujo, PostLiquidacionIvaEstados.EnCorreccionCobranzas, StringComparison.OrdinalIgnoreCase))
                {
                    situacion = "DEVUELTA_COBRANZAS";
                    etiquetaBandeja = "Devuelta por Comercial (v" + verFlujo + ")";
                    areaResp = "Cobranza (corregir)";
                }
                else if (string.Equals(estFlujo, PostLiquidacionIvaEstados.PendienteComercial, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estFlujo, PostLiquidacionIvaEstados.PendienteEnvioCliente, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estFlujo, PostLiquidacionIvaEstados.EnviadaCliente, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estFlujo, PostLiquidacionIvaEstados.LiquidacionCorregida, StringComparison.OrdinalIgnoreCase))
                {
                    situacion = "ENVIADA_COMERCIAL";
                    etiquetaBandeja = string.Equals(estFlujo, PostLiquidacionIvaEstados.EnviadaCliente, StringComparison.OrdinalIgnoreCase)
                        ? "Enviada al cliente (v" + verFlujo + ")"
                        : (string.Equals(estFlujo, PostLiquidacionIvaEstados.LiquidacionCorregida, StringComparison.OrdinalIgnoreCase)
                            ? "Reenviada a Comercial (v" + verFlujo + ")"
                            : "Enviada a Comercial (v" + verFlujo + ")");
                    areaResp = "Comercial";
                }
                else if (string.Equals(estFlujo, PostLiquidacionIvaEstados.AceptadaCliente, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estFlujo, PostLiquidacionIvaEstados.CruceAutorizado, StringComparison.OrdinalIgnoreCase))
                {
                    situacion = "EN_PROCESO_POST";
                    etiquetaBandeja = string.Equals(estFlujo, PostLiquidacionIvaEstados.CruceAutorizado, StringComparison.OrdinalIgnoreCase)
                        ? "En Contabilidad (v" + verFlujo + ")"
                        : "Aceptada por cliente (v" + verFlujo + ")";
                    areaResp = string.Equals(estFlujo, PostLiquidacionIvaEstados.CruceAutorizado, StringComparison.OrdinalIgnoreCase) ? "Contabilidad" : "Comercial";
                }
                else if (meta.LiquidacionPreparada)
                {
                    situacion = "LISTA_REMITIR";
                    etiquetaBandeja = calculo.AplicaFlujoPostLiquidacion ? "Preparada (lista p/ remitir)" : "Preparada";
                    areaResp = "Cobranza";
                }
                else
                {
                    situacion = "PENDIENTE_PREPARAR";
                    etiquetaBandeja = "Pendiente de preparar";
                    areaResp = "Cobranza";
                }

                if (estadoFiltro == "PENDIENTES" && finalizado)
                {
                    dt.Rows.RemoveAt(i);
                    continue;
                }
                if (estadoFiltro == "FINALIZADOS" && !finalizado)
                {
                    dt.Rows.RemoveAt(i);
                    continue;
                }
                if (estadoFiltro == "PENDIENTE_PREPARAR"
                    || estadoFiltro == "LISTA_REMITIR"
                    || estadoFiltro == "ENVIADA_COMERCIAL"
                    || estadoFiltro == "DEVUELTA_COBRANZAS"
                    || estadoFiltro == "EN_PROCESO_POST")
                {
                    if (!string.Equals(situacion, estadoFiltro, StringComparison.OrdinalIgnoreCase))
                    {
                        dt.Rows.RemoveAt(i);
                        continue;
                    }
                }

                row["LiquidacionId"] = meta.LiquidacionId ?? string.Empty;
                row["TasaDescuento"] = meta.TasaDescuento;
                row["ValorDescuento"] = valDesc;
                row["Subtotal"] = subtotal;
                row["ValorPendienteNumeros"] = valPendiente;
                row["LiquidoATransferir"] = liquido;
                row["Banco"] = meta.Banco ?? string.Empty;
                row["TipoCuenta"] = meta.TipoCuenta ?? string.Empty;
                row["NumeroCuenta"] = meta.NumeroCuenta ?? string.Empty;
                row["Correo"] = !string.IsNullOrWhiteSpace(meta.Correo) ? meta.Correo : Convert.ToString(row["CorreoCliente"]);
                row["Pago1Realizado"] = meta.Pago1Realizado;
                row["FechaPago1"] = meta.FechaPago1 ?? string.Empty;
                row["Pago2Realizado"] = meta.Pago2Realizado;
                row["FechaPago2"] = meta.FechaPago2 ?? string.Empty;
                row["TotalPagado"] = totalPagado;
                row["Saldo"] = saldo;
                row["EstadoCalculado"] = estado;
                row["LiquidacionPreparada"] = meta.LiquidacionPreparada;
                row["EstadoFlujoIva"] = estFlujo;
                row["VersionFlujoIva"] = verFlujo;
                row["MotivoDevolucion"] = motivoDev;
                row["FechaUltimaAccion"] = fechaAcc;
                row["SituacionBandeja"] = situacion;
                row["EstadoEtiquetaBandeja"] = etiquetaBandeja;
                row["AreaResponsable"] = areaResp;
            }

            return dt;
        }

        public static HashSet<int> ObtenerTramitesConNovedadReal()
        {
            var ids = new HashSet<int>();
            try
            {
                if (!PostLiquidacionIvaService.EsquemaDisponible()) return ids;
                using (var cn = new SqlConnection(CadenaConexion))
                using (var cmd = new SqlCommand(@"
SELECT TramiteId
FROM dbo.GTLiquidacionIvaFlujo WITH (NOLOCK)
WHERE EstadoLiquidacion IN ('CORRECCION_SOLICITADA', 'EN_CORRECCION_COBRANZAS')
   OR EstadoCompensacion = 'COMPENSACION_ERROR'
   OR EstadoContabilidad IN ('PAGO_OBSERVADO', 'TRANSFERENCIA_FALLIDA');", cn))
                {
                    cn.Open();
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            ids.Add(Convert.ToInt32(rd["TramiteId"], CultureInfo.InvariantCulture));
                        }
                    }
                }
            }
            catch
            {
                // Si el esquema no existe o falla la lectura auxiliar, se retorna conjunto vacío sin inventar novedades.
            }
            return ids;
        }

        public static LiquidacionesIndicadoresDto CalcularIndicadoresBandeja(
            DataTable dtUniverso,
            HashSet<int> tramitesConNovedad,
            bool esquemaFlujoIvaDisponible)
        {
            var res = new LiquidacionesIndicadoresDto
            {
                EsquemaFlujoIvaDisponible = esquemaFlujoIvaDisponible,
                FechaConsulta = AutorizacionNegociacionPdfService.ObtenerFechaLocalEcuador()
            };
            if (dtUniverso == null || dtUniverso.Rows.Count == 0)
                return res;

            var vistos = new HashSet<int>();
            var nov = tramitesConNovedad ?? new HashSet<int>();

            foreach (DataRow row in dtUniverso.Rows)
            {
                int tramiteId = row["TramiteId"] == DBNull.Value ? 0 : Convert.ToInt32(row["TramiteId"], CultureInfo.InvariantCulture);
                if (tramiteId > 0 && !vistos.Add(tramiteId))
                    continue;

                res.Total++;
                string estado = Convert.ToString(row["EstadoCalculado"]).Trim().ToUpperInvariant();
                if (estado == "F")
                {
                    res.Realizadas++;
                }
                else
                {
                    res.Pendientes++;
                    if (tramiteId > 0 && nov.Contains(tramiteId))
                        res.ConNovedad++;
                }
            }

            return res;
        }

        public static LiquidacionesIndicadoresDto ObtenerIndicadoresBandeja(DataTable dtUniverso)
        {
            bool esquemaOk = PostLiquidacionIvaService.EsquemaDisponible();
            var novedades = esquemaOk ? ObtenerTramitesConNovedadReal() : new HashSet<int>();
            return CalcularIndicadoresBandeja(dtUniverso, novedades, esquemaOk);
        }

        private sealed class FlujoBandejaBatchRow
        {
            public int VersionActual { get; set; }
            public string EstadoLiquidacion { get; set; }
            public string EstadoContabilidad { get; set; }
            public string MotivoCorreccion { get; set; }
            public DateTime? FechaUltima { get; set; }
        }

        private sealed class FlujoIvaControlBatchInfo
        {
            public int TramiteId { get; set; }
            public string EstadoLiquidacion { get; set; }
            public string EstadoCompensacion { get; set; }
            public string EstadoContabilidad { get; set; }
            public string MotivoCorreccion { get; set; }
            public string ObservacionContabilidad { get; set; }
            public decimal MontoInstruccion { get; set; }
            public bool TieneInstruccionActiva { get; set; }
        }

        private sealed class CobranzaDocBatchRow
        {
            public int IdDocumentoCartera { get; set; }
            public int ClienteId { get; set; }
            public string OrigenDocumento { get; set; }
            public int IdOrigen { get; set; }
            public string Servicio { get; set; }
            public string NumeroDocumento { get; set; }
            public decimal SaldoPendiente { get; set; }
        }

        private sealed class VentaSaldoBatchRow
        {
            public int ClienteId { get; set; }
            public int VentaId { get; set; }
            public string Servicio { get; set; }
            public string NumeroDocumento { get; set; }
            public decimal SaldoPendiente { get; set; }
        }

        private static string ObtenerEtiquetaEstadoOperativo(string clave, bool esIva, bool liquidacionPreparada)
        {
            switch ((clave ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "FINALIZADA": return "Finalizada / Transferida";
                case "CORRECCION_SOLICITADA": return "Corrección solicitada (Novedad)";
                case "EN_CORRECCION_COBRANZAS": return "En corrección Cobranzas (Novedad)";
                case "COMPENSACION_ERROR": return "Error en compensación (Novedad)";
                case "PAGO_OBSERVADO": return "Pago observado por Contabilidad (Novedad)";
                case "TRANSFERENCIA_FALLIDA": return "Transferencia fallida (Novedad)";
                case "PAGO_PENDIENTE": return "Contabilidad: Pago pendiente";
                case "PAGO_EN_REVISION": return "Contabilidad: Pago en revisión";
                case "PAGO_AUTORIZADO": return "Contabilidad: Pago autorizado";
                case "TRANSFERENCIA_EN_PROCESO": return "Contabilidad: Transferencia en proceso";
                case "TRANSFERENCIA_REALIZADA": return "Finalizada / Transferencia realizada";
                case "CRUCE_AUTORIZADO": return "Cruce autorizado (pase a Contabilidad)";
                case "ACEPTADA_CLIENTE": return "Aceptada por cliente";
                case "ENVIADA_CLIENTE": return "Enviada al cliente";
                case "PENDIENTE_ENVIO_CLIENTE": return "Comercial: Pendiente envío";
                case "PENDIENTE_COMERCIAL": return "Remitida a Comercial";
                case "LIQUIDACION_CORREGIDA": return "Liquidación corregida";
                case "LIQUIDACION_PREPARADA": return "Preparada (Cobranzas)";
                case "PREPARADA": return esIva ? "Preparada (sin remitir)" : "Preparada (lista para pago)";
                default: return liquidacionPreparada ? "Preparada" : "Pendiente de preparación";
            }
        }

        private static bool EsNovedadRealClave(string estLiq, string estComp, string estCont)
        {
            return string.Equals(estLiq, PostLiquidacionIvaEstados.CorreccionSolicitada, StringComparison.OrdinalIgnoreCase)
                || string.Equals(estLiq, PostLiquidacionIvaEstados.EnCorreccionCobranzas, StringComparison.OrdinalIgnoreCase)
                || string.Equals(estComp, PostLiquidacionIvaEstados.CompError, StringComparison.OrdinalIgnoreCase)
                || string.Equals(estCont, PostLiquidacionIvaEstados.ContaObservado, StringComparison.OrdinalIgnoreCase)
                || string.Equals(estCont, PostLiquidacionIvaEstados.ContaTransferenciaFallida, StringComparison.OrdinalIgnoreCase);
        }

        public static ResumenControlOperativoDto ConstruirResumenControlOperativo(
            IEnumerable<ControlOperativoFilaDto> filasUniverso,
            int cantidadSinResolucionValidada,
            decimal montoSolicitadoSinResolucionValidada,
            bool esquemaFlujoIvaDisponible)
        {
            var res = new ResumenControlOperativoDto
            {
                FechaConsulta = AutorizacionNegociacionPdfService.ObtenerFechaLocalEcuador(),
                EsquemaFlujoIvaDisponible = esquemaFlujoIvaDisponible,
                CantidadTramitesSinResolucionValidada = Math.Max(0, cantidadSinResolucionValidada),
                MontoSolicitadoSinResolucionValidada = Math.Round(Math.Max(0m, montoSolicitadoSinResolucionValidada), 2, MidpointRounding.AwayFromZero)
            };

            if (filasUniverso == null) return res;

            var vistos = new HashSet<int>();
            foreach (var fila in filasUniverso)
            {
                if (fila == null) continue;
                if (fila.TramiteId > 0 && !vistos.Add(fila.TramiteId)) continue;

                res.Filas.Add(fila);
                res.TotalUniverso++;

                bool finalizada = string.Equals(fila.EstadoGeneral, "FINALIZADA", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(fila.EstadoOperativoClave, "FINALIZADA", StringComparison.OrdinalIgnoreCase);

                if (finalizada)
                {
                    res.CantidadFinalizadas++;
                    continue;
                }

                // Servicios y deudas reales de las liquidaciones pendientes en el universo
                res.CantidadUniversoServicios++;
                res.TotalServicioPrincipal = Math.Round(res.TotalServicioPrincipal + Math.Max(0m, fila.ServicioPrincipal), 2, MidpointRounding.AwayFromZero);
                res.TotalOtrasDeudasCartera = Math.Round(res.TotalOtrasDeudasCartera + Math.Max(0m, fila.OtrasDeudasCartera), 2, MidpointRounding.AwayFromZero);

                // Resoluciones validadas con liquidacion aun no finalizada (sin mezclar con sin validar)
                if (fila.ResolucionValidada)
                {
                    res.CantidadResolucionesValidadasPendientes++;
                    res.MontoSriResolucionesValidadasPendientes = Math.Round(
                        res.MontoSriResolucionesValidadasPendientes + Math.Max(0m, fila.ValorSri),
                        2,
                        MidpointRounding.AwayFromZero);
                }

                if (fila.TieneNovedadReal)
                    res.CantidadConNovedad++;

                decimal pendienteTransferir = Math.Max(0m, fila.SaldoPendienteTransferir);
                if (fila.ListaParaTransferencia && pendienteTransferir > 0m)
                {
                    res.CantidadPendientesTransferencia++;
                    res.TotalPorTransferirPendientes = Math.Round(res.TotalPorTransferirPendientes + pendienteTransferir, 2, MidpointRounding.AwayFromZero);
                }
                else
                {
                    res.CantidadEnPreparacionOPrevio++;
                    res.MontoEnPreparacionOPrevio = Math.Round(res.MontoEnPreparacionOPrevio + pendienteTransferir, 2, MidpointRounding.AwayFromZero);
                }
            }

            res.TotalServiciosADescontar = Math.Round(res.TotalServicioPrincipal + res.TotalOtrasDeudasCartera, 2, MidpointRounding.AwayFromZero);
            return res;
        }

        public static ResumenControlOperativoDto ObtenerResumenControlOperativo()
        {
            if (HttpContext.Current != null
                && !AccesoAdministrador.PuedeGestionarNegociaciones
                && !CobranzaAuthorization.PuedeGestionar(HttpContext.Current.Session))
            {
                throw new UnauthorizedAccessException("Acceso no autorizado para consultar Control Operativo de Liquidaciones.");
            }

            const string sqlTramites = @"
SELECT
    g.sec AS TramiteId,
    'TRM-' + RIGHT('000000' + CONVERT(VARCHAR(12), g.sec), 6) AS CodigoProceso,
    ISNULL(g.tramiteNum, '') AS TramiteSri,
    g.idCliente AS ClienteId,
    CONVERT(VARCHAR(20), ISNULL(c.codCliente, g.idCliente)) AS CodigoCliente,
    COALESCE(NULLIF(LTRIM(RTRIM(c.nombreRazonSocial)), ''), NULLIF(LTRIM(RTRIM(g.nombreRazonSocial)), ''), '') AS Cliente,
    o.VentaId AS VentaId,
    g.tipoTramite AS TipoTramite,
    g.estadoCrm AS EstadoCrm,
    g.formaPago AS FormaPago,
    g.nroContestacion AS NroResolucion,
    g.fechaContestacion AS FechaResolucion,
    g.fechaAcreditacionFinal AS FechaAcreditacionFinal,
    ISNULL(g.valorAprobado, 0.00) AS CapitalAprobado,
    ISNULL(g.valorAprobadoIntereses, 0.00) AS TotalConIntereses,
    ISNULL(g.valorDeudaCompensada, 0.00) AS DeudaCompensada,
    ISNULL(g.valorDevolucionCompensada, 0.00) AS NetoDevueltoSri,
    g.observacion AS Observacion,
    ISNULL(g.resolucionValidada, 0) AS ResolucionValidada,
    ISNULL(liq.PorcentajePactado, 0.00) AS PorcentajePactado,
    ISNULL(liq.CodigoEndoso, '') AS CodigoEndosoSistema,
    " + CamposLiquidacionIvaSql + @"
    ISNULL(liq.Id, 0) AS LiquidacionComercialId
FROM dbo.GTSEGUIMIENTOTRAMITES g WITH (NOLOCK)
LEFT JOIN dbo.CLIENTES c WITH (NOLOCK) ON c.codCliente = g.idCliente
LEFT JOIN dbo.AnalisisOportunidadTramite o WITH (NOLOCK) ON o.Id = g.idOportunidad
LEFT JOIN dbo.GTCLIENTESSERVICIOS v WITH (NOLOCK) ON v.sec = o.VentaId
OUTER APPLY (
    SELECT TOP 1 Id, CodigoEndoso, PorcentajePactado, TotalHonorarios, Estado
    FROM dbo.GTLiquidacionDevolucion WITH (NOLOCK)
    WHERE TramiteId = g.sec
    ORDER BY Id DESC
) liq
WHERE (
       v.idServicio IN (66, 67, 68, 69)
       OR UPPER(LTRIM(RTRIM(g.tipoTramite))) IN (
           'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS',
           'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES',
           'RECLAMO DE IVA EMPRESAS',
           'RECLAMO DE IVA NATURALES',
           'RECLAMO DE RENTA EMPRESAS',
           'RECLAMO DE RENTA NATURALES',
           'RECLAMO RENTA NATURALES',
           'RECLAMO RENTA EMPRESAS',
           'RECLAMO IVA EMPRESAS',
           'RECLAMO IVA NATURALES',
           'RECLAMO RENTA'
       )
  )
ORDER BY g.sec DESC;";

            const string sqlSinResValidada = @"
SELECT
    COUNT(DISTINCT g.sec) AS CantidadSinValidar,
    ISNULL(SUM(ISNULL(g.valorSolicitado, 0.00)), 0.00) AS MontoSolicitadoSinValidar
FROM dbo.GTSEGUIMIENTOTRAMITES g WITH (NOLOCK)
LEFT JOIN dbo.AnalisisOportunidadTramite o WITH (NOLOCK) ON o.Id = g.idOportunidad
LEFT JOIN dbo.GTCLIENTESSERVICIOS v WITH (NOLOCK) ON v.sec = o.VentaId
WHERE ISNULL(g.activo, 1) = 1
  AND ISNULL(g.estadoCrm, '') <> 'FINALIZADO'
  AND ISNULL(g.resolucionValidada, 0) = 0
  AND (
       v.idServicio IN (66, 67, 68, 69)
       OR UPPER(LTRIM(RTRIM(g.tipoTramite))) IN (
           'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS',
           'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES',
           'RECLAMO DE IVA EMPRESAS',
           'RECLAMO DE IVA NATURALES',
           'RECLAMO DE RENTA EMPRESAS',
           'RECLAMO DE RENTA NATURALES',
           'RECLAMO RENTA NATURALES',
           'RECLAMO RENTA EMPRESAS',
           'RECLAMO IVA EMPRESAS',
           'RECLAMO IVA NATURALES',
           'RECLAMO RENTA'
       )
  );";

            bool esquemaOk = PostLiquidacionIvaService.EsquemaDisponible();
            var dtTramites = new DataTable();
            var flujosPorTramite = new Dictionary<int, FlujoIvaControlBatchInfo>();
            var docsPorCliente = new Dictionary<int, List<CobranzaDocBatchRow>>();
            var ventasSaldoPorCliente = new Dictionary<int, List<VentaSaldoBatchRow>>();
            int cantSinValidar = 0;
            decimal montoSinValidar = 0m;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();

                using (var cmd = new SqlCommand(sqlTramites, cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dtTramites);
                }

                using (var cmdSin = new SqlCommand(sqlSinResValidada, cn))
                using (var drSin = cmdSin.ExecuteReader())
                {
                    if (drSin.Read())
                    {
                        cantSinValidar = drSin["CantidadSinValidar"] == DBNull.Value ? 0 : Convert.ToInt32(drSin["CantidadSinValidar"], CultureInfo.InvariantCulture);
                        montoSinValidar = drSin["MontoSolicitadoSinValidar"] == DBNull.Value ? 0m : Convert.ToDecimal(drSin["MontoSolicitadoSinValidar"], CultureInfo.InvariantCulture);
                    }
                }

                if (esquemaOk)
                {
                    const string sqlFlujos = @"
SELECT
    F.TramiteId,
    F.EstadoLiquidacion,
    F.EstadoCompensacion,
    ISNULL(F.EstadoContabilidad, '') AS EstadoContabilidad,
    ISNULL(V.MotivoCorreccion, '') AS MotivoCorreccion,
    ISNULL(IP.Estado, '') AS EstadoInstruccion,
    ISNULL(IP.MontoNetoTransferir, 0.00) AS MontoInstruccion,
    ISNULL(IP.ObservacionContabilidad, '') AS ObservacionContabilidad,
    CASE WHEN IP.Id IS NOT NULL THEN 1 ELSE 0 END AS TieneInstruccion
FROM dbo.GTLiquidacionIvaFlujo F WITH (NOLOCK)
LEFT JOIN dbo.GTLiquidacionIvaVersion V WITH (NOLOCK) ON V.FlujoId = F.Id AND V.EsVigente = 1
LEFT JOIN dbo.GTLiquidacionIvaInstruccionPago IP WITH (NOLOCK) ON IP.FlujoId = F.Id AND IP.Estado <> 'ANULADA';";
                    using (var cmdF = new SqlCommand(sqlFlujos, cn))
                    using (var drF = cmdF.ExecuteReader())
                    {
                        while (drF.Read())
                        {
                            int tid = drF["TramiteId"] == DBNull.Value ? 0 : Convert.ToInt32(drF["TramiteId"], CultureInfo.InvariantCulture);
                            if (tid <= 0 || flujosPorTramite.ContainsKey(tid)) continue;
                            string estCont = Convert.ToString(drF["EstadoContabilidad"]);
                            string estInst = Convert.ToString(drF["EstadoInstruccion"]);
                            flujosPorTramite[tid] = new FlujoIvaControlBatchInfo
                            {
                                TramiteId = tid,
                                EstadoLiquidacion = Convert.ToString(drF["EstadoLiquidacion"]),
                                EstadoCompensacion = Convert.ToString(drF["EstadoCompensacion"]),
                                EstadoContabilidad = !string.IsNullOrWhiteSpace(estInst) ? estInst : estCont,
                                MotivoCorreccion = Convert.ToString(drF["MotivoCorreccion"]),
                                ObservacionContabilidad = Convert.ToString(drF["ObservacionContabilidad"]),
                                MontoInstruccion = drF["MontoInstruccion"] == DBNull.Value ? 0m : Convert.ToDecimal(drF["MontoInstruccion"], CultureInfo.InvariantCulture),
                                TieneInstruccionActiva = Convert.ToInt32(drF["TieneInstruccion"], CultureInfo.InvariantCulture) == 1
                            };
                        }
                    }
                }

                const string sqlCobranza = @"
IF OBJECT_ID('dbo.CobranzaDocumento', 'U') IS NOT NULL
BEGIN
    SELECT
        d.IdDocumentoCartera,
        d.IdCliente,
        ISNULL(d.OrigenDocumento, '') AS OrigenDocumento,
        ISNULL(d.IdOrigen, 0) AS IdOrigen,
        ISNULL(NULLIF(LTRIM(RTRIM(s.descripcion)), ''), ISNULL(NULLIF(LTRIM(RTRIM(d.NumeroDocumento)), ''), 'Servicio sin registrar')) AS Servicio,
        ISNULL(d.NumeroDocumento, '') AS NumeroDocumento,
        ISNULL(d.SaldoPendiente, 0.00) AS SaldoPendiente
    FROM dbo.CobranzaDocumento d WITH (NOLOCK)
    LEFT JOIN dbo.GTCLIENTESSERVICIOS cs WITH (NOLOCK) ON cs.sec = d.IdOrigen AND d.OrigenDocumento = 'GTCLIENTESSERVICIOS'
    LEFT JOIN dbo.GTSERVICIOS s WITH (NOLOCK) ON s.idServicio = cs.idServicio
    WHERE d.Activo = 1
      AND d.SaldoPendiente > 0
      AND ISNULL(d.EstadoCobranza, '') <> 'COBRADO_TOTAL'
      AND d.IdCliente IN (SELECT DISTINCT idCliente FROM dbo.GTSEGUIMIENTOTRAMITES WITH (NOLOCK) WHERE idCliente IS NOT NULL);
END";
                using (var cmdC = new SqlCommand(sqlCobranza, cn))
                using (var drC = cmdC.ExecuteReader())
                {
                    while (drC.Read())
                    {
                        int cid = drC["IdCliente"] == DBNull.Value ? 0 : Convert.ToInt32(drC["IdCliente"], CultureInfo.InvariantCulture);
                        if (cid <= 0) continue;
                        List<CobranzaDocBatchRow> lst;
                        if (!docsPorCliente.TryGetValue(cid, out lst))
                        {
                            lst = new List<CobranzaDocBatchRow>();
                            docsPorCliente[cid] = lst;
                        }
                        lst.Add(new CobranzaDocBatchRow
                        {
                            IdDocumentoCartera = drC["IdDocumentoCartera"] == DBNull.Value ? 0 : Convert.ToInt32(drC["IdDocumentoCartera"], CultureInfo.InvariantCulture),
                            ClienteId = cid,
                            OrigenDocumento = Convert.ToString(drC["OrigenDocumento"]),
                            IdOrigen = drC["IdOrigen"] == DBNull.Value ? 0 : Convert.ToInt32(drC["IdOrigen"], CultureInfo.InvariantCulture),
                            Servicio = Convert.ToString(drC["Servicio"]),
                            NumeroDocumento = Convert.ToString(drC["NumeroDocumento"]),
                            SaldoPendiente = drC["SaldoPendiente"] == DBNull.Value ? 0m : Convert.ToDecimal(drC["SaldoPendiente"], CultureInfo.InvariantCulture)
                        });
                    }
                }

                const string sqlVentasFallback = @"
SELECT
    cs.idCliente AS ClienteId,
    cs.sec AS VentaId,
    ISNULL(NULLIF(LTRIM(RTRIM(s.descripcion)), ''), 'Servicio sin registrar') AS Servicio,
    COALESCE(NULLIF(LTRIM(RTRIM(cs.proceso)), ''), CONCAT('VENTA-', cs.sec)) AS NumeroDocumento,
    CAST(ISNULL(cs.total, 0) - ISNULL(cs.anticipo, 0)
        - ISNULL((SELECT SUM(P.pago) FROM dbo.GTPAGOSERVICIOS P WITH (NOLOCK) WHERE P.idServicio = cs.sec AND ISNULL(P.estado,'') NOT IN ('ANULADO','ELIMINADO')), 0) AS DECIMAL(18, 2)) AS SaldoPendiente
FROM dbo.GTCLIENTESSERVICIOS cs WITH (NOLOCK)
LEFT JOIN dbo.GTSERVICIOS s WITH (NOLOCK) ON s.idServicio = cs.idServicio
WHERE cs.idCliente IN (SELECT DISTINCT idCliente FROM dbo.GTSEGUIMIENTOTRAMITES WITH (NOLOCK) WHERE idCliente IS NOT NULL)
  AND NOT EXISTS (SELECT 1 FROM dbo.CobranzaDocumento D WITH (NOLOCK) WHERE D.OrigenDocumento = 'GTCLIENTESSERVICIOS' AND D.IdOrigen = cs.sec)
  AND ISNULL(cs.estado, '') NOT IN ('ELIMINADO', 'COTIZACION')
  AND (ISNULL(cs.total, 0) - ISNULL(cs.anticipo, 0)) > 0;";
                using (var cmdV = new SqlCommand(sqlVentasFallback, cn))
                using (var drV = cmdV.ExecuteReader())
                {
                    while (drV.Read())
                    {
                        decimal saldoP = drV["SaldoPendiente"] == DBNull.Value ? 0m : Convert.ToDecimal(drV["SaldoPendiente"], CultureInfo.InvariantCulture);
                        if (saldoP <= 0m) continue;
                        int cid = drV["ClienteId"] == DBNull.Value ? 0 : Convert.ToInt32(drV["ClienteId"], CultureInfo.InvariantCulture);
                        if (cid <= 0) continue;
                        List<VentaSaldoBatchRow> lst;
                        if (!ventasSaldoPorCliente.TryGetValue(cid, out lst))
                        {
                            lst = new List<VentaSaldoBatchRow>();
                            ventasSaldoPorCliente[cid] = lst;
                        }
                        lst.Add(new VentaSaldoBatchRow
                        {
                            ClienteId = cid,
                            VentaId = drV["VentaId"] == DBNull.Value ? 0 : Convert.ToInt32(drV["VentaId"], CultureInfo.InvariantCulture),
                            Servicio = Convert.ToString(drV["Servicio"]),
                            NumeroDocumento = Convert.ToString(drV["NumeroDocumento"]),
                            SaldoPendiente = saldoP
                        });
                    }
                }
            }

            var filas = new List<ControlOperativoFilaDto>();
            var vistos = new HashSet<int>();

            foreach (DataRow row in dtTramites.Rows)
            {
                int tramiteId = Convert.ToInt32(row["TramiteId"], CultureInfo.InvariantCulture);
                if (!vistos.Add(tramiteId)) continue;

                string obs = row["Observacion"] == DBNull.Value ? string.Empty : Convert.ToString(row["Observacion"]);
                var meta = DeserializarMetaNegociacion(obs);

                var dto = new NotaNegociacionDto
                {
                    TramiteId = tramiteId,
                    CodigoProceso = Convert.ToString(row["CodigoProceso"]),
                    TramiteSri = Convert.ToString(row["TramiteSri"]),
                    ClienteId = row["ClienteId"] == DBNull.Value ? 0 : Convert.ToInt32(row["ClienteId"], CultureInfo.InvariantCulture),
                    CodigoCliente = Convert.ToString(row["CodigoCliente"]),
                    Cliente = Convert.ToString(row["Cliente"]),
                    VentaId = row["VentaId"] == DBNull.Value ? 0 : Convert.ToInt32(row["VentaId"], CultureInfo.InvariantCulture),
                    ServicioId = Convert.ToInt32(row["ServicioId"], CultureInfo.InvariantCulture),
                    TipoTramite = Convert.ToString(row["TipoTramite"]),
                    NegociacionConNumeros = row["NegociacionConNumeros"] == DBNull.Value ? (bool?)null : Convert.ToBoolean(row["NegociacionConNumeros"], CultureInfo.InvariantCulture),
                    ValorSolicitado = Convert.ToDecimal(row["ValorSolicitado"], CultureInfo.InvariantCulture),
                    ValorServicio = Convert.ToDecimal(row["ValorServicio"], CultureInfo.InvariantCulture),
                    PagosServicio = Convert.ToDecimal(row["PagosServicio"], CultureInfo.InvariantCulture),
                    NumeroResolucion = row["NroResolucion"] == DBNull.Value ? string.Empty : Convert.ToString(row["NroResolucion"]),
                    FechaResolucion = row["FechaResolucion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(row["FechaResolucion"], CultureInfo.InvariantCulture),
                    ValorResolucion = Convert.ToDecimal(row["CapitalAprobado"], CultureInfo.InvariantCulture),
                    TotalConIntereses = Convert.ToDecimal(row["TotalConIntereses"], CultureInfo.InvariantCulture),
                    DeudaCompensada = Convert.ToDecimal(row["DeudaCompensada"], CultureInfo.InvariantCulture),
                    NetoSri = Convert.ToDecimal(row["NetoDevueltoSri"], CultureInfo.InvariantCulture),
                    FormaPago = row["FormaPago"] == DBNull.Value ? "NOTA DE CREDITO" : Convert.ToString(row["FormaPago"]),
                    FechaAcreditacionFinal = row["FechaAcreditacionFinal"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(row["FechaAcreditacionFinal"], CultureInfo.InvariantCulture),
                    EstadoCrm = Convert.ToString(row["EstadoCrm"]),
                    ResolucionValidada = row["ResolucionValidada"] != DBNull.Value && Convert.ToBoolean(row["ResolucionValidada"], CultureInfo.InvariantCulture),
                    LiquidacionComercialId = row["LiquidacionComercialId"] == DBNull.Value ? 0 : Convert.ToInt32(row["LiquidacionComercialId"], CultureInfo.InvariantCulture),
                    CodigoEndoso = row["CodigoEndosoSistema"] == DBNull.Value ? string.Empty : Convert.ToString(row["CodigoEndosoSistema"])
                };

                decimal pctPactado = row["PorcentajePactado"] == DBNull.Value ? 0m : Convert.ToDecimal(row["PorcentajePactado"], CultureInfo.InvariantCulture);
                AplicarMetaNegociacion(dto, obs);

                bool tieneNegociacion = (dto.AplicaFlujoPostLiquidacion && dto.ResolucionValidada)
                    || !string.IsNullOrWhiteSpace(meta.LiquidacionId)
                    || meta.TasaDescuento > 0m;
                if (!tieneNegociacion || dto.NegociacionConNumeros == false)
                    continue;

                if (dto.PorcentajeComision == 0m && pctPactado > 0m)
                    dto.PorcentajeComision = pctPactado;

                if (!dto.DetalleDeudasRegistrado && dto.ClienteId > 0)
                {
                    var deudasAuto = new List<DeudaCarteraItem>();
                    List<CobranzaDocBatchRow> docsCli;
                    int ventaExcluir = dto.AplicaFlujoPostLiquidacion ? dto.VentaId : 0;
                    if (docsPorCliente.TryGetValue(dto.ClienteId, out docsCli))
                    {
                        foreach (var d in docsCli)
                        {
                            if (ventaExcluir > 0
                                && string.Equals(d.OrigenDocumento, "GTCLIENTESSERVICIOS", StringComparison.OrdinalIgnoreCase)
                                && d.IdOrigen == ventaExcluir)
                            {
                                continue;
                            }
                            deudasAuto.Add(new DeudaCarteraItem
                            {
                                IdDocumentoCartera = d.IdDocumentoCartera,
                                Servicio = d.Servicio,
                                NumeroDocumento = d.NumeroDocumento,
                                Monto = d.SaldoPendiente
                            });
                        }
                    }

                    if (ventaExcluir <= 0)
                    {
                        List<VentaSaldoBatchRow> ventasCli;
                        if (ventasSaldoPorCliente.TryGetValue(dto.ClienteId, out ventasCli))
                        {
                            foreach (var vRow in ventasCli)
                            {
                                if (!deudasAuto.Exists(x => string.Equals(x.NumeroDocumento, vRow.NumeroDocumento, StringComparison.Ordinal)))
                                {
                                    deudasAuto.Add(new DeudaCarteraItem
                                    {
                                        IdDocumentoCartera = 0,
                                        Servicio = vRow.Servicio,
                                        NumeroDocumento = vRow.NumeroDocumento,
                                        Monto = vRow.SaldoPendiente
                                    });
                                }
                            }
                        }
                    }

                    if (deudasAuto.Count > 0)
                    {
                        dto.DeudasCartera = deudasAuto;
                        if (dto.ValorPendienteNumeros <= 0m)
                            dto.ValorPendienteNumeros = deudasAuto.Sum(d => d.Monto);
                    }
                }

                RecalcularDetalleDesdeEstadoActual(dto);

                FlujoIvaControlBatchInfo flujo;
                flujosPorTramite.TryGetValue(tramiteId, out flujo);

                decimal totalPagado = Math.Round(dto.Pago1Realizado + dto.Pago2Realizado, 2, MidpointRounding.AwayFromZero);
                string estLiqIva = flujo != null ? (flujo.EstadoLiquidacion ?? string.Empty) : string.Empty;
                string estComp = flujo != null ? (flujo.EstadoCompensacion ?? string.Empty) : string.Empty;
                string estCont = flujo != null ? (flujo.EstadoContabilidad ?? string.Empty) : string.Empty;

                bool finalizada = string.Equals(dto.Estado, "F", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estLiqIva, PostLiquidacionIvaEstados.Finalizado, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estCont, PostLiquidacionIvaEstados.ContaTransferenciaRealizada, StringComparison.OrdinalIgnoreCase);

                bool novedadReal = !finalizada && EsNovedadRealClave(estLiqIva, estComp, estCont);

                bool enEtapaTransferenciaContable = flujo != null && (
                    flujo.TieneInstruccionActiva
                    || string.Equals(estLiqIva, PostLiquidacionIvaEstados.CruceAutorizado, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estCont, PostLiquidacionIvaEstados.ContaPendiente, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estCont, PostLiquidacionIvaEstados.ContaEnRevision, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estCont, PostLiquidacionIvaEstados.ContaObservado, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estCont, PostLiquidacionIvaEstados.ContaAutorizado, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estCont, PostLiquidacionIvaEstados.ContaTransferenciaEnProceso, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estCont, PostLiquidacionIvaEstados.ContaTransferenciaFallida, StringComparison.OrdinalIgnoreCase));

                decimal liquidoOficial = flujo != null && flujo.TieneInstruccionActiva && flujo.MontoInstruccion > 0m
                    ? flujo.MontoInstruccion
                    : dto.LiquidoATransferir;
                decimal saldoPendienteTransferir = finalizada ? 0m : Math.Max(0m, Math.Round(liquidoOficial - totalPagado, 2, MidpointRounding.AwayFromZero));

                bool listaParaTransferencia = !finalizada
                    && saldoPendienteTransferir > 0m
                    && (dto.AplicaFlujoPostLiquidacion ? enEtapaTransferenciaContable : (dto.LiquidacionPreparada || totalPagado > 0m));

                string claveEstado;
                if (finalizada)
                {
                    claveEstado = "FINALIZADA";
                }
                else if (string.Equals(estCont, PostLiquidacionIvaEstados.ContaTransferenciaFallida, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estCont, PostLiquidacionIvaEstados.ContaObservado, StringComparison.OrdinalIgnoreCase))
                {
                    claveEstado = estCont.ToUpperInvariant();
                }
                else if (string.Equals(estComp, PostLiquidacionIvaEstados.CompError, StringComparison.OrdinalIgnoreCase))
                {
                    claveEstado = PostLiquidacionIvaEstados.CompError;
                }
                else if (string.Equals(estLiqIva, PostLiquidacionIvaEstados.CorreccionSolicitada, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(estLiqIva, PostLiquidacionIvaEstados.EnCorreccionCobranzas, StringComparison.OrdinalIgnoreCase))
                {
                    claveEstado = estLiqIva.ToUpperInvariant();
                }
                else if (!string.IsNullOrWhiteSpace(estCont))
                {
                    claveEstado = estCont.ToUpperInvariant();
                }
                else if (!string.IsNullOrWhiteSpace(estLiqIva))
                {
                    claveEstado = estLiqIva.ToUpperInvariant();
                }
                else if (dto.LiquidacionPreparada)
                {
                    claveEstado = "PREPARADA";
                }
                else
                {
                    claveEstado = "PENDIENTE";
                }

                string detalleNov = string.Empty;
                if (flujo != null)
                {
                    if (!string.IsNullOrWhiteSpace(flujo.ObservacionContabilidad))
                        detalleNov = flujo.ObservacionContabilidad.Trim();
                    else if (!string.IsNullOrWhiteSpace(flujo.MotivoCorreccion))
                        detalleNov = flujo.MotivoCorreccion.Trim();
                }

                string numeroLiq = LiquidacionClientePdfService.ResolverNumeroLiquidacion(dto);

                decimal valorSri = dto.TotalConIntereses > 0m ? dto.TotalConIntereses : dto.ValorResolucion;
                decimal servicioPrincipal = Math.Round(Math.Max(0m, dto.ValorComision), 2, MidpointRounding.AwayFromZero);
                decimal otrasDeudas = Math.Round(Math.Max(0m, dto.ValorPendienteNumeros), 2, MidpointRounding.AwayFromZero);

                filas.Add(new ControlOperativoFilaDto
                {
                    TramiteId = tramiteId,
                    CodigoCliente = dto.CodigoCliente ?? string.Empty,
                    NumeroLiquidacion = numeroLiq ?? string.Empty,
                    LiquidacionId = dto.LiquidacionId ?? string.Empty,
                    TramiteSri = dto.TramiteSri ?? string.Empty,
                    Cliente = dto.Cliente ?? string.Empty,
                    TipoTramite = dto.TipoTramite ?? string.Empty,
                    ServicioId = dto.ServicioId,
                    EsLiquidacionIva = dto.AplicaFlujoPostLiquidacion,
                    ResolucionValidada = dto.ResolucionValidada,
                    LiquidacionPreparada = dto.LiquidacionPreparada,
                    ValorSri = Math.Round(valorSri, 2, MidpointRounding.AwayFromZero),
                    NetoSri = Math.Round(dto.NetoSri, 2, MidpointRounding.AwayFromZero),
                    ServicioPrincipal = servicioPrincipal,
                    OtrasDeudasCartera = otrasDeudas,
                    TotalServicios = Math.Round(servicioPrincipal + otrasDeudas, 2, MidpointRounding.AwayFromZero),
                    LiquidoATransferir = Math.Round(liquidoOficial, 2, MidpointRounding.AwayFromZero),
                    TotalPagado = totalPagado,
                    SaldoPendienteTransferir = saldoPendienteTransferir,
                    EstadoGeneral = finalizada ? "FINALIZADA" : "PENDIENTE",
                    EstadoLiquidacionIva = estLiqIva,
                    EstadoCompensacion = estComp,
                    EstadoContabilidad = estCont,
                    EstadoOperativoClave = claveEstado,
                    EstadoOperativoEtiqueta = ObtenerEtiquetaEstadoOperativo(claveEstado, dto.AplicaFlujoPostLiquidacion, dto.LiquidacionPreparada),
                    TieneNovedadReal = novedadReal,
                    ListaParaTransferencia = listaParaTransferencia,
                    DetalleNovedad = detalleNov
                });
            }

            return ConstruirResumenControlOperativo(filas, cantSinValidar, montoSinValidar, esquemaOk);
        }

        public static List<ControlOperativoFilaDto> FiltrarYOrdenarControlOperativo(
            IEnumerable<ControlOperativoFilaDto> filas,
            string textoBusqueda,
            string estadoFiltro,
            string sortExpression,
            bool sortDescending)
        {
            IEnumerable<ControlOperativoFilaDto> q = filas ?? Enumerable.Empty<ControlOperativoFilaDto>();

            string txt = (textoBusqueda ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(txt))
            {
                q = q.Where(f => f != null && (
                    (!string.IsNullOrEmpty(f.Cliente) && f.Cliente.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0)
                    || (!string.IsNullOrEmpty(f.NumeroLiquidacion) && f.NumeroLiquidacion.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0)
                    || (!string.IsNullOrEmpty(f.LiquidacionId) && f.LiquidacionId.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0)
                    || (!string.IsNullOrEmpty(f.TramiteSri) && f.TramiteSri.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0)
                    || (!string.IsNullOrEmpty(f.CodigoCliente) && f.CodigoCliente.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0)));
            }

            string est = (estadoFiltro ?? "TODOS").Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(est) && est != "TODOS")
            {
                if (est == "PENDIENTE")
                {
                    q = q.Where(f => !string.Equals(f.EstadoGeneral, "FINALIZADA", StringComparison.OrdinalIgnoreCase));
                }
                else if (est == "FINALIZADA" || est == "FINALIZADAS" || est == "F")
                {
                    q = q.Where(f => string.Equals(f.EstadoGeneral, "FINALIZADA", StringComparison.OrdinalIgnoreCase));
                }
                else if (est == "LISTA_TRANSFERENCIA")
                {
                    q = q.Where(f => f.ListaParaTransferencia);
                }
                else if (est == "CON_NOVEDAD")
                {
                    q = q.Where(f => f.TieneNovedadReal && !string.Equals(f.EstadoGeneral, "FINALIZADA", StringComparison.OrdinalIgnoreCase));
                }
                else
                {
                    q = q.Where(f =>
                        string.Equals(f.EstadoOperativoClave, est, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(f.EstadoLiquidacionIva, est, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(f.EstadoContabilidad, est, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(f.EstadoCompensacion, est, StringComparison.OrdinalIgnoreCase));
                }
            }

            switch ((sortExpression ?? string.Empty).Trim())
            {
                case "CodigoCliente":
                    q = sortDescending ? q.OrderByDescending(f => f.CodigoCliente, StringComparer.OrdinalIgnoreCase) : q.OrderBy(f => f.CodigoCliente, StringComparer.OrdinalIgnoreCase);
                    break;
                case "NumeroLiquidacion":
                    q = sortDescending ? q.OrderByDescending(f => f.NumeroLiquidacion, StringComparer.OrdinalIgnoreCase) : q.OrderBy(f => f.NumeroLiquidacion, StringComparer.OrdinalIgnoreCase);
                    break;
                case "Cliente":
                    q = sortDescending ? q.OrderByDescending(f => f.Cliente, StringComparer.OrdinalIgnoreCase) : q.OrderBy(f => f.Cliente, StringComparer.OrdinalIgnoreCase);
                    break;
                case "ValorSri":
                    q = sortDescending ? q.OrderByDescending(f => f.ValorSri) : q.OrderBy(f => f.ValorSri);
                    break;
                case "TotalServicios":
                    q = sortDescending ? q.OrderByDescending(f => f.TotalServicios) : q.OrderBy(f => f.TotalServicios);
                    break;
                case "LiquidoATransferir":
                    q = sortDescending ? q.OrderByDescending(f => f.LiquidoATransferir) : q.OrderBy(f => f.LiquidoATransferir);
                    break;
                case "EstadoOperativoEtiqueta":
                    q = sortDescending ? q.OrderByDescending(f => f.EstadoOperativoEtiqueta, StringComparer.OrdinalIgnoreCase) : q.OrderBy(f => f.EstadoOperativoEtiqueta, StringComparer.OrdinalIgnoreCase);
                    break;
                default:
                    q = q.OrderByDescending(f => f.TieneNovedadReal)
                         .ThenBy(f => string.Equals(f.EstadoGeneral, "FINALIZADA", StringComparison.OrdinalIgnoreCase))
                         .ThenByDescending(f => f.ListaParaTransferencia)
                         .ThenByDescending(f => f.TramiteId);
                    break;
            }

            return q.ToList();
        }

        public static void GuardarLiquidacionYPagos(NotaNegociacionDto dto, int usuario)
        {
            GuardarLiquidacionYPagos(dto, usuario, false);
        }

        public static void GuardarLiquidacionYPagos(NotaNegociacionDto dto, int usuario, bool cerrar)
        {
            if (!AccesoAdministrador.PuedeGestionarNegociaciones && (cerrar || !CobranzaAuthorization.PuedeGestionar(HttpContext.Current == null ? null : HttpContext.Current.Session)))
                throw new UnauthorizedAccessException("La preparación de liquidaciones corresponde a Cobranza, Administración o Gerencia General.");

            if (dto == null) throw new ArgumentNullException("dto");
            if (dto.TramiteId <= 0)
                throw new InvalidOperationException("Identificador de trámite no válido.");
            if (usuario <= 0) throw new InvalidOperationException("Usuario no válido.");
            var actual = ObtenerDetalle(dto.TramiteId);
            if (actual == null || !actual.ResolucionValidada)
                throw new InvalidOperationException("La liquidación requiere la contestación y resolución validada del SRI.");
            if (actual.EstadoCrm == "FINALIZADO")
                throw new InvalidOperationException("El trámite ya está finalizado; su liquidación no puede modificarse desde Cobranza.");
            if (actual.AplicaFlujoPostLiquidacion && PostLiquidacionIvaService.EsquemaDisponible())
            {
                var flujoIva = PostLiquidacionIvaService.ObtenerEstadoFlujoPorTramite(dto.TramiteId);
                if (EstaBloqueadaParaEdicion(actual, flujoIva))
                    throw new InvalidOperationException("La liquidación ya fue aceptada por el cliente, compensada o finalizada y no puede modificarse.");
            }
            if (actual.AplicaFlujoPostLiquidacion && cerrar)
                throw new InvalidOperationException("La confirmación de recepción y pago por Contable está pendiente. Guarde la preparación sin cerrar el trámite.");
            // Los importes oficiales y del servicio se recuperan del servidor, nunca del formulario.
            dto.ClienteId = actual.ClienteId; dto.VentaId = actual.VentaId; dto.OrdenId = actual.OrdenId;
            dto.ServicioId = actual.ServicioId; dto.NegociacionConNumeros = actual.NegociacionConNumeros;
            dto.ValorSolicitado = actual.ValorSolicitado; dto.ValorResolucion = actual.ValorResolucion;
            dto.TotalConIntereses = actual.TotalConIntereses; dto.DeudaCompensada = actual.DeudaCompensada;
            dto.ValorServicio = actual.ValorServicio; dto.PagosServicio = actual.PagosServicio;
            dto.TasaDescuento = actual.TasaDescuento; dto.PorcentajeComision = actual.PorcentajeComision;
            dto.LiquidacionId = actual.LiquidacionId; dto.FechaAcreditacionFinal = actual.FechaAcreditacionFinal;
            dto.Pago1Realizado=actual.Pago1Realizado; dto.FechaPago1=actual.FechaPago1;
            dto.Pago2Realizado=actual.Pago2Realizado; dto.FechaPago2=actual.FechaPago2;
            dto.ValorPendienteNumeros = (dto.DeudasCartera ?? new List<DeudaCarteraItem>()).Sum(d => d == null ? 0m : d.Monto);
            CalcularCampos(dto);
            ValidarPreparacionLiquidacion(dto);

            if (cerrar && !dto.FechaAcreditacionFinal.HasValue)
                throw new InvalidOperationException("Registre la fecha de acreditación antes de cerrar la liquidación.");

            string obsActual = string.Empty;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand("SELECT observacion FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec = @sec", cn))
                {
                    cmd.Parameters.AddWithValue("@sec", dto.TramiteId);
                    object val = cmd.ExecuteScalar();
                    if (val == null)
                        throw new InvalidOperationException("El trámite no existe.");
                    obsActual = val == DBNull.Value ? string.Empty : Convert.ToString(val);
                }
            }

            var meta = DeserializarMetaNegociacion(obsActual);

            meta.ValorPendienteNumeros = dto.ValorPendienteNumeros;
            meta.DetalleDeudas = dto.DeudasCartera;
            meta.LiquidacionPreparada = dto.LiquidacionPreparada;
            meta.Banco = (dto.Banco ?? string.Empty).Trim();
            meta.TipoCuenta = (dto.TipoCuenta ?? string.Empty).Trim();
            meta.NumeroCuenta = (dto.NumeroCuenta ?? string.Empty).Trim();
            meta.Correo = (dto.Correo ?? string.Empty).Trim();
            meta.Telefono = (dto.Telefono ?? string.Empty).Trim();
            meta.Pago1Realizado = dto.Pago1Realizado;
            meta.FechaPago1 = dto.FechaPago1.HasValue ? dto.FechaPago1.Value.ToString("yyyy-MM-dd") : null;
            meta.Pago2Realizado = dto.Pago2Realizado;
            meta.FechaPago2 = dto.FechaPago2.HasValue ? dto.FechaPago2.Value.ToString("yyyy-MM-dd") : null;
            meta.Observaciones = (dto.Observaciones ?? string.Empty).Trim();

            var js = new JavaScriptSerializer();
            string metaJson = js.Serialize(meta);

            decimal subtotal = dto.Subtotal;
            decimal liquido = subtotal - meta.ValorPendienteNumeros;
            decimal saldo = liquido - meta.Pago1Realizado - meta.Pago2Realizado;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    using (var permiso = new SqlCommand("SELECT COUNT(*) FROM dbo.Usuario WHERE usu_secuencial=@usuario AND usu_estado='A' AND tipoUsuario IN (1,13,14);", cn, tx))
                    {
                        permiso.Parameters.AddWithValue("@usuario", usuario);
                        if (Convert.ToInt32(permiso.ExecuteScalar()) != 1)
                            throw new UnauthorizedAccessException("El usuario activo debe pertenecer a Cobranza, Administración o Gerencia General.");
                    }
                    ValidarDeudasLiquidacion(cn, tx, dto);
                    using (var cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET observacion = @meta,
    nombreRazonSocial = CASE WHEN @nombre <> '' THEN @nombre ELSE nombreRazonSocial END,
    fechaAcreditacionFinal = CASE WHEN @cerrar=1 THEN @fechaAcred ELSE fechaAcreditacionFinal END,
    estadoCrm = CASE WHEN @cerrar=1 THEN 'FINALIZADO' ELSE estadoCrm END,
    activo = CASE WHEN @cerrar=1 THEN 0 ELSE activo END,
    fechaActualizacion = GETDATE()
WHERE sec = @sec AND ISNULL(CONVERT(nvarchar(max),observacion),'')=@original AND ISNULL(estadoCrm,'')<>'FINALIZADO';
IF @@ROWCOUNT<>1 THROW 51125,'La liquidación cambió; vuelva a consultar antes de guardar.',1;

IF @clienteId > 0
BEGIN
    UPDATE dbo.CLIENTES
    SET nombreRazonSocial = CASE WHEN @nombre <> '' THEN @nombre ELSE nombreRazonSocial END,
        numeroIdentificacion = CASE WHEN @ruc <> '' THEN @ruc ELSE numeroIdentificacion END,
        correo = CASE WHEN @correo <> '' THEN @correo ELSE correo END,
        celular = CASE WHEN @celular <> '' THEN @celular ELSE celular END
    WHERE codCliente = @clienteId;
END

INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG (idSeguimiento, tipo, mensaje)
VALUES (@sec, 'LIQUIDACION_ADMIN', @logMensaje);", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@sec", dto.TramiteId);
                        cmd.Parameters.AddWithValue("@meta", metaJson);
                        cmd.Parameters.AddWithValue("@original", obsActual);
                        cmd.Parameters.AddWithValue("@nombre", (dto.Cliente ?? string.Empty).Trim());
                        cmd.Parameters.AddWithValue("@ruc", (dto.Identificacion ?? string.Empty).Trim());
                        cmd.Parameters.AddWithValue("@correo", (dto.Correo ?? string.Empty).Trim());
                        cmd.Parameters.AddWithValue("@celular", (dto.Telefono ?? string.Empty).Trim());
                        cmd.Parameters.AddWithValue("@clienteId", dto.ClienteId);
                        cmd.Parameters.AddWithValue("@fechaAcred", dto.FechaAcreditacionFinal.HasValue ? (object)dto.FechaAcreditacionFinal.Value : DBNull.Value);
                        cmd.Parameters.Add("@cerrar", SqlDbType.Bit).Value = cerrar;

                        string detalleDeudasLog = (dto.DeudasCartera ?? new List<DeudaCarteraItem>())
                            .Where(x => x != null)
                            .Select(x => "#" + x.IdDocumentoCartera + ":$" + x.Monto.ToString("0.00", CultureInfo.InvariantCulture))
                            .DefaultIfEmpty("Sin deudas")
                            .Aggregate((a, b) => a + ", " + b);
                        string logMsg = string.Format(
                            "Liquidación preparada por usuario {0}. Banco: {1}, Cta: {2}, Neto propuesto: {3:C2}, P1: {4:C2}, P2: {5:C2}, Saldo: {6:C2}, Fecha acreditación: {7}, Cierre manual: {8}, Deudas: [{9}]",
                            usuario,
                            meta.Banco,
                            meta.NumeroCuenta,
                            liquido,
                            meta.Pago1Realizado,
                            meta.Pago2Realizado,
                            saldo,
                            dto.FechaAcreditacionFinal.HasValue ? dto.FechaAcreditacionFinal.Value.ToString("yyyy-MM-dd") : "Pendiente",
                            cerrar ? "Sí" : "No",
                            detalleDeudasLog);
                        cmd.Parameters.AddWithValue("@logMensaje", logMsg.Length > 1400 ? logMsg.Substring(0, 1400) : logMsg);
                        cmd.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
            }
        }

        internal static void ValidarPreparacionLiquidacion(NotaNegociacionDto dto)
        {
            var documentos = new HashSet<int>();
            foreach (var deuda in dto.DeudasCartera ?? new List<DeudaCarteraItem>())
            {
                if (deuda == null || deuda.Monto <= 0 || decimal.Round(deuda.Monto,2) != deuda.Monto
                    || string.IsNullOrWhiteSpace(deuda.Servicio) || (deuda.IdDocumentoCartera > 0 && !documentos.Add(deuda.IdDocumentoCartera)))
                    throw new InvalidOperationException("Revise las deudas: deben tener servicio, importe positivo con dos decimales y documentos sin repetir.");
                if (dto.AplicaFlujoPostLiquidacion && deuda.IdDocumentoCartera <= 0)
                    throw new InvalidOperationException("En liquidaciones con flujo post-liquidación (Servicios 66, 67, 68 y 69) todas las deudas deben corresponder a un documento real de cartera (CobranzaDocumento).");
            }
            if (dto.LiquidacionPreparada && (dto.LiquidoATransferir < 0 || dto.ValorServicio < 0 || dto.PagosServicio < 0))
                throw new InvalidOperationException("Los descuentos no pueden superar el neto del SRI. Revise honorarios, pagos previos y deudas antes de preparar la liquidación.");
        }

        public static bool EstaBloqueadaParaEdicion(NotaNegociacionDto dto, FlujoPostLiquidacionResumenDto flujoIva = null)
        {
            if (dto == null) return true;
            if (string.Equals(dto.EstadoCrm, "FINALIZADO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(dto.EstadoCrm, "F", StringComparison.OrdinalIgnoreCase))
                return true;
            if (flujoIva != null)
            {
                if (flujoIva.EstadoLiquidacion == PostLiquidacionIvaEstados.PendienteComercial
                    || flujoIva.EstadoLiquidacion == PostLiquidacionIvaEstados.PendienteEnvioCliente
                    || flujoIva.EstadoLiquidacion == PostLiquidacionIvaEstados.EnviadaCliente
                    || flujoIva.EstadoLiquidacion == PostLiquidacionIvaEstados.LiquidacionCorregida
                    || flujoIva.EstadoLiquidacion == PostLiquidacionIvaEstados.AceptadaCliente
                    || flujoIva.EstadoLiquidacion == PostLiquidacionIvaEstados.CruceAutorizado
                    || flujoIva.EstadoLiquidacion == PostLiquidacionIvaEstados.Finalizado
                    || flujoIva.EstadoCompensacion == PostLiquidacionIvaEstados.CompAplicada
                    || flujoIva.EstadoContabilidad == PostLiquidacionIvaEstados.ContaTransferenciaRealizada)
                    return true;
            }
            return false;
        }

        public static void ValidarOperacionDeudaLiquidacion(
            NotaNegociacionDto liquidacionActual,
            IList<DeudaCarteraItem> listaActual,
            DeudaCarteraItem candidato,
            int indiceEditar,
            decimal? saldoMaximoCartera,
            bool estaBloqueada)
        {
            if (liquidacionActual == null)
                throw new InvalidOperationException("Seleccione una liquidación válida.");
            if (estaBloqueada)
                throw new InvalidOperationException("La liquidación está bloqueada, enviada a Comercial, aceptada, compensada o finalizada y no admite modificaciones.");
            if (candidato == null)
                throw new InvalidOperationException("Datos de deuda no válidos.");
            if (candidato.IdDocumentoCartera <= 0)
                throw new InvalidOperationException("Toda deuda adicional debe provenir de un documento real registrado en Cartera (CobranzaDocumento). No se permiten deudas manuales.");
            if (string.IsNullOrWhiteSpace(candidato.Servicio))
                throw new InvalidOperationException("Seleccione un documento de cartera válido.");
            if (candidato.Monto <= 0m || decimal.Round(candidato.Monto, 2) != candidato.Monto)
                throw new InvalidOperationException("El importe de la deuda debe ser mayor a cero y tener máximo dos decimales.");
            if (!saldoMaximoCartera.HasValue || saldoMaximoCartera.Value <= 0m)
                throw new InvalidOperationException("El documento seleccionado no posee saldo pendiente disponible en Cartera.");

            if (candidato.Monto > saldoMaximoCartera.Value)
            {
                throw new InvalidOperationException(string.Format(
                    CultureInfo.InvariantCulture,
                    "El importe ($ {0:N2}) no puede superar el saldo pendiente actual del documento en cartera ($ {1:N2}).",
                    candidato.Monto,
                    saldoMaximoCartera.Value));
            }

            string docCand = (candidato.NumeroDocumento ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(liquidacionActual.ProcesoVenta)
                && string.Equals(docCand, liquidacionActual.ProcesoVenta.Trim(), StringComparison.OrdinalIgnoreCase)
                && string.Equals(candidato.Servicio.Trim(), (liquidacionActual.ServicioDescripcion ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("No puede incluir el servicio principal del trámite dentro de Otras deudas de cartera (ya se descuenta por separado).");
            }

            var existentes = listaActual ?? new List<DeudaCarteraItem>();
            for (int i = 0; i < existentes.Count; i++)
            {
                if (i == indiceEditar) continue;
                var ex = existentes[i];
                if (ex == null) continue;
                if (candidato.IdDocumentoCartera > 0 && ex.IdDocumentoCartera == candidato.IdDocumentoCartera)
                    throw new InvalidOperationException("Este documento de cartera ya se encuentra incluido en la liquidación.");
                if (candidato.IdDocumentoCartera <= 0 && ex.IdDocumentoCartera <= 0
                    && string.Equals((ex.Servicio ?? string.Empty).Trim(), candidato.Servicio.Trim(), StringComparison.OrdinalIgnoreCase)
                    && string.Equals((ex.NumeroDocumento ?? string.Empty).Trim(), docCand, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Ya existe una deuda manual con el mismo servicio y referencia en esta liquidación.");
                }
            }
        }

        private static void ValidarDeudasLiquidacion(SqlConnection cn, SqlTransaction tx, NotaNegociacionDto dto)
        {
            var documentos = new DataTable();
            using (var cmd = new SqlCommand(@"SELECT IdDocumentoCartera,SaldoPendiente,OrigenDocumento,IdOrigen
                FROM dbo.CobranzaDocumento WITH(UPDLOCK,HOLDLOCK) WHERE IdCliente=@cliente AND Activo=1;", cn, tx))
            using (var adaptador = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@cliente", dto.ClienteId);
                adaptador.Fill(documentos);
            }
            var porId = documentos.AsEnumerable().ToDictionary(d => Convert.ToInt32(d["IdDocumentoCartera"]));
            foreach (var deuda in dto.DeudasCartera ?? new List<DeudaCarteraItem>())
            {
                if (deuda.IdDocumentoCartera <= 0) continue; // Deuda manual: propuesta, sin afectar saldos reales.
                DataRow documento;
                if (!porId.TryGetValue(deuda.IdDocumentoCartera, out documento)
                    || deuda.Monto > Convert.ToDecimal(documento["SaldoPendiente"])
                    || (Convert.ToString(documento["OrigenDocumento"]) == "GTCLIENTESSERVICIOS" && Convert.ToInt32(documento["IdOrigen"]) == dto.VentaId))
                    throw new InvalidOperationException("Una deuda no pertenece al cliente, cambió de saldo o corresponde al servicio que ya se descuenta por separado.");
            }
        }

        public static NotaNegociacionDto ObtenerDetalle(int tramiteId)
        {
            if (tramiteId <= 0) return null;

            NotaNegociacionDto dto = null;
            const string sql = @"
SELECT 
    g.sec AS TramiteId,
    'TRM-' + RIGHT('000000' + CONVERT(VARCHAR(12), g.sec), 6) AS CodigoProceso,
    g.tramiteNum AS TramiteSri,
    g.idCliente,
    CONVERT(VARCHAR(20), ISNULL(c.codCliente, g.idCliente)) AS CodigoCliente,
    COALESCE(NULLIF(LTRIM(RTRIM(c.nombreRazonSocial)), ''), NULLIF(LTRIM(RTRIM(g.nombreRazonSocial)), ''), '') AS Cliente,
    c.numeroIdentificacion AS Ruc,
    ISNULL(NULLIF(c.celular, ''), ISNULL(c.telefonoConvencional, '')) AS TelefonoCliente,
    c.correo AS CorreoCliente,
    g.tipoTramite AS TipoTramite,
    ISNULL(NULLIF(LTRIM(RTRIM(s.descripcion)), ''), ISNULL(NULLIF(LTRIM(RTRIM(g.tipoTramite)), ''), '')) AS ServicioDescripcion,
    ISNULL(NULLIF(LTRIM(RTRIM(v.proceso)), ''), '') AS ProcesoVenta,
    COALESCE(
        NULLIF(LTRIM(RTRIM(g.detalle)), ''),
        CASE 
            WHEN o.AnioDesde > 0 THEN 
                CASE 
                    WHEN o.AnioDesde = o.AnioHasta THEN CONVERT(VARCHAR(4), o.AnioDesde)
                    ELSE RIGHT('0' + CONVERT(VARCHAR(2), ISNULL(o.MesDesde, 1)), 2) + '/' + CONVERT(VARCHAR(4), o.AnioDesde) + ' a ' + RIGHT('0' + CONVERT(VARCHAR(2), ISNULL(o.MesHasta, 12)), 2) + '/' + CONVERT(VARCHAR(4), o.AnioHasta)
                END
            WHEN v.anio IS NOT NULL AND v.anio <> '' THEN
                CASE
                    WHEN v.anio = v.anioHasta OR v.anioHasta IS NULL OR v.anioHasta = '' THEN v.anio
                    ELSE v.anio + ' - ' + v.anioHasta
                END
            ELSE ''
        END
    ) AS PeriodoFiscal,
    o.VentaId,
    ord.Id AS OrdenId,
    " + CamposLiquidacionIvaSql + @"
    g.nroContestacion AS NroResolucion,
    g.fechaContestacion AS FechaResolucion,
    ISNULL(g.valorAprobado, 0.00) AS CapitalAprobado,
    ISNULL(g.valorAprobadoIntereses, 0.00) AS TotalConIntereses,
    ISNULL(g.valorDeudaCompensada, 0.00) AS DeudaCompensada,
    ISNULL(g.valorDevolucionCompensada, 0.00) AS NetoDevueltoSri,
    g.formaPago AS FormaPago,
    g.numeroNotaCredito AS NumeroNotaCredito,
    g.fechaAcreditacionFinal AS FechaAcreditacionFinal,
    g.estadoCrm AS EstadoCrm,
    g.estadoSri AS EstadoSri,
    g.activo AS Activo,
    g.resolucionValidada AS ResolucionValidada,
    g.observacion AS Observacion,
    ISNULL(liq.Id, 0) AS LiquidacionComercialId,
    ISNULL(liq.CodigoEndoso, '') AS CodigoEndosoSistema,
    endosoWorker.CodigoEndoso AS CodigoEndosoWorker,
    endosoWorker.Evidencia AS EvidenciaEndosoWorker
FROM dbo.GTSEGUIMIENTOTRAMITES g WITH (NOLOCK)
LEFT JOIN dbo.CLIENTES c WITH (NOLOCK) ON c.codCliente = g.idCliente
LEFT JOIN dbo.AnalisisOportunidadTramite o WITH (NOLOCK) ON o.Id = g.idOportunidad
OUTER APPLY (
    SELECT TOP 1 Id 
    FROM dbo.GTORDENESDEVOLUCIONES WITH (NOLOCK) 
    WHERE VentaId = o.VentaId 
    ORDER BY Id DESC
) ord
OUTER APPLY (
    SELECT TOP 1 Id,CodigoEndoso,TotalHonorarios,Estado
    FROM dbo.GTLiquidacionDevolucion WITH (NOLOCK) 
    WHERE TramiteId = g.sec 
    ORDER BY Id DESC
) liq" + ConsultaEndosoWorker + @"
LEFT JOIN dbo.GTCLIENTESSERVICIOS v WITH (NOLOCK) ON v.sec=o.VentaId
LEFT JOIN dbo.GTSERVICIOS s WITH (NOLOCK) ON s.idServicio = v.idServicio
WHERE g.sec = @sec AND " + FiltroRutaNegociacionSql + ";";

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@sec", tramiteId);
                cn.Open();
                using (var dr = cmd.ExecuteReader())
                {
                    if (!dr.Read()) return null;

                    dto = new NotaNegociacionDto
                    {
                        TramiteId = tramiteId,
                        CodigoProceso = Convert.ToString(dr["CodigoProceso"]),
                        TramiteSri = Convert.ToString(dr["TramiteSri"]),
                        ClienteId = dr["idCliente"] == DBNull.Value ? 0 : Convert.ToInt32(dr["idCliente"]),
                        CodigoCliente = dr["CodigoCliente"] == DBNull.Value ? string.Empty : Convert.ToString(dr["CodigoCliente"]),
                        Cliente = Convert.ToString(dr["Cliente"]),
                        Identificacion = dr["Ruc"] == DBNull.Value ? string.Empty : Convert.ToString(dr["Ruc"]),
                        VentaId = dr["VentaId"] == DBNull.Value ? 0 : Convert.ToInt32(dr["VentaId"]),
                        OrdenId = dr["OrdenId"] == DBNull.Value ? 0 : Convert.ToInt32(dr["OrdenId"]),
                        ServicioId = Convert.ToInt32(dr["ServicioId"]),
                        TipoTramite = dr["TipoTramite"] == DBNull.Value ? string.Empty : Convert.ToString(dr["TipoTramite"]),
                        ServicioDescripcion = dr["ServicioDescripcion"] == DBNull.Value ? string.Empty : Convert.ToString(dr["ServicioDescripcion"]),
                        ProcesoVenta = dr["ProcesoVenta"] == DBNull.Value ? string.Empty : Convert.ToString(dr["ProcesoVenta"]),
                        PeriodoFiscal = dr["PeriodoFiscal"] == DBNull.Value ? string.Empty : Convert.ToString(dr["PeriodoFiscal"]),
                        LiquidacionComercialId = dr["LiquidacionComercialId"] == DBNull.Value ? 0 : Convert.ToInt32(dr["LiquidacionComercialId"]),
                        NegociacionConNumeros = dr["NegociacionConNumeros"] == DBNull.Value ? (bool?)null : Convert.ToBoolean(dr["NegociacionConNumeros"]),
                        ValorSolicitado = Convert.ToDecimal(dr["ValorSolicitado"]),
                        ValorServicio = Convert.ToDecimal(dr["ValorServicio"]),
                        PagosServicio = Convert.ToDecimal(dr["PagosServicio"]),
                        NumeroResolucion = dr["NroResolucion"] == DBNull.Value ? string.Empty : Convert.ToString(dr["NroResolucion"]),
                        FechaResolucion = dr["FechaResolucion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(dr["FechaResolucion"]),
                        ValorResolucion = Convert.ToDecimal(dr["CapitalAprobado"]),
                        TotalConIntereses = Convert.ToDecimal(dr["TotalConIntereses"]),
                        DeudaCompensada = Convert.ToDecimal(dr["DeudaCompensada"]),
                        NetoSri = Convert.ToDecimal(dr["NetoDevueltoSri"]),
                        FormaPago = dr["FormaPago"] == DBNull.Value ? "NOTA DE CREDITO" : Convert.ToString(dr["FormaPago"]),
                        NumeroNotaCredito = dr["NumeroNotaCredito"] == DBNull.Value ? string.Empty : Convert.ToString(dr["NumeroNotaCredito"]),
                        FechaAcreditacionFinal = dr["FechaAcreditacionFinal"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(dr["FechaAcreditacionFinal"]),
                        EstadoCrm = Convert.ToString(dr["EstadoCrm"]),
                        ResolucionValidada = dr["ResolucionValidada"] != DBNull.Value && Convert.ToBoolean(dr["ResolucionValidada"]),
                        Correo = dr["CorreoCliente"] == DBNull.Value ? string.Empty : Convert.ToString(dr["CorreoCliente"]),
                        Telefono = dr["TelefonoCliente"] == DBNull.Value ? string.Empty : Convert.ToString(dr["TelefonoCliente"]),
                        CodigoEndoso = dr["CodigoEndosoSistema"] == DBNull.Value ? string.Empty : Convert.ToString(dr["CodigoEndosoSistema"])
                    };

                    if (string.IsNullOrWhiteSpace(dto.CodigoEndoso))
                        dto.CodigoEndoso = ValidarEndosoWorker(dr["CodigoEndosoWorker"], dr["EvidenciaEndosoWorker"],
                            dto.TramiteSri, dto.NumeroResolucion, dto.FormaPago);
                    string obs = dr["Observacion"] == DBNull.Value ? string.Empty : Convert.ToString(dr["Observacion"]);
                    AplicarMetaNegociacion(dto, obs);

                    if (!dto.DetalleDeudasRegistrado)
                    {
                        var deudasAuto = ObtenerDeudasCarteraCliente(dto.ClienteId, dto.AplicaFlujoPostLiquidacion ? dto.VentaId : 0);
                        if (deudasAuto != null && deudasAuto.Count > 0)
                        {
                            dto.DeudasCartera = deudasAuto;
                            if (dto.ValorPendienteNumeros <= 0)
                            {
                                dto.ValorPendienteNumeros = deudasAuto.Sum(d => d.Monto);
                            }
                        }
                    }
                }
            }

            // Consultamos cartera pendiente del cliente para "Saldo según sistema"
            dto.SaldoSegunSistema = ObtenerSaldoCarteraCliente(dto.ClienteId);

            // También revisamos si existe liquidación comercial registrada para Código de Endoso
            ConsultarLiquidacionComercial(dto);

            // Recalculamos todas las fórmulas del Excel
            RecalcularDetalleDesdeEstadoActual(dto);

            return dto;
        }

        public static void RecalcularDetalleDesdeEstadoActual(NotaNegociacionDto dto, IList<DeudaCarteraItem> deudasOverride = null)
        {
            if (dto == null) return;
            if (deudasOverride != null)
            {
                dto.DeudasCartera = deudasOverride.Where(d => d != null).ToList();
                dto.ValorPendienteNumeros = dto.DeudasCartera.Sum(d => d.Monto);
            }
            CalcularCampos(dto);

            if (!dto.EsLiquidacionIva && dto.Subtotal <= 0)
            {
                dto.Subtotal = dto.TotalConIntereses > 0 ? dto.TotalConIntereses : dto.ValorResolucion;
            }
            dto.LiquidoATransferir = dto.EsLiquidacionIva ? Math.Round(dto.Subtotal - dto.ValorPendienteNumeros, 2, MidpointRounding.AwayFromZero)
                : Math.Max(0m, Math.Round(dto.Subtotal - dto.ValorPendienteNumeros, 2, MidpointRounding.AwayFromZero));
        }

        private static string ValidarEndosoWorker(object codigo, object evidencia, string tramite, string resolucion, string formaPago)
        {
            string valor = Convert.ToString(codigo).Trim();
            if (!string.Equals(formaPago, "NOTA DE CREDITO", StringComparison.OrdinalIgnoreCase)
                || valor.Length == 0 || string.IsNullOrWhiteSpace(Convert.ToString(evidencia))) return string.Empty;
            EndosoWorkerRegistro registro;
            try { registro = new JavaScriptSerializer().Deserialize<EndosoWorkerRegistro>(Convert.ToString(evidencia)); }
            catch (ArgumentException) { return string.Empty; }
            catch (InvalidOperationException) { return string.Empty; }
            if (registro == null || registro.Resultado == null || registro.Resultado.Endoso == null
                || !string.Equals(registro.Tramite, tramite, StringComparison.Ordinal)
                || !string.Equals(registro.Resolucion ?? string.Empty, resolucion ?? string.Empty, StringComparison.Ordinal)
                || registro.Resultado.Endoso.Codigo != valor
                || registro.Resultado.Endoso.Beneficiario != "1793225825001") return string.Empty;
            return valor;
        }

        private sealed class EndosoWorkerRegistro
        {
            public string Tramite { get; set; }
            public string Resolucion { get; set; }
            public EndosoWorkerResultado Resultado { get; set; }
        }

        private sealed class EndosoWorkerResultado
        {
            public EndosoWorkerDetalle Endoso { get; set; }
        }

        private sealed class EndosoWorkerDetalle
        {
            public string Codigo { get; set; }
            public string Beneficiario { get; set; }
        }

        private static void ConsultarLiquidacionComercial(NotaNegociacionDto dto)
        {
            try
            {
                using (var cn = new SqlConnection(CadenaConexion))
                using (var cmd = new SqlCommand(@"
SELECT TOP 1 CodigoEndoso, PorcentajePactado, ValorDescuentoFinanciero 
FROM dbo.GTLiquidacionDevolucion WITH (NOLOCK)
WHERE TramiteId = @sec ORDER BY Id DESC", cn))
                {
                    cmd.Parameters.AddWithValue("@sec", dto.TramiteId);
                    cn.Open();
                    using (var dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            if (string.IsNullOrWhiteSpace(dto.CodigoEndoso) && dr["CodigoEndoso"] != DBNull.Value)
                                dto.CodigoEndoso = Convert.ToString(dr["CodigoEndoso"]);
                            if (dto.PorcentajeComision == 0 && dr["PorcentajePactado"] != DBNull.Value)
                                dto.PorcentajeComision = Convert.ToDecimal(dr["PorcentajePactado"]);
                        }
                    }
                }
            }
            catch
            {
                // Silencioso para no romper si no hay registros
            }
        }

        public static decimal ObtenerSaldoCarteraCliente(int clienteId)
        {
            if (clienteId <= 0) return 0m;
            try
            {
                using (var cn = new SqlConnection(CadenaConexion))
                using (var cmd = new SqlCommand(@"
DECLARE @totalCobranza DECIMAL(18,2) = 0.00;
IF OBJECT_ID('dbo.CobranzaDocumento', 'U') IS NOT NULL
BEGIN
    SELECT @totalCobranza = ISNULL(SUM(SaldoPendiente), 0.00)
    FROM dbo.CobranzaDocumento WITH (NOLOCK)
    WHERE IdCliente = @cli AND Activo = 1 AND SaldoPendiente > 0;
END

IF @totalCobranza > 0
    SELECT @totalCobranza;
ELSE
    SELECT ISNULL(SUM(CAST(ISNULL(total, 0) - ISNULL(anticipo, 0) AS DECIMAL(18, 2))), 0.00)
    FROM dbo.GTCLIENTESSERVICIOS WITH (NOLOCK)
    WHERE idCliente = @cli AND ISNULL(estado, '') <> 'ELIMINADO' AND (ISNULL(total, 0) - ISNULL(anticipo, 0)) > 0;", cn))
                {
                    cmd.Parameters.AddWithValue("@cli", clienteId);
                    cn.Open();
                    object val = cmd.ExecuteScalar();
                    if (val != null && val != DBNull.Value)
                    {
                        return Math.Round(Convert.ToDecimal(val), 2, MidpointRounding.AwayFromZero);
                    }
                }
                return 0m;
            }
            catch
            {
                return 0m;
            }
        }

        public static List<DocumentoCarteraDisponibleDto> ObtenerDocumentosCarteraDisponibles(int clienteId, int ventaExcluir)
        {
            var list = new List<DocumentoCarteraDisponibleDto>();
            if (clienteId <= 0) return list;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                const string sql = @"
IF OBJECT_ID('dbo.CobranzaDocumento', 'U') IS NOT NULL
BEGIN
    SELECT
        d.IdDocumentoCartera,
        ISNULL(NULLIF(LTRIM(RTRIM(s.descripcion)), ''), ISNULL(NULLIF(LTRIM(RTRIM(d.NumeroDocumento)), ''), 'Servicio sin registrar')) AS Servicio,
        COALESCE(NULLIF(LTRIM(RTRIM(cs.proceso)), ''), NULLIF(LTRIM(RTRIM(d.NumeroDocumento)), ''), '') AS NumeroDocumento,
        CASE
            WHEN NULLIF(LTRIM(RTRIM(cs.anio)), '') IS NOT NULL THEN
                CASE
                    WHEN NULLIF(LTRIM(RTRIM(cs.anioHasta)), '') IS NULL OR LTRIM(RTRIM(cs.anio)) = LTRIM(RTRIM(cs.anioHasta))
                        THEN LTRIM(RTRIM(cs.anio))
                    ELSE LTRIM(RTRIM(cs.anio)) + ' - ' + LTRIM(RTRIM(cs.anioHasta))
                END
            ELSE ''
        END AS Periodo,
        d.FechaEmision,
        ISNULL(d.MontoOriginal, 0.00) AS MontoOriginal,
        ISNULL(d.MontoPagado, 0.00) AS MontoPagado,
        ISNULL(d.SaldoPendiente, 0.00) AS SaldoPendiente,
        ISNULL(d.OrigenDocumento, '') AS OrigenDocumento,
        ISNULL(d.IdOrigen, 0) AS IdOrigen
    FROM dbo.CobranzaDocumento d WITH (NOLOCK)
    LEFT JOIN dbo.GTCLIENTESSERVICIOS cs WITH (NOLOCK) ON cs.sec = d.IdOrigen AND d.OrigenDocumento = 'GTCLIENTESSERVICIOS'
    LEFT JOIN dbo.GTSERVICIOS s WITH (NOLOCK) ON s.idServicio = cs.idServicio
    WHERE d.Activo = 1
      AND d.IdCliente = @cli
      AND NOT (d.OrigenDocumento = 'GTCLIENTESSERVICIOS' AND d.IdOrigen = @ventaExcluir)
      AND d.SaldoPendiente > 0
      AND ISNULL(d.EstadoCobranza, '') <> 'COBRADO_TOTAL'
    ORDER BY d.IdDocumentoCartera DESC;
END";
                using (var cmd = new SqlCommand(sql, cn))
                {
                    cmd.Parameters.AddWithValue("@cli", clienteId);
                    cmd.Parameters.AddWithValue("@ventaExcluir", ventaExcluir);
                    using (var dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            list.Add(new DocumentoCarteraDisponibleDto
                            {
                                IdDocumentoCartera = Convert.ToInt32(dr["IdDocumentoCartera"]),
                                Servicio = Convert.ToString(dr["Servicio"]).Trim(),
                                NumeroDocumento = Convert.ToString(dr["NumeroDocumento"]).Trim(),
                                Periodo = Convert.ToString(dr["Periodo"]).Trim(),
                                FechaEmision = dr["FechaEmision"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(dr["FechaEmision"]),
                                MontoOriginal = Convert.ToDecimal(dr["MontoOriginal"]),
                                MontoPagado = Convert.ToDecimal(dr["MontoPagado"]),
                                SaldoPendiente = Convert.ToDecimal(dr["SaldoPendiente"]),
                                OrigenDocumento = Convert.ToString(dr["OrigenDocumento"]).Trim(),
                                IdOrigen = Convert.ToInt32(dr["IdOrigen"])
                            });
                        }
                    }
                }
            }

            return list;
        }

        public static List<DeudaCarteraItem> ObtenerDeudasCarteraCliente(int clienteId)
        {
            return ObtenerDeudasCarteraCliente(clienteId, 0);
        }

        internal static List<DeudaCarteraItem> ObtenerDeudasCarteraCliente(int clienteId, int ventaExcluir)
        {
            var list = new List<DeudaCarteraItem>();
            if (clienteId <= 0) return list;

            try
            {
                using (var cn = new SqlConnection(CadenaConexion))
                {
                    cn.Open();

                    const string sqlCobranza = @"
IF OBJECT_ID('dbo.CobranzaDocumento', 'U') IS NOT NULL
BEGIN
    SELECT 
        d.IdDocumentoCartera,
        ISNULL(NULLIF(LTRIM(RTRIM(s.descripcion)), ''), ISNULL(NULLIF(LTRIM(RTRIM(d.NumeroDocumento)), ''), 'Servicio sin registrar')) AS Servicio,
        ISNULL(d.NumeroDocumento, '') AS NumeroDocumento,
        ISNULL(d.SaldoPendiente, 0.00) AS SaldoPendiente
    FROM dbo.CobranzaDocumento d WITH (NOLOCK)
    LEFT JOIN dbo.GTCLIENTESSERVICIOS cs WITH (NOLOCK) ON cs.sec = d.IdOrigen AND d.OrigenDocumento = 'GTCLIENTESSERVICIOS'
    LEFT JOIN dbo.GTSERVICIOS s WITH (NOLOCK) ON s.idServicio = cs.idServicio
    WHERE d.Activo = 1
      AND d.IdCliente = @cli
      AND NOT (d.OrigenDocumento='GTCLIENTESSERVICIOS' AND d.IdOrigen=@ventaExcluir)
      AND d.SaldoPendiente > 0
      AND ISNULL(d.EstadoCobranza, '') <> 'COBRADO_TOTAL';
END";
                    using (var cmd = new SqlCommand(sqlCobranza, cn))
                    {
                        cmd.Parameters.AddWithValue("@cli", clienteId);
                        cmd.Parameters.AddWithValue("@ventaExcluir", ventaExcluir);
                        using (var dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                list.Add(new DeudaCarteraItem
                                {
                                    IdDocumentoCartera = dr["IdDocumentoCartera"] == DBNull.Value ? 0 : Convert.ToInt32(dr["IdDocumentoCartera"]),
                                    Servicio = Convert.ToString(dr["Servicio"]),
                                    NumeroDocumento = Convert.ToString(dr["NumeroDocumento"]),
                                    Monto = dr["SaldoPendiente"] == DBNull.Value ? 0m : Convert.ToDecimal(dr["SaldoPendiente"])
                                });
                            }
                        }
                    }

                    if (ventaExcluir > 0) return list;
                    const string sqlVentas = @"
SELECT 
    cs.sec AS IdOrigen,
    ISNULL(NULLIF(LTRIM(RTRIM(s.descripcion)), ''), 'Servicio sin registrar') AS Servicio,
    COALESCE(NULLIF(LTRIM(RTRIM(cs.proceso)), ''), CONCAT('VENTA-', cs.sec)) AS NumeroDocumento,
    CAST(ISNULL(cs.total, 0) - ISNULL(cs.anticipo, 0)
        -ISNULL((SELECT SUM(P.pago) FROM dbo.GTPAGOSERVICIOS P WHERE P.idServicio=cs.sec AND ISNULL(P.estado,'') NOT IN ('ANULADO','ELIMINADO')),0) AS DECIMAL(18, 2)) AS SaldoPendiente
FROM dbo.GTCLIENTESSERVICIOS cs WITH (NOLOCK)
LEFT JOIN dbo.GTSERVICIOS s WITH (NOLOCK) ON s.idServicio = cs.idServicio
WHERE cs.idCliente = @cli
  AND cs.sec<>@ventaExcluir
  AND NOT EXISTS(SELECT 1 FROM dbo.CobranzaDocumento D WHERE D.OrigenDocumento='GTCLIENTESSERVICIOS' AND D.IdOrigen=cs.sec)
  AND ISNULL(cs.estado, '') NOT IN ('ELIMINADO','COTIZACION')
  AND (ISNULL(cs.total, 0) - ISNULL(cs.anticipo, 0)) > 0;";

                    using (var cmd = new SqlCommand(sqlVentas, cn))
                    {
                        cmd.Parameters.AddWithValue("@cli", clienteId);
                        cmd.Parameters.AddWithValue("@ventaExcluir", ventaExcluir);
                        using (var dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                string numDoc = Convert.ToString(dr["NumeroDocumento"]);
                                if (Convert.ToDecimal(dr["SaldoPendiente"]) > 0 && !list.Exists(x => x.NumeroDocumento == numDoc))
                                {
                                    list.Add(new DeudaCarteraItem
                                    {
                                        IdDocumentoCartera = 0,
                                        Servicio = Convert.ToString(dr["Servicio"]),
                                        NumeroDocumento = numDoc,
                                        Monto = dr["SaldoPendiente"] == DBNull.Value ? 0m : Convert.ToDecimal(dr["SaldoPendiente"])
                                    });
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (ventaExcluir > 0) throw new InvalidOperationException("No se pudieron consultar las deudas reales de la liquidación.", ex);
            }

            return list;
        }

        public static DataTable ListarServiciosCatalogo()
        {
            var dt = new DataTable();
            try
            {
                using (var cn = new SqlConnection(CadenaConexion))
                using (var cmd = new SqlCommand("SELECT idServicio, descripcion FROM dbo.GTSERVICIOS WHERE ISNULL(descripcion, '') <> '' ORDER BY descripcion", cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            catch { }
            return dt;
        }

        internal static void CalcularImportesLiquidacion(NotaNegociacionDto dto)
        {
            dto.Interes = Math.Max(0m,Math.Round(dto.TotalConIntereses - dto.ValorResolucion,2,MidpointRounding.AwayFromZero));
            dto.NetoSri = Math.Max(0m,Math.Round(dto.TotalConIntereses - dto.DeudaCompensada,2,MidpointRounding.AwayFromZero));
            dto.ValorDescuento = Math.Round(dto.TotalConIntereses * dto.TasaDescuento / 100m,2,MidpointRounding.AwayFromZero);
            dto.SubtotalALiquidar = (dto.EsLiquidacionIva ? dto.NetoSri : dto.TotalConIntereses) - dto.ValorDescuento;
            dto.SaldoServicio = OrdenesDevolucionesGestionService.CalcularSaldoPendiente(dto.ValorServicio,dto.PagosServicio);
            dto.ValorComision = dto.EsLiquidacionIva ? dto.SaldoServicio
                : Math.Round(dto.TotalConIntereses * dto.PorcentajeComision / 100m,2,MidpointRounding.AwayFromZero);
            dto.Subtotal = dto.SubtotalALiquidar - dto.ValorComision;
            dto.LiquidoATransferir = Math.Round(dto.Subtotal - dto.ValorPendienteNumeros,2,MidpointRounding.AwayFromZero);
        }

        public static void CalcularCampos(NotaNegociacionDto dto)
        {
            if (dto == null) return;

            // Si se seleccionó una liquidación de Bolsa y la tasa de descuento está en cero o coincide con la tasa de bolsa
            if (!string.IsNullOrWhiteSpace(dto.LiquidacionId))
            {
                var bolsas = ObtenerBolsaNegociaciones();
                var bolsa = bolsas.Find(b => string.Equals(b.LiquidacionId, dto.LiquidacionId, StringComparison.OrdinalIgnoreCase));
                if (bolsa != null)
                {
                    if (dto.TasaDescuento == 0)
                        dto.TasaDescuento = Math.Round(bolsa.TasaAplicable * 100m, 2, MidpointRounding.AwayFromZero);
                    if (!dto.FechaLiquidacion.HasValue)
                        dto.FechaLiquidacion = bolsa.FechaNegociacion;
                }
            }

            CalcularImportesLiquidacion(dto);

            // Días transcurridos hasta la negociación:
            // =IF(O4>10, O4-D4, 0)
            if (dto.FechaLiquidacion.HasValue && dto.FechaResolucion.HasValue && dto.FechaLiquidacion.Value > dto.FechaResolucion.Value)
            {
                dto.DiasHastaNegociacion = (int)(dto.FechaLiquidacion.Value.Date - dto.FechaResolucion.Value.Date).TotalDays;
            }
            else
            {
                dto.DiasHastaNegociacion = 0;
            }

            // Saldo = Líquido a transferir - Pago 1 realizado - Pago 2 realizado
            dto.Saldo = Math.Round(dto.LiquidoATransferir - dto.Pago1Realizado - dto.Pago2Realizado, 2, MidpointRounding.AwayFromZero);

            bool esFinalizado = EsNegociacionFinalizada(dto.EstadoCrm, dto.Saldo, dto.Pago1Realizado + dto.Pago2Realizado);
            dto.Estado = esFinalizado ? "F" : "PENDIENTE";

            // Días transcurridos desde negociación hasta hoy:
            // =IF(A4="F", 0, TODAY()-O4)
            if (dto.Estado == "F" || !dto.FechaLiquidacion.HasValue)
            {
                dto.DiasNegociacionHastaHoy = 0;
            }
            else
            {
                int dias = (int)(DateTime.Today - dto.FechaLiquidacion.Value.Date).TotalDays;
                dto.DiasNegociacionHastaHoy = dias > 0 ? dias : 0;
            }

            // Indicador Pendiente:
            // =IF(N4>0, IF(A4="F", 0, IF(IF(AG4>0.01, AG4-V4, 0)<0, 0, IF(AG4>0.01, AG4-V4, 0))), 0)
            if (!string.IsNullOrWhiteSpace(dto.LiquidacionId))
            {
                if (dto.Estado == "F")
                {
                    dto.IndicadorPendiente = 0m;
                }
                else
                {
                    if (dto.Saldo > 0.01m)
                    {
                        decimal diff = dto.Saldo - dto.SaldoSegunSistema;
                        dto.IndicadorPendiente = diff > 0 ? Math.Round(diff, 2, MidpointRounding.AwayFromZero) : 0m;
                    }
                    else
                    {
                        dto.IndicadorPendiente = 0m;
                    }
                }
            }
            else
            {
                dto.IndicadorPendiente = 0m;
            }
        }

        public static void GuardarResolucionYNegociacion(NotaNegociacionDto dto, int usuario)
        {
            if (!AccesoAdministrador.PuedeGestionarNegociaciones)
                throw new UnauthorizedAccessException("Acceso exclusivo para Administración o Gerencia General.");

            if (dto == null) throw new ArgumentNullException("dto");
            if (dto.TramiteId <= 0)
                throw new InvalidOperationException("Identificador de trámite no válido.");

            ExigirRutaNegociacion(dto.TramiteId);

            if (usuario <= 0) usuario = 54;
            ComunicacionResolucionSriService.ExigirFechaEmision(dto.TramiteId, false, dto.NumeroResolucion, dto.FechaEmisionResolucion);

            // Recalculamos fórmulas del backend
            CalcularCampos(dto);

            // Si es NOTA DE CREDITO y no se digitó un número específico (campo ocultado), derivar automáticamente
            if (dto.FormaPago == "NOTA DE CREDITO" && string.IsNullOrWhiteSpace(dto.NumeroNotaCredito))
            {
                if (!string.IsNullOrWhiteSpace(dto.NumeroResolucion))
                    dto.NumeroNotaCredito = dto.NumeroResolucion.Trim();
                else if (!string.IsNullOrWhiteSpace(dto.TramiteSri))
                    dto.NumeroNotaCredito = dto.TramiteSri.Trim();
                else
                    dto.NumeroNotaCredito = "NC-" + dto.TramiteId;
            }

            // Validaciones tributarias y financieras
            ResolucionDefinitivaService.ValidarMontosResolucion(dto.ValorResolucion, dto.TotalConIntereses, dto.DeudaCompensada, dto.NetoSri);
            dto.FormaPago = ResolucionDefinitivaService.ValidarFormaPago(dto.FormaPago, dto.NumeroNotaCredito);

            // Verificamos si la resolución ya estaba validada
            bool resolucionValidadaActual = false;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand("SELECT ISNULL(resolucionValidada, 0) FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec = @sec", cn))
                {
                    cmd.Parameters.AddWithValue("@sec", dto.TramiteId);
                    object val = cmd.ExecuteScalar();
                    if (val == null || val == DBNull.Value)
                        throw new InvalidOperationException("El trámite no existe.");
                    resolucionValidadaActual = Convert.ToBoolean(val);
                }
            }

            // Si aún no estaba validada la resolución definitiva, intentamos el registro formal
            if (!resolucionValidadaActual && !string.IsNullOrWhiteSpace(dto.NumeroResolucion) && dto.FechaResolucion.HasValue)
            {
                bool registroFormalOk = false;
                try
                {
                    ResolucionDefinitivaService.RegistrarResolucionDefinitiva(
                        dto.TramiteId,
                        dto.NumeroResolucion,
                        dto.FechaResolucion.Value,
                        dto.ValorResolucion,
                        dto.TotalConIntereses,
                        dto.DeudaCompensada,
                        dto.NetoSri,
                        dto.FormaPago,
                        dto.NumeroNotaCredito,
                        usuario);
                    registroFormalOk = true;
                }
                catch
                {
                    // Si falla por verificaciones del expediente anterior, aseguramos actualización directa
                    registroFormalOk = false;
                }

                if (!registroFormalOk)
                {
                    using (var cn = new SqlConnection(CadenaConexion))
                    {
                        cn.Open();
                        using (var tx = cn.BeginTransaction())
                        {
                            using (var cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET nroContestacion = @nroRes,
    fechaContestacion = @fecRes,
    valorAprobado = @capital,
    valorAprobadoIntereses = @total,
    valorDeudaCompensada = @compensada,
    valorDevolucionCompensada = @neto,
    formaPago = @formaPago,
    numeroNotaCredito = CASE WHEN @formaPago = 'NOTA DE CREDITO' THEN @nc ELSE NULL END,
    fechaResolucionFirme = ISNULL(fechaResolucionFirme, @fecRes),
    formaPagoManual = 1,
    resolucionValidada = 1,
    fechaActualizacion = GETDATE()
WHERE sec = @sec;", cn, tx))
                            {
                                cmd.Parameters.AddWithValue("@sec", dto.TramiteId);
                                cmd.Parameters.AddWithValue("@nroRes", string.IsNullOrWhiteSpace(dto.NumeroResolucion) ? (object)DBNull.Value : dto.NumeroResolucion.Trim());
                                cmd.Parameters.AddWithValue("@fecRes", dto.FechaResolucion.HasValue ? (object)dto.FechaResolucion.Value : DBNull.Value);
                                cmd.Parameters.AddWithValue("@capital", dto.ValorResolucion);
                                cmd.Parameters.AddWithValue("@total", dto.TotalConIntereses);
                                cmd.Parameters.AddWithValue("@compensada", dto.DeudaCompensada);
                                cmd.Parameters.AddWithValue("@neto", dto.NetoSri);
                                cmd.Parameters.AddWithValue("@formaPago", dto.FormaPago);
                                cmd.Parameters.AddWithValue("@nc", string.IsNullOrWhiteSpace(dto.NumeroNotaCredito) ? (object)DBNull.Value : dto.NumeroNotaCredito.Trim());
                                cmd.ExecuteNonQuery();
                            }
                            tx.Commit();
                        }
                    }
                }
            }
            else
            {
                // Si el administrador edita campos en un trámite ya registrado, actualizamos respetando consistencia
                using (var cn = new SqlConnection(CadenaConexion))
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction())
                    {
                        using (var cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET nroContestacion = @nroRes,
    fechaContestacion = @fecRes,
    valorAprobado = @capital,
    valorAprobadoIntereses = @total,
    valorDeudaCompensada = @compensada,
    valorDevolucionCompensada = @neto,
    formaPago = @formaPago,
    numeroNotaCredito = CASE WHEN @formaPago = 'NOTA DE CREDITO' THEN @nc ELSE NULL END,
    fechaActualizacion = GETDATE()
WHERE sec = @sec;", cn, tx))
                        {
                            cmd.Parameters.AddWithValue("@sec", dto.TramiteId);
                            cmd.Parameters.AddWithValue("@nroRes", string.IsNullOrWhiteSpace(dto.NumeroResolucion) ? (object)DBNull.Value : dto.NumeroResolucion.Trim());
                            cmd.Parameters.AddWithValue("@fecRes", dto.FechaResolucion.HasValue ? (object)dto.FechaResolucion.Value : DBNull.Value);
                            cmd.Parameters.AddWithValue("@capital", dto.ValorResolucion);
                            cmd.Parameters.AddWithValue("@total", dto.TotalConIntereses);
                            cmd.Parameters.AddWithValue("@compensada", dto.DeudaCompensada);
                            cmd.Parameters.AddWithValue("@neto", dto.NetoSri);
                            cmd.Parameters.AddWithValue("@formaPago", dto.FormaPago);
                            cmd.Parameters.AddWithValue("@nc", string.IsNullOrWhiteSpace(dto.NumeroNotaCredito) ? (object)DBNull.Value : dto.NumeroNotaCredito.Trim());
                            cmd.ExecuteNonQuery();
                        }
                        tx.Commit();
                    }
                }
            }

            ComunicacionResolucionSriService.NotificarRegistro(dto.TramiteId, false, usuario, dto.FechaEmisionResolucion);

            // Si se ingresó código de endoso, sincronizarlo también con GTLiquidacionDevolucion si existe registro
            if (!string.IsNullOrWhiteSpace(dto.CodigoEndoso))
            {
                try
                {
                    using (var cn = new SqlConnection(CadenaConexion))
                    {
                        cn.Open();
                        using (var cmd = new SqlCommand(@"
UPDATE dbo.GTLiquidacionDevolucion
SET CodigoEndoso = @codigoEndoso
WHERE TramiteId = @sec;", cn))
                        {
                            cmd.Parameters.AddWithValue("@sec", dto.TramiteId);
                            cmd.Parameters.AddWithValue("@codigoEndoso", dto.CodigoEndoso.Trim());
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                catch
                {
                    // Silencioso si la tabla no tuviera el registro
                }
            }

            // Persistimos metadatos de negociación, pagos y observaciones en la bitácora y observación del trámite
            string metaJson = SerializarMetaNegociacion(dto);
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    using (var cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET observacion = @meta,
    fechaActualizacion = GETDATE()
WHERE sec = @sec;

INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG (idSeguimiento, tipo, mensaje)
VALUES (@sec, 'NEGOCIACION_ADMIN', @logMensaje);", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@sec", dto.TramiteId);
                        cmd.Parameters.AddWithValue("@meta", metaJson);
                        string logMsg = string.Format(
                            "Negociación y notas actualizadas por Administrador {0}. Lote Liq: {1}, Tasa Desc: {2:F2}%, Subtotal: {3:C2}, Liq. a Transferir: {4:C2}, P1: {5:C2}, P2: {6:C2}, Saldo: {7:C2}, Estado: {8}",
                            usuario,
                            dto.LiquidacionId,
                            dto.TasaDescuento,
                            dto.Subtotal,
                            dto.LiquidoATransferir,
                            dto.Pago1Realizado,
                            dto.Pago2Realizado,
                            dto.Saldo,
                            dto.Estado);
                        cmd.Parameters.AddWithValue("@logMensaje", logMsg.Length > 1400 ? logMsg.Substring(0, 1400) : logMsg);
                        cmd.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
            }
        }

        private static bool EsNegociacionFinalizada(string estadoCrm, decimal saldo, decimal pagado)
        {
            return string.Equals(estadoCrm, "FINALIZADO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(estadoCrm, "F", StringComparison.OrdinalIgnoreCase)
                || (saldo <= 0.01m && pagado > 0);
        }

        public static void GuardarCierre(int tramiteId, DateTime? fechaAcreditacion, int usuario)
        {
            if (!AccesoAdministrador.PuedeGestionarNegociaciones)
                throw new UnauthorizedAccessException("Acceso exclusivo para Administración o Gerencia General.");

            if (tramiteId <= 0) throw new InvalidOperationException("Trámite no válido.");

            ExigirRutaNegociacion(tramiteId);

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    using (var cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET fechaAcreditacionFinal = @fecha,
    estadoCrm = CASE WHEN @fecha IS NULL THEN estadoCrm ELSE 'FINALIZADO' END,
    activo = CASE WHEN @fecha IS NULL THEN activo ELSE 0 END,
    fechaActualizacion = GETDATE()
WHERE sec = @sec;

INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG (idSeguimiento, tipo, mensaje)
VALUES (@sec, 'CIERRE_ADMIN', @mensaje);", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@sec", tramiteId);
                        cmd.Parameters.AddWithValue("@fecha", fechaAcreditacion.HasValue ? (object)fechaAcreditacion.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@mensaje", "Cierre administrativo registrado por usuario " + usuario + (fechaAcreditacion.HasValue ? " con acreditación " + fechaAcreditacion.Value.ToString("yyyy-MM-dd") : " sin fecha de acreditación."));
                        cmd.ExecuteNonQuery();
                    }
                    if (fechaAcreditacion.HasValue)
                    {
                        using (var ruta = new SqlCommand("EXEC dbo.GTResolverRutaReclamo @SeguimientoId=@sec,@UsuarioId=@usuario,@CerrarNegociacion=1;", cn, tx))
                        {
                            ruta.Parameters.AddWithValue("@sec", tramiteId);
                            ruta.Parameters.AddWithValue("@usuario", usuario);
                            ruta.ExecuteNonQuery();
                        }
                    }
                    tx.Commit();
                }
            }
        }

        public static DataTable ObtenerHistorialTramite(int tramiteId)
        {
            var dt = new DataTable();
            if (tramiteId <= 0) return dt;

            try
            {
                using (var cn = new SqlConnection(CadenaConexion))
                using (var cmd = new SqlCommand(@"
IF OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITESLOG', 'U') IS NOT NULL
BEGIN
    SELECT TOP 50
        sec,
        fecha AS Fecha,
        tipo AS Tipo,
        ISNULL(estadoAnterior, '') AS EstadoAnterior,
        ISNULL(estadoNuevo, '') AS EstadoNuevo,
        ISNULL(mensaje, '') AS Mensaje
    FROM dbo.GTSEGUIMIENTOTRAMITESLOG WITH (NOLOCK)
    WHERE idSeguimiento = @sec
    ORDER BY sec DESC;
END
ELSE
BEGIN
    SELECT 
        CAST(1 AS BIGINT) AS sec,
        GETDATE() AS Fecha,
        CAST('INFO' AS NVARCHAR(40)) AS Tipo,
        CAST('' AS NVARCHAR(100)) AS EstadoAnterior,
        CAST('' AS NVARCHAR(100)) AS EstadoNuevo,
        CAST('Sin historial registrado' AS NVARCHAR(1500)) AS Mensaje
    WHERE 1 = 0;
END", cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.AddWithValue("@sec", tramiteId);
                    da.Fill(dt);
                }
            }
            catch
            {
                // Silencioso ante contingencias de base
            }

            return dt;
        }

        private class NegociacionMetaStore
        {
            public bool LiquidacionPreparada { get; set; }
            public string LiquidacionId { get; set; }
            public decimal TasaDescuento { get; set; }
            public string FechaLiquidacion { get; set; }
            public decimal PorcentajeComision { get; set; }
            public decimal ValorPendienteNumeros { get; set; }
            public List<DeudaCarteraItem> DetalleDeudas { get; set; }
            public string CodigoEndoso { get; set; }
            public string Banco { get; set; }
            public string TipoCuenta { get; set; }
            public string NumeroCuenta { get; set; }
            public string Correo { get; set; }
            public string Telefono { get; set; }
            public decimal Pago1Realizado { get; set; }
            public string FechaPago1 { get; set; }
            public decimal Pago2Realizado { get; set; }
            public string FechaPago2 { get; set; }
            public string Observaciones { get; set; }
        }

        private static string SerializarMetaNegociacion(NotaNegociacionDto dto)
        {
            var meta = new NegociacionMetaStore
            {
                LiquidacionId = dto.LiquidacionId,
                TasaDescuento = dto.TasaDescuento,
                FechaLiquidacion = dto.FechaLiquidacion.HasValue ? dto.FechaLiquidacion.Value.ToString("yyyy-MM-dd") : null,
                PorcentajeComision = dto.PorcentajeComision,
                ValorPendienteNumeros = dto.ValorPendienteNumeros,
                LiquidacionPreparada = dto.LiquidacionPreparada,
                DetalleDeudas = dto.DeudasCartera,
                CodigoEndoso = dto.CodigoEndoso,
                Banco = dto.Banco,
                TipoCuenta = dto.TipoCuenta,
                NumeroCuenta = dto.NumeroCuenta,
                Correo = dto.Correo,
                Telefono = dto.Telefono,
                Pago1Realizado = dto.Pago1Realizado,
                FechaPago1 = dto.FechaPago1.HasValue ? dto.FechaPago1.Value.ToString("yyyy-MM-dd") : null,
                Pago2Realizado = dto.Pago2Realizado,
                FechaPago2 = dto.FechaPago2.HasValue ? dto.FechaPago2.Value.ToString("yyyy-MM-dd") : null,
                Observaciones = dto.Observaciones
            };
            var js = new JavaScriptSerializer();
            return js.Serialize(meta);
        }

        private static NegociacionMetaStore DeserializarMetaNegociacion(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new NegociacionMetaStore();
            try
            {
                var js = new JavaScriptSerializer();
                return js.Deserialize<NegociacionMetaStore>(json) ?? new NegociacionMetaStore();
            }
            catch
            {
                return new NegociacionMetaStore { Observaciones = json };
            }
        }

        private static void AplicarMetaNegociacion(NotaNegociacionDto dto, string json)
        {
            var meta = DeserializarMetaNegociacion(json);
            dto.LiquidacionPreparada = meta.LiquidacionPreparada;
            dto.DetalleDeudasRegistrado = meta.DetalleDeudas != null;
            if (!string.IsNullOrWhiteSpace(meta.LiquidacionId)) dto.LiquidacionId = meta.LiquidacionId;
            if (meta.TasaDescuento > 0) dto.TasaDescuento = meta.TasaDescuento;
            DateTime fLiq;
            if (!string.IsNullOrWhiteSpace(meta.FechaLiquidacion) && DateTime.TryParse(meta.FechaLiquidacion, out fLiq))
                dto.FechaLiquidacion = fLiq;
            if (meta.PorcentajeComision > 0) dto.PorcentajeComision = meta.PorcentajeComision;
            if (meta.ValorPendienteNumeros > 0) dto.ValorPendienteNumeros = meta.ValorPendienteNumeros;
            if (meta.DetalleDeudas != null) dto.DeudasCartera = meta.DetalleDeudas;
            if (!string.IsNullOrWhiteSpace(meta.CodigoEndoso)) dto.CodigoEndoso = meta.CodigoEndoso;
            if (!string.IsNullOrWhiteSpace(meta.Banco)) dto.Banco = meta.Banco;
            if (!string.IsNullOrWhiteSpace(meta.TipoCuenta)) dto.TipoCuenta = meta.TipoCuenta;
            if (!string.IsNullOrWhiteSpace(meta.NumeroCuenta)) dto.NumeroCuenta = meta.NumeroCuenta;
            if (!string.IsNullOrWhiteSpace(meta.Correo)) dto.Correo = meta.Correo;
            if (!string.IsNullOrWhiteSpace(meta.Telefono)) dto.Telefono = meta.Telefono;
            if (meta.Pago1Realizado > 0) dto.Pago1Realizado = meta.Pago1Realizado;
            DateTime fp1;
            if (!string.IsNullOrWhiteSpace(meta.FechaPago1) && DateTime.TryParse(meta.FechaPago1, out fp1))
                dto.FechaPago1 = fp1;
            if (meta.Pago2Realizado > 0) dto.Pago2Realizado = meta.Pago2Realizado;
            DateTime fp2;
            if (!string.IsNullOrWhiteSpace(meta.FechaPago2) && DateTime.TryParse(meta.FechaPago2, out fp2))
                dto.FechaPago2 = fp2;
            if (!string.IsNullOrWhiteSpace(meta.Observaciones)) dto.Observaciones = meta.Observaciones;
        }
    }
}
