-- ============================================================================
-- DEPURACIÓN CONTROLADA DE RENOVACIONES ACUMULADAS (SERVICIOS RECURRENTES)
-- Archivo: db/20261214_001_depuracion_renovaciones_acumuladas.sql
-- Base de datos: db_aab800_numerosacesores
-- INSTRUCCIÓN:
--   1. Ejecutar primero con @Aplicar = 0 (FASE 1: solo diagnóstico).
--   2. Revisar totales, duplicados, períodos legítimos, candidatos y protegidos.
--   3. Cambiar @Aplicar = 1 únicamente cuando se autorice expresamente.
--   NO elimina filas ni borra historiales: pasa excedentes automáticos a INACTIVA
--   dejando trazabilidad en SC_RenovacionHistorial (Accion = 'DEPURACION_ACUMULADA')
--   para que Sincronizar() pueda reactivar el período legítimo cuando corresponda.
-- ============================================================================

USE [db_aab800_numerosacesores];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Aplicar bit = 0; -- 0 = Solo diagnóstico | 1 = Aplicar depuración
DECLARE @MesActual date = DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1);

-- ============================================================================
-- FASE 1 — DIAGNÓSTICO (SOLO LECTURA)
-- ============================================================================
SELECT
    COUNT(*) AS TotalRegistros,
    SUM(CASE WHEN R.Estado = 'PENDIENTE'  THEN 1 ELSE 0 END) AS TotalPendientes,
    SUM(CASE WHEN R.Estado = 'CONFIRMADA' THEN 1 ELSE 0 END) AS TotalConfirmadas,
    SUM(CASE WHEN R.Estado = 'RENOVADA'   THEN 1 ELSE 0 END) AS TotalRenovadas,
    SUM(CASE WHEN R.Estado = 'INACTIVA'   THEN 1 ELSE 0 END) AS TotalInactivas,
    SUM(CASE WHEN R.VentaNuevaId IS NOT NULL THEN 1 ELSE 0 END) AS ConVentaVinculada,
    SUM(CASE WHEN NULLIF(R.Borrador, '') IS NOT NULL THEN 1 ELSE 0 END) AS ConBorrador,
    SUM(CASE WHEN R.Aceptada = 1 THEN 1 ELSE 0 END) AS ConAceptacion
FROM dbo.SC_Renovacion R;

-- Verificación de duplicados reales por (SerieId, Periodo)
SELECT COUNT(*) AS GruposDuplicadosPorSerieYPeriodo
FROM (
    SELECT SerieId, Periodo
    FROM dbo.SC_Renovacion
    GROUP BY SerieId, Periodo
    HAVING COUNT(*) > 1
) Dups;

-- Resumen de series con acumulación de pendientes
SELECT
    COUNT(*) AS SeriesConMultiplesPendientes,
    ISNULL(SUM(CantidadPendientes), 0) AS RegistrosEnSeriesAcumuladas
FROM (
    SELECT SerieId, COUNT(*) AS CantidadPendientes
    FROM dbo.SC_Renovacion
    WHERE Estado = 'PENDIENTE'
    GROUP BY SerieId
    HAVING COUNT(*) > 1
) Acum;

