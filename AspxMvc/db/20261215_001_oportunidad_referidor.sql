-- Agrega el nombre de quien refiere en oportunidades comerciales (no ejecutar automáticamente).
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.ComercialOportunidad', N'U') IS NOT NULL
       AND COL_LENGTH(N'dbo.ComercialOportunidad', N'NombreReferidor') IS NULL
        ALTER TABLE dbo.ComercialOportunidad ADD NombreReferidor NVARCHAR(200) NULL;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
