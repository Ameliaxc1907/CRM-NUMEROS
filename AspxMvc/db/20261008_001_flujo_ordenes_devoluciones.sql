-- Ejecutar manualmente en la base del entorno donde se despliegue este flujo.
-- No reclasifica clientes ni modifica ventas, pagos u órdenes históricas.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID('dbo.GTORDENESDEVOLUCIONES','U') IS NULL
    THROW 51100, 'Falta 20260929_001_ventas_ordenes_devoluciones.sql.', 1;
IF OBJECT_ID('dbo.AnalisisOportunidadTramite','U') IS NULL
    THROW 51100, 'Falta GestionTributaria/Scripts/CrearAnalisisOportunidadTramite.sql.', 1;
IF OBJECT_ID('dbo.CobranzaDocumento','U') IS NULL OR OBJECT_ID('dbo.VentasDevueltasHistorial','U') IS NULL
    THROW 51100, 'Faltan las estructuras existentes de Cobranza o Historial Devueltas.', 1;
IF OBJECT_ID('dbo.GTCLIENTEGRUPOTERCERAEDAD','U') IS NULL
    THROW 51100, 'Falta 20261006_002_grupo_tercera_edad.sql.', 1;

IF COL_LENGTH('dbo.GTORDENESDEVOLUCIONES','ValorRecuperable') IS NULL
    ALTER TABLE dbo.GTORDENESDEVOLUCIONES ADD ValorRecuperable DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.GTORDENESDEVOLUCIONES','ValorServicioPropuesto') IS NULL
    ALTER TABLE dbo.GTORDENESDEVOLUCIONES ADD ValorServicioPropuesto DECIMAL(18,2) NULL;

IF OBJECT_ID('dbo.GTOrdenDevolucionGestion','U') IS NULL
BEGIN
    CREATE TABLE dbo.GTOrdenDevolucionGestion
    (
        OrdenId INT NOT NULL CONSTRAINT PK_GTOrdenDevolucionGestion PRIMARY KEY,
        Etapa VARCHAR(25) NOT NULL,
        Departamento VARCHAR(20) NOT NULL,
        Aceptacion VARCHAR(10) NULL,
        Observaciones NVARCHAR(2000) NULL,
        Evidencia NVARCHAR(500) NULL,
        ResponsableAnalisisId INT NULL,
        UsuarioActualiza INT NOT NULL,
        FechaActualizacion DATETIME NOT NULL CONSTRAINT DF_GTOrdenDevolucionGestion_Fecha DEFAULT(GETDATE()),
        CONSTRAINT FK_GTOrdenDevolucionGestion_Orden FOREIGN KEY(OrdenId) REFERENCES dbo.GTORDENESDEVOLUCIONES(Id),
        CONSTRAINT CK_GTOrdenDevolucionGestion_Etapa CHECK(Etapa IN
            ('EN_ANALISIS','PENDIENTE_ACEPTACION','RECHAZADA','ACEPTADA','EN_COBRANZA','ORDENES_ACEPTADAS','EN_SEGUIMIENTO','FINALIZADA')),
        CONSTRAINT CK_GTOrdenDevolucionGestion_Departamento CHECK(Departamento IN ('ANALISIS','COMERCIAL','SERVICIO_CLIENTE','COBRANZA')),
        CONSTRAINT CK_GTOrdenDevolucionGestion_Aceptacion CHECK(Aceptacion IN ('ACEPTADA','RECHAZADA'))
    );
    CREATE INDEX IX_GTOrdenDevolucionGestion_Bandeja ON dbo.GTOrdenDevolucionGestion(Departamento,Etapa,FechaActualizacion);
END;
IF OBJECT_ID('dbo.GTOrdenDevolucionHistorial','U') IS NULL
BEGIN
    CREATE TABLE dbo.GTOrdenDevolucionHistorial
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTOrdenDevolucionHistorial PRIMARY KEY,
        OrdenId INT NOT NULL,
        Etapa VARCHAR(25) NOT NULL,
        Departamento VARCHAR(20) NOT NULL,
        Aceptacion VARCHAR(10) NULL,
        ValorRecuperable DECIMAL(18,2) NULL,
        ValorServicioPropuesto DECIMAL(18,2) NULL,
        Observaciones NVARCHAR(2000) NULL,
        Evidencia NVARCHAR(500) NULL,
        UsuarioId INT NOT NULL,
        Fecha DATETIME NOT NULL CONSTRAINT DF_GTOrdenDevolucionHistorial_Fecha DEFAULT(GETDATE()),
        CONSTRAINT FK_GTOrdenDevolucionHistorial_Orden FOREIGN KEY(OrdenId) REFERENCES dbo.GTORDENESDEVOLUCIONES(Id)
    );
    CREATE INDEX IX_GTOrdenDevolucionHistorial_Orden ON dbo.GTOrdenDevolucionHistorial(OrdenId,Id DESC);
END;
-- El repositorio de trámites y Seguimiento existentes conservan sus estados.
-- La nueva etapa se almacena separadamente para no alterar sus demás servicios.
COMMIT TRANSACTION;
