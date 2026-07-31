/*
    Configurar Espacio
    Consola RRHH para publicar contenido, revisar vacaciones y solicitudes,
    y verificar automáticamente el cumplimiento de acciones de Mi Espacio.

    Este script es idempotente y puede ejecutarse aunque
    20260729_mi_espacio.sql todavía no se haya aplicado.
*/

IF OBJECT_ID('dbo.MiEspacio_Contenido', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MiEspacio_Contenido
    (
        IdContenido INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_MiEspacio_Contenido PRIMARY KEY,
        TipoContenido NVARCHAR(30) NOT NULL,
        Categoria NVARCHAR(100) NULL,
        Titulo NVARCHAR(180) NOT NULL,
        Descripcion NVARCHAR(1000) NULL,
        Url NVARCHAR(700) NULL,
        Area NVARCHAR(120) NULL,
        TipoUsuarioId INT NULL,
        UsuarioId INT NULL,
        FechaPublicacion DATETIME NULL
            CONSTRAINT DF_MiEspacio_Contenido_FechaPublicacion DEFAULT (GETDATE()),
        FechaEvento DATETIME NULL,
        FechaLimite DATETIME NULL,
        TipoSeguimiento NVARCHAR(30) NOT NULL
            CONSTRAINT DF_MiEspacio_Contenido_TipoSeguimiento DEFAULT ('NINGUNO'),
        Obligatorio BIT NOT NULL
            CONSTRAINT DF_MiEspacio_Contenido_Obligatorio DEFAULT (0),
        Activo BIT NOT NULL
            CONSTRAINT DF_MiEspacio_Contenido_Activo DEFAULT (1),
        CreadoPorId INT NULL,
        FechaRegistro DATETIME NOT NULL
            CONSTRAINT DF_MiEspacio_Contenido_FechaRegistro DEFAULT (GETDATE()),
        ModificadoPorId INT NULL,
        FechaModificacion DATETIME NULL
    );
END;
GO

IF OBJECT_ID('dbo.MiEspacio_Contenido', 'U') IS NOT NULL
BEGIN
    ALTER TABLE dbo.MiEspacio_Contenido ALTER COLUMN Descripcion NVARCHAR(1000) NULL;
    IF COL_LENGTH('dbo.MiEspacio_Contenido', 'FechaLimite') IS NULL
        ALTER TABLE dbo.MiEspacio_Contenido ADD FechaLimite DATETIME NULL;
    IF COL_LENGTH('dbo.MiEspacio_Contenido', 'TipoSeguimiento') IS NULL
        ALTER TABLE dbo.MiEspacio_Contenido ADD TipoSeguimiento NVARCHAR(30) NOT NULL
            CONSTRAINT DF_MiEspacio_Contenido_TipoSeguimiento DEFAULT ('NINGUNO');
    IF COL_LENGTH('dbo.MiEspacio_Contenido', 'Obligatorio') IS NULL
        ALTER TABLE dbo.MiEspacio_Contenido ADD Obligatorio BIT NOT NULL
            CONSTRAINT DF_MiEspacio_Contenido_Obligatorio DEFAULT (0);
    IF COL_LENGTH('dbo.MiEspacio_Contenido', 'ModificadoPorId') IS NULL
        ALTER TABLE dbo.MiEspacio_Contenido ADD ModificadoPorId INT NULL;
    IF COL_LENGTH('dbo.MiEspacio_Contenido', 'FechaModificacion') IS NULL
        ALTER TABLE dbo.MiEspacio_Contenido ADD FechaModificacion DATETIME NULL;
END;
GO

IF OBJECT_ID('dbo.Asistencia_Novedades', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.Asistencia_Novedades', 'Origen') IS NULL
        ALTER TABLE dbo.Asistencia_Novedades ADD Origen NVARCHAR(40) NULL;
    IF COL_LENGTH('dbo.Asistencia_Novedades', 'ComentarioRevision') IS NULL
        ALTER TABLE dbo.Asistencia_Novedades ADD ComentarioRevision NVARCHAR(600) NULL;
    IF COL_LENGTH('dbo.Asistencia_Novedades', 'FechaRevision') IS NULL
        ALTER TABLE dbo.Asistencia_Novedades ADD FechaRevision DATETIME NULL;
END;
GO

IF OBJECT_ID('dbo.Administrativo_Vacaciones', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'Origen') IS NULL
        ALTER TABLE dbo.Administrativo_Vacaciones ADD Origen NVARCHAR(40) NULL;
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'ComentarioRevision') IS NULL
        ALTER TABLE dbo.Administrativo_Vacaciones ADD ComentarioRevision NVARCHAR(600) NULL;
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'RevisadoPorId') IS NULL
        ALTER TABLE dbo.Administrativo_Vacaciones ADD RevisadoPorId INT NULL;
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'FechaRevision') IS NULL
        ALTER TABLE dbo.Administrativo_Vacaciones ADD FechaRevision DATETIME NULL;
