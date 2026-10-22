-- ====================================================================================================
-- Script: db/20261025_001_parametros_liquidacion.sql
-- Descripcin: Tabla de parmetros de configuracin para liquidacin de honorarios (D-2 / Fase 6).
-- Mdulo: Gestin Tributaria - Devolucin de Renta / Parámetros de Liquidacin
-- Idempotencia: Verificacin con OBJECT_ID y primary key nombrada.
-- ====================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTParametrosLiquidacion', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTParametrosLiquidacion (
            Clave VARCHAR(50) NOT NULL,
            Valor VARCHAR(250) NOT NULL,
            Descripcion VARCHAR(500) NULL,
            FechaModificacion DATETIME NOT NULL CONSTRAINT DF_GTParametrosLiq_FMod DEFAULT (GETDATE()),

            CONSTRAINT PK_GTParametrosLiquidacion PRIMARY KEY CLUSTERED (Clave)
        );

        -- Seed inicial de parmetros
        INSERT INTO dbo.GTParametrosLiquidacion (Clave, Valor, Descripcion, FechaModificacion)
        VALUES 
            ('PORCENTAJE_HONORARIO_DEFAULT', '15.00', 'Porcentaje sugerido por defecto para clculo de honorarios, editable en UI', GETDATE()),
            ('BASE_CALCULO_DEFAULT', 'CAPITAL', 'Base de clculo sugerida por defecto: CAPITAL, TOTAL_CON_INTERESES o NETO_SRI', GETDATE());
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/*
-- ====================================================================================================
-- ROLLBACK (COMENTADO - EJECUTAR sNICAMENTE PARA REVERTIR ESTE SCRIPT)
-- ====================================================================================================
IF OBJECT_ID('dbo.GTParametrosLiquidacion', 'U') IS NOT NULL
    DROP TABLE dbo.GTParametrosLiquidacion;
GO
*/
