/* Foto de perfil privada para Mi Espacio. */
IF OBJECT_ID('dbo.MiEspacio_FotoPerfil', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MiEspacio_FotoPerfil
    (
        UsuarioId INT NOT NULL,
        RutaInterna NVARCHAR(700) NOT NULL,
        FechaActualizacion DATETIME NOT NULL
            CONSTRAINT DF_MiEspacio_FotoPerfil_FechaActualizacion DEFAULT (GETDATE()),
        CONSTRAINT PK_MiEspacio_FotoPerfil PRIMARY KEY (UsuarioId)
    );
END;
GO
