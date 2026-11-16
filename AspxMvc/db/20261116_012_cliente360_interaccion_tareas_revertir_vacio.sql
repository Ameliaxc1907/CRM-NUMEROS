-- Cliente 360 - Fase 09: reversion segura solo cuando no existen tareas vinculadas.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Xperticia360InteraccionTarea', N'U') IS NOT NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Xperticia360InteraccionTarea)
            THROW 51651, 'No se puede revertir Xperticia360InteraccionTarea porque contiene registros.', 1;

        DROP TABLE dbo.Xperticia360InteraccionTarea;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
