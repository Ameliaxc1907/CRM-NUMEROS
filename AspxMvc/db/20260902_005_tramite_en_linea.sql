SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/*
Distingue trámites normales de trámites ingresados en línea.
- AnalisisOportunidadTramite: captura el dato al registrar número/valor.
- GTSEGUIMIENTOTRAMITES: conserva el dato operativo para que el Worker seleccione
  el flujo correcto sin volver a consultar la oportunidad.

Seguro para bases existentes: todos los registros previos quedan como trámite normal.
*/

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.AnalisisOportunidadTramite', N'U') IS NOT NULL
       AND COL_LENGTH('dbo.AnalisisOportunidadTramite', 'TramiteEnLinea') IS NULL
    BEGIN
        ALTER TABLE dbo.AnalisisOportunidadTramite
        ADD TramiteEnLinea BIT NOT NULL
            CONSTRAINT DF_AnalisisOportunidadTramite_TramiteEnLinea DEFAULT(0);
    END;

    IF OBJECT_ID(N'dbo.GTSEGUIMIENTOTRAMITES', N'U') IS NOT NULL
       AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'tramiteEnLinea') IS NULL
    BEGIN
        ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES
        ADD tramiteEnLinea BIT NOT NULL
            CONSTRAINT DF_GTSEGUIMIENTOTRAMITES_tramiteEnLinea DEFAULT(0);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/*
Propaga el indicador hacia Seguimiento cuando la oportunidad cambia. Esto cubre
incluso instalaciones donde el puente se haya creado antes de esta migración.
*/
IF OBJECT_ID(N'dbo.trg_AnalisisOportunidadTramite_PropagarTipoSeguimiento', N'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_AnalisisOportunidadTramite_PropagarTipoSeguimiento;
GO

EXEC(N'
CREATE TRIGGER dbo.trg_AnalisisOportunidadTramite_PropagarTipoSeguimiento
ON dbo.AnalisisOportunidadTramite
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF COL_LENGTH(''dbo.GTSEGUIMIENTOTRAMITES'',''tramiteEnLinea'') IS NULL RETURN;

    UPDATE st
       SET st.tramiteEnLinea=ISNULL(i.TramiteEnLinea,0),
           st.fechaActualizacion=GETDATE()
    FROM dbo.GTSEGUIMIENTOTRAMITES st
    INNER JOIN inserted i ON i.Id=st.idOportunidad;
END
');
GO

/*
Actualiza el procedimiento puente si ya existe. De esta forma cualquier sincronización
manual/automática conserva también el indicador TramiteEnLinea.
*/
IF OBJECT_ID(N'dbo.sp_GTSEGUIMIENTOTRAMITES_SincronizarOportunidades', N'P') IS NOT NULL
BEGIN
    EXEC(N'
ALTER PROCEDURE dbo.sp_GTSEGUIMIENTOTRAMITES_SincronizarOportunidades
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF OBJECT_ID(''dbo.AnalisisOportunidadTramite'', ''U'') IS NULL
       OR COL_LENGTH(''dbo.AnalisisOportunidadTramite'', ''TramiteEnLinea'') IS NULL
       OR COL_LENGTH(''dbo.GTSEGUIMIENTOTRAMITES'', ''tramiteEnLinea'') IS NULL
        RETURN;

    DECLARE @insertados TABLE(sec INT,idOportunidad INT);

    INSERT INTO dbo.GTSEGUIMIENTOTRAMITES
    (
        idCliente,idServicio,idOportunidad,nombreRazonSocial,tipoTramite,detalle,
        valorSolicitado,fechaIngreso,tramiteNum,tramiteEnLinea,estadoCrm,
        fechaEstimadaVencimiento,mesAnioIngreso,fechaCreacion,fechaActualizacion
    )
    OUTPUT inserted.sec,inserted.idOportunidad INTO @insertados(sec,idOportunidad)
    SELECT
        o.ClienteId,o.ServicioId,o.Id,c.nombreRazonSocial,s.descripcion,
        ''Periodo '' + RIGHT(''0'' + CONVERT(VARCHAR(2),o.MesDesde),2) + ''/'' + CONVERT(VARCHAR(4),o.AnioDesde)
          + '' a '' + RIGHT(''0'' + CONVERT(VARCHAR(2),o.MesHasta),2) + ''/'' + CONVERT(VARCHAR(4),o.AnioHasta),
        o.ValorSolicitado,ISNULL(o.FechaActualizacion,o.FechaCreacion),LTRIM(RTRIM(o.NumeroTramite)),
        ISNULL(o.TramiteEnLinea,0),''EN_SEGUIMIENTO'',
        dbo.fn_GT_SumarDiasLaborables(ISNULL(o.FechaActualizacion,o.FechaCreacion),120),
        UPPER(LEFT(DATENAME(MONTH,ISNULL(o.FechaActualizacion,o.FechaCreacion)),3))
          + '' '' + CONVERT(VARCHAR(4),YEAR(ISNULL(o.FechaActualizacion,o.FechaCreacion))),
        GETDATE(),GETDATE()
    FROM dbo.AnalisisOportunidadTramite o
    INNER JOIN dbo.CLIENTES c ON c.codCliente=o.ClienteId
    INNER JOIN dbo.GTSERVICIOS s ON s.idServicio=o.ServicioId
    WHERE o.Estado=''ACTIVA''
      AND NULLIF(LTRIM(RTRIM(o.NumeroTramite)),'''') IS NOT NULL
      AND o.ValorSolicitado IS NOT NULL
      AND o.ValorSolicitado>=0
      AND NOT EXISTS
      (
        SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITES st
        WHERE st.idOportunidad=o.Id
           OR (st.tramiteNum=LTRIM(RTRIM(o.NumeroTramite)) AND st.activo=1)
      );

    INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
    SELECT sec,''INGRESO'',''Trámite importado automáticamente desde AnalisisOportunidadTramite.''
    FROM @insertados;

    SELECT COUNT(1) AS Importados FROM @insertados;
END
');
END;
GO
