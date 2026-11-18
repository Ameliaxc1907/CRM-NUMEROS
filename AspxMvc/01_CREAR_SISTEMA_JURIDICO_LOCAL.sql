-- ==============================================================================
-- SCRIPT DE INICIALIZACIÓN: SISTEMA JURÍDICO NÚMEROS (MODO LOCAL AISLADO)
-- Base de Datos: SistemaJuridicoLocal
-- ==============================================================================

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'SistemaJuridicoLocal')
BEGIN
    CREATE DATABASE SistemaJuridicoLocal;
END
GO

USE SistemaJuridicoLocal;
GO

-- 1. CATÁLOGO DE PAÍSES (Ecuador + Países Nipponflex)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'LegalPaises')
BEGIN
    CREATE TABLE LegalPaises (
        PaisId INT IDENTITY(1,1) PRIMARY KEY,
        Nombre NVARCHAR(100) NOT NULL,
        CodigoISO VARCHAR(5) NOT NULL,
        EsLocal BIT NOT NULL DEFAULT 0, -- 1 = Ecuador, 0 = Internacional
        ZonaHoraria VARCHAR(50) NULL,
        Activo BIT NOT NULL DEFAULT 1
    );

    INSERT INTO LegalPaises (Nombre, CodigoISO, EsLocal, ZonaHoraria) VALUES 
    ('Ecuador', 'EC', 1, 'America/Guayaquil'),
    ('Colombia', 'CO', 0, 'America/Bogota'),
    ('Perú', 'PE', 0, 'America/Lima'),
    ('Chile', 'CL', 0, 'America/Santiago'),
    ('México', 'MX', 0, 'America/Mexico_City'),
    ('Argentina', 'AR', 0, 'America/Argentina/Buenos_Aires'),
    ('Costa Rica', 'CR', 0, 'America/Costa_Rica'),
    ('Paraguay', 'PY', 0, 'America/Asuncion'),
    ('Portugal', 'PT', 0, 'Europe/Lisbon');
END
GO

-- 2. CLIENTES
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'LegalClientes')
BEGIN
    CREATE TABLE LegalClientes (
        ClienteId INT IDENTITY(1,1) PRIMARY KEY,
        NombreRazonSocial NVARCHAR(250) NOT NULL,
        Identificacion VARCHAR(30) NULL, -- RUC, Cédula o Tax ID
        TipoCliente VARCHAR(20) NOT NULL DEFAULT 'EMPRESA', -- EMPRESA / PERSONA
        PaisId INT FOREIGN KEY REFERENCES LegalPaises(PaisId),
        Email NVARCHAR(150) NULL,
        Telefono VARCHAR(50) NULL,
        Direccion NVARCHAR(300) NULL,
        FechaRegistro DATETIME NOT NULL DEFAULT GETDATE(),
        Activo BIT NOT NULL DEFAULT 1
    );
END
GO

-- 3. CONTRAPARTES Y SUS ABOGADOS
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'LegalContrapartes')
BEGIN
    CREATE TABLE LegalContrapartes (
        ContraparteId INT IDENTITY(1,1) PRIMARY KEY,
        Nombre NVARCHAR(250) NOT NULL,
        Identificacion VARCHAR(30) NULL,
        AbogadoPatrocinador NVARCHAR(200) NULL,
        ContactoAbogado NVARCHAR(150) NULL,
        Notas NVARCHAR(500) NULL,
        Activo BIT NOT NULL DEFAULT 1
    );
END
GO

