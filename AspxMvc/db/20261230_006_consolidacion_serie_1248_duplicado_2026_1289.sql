-- ============================================================================
-- CONSOLIDACIÓN LÓGICA DEL DUPLICADO CONFIRMADO 2026-1289 (ROSERO BURBANO)
-- Archivo: db/20261230_006_consolidacion_serie_1248_duplicado_2026_1289.sql
--
-- EJECUCIÓN MANUAL ÚNICAMENTE. NO EJECUTADO AUTOMÁTICAMENTE.
-- Por defecto @Aplicar = 0 (solo diagnóstico / vista previa).
--
-- ALCANCE ESTRICTO:
--   - Conserva SerieId = 1247 (VentaOriginalId = 1724, proceso 2026-1289).
--   - Inactiva lógicamente SerieId = 1248 (VentaOriginalId = 1725, proceso 2026-1289)
--     y sus filas PENDIENTE en SC_Renovacion, dejando historial en SC_RenovacionHistorial.
--   - NO elimina GTCLIENTESSERVICIOS.sec = 1725, CobranzaDocumento = 1717 ni
--     CobranzaRecordatorio = 1094 (requieren validación manual con Cobranza).
--   - NO toca las series 1058/1060 (GALLEGOS), 583/592 (CAÑADAS), las 11 series
--     con ServicioId = 0 ni ningún otro grupo.
-- ============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Aplicar bit = 0; -- 0 = Vista previa | 1 = Aplicar consolidación lógica
DECLARE @SerieConservar int = 1247;
DECLARE @SerieInactivar int = 1248;

-- 1. Vista previa de ambas series y sus renovaciones
SELECT E.Id AS SerieId, E.VentaOriginalId, E.ClienteId, E.ServicioId, E.FechaInicio, E.Periodicidad, E.Activa,
       (SELECT COUNT(*) FROM dbo.SC_Renovacion R WHERE R.SerieId = E.Id) AS TotalRenovaciones,
       (SELECT COUNT(*) FROM dbo.SC_Renovacion R WHERE R.SerieId = E.Id AND R.Estado = 'PENDIENTE') AS Pendientes,
       (SELECT COUNT(*) FROM dbo.SC_Renovacion R WHERE R.SerieId = E.Id AND R.VentaNuevaId IS NOT NULL) AS ConVentaNueva
FROM dbo.SC_RenovacionSerie E
WHERE E.Id IN (@SerieConservar, @SerieInactivar)
ORDER BY E.Id;

-- Verificación de seguridad: recordatorio automático pendiente asociado al doc 1717 (sec 1725)
SELECT IdRecordatorio, IdDocumentoCartera, Estado, Activo, EsAutomatico, CodigoRegla
FROM dbo.CobranzaRecordatorio
WHERE IdDocumentoCartera = 1717;

-- 2. Aplicación transaccional (solo si @Aplicar = 1)
IF @Aplicar = 1
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;

        -- Validaciones de seguridad previas
        IF NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionSerie WHERE Id = @SerieConservar AND VentaOriginalId = 1724 AND Activa = 1)
            THROW 55010, 'La serie a conservar (1247 / sec 1724) no está en el estado esperado.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionSerie WHERE Id = @SerieInactivar AND VentaOriginalId = 1725)
            THROW 55011, 'No se encontró la serie a inactivar (1248 / sec 1725).', 1;

        IF EXISTS (SELECT 1 FROM dbo.SC_Renovacion WHERE SerieId = @SerieInactivar AND (VentaNuevaId IS NOT NULL OR Estado IN ('CONFIRMADA', 'RENOVADA')))
            THROW 55012, 'La serie 1248 tiene renovaciones gestionadas o con venta vinculada. Consolidación abortada.', 1;

        IF EXISTS (SELECT 1 FROM dbo.CobranzaPago WHERE IdDocumentoCartera = 1717)
           OR EXISTS (SELECT 1 FROM dbo.GTPAGOS WHERE idClienteServicio = 1725)
           OR EXISTS (SELECT 1 FROM dbo.FacturacionElectronicaFacturas WHERE VentaId = 1725)
           OR EXISTS (SELECT 1 FROM dbo.EfactOperacion WHERE VentaId = 1725)
            THROW 55013, 'La venta 1725 registró pagos o facturación electrónica. Consolidación abortada.', 1;

        DECLARE @UsuarioAuditoria int = (
            SELECT TOP (1) usu_secuencial
            FROM dbo.Usuario
            WHERE usu_estado = 'A' AND tipoUsuario = 1
            ORDER BY usu_secuencial ASC
        );
        IF @UsuarioAuditoria IS NULL
            THROW 55014, 'No se encontró un usuario administrador activo para registrar el historial.', 1;

        DECLARE @Afectadas TABLE (Id int NOT NULL PRIMARY KEY);

        UPDATE dbo.SC_RenovacionSerie WITH (UPDLOCK, HOLDLOCK)
           SET Activa = 0
         WHERE Id = @SerieInactivar
           AND Activa = 1;

        INSERT INTO @Afectadas (Id)
        SELECT R.Id
        FROM dbo.SC_Renovacion R WITH (UPDLOCK, HOLDLOCK)
        WHERE R.SerieId = @SerieInactivar
          AND R.Estado = 'PENDIENTE'
          AND R.VentaNuevaId IS NULL;

        UPDATE R
           SET R.EstadoAnterior = R.Estado,
               R.Estado = 'INACTIVA',
               R.Version = R.Version + 1
        FROM dbo.SC_Renovacion R
        INNER JOIN @Afectadas A ON A.Id = R.Id;

        INSERT INTO dbo.SC_RenovacionHistorial
            (RenovacionId, UsuarioId, Accion, Detalle, SerieId, EstadoAnterior, EstadoNuevo, Motivo)
        SELECT
            A.Id,
            @UsuarioAuditoria,
            'SERIE_INACTIVADA',
            N'Inactivación lógica por venta duplicada confirmada (proceso 2026-1289, sec 1725). Se conserva SerieId 1247 (sec 1724).',
            @SerieInactivar,
            'PENDIENTE',
            'INACTIVA',
            N'Consolidación lógica sin eliminación de ventas ni documentos'
        FROM @Afectadas A;

        COMMIT TRANSACTION;

        SELECT COUNT(*) AS RenovacionesInactivadasSerie1248 FROM @Afectadas;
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
