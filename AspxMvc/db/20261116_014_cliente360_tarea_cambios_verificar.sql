-- Cliente 360 - Fase 10: verificacion de solo lectura para historial de tareas.
SELECT
    CASE WHEN OBJECT_ID(N'dbo.Xperticia360TareaCambio', N'U') IS NOT NULL THEN N'PRESENTE' ELSE N'AUSENTE' END AS TablaCambiosTarea,
    (SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.Xperticia360TareaCambio') AND is_disabled = 0) AS ChecksActivos,
    (SELECT COUNT(*) FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.Xperticia360TareaCambio') AND is_disabled = 0) AS ForeaneasActivas,
    (SELECT COUNT(*) FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Xperticia360TareaCambio') AND name = N'IX_Xperticia360TareaCambio_Cliente_Tarea') AS IndiceEsperado;
