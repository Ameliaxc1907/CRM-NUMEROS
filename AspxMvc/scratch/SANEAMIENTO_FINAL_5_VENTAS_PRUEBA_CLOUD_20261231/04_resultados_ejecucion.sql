-- 04_resultados_ejecucion.sql (evidencia de filas afectadas en transaccion unica - COMMIT OK)
-- Servidor: 190-204-178-68\SQLEXPRESS | Base: db_aab800_numerosacesores | Fecha: 2026-12-31
-- VentasRetiradas = 5 (dbo.GTCLIENTESSERVICIOS: sec 2198, 2284, 2285, 2303, 3316 -> estado='ELIMINADO', estadoEliminado='SI')
-- DocsInactivados = 1 (dbo.CobranzaDocumento: IdDocumentoCartera=1998 -> Activo=0, EstadoCobranza='ANULADO_PRUEBA')
-- OrdenesCanceladas = 4 (dbo.GTORDENESDEVOLUCIONES: Id 52, 53, 67, 72 -> Estado='CANCELAR')
-- SeriesInactivadas = 1 (dbo.SC_RenovacionSerie: Id=2081 -> Activa=0)
SELECT sec, idServicio, estado, estadoEliminado FROM dbo.GTCLIENTESSERVICIOS WHERE sec IN (2198,2284,2285,2303,3316) ORDER BY sec;
SELECT IdDocumentoCartera, IdOrigen, EstadoCobranza, Activo FROM dbo.CobranzaDocumento WHERE IdOrigen IN (2198,2284,2285,2303,3316) ORDER BY IdOrigen;
SELECT Id, VentaId, Estado FROM dbo.GTORDENESDEVOLUCIONES WHERE Id IN (52,53,67,72) ORDER BY Id;
SELECT Id, VentaOriginalId, Activa FROM dbo.SC_RenovacionSerie WHERE Id = 2081;
