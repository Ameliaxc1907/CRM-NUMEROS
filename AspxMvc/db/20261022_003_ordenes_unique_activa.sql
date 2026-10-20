-- =========================================================================================
-- Script: db/20261022_003_ordenes_unique_activa.sql
-- Propósito: Diagnóstico de duplicados históricos y propuesta de índice único filtrado
--            anti-duplicación (D-8) por (ClienteId + idServicio + EjercicioFiscal).
-- Dependencias: db/20260929_001_ventas_ordenes_devoluciones.sql
-- =========================================================================================
-- ADVERTENCIA CRÍTICA:
-- 1. Este script NO debe ejecutarse automáticamente.
-- 2. En el esquema real, GTORDENESDEVOLUCIONES se vincula 1-a-1 mediante VentaId a
--    dbo.GTCLIENTESSERVICIOS(sec), donde residen idCliente, idServicio y anio.
--    Un índice en SQL Server sobre GTORDENESDEVOLUCIONES requiere que las columnas pertenezcan
--    a la tabla base o se use una vista indexada con SCHEMABINDING.
-- 3. Antes de crear cualquier índice, se debe ejecutar la consulta de diagnóstico (Paso 1).
--    Si existen registros duplicados históricos, la creación del índice fallará.
-- =========================================================================================

-- -----------------------------------------------------------------------------------------
-- PASO 1: CONSULTA DE SOLO LECTURA PARA AUDITAR DUPLICADOS HISTÓRICOS (EJECUTAR PRIMERO)
-- -----------------------------------------------------------------------------------------
/*
SELECT 
    V.idCliente AS ClienteId,
    C.nombreRazonSocial,
    V.idServicio,
    S.descripcion AS Servicio,
    ISNULL(NULLIF(V.anio, ''), CAST(YEAR(O.FechaDesde) AS VARCHAR(10))) AS EjercicioFiscal,
    COUNT(*) AS ConteoDuplicados,
    MIN(O.Id) AS MinOrdenId,
    MAX(O.Id) AS MaxOrdenId,
    STRING_AGG(CAST(O.Id AS VARCHAR(20)) + ' [' + ISNULL(G.Etapa, O.Estado) + ']', ', ') AS OrdenesEnConflicto
FROM dbo.GTORDENESDEVOLUCIONES O
INNER JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = O.VentaId
INNER JOIN dbo.CLIENTES C ON C.codCliente = V.idCliente
INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = V.idServicio
LEFT JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId = O.Id
WHERE ISNULL(G.Etapa, O.Estado) IN (
    'DOCUMENTACION_PENDIENTE', 'EN_ANALISIS', 'EN_TRAMITE', 'EN_COBRANZA',
    'PREANALISIS', 'PROCESAR', 'PENDIENTE_ACEPTACION', 'ACEPTADA', 'ORDENES_ACEPTADAS', 'EN_SEGUIMIENTO'
)
GROUP BY 
    V.idCliente,
    C.nombreRazonSocial,
    V.idServicio,
    S.descripcion,
    ISNULL(NULLIF(V.anio, ''), CAST(YEAR(O.FechaDesde) AS VARCHAR(10)))
HAVING COUNT(*) > 1;
*/

-- -----------------------------------------------------------------------------------------
-- PASO 2: CREACIÓN DE ÍNDICE ÚNICO MEDIANTE VISTA INDEXADA (SCHEMABINDING)
-- (Solo ejecutar si el Paso 1 retorna 0 duplicados y previa decisión del administrador)
-- -----------------------------------------------------------------------------------------
/*
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.V_GTORDENESDEVOLUCIONES_ACTIVAS', 'V') IS NOT NULL
    DROP VIEW dbo.V_GTORDENESDEVOLUCIONES_ACTIVAS;
GO

CREATE VIEW dbo.V_GTORDENESDEVOLUCIONES_ACTIVAS
WITH SCHEMABINDING
AS
SELECT 
    O.Id AS OrdenId,
    V.idCliente,
    V.idServicio,
    V.anio AS EjercicioFiscal,
    O.Estado
FROM dbo.GTORDENESDEVOLUCIONES O
INNER JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = O.VentaId
WHERE O.Estado IN ('PREANALISIS', 'PROCESAR');
GO

CREATE UNIQUE CLUSTERED INDEX UX_GTORDENES_Cliente_Servicio_Ejercicio_Activa
ON dbo.V_GTORDENESDEVOLUCIONES_ACTIVAS (idCliente, idServicio, EjercicioFiscal);
GO

COMMIT TRANSACTION;
*/

-- =========================================================================================
-- ROLLBACK (Para reversión manual en caso de ser necesario):
-- =========================================================================================
/*
IF OBJECT_ID('dbo.V_GTORDENESDEVOLUCIONES_ACTIVAS', 'V') IS NOT NULL
    DROP VIEW dbo.V_GTORDENESDEVOLUCIONES_ACTIVAS;
*/
