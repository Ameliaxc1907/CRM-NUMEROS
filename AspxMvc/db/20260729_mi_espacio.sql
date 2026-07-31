/*
    Mi Espacio
    Contenido reutilizable para todos los colaboradores.

    Alcance:
      - UsuarioId con valor: contenido exclusivo para una persona.
      - UsuarioId NULL + TipoUsuarioId con valor: contenido para un perfil.
      - UsuarioId NULL + Area con valor: contenido para un área.
      - Los tres campos NULL: contenido para toda la empresa.

    La ficha personal, vacaciones, eventos y solicitudes se leen de las tablas
    administrativas existentes; no se duplican en esta estructura.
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
        Descripcion NVARCHAR(600) NULL,
        Url NVARCHAR(700) NULL,
        Area NVARCHAR(120) NULL,
        TipoUsuarioId INT NULL,
        UsuarioId INT NULL,
        FechaPublicacion DATETIME NULL
            CONSTRAINT DF_MiEspacio_Contenido_FechaPublicacion DEFAULT (GETDATE()),
        FechaEvento DATETIME NULL,
        Activo BIT NOT NULL
            CONSTRAINT DF_MiEspacio_Contenido_Activo DEFAULT (1),
        CreadoPorId INT NULL,
        FechaRegistro DATETIME NOT NULL
            CONSTRAINT DF_MiEspacio_Contenido_FechaRegistro DEFAULT (GETDATE()),
        CONSTRAINT CK_MiEspacio_Contenido_Tipo
            CHECK
            (
                TipoContenido IN
                (
                    'DOCUMENTO',
                    'COMUNICADO',
                    'CAPACITACION',
                    'CURSO',
                    'EVENTO',
                    'VIDEO',
                    'EVALUACION',
                    'CERTIFICADO'
                )
            )
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_MiEspacio_Contenido_Publicacion'
      AND object_id = OBJECT_ID('dbo.MiEspacio_Contenido')
)
BEGIN
    CREATE INDEX IX_MiEspacio_Contenido_Publicacion
        ON dbo.MiEspacio_Contenido
        (
            Activo,
            TipoContenido,
            FechaPublicacion
        )
        INCLUDE
        (
            Area,
            TipoUsuarioId,
            UsuarioId,
            Categoria,
            Titulo,
            FechaEvento
        );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_MiEspacio_Contenido_Audiencia'
      AND object_id = OBJECT_ID('dbo.MiEspacio_Contenido')
)
BEGIN
    CREATE INDEX IX_MiEspacio_Contenido_Audiencia
        ON dbo.MiEspacio_Contenido
        (
            UsuarioId,
            TipoUsuarioId,
            Area,
            Activo
        );
END;
GO

/*
    Ejemplos de publicación:

    -- Para toda la empresa:
    INSERT INTO dbo.MiEspacio_Contenido
        (TipoContenido, Categoria, Titulo, Descripcion, Url)
    VALUES
        ('DOCUMENTO', 'Código de ética', 'Código de ética',
         'Lineamientos institucionales vigentes.', '~/documentos/codigo-etica.pdf');

    -- Para un área:
    INSERT INTO dbo.MiEspacio_Contenido
        (TipoContenido, Categoria, Titulo, Descripcion, Url, Area)
    VALUES
        ('DOCUMENTO', 'Procedimientos del área', 'Procedimiento Comercial',
         'Proceso operativo actualizado.', '~/documentos/procedimiento-comercial.pdf', 'Comercial');

    -- Para un usuario:
    INSERT INTO dbo.MiEspacio_Contenido
        (TipoContenido, Categoria, Titulo, Descripcion, Url, UsuarioId)
    VALUES
        ('CERTIFICADO', 'Capacitación', 'Certificado de aprobación',
         'Certificado individual.', '~/documentos/certificados/archivo.pdf', 1);
*/
