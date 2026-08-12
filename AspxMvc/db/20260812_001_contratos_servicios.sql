/* Ejecutar manualmente antes de publicar el flujo de contratos. */
IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'ContratoFirmado') IS NULL
BEGIN
    /* DEFAULT 1 conserva el comportamiento de ventas históricas; las nuevas se marcan en 0 desde la aplicación. */
    ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD ContratoFirmado BIT NOT NULL
        CONSTRAINT DF_GTCLIENTESSERVICIOS_ContratoFirmado DEFAULT (1);
END;
GO

IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'FechaContratoFirmado') IS NULL
    ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD FechaContratoFirmado DATETIME NULL;
GO

IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'ContratoArchivoRuta') IS NULL
    ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD ContratoArchivoRuta NVARCHAR(500) NULL;
GO

IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'ContratoArchivoNombre') IS NULL
    ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD ContratoArchivoNombre NVARCHAR(255) NULL;
GO

IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'FechaContratoCarga') IS NULL
    ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD FechaContratoCarga DATETIME NULL;
GO

IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'UsuarioContratoCarga') IS NULL
    ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD UsuarioContratoCarga INT NULL;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_GTCLIENTESSERVICIOS_ContratoFirmado'
      AND object_id = OBJECT_ID('dbo.GTCLIENTESSERVICIOS')
)
    CREATE INDEX IX_GTCLIENTESSERVICIOS_ContratoFirmado
        ON dbo.GTCLIENTESSERVICIOS (ContratoFirmado, idServicio, sec);
GO
