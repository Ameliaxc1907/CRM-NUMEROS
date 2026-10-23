-- Revision y ejecucion MANUAL. No rellena historicos ni cambia importes existentes.
-- Autorizacion: tres columnas anulables para congelar el IVA de cada liquidacion.
SET XACT_ABORT ON;
IF OBJECT_ID('dbo.GTLiquidacionDevolucion','U') IS NULL
    THROW 51131,'Falta GTLiquidacionDevolucion. Revisar las migraciones existentes sin reaplicarlas a ciegas.',1;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.GTLiquidacionDevolucion','PorcentajeIvaHonorarios') IS NULL
    ALTER TABLE dbo.GTLiquidacionDevolucion ADD PorcentajeIvaHonorarios DECIMAL(5,2) NULL;
IF COL_LENGTH('dbo.GTLiquidacionDevolucion','ValorIvaHonorarios') IS NULL
    ALTER TABLE dbo.GTLiquidacionDevolucion ADD ValorIvaHonorarios DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.GTLiquidacionDevolucion','TotalHonorarios') IS NULL
    ALTER TABLE dbo.GTLiquidacionDevolucion ADD TotalHonorarios DECIMAL(18,2) NULL;
IF (SELECT COUNT(*) FROM sys.columns c WHERE c.object_id=OBJECT_ID('dbo.GTLiquidacionDevolucion')
    AND c.system_type_id=TYPE_ID('decimal') AND c.is_nullable=1
    AND ((c.name='PorcentajeIvaHonorarios' AND c.precision=5 AND c.scale=2)
        OR (c.name IN ('ValorIvaHonorarios','TotalHonorarios') AND c.precision=18 AND c.scale=2))) <> 3
    THROW 51131,'El desglose de IVA existente no tiene la estructura autorizada. Revisar manualmente.',1;
COMMIT TRANSACTION;
-- Las filas con NULL siguen bloqueadas por el servicio para revision individual.
