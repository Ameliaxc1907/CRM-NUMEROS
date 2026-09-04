SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/*
Prepara lotes SECUENCIALES de prueba para el Worker CRM.

Registros objetivo: únicamente los importados desde el Excel y marcados en log como:
    IMPORT_XLSX_202609

Uso recomendado:
  1) @TamanoTotal = 10   -> 10 trámites nuevos.
  2) @TamanoTotal = 50   -> 50 trámites nuevos, sin repetir los 10 anteriores.
  3) @TamanoTotal = 100  -> 100 trámites nuevos, sin repetir los anteriores.
  4) @TamanoTotal = 0    -> todos los importados aún pendientes.

Mezcla de los lotes parciales:
- 50% trámites en línea / Historial (Reclamo de Renta).
- Aproximadamente 25% devoluciones Tercera Edad/Discapacidad.
- Aproximadamente 25% otros trámites normales.

SEGURIDAD:
- @Ejecutar = 0: PREVISUALIZA y no modifica nada.
- @Ejecutar = 1: desactiva los demás trámites de ESTA importación y activa/reset solo el lote elegido.
- @SoloPendientes = 1: excluye los trámites que ya tuvieron ultimaRevision, evitando repetir lotes anteriores.
- NO toca trámites ajenos a la importación Excel.
- Las comparaciones de texto usan COLLATE DATABASE_DEFAULT para evitar conflictos entre
  SQL_Latin1_General_CP1_CI_AS y Modern_Spanish_CI_AS.
*/

DECLARE @Ejecutar BIT = 0;
DECLARE @TamanoTotal INT = 10;       -- 10, 50, 100 o 0 = todos los pendientes.
DECLARE @SoloPendientes BIT = 1;     -- 1 = no repetir trámites ya procesados.
DECLARE @TipoLog NVARCHAR(40) = N'IMPORT_XLSX_202609';

IF @TamanoTotal < 0
    THROW 50001, 'TamanoTotal no puede ser negativo.', 1;

IF OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITES','U') IS NULL
    THROW 50002, 'No existe dbo.GTSEGUIMIENTOTRAMITES.', 1;

IF OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITESLOG','U') IS NULL
    THROW 50003, 'No existe dbo.GTSEGUIMIENTOTRAMITESLOG.', 1;

IF OBJECT_ID('tempdb..#TodosImportados') IS NOT NULL DROP TABLE #TodosImportados;
SELECT DISTINCT
    g.sec + 0 AS sec,
    g.tramiteNum,
    g.nombreRazonSocial,
    g.tipoTramite,
    ISNULL(g.tramiteEnLinea,0) AS tramiteEnLinea,
    g.estadoSri,
    g.estadoCrm,
    g.ultimaRevision,
    g.ultimoError,
    g.activo
INTO #TodosImportados
FROM dbo.GTSEGUIMIENTOTRAMITES g
WHERE EXISTS
(
    SELECT 1
    FROM dbo.GTSEGUIMIENTOTRAMITESLOG l
    WHERE l.idSeguimiento=g.sec
      AND l.tipo COLLATE DATABASE_DEFAULT = @TipoLog COLLATE DATABASE_DEFAULT
);

