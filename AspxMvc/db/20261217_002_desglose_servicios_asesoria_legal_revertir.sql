SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTServicioDesgloseConcepto', 'U') IS NOT NULL
        DROP TABLE dbo.GTServicioDesgloseConcepto;

    IF OBJECT_ID('dbo.GTServicioDesgloseCabecera', 'U') IS NOT NULL
        DROP TABLE dbo.GTServicioDesgloseCabecera;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT OBJECT_ID('dbo.GTServicioDesgloseCabecera', 'U') AS TablaCabeceraId,
       OBJECT_ID('dbo.GTServicioDesgloseConcepto', 'U') AS TablaConceptoId;
