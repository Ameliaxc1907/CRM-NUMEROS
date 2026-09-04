SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/*
Prepara lotes secuenciales de prueba para el Worker CRM.

Los registros objetivo son únicamente los importados por:
    tipo log = IMPORT_XLSX_202609

Uso recomendado:
  1) @TamanoTotal = 10   -> primera prueba.
  2) @TamanoTotal = 50   -> segunda prueba.
  3) @TamanoTotal = 100  -> tercera prueba.
  4) @TamanoTotal = 0    -> TODOS los importados válidos.

Para lotes parciales intenta mezclar:
- 50% trámites en línea / Historial (Reclamo de Renta).
- Del 50% normal, aproximadamente la mitad son devoluciones de tercera edad/discapacidad
  para probar "Resolución de Devolución de Impuestos" desde la primera corrida.
- El resto son trámites normales de los cuatro tipos ya soportados.

Si una categoría no tiene suficientes registros, completa el faltante con cualquier
trámite importado disponible.

SEGURIDAD:
- @Ejecutar = 0: previsualiza.
- @Ejecutar = 1: desactiva todos los importados y activa/reset únicamente el lote elegido.
- NO toca trámites que no provengan de esta importación.
*/

DECLARE @Ejecutar BIT = 0;
DECLARE @TamanoTotal INT = 10; -- 10, 50, 100 o 0 = todos.
DECLARE @TipoLog NVARCHAR(40) = N'IMPORT_XLSX_202609';

IF @TamanoTotal < 0
    THROW 50001, 'TamanoTotal no puede ser negativo.', 1;

IF OBJECT_ID('tempdb..#Importados') IS NOT NULL DROP TABLE #Importados;
SELECT DISTINCT
    g.sec,
    g.tramiteNum,
    g.nombreRazonSocial,
    g.tipoTramite,
    g.tramiteEnLinea,
    g.estadoSri,
    g.estadoCrm,
    g.activo
INTO #Importados
FROM dbo.GTSEGUIMIENTOTRAMITES g
WHERE EXISTS
(
    SELECT 1
    FROM dbo.GTSEGUIMIENTOTRAMITESLOG l
    WHERE l.idSeguimiento = g.sec
      AND l.tipo = @TipoLog
);

