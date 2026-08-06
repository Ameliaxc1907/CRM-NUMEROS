/* Ejecutar manualmente si Xperticia360Atencion ya fue creada. */
IF COL_LENGTH('dbo.Xperticia360Atencion', 'Estado') IS NULL
BEGIN
    ALTER TABLE dbo.Xperticia360Atencion
        ADD Estado NVARCHAR(30) NOT NULL
            CONSTRAINT DF_Xperticia360Atencion_Estado DEFAULT ('EN_SEGUIMIENTO');
END;
