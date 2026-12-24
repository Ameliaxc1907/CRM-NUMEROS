using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace AspxMvc.Clases
{
    /// <summary>
    /// Motor de calculo de Categoria Comercial vigente a partir de la facturacion antes de IVA
    /// del anio fiscal en curso (ventas procesadas + tramites pronosticados sin venta firme).
    /// No sobrescribe la categoria historica 2026 almacenada en dbo.CLIENTES.categoriaComercial
    /// ni modifica PRIORIDADVALOR en BandejaCasosAnalisis.
    /// </summary>
    public static class CategoriaComercialService
    {
        public sealed class ResultadoCategoriaVigente
        {
            public int Anio { get; set; }
            public int MesDivisor { get; set; }
            public decimal VentasSinIva { get; set; }
            public decimal TramitesPronosticados { get; set; }
            public decimal FacturacionAcumulada { get { return VentasSinIva + TramitesPronosticados; } }
            public decimal PromedioMensual { get; set; }
            public int CantidadOperaciones { get; set; }
            public string Categoria { get; set; } // "A" | "B" | "C" | "D" | null
        }

        private static string CadenaConexion
        {
            get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; }
        }

        /// <summary>
        /// Clasifica un promedio mensual sin IVA usando intervalos continuos (sin huecos ni solapamientos):
        /// A: &gt; 30.10 | B: [20.10, 30.10] | C: [13.10, 20.10) | D: [0.00, 13.10).
        /// Devuelve null para montos negativos o sin operaciones validas.
        /// </summary>
        public static string ClasificarPromedio(decimal promedioMensual, bool tieneOperaciones)
        {
            if (!tieneOperaciones || promedioMensual < 0m) return null;
            if (promedioMensual > 30.10m) return "A";
            if (promedioMensual >= 20.10m) return "B";
            if (promedioMensual >= 13.10m) return "C";
            return "D";
        }

        /// <summary>
        /// Calcula la categoria comercial vigente para un cliente y fecha de corte.
        /// Divide siempre entre fechaCorte.Month (ej. enero=1, marzo=3, diciembre=12).
        /// </summary>
        public static ResultadoCategoriaVigente CalcularCategoriaVigente(int clienteId, DateTime fechaCorte)
        {
            int anio = fechaCorte.Year;
            int mesDivisor = Math.Max(1, Math.Min(12, fechaCorte.Month));
            var res = new ResultadoCategoriaVigente
            {
                Anio = anio,
                MesDivisor = mesDivisor
            };

            if (clienteId <= 0) return res;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();

                // 1. Ventas firmes antes de IVA (excluye anuladas, eliminadas y bajas ejecutadas)
                using (var cmdV = new SqlCommand(@"
                    SELECT COUNT(1) AS Cnt, ISNULL(SUM(ISNULL(v.valor, 0)), 0) AS SumValor
                    FROM dbo.GTCLIENTESSERVICIOS v
                    WHERE v.idCliente = @clienteId
                      AND YEAR(v.FechaVenta) = @anio
                      AND UPPER(LTRIM(RTRIM(ISNULL(v.estado, '')))) = 'PROCESADO'
                      AND ISNULL(v.estadoEliminado, 'NO') <> 'SI'
                      AND NOT EXISTS (
                          SELECT 1 FROM dbo.BajaServicioSolicitud b
                          WHERE b.VentaId = v.sec AND b.Estado = 'EJECUTADA'
                      );", cn))
                {
                    cmdV.Parameters.Add("@clienteId", SqlDbType.Int).Value = clienteId;
                    cmdV.Parameters.Add("@anio", SqlDbType.Int).Value = anio;
                    using (var rd = cmdV.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            res.CantidadOperaciones += Convert.ToInt32(rd["Cnt"]);
                            res.VentasSinIva = Convert.ToDecimal(rd["SumValor"]);
                        }
                    }
                }

                // 2. Tramites pronosticados sin venta firme vinculada (evita duplicidad con GTCLIENTESSERVICIOS)
                using (var cmdT = new SqlCommand(@"
                    SELECT COUNT(1) AS Cnt,
                           ISNULL(SUM(
                               ISNULL(t.valorSolicitado, 0) *
                               COALESCE(t.tasaVenta, ISNULL(t.tasa, 0) * ISNULL(t.tasaExito, 0))
                           ), 0) AS SumPronostico
                    FROM dbo.GTSEGUIMIENTOTRAMITES t
                    LEFT JOIN dbo.AnalisisOportunidadTramite a ON a.Id = t.idOportunidad
                    WHERE t.idCliente = @clienteId
                      AND YEAR(t.fechaIngreso) = @anio
                      AND UPPER(LTRIM(RTRIM(ISNULL(t.estadoCrm, '')))) NOT IN ('ELIMINADO', 'RECHAZADO')
                      AND ISNULL(t.valorSolicitado, 0) > 0
                      AND COALESCE(t.tasaVenta, ISNULL(t.tasa, 0) * ISNULL(t.tasaExito, 0)) > 0
                      AND NOT EXISTS (
                          SELECT 1 FROM dbo.GTCLIENTESSERVICIOS v
                          WHERE v.sec = a.VentaId
                            AND UPPER(LTRIM(RTRIM(ISNULL(v.estado, '')))) = 'PROCESADO'
                            AND ISNULL(v.estadoEliminado, 'NO') <> 'SI'
                      );", cn))
                {
                    cmdT.Parameters.Add("@clienteId", SqlDbType.Int).Value = clienteId;
                    cmdT.Parameters.Add("@anio", SqlDbType.Int).Value = anio;
                    using (var rd = cmdT.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            res.CantidadOperaciones += Convert.ToInt32(rd["Cnt"]);
                            res.TramitesPronosticados = Math.Round(Convert.ToDecimal(rd["SumPronostico"]), 2, MidpointRounding.AwayFromZero);
                        }
                    }
                }
            }

            if (res.CantidadOperaciones > 0)
            {
                res.PromedioMensual = Math.Round(res.FacturacionAcumulada / mesDivisor, 2, MidpointRounding.AwayFromZero);
                res.Categoria = ClasificarPromedio(res.PromedioMensual, true);
            }
            return res;
        }
    }
}
