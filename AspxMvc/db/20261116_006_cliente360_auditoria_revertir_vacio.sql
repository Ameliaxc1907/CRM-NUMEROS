-- MANUAL. Retirar primero el codigo nuevo. Con historial, conservar esquema y datos.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID('dbo.Xperticia360InteraccionCambio','U') IS NOT NULL
    BEGIN
        DECLARE @conDatos bit;
        EXEC sys.sp_executesql N'SELECT @hay=CASE WHEN EXISTS(SELECT 1 FROM dbo.Xperticia360InteraccionCambio WITH(TABLOCKX,HOLDLOCK)) THEN 1 ELSE 0 END;',N'@hay bit OUTPUT',@hay=@conDatos OUTPUT;
        IF @conDatos=1 THROW 51633,'La auditoria contiene datos. Conserve el esquema y el historial al volver a la aplicacion anterior.',1;
    END;
    IF OBJECT_ID('dbo.TR_Cliente360InteraccionCambio_Inmutable','TR') IS NOT NULL DROP TRIGGER dbo.TR_Cliente360InteraccionCambio_Inmutable;
    IF OBJECT_ID('dbo.Xperticia360InteraccionCambio','U') IS NOT NULL DROP TABLE dbo.Xperticia360InteraccionCambio;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
