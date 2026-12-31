-- FASE 1-3 — Consultas de solo lectura ejecutadas en CLOUD (190-204-178-68\SQLEXPRESS / db_aab800_numerosacesores)
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

-- 1. Identidad de servidor y base
SELECT @@SERVERNAME AS Srv, DB_NAME() AS Db, SERVERPROPERTY('InstanceName') AS Inst, SUSER_SNAME() AS Usr, GETDATE() AS FechaServidor;

-- 2. Verificacion SEC 3158-3164 (PRUEBA_BAJA)
SELECT * FROM dbo.GTCLIENTESSERVICIOS WHERE sec BETWEEN 3158 AND 3164;

-- 3. Busqueda amplia de candidatos con texto prueba/QA/test/demo
SELECT s.sec, s.idCliente, c.nombreRazonSocial, s.idServicio, gs.descripcion AS Servicio,
       s.proceso, s.FechaVenta, s.total, s.estado, s.estadoEliminado, s.Detalle, s.observacion, s.Especificaciones
FROM dbo.GTCLIENTESSERVICIOS s
LEFT JOIN dbo.CLIENTES c ON c.codCliente = s.idCliente
LEFT JOIN dbo.GTSERVICIOS gs ON gs.idServicio = s.idServicio
WHERE ISNULL(s.estadoEliminado,'NO') <> 'SI' AND ISNULL(s.estado,'') <> 'ELIMINADO'
  AND (s.proceso LIKE '%PRUEBA%' OR s.proceso LIKE '%QA%' OR s.proceso LIKE '%TEST%' OR s.proceso LIKE '%DEMO%'
    OR s.Detalle LIKE '%PRUEBA%' OR s.Detalle LIKE '%QA%' OR s.Detalle LIKE '%TEST%'
    OR s.observacion LIKE '%PRUEBA%' OR s.observacion LIKE '%QA%' OR s.observacion LIKE '%TEST%'
    OR s.Especificaciones LIKE '%PRUEBA%' OR s.Especificaciones LIKE '%QA%' OR s.Especificaciones LIKE '%TEST%'
    OR c.nombreRazonSocial LIKE '%PRUEBA%' OR c.nombreRazonSocial LIKE '%TEST%');
