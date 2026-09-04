/*
    SCRIPT SOLO PARA PRUEBAS DEL WORKER DE SEGUIMIENTO DE TRAMITES
    ---------------------------------------------------------------
    Permite volver a ejecutar el Worker sobre los mismos tramites sin borrar:
      - cliente
      - numero de tramite SRI
      - tipo de tramite
      - indicador TramiteEnLinea
      - relacion con oportunidad/servicio

    IMPORTANTE:
    - No ejecutar en produccion sin revisar primero el filtro.
    - Por defecto NO modifica nada hasta cambiar @Ejecutar = 1.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Ejecutar BIT = 0;              -- Cambiar a 1 para aplicar el reset.
DECLARE @NumeroTramite VARCHAR(100) = NULL; -- NULL = todos. Ej: '1170120260855131'
DECLARE @SoloActivos BIT = 0;            -- 1 = solo los que actualmente estan activos.
DECLARE @Reactivar BIT = 1;              -- 1 = deja activo=1 para que el Worker los tome.
DECLARE @BorrarDocumentos BIT = 1;       -- 1 = limpia referencias a PDFs/resultados descargados.

IF OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITES','U') IS NULL
BEGIN
    THROW 50001, 'No existe dbo.GTSEGUIMIENTOTRAMITES.', 1;
END;

PRINT 'Registros que serian reiniciados:';
SELECT
    sec,
    tramiteNum,
    nombreRazonSocial,
    tipoTramite,
    tramiteEnLinea,
    estadoSri,
    estadoCrm,
    activo,
    ultimaRevision,
    ultimoError
FROM dbo.GTSEGUIMIENTOTRAMITES
WHERE (@NumeroTramite IS NULL OR LTRIM(RTRIM(tramiteNum)) = LTRIM(RTRIM(@NumeroTramite)))
  AND (@SoloActivos = 0 OR activo = 1)
ORDER BY sec;

IF @Ejecutar = 0
BEGIN
    PRINT 'MODO VISTA PREVIA: no se modifico ningun registro. Cambie @Ejecutar a 1 para aplicar.';
    RETURN;
END;

BEGIN TRANSACTION;

DECLARE @Afectados TABLE
(
    sec INT,
    estadoAnterior VARCHAR(50),
    activoAnterior BIT
);

UPDATE s
SET
    estadoSri = NULL,
    estadoCrm = 'EN_SEGUIMIENTO',
    nroProvidencia = CASE WHEN @BorrarDocumentos = 1 THEN NULL ELSE nroProvidencia END,
    pdfProvidencia = CASE WHEN @BorrarDocumentos = 1 THEN NULL ELSE pdfProvidencia END,
    fechaLimite = CASE WHEN @BorrarDocumentos = 1 THEN NULL ELSE fechaLimite END,
    fechaIngresoSri = CASE WHEN @BorrarDocumentos = 1 THEN NULL ELSE fechaIngresoSri END,
    nroContestacion = CASE WHEN @BorrarDocumentos = 1 THEN NULL ELSE nroContestacion END,
    pdfContestacion = CASE WHEN @BorrarDocumentos = 1 THEN NULL ELSE pdfContestacion END,
    fechaContestacion = CASE WHEN @BorrarDocumentos = 1 THEN NULL ELSE fechaContestacion END,
    valorAprobado = CASE WHEN @BorrarDocumentos = 1 THEN NULL ELSE valorAprobado END,
    valorAprobadoIntereses = CASE WHEN @BorrarDocumentos = 1 THEN NULL ELSE valorAprobadoIntereses END,
    formaPago = CASE WHEN @BorrarDocumentos = 1 THEN NULL ELSE formaPago END,
    fechaAcreditacionFinal = CASE WHEN @BorrarDocumentos = 1 THEN NULL ELSE fechaAcreditacionFinal END,
    mesAprobacion = CASE WHEN @BorrarDocumentos = 1 THEN NULL ELSE mesAprobacion END,
    ultimaRevision = NULL,
    ultimaRevisionExitosa = NULL,
    ultimoError = NULL,
    intentosFallidos = 0,
    activo = CASE WHEN @Reactivar = 1 THEN 1 ELSE activo END,
    fechaActualizacion = GETDATE()
OUTPUT deleted.sec, deleted.estadoCrm, deleted.activo
INTO @Afectados(sec, estadoAnterior, activoAnterior)
FROM dbo.GTSEGUIMIENTOTRAMITES s
WHERE (@NumeroTramite IS NULL OR LTRIM(RTRIM(s.tramiteNum)) = LTRIM(RTRIM(@NumeroTramite)))
  AND (@SoloActivos = 0 OR s.activo = 1);

IF OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITESLOG','U') IS NOT NULL
BEGIN
    INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG
    (
        idSeguimiento,
        fecha,
        tipo,
        estadoAnterior,
        estadoNuevo,
        mensaje
    )
    SELECT
        a.sec,
        GETDATE(),
        'RESET_PRUEBAS',
        a.estadoAnterior,
        'EN_SEGUIMIENTO',
        'Reinicio manual para volver a probar el Worker. Activo anterior=' +
        CONVERT(VARCHAR(5), a.activoAnterior) +
        '; activo nuevo=' + CONVERT(VARCHAR(5), CASE WHEN @Reactivar = 1 THEN 1 ELSE a.activoAnterior END) + '.'
    FROM @Afectados a;
END;

COMMIT TRANSACTION;

PRINT 'Reset aplicado correctamente.';
SELECT COUNT(1) AS TramitesReiniciados FROM @Afectados;
