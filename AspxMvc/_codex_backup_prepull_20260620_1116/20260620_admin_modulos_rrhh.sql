IF OBJECT_ID('dbo.Administrativo_FichaPersonal', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Administrativo_FichaPersonal
    (
        IdFicha INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UsuarioId INT NOT NULL,
        Area NVARCHAR(120) NULL,
        Cargo NVARCHAR(120) NULL,
        JefeInmediato NVARCHAR(120) NULL,
        CorreoCorporativo NVARCHAR(180) NULL,
        Telefono NVARCHAR(60) NULL,
        Celular NVARCHAR(60) NULL,
        TipoContrato NVARCHAR(80) NULL,
        FechaIngreso DATE NULL,
        Observaciones NVARCHAR(600) NULL,
        ActualizadoPorId INT NULL,
        FechaActualizacion DATETIME NOT NULL CONSTRAINT DF_Administrativo_FichaPersonal_FechaActualizacion DEFAULT (GETDATE())
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'UX_Administrativo_FichaPersonal_UsuarioId'
      AND object_id = OBJECT_ID('dbo.Administrativo_FichaPersonal')
)
BEGIN
    CREATE UNIQUE INDEX UX_Administrativo_FichaPersonal_UsuarioId
        ON dbo.Administrativo_FichaPersonal (UsuarioId);
END;
GO

IF OBJECT_ID('dbo.Administrativo_HistorialSalarial', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Administrativo_HistorialSalarial
    (
        IdHistorialSalarial INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UsuarioId INT NOT NULL,
        FechaVigencia DATE NOT NULL,
        SueldoAnterior DECIMAL(18,2) NULL,
        NuevoSueldo DECIMAL(18,2) NULL,
        Motivo NVARCHAR(240) NULL,
        RegistradoPorId INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_Administrativo_HistorialSalarial_FechaRegistro DEFAULT (GETDATE())
    );
END;
GO

IF OBJECT_ID('dbo.Administrativo_Vacaciones', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Administrativo_Vacaciones
    (
        IdVacacion INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UsuarioId INT NOT NULL,
        Fecha DATE NOT NULL,
        Observacion NVARCHAR(240) NULL,
        RegistradoPorId INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_Administrativo_Vacaciones_FechaRegistro DEFAULT (GETDATE())
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'UX_Administrativo_Vacaciones_UsuarioFecha'
      AND object_id = OBJECT_ID('dbo.Administrativo_Vacaciones')
)
BEGIN
    CREATE UNIQUE INDEX UX_Administrativo_Vacaciones_UsuarioFecha
        ON dbo.Administrativo_Vacaciones (UsuarioId, Fecha);
END;
GO

IF OBJECT_ID('dbo.Administrativo_Vestimenta', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Administrativo_Vestimenta
    (
        IdVestimenta INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UsuarioId INT NOT NULL,
        FechaRegistro DATE NOT NULL CONSTRAINT DF_Administrativo_Vestimenta_FechaRegistro DEFAULT (CAST(GETDATE() AS DATE)),
        Observacion NVARCHAR(600) NOT NULL,
        RegistradoPorId INT NULL,
        FechaCreacion DATETIME NOT NULL CONSTRAINT DF_Administrativo_Vestimenta_FechaCreacion DEFAULT (GETDATE())
    );
END;
GO

IF OBJECT_ID('dbo.Administrativo_Multas', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Administrativo_Multas
    (
        IdMulta INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UsuarioId INT NOT NULL,
        Fecha DATE NOT NULL,
        Valor DECIMAL(18,2) NULL,
        Observacion NVARCHAR(600) NULL,
        RegistradoPorId INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_Administrativo_Multas_FechaRegistro DEFAULT (GETDATE())
    );
END;
GO
