-- Cliente 360 - Fase 10: reversion segura solo cuando no existen cambios registrados.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Xperticia360TareaCambio', N'U') IS NOT NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Xperticia360TareaCambio)
            THROW 51661, 'No se puede revertir Xperticia360TareaCambio porque contiene registros.', 1;

        DROP TABLE dbo.Xperticia360TareaCambio;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
