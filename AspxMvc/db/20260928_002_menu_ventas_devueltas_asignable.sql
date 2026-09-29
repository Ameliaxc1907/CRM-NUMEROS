SET XACT_ABORT ON;
BEGIN TRANSACTION;

UPDATE dbo.MENU
SET url = '~/GestionTributaria/PrincipalFlujo.aspx?gestiones=ASIGNADA'
WHERE UPPER(LTRIM(RTRIM(ISNULL(descripcion, '')))) = 'VENTAS DEVUELTAS';

COMMIT TRANSACTION;

SELECT id, padre, descripcion, url, padreArbol, tipo
FROM dbo.MENU
WHERE UPPER(LTRIM(RTRIM(ISNULL(descripcion, '')))) = 'VENTAS DEVUELTAS';
