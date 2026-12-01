-- Indices de rendimiento para CRM-NUMEROS
-- Ejecutar en la base del CRM. Idempotente.

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_GTCLIENTESSERVICIOS_Asignacion' AND object_id=OBJECT_ID('dbo.GTCLIENTESSERVICIOS'))
    CREATE NONCLUSTERED INDEX IX_GTCLIENTESSERVICIOS_Asignacion ON dbo.GTCLIENTESSERVICIOS (asignacionUsuario, estado, idCliente) INCLUDE (idServicio, proceso, total);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_SC_Renovacion_PeriodoEstado' AND object_id=OBJECT_ID('dbo.SC_Renovacion'))
    CREATE NONCLUSTERED INDEX IX_SC_Renovacion_PeriodoEstado ON dbo.SC_Renovacion (Periodo, Estado) INCLUDE (SerieId, VentaNuevaId, Aceptada);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_SC_RenovacionSerie_ClienteServicio' AND object_id=OBJECT_ID('dbo.SC_RenovacionSerie'))
    CREATE NONCLUSTERED INDEX IX_SC_RenovacionSerie_ClienteServicio ON dbo.SC_RenovacionSerie (ClienteId, ServicioId, Activa);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_GTORDENESDEVOLUCIONES_VentaId' AND object_id=OBJECT_ID('dbo.GTORDENESDEVOLUCIONES'))
    CREATE NONCLUSTERED INDEX IX_GTORDENESDEVOLUCIONES_VentaId ON dbo.GTORDENESDEVOLUCIONES (VentaId);

PRINT 'Indices verificados/creados.';