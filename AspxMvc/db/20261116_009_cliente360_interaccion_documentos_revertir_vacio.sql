-- Cliente 360 - Fase 07: reversion segura solo cuando no existen documentos vinculados.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Xperticia360InteraccionDocumento', N'U') IS NOT NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Xperticia360InteraccionDocumento)
            THROW 51641, 'No se puede revertir Xperticia360InteraccionDocumento porque contiene registros.', 1;

        DROP TABLE dbo.Xperticia360InteraccionDocumento;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