IF NOT EXISTS (SELECT 1 FROM #TodosImportados)
BEGIN
    PRINT 'No existen trámites importados con el marcador ' + @TipoLog + '.';
    RETURN;
END;

IF OBJECT_ID('tempdb..#Disponibles') IS NOT NULL DROP TABLE #Disponibles;
SELECT
    t.*,
    CASE
        WHEN t.tramiteEnLinea=1 THEN N'EN_LINEA'
        WHEN UPPER(ISNULL(t.tipoTramite,N'')) COLLATE DATABASE_DEFAULT LIKE N'%DEVOLUCION IVA TERCERA EDAD%'
          OR UPPER(ISNULL(t.tipoTramite,N'')) COLLATE DATABASE_DEFAULT LIKE N'%DEVOLUCION IVA DISCAPACITADOS%'
            THEN N'DEVOLUCION'
        ELSE N'NORMAL'
    END COLLATE DATABASE_DEFAULT AS Categoria
INTO #Disponibles
FROM #TodosImportados t
WHERE @SoloPendientes=0 OR t.ultimaRevision IS NULL;

DECLARE @TotalImportados INT = (SELECT COUNT(*) FROM #TodosImportados);
DECLARE @TotalDisponibles INT = (SELECT COUNT(*) FROM #Disponibles);

IF @TotalDisponibles=0
BEGIN
    SELECT @TotalImportados AS TotalImportados, 0 AS Pendientes;
    PRINT 'Todos los trámites importados ya tuvieron una revisión. Use @SoloPendientes=0 únicamente si desea repetir casos.';
    RETURN;
END;

DECLARE @Meta INT = CASE
    WHEN @TamanoTotal=0 OR @TamanoTotal>@TotalDisponibles THEN @TotalDisponibles
    ELSE @TamanoTotal
END;

DECLARE @MetaEnLinea INT = CASE WHEN @TamanoTotal=0 THEN @TotalDisponibles ELSE @Meta/2 END;
DECLARE @MetaNormal INT = @Meta-CASE WHEN @TamanoTotal=0 THEN 0 ELSE @MetaEnLinea END;
DECLARE @MetaDevolucion INT = CASE WHEN @TamanoTotal=0 THEN @TotalDisponibles ELSE @MetaNormal/2 END;
DECLARE @MetaNormalOtro INT = CASE WHEN @TamanoTotal=0 THEN @TotalDisponibles ELSE @Meta-@MetaEnLinea-@MetaDevolucion END;

IF OBJECT_ID('tempdb..#Seleccion') IS NOT NULL DROP TABLE #Seleccion;
SELECT TOP 0 * INTO #Seleccion FROM #Disponibles;

IF @TamanoTotal=0
BEGIN
    INSERT INTO #Seleccion SELECT * FROM #Disponibles;
END
ELSE
BEGIN
    INSERT INTO #Seleccion
    SELECT TOP (@MetaEnLinea) *
    FROM #Disponibles
    WHERE Categoria=N'EN_LINEA'
    ORDER BY sec;

    INSERT INTO #Seleccion
    SELECT TOP (@MetaDevolucion) d.*
    FROM #Disponibles d
    WHERE d.Categoria=N'DEVOLUCION'
      AND NOT EXISTS (SELECT 1 FROM #Seleccion s WHERE s.sec=d.sec)
    ORDER BY
      CASE WHEN UPPER(ISNULL(d.tipoTramite,N'')) COLLATE DATABASE_DEFAULT LIKE N'%DISCAPACITADOS%' THEN 0 ELSE 1 END,
      d.sec;

    INSERT INTO #Seleccion
    SELECT TOP (@MetaNormalOtro) d.*
    FROM #Disponibles d
    WHERE d.Categoria=N'NORMAL'
      AND NOT EXISTS (SELECT 1 FROM #Seleccion s WHERE s.sec=d.sec)
    ORDER BY d.sec;

    DECLARE @Seleccionados INT=(SELECT COUNT(*) FROM #Seleccion);
    IF @Seleccionados<@Meta
    BEGIN
        INSERT INTO #Seleccion
        SELECT TOP (@Meta-@Seleccionados) d.*
        FROM #Disponibles d
        WHERE NOT EXISTS (SELECT 1 FROM #Seleccion s WHERE s.sec=d.sec)
        ORDER BY d.sec;
    END;
END;

SELECT
    @TotalImportados AS TotalImportadosExcel,
    @TotalDisponibles AS PendientesAntesDelLote,
    COUNT(*) AS Seleccionados,
    SUM(CASE WHEN Categoria=N'EN_LINEA' THEN 1 ELSE 0 END) AS EnLinea,
    SUM(CASE WHEN Categoria=N'DEVOLUCION' THEN 1 ELSE 0 END) AS DevolucionesEspeciales,
    SUM(CASE WHEN Categoria=N'NORMAL' THEN 1 ELSE 0 END) AS NormalesOtros
FROM #Seleccion;

SELECT
    sec,
    N'TRM-'+RIGHT(N'000000'+CONVERT(NVARCHAR(12),sec),6) AS Proceso,
    nombreRazonSocial AS Cliente,
    tipoTramite,
    tramiteNum,
    CASE Categoria
        WHEN N'EN_LINEA' THEN N'EN LINEA / HISTORIAL'
        WHEN N'DEVOLUCION' THEN N'DEVOLUCION / RESOLUCION DE IMPUESTOS'
        ELSE N'NORMAL / NOTIFICACIONES'
    END AS Canal,
    estadoSri,
    estadoCrm,
    ultimaRevision,
    ultimoError,
    activo
FROM #Seleccion
ORDER BY
    CASE Categoria WHEN N'EN_LINEA' THEN 0 WHEN N'DEVOLUCION' THEN 1 ELSE 2 END,
    sec;

IF @Ejecutar=0
BEGIN
    PRINT 'MODO PREVISUALIZACION: no se modificó ningún registro. Revise el lote y cambie @Ejecutar a 1 para habilitarlo.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    /* Aislar la prueba: solo afecta registros de esta importación. */
    UPDATE g
    SET activo=0,
        fechaActualizacion=GETDATE()
    FROM dbo.GTSEGUIMIENTOTRAMITES g
    INNER JOIN #TodosImportados i ON i.sec=g.sec;

    /* Reset del lote elegido. */
    UPDATE g
    SET estadoSri=NULL,
        estadoCrm=N'EN_SEGUIMIENTO',
        nroProvidencia=NULL,
        pdfProvidencia=NULL,
        fechaLimite=NULL,
        fechaIngresoSri=NULL,
        nroContestacion=NULL,
        pdfContestacion=NULL,
        fechaContestacion=NULL,
        valorAprobado=NULL,
        valorAprobadoIntereses=NULL,
        idFormaPago=NULL,
        formaPago=NULL,
        fechaAcreditacionFinal=NULL,
        mesAprobacion=NULL,
        ultimaRevision=NULL,
        ultimaRevisionExitosa=NULL,
        ultimoError=NULL,
        intentosFallidos=0,
        activo=1,
        fechaActualizacion=GETDATE()
    FROM dbo.GTSEGUIMIENTOTRAMITES g
    INNER JOIN #Seleccion s ON s.sec=g.sec;

    INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG
    (idSeguimiento,fecha,tipo,estadoAnterior,estadoNuevo,mensaje)
    SELECT
        s.sec,
        GETDATE(),
        N'LOTE_PRUEBA',
        NULL,
        N'EN_SEGUIMIENTO',
        N'Trámite habilitado para lote secuencial del Worker. Tamaño solicitado: '+
        CASE WHEN @TamanoTotal=0 THEN N'TODOS LOS PENDIENTES' ELSE CONVERT(NVARCHAR(20),@TamanoTotal) END+
        N'; canal: '+s.Categoria+N'.'
    FROM #Seleccion s;

    COMMIT TRANSACTION;

    SELECT
        COUNT(*) AS ActivosPreparados,
        SUM(CASE WHEN s.Categoria=N'EN_LINEA' THEN 1 ELSE 0 END) AS EnLinea,
        SUM(CASE WHEN s.Categoria=N'DEVOLUCION' THEN 1 ELSE 0 END) AS DevolucionesEspeciales,
        SUM(CASE WHEN s.Categoria=N'NORMAL' THEN 1 ELSE 0 END) AS NormalesOtros
    FROM dbo.GTSEGUIMIENTOTRAMITES g
    INNER JOIN #Seleccion s ON s.sec=g.sec
    WHERE g.activo=1;

    PRINT 'Lote preparado. Ya puede ejecutar Revisar trámites ahora.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
