/* Ejecutar manualmente en db_aab800_numerosacesores antes de usar Xperticia 360. */
IF OBJECT_ID('dbo.Xperticia360Atencion', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Xperticia360Atencion
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Xperticia360Atencion PRIMARY KEY,
        ClienteId INT NOT NULL,
        UsuarioId INT NOT NULL,
        FechaAtencion DATETIME NOT NULL CONSTRAINT DF_Xperticia360Atencion_Fecha DEFAULT (GETDATE()),
        TipoAtencion NVARCHAR(100) NOT NULL,
        Estado NVARCHAR(30) NOT NULL CONSTRAINT DF_Xperticia360Atencion_Estado DEFAULT ('EN_SEGUIMIENTO'),
        Comentario NVARCHAR(2000) NOT NULL,
        ArchivoNombre NVARCHAR(260) NULL,
        ArchivoRuta NVARCHAR(500) NULL,
        ArchivoTipo NVARCHAR(100) NULL,
        ArchivoTamanoBytes INT NULL
    );

    CREATE INDEX IX_Xperticia360Atencion_ClienteFecha
        ON dbo.Xperticia360Atencion (ClienteId, FechaAtencion DESC);
END;
