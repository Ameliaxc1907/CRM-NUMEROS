-- ============================================================================
-- AUDITORÍA DE IMPACTO — REGISTROS HISTÓRICOS DE RENOVACIONES (SOLO LECTURA)
-- Archivo: db/20261230_003_auditoria_impacto_renovaciones_historicas.sql
--
-- ESTRICTAMENTE DIAGNÓSTICO:
--   - NO contiene UPDATE, DELETE, INSERT, MERGE, ALTER, DROP ni EXEC.
--   - NO modifica dbo.SC_Renovacion, SC_RenovacionSerie, SC_RenovacionHistorial,
--     SC_RenovacionSeleccion ni dbo.SC_RenovacionControl.
--   - Diseñado para auditar en detalle los registros con Periodo < @MesActual
--     (por defecto 2026-12-01) antes de autorizar cualquier acción.
-- ============================================================================

SET NOCOUNT ON;

DECLARE @MesActual date = '2026-12-01'; -- Referencia fija de la auditoría (diciembre 2026)

-- ----------------------------------------------------------------------------
-- 1. Estado actual del control de sincronización y conteos globales
-- ----------------------------------------------------------------------------
SELECT Id, UltimoMes, @MesActual AS MesReferencia
FROM dbo.SC_RenovacionControl;

SELECT
    R.Estado,
    CASE
        WHEN R.Periodo < @MesActual THEN 'ANTERIOR_2026_12'
        WHEN R.Periodo = @MesActual THEN 'MES_2026_12'
        ELSE 'FUTURO'
    END AS RangoPeriodo,
    COUNT(*) AS Cantidad
FROM dbo.SC_Renovacion R
GROUP BY
    R.Estado,
    CASE
        WHEN R.Periodo < @MesActual THEN 'ANTERIOR_2026_12'
        WHEN R.Periodo = @MesActual THEN 'MES_2026_12'
        ELSE 'FUTURO'
    END
ORDER BY R.Estado, RangoPeriodo;

-- ----------------------------------------------------------------------------
-- 2. Auditoría individual por condición sobre PENDIENTE anteriores a 12/2026
--    (Permite detectar solapamientos; una fila puede cumplir varias condiciones)
--    Se calculan primero las banderas en CTE para evitar subconsultas en SUM().
-- ----------------------------------------------------------------------------
;WITH PendientesEvaluados AS (
    SELECT
        CASE WHEN NULLIF(R.Borrador, '') IS NOT NULL THEN 1 ELSE 0 END AS TieneBorrador,
        CASE WHEN R.Aceptada = 1 THEN 1 ELSE 0 END AS TieneAceptacion,
        CASE WHEN R.ConfirmadoPor IS NOT NULL OR R.FechaConfirmacion IS NOT NULL THEN 1 ELSE 0 END AS TieneConfirmacion,
        CASE WHEN R.RevisadoPor IS NOT NULL OR R.FechaRevision IS NOT NULL THEN 1 ELSE 0 END AS TieneRevision,
        CASE WHEN R.VentaNuevaId IS NOT NULL THEN 1 ELSE 0 END AS TieneVentaVinculada,
        CASE WHEN EXISTS (
            SELECT 1 FROM dbo.SC_RenovacionHistorial H WHERE H.RenovacionId = R.Id
        ) THEN 1 ELSE 0 END AS TieneHistorial,
        CASE WHEN EXISTS (
            SELECT 1 FROM dbo.SC_RenovacionSeleccion X WHERE X.RenovacionId = R.Id
        ) THEN 1 ELSE 0 END AS TieneRegistroSeleccion,
        CASE WHEN EXISTS (
            SELECT 1 FROM dbo.SC_RenovacionSeleccion X WHERE X.RenovacionId = R.Id AND X.Seleccionada = 1
        ) THEN 1 ELSE 0 END AS TieneSeleccionActiva,
        CASE WHEN R.AccionVenta <> 'NORMAL' THEN 1 ELSE 0 END AS TieneAccionVentaEspecial,
        CASE WHEN R.Version > 0 THEN 1 ELSE 0 END AS TieneVersionMayorACero,
        CASE WHEN E.Activa = 0 THEN 1 ELSE 0 END AS EsDeSerieInactiva,
        CASE WHEN C.estado <> 'A' OR C.codCliente IS NULL THEN 1 ELSE 0 END AS EsDeClienteNoActivo
    FROM dbo.SC_Renovacion R
    INNER JOIN dbo.SC_RenovacionSerie E ON E.Id = R.SerieId
    LEFT JOIN dbo.CLIENTES C ON C.codCliente = E.ClienteId
    WHERE R.Estado = 'PENDIENTE'
      AND R.Periodo < @MesActual
)
SELECT
    COUNT(*) AS TotalPendientesAnteriores,
    ISNULL(SUM(TieneBorrador), 0) AS ConBorrador,
    ISNULL(SUM(TieneAceptacion), 0) AS ConAceptacion,
    ISNULL(SUM(TieneConfirmacion), 0) AS ConConfirmacion,
    ISNULL(SUM(TieneRevision), 0) AS ConRevision,
    ISNULL(SUM(TieneVentaVinculada), 0) AS ConVentaVinculada,
    ISNULL(SUM(TieneHistorial), 0) AS ConHistorial,
    ISNULL(SUM(TieneRegistroSeleccion), 0) AS ConRegistroSeleccion,
    ISNULL(SUM(TieneSeleccionActiva), 0) AS ConSeleccionActiva,
    ISNULL(SUM(TieneAccionVentaEspecial), 0) AS ConAccionVentaEspecial,
    ISNULL(SUM(TieneVersionMayorACero), 0) AS ConVersionMayorACero,
    ISNULL(SUM(EsDeSerieInactiva), 0) AS DeSerieInactiva,
    ISNULL(SUM(EsDeClienteNoActivo), 0) AS DeClienteNoActivo
