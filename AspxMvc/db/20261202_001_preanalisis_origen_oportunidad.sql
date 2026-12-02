-- Aplicar antes de desplegar el código de preanálisis por oportunidad.
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.PreanalisisIvaProspecto', N'OportunidadId') IS NULL
        ALTER TABLE dbo.PreanalisisIvaProspecto ADD OportunidadId int NULL;

    IF COL_LENGTH(N'dbo.PreanalisisIvaProspecto', N'ServicioPrincipalId') IS NULL
        ALTER TABLE dbo.PreanalisisIvaProspecto ADD ServicioPrincipalId int NULL;

    IF OBJECT_ID(N'dbo.UQ_PreanalisisIvaProspecto_ProspectoVendedor', N'UQ') IS NOT NULL
        ALTER TABLE dbo.PreanalisisIvaProspecto DROP CONSTRAINT UQ_PreanalisisIvaProspecto_ProspectoVendedor;

    IF OBJECT_ID(N'dbo.UQ_PreanalisisIvaProspecto_ProspectoVendedorOportunidad', N'UQ') IS NULL
        EXEC(N'ALTER TABLE dbo.PreanalisisIvaProspecto ADD CONSTRAINT UQ_PreanalisisIvaProspecto_ProspectoVendedorOportunidad
            UNIQUE (EsClientePotencial, ProspectoId, VendedorId, OportunidadId)');

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