-- 4. EXPEDIENTES / ASUNTOS (Local e Internacional)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'LegalExpedientes')
BEGIN
    CREATE TABLE LegalExpedientes (
        ExpedienteId INT IDENTITY(1,1) PRIMARY KEY,
        CodigoIdentificador VARCHAR(50) NOT NULL, -- Ej: EXP-2026-001
        Titulo NVARCHAR(300) NOT NULL,
        ClienteId INT NOT NULL FOREIGN KEY REFERENCES LegalClientes(ClienteId),
        ContraparteId INT NULL FOREIGN KEY REFERENCES LegalContrapartes(ContraparteId),
        PaisId INT NOT NULL FOREIGN KEY REFERENCES LegalPaises(PaisId),
        Ambito VARCHAR(20) NOT NULL DEFAULT 'LOCAL', -- LOCAL / INTERNACIONAL
        Materia NVARCHAR(100) NOT NULL, -- Juicio Civil, Alimentos, SRI, SuperCías, Contratos, etc.
        EntidadJudicatura NVARCHAR(200) NULL, -- Ej: Unidad Judicial Civil Quito, SRI, SuperCias
        NumeroProceso VARCHAR(100) NULL, -- Número de juicio o trámite oficial
        Estado VARCHAR(50) NOT NULL DEFAULT 'ACTIVO', -- ACTIVO, EN_TRAMITE, SUSPENDIDO, FINALIZADO
        AbogadaResponsable NVARCHAR(150) NOT NULL,
        ExpedientePadreId INT NULL FOREIGN KEY REFERENCES LegalExpedientes(ExpedienteId), -- Para incidentes o filiales vinculadas
        FechaApertura DATETIME NOT NULL DEFAULT GETDATE(),
        FechaCierre DATETIME NULL
    );
END
GO

-- 5. BITÁCORA CRONOLÓGICA (Notas Internas vs. Resumen Cliente)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'LegalBitacora')
BEGIN
    CREATE TABLE LegalBitacora (
        BitacoraId INT IDENTITY(1,1) PRIMARY KEY,
        ExpedienteId INT NOT NULL FOREIGN KEY REFERENCES LegalExpedientes(ExpedienteId),
        TipoActuacion VARCHAR(50) NOT NULL, -- LLAMADA, REUNION, ESCRITO, NOTIFICACION, GESTION
        Descripcion NVARCHAR(MAX) NOT NULL,
        EsNotaInterna BIT NOT NULL DEFAULT 1, -- 1 = Privado de la firma, 0 = Visible para el cliente
        UsuarioResponsable NVARCHAR(150) NOT NULL,
        FechaActuacion DATETIME NOT NULL DEFAULT GETDATE(),
        FechaRegistro DATETIME NOT NULL DEFAULT GETDATE()
    );
END
GO


/* =====================================================================
   CAMBIOS POSTERIORES (módulo Legal · Tareas, Responsables y Plantillas)
   Todos se crean automáticamente (IF NOT EXISTS) desde las páginas/handlers,
   se documentan aquí para despliegues manuales.
   ===================================================================== */

-- Foto de perfil de responsables/abogadas (imagen redimensionada 160x160 en Base64)
IF COL_LENGTH('dbo.LegalResponsables','FotoBase64') IS NULL
    ALTER TABLE dbo.LegalResponsables ADD FotoBase64 NVARCHAR(MAX) NULL;

-- Checklist de pasos/requisitos por tarea: [{"texto":"...","hecho":true}]
IF COL_LENGTH('dbo.LegalTareas','PasosJson') IS NULL
    ALTER TABLE dbo.LegalTareas ADD PasosJson NVARCHAR(MAX) NULL;

-- Plantillas editables de pasos y requisitos por tipo de trámite (PasosJson = ["paso 1","paso 2"])
IF OBJECT_ID('dbo.LegalPlantillasTramite', 'U') IS NULL
    CREATE TABLE dbo.LegalPlantillasTramite (
        PlantillaId   INT IDENTITY(1,1) PRIMARY KEY,
        NombreTramite NVARCHAR(150) NOT NULL,
        PasosJson     NVARCHAR(MAX) NOT NULL,
        FechaCreacion DATETIME NOT NULL DEFAULT GETDATE()
    );

