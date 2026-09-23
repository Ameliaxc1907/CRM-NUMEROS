SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM dbo.GTESTADOPROCESO WHERE idEstadoProc = 10)
BEGIN
    INSERT INTO dbo.GTESTADOPROCESO (idEstadoProc, descripcion, estado)
    VALUES (10, 'FACTURACION ELECTRONICA', 1);
END
ELSE
BEGIN
    UPDATE dbo.GTESTADOPROCESO
    SET descripcion = 'FACTURACION ELECTRONICA', estado = 1
    WHERE idEstadoProc = 10;
END;

UPDATE venta
SET venta.estado = 'PROCESADO',
    venta.estadoProceso = 10,
    venta.asignacionUsuario = NULL,
    venta.fechaAnalisis = NULL
FROM dbo.GTCLIENTESSERVICIOS venta
INNER JOIN dbo.GTSERVICIOS servicio ON servicio.idServicio = venta.idServicio
WHERE servicio.descripcion COLLATE Latin1_General_CI_AI IN ('FACTURACION ELECTRONICA', 'FIRMA ELECTRONICA')
  AND UPPER(LTRIM(RTRIM(ISNULL(venta.estado, '')))) NOT IN ('COTIZACION', 'ELIMINADO')
  AND ISNULL(venta.estadoEliminado, 'NO') <> 'SI'
  AND ISNULL(venta.estadoProceso, 0) <> 1;

COMMIT TRANSACTION;
