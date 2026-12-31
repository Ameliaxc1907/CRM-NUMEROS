-- ============================================================================
-- SANEAMIENTO TRANSACCIONAL DEFINITIVO DE 5 VENTAS DE PRUEBA AUTORIZADAS
-- Servidor: 190-204-178-68\SQLEXPRESS | Base: db_aab800_numerosacesores
-- SEC autorizados: 2198, 2284, 2285, 2303, 3316
--
-- Mecanismo: retiro logico nativo del CRM (0 DELETE fisicos, 0 ruptura de FKs,
-- 0 modificacion de codigo/reglas/flujos, 0 alteracion de MIGRACION_2027_EXCEL
-- ni de los 4 registros ambiguos 2092, 2108, 2109, 2110).
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF @@SERVERNAME <> N'190-204-178-68\SQLEXPRESS' OR DB_NAME() <> N'db_aab800_numerosacesores'
    THROW 57001, 'STOP: Destino no corresponde a CLOUD db_aab800_numerosacesores.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Autorizados TABLE (sec int NOT NULL PRIMARY KEY);
    INSERT INTO @Autorizados (sec) VALUES (2198),(2284),(2285),(2303),(3316);

    -- Guardas estrictas: ninguno en MIGRACION_2027_EXCEL, ninguno con pagos, ninguno con liquidaciones
    IF EXISTS (
        SELECT 1
        FROM dbo.GTCLIENTESSERVICIOS s WITH (UPDLOCK, HOLDLOCK)
        JOIN @Autorizados a ON a.sec = s.sec
        WHERE EXISTS (SELECT 1 FROM dbo.CobranzaDocumento d WHERE d.IdOrigen = s.sec AND d.OrigenDocumento = 'MIGRACION_2027_EXCEL')
           OR EXISTS (SELECT 1 FROM dbo.CobranzaPago p JOIN dbo.CobranzaDocumento d ON d.IdDocumentoCartera = p.IdDocumentoCartera WHERE d.IdOrigen = s.sec)
           OR EXISTS (SELECT 1 FROM dbo.GTLiquidacionDevolucion l WHERE l.VentaId = s.sec)
    )
        THROW 57002, 'STOP: Uno o mas SEC autorizados presenta migracion 2027, pagos o liquidaciones. Rollback aplicado.', 1;

    -- 1. Retiro logico en GTCLIENTESSERVICIOS (exactamente 5 filas)
    UPDATE s
       SET s.estado = 'ELIMINADO',
           s.estadoEliminado = 'SI'
    FROM dbo.GTCLIENTESSERVICIOS s
    JOIN @Autorizados a ON a.sec = s.sec
    WHERE ISNULL(s.estadoEliminado, 'NO') <> 'SI';

    DECLARE @cntVentas int = @@ROWCOUNT;
    IF @cntVentas <> 5
        THROW 57003, 'STOP: Filas afectadas en GTCLIENTESSERVICIOS <> 5. Rollback aplicado.', 1;

    -- 2. Inactivacion logica de CobranzaDocumento activo exclusivo de prueba (#1998 de sec=3316, exactamente 1 fila)
    UPDATE d
       SET d.Activo = 0,
           d.EstadoCobranza = 'ANULADO_PRUEBA',
           d.FechaActualizacion = GETDATE(),
           d.UsuarioActualizacion = 1
    FROM dbo.CobranzaDocumento d WITH (UPDLOCK, HOLDLOCK)
    JOIN @Autorizados a ON a.sec = d.IdOrigen
    WHERE d.Activo = 1
      AND ISNULL(d.OrigenDocumento, '') <> 'MIGRACION_2027_EXCEL';

    DECLARE @cntDocs int = @@ROWCOUNT;
    IF @cntDocs <> 1
        THROW 57004, 'STOP: Filas afectadas en CobranzaDocumento <> 1. Rollback aplicado.', 1;

    -- 3. Cancelacion logica nativa en GTORDENESDEVOLUCIONES (Ordenes #52, #53, #67, #72 -> Estado='CANCELAR', exactamente 4 filas)
    UPDATE o
       SET o.Estado = 'CANCELAR',
           o.FechaActualizacion = GETDATE(),
           o.ActualizadoPor = 1
    FROM dbo.GTORDENESDEVOLUCIONES o WITH (UPDLOCK, HOLDLOCK)
    JOIN @Autorizados a ON a.sec = o.VentaId
    WHERE o.Id IN (52, 53, 67, 72)
      AND o.Estado IN ('PREANALISIS', 'PROCESAR');

    DECLARE @cntOrdenes int = @@ROWCOUNT;
    IF @cntOrdenes <> 4
        THROW 57005, 'STOP: Filas afectadas en GTORDENESDEVOLUCIONES <> 4. Rollback aplicado.', 1;

    -- 4. Inactivacion logica de SC_RenovacionSerie (#2081 de sec=2284, exactamente 1 fila)
    UPDATE e
       SET e.Activa = 0
    FROM dbo.SC_RenovacionSerie e WITH (UPDLOCK, HOLDLOCK)
    JOIN @Autorizados a ON a.sec = e.VentaOriginalId
    WHERE e.Id = 2081 AND e.Activa = 1;

    DECLARE @cntSeries int = @@ROWCOUNT;
    IF @cntSeries <> 1
        THROW 57006, 'STOP: Filas afectadas en SC_RenovacionSerie <> 1. Rollback aplicado.', 1;

    COMMIT TRANSACTION;

    SELECT @cntVentas AS VentasRetiradas, @cntDocs AS DocsInactivados, @cntOrdenes AS OrdenesCanceladas, @cntSeries AS SeriesInactivadas;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
