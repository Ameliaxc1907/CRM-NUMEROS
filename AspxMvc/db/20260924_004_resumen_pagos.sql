SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.CobranzaPago', 'IdValidacionOrigen') IS NULL
BEGIN
    ALTER TABLE dbo.CobranzaPago ADD IdValidacionOrigen INT NULL;
END;

IF COL_LENGTH('dbo.GTPAGOS', 'IdValidacionOrigen') IS NULL
BEGIN
    ALTER TABLE dbo.GTPAGOS ADD IdValidacionOrigen INT NULL;
END;

EXEC sys.sp_executesql N'
UPDATE p
SET p.IdValidacionOrigen = v.IdValidacion
FROM dbo.CobranzaPago p
INNER JOIN dbo.CobranzaPagoValidacion v
    ON v.EsGlobal = 0
   AND v.Estado = ''ASIGNADO''
   AND v.IdCliente = p.IdCliente
   AND v.IdDocumentoCartera = p.IdDocumentoCartera
   AND v.MontoPagado = p.MontoPagado
   AND v.FechaPago = CAST(p.FechaPago AS DATE)
WHERE p.IdValidacionOrigen IS NULL
  AND p.Estado <> ''ANULADO'';

UPDATE p
SET p.IdValidacionOrigen = v.IdValidacion
FROM dbo.CobranzaPago p
INNER JOIN dbo.CobranzaPagoValidacionDetalle d
    ON d.IdClienteDestino = p.IdCliente
   AND d.IdDocumentoCartera = p.IdDocumentoCartera
   AND d.MontoPagado = p.MontoPagado
INNER JOIN dbo.CobranzaPagoValidacion v
    ON v.IdValidacion = d.IdValidacion
   AND v.EsGlobal = 1
   AND v.Estado = ''ASIGNADO''
   AND v.FechaPago = CAST(p.FechaPago AS DATE)
WHERE p.IdValidacionOrigen IS NULL
  AND p.Estado <> ''ANULADO'';';

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.CobranzaPago') AND name = 'IX_CobranzaPago_IdValidacionOrigen')
BEGIN
    EXEC sys.sp_executesql N'CREATE INDEX IX_CobranzaPago_IdValidacionOrigen ON dbo.CobranzaPago(IdValidacionOrigen);';
END;

DECLARE @idPadreCobranza INT;
DECLARE @siguienteId INT;

SELECT TOP 1 @idPadreCobranza = id
FROM dbo.MENU
WHERE tipo = 'COBRANZA'
  AND UPPER(descripcion) IN ('MODULO COBRANZA', 'MODULO DE COBRANZA', 'MÓDULO DE COBRANZA')
ORDER BY id;

IF @idPadreCobranza IS NULL
BEGIN
    SELECT @idPadreCobranza = padre
    FROM dbo.MENU
    WHERE url = '~/GestionTributaria/Cobranza/RegistroPago.aspx';
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE url = '~/GestionTributaria/Cobranza/ResumenPagos.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1 FROM dbo.MENU;
    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'Resumen de pagos', '~/GestionTributaria/Cobranza/ResumenPagos.aspx', @idPadreCobranza, 'COBRANZA');
END;

COMMIT TRANSACTION;
