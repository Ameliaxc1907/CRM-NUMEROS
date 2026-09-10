SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID('dbo.GTCrmConfiguracionSmtp', 'U') IS NULL
BEGIN
    CREATE TABLE GTCrmConfiguracionSmtp (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Servidor NVARCHAR(255) NOT NULL,
        Puerto INT NOT NULL,
        Usuario NVARCHAR(255) NOT NULL,
        Contrasena NVARCHAR(255) NOT NULL,
        UsaSsl BIT NOT NULL DEFAULT 1,
        RemitenteNombre NVARCHAR(255) NULL,
        Activo BIT NOT NULL DEFAULT 1,
        FechaCreacion DATETIME DEFAULT GETDATE()
    );
END
GO

IF OBJECT_ID('dbo.GTCrmConfiguracionWhatsApp', 'U') IS NULL
BEGIN
    CREATE TABLE GTCrmConfiguracionWhatsApp (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        PhoneNumberId NVARCHAR(255) NOT NULL,
        AccessToken NVARCHAR(MAX) NOT NULL,
        AppId NVARCHAR(255) NULL,
        NombreCuenta NVARCHAR(255) NULL,
        Activo BIT NOT NULL DEFAULT 1,
        FechaCreacion DATETIME DEFAULT GETDATE()
    );
END
GO

IF OBJECT_ID('dbo.GTCrmUsuarioConfiguracion', 'U') IS NULL
BEGIN
    CREATE TABLE GTCrmUsuarioConfiguracion (
        IdUsuario INT PRIMARY KEY,
        IdConfiguracionSmtp INT NULL FOREIGN KEY REFERENCES GTCrmConfiguracionSmtp(Id),
        IdConfiguracionWhatsApp INT NULL FOREIGN KEY REFERENCES GTCrmConfiguracionWhatsApp(Id),
        FirmaCorreo NVARCHAR(MAX) NULL
    );
END
GO

IF OBJECT_ID('dbo.GTCrmInteracciones', 'U') IS NULL
BEGIN
    CREATE TABLE GTCrmInteracciones (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        IdOportunidad INT NOT NULL,
        IdUsuario INT NOT NULL,
        TipoInteraccion NVARCHAR(50) NOT NULL,
        Destinatario NVARCHAR(255) NULL,
        Asunto NVARCHAR(255) NULL,
        Mensaje NVARCHAR(MAX) NOT NULL,
        EstadoEnvio NVARCHAR(50) NULL,
        FechaRegistro DATETIME DEFAULT GETDATE()
    );
END
GO