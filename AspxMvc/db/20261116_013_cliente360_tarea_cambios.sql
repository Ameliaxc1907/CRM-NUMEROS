-- Cliente 360 - Fase 10: trazabilidad de cambios de Agenda sobre tareas vinculadas.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Xperticia360InteraccionTarea', N'U') IS NULL
        OR OBJECT_ID(N'dbo.Tarea', N'U') IS NULL
        OR OBJECT_ID(N'dbo.CLIENTES', N'U') IS NULL
        OR OBJECT_ID(N'dbo.Usuario', N'U') IS NULL
    BEGIN
        THROW 51660, 'Faltan tablas base para instalar el historial de cambios de tareas.', 1;
    END;

    IF OBJECT_ID(N'dbo.Xperticia360TareaCambio', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Xperticia360TareaCambio
        (
            Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Xperticia360TareaCambio PRIMARY KEY,
            TareaId int NOT NULL,
            ClienteId int NOT NULL,
            AtencionId int NOT NULL,
            ActorId int NOT NULL,
            FechaUtc datetime2(3) NOT NULL CONSTRAINT DF_Xperticia360TareaCambio_Fecha DEFAULT (SYSUTCDATETIME()),
            Accion varchar(30) NOT NULL,
            EstadoAnterior nvarchar(20) NULL,
            EstadoNuevo nvarchar(20) NULL,
            ResponsableAnteriorId int NULL,
            ResponsableNuevoId int NULL,
            VencimientoAnterior datetime NULL,
            VencimientoNuevo datetime NULL,
            Motivo nvarchar(500) NULL,
            CONSTRAINT FK_Xperticia360TareaCambio_Tarea FOREIGN KEY (TareaId) REFERENCES dbo.Tarea (tar_secuencial),
            CONSTRAINT FK_Xperticia360TareaCambio_Cliente FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES (codCliente),
            CONSTRAINT FK_Xperticia360TareaCambio_Usuario FOREIGN KEY (ActorId) REFERENCES dbo.Usuario (usu_secuencial),
            CONSTRAINT CK_Xperticia360TareaCambio_Ids CHECK (TareaId > 0 AND ClienteId > 0 AND AtencionId > 0 AND ActorId > 0)
        );
    END;

    IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Xperticia360TareaCambio')
          AND name = N'IX_Xperticia360TareaCambio_Cliente_Tarea'
    )
    BEGIN
        CREATE NONCLUSTERED INDEX IX_Xperticia360TareaCambio_Cliente_Tarea
            ON dbo.Xperticia360TareaCambio (ClienteId, TareaId, Id DESC);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
