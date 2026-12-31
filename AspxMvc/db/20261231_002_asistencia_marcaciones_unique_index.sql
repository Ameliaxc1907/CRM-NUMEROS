/*
 * Script propuesto (NO ejecutado automáticamente en CLOUD).
 * Objetivo: Garantizar unicidad por colaborador y fecha en dbo.Asistencia_Marcaciones
 * para reforzar el control de concurrencia ante solicitudes simultáneas.
 *
 * Pre-verificación ejecutada el 2026-12-31 (solo lectura):
 *   - No existe índice único sobre (UsuarioId, Fecha).
 *   - Duplicados históricos detectados: 0 filas.
 */

-- 1. Consulta de verificación previa (solo lectura)
SELECT UsuarioId, Fecha, COUNT(*) AS Cantidad
FROM dbo.Asistencia_Marcaciones
GROUP BY UsuarioId, Fecha
HAVING COUNT(*) > 1;
GO

-- 2. Creación condicional del índice único (ejecutar únicamente con ventana autorizada)
IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.Asistencia_Marcaciones')
      AND is_unique = 1
      AND name = 'UX_Asistencia_Marcaciones_UsuarioFecha'
)
AND NOT EXISTS
(
    SELECT 1
    FROM dbo.Asistencia_Marcaciones
    GROUP BY UsuarioId, Fecha
    HAVING COUNT(*) > 1
)
BEGIN
    CREATE UNIQUE INDEX UX_Asistencia_Marcaciones_UsuarioFecha
        ON dbo.Asistencia_Marcaciones (UsuarioId, Fecha);
END;
GO
