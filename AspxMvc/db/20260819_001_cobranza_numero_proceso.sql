/*
   Identifica las ventas por número de proceso y habilita en cobranza
   únicamente servicios finalizados por Análisis.
*/
IF OBJECT_ID('dbo.CobranzaDocumento', 'U') IS NOT NULL
BEGIN
    UPDATE documento
       SET documento.NumeroDocumento = COALESCE(
               NULLIF(LTRIM(RTRIM(venta.proceso)), ''),
               CONCAT('VENTA-', venta.sec)),
           documento.Activo = CASE
               WHEN ISNULL(venta.estadoProceso, 0) = 1
                AND UPPER(LTRIM(RTRIM(ISNULL(venta.estado, '')))) <> 'COTIZACION'
                AND ISNULL(venta.estado, '') <> 'ELIMINADO'
                   THEN 1 ELSE 0 END,
           documento.FechaActualizacion = GETDATE()
    FROM dbo.CobranzaDocumento documento
    INNER JOIN dbo.GTCLIENTESSERVICIOS venta
            ON documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
           AND documento.IdOrigen = venta.sec;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Cobranza_SincronizarDocumentos
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH Fuente AS
    (
        SELECT
            s.sec AS IdOrigen,
            ISNULL(s.idCliente, 0) AS IdCliente,
            'GTCLIENTESSERVICIOS' AS OrigenDocumento,
            COALESCE(NULLIF(LTRIM(RTRIM(s.proceso)), ''), CONCAT('VENTA-', s.sec)) AS NumeroDocumento,
            CAST(ISNULL(s.fechaVenta, s.fechaRegistro) AS DATE) AS FechaEmision,
            CAST(COALESCE(s.FechaLimiteCobroComercial, DATEADD(DAY, 10, s.FechaFinalizacionAnalisis), s.fechaEntrega, s.fechaVenta) AS DATE) AS FechaVencimiento,
            ISNULL(s.total, 0) AS MontoOriginal,
            ISNULL((SELECT SUM(ps.pago)
                    FROM dbo.GTPAGOSERVICIOS ps
                    WHERE ps.idServicio = s.sec
                      AND ISNULL(ps.estado, '') <> 'ELIMINADO'), 0) AS MontoPagado,
            CASE
                WHEN ISNULL(s.total, 0) - ISNULL(s.anticipo, 0)
                     - ISNULL((SELECT SUM(ps.pago)
                               FROM dbo.GTPAGOSERVICIOS ps
                               WHERE ps.idServicio = s.sec
                                 AND ISNULL(ps.estado, '') <> 'ELIMINADO'), 0) < 0 THEN 0
                ELSE ISNULL(s.total, 0) - ISNULL(s.anticipo, 0)
                     - ISNULL((SELECT SUM(ps.pago)
                               FROM dbo.GTPAGOSERVICIOS ps
                               WHERE ps.idServicio = s.sec
                                 AND ISNULL(ps.estado, '') <> 'ELIMINADO'), 0)
            END AS SaldoPendiente,
            s.idVendedor1 AS ResponsableCobranzaId,
            s.observacionCoordinador
        FROM dbo.GTCLIENTESSERVICIOS s
        WHERE ISNULL(s.estado, '') <> 'ELIMINADO'
          AND UPPER(LTRIM(RTRIM(ISNULL(s.estado, '')))) <> 'COTIZACION'
          AND ISNULL(s.estadoProceso, 0) = 1
    )
    MERGE dbo.CobranzaDocumento AS destino
    USING Fuente AS origen
       ON destino.OrigenDocumento = origen.OrigenDocumento
      AND destino.IdOrigen = origen.IdOrigen
    WHEN MATCHED THEN
        UPDATE SET
            destino.IdCliente = origen.IdCliente,
            destino.NumeroDocumento = origen.NumeroDocumento,
            destino.FechaEmision = origen.FechaEmision,
            destino.FechaVencimiento = origen.FechaVencimiento,
            destino.MontoOriginal = origen.MontoOriginal,
            destino.MontoPagado = origen.MontoPagado,
            destino.SaldoPendiente = origen.SaldoPendiente,
            destino.Activo = 1,
            destino.ResponsableCobranzaId = COALESCE(destino.ResponsableCobranzaId, origen.ResponsableCobranzaId),
            destino.EstadoCobranza = CASE
                WHEN origen.SaldoPendiente <= 0 THEN 'COBRADO_TOTAL'
                WHEN EXISTS (SELECT 1 FROM dbo.CobranzaAcuerdoPago acuerdo
                             WHERE acuerdo.IdDocumentoCartera = destino.IdDocumentoCartera
                               AND acuerdo.Activo = 1 AND acuerdo.Estado = 'INCUMPLIDO') THEN 'ACUERDO_INCUMPLIDO'
                WHEN EXISTS (SELECT 1 FROM dbo.CobranzaAcuerdoPago acuerdo
                             WHERE acuerdo.IdDocumentoCartera = destino.IdDocumentoCartera
                               AND acuerdo.Activo = 1 AND acuerdo.Estado = 'ACTIVO') THEN 'ACUERDO_ACTIVO'
                WHEN EXISTS (SELECT 1 FROM dbo.CobranzaPromesaPago promesa
                             WHERE promesa.IdDocumentoCartera = destino.IdDocumentoCartera
                               AND promesa.Activo = 1 AND promesa.Estado = 'INCUMPLIDA') THEN 'PROMESA_INCUMPLIDA'
                WHEN EXISTS (SELECT 1 FROM dbo.CobranzaPromesaPago promesa
                             WHERE promesa.IdDocumentoCartera = destino.IdDocumentoCartera
                               AND promesa.Activo = 1 AND promesa.Estado IN ('PENDIENTE', 'VIGENTE')) THEN 'PROMESA_ACTIVA'
                WHEN origen.MontoPagado > 0 THEN 'COBRADO_PARCIAL'
                ELSE 'PENDIENTE' END,
            destino.ObservacionGeneral = COALESCE(destino.ObservacionGeneral, origen.observacionCoordinador),
            destino.FechaActualizacion = GETDATE()
    WHEN NOT MATCHED BY TARGET AND origen.IdCliente > 0 THEN
        INSERT
        (
            IdCliente, OrigenDocumento, IdOrigen, NumeroDocumento,
            FechaEmision, FechaVencimiento, MontoOriginal, MontoPagado,
            SaldoPendiente, EstadoCobranza, ResponsableCobranzaId,
            ObservacionGeneral, UsuarioRegistro
        )
        VALUES
        (
            origen.IdCliente, origen.OrigenDocumento, origen.IdOrigen, origen.NumeroDocumento,
            origen.FechaEmision, origen.FechaVencimiento, origen.MontoOriginal, origen.MontoPagado,
            origen.SaldoPendiente,
            CASE WHEN origen.SaldoPendiente <= 0 THEN 'COBRADO_TOTAL'
                 WHEN origen.MontoPagado > 0 THEN 'COBRADO_PARCIAL'
                 ELSE 'PENDIENTE' END,
            origen.ResponsableCobranzaId, origen.observacionCoordinador,
            origen.ResponsableCobranzaId
        )
    WHEN NOT MATCHED BY SOURCE AND destino.OrigenDocumento = 'GTCLIENTESSERVICIOS' THEN
        UPDATE SET destino.Activo = 0, destino.FechaActualizacion = GETDATE();
END;
GO
