-- EJECUCIÓN MANUAL: después de 001, 002, 003 y 004, en la misma base del CRM.
-- MENU.padre/padreArbol forman el árbol. MENUACCESO personal prevalece sobre PERFILES.
-- Conserva IDs y permisos antiguos como ámbito de servicios; RENOLD los retira de la navegación.
-- Ejecutar el archivo completo. No requiere modo SQLCMD.
SET NOCOUNT ON;
IF @@TRANCOUNT<>0
BEGIN
    RAISERROR('Cierre la transacción pendiente antes de ejecutar este script.',16,1);
    RETURN;
END;
SET XACT_ABORT ON;
IF OBJECT_ID('dbo.MENU','U') IS NULL OR OBJECT_ID('dbo.MENUACCESO','U') IS NULL OR OBJECT_ID('dbo.PERFILES','U') IS NULL
    THROW 50001,'No se encontraron MENU, MENUACCESO y PERFILES. Seleccione la misma base que utiliza el CRM.',1;
IF OBJECT_ID('dbo.SC_RenovacionSeleccion','U') IS NULL
    THROW 50001,'Falta SC_RenovacionSeleccion. Ejecute primero 001 y 004 en esta misma base; no se cambió el menú.',1;
IF OBJECT_ID('dbo.SC_RenovacionMenuCambio','U') IS NOT NULL AND (
    COL_LENGTH('dbo.SC_RenovacionMenuCambio','MenuId') IS NULL OR COL_LENGTH('dbo.SC_RenovacionMenuCambio','TipoAnterior') IS NULL
    OR COL_LENGTH('dbo.SC_RenovacionMenuCambio','Nuevo') IS NULL OR COL_LENGTH('dbo.SC_RenovacionMenuCambio','PadreAnterior') IS NULL
    OR COL_LENGTH('dbo.SC_RenovacionMenuCambio','ArbolAnterior') IS NULL OR COL_LENGTH('dbo.SC_RenovacionMenuCambio','DescripcionAnterior') IS NULL
    OR COL_LENGTH('dbo.SC_RenovacionMenuCambio','UrlAnterior') IS NULL)
    THROW 50001,'El respaldo SC_RenovacionMenuCambio tiene un formato anterior o incompleto. Conserve sus datos y revise su estructura antes de continuar.',1;
IF OBJECT_ID('dbo.SC_RenovacionMenuPermiso','U') IS NOT NULL AND (
    COL_LENGTH('dbo.SC_RenovacionMenuPermiso','MenuId') IS NULL OR COL_LENGTH('dbo.SC_RenovacionMenuPermiso','Origen') IS NULL
    OR COL_LENGTH('dbo.SC_RenovacionMenuPermiso','ActorId') IS NULL)
    THROW 50001,'El respaldo SC_RenovacionMenuPermiso está incompleto. No se cambió ningún permiso.',1;

BEGIN TRY
    BEGIN TRANSACTION;
-- Compilar el cuerpo después de validar las tablas requeridas y el formato de los respaldos.
    EXEC sys.sp_executesql N'DECLARE @Padre int;
