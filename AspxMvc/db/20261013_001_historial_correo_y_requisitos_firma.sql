SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.FirmaElectronicaRequisitosTipo','U') IS NULL
    CREATE TABLE dbo.FirmaElectronicaRequisitosTipo (
        VentaId int NOT NULL PRIMARY KEY,
        Tipo varchar(7) NOT NULL CHECK (Tipo IN ('NATURAL','EMPRESA')),
        FechaActualizacion datetime2 NOT NULL DEFAULT GETDATE()
    );

IF OBJECT_ID('dbo.ClienteCorreoHistorial','U') IS NULL
BEGIN
    CREATE TABLE dbo.ClienteCorreoHistorial (
        Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
        ClienteId int NOT NULL, VentaId int NULL, UsuarioId int NOT NULL,
        Cuenta nvarchar(254) NOT NULL, Tipo varchar(10) NOT NULL,
        Estado varchar(20) NOT NULL,
        MessageId nvarchar(998) NOT NULL, InReplyTo nvarchar(998) NULL,
        HashMensaje binary(32) NOT NULL,
        Remitente nvarchar(1000) NOT NULL, Destinatarios nvarchar(2000) NOT NULL,
        Copias nvarchar(2000) NULL, CopiasOcultas nvarchar(2000) NULL,
        Asunto nvarchar(500) NOT NULL, Mensaje nvarchar(max) NOT NULL,
        Adjuntos nvarchar(max) NULL, ContenidoMime varbinary(max) NOT NULL, Fecha datetime2 NOT NULL DEFAULT GETDATE(),
        CopiadoEnEnviados bit NOT NULL DEFAULT 0
    );
    CREATE UNIQUE INDEX UX_ClienteCorreoHistorial_Mensaje ON dbo.ClienteCorreoHistorial(HashMensaje);
    CREATE INDEX IX_ClienteCorreoHistorial_Cliente ON dbo.ClienteCorreoHistorial(ClienteId, Fecha DESC, Id DESC);
END;

IF OBJECT_ID('dbo.GTCrmConfiguracionSmtp','U') IS NOT NULL
    AND COL_LENGTH('dbo.GTCrmConfiguracionSmtp','CarpetaEnviados') IS NULL
    ALTER TABLE dbo.GTCrmConfiguracionSmtp ADD CarpetaEnviados nvarchar(255) NULL;

COMMIT;
