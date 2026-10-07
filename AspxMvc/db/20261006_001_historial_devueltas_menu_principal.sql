SET XACT_ABORT ON;
BEGIN TRANSACTION;

UPDATE dbo.MENU
SET padre = NULL,
    padreArbol = 0,
    descripcion = 'HISTORIAL DEVUELTAS'
WHERE LOWER(REPLACE(LTRIM(RTRIM(url)), '~/','')) = 'gestiontributaria/historialdevueltas.aspx';

COMMIT TRANSACTION;
