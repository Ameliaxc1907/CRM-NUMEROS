IF OBJECT_ID('dbo.ComercialOportunidad', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ComercialOportunidad
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ComercialOportunidad PRIMARY KEY,
        ClienteId INT NOT NULL,
        ResponsableUsuarioId INT NOT NULL,
        OrigenContacto NVARCHAR(100) NOT NULL,
        FechaCreacion DATETIME NOT NULL CONSTRAINT DF_ComercialOportunidad_FechaCreacion DEFAULT (GETDATE()),
        ServicioPrincipalId INT NOT NULL,
        ServiciosAdicionales NVARCHAR(500) NULL,
        DescripcionNecesidad NVARCHAR(MAX) NULL,
        ValorEstimado DECIMAL(18,2) NOT NULL CONSTRAINT DF_ComercialOportunidad_Valor DEFAULT (0),
        Moneda NVARCHAR(10) NOT NULL CONSTRAINT DF_ComercialOportunidad_Moneda DEFAULT ('USD'),
        ProbabilidadCierre DECIMAL(5,2) NOT NULL CONSTRAINT DF_ComercialOportunidad_Probabilidad DEFAULT (0),
        Etapa NVARCHAR(30) NOT NULL CONSTRAINT DF_ComercialOportunidad_Etapa DEFAULT ('CITA_AGENDADA'),
        FechaEstimadaCierre DATE NULL,
        Prioridad NVARCHAR(20) NOT NULL CONSTRAINT DF_ComercialOportunidad_Prioridad DEFAULT ('MEDIA'),
        Estado NVARCHAR(20) NOT NULL CONSTRAINT DF_ComercialOportunidad_Estado DEFAULT ('ACTIVA'),
        FechaActualizacion DATETIME NOT NULL CONSTRAINT DF_ComercialOportunidad_FechaActualizacion DEFAULT (GETDATE())
    );
    CREATE INDEX IX_ComercialOportunidad_Etapa ON dbo.ComercialOportunidad(Etapa, Estado);
    CREATE INDEX IX_ComercialOportunidad_Cliente ON dbo.ComercialOportunidad(ClienteId);
END;

IF OBJECT_ID('dbo.ComercialOportunidadActividad', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ComercialOportunidadActividad
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ComercialOportunidadActividad PRIMARY KEY,
        OportunidadId INT NOT NULL,
        FechaActividad DATETIME NOT NULL,
        TipoActividad NVARCHAR(60) NOT NULL,
        ResponsableUsuarioId INT NOT NULL,
        Nota NVARCHAR(1000) NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_ComercialOportunidadActividad_FechaRegistro DEFAULT (GETDATE())
    );
    CREATE INDEX IX_ComercialOportunidadActividad_Oportunidad ON dbo.ComercialOportunidadActividad(OportunidadId, FechaActividad);
END;

IF OBJECT_ID('dbo.ComercialOportunidadEtapaHistorial', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ComercialOportunidadEtapaHistorial
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ComercialOportunidadEtapaHistorial PRIMARY KEY,
        OportunidadId INT NOT NULL,
        EtapaOrigen NVARCHAR(30) NULL,
        EtapaDestino NVARCHAR(30) NOT NULL,
        UsuarioId INT NOT NULL,
        FechaCambio DATETIME NOT NULL CONSTRAINT DF_ComercialOportunidadEtapaHistorial_FechaCambio DEFAULT (GETDATE())
    );
    CREATE INDEX IX_ComercialOportunidadEtapaHistorial_Conversion ON dbo.ComercialOportunidadEtapaHistorial(EtapaOrigen, EtapaDestino);
END;
