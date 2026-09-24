-- EJECUCIÓN MANUAL ÚNICAMENTE. No se ejecuta desde la aplicación.
-- Revisar antes de cargar: régimen privado Código del Trabajo, ejercicio 2026.
-- Sin estos parámetros vigentes, NominaMotor rechaza el cálculo con un error controlado.
-- Fuentes oficiales:
-- SBU 2026: https://www.trabajo.gob.ec/wp-content/plugins/download-monitor/download.php?force=1&id=4933
-- Código del Trabajo (jornada, horas y décimos): https://www.trabajo.gob.ec/wp-content/uploads/2024/01/CODIGO_DEL_TRABAJO.pdf
-- Tasas IESS privado: https://www.iess.gob.ec/es/preguntas-frecuentes-afiliacion
-- Base de aportación IESS: https://www.iess.gob.ec/web/empleador/obligaciones
-- HORAS_MENSUALES_POR_HORA_SEMANAL=6 es la equivalencia operativa 240/40
-- para la base horaria mensual; en jornada parcial usa las horas contractuales.
-- Esta parametrización no resuelve el complemento especial de salud IESS en
-- jornada parcial; ese caso requiere definición adicional antes del cierre.

SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID(N'dbo.NominaParametroVigente', N'U') IS NULL
        THROW 51020, N'Primero ejecute manualmente CrearNomina.sql.', 1;
    IF EXISTS (SELECT 1 FROM dbo.NominaParametroVigente
               WHERE Regimen='PRIVADO_CT' AND Ambito='GENERAL'
                 AND Desde='20260101' AND Clave IN
                 ('SBU','IESS_PERSONAL_PRIVADO','IESS_PATRONAL_PRIVADO',
                  'DIVISOR_DECIMOS','HORAS_SEMANA_COMPLETA',
                  'HORAS_MENSUALES_POR_HORA_SEMANAL','FACTOR_HORA_50','FACTOR_HORA_100'))
        THROW 51021, N'Ya existe al menos un parámetro 2026; revise vigencias antes de cargar para evitar duplicados.', 1;

    INSERT dbo.NominaParametroVigente
        (Clave,TipoValor,ValorDecimal,Regimen,Ambito,Desde,Hasta,Fuente,Version)
    VALUES
        ('SBU','DECIMAL',482.00000000,'PRIVADO_CT','GENERAL','20260101','20270101',
         N'Acuerdo Ministerial SBU 2026: https://www.trabajo.gob.ec/wp-content/plugins/download-monitor/download.php?force=1&id=4933','2026-01'),
        ('IESS_PERSONAL_PRIVADO','DECIMAL',0.09450000,'PRIVADO_CT','GENERAL','20260101','20270101',
         N'IESS, tasa sector privado: https://www.iess.gob.ec/es/preguntas-frecuentes-afiliacion','2026-01'),
        ('IESS_PATRONAL_PRIVADO','DECIMAL',0.11150000,'PRIVADO_CT','GENERAL','20260101','20270101',
         N'IESS, tasa sector privado: https://www.iess.gob.ec/es/preguntas-frecuentes-afiliacion','2026-01'),
        ('DIVISOR_DECIMOS','DECIMAL',12.00000000,'PRIVADO_CT','GENERAL','20260101','20270101',
         N'Código del Trabajo, arts. 111 y 113; décima tercera y cuarta parte mensual: https://www.trabajo.gob.ec/wp-content/uploads/2024/01/CODIGO_DEL_TRABAJO.pdf','2026-01'),
        ('HORAS_SEMANA_COMPLETA','DECIMAL',40.00000000,'PRIVADO_CT','GENERAL','20260101','20270101',
         N'Código del Trabajo, art. 47, jornada ordinaria: https://www.trabajo.gob.ec/wp-content/uploads/2024/01/CODIGO_DEL_TRABAJO.pdf','2026-01'),
        ('HORAS_MENSUALES_POR_HORA_SEMANAL','DECIMAL',6.00000000,'PRIVADO_CT','GENERAL','20260101','20270101',
         N'Equivalencia operativa de la base mensual 240 horas / jornada semanal de 40 horas; revisar por contrato y vigencia','2026-01'),
        ('FACTOR_HORA_50','DECIMAL',1.50000000,'PRIVADO_CT','GENERAL','20260101','20270101',
         N'Código del Trabajo, art. 55, recargo 50 %: https://www.trabajo.gob.ec/wp-content/uploads/2024/01/CODIGO_DEL_TRABAJO.pdf','2026-01'),
        ('FACTOR_HORA_100','DECIMAL',2.00000000,'PRIVADO_CT','GENERAL','20260101','20270101',
         N'Código del Trabajo, art. 55, recargo 100 %: https://www.trabajo.gob.ec/wp-content/uploads/2024/01/CODIGO_DEL_TRABAJO.pdf','2026-01');
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
