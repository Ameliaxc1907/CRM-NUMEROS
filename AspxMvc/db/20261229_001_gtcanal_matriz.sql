-- Script propuesto (NO EJECUTADO AUTOMATICAMENTE)
-- Objetivo: Incorporar el canal MATRIZ en dbo.GTCANAL sin eliminar ni desactivar canales historicos.
-- Base destino: LOCAL primero (db_aab800_numerosacesores). Validar por separado en CLOUD.

IF NOT EXISTS (
    SELECT 1
    FROM dbo.GTCANAL
    WHERE UPPER(LTRIM(RTRIM(descripcion))) = 'MATRIZ'
)
BEGIN
    INSERT INTO dbo.GTCANAL (descripcion, estado)
    VALUES ('MATRIZ', 1);
END
GO

-- Verificacion posterior (solo lectura)
SELECT idCanal, descripcion, estado
FROM dbo.GTCANAL
ORDER BY idCanal;
GO
