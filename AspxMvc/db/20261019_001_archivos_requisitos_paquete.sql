SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.VentaPaqueteFacturacion','U') IS NULL
    THROW 50001, 'Aplique primero 20261015_001_datos_paquete_facturacion.sql.', 1;

IF COL_LENGTH('dbo.VentaPaqueteFacturacion','NombreFirma') IS NULL
    ALTER TABLE dbo.VentaPaqueteFacturacion ADD NombreFirma NVARCHAR(260) NULL;
IF COL_LENGTH('dbo.VentaPaqueteFacturacion','DocumentoFirma') IS NULL
    ALTER TABLE dbo.VentaPaqueteFacturacion ADD DocumentoFirma VARBINARY(MAX) NULL;
IF COL_LENGTH('dbo.VentaPaqueteFacturacion','NombreClave') IS NULL
    ALTER TABLE dbo.VentaPaqueteFacturacion ADD NombreClave NVARCHAR(260) NULL;
IF COL_LENGTH('dbo.VentaPaqueteFacturacion','DocumentoClave') IS NULL
    ALTER TABLE dbo.VentaPaqueteFacturacion ADD DocumentoClave VARBINARY(MAX) NULL;

COMMIT;
