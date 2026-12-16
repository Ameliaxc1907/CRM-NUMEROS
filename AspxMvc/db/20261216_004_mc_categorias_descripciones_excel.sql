-- ============================================================================
-- Script idempotente (NO EJECUTADO AUTOMATICAMENTE - ejecutar manualmente)
-- Actualiza únicamente Categoria, Nombre y Orden de dbo.GTCOTIZACION_MC_OPERACIONES
-- para reflejar exactamente las 13 categorías y 20 operaciones del Excel LLENAR,
-- conservando intactos todos los códigos internos (Codigo) y tiempos estándar.
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTCOTIZACION_MC_OPERACIONES', 'U') IS NOT NULL
    BEGIN
        MERGE dbo.GTCOTIZACION_MC_OPERACIONES AS tgt
        USING (VALUES
            ('INT_VTA_EMISION_FACT',    'INTEGRAL',    N'VENTAS',                         N'Emisión de facturas de venta',                   3.00,  1, 0, 10),
            ('INT_VTA_REGISTRO_COBROS', 'INTEGRAL',    N'VENTAS',                         N'Registro de cobros de clientes',                 2.00,  1, 0, 20),
            ('INT_COM_INGRESO_FACT',    'INTEGRAL',    N'COMPRAS',                        N'Ingreso de facturas de compra',                  3.00,  1, 0, 30),
            ('INT_COM_REGISTRO_PAGOS',  'INTEGRAL',    N'COMPRAS',                        N'Registro de pagos',                              5.00,  1, 0, 40),
            ('INT_COM_LIQ_EXTERIOR',    'INTEGRAL',    N'COMPRAS',                        N'Elaboración Liquidación de compras exterior',    5.00,  1, 0, 50),
            ('INT_RET_INGRESO',         'INTEGRAL',    N'RETENCIONES',                    N'Ingreso de retenciones',                         2.00,  1, 0, 60),
            ('INT_RET_EMISION',         'INTEGRAL',    N'RETENCIONES',                    N'Emisión de retenciones',                         4.00,  1, 0, 70),
            ('INT_CTL_CONC_BANCARIA',   'INTEGRAL',    N'CONCILIACIÓN BANCARIA',          N'Conciliación de movimiento bancario',           60.00,  1, 1, 80),
            ('INT_CTL_CONC_TARJETAS',   'INTEGRAL',    N'CONCILIACIÓN BANCARIA TARJETA',  N'Conciliación tarjeta de crédito',               60.00,  1, 1, 90),
            ('INT_CTL_PROCESO_NOMINA',  'INTEGRAL',    N'NÓMINA',                         N'Proceso de nómina por empleado',                60.00,  1, 1, 100),
            ('INT_TRI_DECLARACIONES',   'INTEGRAL',    N'DECLARACIONES TRIBUTARIAS',      N'Elaboración de declaración tributaria',         60.00,  1, 1, 110),
            ('INT_GES_REUNION_MENSUAL', 'INTEGRAL',    N'REUNION MENSUAL',                N'Reunión mensual',                               60.00,  1, 1, 120),
            ('INT_CTL_ELAB_BALANCES',   'INTEGRAL',    N'GENERACION DE BALANCES',         N'Elaboracion de balances',                       60.00,  1, 1, 130),
            ('INT_CTL_LIQ_VIAJES',      'INTEGRAL',    N'LIQUIDACION DE VIAJES',          N'Ingreso de comprobantes',                       60.00,  1, 0, 140),
            ('INT_CTL_ORDENES_PAGO',    'INTEGRAL',    N'PAGOS Cash Management Produbanco',N'Ingreso de ordenes de pago',                    3.00,  1, 1, 150),
            ('INT_CTL_DEPRECIACION_AF', 'INTEGRAL',    N'ACTIVOS FIJOS',                  N'Control de la depreciación',                     4.00,  1, 0, 160),
            ('INT_CTL_CAJA_CHICA',      'INTEGRAL',    N'CAJA CHICA',                     N'Registro contable caja Chica',                  30.00,  1, 0, 170),

            ('SUP_VTA_REVISION_FACT',   'SUPERVISION', N'VENTAS',                         N'Revisión de Facturas de venta',                  2.00,  1, 0, 10),
            ('SUP_COM_REVISION_FACT',   'SUPERVISION', N'COMPRAS',                        N'Revisión de facturas de compra',                 2.00,  1, 0, 20),
            ('SUP_RET_REVISION',        'SUPERVISION', N'RETENCIONES',                    N'Revisión de las retenciones',                    2.00,  1, 0, 30),
            ('SUP_CTL_CONC_BANCARIA',   'SUPERVISION', N'CONCILIACIÓN BANCARIA',          N'Conciliación de movimiento bancario',           60.00,  1, 1, 40),
            ('SUP_CTL_CONC_TARJETAS',   'SUPERVISION', N'CONCILIACIÓN BANCARIA TARJETA',  N'Conciliación tarjeta de crédito',               60.00,  1, 1, 50),
            ('SUP_CTL_PROCESO_NOMINA',  'SUPERVISION', N'NÓMINA',                         N'Proceso de nómina por empleado',                60.00,  1, 1, 60),
            ('SUP_TRI_DECLARACIONES',   'SUPERVISION', N'DECLARACIONES TRIBUTARIAS',      N'Elaboración de declaración tributaria',         60.00,  1, 1, 70),
            ('SUP_GES_REUNION_MENSUAL', 'SUPERVISION', N'REUNION MENSUAL',                N'Reunión mensual',                               60.00,  1, 1, 80),
            ('SUP_CTL_ELAB_BALANCES',   'SUPERVISION', N'GENERACION DE BALANCES',         N'Elaboracion de balances',                       60.00,  1, 1, 90),
            ('SUP_CTL_LIQ_VIAJES',      'SUPERVISION', N'LIQUIDACION DE VIAJES',          N'Ingreso de comprobantes',                       60.00,  1, 1, 100),
            ('SUP_CTL_ORDENES_PAGO',    'SUPERVISION', N'PAGOS Cash Management Produbanco',N'Ingreso de ordenes de pago',                    3.00,  1, 1, 110),
            ('SUP_CTL_DEPRECIACION_AF', 'SUPERVISION', N'ACTIVOS FIJOS',                  N'Control de la depreciación',                     4.00,  1, 0, 120),
            ('SUP_CTL_CAJA_CHICA',      'SUPERVISION', N'CAJA CHICA',                     N'Registro contable caja Chica',                  30.00,  1, 0, 130)
        ) AS src (Codigo, Modalidad, Categoria, Nombre, TiempoEstandarMin, TieneEstandarAprobado, PendienteAprobacion, Orden)
        ON tgt.Codigo = src.Codigo
        WHEN MATCHED THEN
            UPDATE SET
                tgt.Categoria = src.Categoria,
                tgt.Nombre = src.Nombre,
                tgt.Orden = src.Orden
        WHEN NOT MATCHED THEN
            INSERT (Codigo, Modalidad, Categoria, Nombre, TiempoEstandarMin, TieneEstandarAprobado, PendienteAprobacion, Orden)
            VALUES (src.Codigo, src.Modalidad, src.Categoria, src.Nombre, src.TiempoEstandarMin, src.TieneEstandarAprobado, src.PendienteAprobacion, src.Orden);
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
