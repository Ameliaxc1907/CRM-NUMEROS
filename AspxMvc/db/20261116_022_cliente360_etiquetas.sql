-- Cliente 360 - Fase 14: catalogo controlado de etiquetas y asignacion a interacciones.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Xperticia360Interaccion', N'U') IS NULL
        OR OBJECT_ID(N'dbo.CLIENTES', N'U') IS NULL
        OR OBJECT_ID(N'dbo.Usuario', N'U') IS NULL
    BEGIN
        THROW 51690, 'Faltan tablas base para instalar etiquetas.', 1;
    END;

    IF OBJECT_ID(N'dbo.Xperticia360Etiqueta', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Xperticia360Etiqueta
        (
            Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Xperticia360Etiqueta PRIMARY KEY,
            Codigo varchar(40) NOT NULL CONSTRAINT UQ_Xperticia360Etiqueta_Codigo UNIQUE,
            Nombre nvarchar(80) NOT NULL,
            Activo bit NOT NULL CONSTRAINT DF_Xperticia360Etiqueta_Activo DEFAULT (1),
            FechaCreacionUtc datetime2(3) NOT NULL CONSTRAINT DF_Xperticia360Etiqueta_Fecha DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT CK_Xperticia360Etiqueta_Textos CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0 AND LEN(LTRIM(RTRIM(Nombre))) > 0)
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Etiqueta)
    BEGIN
        INSERT INTO dbo.Xperticia360Etiqueta (Codigo, Nombre) VALUES
            ('URGENTE', N'Urgente'),
            ('VIP', N'Cliente prioritario'),
            ('PENDIENTE_CLIENTE', N'Pendiente del cliente'),
            ('ESCALADO', N'Escalado'),
            ('DOC_INCOMPLETA', N'Documentación incompleta'),
            ('ACUERDO_PAGO', N'Acuerdo de pago');
    END;

    IF OBJECT_ID(N'dbo.Xperticia360InteraccionEtiqueta', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Xperticia360InteraccionEtiqueta
        (
            Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Xperticia360InteraccionEtiqueta PRIMARY KEY,
            AtencionId int NOT NULL,
            ClienteId int NOT NULL,
            EtiquetaId int NOT NULL,
            UsuarioId int NOT NULL,
            FechaUtc datetime2(3) NOT NULL CONSTRAINT DF_Xperticia360InteraccionEtiqueta_Fecha DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT FK_Xperticia360InteraccionEtiqueta_Interaccion FOREIGN KEY (AtencionId) REFERENCES dbo.Xperticia360Interaccion (AtencionId),
            CONSTRAINT FK_Xperticia360InteraccionEtiqueta_Cliente FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES (codCliente),
            CONSTRAINT FK_Xperticia360InteraccionEtiqueta_Etiqueta FOREIGN KEY (EtiquetaId) REFERENCES dbo.Xperticia360Etiqueta (Id),
            CONSTRAINT FK_Xperticia360InteraccionEtiqueta_Usuario FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuario (usu_secuencial),
            CONSTRAINT UQ_Xperticia360InteraccionEtiqueta UNIQUE (AtencionId, EtiquetaId)
        );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
