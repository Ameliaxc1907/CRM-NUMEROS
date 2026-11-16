-- Cliente 360 - Fase 14: reversion segura solo cuando no existen asignaciones.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Xperticia360InteraccionEtiqueta', N'U') IS NOT NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Xperticia360InteraccionEtiqueta)
            THROW 51691, 'No se puede revertir Xperticia360InteraccionEtiqueta porque contiene registros.', 1;

        DROP TABLE dbo.Xperticia360InteraccionEtiqueta;
    END;

    IF OBJECT_ID(N'dbo.Xperticia360Etiqueta', N'U') IS NOT NULL
        DROP TABLE dbo.Xperticia360Etiqueta;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
