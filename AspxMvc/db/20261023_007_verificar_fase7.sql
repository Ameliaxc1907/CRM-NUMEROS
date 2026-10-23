-- SOLO LECTURA: metadatos. No confirma que se haya recorrido el flujo de negocio.
SELECT DB_NAME() AS BaseActual, @@SERVERNAME AS InstanciaActual;
SELECT requisito.Objeto, CASE WHEN OBJECT_ID(requisito.Objeto,'U') IS NULL THEN 'FALTANTE' ELSE 'PRESENTE' END AS Estado
FROM (VALUES ('dbo.GTResolucionFinancieraValidada'),('dbo.GTLiquidacionDevolucion'),
 ('dbo.GTLiquidacionDevolucionDocumento'),('dbo.GTLiquidacionDevolucionDetalleDeuda'),
 ('dbo.GTCLIENTESSERVICIOS'),('dbo.CobranzaDocumento'),('dbo.CobranzaPago'),('dbo.CobranzaAcuerdoPagoCuota'),
 ('dbo.CobranzaGestion'),('dbo.CobranzaPagoValidacion'),('dbo.CobranzaPagoValidacionDetalle')) requisito(Objeto);
SELECT esperado.Columna,CASE WHEN c.column_id IS NOT NULL AND c.system_type_id=TYPE_ID('decimal')
 AND c.precision=esperado.PrecisionEsperada AND c.scale=2 AND c.is_nullable=1 THEN 'CORRECTA' ELSE 'FALTANTE_O_INCOMPATIBLE' END AS Estado
FROM (VALUES ('PorcentajeIvaHonorarios',5),('ValorIvaHonorarios',18),('TotalHonorarios',18)) esperado(Columna,PrecisionEsperada)
LEFT JOIN sys.columns c ON c.object_id=OBJECT_ID('dbo.GTLiquidacionDevolucion') AND c.name=esperado.Columna;
SELECT requisito.Objeto,requisito.Columna,CASE WHEN COL_LENGTH(requisito.Objeto,requisito.Columna) IS NULL THEN 'FALTANTE' ELSE 'PRESENTE' END AS Estado
FROM (VALUES ('dbo.GTCLIENTESSERVICIOS','porcentajeIva'),('dbo.GTCLIENTESSERVICIOS','valor'),
 ('dbo.GTCLIENTESSERVICIOS','iva'),('dbo.GTCLIENTESSERVICIOS','total'),
 ('dbo.GTLiquidacionDevolucion','MontoFacturaHonorarios'),('dbo.CobranzaPago','IdValidacionOrigen')) requisito(Objeto,Columna);
