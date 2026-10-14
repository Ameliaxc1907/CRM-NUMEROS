SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.VentasDevueltasHistorial','U') IS NULL
    THROW 50001, 'Aplique primero la migración del historial de devoluciones.', 1;

IF EXISTS(SELECT 1 FROM sys.check_constraints
    WHERE parent_object_id=OBJECT_ID('dbo.VentasDevueltasHistorial') AND name='CK_VentasDevueltasHistorial_Movimiento')
    ALTER TABLE dbo.VentasDevueltasHistorial DROP CONSTRAINT CK_VentasDevueltasHistorial_Movimiento;

ALTER TABLE dbo.VentasDevueltasHistorial WITH CHECK ADD CONSTRAINT CK_VentasDevueltasHistorial_Movimiento
    CHECK (Movimiento IN ('DEVOLUCION','RETORNO','FINALIZAR','REABRIR'));

COMMIT;
