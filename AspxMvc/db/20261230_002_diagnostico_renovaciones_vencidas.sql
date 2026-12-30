-- ============================================================================
-- DIAGNÓSTICO Y SANEAMIENTO OPCIONAL DE RENOVACIONES PENDIENTES VENCIDAS
-- Archivo: db/20261230_002_diagnostico_renovaciones_vencidas.sql
-- EJECUCIÓN MANUAL ÚNICAMENTE. NO EJECUTADO AUTOMÁTICAMENTE.
--
-- PROPÓSITO:
--   1. Diagnosticar registros en dbo.SC_Renovacion con Estado = 'PENDIENTE',
--      sin gestión (sin borrador, sin aceptación, sin confirmación y sin venta),
--      cuyo Periodo sea anterior al mes actual.
--   2. Mostrar el período vigente alineado a FechaInicio / última RENOVADA
--      y su Periodicidad, además del valor de SC_RenovacionControl.UltimoMes.
--   3. Si el administrador lo autoriza (@Aplicar = 1), pasar únicamente esos
--      registros vencidos sin gestión a Estado = 'INACTIVA' dejando historial
--      en dbo.SC_RenovacionHistorial (Accion = 'DEPURACION_ACUMULADA') y
--      limpiar SC_RenovacionControl.UltimoMes para que Sincronizar() evalúe
--      el ciclo vigente en el siguiente ingreso.
--
-- GARANTÍAS:
--   - NO elimina registros de dbo.SC_Renovacion, SC_RenovacionSerie ni ventas.
--   - NO modifica FechaInicio ni Periodicidad ni ventas migradas.
--   - NO toca registros RENOVADA, CONFIRMADA, con borrador ni con aceptación.
-- ============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Aplicar bit = 0; -- 0 = Solo diagnóstico | 1 = Aplicar inactivación lógica
DECLARE @MesActual date = DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1);

-- 1. Estado del control de sincronización
SELECT Id, UltimoMes, @MesActual AS MesActual
FROM dbo.SC_RenovacionControl;

-- 2. Resumen general por estado y antigüedad
SELECT
    R.Estado,
    CASE WHEN R.Periodo < @MesActual THEN 'ANTERIOR_AL_MES_ACTUAL'
         WHEN R.Periodo = @MesActual THEN 'MES_ACTUAL'
         ELSE 'FUTURO' END AS Vigencia,
    COUNT(*) AS Cantidad
FROM dbo.SC_Renovacion R
GROUP BY R.Estado,
         CASE WHEN R.Periodo < @MesActual THEN 'ANTERIOR_AL_MES_ACTUAL'
              WHEN R.Periodo = @MesActual THEN 'MES_ACTUAL'
              ELSE 'FUTURO' END
ORDER BY R.Estado, Vigencia;

-- 3. Validación de duplicados por (SerieId, Periodo)
SELECT SerieId, Periodo, COUNT(*) AS Cantidad
FROM dbo.SC_Renovacion
GROUP BY SerieId, Periodo
HAVING COUNT(*) > 1;

-- 4. Detalle de pendientes vencidos sin gestión (candidatos a inactivación lógica)
;WITH Base AS (
    SELECT
        R.Id AS RenovacionId,
        R.SerieId,
        C.nombreRazonSocial AS Cliente,
        S.descripcion AS Servicio,
        E.Periodicidad,
        E.FechaInicio,
        R.Periodo AS PeriodoVencido,
        CASE E.Periodicidad WHEN 1 THEN 1 WHEN 2 THEN 3 WHEN 6 THEN 6 WHEN 7 THEN 12 ELSE 0 END AS Intervalo,
        COALESCE(Comp.Periodo, DATEFROMPARTS(YEAR(E.FechaInicio), MONTH(E.FechaInicio), 1)) AS FechaBase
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
      AND R.Periodo < @MesActual
      AND R.VentaNuevaId IS NULL
      AND R.Aceptada = 0
      AND R.ConfirmadoPor IS NULL
      AND NULLIF(R.Borrador, '') IS NULL
)
SELECT
    RenovacionId,
    SerieId,
    Cliente,
    Servicio,
    Periodicidad,
    FechaInicio,
    PeriodoVencido,
    CASE
        WHEN Intervalo = 0 THEN NULL
        WHEN DATEDIFF(month, FechaBase, @MesActual) < Intervalo
            THEN DATEADD(month, Intervalo, FechaBase)
        WHEN DATEDIFF(month, FechaBase, @MesActual) % Intervalo = 0
            THEN @MesActual
        ELSE DATEADD(month, ((DATEDIFF(month, FechaBase, @MesActual) / Intervalo) + 1) * Intervalo, FechaBase)
    END AS ProximoPeriodoVigente
FROM Base
ORDER BY SerieId, PeriodoVencido;

-- 5. Saneamiento lógico opcional (solo si @Aplicar = 1)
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
            THROW 55002, 'No se encontró un usuario administrador activo para registrar el historial.', 1;

        DECLARE @Vencidos TABLE (Id int NOT NULL PRIMARY KEY, SerieId int NOT NULL);

        INSERT INTO @Vencidos (Id, SerieId)
        SELECT R.Id, R.SerieId
        FROM dbo.SC_Renovacion R WITH (UPDLOCK, HOLDLOCK)
        WHERE R.Estado = 'PENDIENTE'
          AND R.Periodo < @MesActual
          AND R.VentaNuevaId IS NULL
          AND R.Aceptada = 0
          AND R.ConfirmadoPor IS NULL
          AND NULLIF(R.Borrador, '') IS NULL;

        UPDATE R
           SET R.EstadoAnterior = R.Estado,
               R.Estado = 'INACTIVA',
               R.Version = R.Version + 1
        FROM dbo.SC_Renovacion R
        INNER JOIN @Vencidos V ON V.Id = R.Id;

        INSERT INTO dbo.SC_RenovacionHistorial
            (RenovacionId, UsuarioId, Accion, Detalle, SerieId, EstadoAnterior, EstadoNuevo, Motivo)
        SELECT
            V.Id,
            @UsuarioAuditoria,
            'DEPURACION_ACUMULADA',
            N'Inactivación lógica de período vencido sin gestión (anterior al mes actual).',
            V.SerieId,
            'PENDIENTE',
            'INACTIVA',
            N'Saneamiento de períodos pasados sin eliminación de registros'
        FROM @Vencidos V;

        -- Permite que Sincronizar() evalúe el ciclo vigente en el siguiente ingreso
        UPDATE dbo.SC_RenovacionControl SET UltimoMes = NULL WHERE Id = 1;

        DECLARE @Total int = (SELECT COUNT(*) FROM @Vencidos);
        COMMIT TRANSACTION;
        SELECT @Total AS RegistrosVencidosInactivados;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
ELSE
BEGIN
    PRINT N'Modo diagnóstico (@Aplicar = 0). No se realizaron modificaciones en la base de datos.';
END;
GO
