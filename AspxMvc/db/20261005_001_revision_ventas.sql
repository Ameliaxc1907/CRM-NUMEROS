-- Ejecutar antes de publicar la revisión de ventas del 05/10/2026.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS','CantidadFacturasEmitir') IS NULL
    ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD CantidadFacturasEmitir INT NULL
        CONSTRAINT CK_Venta_CantidadFacturasEmitir CHECK (CantidadFacturasEmitir > 0);
IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS','FechaVencimientoServicio') IS NULL
    ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD FechaVencimientoServicio DATE NULL;
IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS','EsVentaDevoluciones') IS NULL
    ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD EsVentaDevoluciones BIT NOT NULL
        CONSTRAINT DF_Venta_EsVentaDevoluciones DEFAULT (0);
COMMIT TRANSACTION;
