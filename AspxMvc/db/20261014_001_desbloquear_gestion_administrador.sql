SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @UsuarioServicioUnico int;
SELECT @UsuarioServicioUnico=CASE WHEN COUNT(*)=1 THEN MIN(usu_secuencial) ELSE NULL END
FROM dbo.Usuario WHERE usu_estado='A' AND tipoUsuario IN (5,8);

DECLARE @Correcciones TABLE (VentaId int PRIMARY KEY, Anterior int NOT NULL, Nuevo int NULL);

-- La consulta administrativa no debe ocupar la asignación operativa.
INSERT @Correcciones(VentaId,Anterior,Nuevo)
SELECT V.sec,V.asignacionUsuario,COALESCE(UG.usu_secuencial,UC.usu_secuencial,@UsuarioServicioUnico)
FROM dbo.GTCLIENTESSERVICIOS V WITH (UPDLOCK,HOLDLOCK)
INNER JOIN dbo.Usuario U ON U.usu_secuencial=V.asignacionUsuario AND U.tipoUsuario IN (1,7,13)
INNER JOIN dbo.GTSERVICIOS S ON S.idServicio=V.idServicio
LEFT JOIN dbo.CLIENTES C ON C.codCliente=V.idCliente
LEFT JOIN dbo.FacturacionElectronicaGestion G ON G.VentaId=V.sec
LEFT JOIN dbo.Usuario UG ON UG.usu_secuencial=G.ResponsableId AND UG.usu_estado='A' AND UG.tipoUsuario IN (5,8)
LEFT JOIN dbo.Usuario UC ON UC.usu_secuencial=C.idEjecutivoCuenta AND UC.usu_estado='A' AND UC.tipoUsuario IN (5,8)
WHERE V.estadoProceso=10
    AND S.descripcion COLLATE Latin1_General_CI_AI IN ('FACTURACION ELECTRONICA','PAQUETE DE FACTURACION','FIRMA ELECTRONICA')
    AND UPPER(LTRIM(RTRIM(ISNULL(V.estado,'')))) NOT IN ('COTIZACION','ELIMINADO')
    AND ISNULL(V.estadoEliminado,'NO')<>'SI';

UPDATE V SET asignacionUsuario=X.Nuevo
FROM dbo.GTCLIENTESSERVICIOS V INNER JOIN @Correcciones X ON X.VentaId=V.sec;

UPDATE G SET ResponsableId=ISNULL(X.Nuevo,0),
    Estado=CASE WHEN X.Nuevo IS NULL THEN 'PENDIENTE' ELSE 'EN_GESTION' END,FechaActualizacion=GETDATE()
FROM dbo.FacturacionElectronicaGestion G INNER JOIN @Correcciones X ON X.VentaId=G.VentaId;

INSERT dbo.FacturacionElectronicaGestion(VentaId,Estado,ResponsableId,FechaInicio,FechaActualizacion)
SELECT X.VentaId,CASE WHEN X.Nuevo IS NULL THEN 'PENDIENTE' ELSE 'EN_GESTION' END,ISNULL(X.Nuevo,0),GETDATE(),GETDATE()
FROM @Correcciones X WHERE NOT EXISTS(SELECT 1 FROM dbo.FacturacionElectronicaGestion G WHERE G.VentaId=X.VentaId);

INSERT dbo.FacturacionElectronicaGestionHistorial(VentaId,Evento,Detalle,UsuarioId)
SELECT X.VentaId,'REASIGNADA',N'Corrección de asignación administrativa. Responsable anterior: '
    +CONVERT(nvarchar(20),X.Anterior)+N'. Responsable nuevo: '+COALESCE(CONVERT(nvarchar(20),X.Nuevo),N'Sin asignar')+N'.',X.Anterior
FROM @Correcciones X;

COMMIT TRANSACTION;
SELECT COUNT(*) AS VentasCorregidas,SUM(CASE WHEN Nuevo IS NOT NULL THEN 1 ELSE 0 END) AS AsignadasServicioCliente
FROM @Correcciones;