FROM PendientesEvaluados;

-- ----------------------------------------------------------------------------
-- 3. Clasificación EXCLUYENTE: candidatos reales vs. registros protegidos
-- ----------------------------------------------------------------------------
;WITH Clasificados AS (
    SELECT
        R.Id,
        R.SerieId,
        R.Periodo,
        CASE
            WHEN R.VentaNuevaId IS NOT NULL THEN N'CONSERVAR: Tiene venta vinculada'
            WHEN NULLIF(R.Borrador, '') IS NOT NULL THEN N'CONSERVAR: Tiene borrador'
            WHEN R.Aceptada = 1 THEN N'CONSERVAR: Tiene aceptación del cliente'
            WHEN R.ConfirmadoPor IS NOT NULL OR R.FechaConfirmacion IS NOT NULL THEN N'CONSERVAR: Tiene confirmación'
            WHEN R.RevisadoPor IS NOT NULL OR R.FechaRevision IS NOT NULL THEN N'CONSERVAR: Tiene revisión registrada'
            WHEN EXISTS (SELECT 1 FROM dbo.SC_RenovacionSeleccion X WHERE X.RenovacionId = R.Id AND X.Seleccionada = 1) THEN N'CONSERVAR: Seleccionado activamente'
            WHEN EXISTS (SELECT 1 FROM dbo.SC_RenovacionHistorial H WHERE H.RenovacionId = R.Id) THEN N'REVISAR: Tiene historial de gestión'
            WHEN EXISTS (SELECT 1 FROM dbo.SC_RenovacionSeleccion X WHERE X.RenovacionId = R.Id) THEN N'REVISAR: Tiene marca previa en selección (desmarcado)'
            WHEN R.AccionVenta <> 'NORMAL' THEN N'REVISAR: AccionVenta distinta de NORMAL'
            WHEN R.Version > 0 THEN N'REVISAR: Version > 0 (modificado previamente)'
            ELSE N'CANDIDATO_SIN_GESTION: Vencido sin borrador, aceptación, confirmación, revisión, venta, historial ni selección'
        END AS Clasificacion
    FROM dbo.SC_Renovacion R
    WHERE R.Estado = 'PENDIENTE'
      AND R.Periodo < @MesActual
)
SELECT
    Clasificacion,
    COUNT(*) AS CantidadRegistros,
    COUNT(DISTINCT SerieId) AS SeriesDistintas,
    MIN(Periodo) AS PeriodoMasAntiguo,
    MAX(Periodo) AS PeriodoMasReciente
FROM Clasificados
GROUP BY Clasificacion
ORDER BY CantidadRegistros DESC, Clasificacion;

-- ----------------------------------------------------------------------------
-- 4. Distribución de los PENDIENTE anteriores por mes y periodicidad
-- ----------------------------------------------------------------------------
SELECT
    R.Periodo,
    E.Periodicidad,
    ISNULL(P.descripcion, 'SIN_CATALOGO') AS NombrePeriodicidad,
    COUNT(*) AS Cantidad
FROM dbo.SC_Renovacion R
INNER JOIN dbo.SC_RenovacionSerie E ON E.Id = R.SerieId
LEFT JOIN dbo.GTIVAPERIODICIDAD P ON P.idPeriodicidad = E.Periodicidad
WHERE R.Estado = 'PENDIENTE'
  AND R.Periodo < @MesActual
