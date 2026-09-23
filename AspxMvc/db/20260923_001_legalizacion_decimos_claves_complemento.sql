IF COL_LENGTH('dbo.GTDECIMOSCABECERA', 'ClaveIessComplemento') IS NULL
BEGIN
    ALTER TABLE dbo.GTDECIMOSCABECERA
        ADD ClaveIessComplemento NVARCHAR(100) NULL,
            ClaveMrlComplemento NVARCHAR(100) NULL;
END;
GO