-- Clasificación exacta basada en PeriodoLegitimo (FechaInicio / última RENOVADA + Periodicidad)
;WITH Base AS (
    SELECT
        R.Id,
        R.SerieId,
        E.ClienteId,
        C.nombreRazonSocial AS Cliente,
        E.ServicioId,
        S.descripcion AS Servicio,
        R.Periodo,
        R.Estado,
        E.Activa AS SerieActiva,
        DATEADD(month,
            CASE E.Periodicidad WHEN 1 THEN 1 WHEN 2 THEN 3 WHEN 6 THEN 6 WHEN 7 THEN 12 ELSE 0 END,
            COALESCE(Comp.Periodo, DATEFROMPARTS(YEAR(E.FechaInicio), MONTH(E.FechaInicio), 1))) AS PeriodoLegitimo,
        CASE WHEN EXISTS (
            SELECT 1 FROM dbo.SC_Renovacion R2
            WHERE R2.SerieId = R.SerieId AND R2.VentaNuevaId IS NULL AND R2.Estado = 'CONFIRMADA'
        ) THEN 1 ELSE 0 END AS TieneConfirmada,
        CASE
            WHEN R.VentaNuevaId IS NOT NULL THEN N'PROTEGIDO: Ya generó venta'
            WHEN R.Estado <> 'PENDIENTE' THEN N'PROTEGIDO: Estado ' + R.Estado
            WHEN R.Aceptada = 1 THEN N'PROTEGIDO: Aceptada por cliente'
            WHEN R.ConfirmadoPor IS NOT NULL THEN N'PROTEGIDO: Confirmada por usuario'
            WHEN NULLIF(R.Borrador, '') IS NOT NULL THEN N'PROTEGIDO: Tiene borrador'
            WHEN EXISTS (SELECT 1 FROM dbo.SC_RenovacionHistorial H WHERE H.RenovacionId = R.Id) THEN N'PROTEGIDO: Tiene historial'
            WHEN EXISTS (SELECT 1 FROM dbo.SC_RenovacionSeleccion X WHERE X.RenovacionId = R.Id) THEN N'PROTEGIDO: Seleccionada por usuario'
            ELSE N'EVALUABLE'
        END AS EstadoProteccion
    FROM dbo.SC_Renovacion R
    INNER JOIN dbo.SC_RenovacionSerie E ON E.Id = R.SerieId
    LEFT JOIN dbo.CLIENTES C ON C.codCliente = E.ClienteId
    LEFT JOIN dbo.GTSERVICIOS S ON S.idServicio = E.ServicioId
    OUTER APPLY (
        SELECT MAX(R3.Periodo) AS Periodo
        FROM dbo.SC_Renovacion R3
        WHERE R3.SerieId = E.Id AND R3.Estado = 'RENOVADA'
    ) Comp
),
Candidatos AS (
    SELECT *,
           CASE
               WHEN EstadoProteccion <> N'EVALUABLE' THEN EstadoProteccion
               WHEN SerieActiva = 1
                    AND TieneConfirmada = 0
                    AND Periodo = PeriodoLegitimo
                    AND Periodo <= @MesActual THEN N'CONSERVAR: Período legítimo vigente de la serie'
               WHEN SerieActiva = 0 THEN N'CANDIDATO: Serie inactiva con pendiente automático'
               WHEN TieneConfirmada = 1 THEN N'CANDIDATO: Serie ya posee renovación confirmada abierta'
               WHEN Periodo > @MesActual THEN N'CANDIDATO: Período futuro generado anticipadamente'
               ELSE N'CANDIDATO: Período excedente acumulado (no corresponde al ciclo vigente)'
           END AS Dictamen
    FROM Base
)
SELECT
    SUM(CASE WHEN Dictamen LIKE N'CANDIDATO:%' THEN 1 ELSE 0 END) AS TotalCandidatosDepuracion,
    SUM(CASE WHEN Dictamen NOT LIKE N'CANDIDATO:%' THEN 1 ELSE 0 END) AS TotalRegistrosConservados
FROM Candidatos;

-- Muestra de los primeros 100 candidatos indicando el período legítimo de su serie
;WITH BaseDetalle AS (
    SELECT
        R.Id AS RenovacionId,
        R.SerieId,
        C.nombreRazonSocial AS Cliente,
        S.descripcion AS Servicio,
        R.Periodo,
        E.Activa AS SerieActiva,
        DATEADD(month,
            CASE E.Periodicidad WHEN 1 THEN 1 WHEN 2 THEN 3 WHEN 6 THEN 6 WHEN 7 THEN 12 ELSE 0 END,
            COALESCE(Comp.Periodo, DATEFROMPARTS(YEAR(E.FechaInicio), MONTH(E.FechaInicio), 1))) AS PeriodoLegitimo,
        CASE WHEN EXISTS (
            SELECT 1 FROM dbo.SC_Renovacion R2
            WHERE R2.SerieId = R.SerieId AND R2.VentaNuevaId IS NULL AND R2.Estado = 'CONFIRMADA'
        ) THEN 1 ELSE 0 END AS TieneConfirmada
    FROM dbo.SC_Renovacion R
    INNER JOIN dbo.SC_RenovacionSerie E ON E.Id = R.SerieId
    LEFT JOIN dbo.CLIENTES C ON C.codCliente = E.ClienteId
    LEFT JOIN dbo.GTSERVICIOS S ON S.idServicio = E.ServicioId
    OUTER APPLY (
        SELECT MAX(R3.Periodo) AS Periodo
        FROM dbo.SC_Renovacion R3
        WHERE R3.SerieId = E.Id AND R3.Estado = 'RENOVADA'
    ) Comp
    WHERE R.Estado = 'PENDIENTE'
      AND R.VentaNuevaId IS NULL
      AND R.Aceptada = 0
      AND R.ConfirmadoPor IS NULL
      AND NULLIF(R.Borrador, '') IS NULL
      AND NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionHistorial H WHERE H.RenovacionId = R.Id)
      AND NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionSeleccion X WHERE X.RenovacionId = R.Id)
)
SELECT TOP (100)
    RenovacionId,
    SerieId,
    Cliente,
    Servicio,
    Periodo,
    PeriodoLegitimo AS PeriodoQuePermaneceActivo,
    CASE
        WHEN SerieActiva = 0 THEN N'Serie inactiva con pendiente automático'
        WHEN TieneConfirmada = 1 THEN N'Serie ya posee renovación confirmada abierta'
        WHEN Periodo > @MesActual THEN N'Período futuro generado anticipadamente'
        ELSE N'Período excedente acumulado (no corresponde al ciclo vigente)'
    END AS Motivo
