-- ============================================================================
-- Script manual: Agregar columna FormaPago a dbo.FacturacionElectronicaFacturas
-- Permite persistir y transferir la forma de pago seleccionada en Comercial
-- hacia Servicio al Cliente -> Facturación Electrónica -> Gestionar Orden Efact.
-- NO modifica registros históricos ni elimina datos.
-- ============================================================================

-- 1. Validación previa
SELECT OBJECT_ID(N'dbo.FacturacionElectronicaFacturas', N'U') AS TablaId,
       COL_LENGTH(N'dbo.FacturacionElectronicaFacturas', N'FormaPago') AS LongitudFormaPagoActual;
GO

SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.FacturacionElectronicaFacturas', N'U') IS NULL
        THROW 52010, 'No existe la tabla dbo.FacturacionElectronicaFacturas.', 1;

    IF COL_LENGTH(N'dbo.FacturacionElectronicaFacturas', N'FormaPago') IS NULL
    BEGIN
        ALTER TABLE dbo.FacturacionElectronicaFacturas
            ADD FormaPago VARCHAR(20) NULL;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

-- 2. Verificación posterior
SELECT name, max_length, is_nullable
FROM sys.columns
WHERE object_id = OBJECT_ID(N'dbo.FacturacionElectronicaFacturas')
  AND name = N'FormaPago';
GO
