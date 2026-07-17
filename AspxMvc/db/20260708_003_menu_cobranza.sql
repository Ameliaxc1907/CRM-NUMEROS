DECLARE @idPadreCobranza INT;
DECLARE @siguienteId INT;

SELECT @idPadreCobranza = id
FROM dbo.MENU
WHERE tipo = 'COBRANZA'
  AND descripcion = 'Modulo Cobranza';

IF @idPadreCobranza IS NULL
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU;

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, NULL, 'Modulo Cobranza', '~/Principal.aspx', NULL, 'COBRANZA');

    SET @idPadreCobranza = @siguienteId;
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE tipo = 'COBRANZA' AND descripcion = 'Dashboard' AND url = '~/Principal.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU;

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'Dashboard', '~/Principal.aspx', @idPadreCobranza, 'COBRANZA');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE tipo = 'COBRANZA' AND descripcion = 'Gestion de cartera' AND url = '~/GestionTributaria/Cobranza/GestionCartera.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU;

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'Gestion de cartera', '~/GestionTributaria/Cobranza/GestionCartera.aspx', @idPadreCobranza, 'COBRANZA');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE tipo = 'COBRANZA' AND descripcion = 'Promesas de pago' AND url = '~/GestionTributaria/Cobranza/PromesasPago.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU;

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'Promesas de pago', '~/GestionTributaria/Cobranza/PromesasPago.aspx', @idPadreCobranza, 'COBRANZA');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE tipo = 'COBRANZA' AND descripcion = 'Acuerdos de pago' AND url = '~/GestionTributaria/Cobranza/AcuerdosPago.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU;

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'Acuerdos de pago', '~/GestionTributaria/Cobranza/AcuerdosPago.aspx', @idPadreCobranza, 'COBRANZA');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE tipo = 'COBRANZA' AND descripcion = 'Recordatorios' AND url = '~/GestionTributaria/Cobranza/Recordatorios.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU;

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'Recordatorios', '~/GestionTributaria/Cobranza/Recordatorios.aspx', @idPadreCobranza, 'COBRANZA');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE tipo = 'COBRANZA' AND descripcion = 'Registro de pagos' AND url = '~/GestionTributaria/Cobranza/RegistroPago.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU;

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'Registro de pagos', '~/GestionTributaria/Cobranza/RegistroPago.aspx', @idPadreCobranza, 'COBRANZA');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE tipo = 'COBRANZA' AND descripcion = 'Estado de cuenta' AND url = '~/GestionTributaria/Cobranza/EstadoCuenta.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU;

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'Estado de cuenta', '~/GestionTributaria/Cobranza/EstadoCuenta.aspx', @idPadreCobranza, 'COBRANZA');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE tipo = 'COBRANZA' AND descripcion = 'Reportes de cobranza' AND url = '~/GestionTributaria/Cobranza/ReportesCobranza.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU;

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'Reportes de cobranza', '~/GestionTributaria/Cobranza/ReportesCobranza.aspx', @idPadreCobranza, 'COBRANZA');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE tipo = 'COBRANZA' AND descripcion = 'KPIs de cobranza' AND url = '~/GestionTributaria/Cobranza/KpisCobranza.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU;

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'KPIs de cobranza', '~/GestionTributaria/Cobranza/KpisCobranza.aspx', @idPadreCobranza, 'COBRANZA');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE tipo = 'COBRANZA' AND descripcion = 'Cierre del dia' AND url = '~/GestionTributaria/Cobranza/CierreDia.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU;

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'Cierre del dia', '~/GestionTributaria/Cobranza/CierreDia.aspx', @idPadreCobranza, 'COBRANZA');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE tipo = 'COBRANZA' AND descripcion = 'Bitacora de cobranza' AND url = '~/GestionTributaria/Cobranza/BitacoraCobranza.aspx')
BEGIN
    SELECT @siguienteId = ISNULL(MAX(id), 0) + 1
    FROM dbo.MENU;

    INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
    VALUES (@siguienteId, @idPadreCobranza, 'Bitacora de cobranza', '~/GestionTributaria/Cobranza/BitacoraCobranza.aspx', @idPadreCobranza, 'COBRANZA');
END;
GO
