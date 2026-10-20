-- ====================================================================================================
-- Script: db/20261021_001_expediente_devolucion_documento.sql
-- Descripción: Repositorio documental tipificado para órdenes de devolución con validación de firmas.
-- Módulo: Gestión Tributaria - Devolución de Renta / Expediente Documental Inicial
-- Dependencias: dbo.GTORDENESDEVOLUCIONES
-- Idempotencia: Verificación con OBJECT_ID antes de creación y constraints nombrados.
-- ====================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTExpedienteDevolucionDocumento', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTExpedienteDevolucionDocumento (
            Id INT IDENTITY(1,1) NOT NULL,
            OrdenId INT NOT NULL,
            TipoDocumento VARCHAR(50) NOT NULL,
            NombreArchivo VARCHAR(255) NOT NULL,
            RutaArchivo VARCHAR(500) NOT NULL,
            HashSha256 VARCHAR(64) NULL,
            EstadoDocumento VARCHAR(30) NOT NULL CONSTRAINT DF_GTExpediente_Estado DEFAULT ('PENDIENTE_FIRMA'),
            FechaCarga DATETIME NULL,
            UsuarioCarga INT NULL,
            FechaValidacion DATETIME NULL,
            UsuarioValido INT NULL,
            ObservacionesRechazo VARCHAR(500) NULL,
            EsRequisitoBloqueante BIT NOT NULL CONSTRAINT DF_GTExpediente_Bloqueante DEFAULT (1),
            FechaRegistro DATETIME NOT NULL CONSTRAINT DF_GTExpediente_FechaReg DEFAULT (GETDATE()),

            CONSTRAINT PK_GTExpedienteDevolucionDocumento PRIMARY KEY CLUSTERED (Id),
            CONSTRAINT FK_GTExpediente_Orden FOREIGN KEY (OrdenId) 
                REFERENCES dbo.GTORDENESDEVOLUCIONES(Id),
            CONSTRAINT UQ_GTExpediente_Orden_Tipo UNIQUE (OrdenId, TipoDocumento),
            CONSTRAINT CK_GTExpediente_TipoDoc CHECK (TipoDocumento IN ('F701', 'CARTA_AUTORIZACION', 'CEDULA_PAPELETA', 'CERT_BANCARIA', 'ANEXO_SUSTENTO')),
            CONSTRAINT CK_GTExpediente_EstadoDoc CHECK (EstadoDocumento IN ('PENDIENTE_FIRMA', 'FIRMADO', 'VALIDADO', 'RECHAZADO'))
        );

        CREATE NONCLUSTERED INDEX IX_GTExpediente_Orden_Estado 
            ON dbo.GTExpedienteDevolucionDocumento(OrdenId, EstadoDocumento)
            INCLUDE (TipoDocumento, FechaValidacion);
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
IF OBJECT_ID('dbo.GTExpedienteDevolucionDocumento', 'U') IS NOT NULL
    DROP TABLE dbo.GTExpedienteDevolucionDocumento;
GO
*/
