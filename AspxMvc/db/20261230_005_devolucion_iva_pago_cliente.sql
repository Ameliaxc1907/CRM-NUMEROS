-- ============================================================================
-- PARAMETRIZACION NO DESTRUCTIVA: DEVOLUCION_IVA_PAGO_CLIENTE
-- Fecha: 2026-12-30
-- Estado: APROBADO PARA MODALIDAD NOTA DE CREDITO Y BANCO PICHINCHA (1006)
--
-- Cuentas aprobadas (PLAN_NUMEROS):
--   - DEBE  (PASIVO_CLIENTE): 2.1.3.1.4 Clientes (nota de credito)
--   - HABER (BANCO_1006):     1.1.1.3.1 Banco Pichincha (ENTIDADESBANCARIAS.codigo = 1006)
--
-- Banco Internacional (codigo = 1) permanece BLOQUEADO (sin cuenta en PLAN_NUMEROS).
-- NO modifica ninguna de las 6 operaciones existentes ni dbo.ENTIDADESBANCARIAS.
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @AprobadoPorContabilidad BIT = 1;
DECLARE @CuentaDebitoPasivo NVARCHAR(50) = N'2.1.3.1.4';
DECLARE @CuentaBancoPichincha1006 NVARCHAR(50) = N'1.1.1.3.1';

IF @AprobadoPorContabilidad <> 1
BEGIN
    PRINT 'AVISO: Script en modo plantilla segura (@AprobadoPorContabilidad = 0). No se realizaron cambios en CONTCONFIGASIENTOS.';
    RETURN;
END;

IF NULLIF(LTRIM(RTRIM(@CuentaDebitoPasivo)), N'') IS NULL
   OR NULLIF(LTRIM(RTRIM(@CuentaBancoPichincha1006)), N'') IS NULL
BEGIN
    RAISERROR('Debe completar las cuentas aprobadas de PLAN_NUMEROS antes de ejecutar.', 16, 1);
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    IF NOT EXISTS (SELECT 1 FROM dbo.CONTPLANCUENTAS WHERE codigo = @CuentaDebitoPasivo AND fuente = N'PLAN_NUMEROS' AND estado = 1)
        RAISERROR('La cuenta DEBE no existe o no está activa en PLAN_NUMEROS.', 16, 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.CONTPLANCUENTAS WHERE codigo = @CuentaBancoPichincha1006 AND fuente = N'PLAN_NUMEROS' AND estado = 1)
        RAISERROR('La cuenta HABER de Banco Pichincha (1006) no existe o no está activa en PLAN_NUMEROS.', 16, 1);

    MERGE dbo.CONTCONFIGASIENTOS AS TARGET
    USING (
        VALUES
            (N'DEVOLUCION_IVA_PAGO_CLIENTE', N'PASIVO_CLIENTE', N'Pago devolución IVA cliente (pasivo reconocido)', @CuentaDebitoPasivo, N'DEBE'),
            (N'DEVOLUCION_IVA_PAGO_CLIENTE', N'BANCO_1006',     N'Banco Pichincha Ahorros (pago devolución IVA)', @CuentaBancoPichincha1006, N'HABER')
    ) AS SOURCE (transaccion, rol, descripcion, codigoCuenta, naturaleza)
        ON TARGET.transaccion = SOURCE.transaccion AND TARGET.rol = SOURCE.rol
    WHEN MATCHED THEN
        UPDATE SET
            descripcion = SOURCE.descripcion,
            codigoCuenta = SOURCE.codigoCuenta,
            naturaleza = SOURCE.naturaleza,
            activo = 1,
            fechaModificacion = GETDATE()
    WHEN NOT MATCHED THEN
        INSERT (transaccion, rol, descripcion, codigoCuenta, naturaleza, activo, fechaModificacion)
        VALUES (SOURCE.transaccion, SOURCE.rol, SOURCE.descripcion, SOURCE.codigoCuenta, SOURCE.naturaleza, 1, GETDATE());

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
