-- ============================================================================
-- SANEAMIENTO CONTROLADO DE RENOVACIONES HISTÓRICAS PENDIENTES SIN GESTIÓN
-- Archivo: db/20261230_004_saneamiento_renovaciones_historicas_pendientes.sql
--
-- EJECUCIÓN MANUAL ÚNICAMENTE. NO EJECUTADO AUTOMÁTICAMENTE.
-- Ejecutar primero db/20261230_003_auditoria_impacto_renovaciones_historicas.sql
-- para revisar los conteos reales antes de autorizar @Aplicar = 1.
--
-- REGLAS ESTRICTAS:
--   - NO elimina registros de dbo.SC_Renovacion ni de ninguna otra tabla.
--   - NO modifica FechaInicio, Periodicidad, ventas ni clientes.
--   - NO modifica dbo.SC_RenovacionControl.UltimoMes.
--   - PROTEGE todo registro con venta, borrador, aceptación, confirmación,
--     revisión, historial, selección, AccionVenta <> 'NORMAL' o Version > 0.
--   - Registra trazabilidad completa en dbo.SC_RenovacionHistorial.
-- ============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Aplicar bit = 0; -- 0 = Solo vista previa | 1 = Aplicar inactivación lógica
DECLARE @MesActual date = '2026-12-01';

-- 1. Vista previa de candidatos estrictamente sin gestión (siempre se ejecuta)
;WITH Candidatos AS (
    SELECT
        R.Id,
        R.SerieId,
        R.Periodo
    FROM dbo.SC_Renovacion R
    WHERE R.Estado = 'PENDIENTE'
      AND R.Periodo < @MesActual
      AND R.VentaNuevaId IS NULL
      AND NULLIF(R.Borrador, '') IS NULL
      AND R.Aceptada = 0
      AND R.ConfirmadoPor IS NULL
      AND R.FechaConfirmacion IS NULL
      AND R.RevisadoPor IS NULL
      AND R.FechaRevision IS NULL
      AND R.AccionVenta = 'NORMAL'
      AND R.Version = 0
      AND NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionHistorial H WHERE H.RenovacionId = R.Id)
      AND NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionSeleccion X WHERE X.RenovacionId = R.Id)
)
SELECT
    COUNT(*) AS TotalCandidatosInactivar,
    COUNT(DISTINCT SerieId) AS SeriesAfectadas,
    MIN(Periodo) AS PeriodoMasAntiguo,
    MAX(Periodo) AS PeriodoMasReciente
FROM Candidatos;

-- 2. Aplicación transaccional controlada (solo si @Aplicar = 1)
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
            THROW 55003, 'No se encontró un usuario administrador activo para registrar el historial.', 1;

        DECLARE @Objetivos TABLE (Id int NOT NULL PRIMARY KEY, SerieId int NOT NULL);

        INSERT INTO @Objetivos (Id, SerieId)
        SELECT R.Id, R.SerieId
        FROM dbo.SC_Renovacion R WITH (UPDLOCK, HOLDLOCK)
        WHERE R.Estado = 'PENDIENTE'
          AND R.Periodo < @MesActual
          AND R.VentaNuevaId IS NULL
          AND NULLIF(R.Borrador, '') IS NULL
          AND R.Aceptada = 0
          AND R.ConfirmadoPor IS NULL
          AND R.FechaConfirmacion IS NULL
          AND R.RevisadoPor IS NULL
          AND R.FechaRevision IS NULL
          AND R.AccionVenta = 'NORMAL'
          AND R.Version = 0
          AND NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionHistorial H WHERE H.RenovacionId = R.Id)
          AND NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionSeleccion X WHERE X.RenovacionId = R.Id);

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
            N'Inactivación lógica de período histórico pendiente sin gestión.',
            O.SerieId,
            'PENDIENTE',
            'INACTIVA',
            N'Saneamiento controlado de históricos anteriores a 12/2026 sin eliminación'
        FROM @Objetivos O;

        DECLARE @Inactivados int = (SELECT COUNT(*) FROM @Objetivos);
        COMMIT TRANSACTION;

        SELECT @Inactivados AS RegistrosInactivadosConTrazabilidad;

        -- Validación posterior: conteo por estado y verificación de cero duplicados
        SELECT Estado, COUNT(*) AS Cantidad
        FROM dbo.SC_Renovacion
        GROUP BY Estado
        ORDER BY Estado;

        SELECT SerieId, Periodo, COUNT(*) AS Cantidad
        FROM dbo.SC_Renovacion
        GROUP BY SerieId, Periodo
        HAVING COUNT(*) > 1;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
ELSE
BEGIN
    PRINT N'Modo vista previa (@Aplicar = 0). No se realizaron modificaciones en la base de datos.';
END;
GO