GROUP BY R.Periodo, E.Periodicidad, ISNULL(P.descripcion, 'SIN_CATALOGO')
ORDER BY R.Periodo, E.Periodicidad;

-- ----------------------------------------------------------------------------
-- 5. Detalle del registro (o registros) CONFIRMADA anteriores a 12/2026
-- ----------------------------------------------------------------------------
SELECT
    R.Id AS RenovacionId,
    R.SerieId,
    C.nombreRazonSocial AS Cliente,
    S.descripcion AS Servicio,
    E.Periodicidad,
    E.FechaInicio,
    R.Periodo,
    R.Estado,
    R.Aceptada,
    R.RevisadoPor,
    R.FechaRevision,
    R.ConfirmadoPor,
    R.FechaConfirmacion,
    R.VentaNuevaId,
    CASE WHEN NULLIF(R.Borrador, '') IS NULL THEN 0 ELSE 1 END AS TieneBorrador,
    (SELECT COUNT(*) FROM dbo.SC_RenovacionHistorial H WHERE H.RenovacionId = R.Id) AS CantHistorial,
    (SELECT COUNT(*) FROM dbo.SC_RenovacionSeleccion X WHERE X.RenovacionId = R.Id AND X.Seleccionada = 1) AS SeleccionadoActivo
FROM dbo.SC_Renovacion R
INNER JOIN dbo.SC_RenovacionSerie E ON E.Id = R.SerieId
LEFT JOIN dbo.CLIENTES C ON C.codCliente = E.ClienteId
LEFT JOIN dbo.GTSERVICIOS S ON S.idServicio = E.ServicioId
WHERE R.Estado = 'CONFIRMADA'
  AND R.Periodo < @MesActual
ORDER BY R.Periodo, R.Id;

-- ----------------------------------------------------------------------------
-- 6. Detalle resumen de los registros INACTIVA anteriores a 12/2026
-- ----------------------------------------------------------------------------
SELECT
    ISNULL(Ult.Accion, 'SIN_HISTORIAL') AS UltimaAccionHistorial,
    COUNT(*) AS Cantidad
FROM dbo.SC_Renovacion R
OUTER APPLY (
    SELECT TOP (1) H.Accion
    FROM dbo.SC_RenovacionHistorial H
    WHERE H.RenovacionId = R.Id
    ORDER BY H.Id DESC
) Ult
WHERE R.Estado = 'INACTIVA'
  AND R.Periodo < @MesActual
GROUP BY ISNULL(Ult.Accion, 'SIN_HISTORIAL')
ORDER BY Cantidad DESC;

-- ----------------------------------------------------------------------------
-- 7. Detalle de cualquier PENDIENTE anterior que NO sea CANDIDATO_SIN_GESTION
-- ----------------------------------------------------------------------------
SELECT TOP (200)
    R.Id AS RenovacionId,
    R.SerieId,
    C.nombreRazonSocial AS Cliente,
    S.descripcion AS Servicio,
    R.Periodo,
    R.Aceptada,
    R.RevisadoPor,
    R.ConfirmadoPor,
    R.VentaNuevaId,
    R.AccionVenta,
    R.Version,
    CASE WHEN NULLIF(R.Borrador, '') IS NULL THEN 0 ELSE 1 END AS TieneBorrador,
    (SELECT COUNT(*) FROM dbo.SC_RenovacionHistorial H WHERE H.RenovacionId = R.Id) AS CantHistorial,
    (SELECT COUNT(*) FROM dbo.SC_RenovacionSeleccion X WHERE X.RenovacionId = R.Id) AS CantSeleccion
FROM dbo.SC_Renovacion R
INNER JOIN dbo.SC_RenovacionSerie E ON E.Id = R.SerieId
LEFT JOIN dbo.CLIENTES C ON C.codCliente = E.ClienteId
LEFT JOIN dbo.GTSERVICIOS S ON S.idServicio = E.ServicioId
WHERE R.Estado = 'PENDIENTE'
  AND R.Periodo < @MesActual
  AND (
      R.VentaNuevaId IS NOT NULL
      OR NULLIF(R.Borrador, '') IS NOT NULL
      OR R.Aceptada = 1
      OR R.ConfirmadoPor IS NOT NULL
      OR R.FechaConfirmacion IS NOT NULL
      OR R.RevisadoPor IS NOT NULL
      OR R.FechaRevision IS NOT NULL
      OR R.AccionVenta <> 'NORMAL'
      OR R.Version > 0
      OR EXISTS (SELECT 1 FROM dbo.SC_RenovacionHistorial H WHERE H.RenovacionId = R.Id)
      OR EXISTS (SELECT 1 FROM dbo.SC_RenovacionSeleccion X WHERE X.RenovacionId = R.Id)
  )
