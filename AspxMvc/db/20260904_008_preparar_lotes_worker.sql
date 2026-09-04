SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/*
Prepara lotes secuenciales de prueba para el Worker CRM.

Los registros objetivo son únicamente los importados por:
    tipo log = IMPORT_XLSX_202609

Uso recomendado:
  1) @TamanoTotal = 10   -> primera prueba, 5 normales + 5 en línea.
  2) @TamanoTotal = 50   -> segunda prueba, 25 + 25.
  3) @TamanoTotal = 100  -> tercera prueba, 50 + 50.
  4) @TamanoTotal = 0    -> TODOS los importados válidos.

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

IF OBJECT_ID('tempdb..#Seleccion') IS NOT NULL DROP TABLE #Seleccion;

;WITH Base AS
(
    SELECT
        i.*,
        ROW_NUMBER() OVER
        (
            PARTITION BY i.tramiteEnLinea
            ORDER BY i.sec
        ) AS rn
    FROM #Importados i
)
SELECT *
INTO #Seleccion
FROM Base
WHERE
    @TamanoTotal = 0
    OR (tramiteEnLinea = 1 AND rn <= @MetaEnLinea)
    OR (tramiteEnLinea = 0 AND rn <= @MetaNormal);

DECLARE @Seleccionados INT = (SELECT COUNT(*) FROM #Seleccion);

IF @TamanoTotal <> 0 AND @Seleccionados < @Meta
BEGIN
    INSERT INTO #Seleccion
    SELECT TOP (@Meta - @Seleccionados) b.*
    FROM
    (
        SELECT
            i.*,
            ROW_NUMBER() OVER(PARTITION BY i.tramiteEnLinea ORDER BY i.sec) AS rn
        FROM #Importados i
    ) b
    WHERE NOT EXISTS (SELECT 1 FROM #Seleccion s WHERE s.sec=b.sec)
    ORDER BY b.sec;
END;

SELECT
    COUNT(*) AS Seleccionados,
    SUM(CASE WHEN tramiteEnLinea=1 THEN 1 ELSE 0 END) AS EnLinea,
    SUM(CASE WHEN tramiteEnLinea=0 THEN 1 ELSE 0 END) AS Normales
FROM #Seleccion;

SELECT
    sec,
    'TRM-' + RIGHT('000000'+CONVERT(VARCHAR(12),sec),6) AS Proceso,
    nombreRazonSocial AS Cliente,
    tipoTramite,
    tramiteNum,
    CASE WHEN tramiteEnLinea=1 THEN N'EN LINEA / HISTORIAL' ELSE N'NORMAL / NOTIFICACIONES' END AS Canal,
    estadoSri,
    estadoCrm,
    activo
FROM #Seleccion
ORDER BY tramiteEnLinea DESC,sec;

IF @Ejecutar = 0
BEGIN
    PRINT 'MODO PREVISUALIZACION. Cambie @Ejecutar a 1 para preparar este lote.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    UPDATE g
    SET activo=0,
        fechaActualizacion=GETDATE()
    FROM dbo.GTSEGUIMIENTOTRAMITES g
    INNER JOIN #Importados i ON i.sec=g.sec;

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
