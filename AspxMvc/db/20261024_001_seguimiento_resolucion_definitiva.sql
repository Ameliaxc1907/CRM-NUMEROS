-- ====================================================================================================
-- Script: db/20261024_001_seguimiento_resolucion_definitiva.sql
-- Descripcin: Columnas de soporte para Resolucin Definitiva SRI y diferenciacin de saldos en Seguimiento.
-- Mdulo: Gestin Tributaria - Devolucin de Renta / Resolucin Definitiva SRI (Fase 5)
-- Dependencias: dbo.GTSEGUIMIENTOTRAMITES
-- Idempotencia: Verificacin con COL_LENGTH antes de alteracin de tabla.
-- ====================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITES', 'U') IS NOT NULL
    BEGIN
        -- 1. Nmero de Nota de Crdito emitida por el SRI
        IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'numeroNotaCredito') IS NULL
        BEGIN
            ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES 
                ADD numeroNotaCredito NVARCHAR(100) NULL;
        END;

        -- 2. Fecha de Resolucin Firme
        IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'fechaResolucionFirme') IS NULL
        BEGIN
            ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES 
                ADD fechaResolucionFirme DATETIME NULL;
        END;

        -- 3. Bandera de confirmacin/validacin manual de resolucin para proteger frente a scraping
        IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'resolucionValidada') IS NULL
        BEGIN
            ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES 
                ADD resolucionValidada BIT NOT NULL 
                    CONSTRAINT DF_GTSEGUIMIENTOTRAMITES_resolucionValidada DEFAULT (0);
        END;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/*
-- ====================================================================================================
-- ROLLBACK (COMENTADO - EJECUTAR sNICAMENTE PARA REVERTIR ESTE SCRIPT)
-- ====================================================================================================
IF OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITES', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'resolucionValidada') IS NOT NULL
    BEGIN
        ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES DROP CONSTRAINT DF_GTSEGUIMIENTOTRAMITES_resolucionValidada;
        ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES DROP COLUMN resolucionValidada;
    END;
    IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'fechaResolucionFirme') IS NOT NULL
        ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES DROP COLUMN fechaResolucionFirme;
    IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'numeroNotaCredito') IS NOT NULL
        ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES DROP COLUMN numeroNotaCredito;
END;
GO
*/
