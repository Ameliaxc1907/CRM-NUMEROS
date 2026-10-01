SET XACT_ABORT ON;
BEGIN TRANSACTION;

UPDATE dbo.MENU
SET padre = NULL,
    padreArbol = 0,
    descripcion = 'VENTAS DEVUELTAS',
    url = '~/GestionTributaria/PrincipalFlujo.aspx?gestiones=ASIGNADA'
WHERE UPPER(LTRIM(RTRIM(ISNULL(descripcion, '')))) = 'VENTAS DEVUELTAS'
  AND LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url, ''))), '~/','')) =
      'gestiontributaria/principalflujo.aspx?gestiones=asignada';

COMMIT TRANSACTION;

SELECT id, padre, descripcion, url, padreArbol, tipo
FROM dbo.MENU
WHERE UPPER(LTRIM(RTRIM(ISNULL(descripcion, '')))) = 'VENTAS DEVUELTAS'
  AND LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url, ''))), '~/','')) =
      'gestiontributaria/principalflujo.aspx?gestiones=asignada';
