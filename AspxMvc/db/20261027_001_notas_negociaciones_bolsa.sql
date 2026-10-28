-- ====================================================================================================
-- Script: db/20261027_001_notas_negociaciones_bolsa.sql
-- Propuesta de Estructura Dedicada: Notas de Crédito, Negociaciones y Bolsa de Valores (Fase Notas y Negociaciones)
-- Requiere autorización previa del DBA/Administrador para su ejecución en entornos de producción.
-- Idempotencia garantizada con OBJECT_ID y COL_LENGTH.
-- ====================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Tabla de Negociaciones en Bolsa (Casas de Valores)
    IF OBJECT_ID('dbo.GTBolsaNegociacion', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTBolsaNegociacion (
            Id INT IDENTITY(1,1) NOT NULL,
            FechaNegociacion DATETIME NOT NULL,
            LiquidacionId VARCHAR(50) NOT NULL,
            ValorNegociado DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTBolsa_Neg DEFAULT (0.00),
            ValorAcreditado DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTBolsa_Acr DEFAULT (0.00),
            TasaNegociada DECIMAL(9,6) NOT NULL CONSTRAINT DF_GTBolsa_TNeg DEFAULT (0.000000),
            Comision DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTBolsa_Com DEFAULT (0.00),
            TasaAplicable DECIMAL(9,6) NOT NULL CONSTRAINT DF_GTBolsa_TApli DEFAULT (0.000000),
            FechaRegistro DATETIME NOT NULL CONSTRAINT DF_GTBolsa_FReg DEFAULT (GETDATE()),
            UsuarioRegistro INT NOT NULL,
            CONSTRAINT PK_GTBolsaNegociacion PRIMARY KEY CLUSTERED (Id),
            CONSTRAINT UQ_GTBolsa_LiquidacionId UNIQUE (LiquidacionId)
        );
    END;

    -- 2. Tabla de Detalle de Negociación y Pagos de Notas de Crédito
    IF OBJECT_ID('dbo.GTNotaCreditoNegociacion', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTNotaCreditoNegociacion (
            Id INT IDENTITY(1,1) NOT NULL,
            TramiteId INT NOT NULL,
            LiquidacionId VARCHAR(50) NULL,
            TasaDescuento DECIMAL(7,4) NOT NULL CONSTRAINT DF_GTNCNeg_TasaDesc DEFAULT (0.0000),
            ValorDescuento DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTNCNeg_ValDesc DEFAULT (0.00),
            FechaLiquidacion DATETIME NULL,
            PorcentajeComision DECIMAL(7,4) NOT NULL CONSTRAINT DF_GTNCNeg_PorcCom DEFAULT (0.0000),
            ValorComision DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTNCNeg_ValCom DEFAULT (0.00),
            ValorPendienteNumeros DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTNCNeg_ValPend DEFAULT (0.00),
            Banco NVARCHAR(150) NULL,
            TipoCuenta NVARCHAR(50) NULL,
            NumeroCuenta NVARCHAR(100) NULL,
            Correo NVARCHAR(200) NULL,
            Pago1Realizado DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTNCNeg_P1 DEFAULT (0.00),
            FechaPago1 DATETIME NULL,
            Pago2Realizado DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTNCNeg_P2 DEFAULT (0.00),
            FechaPago2 DATETIME NULL,
            Observaciones NVARCHAR(2000) NULL,
            FechaActualizacion DATETIME NOT NULL CONSTRAINT DF_GTNCNeg_FAct DEFAULT (GETDATE()),
            UsuarioActualiza INT NOT NULL,
            CONSTRAINT PK_GTNotaCreditoNegociacion PRIMARY KEY CLUSTERED (Id),
            CONSTRAINT UQ_GTNCNeg_TramiteId UNIQUE (TramiteId),
            CONSTRAINT FK_GTNCNeg_Tramite FOREIGN KEY (TramiteId) REFERENCES dbo.GTSEGUIMIENTOTRAMITES(sec)
        );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
