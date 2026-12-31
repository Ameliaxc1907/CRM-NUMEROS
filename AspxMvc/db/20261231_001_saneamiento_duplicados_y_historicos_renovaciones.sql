-- ============================================================================
-- SANEAMIENTO LOGICO Y UNICIDAD DE RENOVACIONES DUPLICADAS E HISTORICAS (CLOUD)
-- Archivo: db/20261231_001_saneamiento_duplicados_y_historicos_renovaciones.sql
--
-- REGLAS ESTRICTAS:
--   - CERO DELETE fisicos; conserva 100% del historial.
--   - NO modifica GTCLIENTESSERVICIOS, CLIENTES, FechaInicio, Periodicidad ni UltimoMes.
--   - Protege el 100% de registros con VentaNuevaId, Borrador, Aceptada, Confirmado,
--     Revisado, Historial, Seleccion, AccionVenta <> 'NORMAL' o Version > 0.
--   - Registra trazabilidad completa en dbo.SC_RenovacionHistorial con SerieId conservada.
--   - Crea indice unico filtrado UX_SC_RenovacionSerie_Activa_ClienteServicio
--     para impedir dos series activas para el mismo (ClienteId, ServicioId).
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @MesActual date = '2026-12-01';

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @UsuarioAuditoria int = (
        SELECT TOP (1) usu_secuencial
        FROM dbo.Usuario
        WHERE usu_estado = 'A' AND tipoUsuario = 1
        ORDER BY usu_secuencial ASC
    );
    IF @UsuarioAuditoria IS NULL SET @UsuarioAuditoria = 1;

    -- 1) Identificar series activas duplicadas por (ClienteId, ServicioId):
    --    conservar la serie mas reciente (FechaInicio DESC, VentaOriginalId DESC, Id DESC)
    DECLARE @SeriesDuplicadas TABLE (
        SerieInactivarId int NOT NULL PRIMARY KEY,
        SerieConservadaId int NOT NULL,
        ClienteId int NOT NULL,
        ServicioId int NOT NULL
    );

    ;WITH RankedSeries AS (
        SELECT
            E.Id,
            E.ClienteId,
            E.ServicioId,
            ROW_NUMBER() OVER (
                PARTITION BY E.ClienteId, E.ServicioId
                ORDER BY E.FechaInicio DESC, E.VentaOriginalId DESC, E.Id DESC
            ) AS rn,
            FIRST_VALUE(E.Id) OVER (
                PARTITION BY E.ClienteId, E.ServicioId
                ORDER BY E.FechaInicio DESC, E.VentaOriginalId DESC, E.Id DESC
            ) AS SerieConservadaId
        FROM dbo.SC_RenovacionSerie E WITH (UPDLOCK, HOLDLOCK)
        WHERE E.Activa = 1
    )
    INSERT INTO @SeriesDuplicadas (SerieInactivarId, SerieConservadaId, ClienteId, ServicioId)
    SELECT Id, SerieConservadaId, ClienteId, ServicioId
    FROM RankedSeries
    WHERE rn > 1;

    -- Inactivar logicamente las series duplicadas (sin borrar ni alterar FechaInicio/Periodicidad)
    UPDATE E
       SET E.Activa = 0
    FROM dbo.SC_RenovacionSerie E
    INNER JOIN @SeriesDuplicadas D ON D.SerieInactivarId = E.Id;

    -- 2) Inactivar logicamente las renovaciones PENDIENTE sin gestion pertenecientes a:
    --    (a) series duplicadas inactivadas en paso 1 (incluye periodo vigente 12/2026)
    --    (b) periodos historicos < @MesActual (equivalente a 20261230_004)
    DECLARE @RenovacionesInactivar TABLE (
        Id int NOT NULL PRIMARY KEY,
        SerieId int NOT NULL,
        Motivo nvarchar(250) NOT NULL,
        Accion varchar(40) NOT NULL
    );

    INSERT INTO @RenovacionesInactivar (Id, SerieId, Motivo, Accion)
    SELECT
        R.Id,
        R.SerieId,
        CASE
            WHEN D.SerieInactivarId IS NOT NULL
                THEN N'Duplicado de serie para mismo cliente/servicio; conservada SerieId=' + CAST(D.SerieConservadaId AS nvarchar(20))
            ELSE N'Saneamiento controlado de periodo historico anterior a 12/2026 sin gestion'
        END,
        CASE
            WHEN D.SerieInactivarId IS NOT NULL THEN 'INACTIVACION_DUPLICADO'
            ELSE 'DEPURACION_ACUMULADA'
        END
    FROM dbo.SC_Renovacion R WITH (UPDLOCK, HOLDLOCK)
    LEFT JOIN @SeriesDuplicadas D ON D.SerieInactivarId = R.SerieId
    WHERE R.Estado = 'PENDIENTE'
      AND (D.SerieInactivarId IS NOT NULL OR R.Periodo < @MesActual)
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
    INNER JOIN @RenovacionesInactivar O ON O.Id = R.Id;

    INSERT INTO dbo.SC_RenovacionHistorial
        (RenovacionId, UsuarioId, Accion, Detalle, SerieId, EstadoAnterior, EstadoNuevo, Motivo)
    SELECT
        O.Id,
        @UsuarioAuditoria,
        O.Accion,
        O.Motivo,
        O.SerieId,
        'PENDIENTE',
        'INACTIVA',
        O.Motivo
    FROM @RenovacionesInactivar O;

    -- 3) Crear indice unico filtrado para impedir en BD futuras series activas duplicadas
    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID('dbo.SC_RenovacionSerie')
          AND name = 'UX_SC_RenovacionSerie_Activa_ClienteServicio'
    )
    BEGIN
        CREATE UNIQUE NONCLUSTERED INDEX UX_SC_RenovacionSerie_Activa_ClienteServicio
            ON dbo.SC_RenovacionSerie (ClienteId, ServicioId)
            WHERE Activa = 1;
    END;

    COMMIT TRANSACTION;

    SELECT
        (SELECT COUNT(*) FROM @SeriesDuplicadas) AS SeriesDuplicadasInactivadas,
        (SELECT COUNT(*) FROM @RenovacionesInactivar WHERE Accion = 'INACTIVACION_DUPLICADO') AS RenovacionesDuplicadasInactivadas,
        (SELECT COUNT(*) FROM @RenovacionesInactivar WHERE Accion = 'DEPURACION_ACUMULADA') AS RenovacionesHistoricasInactivadas,
        (SELECT COUNT(*) FROM dbo.SC_RenovacionSerie WHERE Activa = 1) AS SeriesActivasRestantes,
        (SELECT COUNT(*) FROM dbo.SC_Renovacion WHERE Estado = 'PENDIENTE') AS PendientesRestantesTotal,
        (SELECT COUNT(*) FROM dbo.SC_Renovacion WHERE Estado = 'PENDIENTE' AND Periodo = @MesActual) AS PendientesDic2026,
        (SELECT COUNT(*) FROM dbo.SC_Renovacion WHERE Estado = 'PENDIENTE' AND Periodo < @MesActual) AS PendientesHistoricasProtegidas;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
