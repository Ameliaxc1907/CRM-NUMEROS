-- ============================================================================
-- SCRIPT 1: CATEGORIA COMERCIAL EN dbo.CLIENTES
-- Uso: Ejecutar manualmente primero en LOCAL y posteriormente en CLOUD
--      (previa auditoria de estructura en CLOUD).
-- ============================================================================
IF COL_LENGTH('dbo.CLIENTES', 'categoriaComercial') IS NULL
BEGIN
    ALTER TABLE dbo.CLIENTES
        ADD categoriaComercial varchar(10) NULL;
END
GO

-- Verificacion (solo lectura)
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_SCHEMA = 'dbo'
  AND TABLE_NAME = 'CLIENTES'
  AND COLUMN_NAME = 'categoriaComercial';
GO
