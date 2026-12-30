-- ============================================================================
-- AUDITORÍA DE DUPLICADOS DE SERIES Y RENOVACIONES (SOLO LECTURA)
-- Archivo: db/20261230_005_auditoria_duplicados_series.sql
-- NO modifica datos ni ejecuta UPDATE/DELETE/INSERT.
-- ============================================================================

SET NOCOUNT ON;

-- 1. Resumen global de relaciones
SELECT
    (SELECT COUNT(*) FROM (SELECT ClienteId FROM dbo.SC_RenovacionSerie GROUP BY ClienteId HAVING COUNT(*) > 1) X) AS ClientesConVariasSeries,
    (SELECT COUNT(*) FROM (SELECT ClienteId, ServicioId FROM dbo.SC_RenovacionSerie GROUP BY ClienteId, ServicioId HAVING COUNT(*) > 1) X) AS ClientesMismoServicioVariasSeries,
    (SELECT COUNT(*) FROM (SELECT V.proceso FROM dbo.SC_RenovacionSerie E JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = E.VentaOriginalId GROUP BY V.proceso HAVING COUNT(DISTINCT E.ServicioId) > 1) X) AS ProcesosConVariosServicios,
    (SELECT COUNT(*) FROM (SELECT VentaOriginalId FROM dbo.SC_RenovacionSerie GROUP BY VentaOriginalId HAVING COUNT(*) > 1) X) AS VentasConVariasSeries,
    (SELECT COUNT(*) FROM (SELECT SerieId, Periodo FROM dbo.SC_Renovacion GROUP BY SerieId, Periodo HAVING COUNT(*) > 1) X) AS DuplicadosSeriePeriodo,
    (SELECT COUNT(*) FROM dbo.SC_RenovacionSerie E INNER JOIN dbo.SC_Renovacion R ON R.VentaNuevaId = E.VentaOriginalId) AS SeriesOriginadasEnRenovacion;

-- 2. Posibles duplicados: mismo (ClienteId, ServicioId, FechaInicio, Periodicidad) con distinta VentaOriginalId
SELECT
    E.ClienteId,
    C.nombreRazonSocial AS Cliente,
    E.ServicioId,
    S.descripcion AS Servicio,
    E.FechaInicio,
    E.Periodicidad,
    COUNT(*) AS CantidadSeries,
    STRING_AGG(CONVERT(varchar(20), E.Id), ',') AS SerieIds,
    STRING_AGG(CONVERT(varchar(20), E.VentaOriginalId), ',') AS VentasOriginales,
    STRING_AGG(ISNULL(V.proceso, ''), ',') AS Procesos
FROM dbo.SC_RenovacionSerie E
INNER JOIN dbo.CLIENTES C ON C.codCliente = E.ClienteId
INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = E.ServicioId
INNER JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = E.VentaOriginalId
GROUP BY E.ClienteId, C.nombreRazonSocial, E.ServicioId, S.descripcion, E.FechaInicio, E.Periodicidad
HAVING COUNT(*) > 1
ORDER BY CantidadSeries DESC, C.nombreRazonSocial;

-- 3. Casos prioritarios: mismo Cliente, Servicio, FechaInicio y mismo texto de Proceso
SELECT
    V.proceso,
    E.ClienteId,
    C.nombreRazonSocial AS Cliente,
    E.ServicioId,
    S.descripcion AS Servicio,
    E.FechaInicio,
    COUNT(*) AS CantidadSeries,
    STRING_AGG(CONVERT(varchar(20), E.Id), ',') AS SerieIds,
    STRING_AGG(CONVERT(varchar(20), E.VentaOriginalId), ',') AS VentasOriginales
FROM dbo.SC_RenovacionSerie E
INNER JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = E.VentaOriginalId
INNER JOIN dbo.CLIENTES C ON C.codCliente = E.ClienteId
INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = E.ServicioId
WHERE NULLIF(LTRIM(RTRIM(ISNULL(V.proceso, ''))), '') IS NOT NULL
GROUP BY V.proceso, E.ClienteId, C.nombreRazonSocial, E.ServicioId, S.descripcion, E.FechaInicio
HAVING COUNT(*) > 1
ORDER BY V.proceso;

-- 4. Detalle específico del caso AGUIRRE / Proceso 19510
SELECT
    R.Id AS RenovacionId,
    R.SerieId,
    E.VentaOriginalId,
    V.proceso,
    E.ClienteId,
    C.nombreRazonSocial AS Cliente,
    E.ServicioId,
    S.descripcion AS Servicio,
    E.FechaInicio,
    E.Periodicidad,
    R.Periodo,
    R.Estado,
    R.Aceptada,
    R.VentaNuevaId,
    CASE WHEN NULLIF(R.Borrador, '') IS NULL THEN 0 ELSE 1 END AS TieneBorrador
FROM dbo.SC_Renovacion R
INNER JOIN dbo.SC_RenovacionSerie E ON E.Id = R.SerieId
INNER JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = E.VentaOriginalId
INNER JOIN dbo.CLIENTES C ON C.codCliente = E.ClienteId
INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = E.ServicioId
WHERE V.proceso = '19510'
ORDER BY R.Periodo, R.Id;
GO
