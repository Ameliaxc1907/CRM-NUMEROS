SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTServicioDesgloseServicioAsociado', 'U') IS NOT NULL
    BEGIN
        IF COL_LENGTH('dbo.GTServicioDesgloseServicioAsociado', 'ObservacionInterna') IS NOT NULL
            ALTER TABLE dbo.GTServicioDesgloseServicioAsociado DROP COLUMN ObservacionInterna;

        IF COL_LENGTH('dbo.GTServicioDesgloseServicioAsociado', 'DescripcionDetalle') IS NOT NULL
            ALTER TABLE dbo.GTServicioDesgloseServicioAsociado DROP COLUMN DescripcionDetalle;

        IF COL_LENGTH('dbo.GTServicioDesgloseServicioAsociado', 'CategoriaAuxiliar') IS NOT NULL
            ALTER TABLE dbo.GTServicioDesgloseServicioAsociado DROP COLUMN CategoriaAuxiliar;

        IF COL_LENGTH('dbo.GTServicioDesgloseServicioAsociado', 'CodigoCatalogo') IS NOT NULL
            ALTER TABLE dbo.GTServicioDesgloseServicioAsociado DROP COLUMN CodigoCatalogo;

        IF COL_LENGTH('dbo.GTServicioDesgloseServicioAsociado', 'OrigenServicio') IS NOT NULL
        BEGIN
            IF OBJECT_ID('dbo.DF_GTServAsoc_Origen', 'D') IS NOT NULL
                ALTER TABLE dbo.GTServicioDesgloseServicioAsociado DROP CONSTRAINT DF_GTServAsoc_Origen;
            ALTER TABLE dbo.GTServicioDesgloseServicioAsociado DROP COLUMN OrigenServicio;
        END;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT c.name
FROM sys.columns c
WHERE c.object_id = OBJECT_ID('dbo.GTServicioDesgloseServicioAsociado')
ORDER BY c.column_id;
