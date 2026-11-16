-- Cliente 360 - Fase 12: reversion segura solo cuando no existen alertas manuales.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Xperticia360AlertaManual', N'U') IS NOT NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Xperticia360AlertaManual)
            THROW 51681, 'No se puede revertir Xperticia360AlertaManual porque contiene registros.', 1;

        IF OBJECT_ID(N'dbo.Xperticia360AlertaManualCambio', N'U') IS NOT NULL
            DROP TABLE dbo.Xperticia360AlertaManualCambio;
        DROP TABLE dbo.Xperticia360AlertaManual;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
