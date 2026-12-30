-- ====================================================================================================
-- Script: db/20261230_003_bolsa_confirmacion.sql
-- Propósito: Agregar estado de confirmación definitiva y trazabilidad a dbo.GTBolsaNegociacion
--            para habilitar LIQ_TRANSF_BOLSA sin contabilizar registros editables en BORRADOR.
-- Estado: PROPUESTO — NO EJECUTADO. Requiere autorización expresa de DBA / Negocio.
-- Idempotencia: Verifica COL_LENGTH y sys.check_constraints antes de aplicar cambios.
-- ====================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.GTBolsaNegociacion', N'U') IS NULL
        THROW 50001, 'No existe dbo.GTBolsaNegociacion.', 1;

    IF COL_LENGTH(N'dbo.GTBolsaNegociacion', N'estadoConfirmacion') IS NULL
    BEGIN
        ALTER TABLE dbo.GTBolsaNegociacion
            ADD estadoConfirmacion VARCHAR(20) NOT NULL
                CONSTRAINT DF_GTBolsa_EstadoConf DEFAULT ('BORRADOR');
    END;

    IF COL_LENGTH(N'dbo.GTBolsaNegociacion', N'fechaConfirmacion') IS NULL
    BEGIN
        ALTER TABLE dbo.GTBolsaNegociacion
            ADD fechaConfirmacion DATETIME NULL;
    END;

    IF COL_LENGTH(N'dbo.GTBolsaNegociacion', N'usuarioConfirmacion') IS NULL
    BEGIN
        ALTER TABLE dbo.GTBolsaNegociacion
            ADD usuarioConfirmacion INT NULL;
    END;

    -- Usar SQL dinámico para que SQL Server compile la restricción CHECK después de agregar la columna en el mismo lote.
    IF COL_LENGTH(N'dbo.GTBolsaNegociacion', N'estadoConfirmacion') IS NOT NULL
       AND NOT EXISTS (
           SELECT 1
           FROM sys.check_constraints
           WHERE name = N'CK_GTBolsa_EstadoConf'
             AND parent_object_id = OBJECT_ID(N'dbo.GTBolsaNegociacion')
       )
    BEGIN
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.GTBolsaNegociacion
                ADD CONSTRAINT CK_GTBolsa_EstadoConf
                    CHECK (estadoConfirmacion IN (''BORRADOR'', ''CONFIRMADA''));';
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
