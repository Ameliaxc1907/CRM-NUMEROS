SELECT CLIENTES.codCliente,nombreRazonSocial as CLIENTE, CLIENTES.numeroIdentificacion, ISNULL((SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE GTTELEFONOSPARAM.idCliente = CLIENTES.codCliente and estado = 'true' ORDER BY sec), '') as telefono,
GTPUNTOVENTAPARAM.descripcion, tipocliente.tcl_descripcion, CLIENTES.fechaIngreso,
CASE WHEN CLIENTES.estado = 'A' THEN 'Activo' ELSE 'Inactivo' END AS estado,
CASE WHEN CLIENTES.estado = 'A' THEN 'status-chip status-chip-active' ELSE 'status-chip status-chip-inactive' END AS estadoCss,
CLIENTES.grupo, (select count(sec) from GTCLIENTEPERIODSERV where GTCLIENTEPERIODSERV.idCliente = CLIENTES.codCliente and estado = 'true') as serviciosActivos,
(select count(sec) from GTCLIENTESSERVICIOS where GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente and estado <> 'ELIMINADO' and ISNULL(estadoAprobado,'') <> 'APROBADO') as pendientesCliente,
ISNULL((select sum(total) from GTCLIENTESSERVICIOS where GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente and estado <> 'ELIMINADO'), 0) as valorCliente,
VENDEDOR.nombre AS VENDEDOR, ISNULL
((SELECT Usuario.usu_nombre
FROM GTEJECUTIVOCUENTA INNER JOIN
Usuario ON GTEJECUTIVOCUENTA.idUsuario = Usuario.usu_secuencial
WHERE(GTEJECUTIVOCUENTA.idEjecutivoCuenta = CLIENTES.idEjecutivoCuenta)), '') AS ejecutivoCuenta,
fechaDeclaracionSRI, fechaDeclaracionMun FROM CLIENTES LEFT OUTER JOIN
GTPUNTOVENTAPARAM ON GTPUNTOVENTAPARAM.idPuntoVenta = CLIENTES.origen LEFT OUTER JOIN
VENDEDOR ON CLIENTES.idVendedor = VENDEDOR.sec LEFT OUTER JOIN
TIPOCLIENTE ON CLIENTES.tipo_cliente = TIPOCLIENTE.tcl_sec WHERE CLIENTES.codCliente > 0 AND CLIENTES.numeroIdentificacion LIKE '%0999999003001%'
ORDER BY CLIENTES.fechaIngreso DESC;
