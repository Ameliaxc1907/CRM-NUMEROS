MERGE dbo.CobranzaPrioridadConfig AS destino
USING
(
    SELECT 'PROMESA_INCUMPLIDA' AS CriterioCodigo, 'Promesa incumplida' AS Descripcion, CAST(1000 AS DECIMAL(18,2)) AS Peso, 1 AS OrdenVisual
    UNION ALL SELECT 'ACUERDO_INCUMPLIDO', 'Acuerdo incumplido', 900, 2
    UNION ALL SELECT 'FACTURA_VENCIDA', 'Factura vencida', 500, 3
    UNION ALL SELECT 'DIA_MORA', 'Peso por dia de mora', 2, 4
    UNION ALL SELECT 'MONTO_ALTO', 'Peso por cada 100 monetarios pendientes', 1, 5
    UNION ALL SELECT 'SIN_GESTION_RECIENTE', 'Sin gestion reciente', 150, 6
    UNION ALL SELECT 'VARIAS_FACTURAS', 'Multiples documentos vencidos', 200, 7
    UNION ALL SELECT 'CLIENTE_ESTRATEGICO', 'Cliente estrategico', 250, 8
) AS origen
ON destino.CriterioCodigo = origen.CriterioCodigo
WHEN MATCHED THEN
    UPDATE SET
        destino.Descripcion = origen.Descripcion,
        destino.Peso = origen.Peso,
        destino.Activo = 1,
        destino.OrdenVisual = origen.OrdenVisual
WHEN NOT MATCHED THEN
    INSERT (CriterioCodigo, Descripcion, Peso, Activo, OrdenVisual)
    VALUES (origen.CriterioCodigo, origen.Descripcion, origen.Peso, 1, origen.OrdenVisual);
GO
