-- Cliente 360 - Fase 09: verificacion de solo lectura para tareas vinculadas.
SELECT
    CASE WHEN OBJECT_ID(N'dbo.Xperticia360InteraccionTarea', N'U') IS NOT NULL THEN N'PRESENTE' ELSE N'AUSENTE' END AS TablaTareasVinculadas,
    (SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.Xperticia360InteraccionTarea') AND is_disabled = 0) AS ChecksActivos,
    (SELECT COUNT(*) FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.Xperticia360InteraccionTarea') AND is_disabled = 0) AS ForeaneasActivas,
    (SELECT COUNT(*) FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Xperticia360InteraccionTarea') AND name IN (N'UQ_Xperticia360InteraccionTarea', N'UQ_Xperticia360InteraccionTarea_Operacion', N'IX_Xperticia360InteraccionTarea_Cliente_Tarea')) AS IndicesEsperados;