FROM BaseDetalle
WHERE NOT (SerieActiva = 1 AND TieneConfirmada = 0 AND Periodo = PeriodoLegitimo AND Periodo <= @MesActual)
ORDER BY SerieId, Periodo;

-- ============================================================================
-- FASE 2 — DEPURACIÓN CONTROLADA (SOLO SI @Aplicar = 1)
-- ============================================================================
IF @Aplicar = 1
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @UsuarioAuditoria int = (
            SELECT TOP (1) usu_secuencial
            FROM dbo.Usuario
            WHERE usu_estado = 'A' AND tipoUsuario = 1
            ORDER BY usu_secuencial ASC
        );
        IF @UsuarioAuditoria IS NULL
            THROW 55001, 'No se encontró un usuario administrador activo para registrar el historial.', 1;

        DECLARE @Objetivos TABLE (Id int NOT NULL PRIMARY KEY, SerieId int NOT NULL);

        ;WITH BaseDepuracion AS (
            SELECT
                R.Id,
                R.SerieId,
                R.Periodo,
                E.Activa AS SerieActiva,
                DATEADD(month,
                    CASE E.Periodicidad WHEN 1 THEN 1 WHEN 2 THEN 3 WHEN 6 THEN 6 WHEN 7 THEN 12 ELSE 0 END,
                    COALESCE(Comp.Periodo, DATEFROMPARTS(YEAR(E.FechaInicio), MONTH(E.FechaInicio), 1))) AS PeriodoLegitimo,
                CASE WHEN EXISTS (
                    SELECT 1 FROM dbo.SC_Renovacion R2
                    WHERE R2.SerieId = R.SerieId AND R2.VentaNuevaId IS NULL AND R2.Estado = 'CONFIRMADA'
                ) THEN 1 ELSE 0 END AS TieneConfirmada
            FROM dbo.SC_Renovacion R WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.SC_RenovacionSerie E ON E.Id = R.SerieId
            OUTER APPLY (
                SELECT MAX(R3.Periodo) AS Periodo
                FROM dbo.SC_Renovacion R3
                WHERE R3.SerieId = E.Id AND R3.Estado = 'RENOVADA'
            ) Comp
            WHERE R.Estado = 'PENDIENTE'
              AND R.VentaNuevaId IS NULL
              AND R.Aceptada = 0
              AND R.ConfirmadoPor IS NULL
              AND NULLIF(R.Borrador, '') IS NULL
              AND NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionHistorial H WHERE H.RenovacionId = R.Id)
              AND NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionSeleccion X WHERE X.RenovacionId = R.Id)
        )
        INSERT INTO @Objetivos (Id, SerieId)
        SELECT Id, SerieId
        FROM BaseDepuracion
        WHERE NOT (SerieActiva = 1 AND TieneConfirmada = 0 AND Periodo = PeriodoLegitimo AND Periodo <= @MesActual);

        UPDATE R
           SET R.EstadoAnterior = R.Estado,
               R.Estado = 'INACTIVA',
               R.Version = R.Version + 1
        FROM dbo.SC_Renovacion R
        INNER JOIN @Objetivos O ON O.Id = R.Id;

        INSERT INTO dbo.SC_RenovacionHistorial
            (RenovacionId, UsuarioId, Accion, Detalle, SerieId, EstadoAnterior, EstadoNuevo, Motivo)
        SELECT
            O.Id,
            @UsuarioAuditoria,
            'DEPURACION_ACUMULADA',
            N'Inactivación controlada de período excedente acumulado automáticamente.',
            O.SerieId,
            'PENDIENTE',
            'INACTIVA',
            N'Depuración histórica sin eliminación de registros'
        FROM @Objetivos O;

        DECLARE @Depurados int = (SELECT COUNT(*) FROM @Objetivos);
        COMMIT TRANSACTION;
        SELECT @Depurados AS RegistrosInactivadosConTrazabilidad;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
ELSE
BEGIN
    PRINT N'Modo diagnóstico (@Aplicar = 0). No se realizaron modificaciones en la base de datos.';
END;
GO
