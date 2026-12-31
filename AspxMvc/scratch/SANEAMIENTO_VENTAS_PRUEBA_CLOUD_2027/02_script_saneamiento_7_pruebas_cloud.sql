-- ============================================================================
-- FASE 5 — SANEAMIENTO TRANSACCIONAL DE 7 VENTAS DE PRUEBA CONFIRMADAS (CLOUD)
-- Destino verificado: 190-204-178-68\SQLEXPRESS / db_aab800_numerosacesores
--
-- Mecanismo: retiro logico nativo del CRM (estado='ELIMINADO', estadoEliminado='SI')
-- e inactivacion logica (Activo=0) de sus 2 CobranzaDocumento exclusivos de prueba.
-- CERO DELETE fisicos, CERO ruptura de FKs, CERO alteracion de servicios protegidos
-- (60/61/68/69) ni de MIGRACION_2027_EXCEL.
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF @@SERVERNAME <> N'190-204-178-68\SQLEXPRESS' OR DB_NAME() <> N'db_aab800_numerosacesores'
    THROW 56001, 'STOP: Destino no corresponde a CLOUD db_aab800_numerosacesores.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Objetivos TABLE (sec int NOT NULL PRIMARY KEY);
    INSERT INTO @Objetivos (sec) VALUES (2240),(2241),(3315),(3318),(3319),(3334),(3335);

    -- Validar que ninguno pertenezca a servicios protegidos (60/61/68/69) ni a MIGRACION_2027_EXCEL ni tenga pagos
    IF EXISTS (
        SELECT 1
        FROM dbo.GTCLIENTESSERVICIOS s WITH (UPDLOCK, HOLDLOCK)
        JOIN @Objetivos o ON o.sec = s.sec
        WHERE s.idServicio IN (60,61,68,69)
           OR EXISTS (SELECT 1 FROM dbo.CobranzaDocumento d WHERE d.IdOrigen = s.sec AND d.OrigenDocumento = 'MIGRACION_2027_EXCEL')
           OR EXISTS (SELECT 1 FROM dbo.CobranzaPago p JOIN dbo.CobranzaDocumento d ON d.IdDocumentoCartera = p.IdDocumentoCartera WHERE d.IdOrigen = s.sec)
    )
        THROW 56002, 'STOP: Uno o mas objetivos incumple proteccion de servicio, migracion 2027 o tiene pagos.', 1;

    -- 1. Retiro logico en GTCLIENTESSERVICIOS (exactamente 7 filas esperadas)
    UPDATE s
       SET s.estado = 'ELIMINADO',
           s.estadoEliminado = 'SI'
    FROM dbo.GTCLIENTESSERVICIOS s
    JOIN @Objetivos o ON o.sec = s.sec
    WHERE ISNULL(s.estadoEliminado, 'NO') <> 'SI';

    DECLARE @vtaAfectadas int = @@ROWCOUNT;
    IF @vtaAfectadas <> 7
        THROW 56003, 'STOP: Filas afectadas en GTCLIENTESSERVICIOS no coincide con las 7 esperadas. Rollback aplicado.', 1;

    -- 2. Inactivacion logica en CobranzaDocumento (solo documentos activos no-MIGRACION_2027_EXCEL de esos 7 sec)
    UPDATE d
       SET d.Activo = 0,
           d.EstadoCobranza = 'ANULADO_PRUEBA',
           d.FechaActualizacion = GETDATE(),
           d.UsuarioActualizacion = 1
    FROM dbo.CobranzaDocumento d WITH (UPDLOCK, HOLDLOCK)
    JOIN @Objetivos o ON o.sec = d.IdOrigen
    WHERE d.Activo = 1
      AND ISNULL(d.OrigenDocumento, '') <> 'MIGRACION_2027_EXCEL';

    DECLARE @docsAfectados int = @@ROWCOUNT;

    COMMIT TRANSACTION;

    SELECT @vtaAfectadas AS VentasRetiradasLogicamente, @docsAfectados AS DocsPruebaInactivados;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
