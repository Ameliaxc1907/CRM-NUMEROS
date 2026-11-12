SET NOCOUNT ON;
BEGIN TRANSACTION;

UPDATE dbo.CLIENTES
SET fechaIngreso = '2026-11-12',
    origen = 1,
    tipo_cliente = 1,
    idVendedor = 54
WHERE codCliente = 5437;

UPDATE dbo.GTCLIENTESSERVICIOS
SET estadoEliminado = 'SI',
    estado = 'ELIMINADO'
WHERE sec = 3152;

UPDATE dbo.GTCLIENTESSERVICIOS
SET estadoProceso = 6,
    estado = 'PROCESADO',
    proceso = '1027',
    condicionesPago = '1',
    estadoAprobado = 'APROBADO',
    aprobacion = 'NO REQUIERE APROBACION',
    idVendedor1 = 54,
    idEjecutivoCuenta = 54,
    fechaVenta = '2026-11-12',
    EsVentaDevoluciones = 1,
    ObligadoContabilidadIva = 0,
    valor = 3600.00,
    total = 3600.00,
    valorReclamo = 3600.00
WHERE sec = 3153;

COMMIT TRANSACTION;
