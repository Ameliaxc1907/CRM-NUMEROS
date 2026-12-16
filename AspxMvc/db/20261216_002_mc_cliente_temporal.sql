-- ============================================================================
-- Script idempotente (NO EJECUTADO AUTOMATICAMENTE - ejecutar manualmente)
-- Mejora de persistencia: soporte explícito para cliente registrado vs temporal
-- en dbo.GTCOTIZACION_MANEJO_CONTABLE (sin crear registros en dbo.CLIENTES).
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTCOTIZACION_MANEJO_CONTABLE', 'U') IS NOT NULL
    BEGIN
        -- Permitir IdCliente NULL cuando la cotización es de cliente no registrado (temporal)
        IF EXISTS (
            SELECT 1
            FROM sys.columns
            WHERE object_id = OBJECT_ID('dbo.GTCOTIZACION_MANEJO_CONTABLE')
              AND name = 'IdCliente'
              AND is_nullable = 0
        )
        BEGIN
            ALTER TABLE dbo.GTCOTIZACION_MANEJO_CONTABLE
                ALTER COLUMN IdCliente INT NULL;
        END;

        -- Agregar bandera EsClienteRegistrado si no existe
        IF COL_LENGTH('dbo.GTCOTIZACION_MANEJO_CONTABLE', 'EsClienteRegistrado') IS NULL
        BEGIN
            ALTER TABLE dbo.GTCOTIZACION_MANEJO_CONTABLE
                ADD EsClienteRegistrado BIT NOT NULL
                    CONSTRAINT DF_GTMC_EsClienteReg DEFAULT (0);
        END;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    DECLARE @ErrMsg NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @ErrSev INT = ERROR_SEVERITY();
    DECLARE @ErrState INT = ERROR_STATE();
    RAISERROR(@ErrMsg, @ErrSev, @ErrState);
END CATCH;
GO