IF NOT EXISTS (SELECT 1 FROM #Importados)
BEGIN
    PRINT 'No existen trámites importados con el marcador ' + @TipoLog + '.';
    RETURN;
END;

DECLARE @TotalDisponibles INT = (SELECT COUNT(*) FROM #Importados);
DECLARE @Meta INT = CASE WHEN @TamanoTotal = 0 OR @TamanoTotal > @TotalDisponibles
                         THEN @TotalDisponibles ELSE @TamanoTotal END;
DECLARE @MetaEnLinea INT = @Meta / 2;
DECLARE @MetaNormal INT = @Meta - @MetaEnLinea;
DECLARE @MetaDevolucion INT = CASE WHEN @MetaNormal >= 2 THEN @MetaNormal / 2 ELSE @MetaNormal END;
DECLARE @MetaNormalOtro INT = @MetaNormal - @MetaDevolucion;

IF OBJECT_ID('tempdb..#Seleccion') IS NOT NULL DROP TABLE #Seleccion;
SELECT TOP 0 * INTO #Seleccion FROM #Importados;

IF @TamanoTotal = 0
BEGIN
    INSERT INTO #Seleccion SELECT * FROM #Importados;
END
ELSE
BEGIN
    /* 1. Reclamos de renta marcados como en línea. */
    INSERT INTO #Seleccion
    SELECT TOP (@MetaEnLinea) *
    FROM #Importados
    WHERE tramiteEnLinea=1
    ORDER BY sec;

    /* 2. Devoluciones normales: deben buscar Resolución de Devolución de Impuestos. */
    INSERT INTO #Seleccion
    SELECT TOP (@MetaDevolucion) i.*
    FROM #Importados i
    WHERE i.tramiteEnLinea=0
      AND (
          UPPER(ISNULL(i.tipoTramite,'')) COLLATE Latin1_General_100_CI_AI LIKE '%DEVOLUCION IVA TERCERA EDAD%'
          OR UPPER(ISNULL(i.tipoTramite,'')) COLLATE Latin1_General_100_CI_AI LIKE '%DEVOLUCION IVA DISCAPACITADOS%'
      )
      AND NOT EXISTS (SELECT 1 FROM #Seleccion s WHERE s.sec=i.sec)
    ORDER BY
      CASE WHEN UPPER(ISNULL(i.tipoTramite,'')) COLLATE Latin1_General_100_CI_AI LIKE '%DISCAPACITADOS%' THEN 0 ELSE 1 END,
      i.sec;

    /* 3. Otros trámites normales. */
    INSERT INTO #Seleccion
    SELECT TOP (@MetaNormalOtro) i.*
    FROM #Importados i
    WHERE i.tramiteEnLinea=0
      AND NOT (
          UPPER(ISNULL(i.tipoTramite,'')) COLLATE Latin1_General_100_CI_AI LIKE '%DEVOLUCION IVA TERCERA EDAD%'
          OR UPPER(ISNULL(i.tipoTramite,'')) COLLATE Latin1_General_100_CI_AI LIKE '%DEVOLUCION IVA DISCAPACITADOS%'
      )
      AND NOT EXISTS (SELECT 1 FROM #Seleccion s WHERE s.sec=i.sec)
    ORDER BY i.sec;

    /* Completar cualquier cupo faltante sin duplicar registros. */
    DECLARE @Seleccionados INT = (SELECT COUNT(*) FROM #Seleccion);
    IF @Seleccionados < @Meta
    BEGIN
        INSERT INTO #Seleccion
        SELECT TOP (@Meta - @Seleccionados) i.*
        FROM #Importados i
        WHERE NOT EXISTS (SELECT 1 FROM #Seleccion s WHERE s.sec=i.sec)
        ORDER BY i.sec;
    END;
END;

SELECT
    COUNT(*) AS Seleccionados,
    SUM(CASE WHEN tramiteEnLinea=1 THEN 1 ELSE 0 END) AS EnLinea,
    SUM(CASE WHEN tramiteEnLinea=0 AND (
        UPPER(ISNULL(tipoTramite,'')) COLLATE Latin1_General_100_CI_AI LIKE '%DEVOLUCION IVA TERCERA EDAD%'
        OR UPPER(ISNULL(tipoTramite,'')) COLLATE Latin1_General_100_CI_AI LIKE '%DEVOLUCION IVA DISCAPACITADOS%'
    ) THEN 1 ELSE 0 END) AS DevolucionesEspeciales,
    SUM(CASE WHEN tramiteEnLinea=0 AND NOT (
        UPPER(ISNULL(tipoTramite,'')) COLLATE Latin1_General_100_CI_AI LIKE '%DEVOLUCION IVA TERCERA EDAD%'
        OR UPPER(ISNULL(tipoTramite,'')) COLLATE Latin1_General_100_CI_AI LIKE '%DEVOLUCION IVA DISCAPACITADOS%'
    ) THEN 1 ELSE 0 END) AS NormalesOtros
FROM #Seleccion;

SELECT
    sec,
    'TRM-' + RIGHT('000000'+CONVERT(VARCHAR(12),sec),6) AS Proceso,
    nombreRazonSocial AS Cliente,
    tipoTramite,
    tramiteNum,
    CASE
        WHEN tramiteEnLinea=1 THEN N'EN LINEA / HISTORIAL'
        WHEN UPPER(ISNULL(tipoTramite,'')) COLLATE Latin1_General_100_CI_AI LIKE '%DEVOLUCION IVA TERCERA EDAD%'
          OR UPPER(ISNULL(tipoTramite,'')) COLLATE Latin1_General_100_CI_AI LIKE '%DEVOLUCION IVA DISCAPACITADOS%'
          THEN N'DEVOLUCION / RESOLUCION DE IMPUESTOS'
        ELSE N'NORMAL / NOTIFICACIONES'
    END AS Canal,
    estadoSri,
    estadoCrm,
    activo
FROM #Seleccion
ORDER BY
    CASE WHEN tramiteEnLinea=1 THEN 0
         WHEN UPPER(ISNULL(tipoTramite,'')) COLLATE Latin1_General_100_CI_AI LIKE '%DEVOLUCION IVA DISCAPACITADOS%' THEN 1
         WHEN UPPER(ISNULL(tipoTramite,'')) COLLATE Latin1_General_100_CI_AI LIKE '%DEVOLUCION IVA TERCERA EDAD%' THEN 2
         ELSE 3 END,
    sec;

IF @Ejecutar = 0
BEGIN
    PRINT 'MODO PREVISUALIZACION. Cambie @Ejecutar a 1 para preparar este lote.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    /* Aísla la prueba: todos los importados quedan inactivos. */
    UPDATE g
    SET activo=0,
        fechaActualizacion=GETDATE()
    FROM dbo.GTSEGUIMIENTOTRAMITES g
    INNER JOIN #Importados i ON i.sec=g.sec;

    /* Reinicia solo el lote elegido. No toca cliente, número, tipo ni canal. */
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
        ultimaRevision=NULL,
        ultimaRevisionExitosa=NULL,
        ultimoError=NULL,
        intentosFallidos=0,
        activo=1,
        fechaActualizacion=GETDATE()
    FROM dbo.GTSEGUIMIENTOTRAMITES g
    INNER JOIN #Seleccion s ON s.sec=g.sec;

    INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG
    (idSeguimiento,tipo,estadoAnterior,estadoNuevo,mensaje)
    SELECT
        s.sec,
        N'LOTE_PRUEBA',
        NULL,
        N'EN_SEGUIMIENTO',
        N'Trámite preparado para lote secuencial del Worker. Tamaño solicitado: ' +
        CASE WHEN @TamanoTotal=0 THEN N'TODOS' ELSE CONVERT(NVARCHAR(20),@TamanoTotal) END + N'.'
    FROM #Seleccion s;

    COMMIT TRANSACTION;

    SELECT
        COUNT(*) AS ActivosPreparados,
        SUM(CASE WHEN g.tramiteEnLinea=1 THEN 1 ELSE 0 END) AS EnLinea,
        SUM(CASE WHEN g.tramiteEnLinea=0 THEN 1 ELSE 0 END) AS Normales
    FROM dbo.GTSEGUIMIENTOTRAMITES g
    INNER JOIN #Seleccion s ON s.sec=g.sec
    WHERE g.activo=1;

    PRINT 'Lote preparado. Ahora puede ejecutar Revisar trámites ahora.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
