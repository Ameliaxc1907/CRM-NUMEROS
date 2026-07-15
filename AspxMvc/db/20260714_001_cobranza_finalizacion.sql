/* Ejecutar despues de los scripts de cobranza 20260708 a 20260710. */
IF OBJECT_ID('dbo.CobranzaPago', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaPago_FechaResponsable' AND object_id = OBJECT_ID('dbo.CobranzaPago'))
BEGIN
    CREATE INDEX IX_CobranzaPago_FechaResponsable
        ON dbo.CobranzaPago (FechaPago DESC, UsuarioRegistro, Estado)
        INCLUDE (IdCliente, IdDocumentoCartera, MontoPagado, MetodoPago);
END;

IF OBJECT_ID('dbo.CobranzaGestion', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaGestion_FechaUsuario' AND object_id = OBJECT_ID('dbo.CobranzaGestion'))
BEGIN
    CREATE INDEX IX_CobranzaGestion_FechaUsuario
        ON dbo.CobranzaGestion (FechaGestion DESC, UsuarioGestion, Resultado)
        INCLUDE (IdCliente, IdDocumentoCartera, TipoGestion);
END;

IF OBJECT_ID('dbo.CobranzaAcuerdoPagoCuota', 'U') IS NOT NULL
BEGIN
    UPDATE cuota
    SET Estado = 'INCUMPLIDA'
    FROM dbo.CobranzaAcuerdoPagoCuota cuota
    INNER JOIN dbo.CobranzaAcuerdoPago acuerdo ON acuerdo.IdAcuerdo = cuota.IdAcuerdo
    WHERE acuerdo.Activo = 1
      AND acuerdo.Estado IN ('ACTIVO', 'INCUMPLIDO')
      AND cuota.FechaVencimiento < CAST(GETDATE() AS DATE)
      AND ISNULL(cuota.PagoRecibido, 0) < ISNULL(cuota.MontoCuota, 0)
      AND cuota.Estado <> 'INCUMPLIDA';
END;

DECLARE @idPadreCobranza INT;
DECLARE @siguienteId INT;
SELECT TOP 1 @idPadreCobranza = id FROM dbo.MENU WHERE tipo = 'COBRANZA' AND descripcion = 'Modulo Cobranza' ORDER BY id;

IF @idPadreCobranza IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE tipo = 'COBRANZA' AND url = '~/GestionTributaria/Cobranza/ReportesCobranza.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1 FROM dbo.MENU;
    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'Reportes de cobranza', '~/GestionTributaria/Cobranza/ReportesCobranza.aspx', @idPadreCobranza, 'COBRANZA');
END;
GO
