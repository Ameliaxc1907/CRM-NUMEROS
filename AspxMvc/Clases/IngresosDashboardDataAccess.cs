using System;
using System.Data;
using System.Data.SqlClient;
using AspxMvc.Models;

namespace AspxMvc.Clases
{
    internal static class IngresosDashboardDataAccess
    {
        internal const string MovimientosSql = @"
            SELECT 'COBRANZA' AS Origen, P.IdPago AS IdMovimiento, CAST(P.FechaPago AS DATETIME) AS FechaMovimiento,
                   CAST(ISNULL(P.MontoPagado, 0) AS DECIMAL(18, 2)) AS Monto
            FROM dbo.CobranzaPago P
            WHERE ISNULL(P.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
              AND P.FechaPago >= @Desde AND P.FechaPago < @Hasta

            UNION ALL

            SELECT 'PAGO', P.sec, CAST(P.fecha AS DATETIME), CAST(ISNULL(P.valor, 0) AS DECIMAL(18, 2))
            FROM dbo.GTPAGOS P
            WHERE ISNULL(P.estado, '') <> 'ELIMINADO'
              AND P.fecha >= @Desde AND P.fecha < @Hasta

            UNION ALL

            SELECT 'ANTICIPO', S.sec, CAST(COALESCE(S.FechaVenta, S.fechaRegistro) AS DATETIME),
                   CAST(ISNULL(S.anticipo, 0) AS DECIMAL(18, 2))
            FROM dbo.GTCLIENTESSERVICIOS S
            WHERE ISNULL(S.anticipo, 0) > 0
              AND ISNULL(S.estado, '') NOT IN ('COTIZACION', 'ELIMINADO')
              AND ISNULL(S.estadoEliminado, '') <> 'SI'
              AND COALESCE(S.FechaVenta, S.fechaRegistro) >= @Desde
              AND COALESCE(S.FechaVenta, S.fechaRegistro) < @Hasta
              AND NOT EXISTS
              (
                  SELECT 1 FROM dbo.GTPAGOS PA
                  WHERE PA.idClienteServicio = S.sec AND UPPER(ISNULL(PA.origen, '')) = 'ANTICIPO'
                    AND ISNULL(PA.estado, '') <> 'ELIMINADO'
              )";

        private const string HistorialSql = @"
            SET NOCOUNT ON;
            SELECT Origen, IdMovimiento, FechaMovimiento, Monto
            INTO #MovimientosIngresos
            FROM (" + MovimientosSql + @") M;

            DECLARE @Cantidad INT, @Total DECIMAL(38, 2), @PaginaReal INT;
            SELECT @Cantidad = COUNT(*), @Total = COALESCE(SUM(Monto), 0) FROM #MovimientosIngresos;
            SET @PaginaReal = CASE WHEN @Cantidad = 0 THEN 1
                WHEN @Pagina > (@Cantidad - 1) / @Limite + 1 THEN (@Cantidad - 1) / @Limite + 1 ELSE @Pagina END;
            SELECT @Cantidad AS Cantidad, @Total AS Total, @PaginaReal AS Pagina;

            ;WITH MovimientosPagina AS
            (
                SELECT Origen, IdMovimiento, FechaMovimiento, Monto
                FROM #MovimientosIngresos
                ORDER BY FechaMovimiento DESC, Origen, IdMovimiento DESC
                OFFSET (@PaginaReal - 1) * @Limite ROWS FETCH NEXT @Limite ROWS ONLY
            )
            SELECT M.FechaMovimiento AS FechaPago,
                   COALESCE(V.FechaRegistro, CP.FechaRegistro, CASE WHEN M.Origen = 'ANTICIPO' THEN S.fechaRegistro END) AS FechaRegistro,
                   M.IdMovimiento,
                   CASE M.Origen WHEN 'COBRANZA' THEN N'Cobranza' WHEN 'ANTICIPO' THEN N'Anticipo de venta'
                       ELSE COALESCE(NULLIF(LTRIM(RTRIM(P.origen)), ''), N'Pago') END AS Origen,
                   COALESCE(NULLIF(LTRIM(RTRIM(C.nombreRazonSocial)), ''), NULLIF(LTRIM(RTRIM(P.nombre)), ''), N'Sin cliente identificado') AS Cliente,
                   COALESCE(NULLIF(LTRIM(RTRIM(S.proceso)), ''), Distribucion.Procesos) AS Proceso,
                   COALESCE(NULLIF(LTRIM(RTRIM(SV.descripcion)), ''), Distribucion.Servicios) AS Servicio,
                   COALESCE(NULLIF(LTRIM(RTRIM(U.usu_nombre)), ''),
                       CASE WHEN Autor.IdUsuario > 0 THEN CONCAT(N'Usuario #', Autor.IdUsuario) END, N'Sin responsable registrado') AS Responsable,
                   COALESCE(CP.MetodoPago, P.tipo) AS Metodo,
                   COALESCE(CP.Referencia, P.numComprobante) AS Referencia,
                   COALESCE(CAST(S.total AS DECIMAL(18, 2)), Distribucion.TotalServicios) AS TotalServicio,
                   M.Monto
            FROM MovimientosPagina M
            LEFT JOIN dbo.CobranzaPago CP ON M.Origen = 'COBRANZA' AND CP.IdPago = M.IdMovimiento
            LEFT JOIN dbo.CobranzaDocumento D ON D.IdDocumentoCartera = CP.IdDocumentoCartera
            LEFT JOIN dbo.GTPAGOS P ON M.Origen = 'PAGO' AND P.sec = M.IdMovimiento
            LEFT JOIN dbo.CobranzaPagoValidacion V ON V.IdValidacion = COALESCE(CP.IdValidacionOrigen, P.IdValidacionOrigen)
            LEFT JOIN dbo.GTCLIENTESSERVICIOS S ON S.sec = CASE M.Origen
                WHEN 'ANTICIPO' THEN M.IdMovimiento
                WHEN 'COBRANZA' THEN CASE WHEN D.OrigenDocumento = 'GTCLIENTESSERVICIOS' THEN D.IdOrigen END
                ELSE P.idClienteServicio END
            LEFT JOIN dbo.GTSERVICIOS SV ON SV.idServicio = S.idServicio
            LEFT JOIN dbo.CLIENTES C ON C.codCliente = COALESCE(CP.IdCliente, NULLIF(P.idCliente, 0), S.idCliente, V.IdCliente)
            CROSS APPLY (SELECT COALESCE(NULLIF(V.UsuarioRegistro, 0), NULLIF(CP.UsuarioRegistro, 0), NULLIF(P.idUser, 0),
                         CASE WHEN M.Origen = 'ANTICIPO' THEN NULLIF(S.idUser, 0) END) AS IdUsuario) Autor
            LEFT JOIN dbo.Usuario U ON U.usu_secuencial = Autor.IdUsuario
            OUTER APPLY
            (
                SELECT STRING_AGG(CONVERT(NVARCHAR(MAX), Destino.Proceso), N' / ') WITHIN GROUP (ORDER BY Destino.IdVenta) AS Procesos,
                       STRING_AGG(CONVERT(NVARCHAR(MAX), Destino.Servicio), N' / ') WITHIN GROUP (ORDER BY Destino.IdVenta) AS Servicios,
                       CASE WHEN COUNT(*) = COUNT(Destino.TotalServicio) THEN SUM(Destino.TotalServicio) END AS TotalServicios
                FROM
                (
                    SELECT A.idServicio AS IdVenta,
                        COALESCE(MAX(NULLIF(LTRIM(RTRIM(Venta.proceso)), '')), MAX(NULLIF(LTRIM(RTRIM(A.proceso)), ''))) AS Proceso,
                        MAX(NULLIF(LTRIM(RTRIM(Servicio.descripcion)), '')) AS Servicio,
                        MAX(CAST(Venta.total AS DECIMAL(18, 2))) AS TotalServicio
                    FROM dbo.GTPAGOSERVICIOS A
                    LEFT JOIN dbo.GTCLIENTESSERVICIOS Venta ON Venta.sec = A.idServicio
                    LEFT JOIN dbo.GTSERVICIOS Servicio ON Servicio.idServicio = Venta.idServicio
                    WHERE NULLIF(P.idClienteServicio, 0) IS NULL AND A.idMovimiento = P.sec AND ISNULL(A.estado, '') <> 'ELIMINADO'
                    GROUP BY A.idServicio, CASE WHEN NULLIF(A.idServicio, 0) IS NULL THEN NULLIF(LTRIM(RTRIM(A.proceso)), '') END
                ) Destino
            ) Distribucion
            ORDER BY M.FechaMovimiento DESC, M.Origen, M.IdMovimiento DESC;";

        internal static HistorialIngresosViewModel Consultar(string cadena, DateTime mes, int pagina, bool exportar)
        {
            using (var conexion = new SqlConnection(cadena))
            using (var comando = new SqlCommand(HistorialSql, conexion))
            using (var adaptador = new SqlDataAdapter(comando))
            {
                comando.CommandTimeout = 60;
                comando.Parameters.Add("@Desde", SqlDbType.DateTime).Value = mes;
                comando.Parameters.Add("@Hasta", SqlDbType.DateTime).Value = mes.AddMonths(1);
                comando.Parameters.Add("@Pagina", SqlDbType.Int).Value = Math.Max(1, pagina);
                comando.Parameters.Add("@Limite", SqlDbType.Int).Value = exportar ? int.MaxValue : HistorialIngresosViewModel.FilasPorPagina;

                var datos = new DataSet();
                adaptador.Fill(datos);
                DataRow resumen = datos.Tables[0].Rows[0];
                return new HistorialIngresosViewModel
                {
                    Mes = mes,
                    Total = Convert.ToDecimal(resumen["Total"]),
                    Cantidad = Convert.ToInt32(resumen["Cantidad"]),
                    Pagina = Convert.ToInt32(resumen["Pagina"]),
                    Movimientos = datos.Tables[1]
                };
            }
        }
    }
}
