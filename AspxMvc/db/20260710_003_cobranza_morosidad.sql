IF OBJECT_ID('dbo.CobranzaEstadoMorosidad', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaEstadoMorosidad
    (
        IdEstadoMorosidad INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Codigo NVARCHAR(30) NOT NULL,
        Descripcion NVARCHAR(80) NOT NULL,
        DiasMoraDesde INT NULL,
        DiasMoraHasta INT NULL,
        AccionSugerida NVARCHAR(120) NOT NULL,
        EscalamientoSugerido NVARCHAR(30) NOT NULL CONSTRAINT DF_CobranzaEstadoMorosidad_Escalamiento DEFAULT ('COBRANZA'),
        OrdenVisual INT NOT NULL CONSTRAINT DF_CobranzaEstadoMorosidad_Orden DEFAULT (0),
        Activo BIT NOT NULL CONSTRAINT DF_CobranzaEstadoMorosidad_Activo DEFAULT (1)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_CobranzaEstadoMorosidad_Codigo' AND object_id = OBJECT_ID('dbo.CobranzaEstadoMorosidad'))
BEGIN
    CREATE UNIQUE INDEX UX_CobranzaEstadoMorosidad_Codigo
        ON dbo.CobranzaEstadoMorosidad (Codigo);
END;
GO

MERGE dbo.CobranzaEstadoMorosidad AS destino
USING
(
    SELECT 'VIGENTE' AS Codigo, 'Vigente' AS Descripcion, 0 AS DiasMoraDesde, 0 AS DiasMoraHasta, 'Enviar estado de cuenta' AS AccionSugerida, 'COBRANZA' AS EscalamientoSugerido, 1 AS OrdenVisual
    UNION ALL SELECT 'MORA_LEVE', 'Mora leve', 1, 30, 'Nueva llamada', 'COBRANZA', 2
    UNION ALL SELECT 'MORA_MEDIA', 'Mora media', 31, 60, 'Enviar recordatorio', 'COBRANZA', 3
    UNION ALL SELECT 'MORA_ALTA', 'Mora alta', 61, 90, 'Generar acuerdo de pago', 'COBRANZA', 4
    UNION ALL SELECT 'MORA_CRITICA', 'Mora critica', 91, NULL, 'Bloquear / suspender servicio', 'SUPERVISOR', 5
    UNION ALL SELECT 'EN_DISPUTA', 'En disputa', NULL, NULL, 'Escalar a supervisor', 'SUPERVISOR', 6
    UNION ALL SELECT 'SUSPENDIDO', 'Suspendido', NULL, NULL, 'Enviar estado de cuenta', 'COBRANZA', 7
    UNION ALL SELECT 'INCOBRABLE', 'Incobrable', NULL, NULL, 'Escalar a supervisor', 'SUPERVISOR', 8
) AS origen
ON destino.Codigo = origen.Codigo
WHEN MATCHED THEN
    UPDATE SET
        destino.Descripcion = origen.Descripcion,
        destino.DiasMoraDesde = origen.DiasMoraDesde,
        destino.DiasMoraHasta = origen.DiasMoraHasta,
        destino.AccionSugerida = origen.AccionSugerida,
        destino.EscalamientoSugerido = origen.EscalamientoSugerido,
        destino.OrdenVisual = origen.OrdenVisual,
        destino.Activo = 1
WHEN NOT MATCHED THEN
    INSERT (Codigo, Descripcion, DiasMoraDesde, DiasMoraHasta, AccionSugerida, EscalamientoSugerido, OrdenVisual, Activo)
    VALUES (origen.Codigo, origen.Descripcion, origen.DiasMoraDesde, origen.DiasMoraHasta, origen.AccionSugerida, origen.EscalamientoSugerido, origen.OrdenVisual, 1);
GO
