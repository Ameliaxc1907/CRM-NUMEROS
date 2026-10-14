-- EJECUCIÓN MANUAL. MENU.padre vincula hijos; PERFILES asigna perfiles.
-- Si el usuario tiene MENUACCESO, sus asignaciones individuales prevalecen sobre PERFILES.
-- Solo se agregan los CUATRO menús nuevos y sus permisos; no se actualizan registros previos.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Nuevos TABLE(Id int PRIMARY KEY);
DECLARE @Rutas TABLE(Orden int,Descripcion nvarchar(80),Url varchar(200));
INSERT @Rutas VALUES
 (0,N'RENOVACIONES','~/GestionTributaria/Renovaciones.aspx'),
 (1,N'DECLARACIONES DE IVA','~/GestionTributaria/Renovaciones.aspx?categoria=IVA'),
 (2,N'DECLARACIÓN RENTA','~/GestionTributaria/Renovaciones.aspx?categoria=RENTA'),
 (3,N'NÓMINA','~/GestionTributaria/Renovaciones.aspx?categoria=NOMINA');
DECLARE @i int=0,@id int,@padre int,@url varchar(200),@descripcion nvarchar(80);
WHILE @i<4
BEGIN
    SELECT @url=Url,@descripcion=Descripcion FROM @Rutas WHERE Orden=@i;
    SET @id=NULL;
    SELECT @id=id FROM dbo.MENU WITH(UPDLOCK,HOLDLOCK)
        WHERE tipo='EXPERTICIA' AND LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))=LOWER(REPLACE(@url,'~/',''));
    IF @id IS NULL
    BEGIN
        SELECT @id=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH(UPDLOCK,HOLDLOCK);
        INSERT dbo.MENU(id,padre,descripcion,url,padreArbol,tipo)
        VALUES(@id,CASE WHEN @i=0 THEN NULL ELSE CONVERT(varchar(20),@padre) END,@descripcion,@url,
            CASE WHEN @i=0 THEN 0 ELSE @padre END,'EXPERTICIA');
    END;
    IF @i=0 SET @padre=@id;
    INSERT @Nuevos VALUES(@id);
    SET @i+=1;
END;
-- Perfiles de Servicio al Cliente existentes: 5 y 8. El administrador accede desde EXPERTICIA.
INSERT dbo.PERFILES(idMenu,idPerfil)
SELECT N.Id,P.Id FROM @Nuevos N CROSS JOIN (VALUES(5),(8)) P(Id)
WHERE NOT EXISTS(SELECT 1 FROM dbo.PERFILES A WHERE A.idMenu=N.Id AND A.idPerfil=P.Id);
-- No se amplían perfiles ajenos ni usuarios con accesos personalizados de otros módulos.
INSERT dbo.MENUACCESO(mac_idUser,mac_idmenu)
SELECT U.usu_secuencial,N.Id FROM dbo.Usuario U CROSS JOIN @Nuevos N
WHERE U.tipoUsuario IN(5,8) AND U.usu_estado='A'
 AND EXISTS(SELECT 1 FROM dbo.MENUACCESO A JOIN dbo.MENU M ON M.id=A.mac_idmenu
            WHERE A.mac_idUser=U.usu_secuencial AND M.tipo='EXPERTICIA')
 AND NOT EXISTS(SELECT 1 FROM dbo.MENUACCESO A WHERE A.mac_idUser=U.usu_secuencial AND A.mac_idmenu=N.Id);
SELECT M.* FROM dbo.MENU M JOIN @Nuevos N ON N.Id=M.id;
SELECT A.* FROM dbo.MENUACCESO A JOIN @Nuevos N ON N.Id=A.mac_idmenu;
COMMIT TRANSACTION;
-- Para deshabilitar posteriormente: retirar MANUALMENTE solo las asignaciones de estas cuatro
-- rutas en PERFILES/MENUACCESO, guardando antes sus filas. Conservar tablas, ventas e historial.
