SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF (SELECT COUNT(*) FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK)
    WHERE tipo='ANALISIS' AND LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url,''))),'~/',''))=
        'gestiontributaria/tramitesanalisis.aspx') <> 1
    THROW 50001, 'No se encontró un menú único de órdenes en análisis. Verifique la base seleccionada.', 1;

UPDATE dbo.MENU
SET descripcion=N'ÓRDENES EN ANÁLISIS'
OUTPUT INSERTED.id, DELETED.descripcion AS NombreAnterior, INSERTED.descripcion AS NombreActual
WHERE tipo='ANALISIS'
    AND LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url,''))),'~/',''))='gestiontributaria/tramitesanalisis.aspx'
    AND ISNULL(descripcion,'') COLLATE Latin1_General_BIN2 <> N'ÓRDENES EN ANÁLISIS';

COMMIT TRANSACTION;

SELECT id,padre,descripcion,url,padreArbol,tipo
FROM dbo.MENU
WHERE tipo='ANALISIS'
    AND LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url,''))),'~/',''))='gestiontributaria/tramitesanalisis.aspx';
