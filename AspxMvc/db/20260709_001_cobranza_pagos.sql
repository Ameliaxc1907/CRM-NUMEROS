IF OBJECT_ID('dbo.CobranzaPago', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaPago
    (
        IdPago INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        IdDocumentoCartera INT NOT NULL,
        IdCliente INT NOT NULL,
        FechaPago DATETIME NOT NULL,
        MontoPagado DECIMAL(18,2) NOT NULL,
        MetodoPago NVARCHAR(40) NOT NULL,
        Referencia NVARCHAR(120) NULL,
        Observacion NVARCHAR(500) NULL,
        Estado NVARCHAR(30) NOT NULL CONSTRAINT DF_CobranzaPago_Estado DEFAULT ('REGISTRADO'),
        UsuarioRegistro INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_CobranzaPago_FechaRegistro DEFAULT (GETDATE())
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaPago_DocumentoFecha' AND object_id = OBJECT_ID('dbo.CobranzaPago'))
BEGIN
    CREATE INDEX IX_CobranzaPago_DocumentoFecha
        ON dbo.CobranzaPago (IdDocumentoCartera, FechaPago DESC, Estado);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaPago_ClienteFecha' AND object_id = OBJECT_ID('dbo.CobranzaPago'))
BEGIN
    CREATE INDEX IX_CobranzaPago_ClienteFecha
        ON dbo.CobranzaPago (IdCliente, FechaPago DESC);
END;
GO

IF OBJECT_ID('dbo.CobranzaComprobante', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaComprobante
    (
        IdComprobante INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        IdPago INT NOT NULL,
        NombreArchivo NVARCHAR(260) NOT NULL,
        RutaArchivo NVARCHAR(400) NOT NULL,
        TipoArchivo NVARCHAR(100) NULL,
        TamanoBytes BIGINT NULL,
        UsuarioCarga INT NULL,
        FechaCarga DATETIME NOT NULL CONSTRAINT DF_CobranzaComprobante_FechaCarga DEFAULT (GETDATE())
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaComprobante_Pago' AND object_id = OBJECT_ID('dbo.CobranzaComprobante'))
BEGIN
    CREATE INDEX IX_CobranzaComprobante_Pago
        ON dbo.CobranzaComprobante (IdPago, FechaCarga DESC);
END;
GO
