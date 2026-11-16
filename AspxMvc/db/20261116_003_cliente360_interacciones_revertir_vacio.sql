-- Reversion tecnica SOLO si la extension esta vacia. No elimina interacciones para forzar una vuelta atras.
-- Si ya hay datos, volver a una version anterior de la aplicacion conservando esta extension compatible.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID('dbo.Xperticia360Interaccion','U') IS NOT NULL
    BEGIN
        DECLARE @conDatos bit;
        EXEC sys.sp_executesql N'SELECT @hay=CASE WHEN EXISTS(SELECT 1 FROM dbo.Xperticia360Interaccion WITH(TABLOCKX,HOLDLOCK)) THEN 1 ELSE 0 END;',N'@hay bit OUTPUT',@hay=@conDatos OUTPUT;
        IF @conDatos=1
            THROW 51626,'No se puede retirar la extension: existen interacciones. Conserve el modelo y los datos al volver a la aplicacion anterior.',1;
    END;
    IF OBJECT_ID('dbo.TR_Cliente360Atencion_ProtegerOrigen','TR') IS NOT NULL
        DROP TRIGGER dbo.TR_Cliente360Atencion_ProtegerOrigen;
    IF OBJECT_ID('dbo.TR_Cliente360Interaccion_Validar','TR') IS NOT NULL
        DROP TRIGGER dbo.TR_Cliente360Interaccion_Validar;
    IF OBJECT_ID('dbo.Xperticia360Interaccion','U') IS NOT NULL
        DROP TABLE dbo.Xperticia360Interaccion;
    COMMIT TRANSACTION;
    PRINT 'Extension vacia retirada. El historial y los datos originales permanecen intactos.';
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
