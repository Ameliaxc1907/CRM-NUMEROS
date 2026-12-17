SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTServicioDesgloseServicioAsociado', 'U') IS NOT NULL
        DROP TABLE dbo.GTServicioDesgloseServicioAsociado;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT OBJECT_ID('dbo.GTServicioDesgloseServicioAsociado', 'U') AS TablaServiciosAsociadosId;
