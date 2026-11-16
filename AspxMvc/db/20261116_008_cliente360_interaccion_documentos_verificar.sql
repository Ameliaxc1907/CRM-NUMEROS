-- Cliente 360 - Fase 07: verificacion de solo lectura para documentos vinculados.
SELECT
    CASE WHEN OBJECT_ID(N'dbo.Xperticia360InteraccionDocumento', N'U') IS NOT NULL THEN N'PRESENTE' ELSE N'AUSENTE' END AS TablaDocumentosVinculados,
    (SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.Xperticia360InteraccionDocumento') AND is_disabled = 0) AS ChecksActivos,
    (SELECT COUNT(*) FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.Xperticia360InteraccionDocumento') AND is_disabled = 0) AS ForeaneasActivas,
    (SELECT COUNT(*) FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Xperticia360InteraccionDocumento') AND name IN (N'UQ_Xperticia360InteraccionDocumento', N'IX_Xperticia360InteraccionDocumento_Cliente_Doc')) AS IndicesEsperados;
