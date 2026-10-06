-- Clasificación explícita exclusiva de Devolución IVA Tercera Edad.
-- Los clientes históricos no se clasifican en este script. Grupo 1 se registrará
-- únicamente cuando exista la lista oficial; las ventas nuevas registran Grupo 2.
IF OBJECT_ID(N'dbo.GTCLIENTEGRUPOTERCERAEDAD', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTCLIENTEGRUPOTERCERAEDAD
    (
        ClienteId INT NOT NULL,
        Grupo TINYINT NOT NULL,
        FechaAsignacion DATETIME NOT NULL CONSTRAINT DF_GTCLIENTEGRUPOTERCERAEDAD_Fecha DEFAULT (GETDATE()),
        AsignadoPor INT NULL,
        CONSTRAINT PK_GTCLIENTEGRUPOTERCERAEDAD PRIMARY KEY (ClienteId),
        CONSTRAINT FK_GTCLIENTEGRUPOTERCERAEDAD_Cliente FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES(codCliente),
        CONSTRAINT CK_GTCLIENTEGRUPOTERCERAEDAD_Grupo CHECK (Grupo IN (1, 2))
    );
END;

