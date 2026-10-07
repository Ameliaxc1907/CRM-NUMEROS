-- Ejecutar manualmente en cada base de datos que utilice esta versión del CRM.
-- Este script NO activa el proceso. Sin configuración explícita, permanece INACTIVO.
-- Para activarlo al publicar, cambiar en App_Data/CambioPasswordObligatorio.config:
-- <add key="CambioPasswordObligatorioActivo" value="true" />
-- Para desactivarlo, usar value="false". Primero instalar este script.
-- Se reutiliza appSettings de Web.config; el archivo externo conserva las sesiones al cambiar.
-- Los usuarios existentes reciben 0: NO se exige cambiar sus contraseñas.
-- Con el proceso activo, las asignaciones/restablecimientos de Admin reciben 1 desde la aplicación.
-- Inactivo: no se crean nuevas obligaciones ni se borran estados pendientes anteriores.
-- No se modifican contraseñas, perfiles ni permisos; repetir el script conserva los estados existentes.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Usuario', N'U') IS NULL
    THROW 50001, 'No existe la tabla dbo.Usuario en la base seleccionada.', 1;

IF COL_LENGTH(N'dbo.Usuario', N'CambioPasswordPendiente') IS NULL
    ALTER TABLE dbo.Usuario ADD CambioPasswordPendiente bit NOT NULL
        CONSTRAINT DF_Usuario_CambioPasswordPendiente DEFAULT (0) WITH VALUES;

COMMIT TRANSACTION;
