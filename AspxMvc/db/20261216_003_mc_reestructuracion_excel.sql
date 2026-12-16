-- ============================================================================
-- Script idempotente (NO EJECUTADO AUTOMATICAMENTE - ejecutar manualmente)
-- Reestructuración funcional del Cotizador de Manejo Contable según Excel:
--   1. Completa operaciones faltantes en INTEGRAL y SUPERVISION (actividades comunes).
--   2. Ajusta periodicidad de ADI a 'MENSUAL' según celda B33 de OTROS SERVICIOS CONTABLES
--      (pendiente validación contable).
--   3. Agrega columnas estructuradas PeriodoMes y PeriodoAnio en cabecera (opcional).
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTCOTIZACION_MC_OPERACIONES', 'U') IS NOT NULL
    BEGIN
        MERGE dbo.GTCOTIZACION_MC_OPERACIONES AS tgt
        USING (VALUES
            ('INT_CTL_LIQ_VIAJES',       'INTEGRAL',    N'CONTROL',    N'Ingreso de comprobantes de liquidación de viajes', 60.00, 1, 0, N'Estándar Excel: 60.0 min (observación: 3 liquidaciones ≈ 1h)', 115),
            ('SUP_CTL_PROCESO_NOMINA',   'SUPERVISION', N'CONTROL',    N'Proceso de nómina por empleado',                   60.00, 1, 1, N'Estándar base Excel: 60.0 min (validar alcance en supervisión)', 55),
            ('SUP_CTL_LIQ_VIAJES',       'SUPERVISION', N'CONTROL',    N'Ingreso de comprobantes de liquidación de viajes', 60.00, 1, 1, N'Estándar base Excel: 60.0 min', 85),
            ('SUP_CTL_ORDENES_PAGO',     'SUPERVISION', N'CONTROL',    N'Ingreso de órdenes de pago',                        3.00, 1, 1, N'Estándar base Excel: 3.0 min', 90),
            ('SUP_CTL_DEPRECIACION_AF',  'SUPERVISION', N'CONTROL',    N'Control de depreciación de activos fijos',          4.00, 1, 0, N'Estándar base Excel: 4.0 min', 95),
            ('SUP_CTL_CAJA_CHICA',       'SUPERVISION', N'CONTROL',    N'Registro contable de caja chica',                  30.00, 1, 0, N'Estándar base Excel: 30.0 min', 100)
        ) AS src (Codigo, Modalidad, Categoria, Nombre, TiempoEstandarMin, TieneEstandarAprobado, PendienteAprobacion, Observacion, Orden)
        ON tgt.Codigo = src.Codigo
        WHEN NOT MATCHED THEN
            INSERT (Codigo, Modalidad, Categoria, Nombre, TiempoEstandarMin, TieneEstandarAprobado, PendienteAprobacion, Observacion, Orden)
            VALUES (src.Codigo, src.Modalidad, src.Categoria, src.Nombre, src.TiempoEstandarMin, src.TieneEstandarAprobado, src.PendienteAprobacion, src.Observacion, src.Orden);

        -- Desactivar SUP_CTL_REVISION_NOMINA si fue reemplazada por actividad común SUP_CTL_PROCESO_NOMINA
        UPDATE dbo.GTCOTIZACION_MC_OPERACIONES
        SET Activo = 0
        WHERE Codigo = 'SUP_CTL_REVISION_NOMINA';
    END;

    IF OBJECT_ID('dbo.GTCOTIZACION_MC_SERVICIOS_ADICIONALES', 'U') IS NOT NULL
    BEGIN
        UPDATE dbo.GTCOTIZACION_MC_SERVICIOS_ADICIONALES
        SET Periodicidad = 'MENSUAL',
            Observacion = N'0:$20 | 1-5:$40 | 6-10:$80 | 11-15:$160 | 16-20:$320 (Excel clasifica como Mensual; validar con Contabilidad)'
        WHERE Codigo = 'SRV_ADI_DIVIDENDOS';
    END;

    IF OBJECT_ID('dbo.GTCOTIZACION_MANEJO_CONTABLE', 'U') IS NOT NULL
    BEGIN
        IF COL_LENGTH('dbo.GTCOTIZACION_MANEJO_CONTABLE', 'PeriodoMes') IS NULL
            ALTER TABLE dbo.GTCOTIZACION_MANEJO_CONTABLE ADD PeriodoMes INT NULL;

        IF COL_LENGTH('dbo.GTCOTIZACION_MANEJO_CONTABLE', 'PeriodoAnio') IS NULL
            ALTER TABLE dbo.GTCOTIZACION_MANEJO_CONTABLE ADD PeriodoAnio INT NULL;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    DECLARE @ErrMsg NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @ErrSev INT = ERROR_SEVERITY();
    DECLARE @ErrState INT = ERROR_STATE();
    RAISERROR(@ErrMsg, @ErrSev, @ErrState);
END CATCH;
GO
