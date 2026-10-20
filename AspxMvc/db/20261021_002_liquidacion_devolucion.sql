-- ====================================================================================================
-- Script: db/20261021_002_liquidacion_devolucion.sql
-- Descripción: Registro maestro de liquidación comercial, cálculo y ajuste auditado de honorarios.
-- Módulo: Gestión Tributaria - Devolución de Renta / Liquidación Comercial
-- Dependencias: dbo.GTORDENESDEVOLUCIONES(Id), dbo.GTSEGUIMIENTOTRAMITES(sec), dbo.GTCLIENTESSERVICIOS(sec)
-- Idempotencia: Verificación con OBJECT_ID antes de creación y constraints nombrados.
-- ====================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTLiquidacionDevolucion', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTLiquidacionDevolucion (
            Id INT IDENTITY(1,1) NOT NULL,
            OrdenId INT NOT NULL,
            TramiteId INT NOT NULL,
            VentaId INT NOT NULL,
            NumeroResolucionSRI VARCHAR(100) NOT NULL,
            FechaResolucionSRI DATETIME NOT NULL,
            
            -- Montos Notificados por el SRI
            ValorCapitalAprobado DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTLiquidacion_Cap DEFAULT (0.00),
            ValorInteresesAprobado DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTLiquidacion_Int DEFAULT (0.00),
            ValorCompensacionOficioSRI DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTLiquidacion_Comp DEFAULT (0.00),
            ValorNetoDevueltoSRI DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTLiquidacion_NetoSRI DEFAULT (0.00),
            
            -- Modalidad de Entrega del SRI
            ModalidadDevolucion VARCHAR(30) NOT NULL,
            NumeroNotaCredito VARCHAR(100) NULL,
            CodigoEndoso VARCHAR(100) NULL,
            FechaVerificacionEndoso DATETIME NULL,
            UsuarioVerificoEndoso INT NULL,
            
            -- Honorarios Comerciales Números Software (D-2 / D-3)
            PorcentajePactado DECIMAL(5,2) NOT NULL CONSTRAINT DF_GTLiquidacion_Porc DEFAULT (0.00),
            ValorHonorariosCalculado DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTLiquidacion_HonCalc DEFAULT (0.00),
            ValorHonorariosFinal DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTLiquidacion_HonFin DEFAULT (0.00),
            DiferenciaHonorarios DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTLiquidacion_DifHon DEFAULT (0.00),
            UsuarioModificoHonorarios INT NULL,
            FechaModificacionHonorarios DATETIME NULL,
            MotivoAjusteHonorarios VARCHAR(500) NULL,
            
            -- Resumen de Cartera Comercial (D-4)
            TotalDeudaCarteraConsultada DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTLiquidacion_DeudaCons DEFAULT (0.00),
            MontoDeudaCarteraAplicado DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTLiquidacion_DeudaApli DEFAULT (0.00),
            SaldoDeudaCarteraRestante DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTLiquidacion_DeudaRest DEFAULT (0.00),
            
            -- Liquidación Final al Cliente
            SubtotalCliente DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTLiquidacion_Subtotal DEFAULT (0.00),
            ValorNetoTransferirCliente DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTLiquidacion_NetoCli DEFAULT (0.00),
            
            -- Estados de Gestión y Auditoría de Fechas
            Estado VARCHAR(30) NOT NULL CONSTRAINT DF_GTLiquidacion_Estado DEFAULT ('PENDIENTE'),
            AceptadaPorCliente BIT NOT NULL CONSTRAINT DF_GTLiquidacion_Aceptada DEFAULT (0),
            FechaAceptacionCliente DATETIME NULL,
            FacturaHonorariosSec INT NULL,
            FechaRegistro DATETIME NOT NULL CONSTRAINT DF_GTLiquidacion_FReg DEFAULT (GETDATE()),
            UsuarioRegistro INT NOT NULL,
            FechaModificacion DATETIME NULL,
            UsuarioModificacion INT NULL,

            CONSTRAINT PK_GTLiquidacionDevolucion PRIMARY KEY CLUSTERED (Id),
            CONSTRAINT UQ_GTLiquidacion_Orden UNIQUE (OrdenId),
            CONSTRAINT FK_GTLiquidacion_Orden FOREIGN KEY (OrdenId) 
                REFERENCES dbo.GTORDENESDEVOLUCIONES(Id),
            CONSTRAINT FK_GTLiquidacion_Tramite FOREIGN KEY (TramiteId) 
                REFERENCES dbo.GTSEGUIMIENTOTRAMITES(sec),
            CONSTRAINT FK_GTLiquidacion_Venta FOREIGN KEY (VentaId) 
                REFERENCES dbo.GTCLIENTESSERVICIOS(sec),
            CONSTRAINT CK_GTLiquidacion_Estado CHECK (Estado IN ('PENDIENTE', 'ACEPTADA', 'RECHAZADA', 'PAGADA', 'ANULADA')),
            CONSTRAINT CK_GTLiquidacion_Modalidad CHECK (ModalidadDevolucion IN ('ACREDITACION_BANCARIA', 'NOTA_CREDITO_DESMATERIALIZADA')),
            CONSTRAINT CK_GTLiquidacion_HonorariosFinal CHECK (ValorHonorariosFinal >= 0.00),
            CONSTRAINT CK_GTLiquidacion_Diferencia CHECK (DiferenciaHonorarios = (ValorHonorariosFinal - ValorHonorariosCalculado)),
            -- Regla de Integridad Estricta: Si el estado es ACEPTADA, AceptadaPorCliente debe ser obligatoriamente 1
            CONSTRAINT CK_GTLiquidacion_CoherenciaAceptacion CHECK (
                (Estado = 'ACEPTADA' AND AceptadaPorCliente = 1 AND FechaAceptacionCliente IS NOT NULL) OR
                (Estado <> 'ACEPTADA')
            )
        );

        CREATE NONCLUSTERED INDEX IX_GTLiquidacion_Estado 
            ON dbo.GTLiquidacionDevolucion(Estado)
            INCLUDE (OrdenId, VentaId, SubtotalCliente, ValorNetoTransferirCliente);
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
IF OBJECT_ID('dbo.GTLiquidacionDevolucion', 'U') IS NOT NULL
    DROP TABLE dbo.GTLiquidacionDevolucion;
GO
*/
