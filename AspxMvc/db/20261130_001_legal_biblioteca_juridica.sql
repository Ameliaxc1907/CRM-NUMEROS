/*
  Módulo Legal - 2.11 Biblioteca Jurídica
  Base de datos destino: SistemaJuridicoLocal
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.LegalBibliotecaDocumentos', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LegalBibliotecaDocumentos (
            DocumentoId           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LegalBibliotecaDocumentos PRIMARY KEY,
            Pais                  NVARCHAR(100) NOT NULL,
            Categoria             NVARCHAR(40) NOT NULL,
            Titulo                NVARCHAR(350) NOT NULL,
            Resumen               NVARCHAR(MAX) NULL,
            Estado                NVARCHAR(30) NOT NULL CONSTRAINT DF_LegalBibDoc_Estado DEFAULT ('Vigente'),
            FuenteTipo            NVARCHAR(120) NULL,
            FuenteDetalle         NVARCHAR(250) NULL,
            ProfesionalLocal      NVARCHAR(150) NULL,
            RegistroOficialNumero NVARCHAR(120) NULL,
            RegistroOficialFecha  DATE NULL,
            EntidadEmisora        NVARCHAR(200) NULL,
            FechaPublicacion      DATE NULL,
            FechaVerificacion     DATE NULL,
            VerificadoPor         NVARCHAR(150) NULL,
            VigenciaDesde         DATE NULL,
            VigenciaHasta         DATE NULL,
            PaisesInvolucrados    NVARCHAR(250) NULL,
            VigenciaTratado       NVARCHAR(250) NULL,
            VersionInterna        NVARCHAR(60) NULL,
            FechaVersionInterna   DATE NULL,
            UrlExterna            NVARCHAR(500) NULL,
            ArchivoNombre         NVARCHAR(260) NULL,
            ArchivoGuardado       NVARCHAR(260) NULL,
            TieneAvisoReforma     BIT NOT NULL CONSTRAINT DF_LegalBibDoc_Aviso DEFAULT (0),
            DetalleAvisoReforma   NVARCHAR(600) NULL,
            FechaAvisoReforma     DATETIME NULL,
            ReportadoPor          NVARCHAR(150) NULL,
            FechaCreacion         DATETIME NOT NULL CONSTRAINT DF_LegalBibDoc_Creacion DEFAULT (GETDATE())
        );

        CREATE INDEX IX_LegalBibDoc_Pais_Cat ON dbo.LegalBibliotecaDocumentos (Pais, Categoria);
    END

    IF OBJECT_ID('dbo.LegalBibliotecaAsuntos', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LegalBibliotecaAsuntos (
            Id                INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LegalBibliotecaAsuntos PRIMARY KEY,
            DocumentoId       INT NOT NULL CONSTRAINT FK_LegalBibAsuntos_Doc FOREIGN KEY REFERENCES dbo.LegalBibliotecaDocumentos(DocumentoId) ON DELETE CASCADE,
            ExpedienteId      INT NOT NULL,
            CodigoExpediente  NVARCHAR(60) NULL,
            TituloExpediente  NVARCHAR(300) NULL
        );

        CREATE INDEX IX_LegalBibAsuntos_Doc ON dbo.LegalBibliotecaAsuntos (DocumentoId);
        CREATE INDEX IX_LegalBibAsuntos_Exp ON dbo.LegalBibliotecaAsuntos (ExpedienteId);
    END

    IF OBJECT_ID('dbo.LegalBibliotecaVerificaciones', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LegalBibliotecaVerificaciones (
            VerificacionId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LegalBibliotecaVerif PRIMARY KEY,
            DocumentoId     INT NOT NULL CONSTRAINT FK_LegalBibVerif_Doc FOREIGN KEY REFERENCES dbo.LegalBibliotecaDocumentos(DocumentoId) ON DELETE CASCADE,
            Fecha           DATETIME NOT NULL CONSTRAINT DF_LegalBibVerif_Fecha DEFAULT (GETDATE()),
            Usuario         NVARCHAR(150) NOT NULL,
            EstadoAnterior  NVARCHAR(30) NULL,
            EstadoNuevo     NVARCHAR(30) NOT NULL,
            Nota            NVARCHAR(500) NULL
        );

        CREATE INDEX IX_LegalBibVerif_Doc ON dbo.LegalBibliotecaVerificaciones (DocumentoId);
    END

    IF OBJECT_ID('dbo.LegalBibliotecaBases', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LegalBibliotecaBases (
            BaseId         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LegalBibliotecaBases PRIMARY KEY,
            Nombre         NVARCHAR(200) NOT NULL,
            Proveedor      NVARCHAR(200) NULL,
            PaisCobertura  NVARCHAR(150) NULL,
            Url            NVARCHAR(500) NULL,
            NotaLicencia   NVARCHAR(600) NULL,
            FechaCreacion  DATETIME NOT NULL CONSTRAINT DF_LegalBibBases_Creacion DEFAULT (GETDATE())
        );
    END

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
