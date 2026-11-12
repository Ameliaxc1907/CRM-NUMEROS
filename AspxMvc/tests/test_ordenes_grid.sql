SELECT O.Id AS OrdenId,V.sec AS VentaId,V.proceso AS Proceso,V.NumCotizacion,
       ISNULL(Vendedor.Nombre,'Sin asignar') AS Vendedor,
       ISNULL(Ejecutivo.usu_nombre,'Sin asignar') AS Ejecutivo,
       V.FechaVenta AS Ingreso,V.FechaEntrega AS EntregaMax,
       ISNULL(C.codigo,'') AS Codigo,C.nombreRazonSocial AS Cliente,
       S.descripcion AS Servicio,V.Detalle,V.Especificaciones,ISNULL(V.valorReclamo,0) AS ValorSolicitado,
       O.FechaDesde,O.FechaHasta,O.Estado,V.estadoProceso,V.asignacionUsuario
FROM GTORDENESDEVOLUCIONES O WITH (NOLOCK)
INNER JOIN GTCLIENTESSERVICIOS V WITH (NOLOCK) ON V.sec=O.VentaId
INNER JOIN CLIENTES C WITH (NOLOCK) ON C.codCliente=V.idCliente
INNER JOIN GTSERVICIOS S WITH (NOLOCK) ON S.idServicio=V.idServicio
OUTER APPLY (SELECT TOP (1) VE.nombre FROM VENDEDOR VE
             WHERE VE.idUsuario=V.idVendedor1 OR VE.sec=V.idVendedor1
             ORDER BY CASE WHEN VE.idUsuario=V.idVendedor1 THEN 0 ELSE 1 END) Vendedor
LEFT JOIN Usuario Ejecutivo ON Ejecutivo.usu_secuencial=V.idEjecutivoCuenta
WHERE ISNULL(V.estadoEliminado,'NO')<>'SI'
  AND (LTRIM(RTRIM(ISNULL(V.condicionesPago,'')))<>'3'
       OR UPPER(LTRIM(RTRIM(ISNULL(V.aprobacion,'')))) LIKE 'AUTORIZADO%')
  AND O.Id IN (1025, 1027);
