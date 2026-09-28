SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM dbo.gtestadoproceso WHERE UPPER(LTRIM(RTRIM(ISNULL(descripcion, '')))) = 'COBRANZA')
    BEGIN
        UPDATE dbo.gtestadoproceso
           SET estado = 1
         WHERE UPPER(LTRIM(RTRIM(ISNULL(descripcion, '')))) = 'COBRANZA';
    END
    ELSE
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.gtestadoproceso WHERE idEstadoProc = 11)
            THROW 50001, 'El identificador 11 ya está utilizado por otro estado de proceso.', 1;

        INSERT INTO dbo.gtestadoproceso (idEstadoProc, descripcion, estado)
        VALUES (11, 'COBRANZA', 1);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