-- Hilo de notas internas por tarea (botón "Comentarios")
IF OBJECT_ID('dbo.LegalTareaComentarios', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LegalTareaComentarios (
        ComentarioId  INT IDENTITY(1,1) PRIMARY KEY,
        TareaId       INT NOT NULL,
        Usuario       NVARCHAR(100) NOT NULL,
        Texto         NVARCHAR(1000) NOT NULL,
        FechaCreacion DATETIME NOT NULL DEFAULT GETDATE()
    );
    CREATE INDEX IX_LegalTareaComentarios_TareaId ON dbo.LegalTareaComentarios (TareaId);
END

-- Historial de reasignaciones: NO usa tabla propia; se guarda en dbo.LegalAuditoria
-- (Entidad='LegalTareas', Accion='REASIGNAR', Detalle='Anterior -> Nueva (motivo)').
-- Otras acciones registradas en LegalAuditoria: ACTUALIZAR_PASOS, RESOLVER_BLOQUEO, EDITAR_DEPENDENCIA.

-- Documentos adjuntos por expediente (almacenamiento binario real en SQL)
IF OBJECT_ID('dbo.LegalDocumentos', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LegalDocumentos (
        DocumentoId   INT IDENTITY(1,1) PRIMARY KEY,
        ExpedienteId  INT NOT NULL,
        NombreArchivo NVARCHAR(260) NOT NULL,
        TipoDocumento NVARCHAR(80) NOT NULL,
        Version       NVARCHAR(20) NOT NULL DEFAULT 'v1.0',
        SubidoPor     NVARCHAR(120) NOT NULL,
        TamanoBytes   BIGINT NOT NULL,
        ContentType   NVARCHAR(120) NOT NULL,
        Contenido     VARBINARY(MAX) NOT NULL,
        FechaSubida   DATETIME NOT NULL DEFAULT GETDATE()
    );
    CREATE INDEX IX_LegalDocumentos_ExpedienteId ON dbo.LegalDocumentos (ExpedienteId);
END

-- Configuración SMTP aislada para el módulo Legal (Gmail hoy, correo empresarial luego)
IF OBJECT_ID('dbo.LegalConfigSmtp', 'U') IS NULL
CREATE TABLE dbo.LegalConfigSmtp (
    ConfigId           INT PRIMARY KEY DEFAULT 1,
    Host               NVARCHAR(150) NOT NULL,
    Puerto             INT NOT NULL DEFAULT 587,
    CorreoRemitente    NVARCHAR(150) NOT NULL,
    NombreRemitente    NVARCHAR(150) NOT NULL DEFAULT 'Área Legal - Números One',
    ClaveApp           NVARCHAR(250) NOT NULL,
    UsarSsl            BIT NOT NULL DEFAULT 1,
    FechaActualizacion DATETIME NOT NULL DEFAULT GETDATE()
);

-- Bandeja de correos enviados (SMTP) y recibidos/archivados por expediente
IF OBJECT_ID('dbo.LegalCorreos', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LegalCorreos (
        CorreoId     INT IDENTITY(1,1) PRIMARY KEY,
        ExpedienteId INT NOT NULL,
        Direccion    NVARCHAR(20) NOT NULL,
        Categoria    NVARCHAR(80) NOT NULL DEFAULT 'Comunicación Cliente',
        De           NVARCHAR(250) NOT NULL,
        Para         NVARCHAR(500) NOT NULL,
        Cc           NVARCHAR(500) NULL,
        Asunto       NVARCHAR(300) NOT NULL,
        Cuerpo       NVARCHAR(MAX) NOT NULL,
        AdjuntosJson NVARCHAR(MAX) NULL,
        EnBitacora   BIT NOT NULL DEFAULT 1,
        FechaEvento  DATETIME NOT NULL DEFAULT GETDATE()
    );
    CREATE INDEX IX_LegalCorreos_ExpedienteId ON dbo.LegalCorreos (ExpedienteId);
END
IF COL_LENGTH('dbo.LegalCorreos','MensajeUid') IS NULL
    ALTER TABLE dbo.LegalCorreos ADD MensajeUid NVARCHAR(250) NULL;

-- Contratos: flujo de 9 etapas, ficha internacional, firma digital y adendas
IF OBJECT_ID('dbo.LegalContratos', 'U') IS NULL
CREATE TABLE dbo.LegalContratos (
    ContratoId               INT IDENTITY(1,1) PRIMARY KEY,
    CodigoContrato           NVARCHAR(30) NOT NULL,
    Titulo                   NVARCHAR(250) NOT NULL,
    ExpedienteId             INT NULL,
    ClienteNombre            NVARCHAR(200) NULL,
    Ambito                   NVARCHAR(30) NOT NULL DEFAULT 'LOCAL',
    Pais                     NVARCHAR(80) NOT NULL DEFAULT 'Ecuador',
    EtapaActual              NVARCHAR(40) NOT NULL DEFAULT 'ELABORACION',
    QuienLoTiene             NVARCHAR(150) NOT NULL DEFAULT 'Área Legal',
    DesdeCuando              DATETIME NOT NULL DEFAULT DATEADD(hour, -5, GETUTCDATE()),
    AbogadaResponsable       NVARCHAR(120) NULL,
    AprobadoPorPrincipal     NVARCHAR(120) NULL,
    FechaAprobacionPrincipal DATETIME NULL,
    AprobacionGerencia       NVARCHAR(200) NULL,
    TipoFirma                NVARCHAR(30) NULL,
    ValidacionFirma          NVARCHAR(250) NULL,
    FechaFirma               DATETIME NULL,
    FechaVencimiento         DATE NULL,
    FechaRenovacion          DATE NULL,
    ContratoPadreId          INT NULL,
    GrupoContrata            NVARCHAR(150) NULL,
    LeyAplicable             NVARCHAR(150) NULL,
    JurisdiccionArbitraje    NVARCHAR(150) NULL,
    IdiomaPrevalece          NVARCHAR(80) NULL,
    Moneda                   NVARCHAR(40) NULL,
    ImpuestosRetenciones     NVARCHAR(250) NULL,
    RequisitosFirma          NVARCHAR(250) NULL,
    FechaCreacion            DATETIME NOT NULL DEFAULT DATEADD(hour, -5, GETUTCDATE())
);

-- Versiones inmutables de contratos (sin sobrescribir ni borrar anteriores)
IF OBJECT_ID('dbo.LegalContratoVersiones', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LegalContratoVersiones (
        VersionId      INT IDENTITY(1,1) PRIMARY KEY,
        ContratoId     INT NOT NULL,
        NumeroVersion  NVARCHAR(20) NOT NULL,
        NombreArchivo  NVARCHAR(260) NOT NULL,
        ContentType    NVARCHAR(120) NOT NULL,
        TamanoBytes    BIGINT NOT NULL,
        Contenido      VARBINARY(MAX) NULL,
        TextoComparar  NVARCHAR(MAX) NULL,
        Observaciones  NVARCHAR(1000) NULL,
        RevisadoPor    NVARCHAR(150) NULL,
        EnviadoA       NVARCHAR(250) NULL,
        FechaEnvio     DATETIME NULL,
        EsFinalFirmada BIT NOT NULL DEFAULT 0,
        Bloqueada      BIT NOT NULL DEFAULT 0,
        SubidoPor      NVARCHAR(120) NOT NULL,
        FechaSubida    DATETIME NOT NULL DEFAULT DATEADD(hour, -5, GETUTCDATE())
    );
    CREATE INDEX IX_LegalContratoVersiones_ContratoId ON dbo.LegalContratoVersiones (ContratoId);
END
IF COL_LENGTH('dbo.LegalContratoVersiones','MetodoExtraccion') IS NULL
    ALTER TABLE dbo.LegalContratoVersiones ADD MetodoExtraccion NVARCHAR(40) NULL;
