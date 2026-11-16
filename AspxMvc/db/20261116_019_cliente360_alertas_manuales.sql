-- Cliente 360 - Fase 12: alertas manuales y su historial de atencion, resolucion y reapertura.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.CLIENTES', N'U') IS NULL
        OR OBJECT_ID(N'dbo.Usuario', N'U') IS NULL
    BEGIN
        THROW 51680, 'Faltan tablas base (CLIENTES o Usuario) para instalar alertas manuales.', 1;
    END;

    IF OBJECT_ID(N'dbo.Xperticia360AlertaManual', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Xperticia360AlertaManual
        (
            Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Xperticia360AlertaManual PRIMARY KEY,
            ClienteId int NOT NULL,
            AtencionId int NULL,
            VentaId int NULL,
            Titulo nvarchar(120) NOT NULL,
            Motivo nvarchar(1000) NOT NULL,
            Prioridad varchar(15) NOT NULL,
            ResponsableId int NOT NULL,
            FechaObjetivo date NULL,
            Estado varchar(20) NOT NULL,
            ExplicacionResolucion nvarchar(1000) NULL,
            UsuarioRegistroId int NOT NULL,
            FechaRegistroUtc datetime2(3) NOT NULL CONSTRAINT DF_Xperticia360AlertaManual_Fecha DEFAULT (SYSUTCDATETIME()),
            UsuarioUltimoCambioId int NULL,
            FechaUltimoCambioUtc datetime2(3) NULL,
            CONSTRAINT FK_Xperticia360AlertaManual_Cliente FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES (codCliente),
            CONSTRAINT FK_Xperticia360AlertaManual_Resp FOREIGN KEY (ResponsableId) REFERENCES dbo.Usuario (usu_secuencial),
            CONSTRAINT FK_Xperticia360AlertaManual_UsuarioReg FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuario (usu_secuencial),
            CONSTRAINT CK_Xperticia360AlertaManual_Ids CHECK (ClienteId > 0 AND (AtencionId IS NULL OR AtencionId > 0) AND (VentaId IS NULL OR VentaId > 0) AND ResponsableId > 0 AND UsuarioRegistroId > 0),
            CONSTRAINT CK_Xperticia360AlertaManual_Prioridad CHECK (Prioridad IN ('ALTA','MEDIA','BAJA')),
            CONSTRAINT CK_Xperticia360AlertaManual_Estado CHECK (Estado IN ('ABIERTA','ATENDIDA','RESUELTA')),
            CONSTRAINT CK_Xperticia360AlertaManual_Textos CHECK (LEN(LTRIM(RTRIM(Titulo))) > 0 AND LEN(LTRIM(RTRIM(Motivo))) > 0)
        );
    END;

    IF OBJECT_ID(N'dbo.Xperticia360AlertaManualCambio', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Xperticia360AlertaManualCambio
        (
            Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Xperticia360AlertaManualCambio PRIMARY KEY,
            AlertaId int NOT NULL,
            ActorId int NOT NULL,
            FechaUtc datetime2(3) NOT NULL CONSTRAINT DF_Xperticia360AlertaManualCambio_Fecha DEFAULT (SYSUTCDATETIME()),
            Accion varchar(20) NOT NULL,
            EstadoAnterior varchar(20) NULL,
            EstadoNuevo varchar(20) NOT NULL,
            Detalle nvarchar(1000) NULL,
            CONSTRAINT FK_Xperticia360AlertaManualCambio_Alerta FOREIGN KEY (AlertaId) REFERENCES dbo.Xperticia360AlertaManual (Id),
            CONSTRAINT FK_Xperticia360AlertaManualCambio_Actor FOREIGN KEY (ActorId) REFERENCES dbo.Usuario (usu_secuencial),
            CONSTRAINT CK_Xperticia360AlertaManualCambio_Accion CHECK (Accion IN ('ALTA','ATENCION','RESOLUCION','REAPERTURA'))
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Xperticia360AlertaManual')
          AND name = N'IX_Xperticia360AlertaManual_Cliente_Estado'
    )
    BEGIN
        CREATE NONCLUSTERED INDEX IX_Xperticia360AlertaManual_Cliente_Estado
            ON dbo.Xperticia360AlertaManual (ClienteId, Estado, Id DESC);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
