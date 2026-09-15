/* Ejecutar manualmente en la base de datos de facturación.
   Crea o actualiza la estructura de Repositorio y Gestión de trámites. */
IF OBJECT_ID(N'dbo.AnalisisOportunidadTramite', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AnalisisOportunidadTramite
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AnalisisOportunidadTramite PRIMARY KEY,
        VentaId INT NULL,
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
        Tasa DECIMAL(9,2) NULL,
        Estado VARCHAR(20) NOT NULL CONSTRAINT DF_AnalisisOportunidadTramite_Estado DEFAULT ('REPOSITORIO'),
        UsuarioRegistroId INT NULL,
        FechaCreacion DATETIME NOT NULL CONSTRAINT DF_AnalisisOportunidadTramite_FechaCreacion DEFAULT (GETDATE()),
        FechaActualizacion DATETIME NULL,
        CONSTRAINT CK_AnalisisOportunidadTramite_Meses CHECK (MesDesde BETWEEN 1 AND 12 AND MesHasta BETWEEN 1 AND 12),
        CONSTRAINT FK_AnalisisOportunidadTramite_Cliente FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES(codCliente),
        CONSTRAINT FK_AnalisisOportunidadTramite_Servicio FOREIGN KEY (ServicioId) REFERENCES dbo.GTSERVICIOS(idServicio)
    );
END
GO

IF COL_LENGTH(N'dbo.AnalisisOportunidadTramite', N'VentaId') IS NULL
    ALTER TABLE dbo.AnalisisOportunidadTramite ADD VentaId INT NULL;
GO

IF COL_LENGTH(N'dbo.AnalisisOportunidadTramite', N'Tasa') IS NULL
    ALTER TABLE dbo.AnalisisOportunidadTramite ADD Tasa DECIMAL(9,2) NULL;
GO

IF OBJECT_ID(N'dbo.AnalisisOportunidadTramiteObservacion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AnalisisOportunidadTramiteObservacion
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AnalisisOportunidadTramiteObservacion PRIMARY KEY,
        OportunidadId INT NOT NULL,
        Observacion NVARCHAR(2000) NOT NULL,
        Estado VARCHAR(20) NOT NULL CONSTRAINT DF_AnalisisOportunidadTramiteObservacion_Estado DEFAULT ('PENDIENTE'),
        UsuarioRegistroId INT NULL,
        UsuarioCompletaId INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_AnalisisOportunidadTramiteObservacion_Fecha DEFAULT (GETDATE()),
        FechaCompletada DATETIME NULL,
        CONSTRAINT FK_AnalisisOportunidadTramiteObservacion_Oportunidad FOREIGN KEY (OportunidadId) REFERENCES dbo.AnalisisOportunidadTramite(Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AnalisisOportunidadTramite') AND name=N'IX_AnalisisOportunidadTramite_Estado')
    CREATE INDEX IX_AnalisisOportunidadTramite_Estado ON dbo.AnalisisOportunidadTramite(Estado, Id DESC);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AnalisisOportunidadTramite') AND name=N'IX_AnalisisOportunidadTramite_Cliente')
    CREATE INDEX IX_AnalisisOportunidadTramite_Cliente ON dbo.AnalisisOportunidadTramite(ClienteId, Estado);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AnalisisOportunidadTramite') AND name=N'UX_AnalisisOportunidadTramite_Venta')
    CREATE UNIQUE INDEX UX_AnalisisOportunidadTramite_Venta ON dbo.AnalisisOportunidadTramite(VentaId) WHERE VentaId IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AnalisisOportunidadTramiteObservacion') AND name=N'IX_AnalisisOportunidadTramiteObservacion_Caso')
    CREATE INDEX IX_AnalisisOportunidadTramiteObservacion_Caso ON dbo.AnalisisOportunidadTramiteObservacion(OportunidadId, Estado, Id DESC);
GO

/* Repara años 0 heredados de ventas antiguas cuando sea posible obtener el año original. */
UPDATE o
SET AnioDesde = CASE
                    WHEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anio))),'')) BETWEEN 1900 AND 2200
                        THEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anio))),''))
                    ELSE YEAR(COALESCE(v.FechaVenta,v.fechaRegistro,o.FechaIngreso,GETDATE()))
                END,
    AnioHasta = CASE
                    WHEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anioHasta))),'')) BETWEEN 1900 AND 2200
                        THEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anioHasta))),''))
                    WHEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anio))),'')) BETWEEN 1900 AND 2200
                        THEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anio))),''))
                    ELSE YEAR(COALESCE(v.FechaEntrega,v.FechaVenta,v.fechaRegistro,o.FechaEntrega,o.FechaIngreso,GETDATE()))
                END
FROM dbo.AnalisisOportunidadTramite o
INNER JOIN dbo.GTCLIENTESSERVICIOS v ON v.sec=o.VentaId
WHERE o.AnioDesde NOT BETWEEN 1900 AND 2200 OR o.AnioHasta NOT BETWEEN 1900 AND 2200;
GO
