-- ====================================================================================================
-- Script: db/20261230_004_control_individual_nc_sri.sql
-- Propósito: Control individual de Notas de Crédito SRI y libro de consumos/reversiones para cerrar R-01.
-- Estado: PROPUESTO — NO EJECUTADO EN PRODUCCIÓN. Requiere autorización expresa de DBA / Contabilidad.
-- Características:
--   * No modifica ni altera los 22 registros históricos de dbo.GTBolsaNegociacion.
--   * No inventa saldos históricos ni toca GTINGRESOS, GTCOMPRAS, COMPRASABONOS ni CONTASIENTOS.
--   * Idempotente (verifica OBJECT_ID, sys.indexes y sys.check_constraints antes de crear).
--   * Usa unicidad compuesta (RucEmisor, NumeroComprobante) y (OperacionOrigen, IdOrigen, TipoMovimiento).
-- ====================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Maestro individual de Notas de Crédito SRI
    IF OBJECT_ID(N'dbo.GTNotaCreditoSri', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTNotaCreditoSri (
            Id INT IDENTITY(1,1) NOT NULL
                CONSTRAINT PK_GTNotaCreditoSri PRIMARY KEY,
            RucEmisor VARCHAR(20) NOT NULL,
            RucBeneficiario VARCHAR(20) NOT NULL,
            NumeroComprobante VARCHAR(50) NOT NULL,
            NumeroAutorizacion VARCHAR(60) NULL,
            ClaveAcceso VARCHAR(60) NULL,
            FechaEmision DATE NOT NULL,
            FechaAutorizacion DATETIME NULL,
            ValorOriginal DECIMAL(18,2) NOT NULL
                CONSTRAINT CK_GTNCSri_ValorOriginal CHECK (ValorOriginal > 0),
            IdBolsaNegociacion INT NULL
                CONSTRAINT FK_GTNCSri_Bolsa FOREIGN KEY REFERENCES dbo.GTBolsaNegociacion(Id),
            IdLiquidacionDevolucion INT NULL,
            Estado VARCHAR(20) NOT NULL
                CONSTRAINT DF_GTNCSri_Estado DEFAULT ('DISPONIBLE')
                CONSTRAINT CK_GTNCSri_Estado CHECK (Estado IN ('DISPONIBLE', 'AGOTADA', 'ANULADA')),
            UsuarioRegistro INT NOT NULL,
            FechaRegistro DATETIME NOT NULL
                CONSTRAINT DF_GTNCSri_FechaReg DEFAULT (GETDATE())
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_GTNCSri_EmisorComprobante' AND object_id = OBJECT_ID(N'dbo.GTNotaCreditoSri'))
        CREATE UNIQUE NONCLUSTERED INDEX UX_GTNCSri_EmisorComprobante
            ON dbo.GTNotaCreditoSri (RucEmisor, NumeroComprobante);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_GTNCSri_ClaveAcceso' AND object_id = OBJECT_ID(N'dbo.GTNotaCreditoSri'))
        CREATE UNIQUE NONCLUSTERED INDEX UX_GTNCSri_ClaveAcceso
            ON dbo.GTNotaCreditoSri (ClaveAcceso)
            WHERE ClaveAcceso IS NOT NULL;

    -- 2. Libro auditable e idempotente de consumos y reversiones (SaldoDisponible = ValorOriginal - SUM(CONSUMO) + SUM(REVERSO))
    IF OBJECT_ID(N'dbo.GTNotaCreditoSriConsumo', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTNotaCreditoSriConsumo (
            Id INT IDENTITY(1,1) NOT NULL
                CONSTRAINT PK_GTNotaCreditoSriConsumo PRIMARY KEY,
            IdNotaCreditoSri INT NOT NULL
                CONSTRAINT FK_GTNCSriCons_NC FOREIGN KEY REFERENCES dbo.GTNotaCreditoSri(Id),
            OperacionOrigen VARCHAR(40) NOT NULL,
            IdOrigen INT NOT NULL,
            TipoMovimiento VARCHAR(15) NOT NULL
                CONSTRAINT CK_GTNCSriCons_Tipo CHECK (TipoMovimiento IN ('CONSUMO', 'REVERSO')),
            Monto DECIMAL(18,2) NOT NULL
                CONSTRAINT CK_GTNCSriCons_Monto CHECK (Monto > 0),
            IdConsumoOriginal INT NULL
                CONSTRAINT FK_GTNCSriCons_Orig FOREIGN KEY REFERENCES dbo.GTNotaCreditoSriConsumo(Id),
            IdAsientoContable INT NULL,
            Observacion NVARCHAR(500) NULL,
            UsuarioRegistro INT NOT NULL,
            FechaRegistro DATETIME NOT NULL
                CONSTRAINT DF_GTNCSriCons_FechaReg DEFAULT (GETDATE())
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_GTNCSriCons_OrigenTipo' AND object_id = OBJECT_ID(N'dbo.GTNotaCreditoSriConsumo'))
        CREATE UNIQUE NONCLUSTERED INDEX UX_GTNCSriCons_OrigenTipo
            ON dbo.GTNotaCreditoSriConsumo (OperacionOrigen, IdOrigen, TipoMovimiento);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_GTNCSriCons_ReversoUnico' AND object_id = OBJECT_ID(N'dbo.GTNotaCreditoSriConsumo'))
        CREATE UNIQUE NONCLUSTERED INDEX UX_GTNCSriCons_ReversoUnico
            ON dbo.GTNotaCreditoSriConsumo (IdConsumoOriginal)
            WHERE TipoMovimiento = 'REVERSO' AND IdConsumoOriginal IS NOT NULL;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
