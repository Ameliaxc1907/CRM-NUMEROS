SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.FacturacionElectronicaFacturas', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.FacturacionElectronicaFacturas
    (
        IdFactura INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FacturacionElectronicaFacturas PRIMARY KEY,
        VentaId INT NOT NULL,
        FechaEmision DATE NOT NULL,
        NumFactura VARCHAR(17) NOT NULL,
        Ruc VARCHAR(13) NOT NULL,
        RazonSocial NVARCHAR(300) NOT NULL,
        Concepto NVARCHAR(1000) NOT NULL,
        [Base] DECIMAL(11,2) NOT NULL,
        Tarifa INT NOT NULL,
        ValorAlIva DECIMAL(11,2) NOT NULL,
        Casilla NVARCHAR(100) NULL,
        ActividadAplicada NVARCHAR(300) NULL,
        VentasACredito BIT NOT NULL,
        CreadoPorId INT NOT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_FacturacionElectronicaFacturas_Fecha DEFAULT (GETDATE()),
        CONSTRAINT CK_FacturacionElectronicaFacturas_Base CHECK ([Base] >= 0),
        CONSTRAINT CK_FacturacionElectronicaFacturas_Tarifa CHECK (Tarifa BETWEEN 0 AND 100),
        CONSTRAINT CK_FacturacionElectronicaFacturas_Iva CHECK (ValorAlIva >= 0)
    );

    CREATE UNIQUE INDEX UX_FacturacionElectronicaFacturas_VentaNumero
        ON dbo.FacturacionElectronicaFacturas (VentaId, NumFactura);
END;

COMMIT TRANSACTION;

-- Reversión, únicamente si se decide retirar el registro manual y respaldar sus datos:
-- DROP TABLE dbo.FacturacionElectronicaFacturas;
