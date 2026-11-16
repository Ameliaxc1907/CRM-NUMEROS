SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.Xperticia360Interaccion', N'U') IS NULL
BEGIN
    RAISERROR(N'La tabla dbo.Xperticia360Interaccion no existe. Ejecute primero los scripts de las fases anteriores.', 16, 1);
    RETURN;
END

IF COL_LENGTH(N'dbo.Xperticia360Interaccion', N'ResumenHtml') IS NULL
BEGIN
    ALTER TABLE dbo.Xperticia360Interaccion
        ADD ResumenHtml NVARCHAR(MAX) NULL;
END
GO
