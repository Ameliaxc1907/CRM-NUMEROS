SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTServicioDesgloseServicioAsociado', 'U') IS NULL
    BEGIN
        THROW 51002, 'Debe ejecutarse primero 20261217_003_desglose_servicios_asociados.sql.', 1;
    END;

    IF EXISTS (
        SELECT 1
        FROM sys.foreign_keys
        WHERE name = 'FK_GTServicioDesgloseServicioAsociado_Servicio'
          AND parent_object_id = OBJECT_ID('dbo.GTServicioDesgloseServicioAsociado')
    )
    BEGIN
        ALTER TABLE dbo.GTServicioDesgloseServicioAsociado
            DROP CONSTRAINT FK_GTServicioDesgloseServicioAsociado_Servicio;
    END;

    ALTER TABLE dbo.GTServicioDesgloseServicioAsociado
        ALTER COLUMN IdServicio INT NULL;

    ALTER TABLE dbo.GTServicioDesgloseServicioAsociado
        ALTER COLUMN DescripcionServicio NVARCHAR(350) NOT NULL;

    IF COL_LENGTH('dbo.GTServicioDesgloseServicioAsociado', 'OrigenServicio') IS NULL
        ALTER TABLE dbo.GTServicioDesgloseServicioAsociado
            ADD OrigenServicio NVARCHAR(30) NOT NULL CONSTRAINT DF_GTServAsoc_Origen DEFAULT (N'CATALOGO_INTERNO');

    IF COL_LENGTH('dbo.GTServicioDesgloseServicioAsociado', 'CodigoCatalogo') IS NULL
        ALTER TABLE dbo.GTServicioDesgloseServicioAsociado
            ADD CodigoCatalogo NVARCHAR(40) NULL;

    IF COL_LENGTH('dbo.GTServicioDesgloseServicioAsociado', 'CategoriaAuxiliar') IS NULL
        ALTER TABLE dbo.GTServicioDesgloseServicioAsociado
            ADD CategoriaAuxiliar NVARCHAR(60) NULL;

    IF COL_LENGTH('dbo.GTServicioDesgloseServicioAsociado', 'DescripcionDetalle') IS NULL
        ALTER TABLE dbo.GTServicioDesgloseServicioAsociado
            ADD DescripcionDetalle NVARCHAR(500) NULL;

    IF COL_LENGTH('dbo.GTServicioDesgloseServicioAsociado', 'ObservacionInterna') IS NULL
        ALTER TABLE dbo.GTServicioDesgloseServicioAsociado
            ADD ObservacionInterna NVARCHAR(500) NULL;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;

-- Consultas de verificación:
SELECT c.name, TYPE_NAME(c.user_type_id) AS Tipo, c.max_length, c.is_nullable
FROM sys.columns c
WHERE c.object_id = OBJECT_ID('dbo.GTServicioDesgloseServicioAsociado')
ORDER BY c.column_id;
