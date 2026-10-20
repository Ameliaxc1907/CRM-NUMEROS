-- =========================================================================================
-- Script: db/20261022_002_ordenes_orden_origen.sql
-- Propósito: Adicionar la columna autorreferenciada OrdenOrigenId a dbo.GTORDENESDEVOLUCIONES
--            para permitir la trazabilidad de reliquidaciones y órdenes complementarias.
-- Dependencias: db/20260929_001_ventas_ordenes_devoluciones.sql
-- Idempotencia: Verificación con COL_LENGTH, OBJECT_ID y sys.indexes previa creación.
-- =========================================================================================
-- ADVERTENCIA: Este script NO debe ser ejecutado automáticamente por el asistente.
-- Debe ser ejecutado manualmente por el administrador de base de datos tras aprobación explícita.
-- =========================================================================================

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.GTORDENESDEVOLUCIONES', 'U') IS NULL
BEGIN
    THROW 51202, 'La tabla dbo.GTORDENESDEVOLUCIONES no existe en la base de datos.', 1;
END;

IF COL_LENGTH('dbo.GTORDENESDEVOLUCIONES', 'OrdenOrigenId') IS NULL
BEGIN
    ALTER TABLE dbo.GTORDENESDEVOLUCIONES
    ADD OrdenOrigenId INT NULL;

    PRINT 'Columna OrdenOrigenId agregada a dbo.GTORDENESDEVOLUCIONES.';
END
ELSE
BEGIN
    PRINT 'La columna OrdenOrigenId ya existe en dbo.GTORDENESDEVOLUCIONES.';
END;

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys 
    WHERE name = 'FK_GTORDENESDEVOLUCIONES_OrdenOrigen' 
      AND parent_object_id = OBJECT_ID('dbo.GTORDENESDEVOLUCIONES')
)
BEGIN
    ALTER TABLE dbo.GTORDENESDEVOLUCIONES
    ADD CONSTRAINT FK_GTORDENESDEVOLUCIONES_OrdenOrigen
    FOREIGN KEY (OrdenOrigenId) REFERENCES dbo.GTORDENESDEVOLUCIONES(Id);

    PRINT 'Foreign key FK_GTORDENESDEVOLUCIONES_OrdenOrigen creada exitosamente.';
END
ELSE
BEGIN
    PRINT 'La foreign key FK_GTORDENESDEVOLUCIONES_OrdenOrigen ya existe.';
END;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes 
    WHERE name = 'IX_GTORDENESDEVOLUCIONES_OrdenOrigenId' 
      AND object_id = OBJECT_ID('dbo.GTORDENESDEVOLUCIONES')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_GTORDENESDEVOLUCIONES_OrdenOrigenId
    ON dbo.GTORDENESDEVOLUCIONES (OrdenOrigenId)
    WHERE OrdenOrigenId IS NOT NULL;

    PRINT 'Índice no clusterizado IX_GTORDENESDEVOLUCIONES_OrdenOrigenId creado exitosamente.';
END
ELSE
BEGIN
    PRINT 'El índice IX_GTORDENESDEVOLUCIONES_OrdenOrigenId ya existe.';
END;

COMMIT TRANSACTION;

-- =========================================================================================
-- ROLLBACK (Para reversión manual en caso de ser necesario):
-- =========================================================================================
/*
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_GTORDENESDEVOLUCIONES_OrdenOrigenId' AND object_id = OBJECT_ID('dbo.GTORDENESDEVOLUCIONES'))
    DROP INDEX IX_GTORDENESDEVOLUCIONES_OrdenOrigenId ON dbo.GTORDENESDEVOLUCIONES;

IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_GTORDENESDEVOLUCIONES_OrdenOrigen' AND parent_object_id = OBJECT_ID('dbo.GTORDENESDEVOLUCIONES'))
    ALTER TABLE dbo.GTORDENESDEVOLUCIONES DROP CONSTRAINT FK_GTORDENESDEVOLUCIONES_OrdenOrigen;

IF COL_LENGTH('dbo.GTORDENESDEVOLUCIONES', 'OrdenOrigenId') IS NOT NULL
    ALTER TABLE dbo.GTORDENESDEVOLUCIONES DROP COLUMN OrdenOrigenId;
*/
