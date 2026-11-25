/*
  Módulo Legal - Cumplimiento (2.7 Matriz de Obligaciones por País y 4.9 Trámites ante Entidades Públicas)
  Base de datos destino: SistemaJuridicoLocal
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    /* =========================================================================
       2.7 MATRIZ DE OBLIGACIONES POR PAÍS
       ========================================================================= */
    IF OBJECT_ID('dbo.LegalMatrizObligaciones', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LegalMatrizObligaciones (
            ObligacionId            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LegalMatrizObligaciones PRIMARY KEY,
            PaisId                  INT NULL,
            Pais                    NVARCHAR(80) NOT NULL,
            Materia                 NVARCHAR(40) NOT NULL,
            TituloObligacion        NVARCHAR(250) NOT NULL,
            FundamentoNormativo     NVARCHAR(500) NOT NULL,
            Autoridad               NVARCHAR(180) NOT NULL,
            Periodicidad            NVARCHAR(40) NOT NULL,
            FechaVencimiento        DATE NULL,
            CorresponsalId          INT NULL,
            ProfesionalLocal        NVARCHAR(180) NOT NULL,
            Estado                  NVARCHAR(40) NOT NULL CONSTRAINT DF_LegalMatrizObligaciones_Estado DEFAULT ('PENDIENTE_VALIDACION'),

            /* Regla 2.7: no se da por existente una obligación sin validación local */
            Validada                BIT NOT NULL CONSTRAINT DF_LegalMatrizObligaciones_Validada DEFAULT (0),
            ValidadoPor             NVARCHAR(180) NULL,
            FechaValidacion         DATETIME NULL,
            ObservacionValidacion   NVARCHAR(500) NULL,

            /* Evidencia de cumplimiento */
            EvidenciaNombre         NVARCHAR(260) NULL,
            EvidenciaRuta           NVARCHAR(500) NULL,
            EvidenciaContentType    NVARCHAR(120) NULL,
            EvidenciaTamanoBytes    BIGINT NULL,
            FechaCumplimiento       DATETIME NULL,
            Observaciones           NVARCHAR(1000) NULL,

            /* Auditoría */
            UsuarioRegistro         NVARCHAR(120) NOT NULL,
            FechaRegistro           DATETIME NOT NULL CONSTRAINT DF_LegalMatrizObligaciones_FechaRegistro DEFAULT (DATEADD(hour, -5, GETUTCDATE())),
            UsuarioActualizacion    NVARCHAR(120) NULL,
            FechaActualizacion      DATETIME NULL,

            CONSTRAINT CK_LegalMatrizObligaciones_Materia
                CHECK (LTRIM(RTRIM(Materia)) <> ''),
            CONSTRAINT CK_LegalMatrizObligaciones_Periodicidad
                CHECK (Periodicidad IN ('UNICA', 'MENSUAL', 'BIMESTRAL', 'TRIMESTRAL', 'SEMESTRAL', 'ANUAL', 'EVENTUAL')),
            CONSTRAINT CK_LegalMatrizObligaciones_Estado
                CHECK (Estado IN ('BORRADOR', 'PENDIENTE_VALIDACION', 'VIGENTE', 'POR_VENCER', 'VENCIDA', 'CUMPLIDA', 'INACTIVA')),
            CONSTRAINT CK_LegalMatrizObligaciones_Validacion
                CHECK (
                    (Validada = 0 AND Estado IN ('BORRADOR', 'PENDIENTE_VALIDACION', 'INACTIVA'))
                    OR
                    (Validada = 1 AND ValidadoPor IS NOT NULL AND LTRIM(RTRIM(ValidadoPor)) <> '' AND FechaValidacion IS NOT NULL)
                )
        );

        CREATE INDEX IX_LegalMatrizObligaciones_PaisValidacion
            ON dbo.LegalMatrizObligaciones (Pais, Validada, Estado);

        CREATE INDEX IX_LegalMatrizObligaciones_Vencimiento
            ON dbo.LegalMatrizObligaciones (FechaVencimiento)
            WHERE FechaVencimiento IS NOT NULL;
    END;

    /* Avisos escalonados antes de cada vencimiento */
    IF OBJECT_ID('dbo.LegalObligacionAvisos', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LegalObligacionAvisos (
            AvisoId             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LegalObligacionAvisos PRIMARY KEY,
            ObligacionId        INT NOT NULL,
            DiasAnticipacion    INT NOT NULL,
            FechaProgramada     DATE NOT NULL,
            Destinatario        NVARCHAR(250) NOT NULL,
            EstadoAviso         NVARCHAR(30) NOT NULL CONSTRAINT DF_LegalObligacionAvisos_Estado DEFAULT ('PENDIENTE'),
            FechaEnvio          DATETIME NULL,
            FechaAtencion       DATETIME NULL,
            AtendidoPor         NVARCHAR(120) NULL,
            Observacion         NVARCHAR(500) NULL,
            FechaRegistro       DATETIME NOT NULL CONSTRAINT DF_LegalObligacionAvisos_FechaRegistro DEFAULT (DATEADD(hour, -5, GETUTCDATE())),

            CONSTRAINT FK_LegalObligacionAvisos_Obligacion
                FOREIGN KEY (ObligacionId) REFERENCES dbo.LegalMatrizObligaciones (ObligacionId) ON DELETE CASCADE,
            CONSTRAINT CK_LegalObligacionAvisos_Dias
                CHECK (DiasAnticipacion >= 0),
            CONSTRAINT CK_LegalObligacionAvisos_Estado
                CHECK (EstadoAviso IN ('PENDIENTE', 'ENVIADO', 'ATENDIDO', 'OMITIDO'))
        );

        CREATE INDEX IX_LegalObligacionAvisos_Pendientes
            ON dbo.LegalObligacionAvisos (EstadoAviso, FechaProgramada);

        CREATE INDEX IX_LegalObligacionAvisos_Obligacion
            ON dbo.LegalObligacionAvisos (ObligacionId);
    END;

    /* =========================================================================
       4.9 TRÁMITES ANTE ENTIDADES PÚBLICAS
       ========================================================================= */
    IF OBJECT_ID('dbo.LegalTramitesPublicos', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LegalTramitesPublicos (
            TramiteId               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LegalTramitesPublicos PRIMARY KEY,
            CodigoInterno           NVARCHAR(30) NOT NULL,
            NumeroIngreso           NVARCHAR(100) NULL,
            FechaPresentacion       DATE NOT NULL,
            Entidad                 NVARCHAR(60) NOT NULL,
            EntidadDetalle          NVARCHAR(200) NULL,
            Pais                    NVARCHAR(80) NOT NULL CONSTRAINT DF_LegalTramitesPublicos_Pais DEFAULT ('Ecuador'),
            ExpedienteId            INT NULL,
            SociedadCliente         NVARCHAR(200) NULL,
            AsuntoTramite           NVARCHAR(300) NOT NULL,
            Estado                  NVARCHAR(40) NOT NULL CONSTRAINT DF_LegalTramitesPublicos_Estado DEFAULT ('INGRESADO'),
            UltimaActuacion         NVARCHAR(600) NOT NULL,
            FechaUltimaActuacion    DATETIME NOT NULL,
            DocumentosPresentados   NVARCHAR(MAX) NULL,
            SiguienteGestion        NVARCHAR(400) NOT NULL,
            FechaSiguienteGestion   DATE NULL,
            ResponsableInterno      NVARCHAR(150) NULL,

            /* Indicador automático de días transcurridos desde la última actuación */
            DiasSinActuacion AS DATEDIFF(DAY, CONVERT(DATE, FechaUltimaActuacion), CONVERT(DATE, DATEADD(hour, -5, GETUTCDATE()))),

            /* Auditoría */
            UsuarioRegistro         NVARCHAR(120) NOT NULL,
            FechaRegistro           DATETIME NOT NULL CONSTRAINT DF_LegalTramitesPublicos_FechaRegistro DEFAULT (DATEADD(hour, -5, GETUTCDATE())),
            UsuarioActualizacion    NVARCHAR(120) NULL,
            FechaActualizacion      DATETIME NULL,

            CONSTRAINT CK_LegalTramitesPublicos_Entidad
                CHECK (Entidad IN (
                    'SUPERCIAS',
                    'SRI',
                    'SENADI',
                    'REGISTRO_MERCANTIL',
                    'NOTARIA',
                    'REGISTRO_PROPIEDAD',
                    'REGULATORIA_EXTRANJERA'
                )),
            CONSTRAINT CK_LegalTramitesPublicos_Estado
                CHECK (Estado IN ('INGRESADO', 'EN_TRAMITE', 'OBSERVADO', 'SUBSANACION', 'RESUELTO', 'ARCHIVADO'))
        );

        CREATE INDEX IX_LegalTramitesPublicos_EntidadEstado
            ON dbo.LegalTramitesPublicos (Entidad, Estado);

        CREATE INDEX IX_LegalTramitesPublicos_UltimaActuacion
            ON dbo.LegalTramitesPublicos (FechaUltimaActuacion);

        CREATE INDEX IX_LegalTramitesPublicos_NumeroIngreso
            ON dbo.LegalTramitesPublicos (NumeroIngreso);
    END;

    /* Historial de actuaciones y documentos por trámite */
    IF OBJECT_ID('dbo.LegalTramiteActuaciones', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LegalTramiteActuaciones (
            ActuacionId             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LegalTramiteActuaciones PRIMARY KEY,
            TramiteId               INT NOT NULL,
            FechaActuacion          DATETIME NOT NULL,
            EstadoEnActuacion       NVARCHAR(40) NULL,
            DescripcionActuacion    NVARCHAR(600) NOT NULL,
            DocumentosPresentados   NVARCHAR(1000) NULL,
            SiguienteGestion        NVARCHAR(400) NULL,
            ArchivoNombre           NVARCHAR(260) NULL,
            ArchivoRuta             NVARCHAR(500) NULL,
            UsuarioRegistro         NVARCHAR(120) NOT NULL,
            FechaRegistro           DATETIME NOT NULL CONSTRAINT DF_LegalTramiteActuaciones_FechaRegistro DEFAULT (DATEADD(hour, -5, GETUTCDATE())),

            CONSTRAINT FK_LegalTramiteActuaciones_Tramite
                FOREIGN KEY (TramiteId) REFERENCES dbo.LegalTramitesPublicos (TramiteId) ON DELETE CASCADE
        );

        CREATE INDEX IX_LegalTramiteActuaciones_TramiteFecha
            ON dbo.LegalTramiteActuaciones (TramiteId, FechaActuacion DESC);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
