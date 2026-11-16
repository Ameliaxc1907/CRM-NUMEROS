-- Cliente 360 - Fase 09: vinculacion entre interacciones y tareas reales de dbo.Tarea.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Xperticia360Interaccion', N'U') IS NULL
        OR OBJECT_ID(N'dbo.CLIENTES', N'U') IS NULL
        OR OBJECT_ID(N'dbo.Tarea', N'U') IS NULL
        OR OBJECT_ID(N'dbo.Usuario', N'U') IS NULL
    BEGIN
        THROW 51650, 'Faltan tablas base (Xperticia360Interaccion, CLIENTES, Tarea o Usuario) para instalar tareas vinculadas.', 1;
    END;

    IF OBJECT_ID(N'dbo.Xperticia360InteraccionTarea', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Xperticia360InteraccionTarea
        (
            Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Xperticia360InteraccionTarea PRIMARY KEY,
            AtencionId int NOT NULL,
            ClienteId int NOT NULL,
            VentaId int NULL,
            TareaId int NOT NULL,
            UsuarioId int NOT NULL,
            OperacionId uniqueidentifier NOT NULL,
            FechaVinculoUtc datetime2(3) NOT NULL CONSTRAINT DF_Xperticia360InteraccionTarea_Fecha DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT FK_Xperticia360InteraccionTarea_Interaccion FOREIGN KEY (AtencionId) REFERENCES dbo.Xperticia360Interaccion (AtencionId),
            CONSTRAINT FK_Xperticia360InteraccionTarea_Cliente FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES (codCliente),
            CONSTRAINT FK_Xperticia360InteraccionTarea_Tarea FOREIGN KEY (TareaId) REFERENCES dbo.Tarea (tar_secuencial),
            CONSTRAINT FK_Xperticia360InteraccionTarea_Usuario FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuario (usu_secuencial),
            CONSTRAINT CK_Xperticia360InteraccionTarea_Ids CHECK (AtencionId > 0 AND ClienteId > 0 AND (VentaId IS NULL OR VentaId > 0) AND TareaId > 0 AND UsuarioId > 0),
            CONSTRAINT UQ_Xperticia360InteraccionTarea UNIQUE (AtencionId, TareaId),
            CONSTRAINT UQ_Xperticia360InteraccionTarea_Operacion UNIQUE (OperacionId)
        );
    END;

    IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Xperticia360InteraccionTarea')
          AND name = N'IX_Xperticia360InteraccionTarea_Cliente_Tarea'
    )
    BEGIN
        CREATE NONCLUSTERED INDEX IX_Xperticia360InteraccionTarea_Cliente_Tarea
            ON dbo.Xperticia360InteraccionTarea (ClienteId, TareaId)
            INCLUDE (AtencionId, VentaId, FechaVinculoUtc);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
