-- Cliente 360 - Fase 12: verificacion de solo lectura para alertas manuales.
SELECT
    CASE WHEN OBJECT_ID(N'dbo.Xperticia360AlertaManual', N'U') IS NOT NULL THEN N'PRESENTE' ELSE N'AUSENTE' END AS TablaAlertasManuales,
    CASE WHEN OBJECT_ID(N'dbo.Xperticia360AlertaManualCambio', N'U') IS NOT NULL THEN N'PRESENTE' ELSE N'AUSENTE' END AS TablaCambiosAlerta,
    (SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.Xperticia360AlertaManual') AND is_disabled = 0) AS ChecksAlerta,
    (SELECT COUNT(*) FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.Xperticia360AlertaManual') AND is_disabled = 0) AS ForeaneasAlerta;