ORDER BY R.Periodo, R.Id;

-- ----------------------------------------------------------------------------
-- 8. Otras tablas relacionadas que referencian dbo.SC_Renovacion por FK
--    (Confirma que no existan dependencias no previstas)
-- ----------------------------------------------------------------------------
SELECT
    OBJECT_SCHEMA_NAME(fk.parent_object_id) + '.' + OBJECT_NAME(fk.parent_object_id) AS TablaHija,
    fk.name AS NombreFK,
    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS ColumnaHija
FROM sys.foreign_keys fk
INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
WHERE fk.referenced_object_id = OBJECT_ID('dbo.SC_Renovacion')
ORDER BY TablaHija, NombreFK;

-- ----------------------------------------------------------------------------
-- 9. Impacto proyectado de volver a ejecutar Sincronizar() en 12/2026
--    (Solo lectura: cuántas series generarían 2026-12-01 y si alguna ya existe)
--    Se clasifica AccionProyectada en CTE para evitar subconsulta en GROUP BY.
-- ----------------------------------------------------------------------------
;WITH BaseCiclo AS (
    SELECT
        E.Id AS SerieId,
        E.Periodicidad,
        E.FechaInicio,
        CASE E.Periodicidad WHEN 1 THEN 1 WHEN 2 THEN 3 WHEN 6 THEN 6 WHEN 7 THEN 12 ELSE 0 END AS Intervalo,
        COALESCE(Completada.Periodo, DATEFROMPARTS(YEAR(E.FechaInicio), MONTH(E.FechaInicio), 1)) AS FechaBase
    FROM dbo.SC_RenovacionSerie E
    INNER JOIN dbo.CLIENTES C ON C.codCliente = E.ClienteId
    OUTER APPLY (
        SELECT MAX(R.Periodo) AS Periodo
        FROM dbo.SC_Renovacion R
        WHERE R.SerieId = E.Id AND R.Estado = 'RENOVADA'
    ) Completada
    WHERE E.Activa = 1
      AND C.estado = 'A'
      AND E.Periodicidad IN (1, 2, 6, 7)
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.SC_Renovacion RAbierta
          WHERE RAbierta.SerieId = E.Id
            AND RAbierta.Estado IN ('PENDIENTE', 'CONFIRMADA')
            AND RAbierta.VentaNuevaId IS NULL
            AND (
                RAbierta.Periodo >= @MesActual
                OR RAbierta.Estado = 'CONFIRMADA'
                OR RAbierta.Aceptada = 1
                OR RAbierta.ConfirmadoPor IS NOT NULL
                OR NULLIF(RAbierta.Borrador, '') IS NOT NULL
            )
      )
),
Calculado AS (
    SELECT
        B.SerieId,
        B.Periodicidad,
        CASE
            WHEN DATEDIFF(month, B.FechaBase, @MesActual) < B.Intervalo
                THEN DATEADD(month, B.Intervalo, B.FechaBase)
            WHEN DATEDIFF(month, B.FechaBase, @MesActual) % B.Intervalo = 0
                THEN @MesActual
            ELSE DATEADD(month, ((DATEDIFF(month, B.FechaBase, @MesActual) / B.Intervalo) + 1) * B.Intervalo, B.FechaBase)
        END AS PeriodoCalculado
    FROM BaseCiclo B
    WHERE B.Intervalo > 0
),
Proyeccion AS (
    SELECT
        C.Periodicidad,
        CASE
            WHEN EXISTS (
                SELECT 1
                FROM dbo.SC_Renovacion R
                WHERE R.SerieId = C.SerieId AND R.Periodo = @MesActual
            )
                THEN 'YA_EXISTE_2026_12'
            ELSE 'SE_INSERTARIA_2026_12'
        END AS AccionProyectada
    FROM Calculado C
    WHERE C.PeriodoCalculado = @MesActual
)
SELECT
    P.AccionProyectada,
    P.Periodicidad,
    COUNT(*) AS CantidadSeries
FROM Proyeccion P
GROUP BY P.AccionProyectada, P.Periodicidad
ORDER BY P.AccionProyectada, P.Periodicidad;

-- ----------------------------------------------------------------------------
-- 10. Verificación de duplicados actuales por (SerieId, Periodo)
-- ----------------------------------------------------------------------------
SELECT SerieId, Periodo, COUNT(*) AS Cantidad
FROM dbo.SC_Renovacion
GROUP BY SerieId, Periodo
HAVING COUNT(*) > 1;
GO
