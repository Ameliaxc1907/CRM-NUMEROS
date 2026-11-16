SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.Xperticia360Interaccion', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Xperticia360Interaccion', N'ResumenHtml') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.Xperticia360Interaccion WHERE ResumenHtml IS NOT NULL)
    BEGIN
        RAISERROR(N'No se revierte la columna ResumenHtml porque existen interacciones con contenido enriquecido.', 16, 1);
        RETURN;
    END

    ALTER TABLE dbo.Xperticia360Interaccion
        DROP COLUMN ResumenHtml;
END
GO
