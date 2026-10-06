SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Padre int, @Menu int;
SELECT TOP (1) @Padre=id FROM dbo.MENU
WHERE tipo='CONFIG' AND UPPER(LTRIM(RTRIM(descripcion)))='SISTEMA'
ORDER BY id;
IF @Padre IS NULL THROW 50001, 'No se encontró el menú Sistema de Configuración.', 1;

SELECT TOP (1) @Menu=id FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK)
WHERE LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='gestiontributaria/crmconfiguracion.aspx?tab=firmas';
IF @Menu IS NULL
BEGIN
    SELECT @Menu=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@Menu,@Padre,'FIRMAS Y PIES DE CORREO','~/GestionTributaria/CrmConfiguracion.aspx?tab=firmas',@Padre,'CONFIG');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.PERFILES WHERE idPerfil=1 AND idMenu=@Menu)
    INSERT dbo.PERFILES (idMenu,idPerfil) VALUES (@Menu,1);

COMMIT TRANSACTION;
