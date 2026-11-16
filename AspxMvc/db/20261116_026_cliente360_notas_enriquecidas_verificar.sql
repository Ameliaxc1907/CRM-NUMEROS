SET NOCOUNT ON;

SELECT
    CASE WHEN COL_LENGTH(N'dbo.Xperticia360Interaccion', N'ResumenHtml') IS NOT NULL
         THEN N'PRESENTE' ELSE N'AUSENTE' END AS ColumnaResumenHtml,
    (SELECT COUNT(*)
     FROM dbo.Xperticia360Interaccion
     WHERE ResumenHtml IS NOT NULL) AS InteraccionesConHtml;
GO
