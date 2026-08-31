SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/*
Puente entre el trabajo de Crear Oportunidad y Seguimiento de Trámites.
No modifica OportunidadTramite.aspx ni cambia el estado de las oportunidades.
Solo copia a seguimiento aquellas oportunidades ACTIVAS que ya tengan:
- Número de trámite
- Valor solicitado
- Cliente existente

La relación se guarda mediante GTSEGUIMIENTOTRAMITES.idOportunidad, por lo que una
misma oportunidad no puede importarse dos veces.
*/

IF OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITES', 'U') IS NOT NULL
AND NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITES')
      AND name = 'UX_GTSEGUIMIENTOTRAMITES_idOportunidad'
)
BEGIN
    CREATE UNIQUE INDEX UX_GTSEGUIMIENTOTRAMITES_idOportunidad
        ON dbo.GTSEGUIMIENTOTRAMITES(idOportunidad)
        WHERE idOportunidad IS NOT NULL;
END
GO

IF OBJECT_ID('dbo.sp_GTSEGUIMIENTOTRAMITES_SincronizarOportunidades', 'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_GTSEGUIMIENTOTRAMITES_SincronizarOportunidades;
GO

CREATE PROCEDURE dbo.sp_GTSEGUIMIENTOTRAMITES_SincronizarOportunidades
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF OBJECT_ID('dbo.AnalisisOportunidadTramite', 'U') IS NULL
        RETURN;

    DECLARE @insertados TABLE
    (
        sec INT,
        idOportunidad INT
    );

    INSERT INTO dbo.GTSEGUIMIENTOTRAMITES
    (
        idCliente,
        idServicio,
        idOportunidad,
        nombreRazonSocial,
        tipoTramite,
        detalle,
        valorSolicitado,
        fechaIngreso,
        tramiteNum,
        estadoCrm,
        fechaEstimadaVencimiento,
        mesAnioIngreso,
        fechaCreacion,
        fechaActualizacion
    )
    OUTPUT inserted.sec, inserted.idOportunidad INTO @insertados(sec,idOportunidad)
    SELECT
        o.ClienteId,
        o.ServicioId,
        o.Id,
        c.nombreRazonSocial,
        s.descripcion,
        'Periodo ' + RIGHT('0' + CONVERT(VARCHAR(2),o.MesDesde),2) + '/' + CONVERT(VARCHAR(4),o.AnioDesde)
            + ' a ' + RIGHT('0' + CONVERT(VARCHAR(2),o.MesHasta),2) + '/' + CONVERT(VARCHAR(4),o.AnioHasta),
        o.ValorSolicitado,
        ISNULL(o.FechaActualizacion, o.FechaCreacion),
        LTRIM(RTRIM(o.NumeroTramite)),
        'EN_SEGUIMIENTO',
        dbo.fn_GT_SumarDiasLaborables(ISNULL(o.FechaActualizacion, o.FechaCreacion),120),
        UPPER(LEFT(DATENAME(MONTH,ISNULL(o.FechaActualizacion,o.FechaCreacion)),3))
            + ' ' + CONVERT(VARCHAR(4),YEAR(ISNULL(o.FechaActualizacion,o.FechaCreacion))),
        GETDATE(),
        GETDATE()
    FROM dbo.AnalisisOportunidadTramite o
    INNER JOIN dbo.CLIENTES c ON c.codCliente = o.ClienteId
    INNER JOIN dbo.GTSERVICIOS s ON s.idServicio = o.ServicioId
    WHERE o.Estado = 'ACTIVA'
      AND NULLIF(LTRIM(RTRIM(o.NumeroTramite)), '') IS NOT NULL
      AND o.ValorSolicitado IS NOT NULL
      AND o.ValorSolicitado >= 0
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.GTSEGUIMIENTOTRAMITES st
          WHERE st.idOportunidad = o.Id
             OR (st.tramiteNum = LTRIM(RTRIM(o.NumeroTramite)) AND st.activo = 1)
      );

    INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
    SELECT sec,'INGRESO','Trámite importado automáticamente desde AnalisisOportunidadTramite.'
    FROM @insertados;

    SELECT COUNT(1) AS Importados FROM @insertados;
END;
GO
