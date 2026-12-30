/*
    ETAPA 3.43 — CONTROL DE LOTES Y REGISTRO DE PROPIEDAD DEL IMPORTADOR EXCEL 2027
    Script idempotente compatible con SQL Server (LOCAL, ENSAYO y CLOUD).
    NO almacenar contrasenas ni valores sensibles en estas tablas.
    NO altera tablas existentes ni Model1.edmx.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.MigracionExcelLote', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MigracionExcelLote
    (
        IdLote                  INT IDENTITY(1,1) NOT NULL,
        Sha256Archivo           CHAR(64)          NOT NULL,
        NombreArchivo           NVARCHAR(200)     NOT NULL,
        ServidorDestino         NVARCHAR(128)     NOT NULL,
        BaseDatosDestino        NVARCHAR(128)     NOT NULL,
        FechaUtc                DATETIME2(3)      NOT NULL CONSTRAINT DF_MigracionExcelLote_FechaUtc DEFAULT (SYSUTCDATETIME()),
        UsuarioId               INT               NOT NULL,
        EstadoLote              VARCHAR(30)       NOT NULL CONSTRAINT DF_MigracionExcelLote_Estado DEFAULT ('SIMULADO'),
        ClientesNuevos          INT               NOT NULL CONSTRAINT DF_MigracionExcelLote_CliNuevos DEFAULT (0),
        ClientesActualizados    INT               NOT NULL CONSTRAINT DF_MigracionExcelLote_CliAct DEFAULT (0),
        VentasInsertadas        INT               NOT NULL CONSTRAINT DF_MigracionExcelLote_VtaIns DEFAULT (0),
        DocumentosInsertados    INT               NOT NULL CONSTRAINT DF_MigracionExcelLote_DocIns DEFAULT (0),
        PagosInsertados         INT               NOT NULL CONSTRAINT DF_MigracionExcelLote_PagIns DEFAULT (0),
        CredencialesInsertadas  INT               NOT NULL CONSTRAINT DF_MigracionExcelLote_CredIns DEFAULT (0),
        RegistrosDepurados      INT               NOT NULL CONSTRAINT DF_MigracionExcelLote_Depurados DEFAULT (0),
        ConflictosOmitidos      INT               NOT NULL CONSTRAINT DF_MigracionExcelLote_Conflictos DEFAULT (0),
        VerificacionOk          BIT               NOT NULL CONSTRAINT DF_MigracionExcelLote_VerifOk DEFAULT (0),
        ResumenVerificacion     NVARCHAR(500)     NULL,
        CONSTRAINT PK_MigracionExcelLote PRIMARY KEY CLUSTERED (IdLote),
        CONSTRAINT CK_MigracionExcelLote_Estado CHECK (EstadoLote IN ('SIMULADO','CONFIRMADO','COMPLETADO','FALLIDO','VERIFICACION_OBSERVADA'))
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_MigracionExcelLote_DestinoFecha'
      AND object_id = OBJECT_ID(N'dbo.MigracionExcelLote')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_MigracionExcelLote_DestinoFecha
        ON dbo.MigracionExcelLote (BaseDatosDestino, FechaUtc DESC)
        INCLUDE (Sha256Archivo, EstadoLote, VerificacionOk);
END;
GO

IF OBJECT_ID(N'dbo.MigracionExcelRegistro', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MigracionExcelRegistro
    (
        IdRegistro              BIGINT IDENTITY(1,1) NOT NULL,
        IdLoteUltimo            INT                  NOT NULL,
        Entidad                 VARCHAR(40)          NOT NULL,
        ClaveNatural            NVARCHAR(150)        NOT NULL,
        IdRegistroCrm           INT                  NOT NULL,
        EstadoPropiedad         VARCHAR(30)          NOT NULL,
        FechaActualizacionUtc   DATETIME2(3)         NOT NULL CONSTRAINT DF_MigracionExcelRegistro_FechaUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_MigracionExcelRegistro PRIMARY KEY CLUSTERED (IdRegistro),
        CONSTRAINT FK_MigracionExcelRegistro_Lote FOREIGN KEY (IdLoteUltimo) REFERENCES dbo.MigracionExcelLote (IdLote),
        CONSTRAINT UQ_MigracionExcelRegistro_EntidadId UNIQUE (Entidad, IdRegistroCrm),
        CONSTRAINT CK_MigracionExcelRegistro_Entidad CHECK (Entidad IN ('CLIENTES','GTCLIENTESSERVICIOS','CobranzaDocumento','CobranzaPago','CLIENTEPASSWORD')),
        CONSTRAINT CK_MigracionExcelRegistro_Estado CHECK (EstadoPropiedad IN ('ACTIVO_FUENTE','AUSENTE_FUENTE','DEPURADO_LOGICO','CONFLICTO'))
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_MigracionExcelRegistro_EntidadClave'
      AND object_id = OBJECT_ID(N'dbo.MigracionExcelRegistro')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_MigracionExcelRegistro_EntidadClave
        ON dbo.MigracionExcelRegistro (Entidad, ClaveNatural)
        INCLUDE (IdRegistroCrm, EstadoPropiedad, IdLoteUltimo);
END;
GO
