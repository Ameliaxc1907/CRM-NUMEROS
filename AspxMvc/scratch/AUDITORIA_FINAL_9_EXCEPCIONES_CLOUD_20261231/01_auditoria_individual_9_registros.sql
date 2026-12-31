-- ============================================================================
-- AUDITORIA INDIVIDUAL DE 9 EXCEPCIONES EN CLOUD (100% SOLO LECTURA)
-- Servidor: 190-204-178-68\SQLEXPRESS | Base: db_aab800_numerosacesores
-- Fecha: 2026-12-31
-- ============================================================================
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

-- 1. Confirmacion de destino CLOUD
SELECT @@SERVERNAME AS Srv, DB_NAME() AS Db, SERVERPROPERTY('InstanceName') AS Inst, SUSER_SNAME() AS Usr, GETDATE() AS FechaServidor;

-- 2. Detalle completo de los 9 registros en GTCLIENTESSERVICIOS
SELECT
  s.sec, s.idCliente, c.numeroIdentificacion, c.nombreRazonSocial, c.estado AS EstadoCli,
  s.idServicio, gs.descripcion AS Servicio, s.proceso,
  CONVERT(varchar(10), s.FechaVenta, 120) AS FechaVenta,
  CONVERT(varchar(19), s.fechaRegistro, 120) AS FechaRegistro,
  s.idUser, ISNULL(uReg.usu_nombre,'') AS UsuarioReg,
  s.asignacionUsuario, ISNULL(uAsig.usu_nombre,'') AS UsuarioAsig,
  s.idVendedor1, s.idEjecutivoCuenta,
  s.valor, s.iva, s.total, s.estado, s.estadoEliminado, s.vendido, s.periodicidad, s.lineaServicio,
  ISNULL(s.Detalle,'') AS Detalle, ISNULL(s.Especificaciones,'') AS Especificaciones, ISNULL(s.observacion,'') AS Observacion
FROM dbo.GTCLIENTESSERVICIOS s
LEFT JOIN dbo.CLIENTES c ON c.codCliente = s.idCliente
LEFT JOIN dbo.GTSERVICIOS gs ON gs.idServicio = s.idServicio
LEFT JOIN dbo.Usuario uReg ON uReg.usu_secuencial = s.idUser
LEFT JOIN dbo.Usuario uAsig ON uAsig.usu_secuencial = s.asignacionUsuario
WHERE s.sec IN (2198,2284,2285,2303,3316,2092,2108,2109,2110)
ORDER BY s.sec;

-- 3. CobranzaDocumento y CobranzaPago
SELECT d.IdOrigen AS sec, d.IdDocumentoCartera, d.OrigenDocumento, d.NumeroDocumento,
       d.MontoOriginal, d.MontoPagado, d.SaldoPendiente, d.EstadoCobranza, d.Activo,
       (SELECT COUNT(*) FROM dbo.CobranzaPago p WHERE p.IdDocumentoCartera = d.IdDocumentoCartera) AS CntPagos
FROM dbo.CobranzaDocumento d
WHERE d.IdOrigen IN (2198,2284,2285,2303,3316,2092,2108,2109,2110)
ORDER BY d.IdOrigen, d.IdDocumentoCartera;

-- 4. Ordenes de devolucion y dependencias
SELECT o.VentaId AS sec, o.Id AS OrdenId, o.Estado, o.FechaDesde, o.FechaHasta,
       o.ValorRecuperable, o.ValorServicioPropuesto, o.CreadoPor, o.FechaCreacion,
       (SELECT COUNT(*) FROM dbo.GTOrdenDevolucionGestion g WHERE g.OrdenId = o.Id) AS Gestiones,
       (SELECT COUNT(*) FROM dbo.GTOrdenDevolucionHistorial h WHERE h.OrdenId = o.Id) AS HistOrden,
       (SELECT COUNT(*) FROM dbo.GTExpedienteDevolucionDocumento ed WHERE ed.OrdenId = o.Id) AS DocsExp
FROM dbo.GTORDENESDEVOLUCIONES o
WHERE o.VentaId IN (2198,2284,2285,2303,3316,2092,2108,2109,2110)
ORDER BY o.VentaId, o.Id;

-- 5. Series de renovacion
SELECT e.VentaOriginalId AS sec, e.Id AS SerieId, e.Activa, e.Periodicidad, e.FechaInicio,
       (SELECT COUNT(*) FROM dbo.SC_Renovacion r WHERE r.SerieId = e.Id) AS TotalRenov,
       (SELECT COUNT(*) FROM dbo.SC_Renovacion r WHERE r.SerieId = e.Id AND r.Estado='PENDIENTE') AS PendRenov
FROM dbo.SC_RenovacionSerie e
WHERE e.VentaOriginalId IN (2198,2284,2285,2303,3316,2092,2108,2109,2110)
ORDER BY e.VentaOriginalId, e.Id;

-- 6. Validacion general de integridad (solo lectura)
SELECT
  (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS) AS GTCS_Total,
  (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS WHERE ISNULL(estadoEliminado,'NO')<>'SI' AND ISNULL(estado,'')<>'ELIMINADO') AS GTCS_Activos,
  (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS WHERE idServicio IN (60,61,68,69)) AS Prot60_61_68_69,
  (SELECT COUNT(*) FROM dbo.CobranzaDocumento WHERE OrigenDocumento='MIGRACION_2027_EXCEL' AND Activo=1) AS DocsMig,
  (SELECT ISNULL(SUM(SaldoPendiente),0) FROM dbo.CobranzaDocumento WHERE OrigenDocumento='MIGRACION_2027_EXCEL' AND Activo=1) AS SaldoMig,
  (SELECT COUNT(*) FROM dbo.CobranzaPago WHERE MetodoPago='MIGRACION_2027') AS PagosMig,
  (SELECT COUNT(*) FROM dbo.ABONOS) AS ABONOS,
  (SELECT COUNT(*) FROM dbo.GTPAGOSERVICIOS) AS GTPAGOSERVICIOS,
  (SELECT COUNT(*) FROM dbo.SC_Renovacion WHERE Estado='PENDIENTE' AND Periodo='2026-12-01') AS RenovDic2026,
  (SELECT COUNT(*) FROM dbo.GTBolsaNegociacion) AS BolsaTotal;
