/*
  Módulo Legal - 4.4 Consultas y criterios jurídicos (integrado en Biblioteca Jurídica)
  Base de datos destino: SistemaJuridicoLocal
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.LegalConsultasCriterios', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LegalConsultasCriterios (
            ConsultaId           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LegalConsultasCriterios PRIMARY KEY,
            ConsultaFormulada    NVARCHAR(400) NOT NULL,
            Pais                 NVARCHAR(100) NOT NULL,
            Jurisdiccion         NVARCHAR(150) NULL,
            Materia              NVARCHAR(120) NOT NULL,
            ProblemaJuridico     NVARCHAR(MAX) NOT NULL,
            NormativaAdicional   NVARCHAR(MAX) NULL,
            Analisis             NVARCHAR(MAX) NOT NULL,
            Conclusion           NVARCHAR(MAX) NOT NULL,
            FechaElaboracion     DATE NOT NULL,
            FechaUltimaRevision  DATE NULL,
            AbogadaResponsable   NVARCHAR(150) NOT NULL,
            FechaCreacion        DATETIME NOT NULL CONSTRAINT DF_LegalConsultas_Creacion DEFAULT (GETDATE())
        );

        CREATE INDEX IX_LegalConsultas_Pais_Mat ON dbo.LegalConsultasCriterios (Pais, Materia);
    END

    IF OBJECT_ID('dbo.LegalConsultasBiblioteca', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LegalConsultasBiblioteca (
            Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LegalConsultasBiblioteca PRIMARY KEY,
            ConsultaId   INT NOT NULL CONSTRAINT FK_LegalConBib_Con FOREIGN KEY REFERENCES dbo.LegalConsultasCriterios(ConsultaId) ON DELETE CASCADE,
            DocumentoId  INT NOT NULL CONSTRAINT FK_LegalConBib_Doc FOREIGN KEY REFERENCES dbo.LegalBibliotecaDocumentos(DocumentoId) ON DELETE CASCADE
        );

        CREATE INDEX IX_LegalConBib_Con ON dbo.LegalConsultasBiblioteca (ConsultaId);
        CREATE INDEX IX_LegalConBib_Doc ON dbo.LegalConsultasBiblioteca (DocumentoId);
    END

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