IF (SELECT COUNT(*) FROM dbo.MENU WHERE tipo=''EXPERTICIA'' AND LOWER(REPLACE(LTRIM(RTRIM(url)),''~/'',''''))=''gestiontributaria/renovaciones.aspx'')<>1
    THROW 50001, ''Debe existir un único menú principal RENOVACIONES de Servicio al Cliente. Compruebe la base seleccionada y los scripts 002 y 003.'', 1;
SELECT @Padre=id FROM dbo.MENU WITH(UPDLOCK,HOLDLOCK) WHERE tipo=''EXPERTICIA''
    AND LOWER(REPLACE(LTRIM(RTRIM(url)),''~/'',''''))=''gestiontributaria/renovaciones.aspx'';
IF OBJECT_ID(''dbo.SC_RenovacionMenuCambio'',''U'') IS NULL
    CREATE TABLE dbo.SC_RenovacionMenuCambio(MenuId int NOT NULL PRIMARY KEY,TipoAnterior nvarchar(50) NULL,Nuevo bit NOT NULL,
        PadreAnterior int NULL,ArbolAnterior int NULL,DescripcionAnterior nvarchar(max) NULL,UrlAnterior nvarchar(max) NULL);
IF OBJECT_ID(''dbo.SC_RenovacionMenuPermiso'',''U'') IS NULL
    CREATE TABLE dbo.SC_RenovacionMenuPermiso(MenuId int NOT NULL,Origen char(1) NOT NULL,ActorId int NOT NULL,
        CONSTRAINT PK_SC_RenovacionMenuPermiso PRIMARY KEY(MenuId,Origen,ActorId));
DECLARE @Origen TABLE(Id int PRIMARY KEY);
INSERT @Origen VALUES(@Padre);
INSERT @Origen SELECT M.id FROM dbo.MENU M WHERE M.padre=@Padre AND M.tipo IN(''EXPERTICIA'',''RENOLD'')
    AND LOWER(REPLACE(LTRIM(RTRIM(M.url)),''~/'','''')) IN (
        ''gestiontributaria/renovaciones.aspx?categoria=general'',''gestiontributaria/renovaciones.aspx?categoria=iva'',
        ''gestiontributaria/renovaciones.aspx?categoria=renta'',''gestiontributaria/renovaciones.aspx?categoria=nomina'',
        ''gestiontributaria/renovaciones.aspx?categoria=iva_tercera_edad'',''gestiontributaria/renovaciones.aspx?categoria=iva_discapacidad'');
INSERT dbo.SC_RenovacionMenuCambio(MenuId,TipoAnterior,Nuevo,PadreAnterior,ArbolAnterior,DescripcionAnterior,UrlAnterior)
    SELECT M.id,M.tipo,0,M.padre,M.padreArbol,M.descripcion,M.url FROM dbo.MENU M JOIN @Origen O ON O.Id=M.id WHERE M.id<>@Padre
    AND NOT EXISTS(SELECT 1 FROM dbo.SC_RenovacionMenuCambio C WHERE C.MenuId=M.id);
DECLARE @Rutas TABLE(Descripcion nvarchar(30),Url varchar(200));
INSERT @Rutas VALUES(N''CONSULTAR'',''~/GestionTributaria/Renovaciones.aspx?vista=CONSULTAR''),
    (N''GESTIONAR'',''~/GestionTributaria/Renovaciones.aspx?vista=GESTIONAR'');
DECLARE @Nuevos TABLE(Id int PRIMARY KEY);
DECLARE @descripcion nvarchar(30),@url varchar(200),@id int;
DECLARE rutas CURSOR LOCAL FAST_FORWARD FOR SELECT Descripcion,Url FROM @Rutas ORDER BY Descripcion;
OPEN rutas;
FETCH NEXT FROM rutas INTO @descripcion,@url;
WHILE @@FETCH_STATUS=0
BEGIN
    IF (SELECT COUNT(*) FROM dbo.MENU WHERE tipo IN(''EXPERTICIA'',''RENOLD'') AND LOWER(REPLACE(LTRIM(RTRIM(url)),''~/'',''''))=LOWER(REPLACE(@url,''~/'','''')))>1
        THROW 50001, ''Hay rutas duplicadas de Renovaciones; revise el menú antes de continuar.'', 1;
    SET @id=NULL;
    SELECT @id=id FROM dbo.MENU WITH(UPDLOCK,HOLDLOCK) WHERE tipo IN(''EXPERTICIA'',''RENOLD'')
        AND LOWER(REPLACE(LTRIM(RTRIM(url)),''~/'',''''))=LOWER(REPLACE(@url,''~/'',''''));
    IF @id IS NULL
    BEGIN
        SELECT @id=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH(UPDLOCK,HOLDLOCK);
        INSERT dbo.MENU(id,padre,descripcion,url,padreArbol,tipo) VALUES(@id,@Padre,@descripcion,@url,@Padre,''EXPERTICIA'');
        INSERT dbo.SC_RenovacionMenuCambio(MenuId,TipoAnterior,Nuevo,PadreAnterior,ArbolAnterior,DescripcionAnterior,UrlAnterior)
            VALUES(@id,''RENOLD'',1,@Padre,@Padre,@descripcion,@url);
    END
    ELSE
    BEGIN
        IF NOT EXISTS(SELECT 1 FROM dbo.SC_RenovacionMenuCambio WHERE MenuId=@id)
            INSERT dbo.SC_RenovacionMenuCambio(MenuId,TipoAnterior,Nuevo,PadreAnterior,ArbolAnterior,DescripcionAnterior,UrlAnterior)
                SELECT id,tipo,0,padre,padreArbol,descripcion,url FROM dbo.MENU WHERE id=@id;
        UPDATE dbo.MENU SET padre=@Padre,padreArbol=@Padre,descripcion=@descripcion,tipo=''EXPERTICIA'' WHERE id=@id;
    END;
    INSERT @Nuevos VALUES(@id);
    FETCH NEXT FROM rutas INTO @descripcion,@url;
END;
CLOSE rutas;
DEALLOCATE rutas;
DECLARE @Perfiles TABLE(MenuId int,ActorId int);
INSERT dbo.PERFILES(idMenu,idPerfil) OUTPUT INSERTED.idMenu,INSERTED.idPerfil INTO @Perfiles
    SELECT DISTINCT N.Id,P.idPerfil FROM @Nuevos N CROSS JOIN dbo.PERFILES P JOIN @Origen O ON O.Id=P.idMenu
    WHERE P.idPerfil IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.PERFILES A WHERE A.idMenu=N.Id AND A.idPerfil=P.idPerfil);
INSERT dbo.SC_RenovacionMenuPermiso SELECT MenuId,''P'',ActorId FROM @Perfiles P
    WHERE NOT EXISTS(SELECT 1 FROM dbo.SC_RenovacionMenuPermiso B WHERE B.MenuId=P.MenuId AND B.Origen=''P'' AND B.ActorId=P.ActorId);
DECLARE @Usuarios TABLE(MenuId int,ActorId int);
INSERT dbo.MENUACCESO(mac_idUser,mac_idmenu) OUTPUT INSERTED.mac_idmenu,INSERTED.mac_idUser INTO @Usuarios
    SELECT DISTINCT P.mac_idUser,N.Id FROM @Nuevos N CROSS JOIN dbo.MENUACCESO P JOIN @Origen O ON O.Id=P.mac_idmenu
    WHERE P.mac_idUser IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.MENUACCESO A WHERE A.mac_idUser=P.mac_idUser AND A.mac_idmenu=N.Id);
INSERT dbo.SC_RenovacionMenuPermiso SELECT MenuId,''U'',ActorId FROM @Usuarios U
    WHERE NOT EXISTS(SELECT 1 FROM dbo.SC_RenovacionMenuPermiso B WHERE B.MenuId=U.MenuId AND B.Origen=''U'' AND B.ActorId=U.ActorId);
UPDATE M SET tipo=''RENOLD'' FROM dbo.MENU M JOIN @Origen O ON O.Id=M.id WHERE M.id<>@Padre;
-- Verificación: dos hijos activos; los anteriores conservan IDs, relaciones y asignaciones.
SELECT id,padre,padreArbol,descripcion,url,tipo FROM dbo.MENU WHERE id=@Padre OR padre=@Padre ORDER BY tipo,descripcion;
SELECT A.* FROM dbo.MENUACCESO A JOIN @Nuevos N ON N.Id=A.mac_idmenu;
SELECT P.* FROM dbo.PERFILES P JOIN @Nuevos N ON N.Id=P.idMenu;
SELECT url,COUNT(*) Cantidad FROM dbo.MENU WHERE tipo=''EXPERTICIA'' AND padre=@Padre GROUP BY url HAVING COUNT(*)>1;';
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
SELECT DB_NAME() AS BaseActual,N'005 aplicado correctamente.' AS Resultado;
