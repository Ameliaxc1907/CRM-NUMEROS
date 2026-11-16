-- Cliente 360 - Fase 11: verificacion de solo lectura para preferencias.
SELECT
    CASE WHEN OBJECT_ID(N'dbo.Xperticia360Preferencia', N'U') IS NOT NULL THEN N'PRESENTE' ELSE N'AUSENTE' END AS TablaPreferencias,
    (SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.Xperticia360Preferencia') AND is_disabled = 0) AS ChecksActivos,
    (SELECT COUNT(*) FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.Xperticia360Preferencia') AND is_disabled = 0) AS ForeaneasActivas,
    (SELECT COUNT(*) FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Xperticia360Preferencia') AND name = N'UX_Xperticia360Preferencia_Vigente') AS IndiceUnicoVigente;
