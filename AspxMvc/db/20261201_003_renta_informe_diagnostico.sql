-- ==============================================================================
-- Script: db/20261201_003_renta_informe_diagnostico.sql
-- Propósito: Almacenamiento, edición, versionado y trazabilidad del Informe
--            de Diagnóstico en Word (.docx) para Reclamo de Renta Empresas (68).
-- Compatibilidad: Soporta Flujo A (ORDEN) y Flujo B (PREANALISIS).
-- NOTA: NO EJECUTAR AUTOMÁTICAMENTE. Ejecutar manualmente por DBA.
-- ==============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.GTRentaInformeDiagnostico', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTRentaInformeDiagnostico (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTRentaInformeDiagnostico PRIMARY KEY CLUSTERED,
            OrigenTipo VARCHAR(20) NOT NULL,
            OrigenId INT NOT NULL,
            Version INT NOT NULL CONSTRAINT DF_GTRentaInforme_Ver DEFAULT (1),
            Estado VARCHAR(25) NOT NULL CONSTRAINT DF_GTRentaInforme_Est DEFAULT ('BORRADOR'),
            TieneCuadro2 BIT NOT NULL CONSTRAINT DF_GTRentaInforme_Cuadro2 DEFAULT (0),
            TextoObservaciones NVARCHAR(MAX) NULL,
            TextoConclusiones NVARCHAR(MAX) NULL,
            TextoIva NVARCHAR(MAX) NULL,
            PeriodoIva NVARCHAR(100) NULL,
            ValorIva DECIMAL(18,2) NULL,
            ValorRecuperableFinal DECIMAL(18,2) NULL,
            NombreArchivo NVARCHAR(255) NOT NULL,
            HashSha256 CHAR(64) NOT NULL,
            Contenido VARBINARY(MAX) NOT NULL,
            OrigenArchivo VARCHAR(20) NOT NULL CONSTRAINT DF_GTRentaInforme_Orig DEFAULT ('GENERADO'),
            EsActivo BIT NOT NULL CONSTRAINT DF_GTRentaInforme_Activo DEFAULT (1),
            UsuarioGenera INT NOT NULL,
            UsuarioGeneraNombre NVARCHAR(150) NULL,
            FechaGeneracion DATETIME2(0) NOT NULL CONSTRAINT DF_GTRentaInforme_FechaGen DEFAULT (SYSUTCDATETIME()),
            UsuarioModifica INT NULL,
            UsuarioModificaNombre NVARCHAR(150) NULL,
            FechaModificacion DATETIME2(0) NULL,
            FechaEnvioComercial DATETIME2(0) NULL,
            CONSTRAINT CK_GTRentaInforme_OrigenTipo CHECK (OrigenTipo IN ('ORDEN', 'PREANALISIS')),
            CONSTRAINT CK_GTRentaInforme_Estado CHECK (Estado IN ('BORRADOR', 'ENVIADO_COMERCIAL')),
            CONSTRAINT CK_GTRentaInforme_OrigenArch CHECK (OrigenArchivo IN ('GENERADO', 'SUBIDO_WORD')),
            CONSTRAINT UQ_GTRentaInforme_Version UNIQUE (OrigenTipo, OrigenId, Version)
        );

        CREATE UNIQUE NONCLUSTERED INDEX UQ_GTRentaInforme_Activo
            ON dbo.GTRentaInformeDiagnostico (OrigenTipo, OrigenId)
            WHERE EsActivo = 1;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
