-- ====================================================================================================
-- Script: db/20261026_001_liquidacion_factura_externa.sql
-- Descripción: Adición de campos para registro de factura manual/externa de honorarios comerciales y monto facturado.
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

        IF COL_LENGTH('dbo.GTLiquidacionDevolucion', 'MontoFacturaHonorarios') IS NULL
        BEGIN
            ALTER TABLE dbo.GTLiquidacionDevolucion
                ADD MontoFacturaHonorarios DECIMAL(18,2) NULL;
        END;
    END;

    -- Garantizar soporte de resolución en seguimiento si aún no existieran
    IF OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITES', 'U') IS NOT NULL
    BEGIN
        IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'numeroNotaCredito') IS NULL
        BEGIN
            ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES ADD numeroNotaCredito NVARCHAR(100) NULL;
        END;

        IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'fechaResolucionFirme') IS NULL
        BEGIN
            ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES ADD fechaResolucionFirme DATETIME NULL;
        END;

        IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'resolucionValidada') IS NULL
        BEGIN
            ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES ADD resolucionValidada BIT NOT NULL CONSTRAINT DF_GTSEGUIMIENTOTRAMITES_resolucionValidada DEFAULT (0);
        END;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO