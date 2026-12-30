-- ====================================================================================================
-- Script: db/20261230_002_gtingresos_reembolso.sql
-- Propósito: Agregar discriminador persistente esReembolso y vínculo opcional idBolsaNegociacion
--            a dbo.GTINGRESOS para identificar de forma inequívoca facturas de reembolso de Bolsa
--            (LIQ_FACTURA_REEMBOLSO) sin afectar registros históricos ni facturas normales.
-- Estado: PROPUESTO — NO EJECUTADO. Requiere autorización expresa de DBA / Negocio.
-- Idempotencia: Verifica COL_LENGTH y sys.foreign_keys antes de aplicar cambios.
-- ====================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.GTINGRESOS', N'U') IS NULL
        THROW 50001, 'No existe dbo.GTINGRESOS.', 1;

    IF COL_LENGTH(N'dbo.GTINGRESOS', N'esReembolso') IS NULL
    BEGIN
        ALTER TABLE dbo.GTINGRESOS
            ADD esReembolso BIT NOT NULL
                CONSTRAINT DF_GTINGRESOS_esReembolso DEFAULT (0);
    END;

    IF COL_LENGTH(N'dbo.GTINGRESOS', N'idBolsaNegociacion') IS NULL
    BEGIN
        ALTER TABLE dbo.GTINGRESOS
            ADD idBolsaNegociacion INT NULL;
    END;

    IF OBJECT_ID(N'dbo.GTBolsaNegociacion', N'U') IS NOT NULL
       AND NOT EXISTS (
           SELECT 1
           FROM sys.foreign_keys
           WHERE name = N'FK_GTINGRESOS_GTBolsaNegociacion'
             AND parent_object_id = OBJECT_ID(N'dbo.GTINGRESOS')
       )
    BEGIN
        ALTER TABLE dbo.GTINGRESOS
            ADD CONSTRAINT FK_GTINGRESOS_GTBolsaNegociacion
                FOREIGN KEY (idBolsaNegociacion) REFERENCES dbo.GTBolsaNegociacion (Id);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
