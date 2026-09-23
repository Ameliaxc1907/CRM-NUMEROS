SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.FacturacionElectronicaGestion', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.FacturacionElectronicaGestion
    (
        IdGestion INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FacturacionElectronicaGestion PRIMARY KEY,
        VentaId INT NOT NULL,
        Estado VARCHAR(20) NOT NULL CONSTRAINT DF_FacturacionElectronicaGestion_Estado DEFAULT ('EN_GESTION'),
        ResponsableId INT NOT NULL,
        FechaInicio DATETIME NOT NULL CONSTRAINT DF_FacturacionElectronicaGestion_FechaInicio DEFAULT (GETDATE()),
        ReferenciaEfact NVARCHAR(100) NULL,
        FechaFinalizacion DATETIME NULL,
        FechaVencimiento DATE NULL,
        Resultado NVARCHAR(1000) NULL,
        Observacion NVARCHAR(1000) NULL,
        EvidenciaNombre NVARCHAR(260) NULL,
        EvidenciaRuta NVARCHAR(500) NULL,
        EvidenciaTipo NVARCHAR(100) NULL,
        EvidenciaTamanoBytes INT NULL,
        FinalizadoPorId INT NULL,
        FechaActualizacion DATETIME NOT NULL CONSTRAINT DF_FacturacionElectronicaGestion_FechaActualizacion DEFAULT (GETDATE())
    );

    CREATE UNIQUE INDEX UX_FacturacionElectronicaGestion_Venta
        ON dbo.FacturacionElectronicaGestion (VentaId);
END;

IF OBJECT_ID('dbo.FacturacionElectronicaGestionHistorial', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.FacturacionElectronicaGestionHistorial
    (
        IdHistorial INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FacturacionElectronicaGestionHistorial PRIMARY KEY,
        VentaId INT NOT NULL,
        Evento VARCHAR(30) NOT NULL,
        Detalle NVARCHAR(1000) NULL,
        UsuarioId INT NOT NULL,
        Fecha DATETIME NOT NULL CONSTRAINT DF_FacturacionElectronicaGestionHistorial_Fecha DEFAULT (GETDATE())
    );

    CREATE INDEX IX_FacturacionElectronicaGestionHistorial_VentaFecha
        ON dbo.FacturacionElectronicaGestionHistorial (VentaId, Fecha DESC);
END;

COMMIT TRANSACTION;
