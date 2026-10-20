-- =========================================================================================
-- Script: db/20261022_004_trigger_validar_duplicado_ordenes.sql
-- Propósito: Trigger AFTER INSERT, UPDATE en dbo.GTORDENESDEVOLUCIONES para garantizar
--            a nivel de motor la regla anti-duplicación D-8 por (ClienteId + idServicio + EjercicioFiscal),
--            restringido exclusivamente a servicios de devolución de renta (idServicio IN (68, 69)).
-- Dependencias: db/20260929_001_ventas_ordenes_devoluciones.sql, db/20261008_001_flujo_ordenes_devoluciones.sql
-- Idempotencia: Verificación con OBJECT_ID previa creación/alteración.
-- =========================================================================================
-- ADVERTENCIA: Este script NO debe ser ejecutado automáticamente por el asistente.
-- Debe ser ejecutado manualmente por el administrador de base de datos tras su aprobación.
-- =========================================================================================

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.TRG_GTORDENESDEVOLUCIONES_ValidarDuplicadoActivo', 'TR') IS NOT NULL
BEGIN
    DROP TRIGGER dbo.TRG_GTORDENESDEVOLUCIONES_ValidarDuplicadoActivo;
    PRINT 'Trigger previo TRG_GTORDENESDEVOLUCIONES_ValidarDuplicadoActivo eliminado.';
END;
GO

CREATE TRIGGER dbo.TRG_GTORDENESDEVOLUCIONES_ValidarDuplicadoActivo
ON dbo.GTORDENESDEVOLUCIONES
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Si no hay filas afectadas en inserted, salir
    IF NOT EXISTS (SELECT 1 FROM inserted)
        RETURN;

    -- Optimización: Salir si ninguna fila insertada/modificada corresponde a devolución de renta activa (idServicio IN 68, 69)
    IF NOT EXISTS (
        SELECT 1 
        FROM inserted i
        INNER JOIN dbo.GTCLIENTESSERVICIOS vi ON vi.sec = i.VentaId
        WHERE i.Estado IN ('PREANALISIS', 'PROCESAR')
          AND vi.idServicio IN (68, 69)
    )
        RETURN;

    -- 1. Verificación de duplicados intra-batch (múltiples filas en inserted con el mismo cliente, servicio de renta y año)
    IF EXISTS (
        SELECT vi.idCliente, vi.idServicio, ISNULL(NULLIF(vi.anio, ''), CAST(YEAR(i.FechaDesde) AS VARCHAR(10))) AS EjercicioFiscal
        FROM inserted i
        INNER JOIN dbo.GTCLIENTESSERVICIOS vi ON vi.sec = i.VentaId
        WHERE i.Estado IN ('PREANALISIS', 'PROCESAR')
          AND vi.idServicio IN (68, 69)
        GROUP BY vi.idCliente, vi.idServicio, ISNULL(NULLIF(vi.anio, ''), CAST(YEAR(i.FechaDesde) AS VARCHAR(10)))
        HAVING COUNT(*) > 1
    )
    BEGIN
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW 51301, 'Operación rechazada: El lote de inserción contiene múltiples órdenes activas de renta para el mismo cliente, servicio y ejercicio fiscal.', 1;
        RETURN;
    END;

    -- 2. Verificación cruzada contra órdenes activas ya existentes en la base de datos
    -- Se evalúan los estados activos reales tanto de GTORDENESDEVOLUCIONES como de GTOrdenDevolucionGestion,
    -- aplicando bloqueos pesimistas (UPDLOCK, HOLDLOCK) y restringiendo estrictamente a renta (idServicio IN (68, 69)).
    IF EXISTS (
        SELECT 1
        FROM inserted i
        INNER JOIN dbo.GTCLIENTESSERVICIOS vi ON vi.sec = i.VentaId
        INNER JOIN dbo.GTCLIENTESSERVICIOS vo WITH (UPDLOCK, HOLDLOCK) ON vo.idCliente = vi.idCliente AND vo.idServicio = vi.idServicio
        INNER JOIN dbo.GTORDENESDEVOLUCIONES o WITH (UPDLOCK, HOLDLOCK) ON o.VentaId = vo.sec
        LEFT JOIN dbo.GTOrdenDevolucionGestion g WITH (UPDLOCK, HOLDLOCK) ON g.OrdenId = o.Id
        WHERE i.Estado IN ('PREANALISIS', 'PROCESAR')
          AND vi.idServicio IN (68, 69)
          AND vo.idServicio IN (68, 69)
          AND o.Id <> i.Id -- Excluir la propia fila en caso de UPDATE
          AND ISNULL(NULLIF(vo.anio, ''), CAST(YEAR(o.FechaDesde) AS VARCHAR(10))) = ISNULL(NULLIF(vi.anio, ''), CAST(YEAR(i.FechaDesde) AS VARCHAR(10)))
          AND (
              o.Estado IN ('PREANALISIS', 'PROCESAR')
              OR g.Etapa IN ('EN_ANALISIS', 'PENDIENTE_ACEPTACION', 'ACEPTADA', 'ORDENES_ACEPTADAS', 'EN_SEGUIMIENTO', 'EN_COBRANZA')
          )
    )
    BEGIN
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW 51301, 'No se puede registrar o reactivar la orden de devolución de renta: Ya existe una orden en curso para este cliente, servicio y ejercicio fiscal.', 1;
        RETURN;
    END;
END;
GO

PRINT 'Trigger dbo.TRG_GTORDENESDEVOLUCIONES_ValidarDuplicadoActivo (Renta) creado exitosamente.';
GO

-- =========================================================================================
-- ROLLBACK (Para reversión manual en caso de ser necesario):
-- =========================================================================================
/*
IF OBJECT_ID('dbo.TRG_GTORDENESDEVOLUCIONES_ValidarDuplicadoActivo', 'TR') IS NOT NULL
    DROP TRIGGER dbo.TRG_GTORDENESDEVOLUCIONES_ValidarDuplicadoActivo;
*/
