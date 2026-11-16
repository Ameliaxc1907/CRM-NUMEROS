-- Cliente 360 - Fase 11: preferencias de contacto del cliente y contactos especificos.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.CLIENTES', N'U') IS NULL
        OR OBJECT_ID(N'dbo.Usuario', N'U') IS NULL
    BEGIN
        THROW 51670, 'Faltan tablas base (CLIENTES o Usuario) para instalar preferencias.', 1;
    END;

    IF OBJECT_ID(N'dbo.Xperticia360Preferencia', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Xperticia360Preferencia
        (
            Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Xperticia360Preferencia PRIMARY KEY,
            ClienteId int NOT NULL,
            ContactoId int NULL,
            ContactoClave AS ISNULL(ContactoId, 0) PERSISTED,
            CanalPreferido varchar(20) NOT NULL,
            DiasAtencion nvarchar(120) NULL,
            FranjaHoraria nvarchar(120) NULL,
            Condiciones nvarchar(500) NULL,
            Procedencia nvarchar(120) NOT NULL,
            ConfirmadoPor nvarchar(150) NOT NULL,
            FechaConfirmacion datetime2(0) NOT NULL,
            Estado varchar(20) NOT NULL,
            MotivoCambio nvarchar(500) NULL,
            UsuarioRegistroId int NOT NULL,
            FechaRegistroUtc datetime2(3) NOT NULL CONSTRAINT DF_Xperticia360Preferencia_Fecha DEFAULT (SYSUTCDATETIME()),
            UsuarioCierreId int NULL,
            FechaCierreUtc datetime2(3) NULL,
            CONSTRAINT FK_Xperticia360Preferencia_Cliente FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES (codCliente),
            CONSTRAINT FK_Xperticia360Preferencia_UsuarioReg FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuario (usu_secuencial),
            CONSTRAINT CK_Xperticia360Preferencia_Ids CHECK (ClienteId > 0 AND (ContactoId IS NULL OR ContactoId > 0) AND UsuarioRegistroId > 0),
            CONSTRAINT CK_Xperticia360Preferencia_Canal CHECK (CanalPreferido IN ('WHATSAPP','LLAMADA','REUNION','CORREO','VISITA','OTRO')),
            CONSTRAINT CK_Xperticia360Preferencia_Estado CHECK (Estado IN ('VIGENTE','SUSTITUIDA','RETIRADA')),
            CONSTRAINT CK_Xperticia360Preferencia_Textos CHECK (LEN(LTRIM(RTRIM(Procedencia))) > 0 AND LEN(LTRIM(RTRIM(ConfirmadoPor))) > 0)
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Xperticia360Preferencia')
          AND name = N'UX_Xperticia360Preferencia_Vigente'
    )
    BEGIN
        CREATE UNIQUE NONCLUSTERED INDEX UX_Xperticia360Preferencia_Vigente
            ON dbo.Xperticia360Preferencia (ClienteId, ContactoClave)
            WHERE Estado = 'VIGENTE';
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
