SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.FacturacionElectronicaFacturas', 'U') IS NULL
    THROW 50000, 'Ejecute primero 20261008_001_facturas_manuales.sql.', 1;

-- Se conserva el número de los registros anteriores, aunque el nuevo formulario no lo exige.
IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.FacturacionElectronicaFacturas')
           AND name = 'UX_FacturacionElectronicaFacturas_VentaNumero' AND has_filter = 0)
    DROP INDEX UX_FacturacionElectronicaFacturas_VentaNumero ON dbo.FacturacionElectronicaFacturas;
IF COLUMNPROPERTY(OBJECT_ID('dbo.FacturacionElectronicaFacturas'), 'NumFactura', 'AllowsNull') = 0
    ALTER TABLE dbo.FacturacionElectronicaFacturas ALTER COLUMN NumFactura VARCHAR(17) NULL;
ALTER TABLE dbo.FacturacionElectronicaFacturas ALTER COLUMN Ruc VARCHAR(15) NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.FacturacionElectronicaFacturas')
               AND name = 'UX_FacturacionElectronicaFacturas_VentaNumero')
    CREATE UNIQUE INDEX UX_FacturacionElectronicaFacturas_VentaNumero
        ON dbo.FacturacionElectronicaFacturas(VentaId, NumFactura) WHERE NumFactura IS NOT NULL;

IF COL_LENGTH('dbo.FacturacionElectronicaFacturas', 'Direccion') IS NULL
    ALTER TABLE dbo.FacturacionElectronicaFacturas ADD Direccion NVARCHAR(500) NULL;
IF COL_LENGTH('dbo.FacturacionElectronicaFacturas', 'Telefono') IS NULL
    ALTER TABLE dbo.FacturacionElectronicaFacturas ADD Telefono NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.FacturacionElectronicaFacturas', 'Correo') IS NULL
    ALTER TABLE dbo.FacturacionElectronicaFacturas ADD Correo NVARCHAR(254) NULL;
IF COL_LENGTH('dbo.FacturacionElectronicaFacturas', 'Detalle') IS NULL
    ALTER TABLE dbo.FacturacionElectronicaFacturas ADD Detalle NVARCHAR(2000) NULL;
IF COL_LENGTH('dbo.FacturacionElectronicaFacturas', 'Cantidad') IS NULL
    ALTER TABLE dbo.FacturacionElectronicaFacturas ADD Cantidad DECIMAL(13,4) NOT NULL CONSTRAINT DF_FacturasManuales_Cantidad DEFAULT (0);
IF COL_LENGTH('dbo.FacturacionElectronicaFacturas', 'ValorUnitario') IS NULL
    ALTER TABLE dbo.FacturacionElectronicaFacturas ADD ValorUnitario DECIMAL(13,4) NOT NULL CONSTRAINT DF_FacturasManuales_Unitario DEFAULT (0);
IF COL_LENGTH('dbo.FacturacionElectronicaFacturas', 'FacturacionIva0') IS NULL
    ALTER TABLE dbo.FacturacionElectronicaFacturas ADD FacturacionIva0 DECIMAL(11,2) NOT NULL CONSTRAINT DF_FacturasManuales_Base0 DEFAULT (0);
IF COL_LENGTH('dbo.FacturacionElectronicaFacturas', 'FacturacionIva15') IS NULL
    ALTER TABLE dbo.FacturacionElectronicaFacturas ADD FacturacionIva15 DECIMAL(11,2) NOT NULL CONSTRAINT DF_FacturasManuales_Base15 DEFAULT (0);
IF COL_LENGTH('dbo.FacturacionElectronicaFacturas', 'Total') IS NULL
    ALTER TABLE dbo.FacturacionElectronicaFacturas ADD Total DECIMAL(11,2) NOT NULL CONSTRAINT DF_FacturasManuales_Total DEFAULT (0);
IF COL_LENGTH('dbo.FacturacionElectronicaFacturas', 'Observacion') IS NULL
    ALTER TABLE dbo.FacturacionElectronicaFacturas ADD Observacion NVARCHAR(2000) NULL;
IF COL_LENGTH('dbo.FacturacionElectronicaFacturas', 'Finalizada') IS NULL
    ALTER TABLE dbo.FacturacionElectronicaFacturas ADD Finalizada BIT NOT NULL CONSTRAINT DF_FacturasManuales_Finalizada DEFAULT (0);
GO

-- Solo adapta registros del esquema anterior; una repetición preserva los valores manuales nuevos.
UPDATE dbo.FacturacionElectronicaFacturas
   SET Cantidad = 1, ValorUnitario = [Base],
       FacturacionIva0 = CASE WHEN Tarifa = 0 THEN [Base] ELSE 0 END,
       FacturacionIva15 = CASE WHEN Tarifa <> 0 THEN [Base] ELSE 0 END,
       Total = [Base] + ValorAlIva
 WHERE Cantidad = 0;

COMMIT TRANSACTION;
