-- Cliente 360 - Fase 07: relacion N:M entre interacciones y documentos existentes o nuevos.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Xperticia360Interaccion', N'U') IS NULL
        OR OBJECT_ID(N'dbo.CLIENTES', N'U') IS NULL
        OR OBJECT_ID(N'dbo.Usuario', N'U') IS NULL
    BEGIN
        THROW 51640, 'Faltan tablas base (Xperticia360Interaccion, CLIENTES o Usuario) para instalar documentos vinculados.', 1;
    END;

    IF OBJECT_ID(N'dbo.Xperticia360InteraccionDocumento', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Xperticia360InteraccionDocumento
        (
            Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Xperticia360InteraccionDocumento PRIMARY KEY,
            AtencionId int NOT NULL,
            ClienteId int NOT NULL,
            Origen varchar(30) NOT NULL,
            DocumentoId bigint NOT NULL,
            UsuarioId int NOT NULL,
            FechaVinculoUtc datetime2(3) NOT NULL CONSTRAINT DF_Xperticia360InteraccionDocumento_Fecha DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT FK_Xperticia360InteraccionDocumento_Interaccion FOREIGN KEY (AtencionId) REFERENCES dbo.Xperticia360Interaccion (AtencionId),
            CONSTRAINT FK_Xperticia360InteraccionDocumento_Cliente FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES (codCliente),
            CONSTRAINT FK_Xperticia360InteraccionDocumento_Usuario FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuario (usu_secuencial),
            CONSTRAINT CK_Xperticia360InteraccionDocumento_Ids CHECK (AtencionId > 0 AND ClienteId > 0 AND DocumentoId > 0 AND UsuarioId > 0 AND LEN(LTRIM(RTRIM(Origen))) > 0),
            CONSTRAINT UQ_Xperticia360InteraccionDocumento UNIQUE (AtencionId, Origen, DocumentoId)
        );
    END;

    IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Xperticia360InteraccionDocumento')
          AND name = N'IX_Xperticia360InteraccionDocumento_Cliente_Doc'
    )
    BEGIN
        CREATE NONCLUSTERED INDEX IX_Xperticia360InteraccionDocumento_Cliente_Doc
            ON dbo.Xperticia360InteraccionDocumento (ClienteId, Origen, DocumentoId)
            INCLUDE (AtencionId, FechaVinculoUtc);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
