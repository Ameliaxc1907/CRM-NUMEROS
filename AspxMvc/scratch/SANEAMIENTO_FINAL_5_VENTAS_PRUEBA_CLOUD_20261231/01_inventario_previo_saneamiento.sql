-- 01_inventario_previo_saneamiento.sql (solo lectura, READ COMMITTED)
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
SELECT s.sec, s.idCliente, s.idServicio, s.proceso, s.FechaVenta, s.total, s.estado, s.estadoEliminado, s.Detalle
FROM dbo.GTCLIENTESSERVICIOS s WHERE s.sec IN (2198,2284,2285,2303,3316) ORDER BY s.sec;
SELECT IdDocumentoCartera, IdOrigen, NumeroDocumento, MontoOriginal, SaldoPendiente, EstadoCobranza, Activo
FROM dbo.CobranzaDocumento WHERE IdOrigen IN (2198,2284,2285,2303,3316) ORDER BY IdOrigen;
SELECT Id, VentaId, Estado, ValorRecuperable, ValorServicioPropuesto
FROM dbo.GTORDENESDEVOLUCIONES WHERE VentaId IN (2198,2284,2285,2303,3316) ORDER BY Id;
SELECT Id, VentaOriginalId, ClienteId, ServicioId, Activa
FROM dbo.SC_RenovacionSerie WHERE VentaOriginalId IN (2198,2284,2285,2303,3316);
