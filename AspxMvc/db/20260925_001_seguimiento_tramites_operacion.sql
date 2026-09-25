SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.GTSEGUIMIENTOTRAMITES', N'U') IS NULL
        THROW 50001, 'No existe dbo.GTSEGUIMIENTOTRAMITES. Ejecute primero las migraciones base de Seguimiento.', 1;

    IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'fechaRespuestaProvidencia') IS NULL
        ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES ADD fechaRespuestaProvidencia DATETIME NULL;

    IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'fechaEmision') IS NULL
        ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES ADD fechaEmision DATETIME NULL;

    IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'observacion') IS NULL
        ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES ADD observacion NVARCHAR(2000) NULL;

    DECLARE @FormaPagoManualCreada BIT = 0;
    IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES', 'formaPagoManual') IS NULL
    BEGIN
        ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES
            ADD formaPagoManual BIT NOT NULL
                CONSTRAINT DF_GTSEGUIMIENTOTRAMITES_formaPagoManual DEFAULT(0);
        SET @FormaPagoManualCreada = 1;
    END;

    IF @FormaPagoManualCreada = 1
    BEGIN
        EXEC(N'
            UPDATE dbo.GTSEGUIMIENTOTRAMITES
            SET formaPago = CASE
                WHEN UPPER(LTRIM(RTRIM(ISNULL(formaPago, '''')))) IN (''NOTA DE CREDITO'', ''NOTA DE CRÉDITO'', ''NOTA CREDITO'', ''N/C'') THEN N''NOTA DE CREDITO''
                WHEN UPPER(LTRIM(RTRIM(ISNULL(formaPago, '''')))) IN (''BANCO'', ''TRANSFERENCIA'', ''TRANSFERENCIA BANCARIA'', ''ACREDITACION'', ''ACREDITACIÓN'') THEN N''BANCO''
                WHEN LTRIM(RTRIM(ISNULL(formaPago, ''''))) = '''' THEN NULL
                ELSE N''NO APLICA''
            END
            WHERE formaPago IS NOT NULL;

            UPDATE dbo.GTSEGUIMIENTOTRAMITES
            SET formaPagoManual = 1
            WHERE formaPago IS NOT NULL;
        ');
    END;

    EXEC(N'
        UPDATE dbo.GTSEGUIMIENTOTRAMITES
        SET estadoSri = CASE
            WHEN UPPER(LTRIM(RTRIM(ISNULL(estadoSri, '''')))) = ''CONTESTACION''
              OR estadoCrm = ''CONTESTACION'' OR nroContestacion IS NOT NULL OR pdfContestacion IS NOT NULL
                THEN N''CONTESTACION''
            WHEN UPPER(LTRIM(RTRIM(ISNULL(estadoSri, '''')))) = ''PROVIDENCIA''
              OR estadoCrm = ''PROVIDENCIA'' OR nroProvidencia IS NOT NULL OR pdfProvidencia IS NOT NULL
                THEN N''PROVIDENCIA''
            WHEN UPPER(LTRIM(RTRIM(ISNULL(estadoSri, '''')))) = ''NOTIFICADO'' OR estadoCrm = ''NOTIFICADO''
                THEN N''NOTIFICADO''
            ELSE NULL
        END
        WHERE estadoSri IS NOT NULL
           OR estadoCrm IN (''NOTIFICADO'', ''PROVIDENCIA'', ''CONTESTACION'')
           OR nroProvidencia IS NOT NULL
           OR pdfProvidencia IS NOT NULL
           OR nroContestacion IS NOT NULL
           OR pdfContestacion IS NOT NULL;
    ');

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
