/* Ejecutar manualmente después de 20260721_001_comercial_oportunidades.sql. */
IF OBJECT_ID('dbo.ComercialClientePotencial', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ComercialClientePotencial
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ComercialClientePotencial PRIMARY KEY,
        NombreCompleto NVARCHAR(250) NOT NULL,
        Correo NVARCHAR(255) NOT NULL,
        Telefono NVARCHAR(50) NULL,
        UsuarioRegistroId INT NOT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_ComercialClientePotencial_FechaRegistro DEFAULT (GETDATE()),
        FechaActualizacion DATETIME NOT NULL CONSTRAINT DF_ComercialClientePotencial_FechaActualizacion DEFAULT (GETDATE())
    );
    CREATE INDEX IX_ComercialClientePotencial_Nombre ON dbo.ComercialClientePotencial (NombreCompleto);
    CREATE INDEX IX_ComercialClientePotencial_Correo ON dbo.ComercialClientePotencial (Correo);
END;
GO

IF OBJECT_ID('dbo.ComercialOportunidad', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.ComercialOportunidad', 'ClientePotencialId') IS NULL
        ALTER TABLE dbo.ComercialOportunidad ADD ClientePotencialId INT NULL;

    IF EXISTS
    (
        SELECT 1
        FROM sys.columns
        WHERE object_id = OBJECT_ID('dbo.ComercialOportunidad')
          AND name = 'ClienteId'
          AND is_nullable = 0
    )
        ALTER TABLE dbo.ComercialOportunidad ALTER COLUMN ClienteId INT NULL;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID('dbo.ComercialOportunidad')
          AND name = 'IX_ComercialOportunidad_ClientePotencial'
    )
        CREATE INDEX IX_ComercialOportunidad_ClientePotencial
            ON dbo.ComercialOportunidad (ClientePotencialId);
END;
GO
