-- Verificación de solo lectura de la migración 20261023_001.
-- No modifica datos ni esquema. Ejecutar manualmente contra la base del CRM.
SET NOCOUNT ON;

SELECT
    CASE
        WHEN OBJECT_ID('dbo.GTExpedienteDevolucionDocumento', 'U') IS NULL
            THEN 'TABLA_FALTANTE'
        WHEN EXISTS
        (
            SELECT 1
            FROM sys.check_constraints
            WHERE name = 'CK_GTExpediente_TipoDoc'
              AND parent_object_id = OBJECT_ID('dbo.GTExpedienteDevolucionDocumento')
              AND definition LIKE '%COMPROBANTE_SRI%'
        )
            THEN 'MIGRACION_20261023_001_APLICADA'
        ELSE 'MIGRACION_20261023_001_PENDIENTE'
    END AS EstadoMigracion;
