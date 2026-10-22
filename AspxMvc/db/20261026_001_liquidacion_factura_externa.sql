-- ====================================================================================================
-- Script: db/20261026_001_liquidacion_factura_externa.sql
-- Descripción: Adición de campos para registro de factura manual/externa de honorarios comerciales.
-- Módulo: Gestión Tributaria - Devolución de Renta / Liquidación Comercial (Fase 7 - Decisión D-5)
-- Dependencias: dbo.GTLiquidacionDevolucion
-- Idempotencia: Verificación con COL_LENGTH antes de agregar columnas.
-- ====================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTLiquidacionDevolucion', 'U') IS NOT NULL
    BEGIN
        IF COL_LENGTH('dbo.GTLiquidacionDevolucion', 'NumeroFacturaHonorarios') IS NULL
        BEGIN
            ALTER TABLE dbo.GTLiquidacionDevolucion
                ADD NumeroFacturaHonorarios VARCHAR(100) NULL;
        END;

        IF COL_LENGTH('dbo.GTLiquidacionDevolucion', 'FechaFacturaHonorarios') IS NULL
        BEGIN
            ALTER TABLE dbo.GTLiquidacionDevolucion
                ADD FechaFacturaHonorarios DATETIME NULL;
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
-- ROLLBACK (COMENTADO - EJECUTAR ÚNICAMENTE PARA REVERTIR ESTE SCRIPT)
-- ====================================================================================================
IF COL_LENGTH('dbo.GTLiquidacionDevolucion', 'NumeroFacturaHonorarios') IS NOT NULL
    ALTER TABLE dbo.GTLiquidacionDevolucion DROP COLUMN NumeroFacturaHonorarios;
IF COL_LENGTH('dbo.GTLiquidacionDevolucion', 'FechaFacturaHonorarios') IS NOT NULL
    ALTER TABLE dbo.GTLiquidacionDevolucion DROP COLUMN FechaFacturaHonorarios;
GO
*/
