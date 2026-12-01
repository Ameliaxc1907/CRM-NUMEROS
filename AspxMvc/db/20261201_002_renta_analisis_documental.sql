-- ==============================================================================
-- Script: db/20261201_002_renta_analisis_documental.sql
-- Propósito: Persistencia y trazabilidad del Análisis Documental de Renta
--            (declaraciones PDF cargadas, casilleros extraídos inmutables,
--             ajustes editables por el analista e historial de cambios).
-- Compatibilidad: Soporta Flujo A (OrigenTipo='ORDEN', OrigenId=OrdenId) y
--                 Flujo B (OrigenTipo='PREANALISIS', OrigenId=SolicitudId).
-- NOTA: NO EJECUTAR AUTOMÁTICAMENTE. Ejecutar manualmente por DBA.
-- ==============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.GTRentaDeclaracionDocumento', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTRentaDeclaracionDocumento (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTRentaDeclaracionDocumento PRIMARY KEY CLUSTERED,
            OrigenTipo VARCHAR(20) NOT NULL,
            OrigenId INT NOT NULL,
            ServicioId INT NOT NULL,
            AnioFiscal INT NOT NULL,
            RucExtraido VARCHAR(20) NULL,
            RazonSocialExtraida NVARCHAR(250) NULL,
            TipoFormulario VARCHAR(30) NULL,
            TipoDeclaracion VARCHAR(20) NULL,
            NumeroSerial VARCHAR(40) NULL,
            CodigoVerificador VARCHAR(60) NULL,
            FechaRecaudacion DATE NULL,
            NombreArchivo NVARCHAR(255) NOT NULL,
            HashSha256 CHAR(64) NOT NULL,
            Contenido VARBINARY(MAX) NOT NULL,
            OrigenLectura VARCHAR(20) NOT NULL,
            EstadoValidacion VARCHAR(30) NOT NULL,
            ObservacionesValidacion NVARCHAR(1000) NULL,
            EsActivo BIT NOT NULL CONSTRAINT DF_GTRentaDoc_Activo DEFAULT (1),
            ReemplazadoPorId INT NULL,
            UsuarioCarga INT NOT NULL,
            FechaCarga DATETIME2(0) NOT NULL CONSTRAINT DF_GTRentaDoc_Fecha DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT CK_GTRentaDoc_OrigenTipo CHECK (OrigenTipo IN ('ORDEN', 'PREANALISIS')),
            CONSTRAINT CK_GTRentaDoc_Anio CHECK (AnioFiscal BETWEEN 2000 AND 2100),
            CONSTRAINT CK_GTRentaDoc_OrigenLectura CHECK (OrigenLectura IN ('PDF_TEXTO', 'PDF_OCR', 'MANUAL')),
            CONSTRAINT CK_GTRentaDoc_Estado CHECK (EstadoValidacion IN ('VALIDO', 'PENDIENTE_REVISION', 'REEMPLAZADO'))
        );

        CREATE UNIQUE NONCLUSTERED INDEX UQ_GTRentaDoc_Activo_Periodo
            ON dbo.GTRentaDeclaracionDocumento (OrigenTipo, OrigenId, AnioFiscal)
            WHERE EsActivo = 1;

        CREATE UNIQUE NONCLUSTERED INDEX UQ_GTRentaDoc_Hash_Activo
            ON dbo.GTRentaDeclaracionDocumento (OrigenTipo, OrigenId, HashSha256)
            WHERE EsActivo = 1;
    END;

    IF OBJECT_ID(N'dbo.GTRentaCasilleroExtraido', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTRentaCasilleroExtraido (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTRentaCasilleroExtraido PRIMARY KEY CLUSTERED,
            DocumentoId INT NOT NULL,
            AnioFiscal INT NOT NULL,
            Casillero VARCHAR(10) NOT NULL,
            Descripcion NVARCHAR(300) NOT NULL,
            ValorDeclarado DECIMAL(18,2) NULL,
            RequiereRevision BIT NOT NULL CONSTRAINT DF_GTRentaCasillero_Rev DEFAULT (0),
            OrigenDato VARCHAR(30) NOT NULL,
            FechaExtraccion DATETIME2(0) NOT NULL CONSTRAINT DF_GTRentaCasillero_Fecha DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT FK_GTRentaCasillero_Doc FOREIGN KEY (DocumentoId)
                REFERENCES dbo.GTRentaDeclaracionDocumento(Id),
            CONSTRAINT UQ_GTRentaCasillero_Doc UNIQUE (DocumentoId, Casillero)
        );
    END;

    IF OBJECT_ID(N'dbo.GTRentaAnalisisAjuste', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTRentaAnalisisAjuste (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTRentaAnalisisAjuste PRIMARY KEY CLUSTERED,
            OrigenTipo VARCHAR(20) NOT NULL,
            OrigenId INT NOT NULL,
            AnioFiscal INT NOT NULL,
            Casillero VARCHAR(10) NOT NULL,
            ValorDeclaradoRef DECIMAL(18,2) NULL,
            ValorAjustado DECIMAL(18,2) NULL,
            Observacion NVARCHAR(500) NULL,
            UsuarioModifica INT NOT NULL,
            UsuarioModificaNombre NVARCHAR(150) NULL,
            FechaModificacion DATETIME2(0) NOT NULL CONSTRAINT DF_GTRentaAjuste_Fecha DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT CK_GTRentaAjuste_OrigenTipo CHECK (OrigenTipo IN ('ORDEN', 'PREANALISIS')),
            CONSTRAINT UQ_GTRentaAnalisisAjuste UNIQUE (OrigenTipo, OrigenId, AnioFiscal, Casillero)
        );
    END;

    IF OBJECT_ID(N'dbo.GTRentaAnalisisHistorial', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTRentaAnalisisHistorial (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTRentaAnalisisHistorial PRIMARY KEY CLUSTERED,
            OrigenTipo VARCHAR(20) NOT NULL,
            OrigenId INT NOT NULL,
            AnioFiscal INT NULL,
            Casillero VARCHAR(10) NULL,
            Accion VARCHAR(40) NOT NULL,
            ValorAnterior DECIMAL(18,2) NULL,
            ValorNuevo DECIMAL(18,2) NULL,
            Observacion NVARCHAR(500) NULL,
            UsuarioId INT NOT NULL,
            UsuarioNombre NVARCHAR(150) NULL,
            Fecha DATETIME2(0) NOT NULL CONSTRAINT DF_GTRentaHist_Fecha DEFAULT (SYSUTCDATETIME())
        );

        CREATE NONCLUSTERED INDEX IX_GTRentaHist_Origen
            ON dbo.GTRentaAnalisisHistorial (OrigenTipo, OrigenId, Id DESC);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
