-- REVERSIÓN MANUAL OPCIONAL de 005. NO ejecutar como paso normal de instalación.
-- Revisar previamente los registros SC_RenovacionMenuCambio/Permiso.
-- Conserva menús, selecciones, borradores, ventas e historiales. Solo retira permisos añadidos por 005.
SET NOCOUNT ON;
IF @@TRANCOUNT<>0
BEGIN
    RAISERROR('Cierre la transacción pendiente antes de ejecutar este script.',16,1);
    RETURN;
END;
SET XACT_ABORT ON;
IF OBJECT_ID('dbo.MENU','U') IS NULL OR OBJECT_ID('dbo.MENUACCESO','U') IS NULL OR OBJECT_ID('dbo.PERFILES','U') IS NULL
    THROW 50001,'No se encontraron MENU, MENUACCESO y PERFILES. Seleccione la misma base que utiliza el CRM.',1;
IF OBJECT_ID('dbo.SC_RenovacionMenuCambio','U') IS NULL OR OBJECT_ID('dbo.SC_RenovacionMenuPermiso','U') IS NULL
    THROW 50001,'No existe el respaldo completo de 005. Esta reversión no debe ejecutarse durante la instalación.',1;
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
    EXEC sys.sp_executesql N'UPDATE M SET tipo=C.TipoAnterior,padre=C.PadreAnterior,padreArbol=C.ArbolAnterior,
    descripcion=C.DescripcionAnterior,url=C.UrlAnterior
    FROM dbo.MENU M JOIN dbo.SC_RenovacionMenuCambio C ON C.MenuId=M.id;
DELETE A FROM dbo.MENUACCESO A JOIN dbo.SC_RenovacionMenuPermiso P ON P.MenuId=A.mac_idmenu AND P.ActorId=A.mac_idUser WHERE P.Origen=''U'';
DELETE A FROM dbo.PERFILES A JOIN dbo.SC_RenovacionMenuPermiso P ON P.MenuId=A.idMenu AND P.ActorId=A.idPerfil WHERE P.Origen=''P'';
SELECT M.* FROM dbo.MENU M JOIN dbo.SC_RenovacionMenuCambio C ON C.MenuId=M.id;';
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
SELECT DB_NAME() AS BaseActual,N'Reversión de 005 aplicada correctamente.' AS Resultado;
