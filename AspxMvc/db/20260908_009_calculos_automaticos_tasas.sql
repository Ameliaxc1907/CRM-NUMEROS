SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/*
Asegura que los cálculos derivados de Seguimiento de Trámites sean automáticos:

    tasaVenta = tasa * tasaExito
    ventaPronosticada = valorSolicitado * tasaVenta

Ejemplo:
    tasa = 0.10
    tasaExito = 0.85
    tasaVenta = 0.085 (8.5%)
    valorSolicitado = 608.48
    ventaPronosticada = 51.7208 (se muestra como 51.72)

El script solo modifica las columnas derivadas si no existen como columnas calculadas
con una definición compatible. No altera tasa, tasaExito ni valorSolicitado.
*/

IF OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITES','U') IS NULL
    THROW 50001, 'No existe dbo.GTSEGUIMIENTOTRAMITES.', 1;

IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','tasa') IS NULL
   OR COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','tasaExito') IS NULL
   OR COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','valorSolicitado') IS NULL
    THROW 50002, 'Faltan columnas base tasa, tasaExito o valorSolicitado.', 1;
GO

DECLARE @CorregirTasaVenta BIT = 0;
DECLARE @CorregirVentaPronosticada BIT = 0;

IF NOT EXISTS
(
    SELECT 1
    FROM sys.computed_columns cc
    INNER JOIN sys.tables t ON t.object_id=cc.object_id
    INNER JOIN sys.schemas s ON s.schema_id=t.schema_id
    WHERE s.name='dbo'
      AND t.name='GTSEGUIMIENTOTRAMITES'
      AND cc.name='tasaVenta'
      AND REPLACE(REPLACE(REPLACE(LOWER(cc.definition),'[',''),']',''),' ','') LIKE '%tasa*tasaexito%'
)
    SET @CorregirTasaVenta=1;

IF NOT EXISTS
(
    SELECT 1
    FROM sys.computed_columns cc
    INNER JOIN sys.tables t ON t.object_id=cc.object_id
    INNER JOIN sys.schemas s ON s.schema_id=t.schema_id
    WHERE s.name='dbo'
      AND t.name='GTSEGUIMIENTOTRAMITES'
      AND cc.name='ventaPronosticada'
      AND REPLACE(REPLACE(REPLACE(LOWER(cc.definition),'[',''),']',''),' ','') LIKE '%valorsolicitado%'
      AND REPLACE(REPLACE(REPLACE(LOWER(cc.definition),'[',''),']',''),' ','') LIKE '%tasa*tasaexito%'
)
    SET @CorregirVentaPronosticada=1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF @CorregirTasaVenta=1
    BEGIN
        IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','tasaVenta') IS NOT NULL
            ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES DROP COLUMN tasaVenta;

        ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES ADD tasaVenta AS
        (
            CASE
                WHEN tasa IS NULL OR tasaExito IS NULL THEN NULL
                ELSE tasa * tasaExito
            END
        ) PERSISTED;
    END;

    IF @CorregirVentaPronosticada=1
    BEGIN
        IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','ventaPronosticada') IS NOT NULL
            ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES DROP COLUMN ventaPronosticada;

        ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES ADD ventaPronosticada AS
        (
            CASE
                WHEN tasa IS NULL OR tasaExito IS NULL THEN NULL
                ELSE valorSolicitado * (tasa * tasaExito)
            END
        ) PERSISTED;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

SELECT TOP (20)
    sec,
    nombreRazonSocial,
    valorSolicitado,
    tasa,
    tasaExito,
    tasaVenta,
    ventaPronosticada
FROM dbo.GTSEGUIMIENTOTRAMITES
ORDER BY sec DESC;
GO
