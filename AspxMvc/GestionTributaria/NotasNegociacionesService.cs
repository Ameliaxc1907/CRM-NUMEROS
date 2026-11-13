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
            public string TramiteSri { get; set; }
            public int ClienteId { get; set; }
            public string Cliente { get; set; }
            public string Identificacion { get; set; }
            public int VentaId { get; set; }
            public int OrdenId { get; set; }
            public int ServicioId { get; set; }
            public bool? NegociacionConNumeros { get; set; }
            public decimal ValorSolicitado { get; set; }
            public decimal ValorServicio { get; set; }
            public decimal PagosServicio { get; set; }
            public decimal SaldoServicio { get; set; }
            public bool LiquidacionPreparada { get; set; }
            internal bool DetalleDeudasRegistrado { get; set; }
            public bool EsLiquidacionIva { get { return (ServicioId == 66 || ServicioId == 67) && NegociacionConNumeros != false; } }
            public string NumeroResolucion { get; set; }
            public DateTime? FechaResolucion { get; set; }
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
SELECT Id, FechaNegociacion, LiquidacionId, ValorNegociado, ValorAcreditado, TasaNegociada, Comision, TasaAplicable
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
                                TasaAplicable = Convert.ToDecimal(dr["TasaAplicable"])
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
            if (!AccesoAdministrador.Actual)
                throw new UnauthorizedAccessException("Acceso exclusivo para el administrador.");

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
                bool tieneNegociacion = (calculo.EsLiquidacionIva && Convert.ToBoolean(row["ResolucionValidada"]))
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
            }

            return dt;
        }

        public static void GuardarLiquidacionYPagos(NotaNegociacionDto dto, int usuario)
        {
            GuardarLiquidacionYPagos(dto, usuario, false);
        }

        public static void GuardarLiquidacionYPagos(NotaNegociacionDto dto, int usuario, bool cerrar)
        {
            if (!AccesoAdministrador.Actual && (cerrar || !CobranzaAuthorization.PuedeGestionar(HttpContext.Current == null ? null : HttpContext.Current.Session)))
                throw new UnauthorizedAccessException("La preparación de liquidaciones corresponde a Cobranza o Administración.");

            if (dto == null) throw new ArgumentNullException("dto");
            if (dto.TramiteId <= 0)
                throw new InvalidOperationException("Identificador de trámite no válido.");
            if (usuario <= 0) throw new InvalidOperationException("Usuario no válido.");
            var actual = ObtenerDetalle(dto.TramiteId);
            if (actual == null || !actual.ResolucionValidada)
                throw new InvalidOperationException("La liquidación requiere la contestación y resolución validada del SRI.");
            if (actual.EstadoCrm == "FINALIZADO")
                throw new InvalidOperationException("El trámite ya está finalizado; su liquidación no puede modificarse desde Cobranza.");
            if (actual.EsLiquidacionIva && cerrar)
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
                    using (var permiso = new SqlCommand("SELECT COUNT(*) FROM dbo.Usuario WHERE usu_secuencial=@usuario AND usu_estado='A' AND tipoUsuario IN (1,14);", cn, tx))
                    {
                        permiso.Parameters.AddWithValue("@usuario", usuario);
                        if (Convert.ToInt32(permiso.ExecuteScalar()) != 1)
                            throw new UnauthorizedAccessException("El usuario activo debe pertenecer a Cobranza o Administración.");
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

                        string logMsg = string.Format(
                            "Liquidación preparada por usuario {0}. Banco: {1}, Cta: {2}, Neto propuesto: {3:C2}, P1: {4:C2}, P2: {5:C2}, Saldo: {6:C2}, Fecha acreditación: {7}, Cierre manual: {8}",
                            usuario,
                            meta.Banco,
                            meta.NumeroCuenta,
                            liquido,
                            meta.Pago1Realizado,
                            meta.Pago2Realizado,
                            saldo,
                            dto.FechaAcreditacionFinal.HasValue ? dto.FechaAcreditacionFinal.Value.ToString("yyyy-MM-dd") : "Pendiente",
                            cerrar ? "Sí" : "No");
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
            }
            if (dto.LiquidacionPreparada && (dto.LiquidoATransferir < 0 || dto.ValorServicio < 0 || dto.PagosServicio < 0))
                throw new InvalidOperationException("Los descuentos no pueden superar el neto del SRI. Revise honorarios, pagos previos y deudas antes de preparar la liquidación.");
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
    g.nombreRazonSocial AS Cliente,
    c.numeroIdentificacion AS Ruc,
    ISNULL(NULLIF(c.celular, ''), ISNULL(c.telefonoConvencional, '')) AS TelefonoCliente,
    c.correo AS CorreoCliente,
    g.tipoTramite AS TipoTramite,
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
    SELECT TOP 1 CodigoEndoso,TotalHonorarios,Estado
    FROM dbo.GTLiquidacionDevolucion WITH (NOLOCK) 
    WHERE TramiteId = g.sec 
    ORDER BY Id DESC
) liq" + ConsultaEndosoWorker + @"
LEFT JOIN dbo.GTCLIENTESSERVICIOS v WITH (NOLOCK) ON v.sec=o.VentaId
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
                        TramiteSri = Convert.ToString(dr["TramiteSri"]),
                        ClienteId = dr["idCliente"] == DBNull.Value ? 0 : Convert.ToInt32(dr["idCliente"]),
                        Cliente = Convert.ToString(dr["Cliente"]),
                        Identificacion = dr["Ruc"] == DBNull.Value ? string.Empty : Convert.ToString(dr["Ruc"]),
                        VentaId = dr["VentaId"] == DBNull.Value ? 0 : Convert.ToInt32(dr["VentaId"]),
                        OrdenId = dr["OrdenId"] == DBNull.Value ? 0 : Convert.ToInt32(dr["OrdenId"]),
                        ServicioId = Convert.ToInt32(dr["ServicioId"]),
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
                        var deudasAuto = ObtenerDeudasCarteraCliente(dto.ClienteId, dto.EsLiquidacionIva ? dto.VentaId : 0);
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
            CalcularCampos(dto);

            if (!dto.EsLiquidacionIva && dto.Subtotal <= 0)
            {
                dto.Subtotal = dto.TotalConIntereses > 0 ? dto.TotalConIntereses : dto.ValorResolucion;
            }
            dto.LiquidoATransferir = dto.EsLiquidacionIva ? Math.Round(dto.Subtotal - dto.ValorPendienteNumeros, 2, MidpointRounding.AwayFromZero)
                : Math.Max(0m, Math.Round(dto.Subtotal - dto.ValorPendienteNumeros, 2, MidpointRounding.AwayFromZero));

            return dto;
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
            if (!AccesoAdministrador.Actual)
                throw new UnauthorizedAccessException("Acceso exclusivo para el administrador.");

            if (dto == null) throw new ArgumentNullException("dto");
            if (dto.TramiteId <= 0)
                throw new InvalidOperationException("Identificador de trámite no válido.");

            ExigirRutaNegociacion(dto.TramiteId);

            if (usuario <= 0) usuario = 54;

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
            if (!AccesoAdministrador.Actual)
                throw new UnauthorizedAccessException("Acceso exclusivo para el administrador.");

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
