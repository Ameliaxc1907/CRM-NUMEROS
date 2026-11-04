-- ==============================================================================
-- Script: db/20261030_001_servicios_saldo_favor_renta.sql
-- Proposito: Estructura para trazabilidad y gestion de Declaraciones de Renta
--            con saldo a favor para Servicio al Cliente y Venta Devoluciones.
-- Autor: CRM AspxMvc - Modulo Servicio al Cliente
-- Fecha: 30/10/2026
-- NOTA IMPORTANTE: GUARDAR SIN EJECUTAR. Ejecucion manual requerida por DBA.
-- ==============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Tabla de Gestion de Saldo a Favor en Servicio al Cliente
    IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'GTSaldoFavorGestion' AND schema_id = SCHEMA_ID('dbo'))
    BEGIN
        CREATE TABLE dbo.GTSaldoFavorGestion (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTSaldoFavorGestion PRIMARY KEY CLUSTERED,
            VentaDeclaracionId INT NOT NULL,                  -- Id de la venta de Declaracion de Renta (GTCLIENTESSERVICIOS.sec)
            MovimientoDeclaracionId INT NULL,                 -- Id del registro de formulario renta (GTINICIAL.sec)
            ClienteId INT NOT NULL,                            -- Id del cliente (CLIENTES.codCliente)
            AnioFiscal VARCHAR(10) NOT NULL,                   -- Ejercicio fiscal (ej. '2025')
            SaldoFavor DECIMAL(18,2) NOT NULL DEFAULT 0.00,    -- Monto Casilla 869
            Estado VARCHAR(30) NOT NULL DEFAULT 'PENDIENTE',   -- PENDIENTE, ACEPTADO, RECHAZADO, VENTA_GENERADA
            FechaAceptacion DATETIME NULL,
            UsuarioAceptacionId INT NULL,
            FechaRechazo DATETIME NULL,
            UsuarioRechazoId INT NULL,
            Observaciones VARCHAR(MAX) NULL,
            VentaReclamoId INT NULL,                           -- Id de la venta generada en Venta Devoluciones
            OrdenReclamoId INT NULL,                           -- Id de la orden creada en GTORDENESDEVOLUCIONES
            AlertaEnviada BIT NOT NULL DEFAULT 0,              -- 0 = nuevo caso pendiente de notificar en Dashboard, 1 = notificado
            TareaId INT NULL,                                  -- Id de tarea en dbo.Tarea para integracion
            FechaCreacion DATETIME NOT NULL DEFAULT GETDATE(),
            FechaActualizacion DATETIME NULL,
            CONSTRAINT FK_GTSaldoFavorGestion_Cliente FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES(codCliente),
            CONSTRAINT CK_GTSaldoFavorGestion_Estado CHECK (Estado IN ('PENDIENTE', 'ACEPTADO', 'RECHAZADO', 'VENTA_GENERADA'))
        );

        CREATE UNIQUE NONCLUSTERED INDEX IX_GTSaldoFavorGestion_VentaDeclaracion
            ON dbo.GTSaldoFavorGestion (VentaDeclaracionId)
            WHERE VentaDeclaracionId > 0;

        CREATE NONCLUSTERED INDEX IX_GTSaldoFavorGestion_Cliente_Anio
            ON dbo.GTSaldoFavorGestion (ClienteId, AnioFiscal);

        CREATE NONCLUSTERED INDEX IX_GTSaldoFavorGestion_Estado
            ON dbo.GTSaldoFavorGestion (Estado)
            INCLUDE (ClienteId, SaldoFavor, AlertaEnviada);

        PRINT 'Tabla dbo.GTSaldoFavorGestion creada exitosamente.';
    END
    ELSE
    BEGIN
        PRINT 'La tabla dbo.GTSaldoFavorGestion ya existe. No se realizaron cambios.';
    END;

    -- 2. Trazabilidad: asociacion opcional en GTCLIENTESSERVICIOS (Venta origen de declaracion)
    -- Si la columna CotizacionOrigenId no almacena origen, se garantiza soporte.
    -- GTCLIENTESSERVICIOS ya cuenta con CotizacionOrigenId para relacionar ventas.

    COMMIT TRANSACTION;
    PRINT 'Script de gestion de saldo a favor aplicado con exito.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @ErrMsg NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @ErrSev INT = ERROR_SEVERITY();
    DECLARE @ErrState INT = ERROR_STATE();
    RAISERROR(@ErrMsg, @ErrSev, @ErrState);
END CATCH;
GO
