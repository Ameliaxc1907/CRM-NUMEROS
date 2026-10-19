SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.FacturacionElectronicaFacturas', 'U') IS NULL
    THROW 50000, 'Ejecute primero 20261008_001_facturas_manuales.sql.', 1;

IF COL_LENGTH('dbo.FacturacionElectronicaFacturas', 'FormaPago') IS NULL
    ALTER TABLE dbo.FacturacionElectronicaFacturas ADD FormaPago VARCHAR(2) NULL;

COMMIT TRANSACTION;
