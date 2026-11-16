-- Cliente 360 - Fase 11: reversion segura solo cuando no existen preferencias registradas.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Xperticia360Preferencia', N'U') IS NOT NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Xperticia360Preferencia)
            THROW 51671, 'No se puede revertir Xperticia360Preferencia porque contiene registros.', 1;

        DROP TABLE dbo.Xperticia360Preferencia;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
