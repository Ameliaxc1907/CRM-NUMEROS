-- Cliente 360 - Fase 14: verificacion de solo lectura para etiquetas.
SELECT
    CASE WHEN OBJECT_ID(N'dbo.Xperticia360Etiqueta', N'U') IS NOT NULL THEN N'PRESENTE' ELSE N'AUSENTE' END AS CatalogoEtiquetas,
    CASE WHEN OBJECT_ID(N'dbo.Xperticia360InteraccionEtiqueta', N'U') IS NOT NULL THEN N'PRESENTE' ELSE N'AUSENTE' END AS RelacionEtiquetas,
    (SELECT COUNT(*) FROM dbo.Xperticia360Etiqueta WHERE Activo = 1) AS EtiquetasActivas;
