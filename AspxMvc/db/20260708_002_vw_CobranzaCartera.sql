IF OBJECT_ID('dbo.vw_CobranzaCartera', 'V') IS NOT NULL
BEGIN
    DROP VIEW dbo.vw_CobranzaCartera;
END;
GO

CREATE VIEW dbo.vw_CobranzaCartera
AS
WITH UltimaGestion AS
(
    SELECT
        g.IdDocumentoCartera,
        g.IdCliente,
        g.TipoGestion,
        g.Resultado,
        g.Observacion,
        g.ProximaFechaGestion,
        g.UsuarioGestion,
        g.FechaGestion,
        ROW_NUMBER() OVER (PARTITION BY g.IdDocumentoCartera ORDER BY g.FechaGestion DESC, g.IdGestion DESC) AS rn
    FROM dbo.CobranzaGestion g
),
PromesaActiva AS
(
    SELECT
        p.IdDocumentoCartera,
        p.IdCliente,
        p.IdPromesa,
        p.FechaPromesa,
        p.MontoPrometido,
        p.Estado,
        ROW_NUMBER() OVER (PARTITION BY p.IdDocumentoCartera ORDER BY p.FechaRegistro DESC, p.IdPromesa DESC) AS rn
    FROM dbo.CobranzaPromesaPago p
    WHERE p.Activo = 1
      AND p.Estado IN ('PENDIENTE', 'VIGENTE', 'INCUMPLIDA')
),
AcuerdoActivo AS
(
    SELECT
        a.IdDocumentoCartera,
        a.IdCliente,
        a.IdAcuerdo,
        a.MontoTotal,
        a.NumeroCuotas,
        a.Estado,
        ROW_NUMBER() OVER (PARTITION BY a.IdDocumentoCartera ORDER BY a.FechaRegistro DESC, a.IdAcuerdo DESC) AS rn
    FROM dbo.CobranzaAcuerdoPago a
    WHERE a.Activo = 1
      AND a.Estado IN ('ACTIVO', 'INCUMPLIDO')
),
AcuerdoIncumplido AS
(
    SELECT DISTINCT
        a.IdDocumentoCartera,
        1 AS TieneAcuerdoIncumplido
    FROM dbo.CobranzaAcuerdoPago a
    INNER JOIN dbo.CobranzaAcuerdoPagoCuota c ON c.IdAcuerdo = a.IdAcuerdo
    WHERE a.Activo = 1
      AND c.Estado IN ('INCUMPLIDA', 'VENCIDA')
),
ResumenCliente AS
(
    SELECT
        d.IdCliente,
        COUNT(*) AS DocumentosPendientesCliente,
        SUM(CASE WHEN d.SaldoPendiente > 0 THEN d.SaldoPendiente ELSE 0 END) AS SaldoPendienteCliente
    FROM dbo.CobranzaDocumento d
    WHERE d.Activo = 1
      AND d.SaldoPendiente > 0
    GROUP BY d.IdCliente
)
SELECT
    d.IdDocumentoCartera,
    d.IdCliente,
    cli.nombreRazonSocial AS Cliente,
    cli.numeroIdentificacion AS Identificacion,
    cli.tipo_cliente AS TipoCliente,
    cli.celular,
    cli.telefonoConvencional,
    cli.correo,
    cli.idSucursal,
    d.OrigenDocumento,
    d.IdOrigen,
    d.NumeroDocumento,
    d.FechaEmision,
    d.FechaVencimiento,
    d.MontoOriginal,
    d.MontoPagado,
    d.SaldoPendiente,
    d.EstadoCobranza,
    d.ResponsableCobranzaId,
    ISNULL(usr.usu_nombre, 'Sin asignar') AS ResponsableCobranza,
    d.FechaUltimaGestion,
    ug.TipoGestion AS UltimaGestionTipo,
    ug.Resultado AS UltimaGestionResultado,
    ug.Observacion AS UltimaGestionObservacion,
    ug.ProximaFechaGestion,
    pr.IdPromesa,
    pr.FechaPromesa,
    pr.MontoPrometido,
    pr.Estado AS EstadoPromesa,
    ac.IdAcuerdo,
    ac.MontoTotal AS MontoAcuerdo,
    ac.NumeroCuotas,
    ac.Estado AS EstadoAcuerdo,
    rc.DocumentosPendientesCliente,
    rc.SaldoPendienteCliente,
    CASE
        WHEN d.FechaVencimiento IS NULL THEN 0
        WHEN d.FechaVencimiento > CAST(GETDATE() AS DATE) THEN 0
        ELSE DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE))
    END AS DiasMora,
    CASE
        WHEN d.FechaVencimiento IS NULL OR d.FechaVencimiento >= CAST(GETDATE() AS DATE) THEN 'VIGENTE'
        WHEN DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE)) BETWEEN 1 AND 30 THEN '1-30'
        WHEN DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE)) BETWEEN 31 AND 60 THEN '31-60'
        WHEN DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE)) BETWEEN 61 AND 90 THEN '61-90'
        ELSE '90+'
    END AS RangoAntiguedad,
    CAST(
        COALESCE(d.PrioridadManual, 0)
        + CASE WHEN pr.Estado = 'INCUMPLIDA' THEN ISNULL((SELECT Peso FROM dbo.CobranzaPrioridadConfig WHERE CriterioCodigo = 'PROMESA_INCUMPLIDA'), 1000) ELSE 0 END
        + CASE WHEN ai.TieneAcuerdoIncumplido = 1 OR ac.Estado = 'INCUMPLIDO' THEN ISNULL((SELECT Peso FROM dbo.CobranzaPrioridadConfig WHERE CriterioCodigo = 'ACUERDO_INCUMPLIDO'), 900) ELSE 0 END
        + CASE WHEN d.SaldoPendiente > 0 AND d.FechaVencimiento < CAST(GETDATE() AS DATE) THEN ISNULL((SELECT Peso FROM dbo.CobranzaPrioridadConfig WHERE CriterioCodigo = 'FACTURA_VENCIDA'), 500) ELSE 0 END
        + CASE WHEN d.FechaVencimiento < CAST(GETDATE() AS DATE) THEN DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE)) * ISNULL((SELECT Peso FROM dbo.CobranzaPrioridadConfig WHERE CriterioCodigo = 'DIA_MORA'), 2) ELSE 0 END
        + (d.SaldoPendiente / 100.0) * ISNULL((SELECT Peso FROM dbo.CobranzaPrioridadConfig WHERE CriterioCodigo = 'MONTO_ALTO'), 1)
        + CASE WHEN ug.FechaGestion IS NULL OR DATEDIFF(DAY, ug.FechaGestion, GETDATE()) >= 7 THEN ISNULL((SELECT Peso FROM dbo.CobranzaPrioridadConfig WHERE CriterioCodigo = 'SIN_GESTION_RECIENTE'), 150) ELSE 0 END
        + CASE WHEN ISNULL(rc.DocumentosPendientesCliente, 0) >= 2 THEN ISNULL((SELECT Peso FROM dbo.CobranzaPrioridadConfig WHERE CriterioCodigo = 'VARIAS_FACTURAS'), 200) ELSE 0 END
        + CASE WHEN UPPER(ISNULL(cli.tipo_cliente, '')) LIKE '%ESTRATEG%' OR UPPER(ISNULL(cli.tipo_cliente, '')) LIKE '%PREMIUM%' OR UPPER(ISNULL(cli.tipo_cliente, '')) LIKE '%CORPORAT%' THEN ISNULL((SELECT Peso FROM dbo.CobranzaPrioridadConfig WHERE CriterioCodigo = 'CLIENTE_ESTRATEGICO'), 250) ELSE 0 END
    AS DECIMAL(18,2)) AS PuntajePrioridad,
    CASE
        WHEN COALESCE(d.PrioridadManual, 0)
            + CASE WHEN pr.Estado = 'INCUMPLIDA' THEN 1000 ELSE 0 END
            + CASE WHEN ai.TieneAcuerdoIncumplido = 1 OR ac.Estado = 'INCUMPLIDO' THEN 900 ELSE 0 END
            + CASE WHEN d.SaldoPendiente > 0 AND d.FechaVencimiento < CAST(GETDATE() AS DATE) THEN 500 ELSE 0 END >= 1500 THEN 'CRITICO'
        WHEN COALESCE(d.PrioridadManual, 0)
            + CASE WHEN pr.Estado = 'INCUMPLIDA' THEN 1000 ELSE 0 END
            + CASE WHEN ai.TieneAcuerdoIncumplido = 1 OR ac.Estado = 'INCUMPLIDO' THEN 900 ELSE 0 END
            + CASE WHEN d.SaldoPendiente > 0 AND d.FechaVencimiento < CAST(GETDATE() AS DATE) THEN 500 ELSE 0 END >= 900 THEN 'ALTO'
        WHEN d.SaldoPendiente > 0 AND d.FechaVencimiento < CAST(GETDATE() AS DATE) THEN 'MEDIO'
        ELSE 'BAJO'
    END AS NivelPrioridad,
    LTRIM(RTRIM(CONCAT(
        CASE WHEN pr.Estado = 'INCUMPLIDA' THEN 'Promesa incumplida. ' ELSE '' END,
        CASE WHEN ai.TieneAcuerdoIncumplido = 1 OR ac.Estado = 'INCUMPLIDO' THEN 'Acuerdo incumplido. ' ELSE '' END,
        CASE WHEN d.FechaVencimiento < CAST(GETDATE() AS DATE) THEN CONCAT('Mora de ', DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE)), ' d. ') ELSE '' END,
        CASE WHEN ISNULL(rc.DocumentosPendientesCliente, 0) >= 2 THEN 'Multiples documentos. ' ELSE '' END,
        ISNULL(d.MotivoPrioridadManual, '')
    ))) AS MotivoPrioridad
FROM dbo.CobranzaDocumento d
INNER JOIN dbo.CLIENTES cli ON cli.codCliente = d.IdCliente
LEFT JOIN dbo.Usuario usr ON usr.usu_secuencial = d.ResponsableCobranzaId
LEFT JOIN UltimaGestion ug ON ug.IdDocumentoCartera = d.IdDocumentoCartera AND ug.rn = 1
LEFT JOIN PromesaActiva pr ON pr.IdDocumentoCartera = d.IdDocumentoCartera AND pr.rn = 1
LEFT JOIN AcuerdoActivo ac ON ac.IdDocumentoCartera = d.IdDocumentoCartera AND ac.rn = 1
LEFT JOIN AcuerdoIncumplido ai ON ai.IdDocumentoCartera = d.IdDocumentoCartera
LEFT JOIN ResumenCliente rc ON rc.IdCliente = d.IdCliente
WHERE d.Activo = 1
  AND d.SaldoPendiente > 0;
GO
