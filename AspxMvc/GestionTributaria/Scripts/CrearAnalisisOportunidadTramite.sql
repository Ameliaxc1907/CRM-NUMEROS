/* Ejecutar manualmente en la base de datos de facturación. No modifica tablas existentes. */
IF OBJECT_ID(N'dbo.AnalisisOportunidadTramite', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AnalisisOportunidadTramite
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AnalisisOportunidadTramite PRIMARY KEY,
        ClienteId INT NOT NULL,
        ClienteCreadoPorOportunidad BIT NOT NULL CONSTRAINT DF_AnalisisOportunidadTramite_ClienteCreado DEFAULT (0),
        LineaServicioId VARCHAR(50) NOT NULL,
        ServicioId INT NOT NULL,
        FechaIngreso DATE NOT NULL,
        FechaEntrega DATE NOT NULL,
        MesDesde TINYINT NOT NULL,
        AnioDesde SMALLINT NOT NULL,
        MesHasta TINYINT NOT NULL,
        AnioHasta SMALLINT NOT NULL,
        NumeroTramite VARCHAR(100) NULL,
        ValorSolicitado DECIMAL(18,2) NULL,
        Estado VARCHAR(20) NOT NULL CONSTRAINT DF_AnalisisOportunidadTramite_Estado DEFAULT ('ACTIVA'),
        UsuarioRegistroId INT NULL,
        FechaCreacion DATETIME NOT NULL CONSTRAINT DF_AnalisisOportunidadTramite_FechaCreacion DEFAULT (GETDATE()),
        FechaActualizacion DATETIME NULL,
        CONSTRAINT CK_AnalisisOportunidadTramite_Meses CHECK (MesDesde BETWEEN 1 AND 12 AND MesHasta BETWEEN 1 AND 12),
        CONSTRAINT FK_AnalisisOportunidadTramite_Cliente FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES(codCliente),
        CONSTRAINT FK_AnalisisOportunidadTramite_Servicio FOREIGN KEY (ServicioId) REFERENCES dbo.GTSERVICIOS(idServicio)
    );

    CREATE INDEX IX_AnalisisOportunidadTramite_Estado ON dbo.AnalisisOportunidadTramite(Estado, Id DESC);
    CREATE INDEX IX_AnalisisOportunidadTramite_Cliente ON dbo.AnalisisOportunidadTramite(ClienteId, Estado);
END
GO
