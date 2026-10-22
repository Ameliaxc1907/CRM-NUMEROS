-- ====================================================================================================
-- Script: db/20261023_001_expediente_comprobante_sri.sql
-- Descripcin: Ampliacin de CHECK constraint en dbo.GTExpedienteDevolucionDocumento para admitir
--              el comprobante de presentacin al SRI ('COMPROBANTE_SRI') en la Fase 4.
-- Mdulo: Gestin Tributaria - Devolucin de Renta / Registro de Trmite SRI
-- Dependencias: dbo.GTExpedienteDevolucionDocumento
-- Idempotencia: Verificacin de constraints y existencia antes de modificacin.
-- ====================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTExpedienteDevolucionDocumento', 'U') IS NOT NULL
    BEGIN
        -- Eliminar constraint previo si existe
        IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_GTExpediente_TipoDoc' AND parent_object_id = OBJECT_ID('dbo.GTExpedienteDevolucionDocumento'))
        BEGIN
            ALTER TABLE dbo.GTExpedienteDevolucionDocumento
            DROP CONSTRAINT CK_GTExpediente_TipoDoc;
        END;

        -- Crear constraint actualizado con 'COMPROBANTE_SRI'
        ALTER TABLE dbo.GTExpedienteDevolucionDocumento
        ADD CONSTRAINT CK_GTExpediente_TipoDoc CHECK (
            TipoDocumento IN ('F701', 'CARTA_AUTORIZACION', 'CEDULA_PAPELETA', 'CERT_BANCARIA', 'ANEXO_SUSTENTO', 'COMPROBANTE_SRI')
        );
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
IF OBJECT_ID('dbo.GTExpedienteDevolucionDocumento', 'U') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_GTExpediente_TipoDoc' AND parent_object_id = OBJECT_ID('dbo.GTExpedienteDevolucionDocumento'))
    BEGIN
        ALTER TABLE dbo.GTExpedienteDevolucionDocumento
        DROP CONSTRAINT CK_GTExpediente_TipoDoc;
        
        ALTER TABLE dbo.GTExpedienteDevolucionDocumento
        ADD CONSTRAINT CK_GTExpediente_TipoDoc CHECK (
            TipoDocumento IN ('F701', 'CARTA_AUTORIZACION', 'CEDULA_PAPELETA', 'CERT_BANCARIA', 'ANEXO_SUSTENTO')
        );
    END;
END;
GO
*/
