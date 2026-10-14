-- EJECUCIÓN MANUAL después de 20261014_001. No cambia ventas, pagos ni borradores existentes.
-- Ejecutar el archivo completo en la misma base que usa el CRM. No requiere modo SQLCMD.
SET NOCOUNT ON;
IF @@TRANCOUNT<>0
BEGIN
    RAISERROR('Cierre la transacción pendiente antes de ejecutar este script.',16,1);
    RETURN;
END;
SET XACT_ABORT ON;
IF OBJECT_ID('dbo.SC_Renovacion','U') IS NULL
BEGIN
    DECLARE @ErrorBase nvarchar(2048)=N'En la base ['+DB_NAME()+N'] no existe dbo.SC_Renovacion. Ejecute primero 20261014_001_renovaciones.sql en esta misma base y después repita 004.';
    THROW 50001,@ErrorBase,1;
END;
IF COL_LENGTH('dbo.SC_Renovacion','Id')<>4 OR COL_LENGTH('dbo.SC_Renovacion','Id') IS NULL
    THROW 50001,'dbo.SC_Renovacion no tiene el Id esperado. No se ha modificado la base.',1;

BEGIN TRY
    BEGIN TRANSACTION;
    -- Compilar la FK solo DESPUÉS de comprobar su tabla de destino; evita la referencia
    -- anticipada del editor SQL a una tabla creada en el archivo 001.
    IF OBJECT_ID('dbo.SC_RenovacionSeleccion','U') IS NULL
        EXEC sys.sp_executesql N'CREATE TABLE dbo.SC_RenovacionSeleccion (
            UsuarioId int NOT NULL,
            RenovacionId int NOT NULL,
            Seleccionada bit NOT NULL,
            FechaModificacion datetime2 NOT NULL CONSTRAINT DF_SC_RenovacionSeleccion_Fecha DEFAULT SYSUTCDATETIME(),
            CONSTRAINT PK_SC_RenovacionSeleccion PRIMARY KEY(UsuarioId,RenovacionId),
            CONSTRAINT FK_SC_RenovacionSeleccion_Renovacion FOREIGN KEY(RenovacionId) REFERENCES dbo.SC_Renovacion(Id)
        );';
    IF COL_LENGTH('dbo.SC_RenovacionSeleccion','UsuarioId') IS NULL
        OR COL_LENGTH('dbo.SC_RenovacionSeleccion','RenovacionId') IS NULL
        OR COL_LENGTH('dbo.SC_RenovacionSeleccion','Seleccionada') IS NULL
        OR COL_LENGTH('dbo.SC_RenovacionSeleccion','FechaModificacion') IS NULL
        THROW 50001,'SC_RenovacionSeleccion existe con un formato distinto del esperado. No se borraron ni reemplazaron sus datos.',1;
    -- También permite reparar una tabla existente a la que le faltara esta relación.
    IF NOT EXISTS(SELECT 1 FROM sys.foreign_key_columns
        WHERE parent_object_id=OBJECT_ID('dbo.SC_RenovacionSeleccion')
        AND referenced_object_id=OBJECT_ID('dbo.SC_Renovacion')
        AND COL_NAME(parent_object_id,parent_column_id)='RenovacionId'
        AND COL_NAME(referenced_object_id,referenced_column_id)='Id')
        EXEC sys.sp_executesql N'ALTER TABLE dbo.SC_RenovacionSeleccion WITH CHECK
            ADD CONSTRAINT FK_SC_RenovacionSeleccion_Renovacion FOREIGN KEY(RenovacionId) REFERENCES dbo.SC_Renovacion(Id);';
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
-- Verificación. Reversión conservadora: conservar esta tabla; contiene trabajo de usuarios.
SELECT DB_NAME() AS BaseActual,OBJECT_ID('dbo.SC_Renovacion') AS TablaRenovacion,OBJECT_ID('dbo.SC_RenovacionSeleccion') AS TablaSeleccion;
EXEC sys.sp_executesql N'SELECT UsuarioId,RenovacionId,Seleccionada,FechaModificacion
    FROM dbo.SC_RenovacionSeleccion ORDER BY UsuarioId,RenovacionId;';
SELECT name,is_disabled,is_not_trusted FROM sys.foreign_keys
    WHERE parent_object_id=OBJECT_ID('dbo.SC_RenovacionSeleccion');
