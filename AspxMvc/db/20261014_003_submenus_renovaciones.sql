-- EJECUCIÓN MANUAL, después de 20261014_002_menu_renovaciones.sql.
-- Agrega únicamente los tres accesos faltantes. Hereda los permisos del padre RENOVACIONES.
-- No cambia ventas, recurrencias, datos históricos ni permisos de menús existentes.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Padre int;
SELECT @Padre=id FROM dbo.MENU WITH(UPDLOCK,HOLDLOCK)
WHERE tipo='EXPERTICIA'
 AND LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='gestiontributaria/renovaciones.aspx';
IF @Padre IS NULL THROW 50001, 'No existe RENOVACIONES de Servicio al Cliente. Ejecute primero el script 20261014_002.', 1;

DECLARE @Rutas TABLE(Orden int,Descripcion nvarchar(80),Url varchar(200));
INSERT @Rutas VALUES
 (0,N'RENOVACIONES GENERALES','~/GestionTributaria/Renovaciones.aspx?categoria=GENERAL'),
 (1,N'DEVOLUCIÓN IVA TERCERA EDAD','~/GestionTributaria/Renovaciones.aspx?categoria=IVA_TERCERA_EDAD'),
 (2,N'DEVOLUCIÓN IVA DISCAPACIDAD','~/GestionTributaria/Renovaciones.aspx?categoria=IVA_DISCAPACIDAD');
DECLARE @Nuevos TABLE(Id int PRIMARY KEY);
DECLARE @i int=0,@id int,@url varchar(200),@descripcion nvarchar(80);
WHILE @i<3
BEGIN
    SELECT @url=Url,@descripcion=Descripcion FROM @Rutas WHERE Orden=@i;
    SET @id=NULL;
    SELECT @id=id FROM dbo.MENU WITH(UPDLOCK,HOLDLOCK)
    WHERE tipo='EXPERTICIA' AND LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))=LOWER(REPLACE(@url,'~/',''));
    IF @id IS NULL
    BEGIN
        SELECT @id=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH(UPDLOCK,HOLDLOCK);
        INSERT dbo.MENU(id,padre,descripcion,url,padreArbol,tipo)
        VALUES(@id,CONVERT(varchar(20),@Padre),@descripcion,@url,@Padre,'EXPERTICIA');
    END;
    INSERT @Nuevos VALUES(@id);
    SET @i+=1;
END;

INSERT dbo.PERFILES(idMenu,idPerfil)
SELECT DISTINCT N.Id,P.idPerfil FROM @Nuevos N CROSS JOIN dbo.PERFILES P
WHERE P.idMenu=@Padre
 AND NOT EXISTS(SELECT 1 FROM dbo.PERFILES A WHERE A.idMenu=N.Id AND A.idPerfil=P.idPerfil);

INSERT dbo.MENUACCESO(mac_idUser,mac_idmenu)
SELECT DISTINCT P.mac_idUser,N.Id FROM @Nuevos N CROSS JOIN dbo.MENUACCESO P
WHERE P.mac_idmenu=@Padre
 AND NOT EXISTS(SELECT 1 FROM dbo.MENUACCESO A WHERE A.mac_idUser=P.mac_idUser AND A.mac_idmenu=N.Id);

SELECT M.* FROM dbo.MENU M JOIN @Nuevos N ON N.Id=M.id;
COMMIT TRANSACTION;