END;
GO

IF OBJECT_ID('dbo.MiEspacio_Progreso', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MiEspacio_Progreso
    (
        IdProgreso INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_MiEspacio_Progreso PRIMARY KEY,
        ContenidoId INT NOT NULL,
        UsuarioId INT NOT NULL,
        Estado NVARCHAR(30) NOT NULL
            CONSTRAINT DF_MiEspacio_Progreso_Estado DEFAULT ('PENDIENTE'),
        FechaPrimeraApertura DATETIME NULL,
        FechaUltimaApertura DATETIME NULL,
        FechaCumplimiento DATETIME NULL,
        ComentarioColaborador NVARCHAR(600) NULL,
        RevisadoPorId INT NULL,
        FechaRevision DATETIME NULL,
        ComentarioRevision NVARCHAR(600) NULL,
        FechaActualizacion DATETIME NOT NULL
            CONSTRAINT DF_MiEspacio_Progreso_FechaActualizacion DEFAULT (GETDATE())
    );
END;
GO

IF OBJECT_ID('dbo.MiEspacio_Auditoria', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MiEspacio_Auditoria
    (
        IdAuditoria INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_MiEspacio_Auditoria PRIMARY KEY,
        Accion NVARCHAR(80) NOT NULL,
        Entidad NVARCHAR(40) NOT NULL,
        EntidadId INT NULL,
        UsuarioActorId INT NULL,
        Detalle NVARCHAR(1000) NULL,
        FechaRegistro DATETIME NOT NULL
            CONSTRAINT DF_MiEspacio_Auditoria_FechaRegistro DEFAULT (GETDATE())
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'UX_MiEspacio_Progreso_ContenidoUsuario'
      AND object_id = OBJECT_ID('dbo.MiEspacio_Progreso')
)
BEGIN
    CREATE UNIQUE INDEX UX_MiEspacio_Progreso_ContenidoUsuario
        ON dbo.MiEspacio_Progreso (ContenidoId, UsuarioId);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_MiEspacio_Progreso_Estado'
      AND object_id = OBJECT_ID('dbo.MiEspacio_Progreso')
)
BEGIN
    CREATE INDEX IX_MiEspacio_Progreso_Estado
        ON dbo.MiEspacio_Progreso (Estado, ContenidoId, UsuarioId)
        INCLUDE (FechaPrimeraApertura, FechaCumplimiento, FechaRevision);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_Asistencia_Novedades_OrigenEstado'
      AND object_id = OBJECT_ID('dbo.Asistencia_Novedades')
)
AND COL_LENGTH('dbo.Asistencia_Novedades', 'Origen') IS NOT NULL
BEGIN
    CREATE INDEX IX_Asistencia_Novedades_OrigenEstado
        ON dbo.Asistencia_Novedades (Origen, Estado, UsuarioId, FechaRegistro);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_Administrativo_Vacaciones_OrigenEstado'
      AND object_id = OBJECT_ID('dbo.Administrativo_Vacaciones')
)
AND COL_LENGTH('dbo.Administrativo_Vacaciones', 'Origen') IS NOT NULL
BEGIN
    CREATE INDEX IX_Administrativo_Vacaciones_OrigenEstado
        ON dbo.Administrativo_Vacaciones (Origen, EstadoSolicitud, UsuarioId, FechaRegistro);
END;
GO

/*
    TipoSeguimiento:
      NINGUNO      = informativo, sin obligación.
      APERTURA     = se completa automáticamente al abrir.
      CONFIRMACION = el colaborador confirma que terminó.
      REVISION     = el colaborador envía cumplimiento y RRHH aprueba o devuelve.
*/
