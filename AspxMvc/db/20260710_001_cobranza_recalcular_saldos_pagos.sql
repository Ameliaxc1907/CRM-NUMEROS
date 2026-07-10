IF OBJECT_ID('dbo.CobranzaDocumento', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.CobranzaPago', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.GTCLIENTESSERVICIOS', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.GTPAGOSERVICIOS', 'U') IS NOT NULL
BEGIN
    ;WITH PagosCobranza AS
    (
        SELECT
            cp.IdDocumentoCartera,
            SUM(ISNULL(cp.MontoPagado, 0)) AS MontoPagadoCobranza
        FROM dbo.CobranzaPago cp
        WHERE ISNULL(cp.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
        GROUP BY cp.IdDocumentoCartera
    ),
    PagosSistema AS
    (
        SELECT
            d.IdDocumentoCartera,
            SUM(ISNULL(ps.pago, 0)) AS MontoPagadoSistema
        FROM dbo.CobranzaDocumento d
        INNER JOIN dbo.GTCLIENTESSERVICIOS s ON s.sec = d.IdOrigen
        LEFT JOIN dbo.GTPAGOSERVICIOS ps ON ps.idServicio = s.sec
            AND ISNULL(ps.estado, '') <> 'ELIMINADO'
        WHERE d.OrigenDocumento = 'GTCLIENTESSERVICIOS'
        GROUP BY d.IdDocumentoCartera
    ),
    Base AS
    (
        SELECT
            d.IdDocumentoCartera,
            CAST(ISNULL(ps.MontoPagadoSistema, 0) AS DECIMAL(18,2)) AS MontoPagadoSistema,
            CAST(ISNULL(pc.MontoPagadoCobranza, 0) AS DECIMAL(18,2)) AS MontoPagadoCobranza,
            CAST(
                CASE
                    WHEN ISNULL(s.total, 0) - ISNULL(s.anticipo, 0) - ISNULL(ps.MontoPagadoSistema, 0) < 0 THEN 0
                    ELSE ISNULL(s.total, 0) - ISNULL(s.anticipo, 0) - ISNULL(ps.MontoPagadoSistema, 0)
                END
                AS DECIMAL(18,2)) AS SaldoBase
        FROM dbo.CobranzaDocumento d
        INNER JOIN dbo.GTCLIENTESSERVICIOS s ON s.sec = d.IdOrigen
        LEFT JOIN PagosSistema ps ON ps.IdDocumentoCartera = d.IdDocumentoCartera
        LEFT JOIN PagosCobranza pc ON pc.IdDocumentoCartera = d.IdDocumentoCartera
        WHERE d.OrigenDocumento = 'GTCLIENTESSERVICIOS'
          AND d.Activo = 1
    )
    UPDATE d
    SET
        d.MontoPagado = b.MontoPagadoSistema + b.MontoPagadoCobranza,
        d.SaldoPendiente =
            CASE
                WHEN b.SaldoBase - b.MontoPagadoCobranza < 0 THEN 0
                ELSE b.SaldoBase - b.MontoPagadoCobranza
            END,
        d.EstadoCobranza =
            CASE
                WHEN b.SaldoBase - b.MontoPagadoCobranza <= 0 THEN 'COBRADO_TOTAL'
                WHEN d.EstadoCobranza IN ('ACUERDO_INCUMPLIDO', 'ACUERDO_ACTIVO', 'PROMESA_INCUMPLIDA', 'PROMESA_ACTIVA', 'SUSPENDIDO', 'CANCELADO') THEN d.EstadoCobranza
                WHEN b.MontoPagadoSistema + b.MontoPagadoCobranza > 0 THEN 'COBRADO_PARCIAL'
                ELSE 'PENDIENTE'
            END,
        d.FechaActualizacion = GETDATE()
    FROM dbo.CobranzaDocumento d
    INNER JOIN Base b ON b.IdDocumentoCartera = d.IdDocumentoCartera;
END;
