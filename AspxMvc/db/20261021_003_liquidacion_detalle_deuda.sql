-- ====================================================================================================
-- Script: db/20261021_003_liquidacion_detalle_deuda.sql
-- Descripción: Registro granular e individual de amortización de cartera post-aceptación de liquidación.
-- Módulo: Gestión Tributaria - Devolución de Renta / Cobranzas y Cartera
-- Dependencias: dbo.GTLiquidacionDevolucion(Id), dbo.CobranzaDocumento(IdDocumentoCartera)
-- Idempotencia: Verificación con OBJECT_ID antes de creación y constraints nombrados.
-- ====================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTLiquidacionDevolucionDetalleDeuda', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTLiquidacionDevolucionDetalleDeuda (
            Id INT IDENTITY(1,1) NOT NULL,
            LiquidacionId INT NOT NULL,
            IdDocumentoCartera INT NOT NULL,
            NumeroDocumento NVARCHAR(100) NULL,
            MontoOriginalDocumento DECIMAL(18,2) NOT NULL,
            SaldoAnterior DECIMAL(18,2) NOT NULL,
            MontoAplicado DECIMAL(18,2) NOT NULL,
            SaldoRestante DECIMAL(18,2) NOT NULL,
            FechaAplicacion DATETIME NOT NULL CONSTRAINT DF_GTDetalleDeuda_Fecha DEFAULT (GETDATE()),
            UsuarioAplicacion INT NOT NULL,
            IdCobranzaPagoGenerado INT NULL,

            CONSTRAINT PK_GTLiquidacionDevolucionDetalleDeuda PRIMARY KEY CLUSTERED (Id),
            CONSTRAINT FK_GTDetalleDeuda_Liquidacion FOREIGN KEY (LiquidacionId) 
                REFERENCES dbo.GTLiquidacionDevolucion(Id),
            CONSTRAINT FK_GTDetalleDeuda_CobranzaDoc FOREIGN KEY (IdDocumentoCartera) 
                REFERENCES dbo.CobranzaDocumento(IdDocumentoCartera),
            CONSTRAINT UQ_GTDetalleDeuda_Liq_Doc UNIQUE (LiquidacionId, IdDocumentoCartera),
            CONSTRAINT CK_GTDetalleDeuda_MontoValido CHECK (MontoAplicado > 0.00),
            CONSTRAINT CK_GTDetalleDeuda_MontoMaximo CHECK (MontoAplicado <= SaldoAnterior),
            CONSTRAINT CK_GTDetalleDeuda_SaldoRestante CHECK (SaldoRestante = (SaldoAnterior - MontoAplicado))
        );

        CREATE NONCLUSTERED INDEX IX_GTDetalleDeuda_Liquidacion 
            ON dbo.GTLiquidacionDevolucionDetalleDeuda(LiquidacionId)
            INCLUDE (IdDocumentoCartera, MontoAplicado, SaldoRestante);

        CREATE NONCLUSTERED INDEX IX_GTDetalleDeuda_CobranzaDoc 
            ON dbo.GTLiquidacionDevolucionDetalleDeuda(IdDocumentoCartera);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/*
-- ====================================================================================================
-- ROLLBACK (COMENTADO - EJECUTAR ÚNICAMENTE PARA REVERTIR ESTE SCRIPT)
-- ====================================================================================================
IF OBJECT_ID('dbo.GTLiquidacionDevolucionDetalleDeuda', 'U') IS NOT NULL
    DROP TABLE dbo.GTLiquidacionDevolucionDetalleDeuda;
GO
*/
