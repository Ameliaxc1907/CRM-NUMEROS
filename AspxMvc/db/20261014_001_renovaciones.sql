-- EJECUCIÓN MANUAL. No modifica ventas, pagos ni catálogos históricos.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.SC_RenovacionSerie','U') IS NULL
BEGIN
    CREATE TABLE dbo.SC_RenovacionSerie (
        Id int IDENTITY PRIMARY KEY,
        VentaOriginalId int NOT NULL REFERENCES dbo.GTCLIENTESSERVICIOS(sec),
        ClienteId int NOT NULL,
        ServicioId int NOT NULL,
        Periodicidad int NOT NULL CHECK (Periodicidad IN (1,2,6,7)),
        FechaInicio date NOT NULL,
        Activa bit NOT NULL CONSTRAINT DF_SC_RenovacionSerie_Activa DEFAULT 1,
        CONSTRAINT UQ_SC_RenovacionSerie_Origen UNIQUE(VentaOriginalId)
    );
END;
IF OBJECT_ID('dbo.SC_Renovacion','U') IS NULL
BEGIN
    CREATE TABLE dbo.SC_Renovacion (
        Id int IDENTITY PRIMARY KEY,
        SerieId int NOT NULL REFERENCES dbo.SC_RenovacionSerie(Id),
        Periodo date NOT NULL CHECK (DAY(Periodo)=1),
        Estado varchar(12) NOT NULL CONSTRAINT DF_SC_Renovacion_Estado DEFAULT 'PENDIENTE'
            CHECK (Estado IN ('PENDIENTE','CONFIRMADA','INACTIVA','RENOVADA')),
        EstadoAnterior varchar(12) NULL,
        VentaNuevaId int NULL REFERENCES dbo.GTCLIENTESSERVICIOS(sec),
        Aceptada bit NOT NULL CONSTRAINT DF_SC_Renovacion_Aceptada DEFAULT 0,
        RevisadoPor int NULL,
        FechaRevision datetime2 NULL,
        ConfirmadoPor int NULL,
        FechaConfirmacion datetime2 NULL,
        Borrador nvarchar(max) NULL,
        AccionVenta varchar(12) NOT NULL CONSTRAINT DF_SC_Renovacion_Accion DEFAULT 'NORMAL'
            CHECK (AccionVenta IN ('NORMAL','PREANALISIS','PROCESAR')),
        Version int NOT NULL CONSTRAINT DF_SC_Renovacion_Version DEFAULT 0,
        CONSTRAINT UQ_SC_Renovacion_Periodo UNIQUE(SerieId,Periodo),
        CONSTRAINT CK_SC_Renovacion_Venta CHECK
            ((Estado='RENOVADA' AND VentaNuevaId IS NOT NULL) OR (Estado<>'RENOVADA' AND VentaNuevaId IS NULL))
    );
    CREATE UNIQUE INDEX UX_SC_Renovacion_Venta ON dbo.SC_Renovacion(VentaNuevaId) WHERE VentaNuevaId IS NOT NULL;
    CREATE INDEX IX_SC_Renovacion_Bandeja ON dbo.SC_Renovacion(Estado,Periodo) INCLUDE(SerieId,Aceptada);
END;
IF OBJECT_ID('dbo.SC_RenovacionHistorial','U') IS NULL
    CREATE TABLE dbo.SC_RenovacionHistorial (
        Id bigint IDENTITY PRIMARY KEY,
        RenovacionId int NOT NULL REFERENCES dbo.SC_Renovacion(Id),
        UsuarioId int NOT NULL,
        Fecha datetime2 NOT NULL CONSTRAINT DF_SC_RenovacionHistorial_Fecha DEFAULT SYSUTCDATETIME(),
        Accion varchar(30) NOT NULL,
        Detalle nvarchar(max) NULL
    );
IF OBJECT_ID('dbo.SC_RenovacionControl','U') IS NULL
    CREATE TABLE dbo.SC_RenovacionControl (Id int NOT NULL PRIMARY KEY CHECK(Id=1), UltimoMes date NULL);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.SC_RenovacionHistorial') AND name='IX_SC_RenovacionHistorial_Renovacion')
    CREATE INDEX IX_SC_RenovacionHistorial_Renovacion ON dbo.SC_RenovacionHistorial(RenovacionId,Id DESC);
IF NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionControl WHERE Id=1)
    INSERT dbo.SC_RenovacionControl(Id) VALUES(1);
COMMIT TRANSACTION;
