-- =========================================================================================
-- Script: db/20261022_001_ordenes_valor_saldo_favor_estimado.sql
-- Propósito: Adicionar la columna ValorSaldoFavorEstimado a dbo.GTORDENESDEVOLUCIONES
-- Dependencias: db/20260929_001_ventas_ordenes_devoluciones.sql
-- Idempotencia: Verificación con COL_LENGTH previa a ALTER TABLE
-- =========================================================================================
-- ADVERTENCIA: Este script NO debe ser ejecutado automáticamente por el asistente.
-- Debe ser ejecutado manualmente por el administrador de base de datos tras aprobación explícita.
-- =========================================================================================

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.GTORDENESDEVOLUCIONES', 'U') IS NULL
BEGIN
    THROW 51201, 'La tabla dbo.GTORDENESDEVOLUCIONES no existe en la base de datos.', 1;
END;

IF COL_LENGTH('dbo.GTORDENESDEVOLUCIONES', 'ValorSaldoFavorEstimado') IS NULL
BEGIN
    ALTER TABLE dbo.GTORDENESDEVOLUCIONES
    ADD ValorSaldoFavorEstimado DECIMAL(18,2) NULL;

    PRINT 'Columna ValorSaldoFavorEstimado creada exitosamente en dbo.GTORDENESDEVOLUCIONES.';
END
ELSE
BEGIN
    PRINT 'La columna ValorSaldoFavorEstimado ya existe en dbo.GTORDENESDEVOLUCIONES. No se realizaron cambios.';
END;

COMMIT TRANSACTION;

-- =========================================================================================
-- ROLLBACK (Para reversión manual en caso de ser necesario):
-- =========================================================================================
/*
IF COL_LENGTH('dbo.GTORDENESDEVOLUCIONES', 'ValorSaldoFavorEstimado') IS NOT NULL
BEGIN
    ALTER TABLE dbo.GTORDENESDEVOLUCIONES DROP COLUMN ValorSaldoFavorEstimado;
    PRINT 'Columna ValorSaldoFavorEstimado eliminada.';
END;
*/
