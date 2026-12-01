-- ==============================================================================
-- Script: db/20261201_001_renta_periodos_multiples.sql
-- Propósito: Soporte para selección múltiple de ejercicios fiscales en ventas
--            y preanálisis de Reclamo de Renta, manteniendo compatibilidad con
--            GTCLIENTESSERVICIOS.anio / anioHasta y registros históricos.
-- NOTA: NO EJECUTAR AUTOMÁTICAMENTE. Ejecutar manualmente por DBA.
-- ==============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.GTVentaPeriodoFiscal', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTVentaPeriodoFiscal (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTVentaPeriodoFiscal PRIMARY KEY CLUSTERED,
            VentaId INT NOT NULL,
            AnioFiscal INT NOT NULL,
            OrdenVisual INT NOT NULL CONSTRAINT DF_GTVentaPeriodoFiscal_Orden DEFAULT (1),
            FechaCreacion DATETIME2(0) NOT NULL CONSTRAINT DF_GTVentaPeriodoFiscal_Fecha DEFAULT (SYSUTCDATETIME()),
            UsuarioId INT NULL,
            CONSTRAINT FK_GTVentaPeriodoFiscal_Venta FOREIGN KEY (VentaId)
                REFERENCES dbo.GTCLIENTESSERVICIOS(sec),
            CONSTRAINT UQ_GTVentaPeriodoFiscal_Venta_Anio UNIQUE (VentaId, AnioFiscal),
            CONSTRAINT CK_GTVentaPeriodoFiscal_Anio CHECK (AnioFiscal BETWEEN 2000 AND 2100)
        );

        CREATE NONCLUSTERED INDEX IX_GTVentaPeriodoFiscal_Anio
            ON dbo.GTVentaPeriodoFiscal (AnioFiscal, VentaId);
    END;

    IF OBJECT_ID(N'dbo.PreanalisisRentaPeriodo', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.PreanalisisRentaPeriodo (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PreanalisisRentaPeriodo PRIMARY KEY CLUSTERED,
            SolicitudId INT NOT NULL,
            AnioFiscal INT NOT NULL,
            FechaCreacion DATETIME2(0) NOT NULL CONSTRAINT DF_PreanalisisRentaPeriodo_Fecha DEFAULT (SYSUTCDATETIME()),
            UsuarioId INT NULL,
            CONSTRAINT FK_PreanalisisRentaPeriodo_Solicitud FOREIGN KEY (SolicitudId)
                REFERENCES dbo.PreanalisisIvaProspecto(Id),
            CONSTRAINT UQ_PreanalisisRentaPeriodo_Sol_Anio UNIQUE (SolicitudId, AnioFiscal),
            CONSTRAINT CK_PreanalisisRentaPeriodo_Anio CHECK (AnioFiscal BETWEEN 2000 AND 2100)
        );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
