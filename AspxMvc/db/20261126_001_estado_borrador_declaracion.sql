IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'EstadoBorradorDeclaracion') IS NULL
    ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD EstadoBorradorDeclaracion varchar(32) NULL;
