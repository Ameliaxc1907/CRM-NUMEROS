IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'ConfiguracionServicio') IS NULL
    ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD ConfiguracionServicio nvarchar(max) NULL;
