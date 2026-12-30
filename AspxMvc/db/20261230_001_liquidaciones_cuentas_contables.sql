-- ====================================================================================================
-- Script: db/20261230_001_liquidaciones_cuentas_contables.sql
-- Propósito: Parametrizar las cuentas contables oficiales del Proceso de Liquidaciones en
--            dbo.CONTCONFIGASIENTOS según el archivo PROCESO DE LIQUIDACIONES.xlsx (PLAN_NUMEROS).
-- Estado: PROPUESTO — NO EJECUTAR EN PRODUCCIÓN SIN AUTORIZACIÓN EXPRESA DE CONTABILIDAD / DBA.
-- Características:
--   * Independiente, idempotente (MERGE por transaccion + rol) y NO destructivo.
--   * No modifica CONTASIENTOS históricos ni tablas de flujo de liquidaciones.
--   * No duplica VENTAS_FACTURA (4.4 ya existe y coincide con el Excel).
--   * No crea cuentas nuevas ni altera la naturaleza DEBE/HABER del Excel.
-- ====================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.CONTPLANCUENTAS', N'U') IS NULL
        THROW 50001, 'No existe dbo.CONTPLANCUENTAS.', 1;

    IF OBJECT_ID(N'dbo.CONTCONFIGASIENTOS', N'U') IS NULL
        THROW 50002, 'No existe dbo.CONTCONFIGASIENTOS.', 1;

    -- 1. Validar que las 9 cuentas oficiales del Excel existan activas en PLAN_NUMEROS
    DECLARE @CuentasRequeridas TABLE (codigo NVARCHAR(50) NOT NULL PRIMARY KEY);
    INSERT INTO @CuentasRequeridas (codigo) VALUES
        (N'1.1.2.2'),    -- Activos Financieros Notas de credito.
        (N'2.1.3.1.4'),  -- Clientes (nota de credito)
        (N'2.1.3.1.1'),  -- Proveedores
        (N'5.2.1.9.2'),  -- Gasto reembolso negociacion nota de credito
        (N'1.1.1.3.1'),  -- Banco Pichincha
        (N'1.1.2.5.1'),  -- Clientes Comerciales
        (N'4.1.2.1'),    -- Servicios Tributarios
        (N'2.1.7.4.1'),  -- IVA sobre Ventas
        (N'4.1.8');      -- Ingresos por Reembolso de gastos

    IF EXISTS (
        SELECT 1
        FROM @CuentasRequeridas r
        WHERE NOT EXISTS (
            SELECT 1
            FROM dbo.CONTPLANCUENTAS p
            WHERE p.codigo = r.codigo
              AND p.fuente = N'PLAN_NUMEROS'
              AND ISNULL(p.estado, 1) = 1
        )
    )
    BEGIN
        THROW 50003, 'Una o más cuentas oficiales del Excel no existen activas en CONTPLANCUENTAS (fuente = PLAN_NUMEROS). Revisar antes de aplicar.', 1;
    END;

    -- 2. Registrar reglas oficiales faltantes (4.1, 4.2, 4.3, 4.5, 4.6) sin duplicar VENTAS_FACTURA (4.4)
    -- Nota: dbo.CONTCONFIGASIENTOS real tiene: id, transaccion, rol, descripcion, codigoCuenta, naturaleza, activo, fechaModificacion
    --       (no posee columna fechaCreacion ni índice único en (transaccion, rol); HOLDLOCK evita duplicados por concurrencia).
    MERGE dbo.CONTCONFIGASIENTOS WITH (HOLDLOCK) AS TARGET
    USING (VALUES
        -- 4.1. Endoso de nota de crédito al cliente
        (N'LIQ_ENDOSO_NC',             N'NC_ACTIVO',         N'Activos Financieros - Notas de crédito',            N'1.1.2.2',   N'DEBE'),
        (N'LIQ_ENDOSO_NC',             N'CLIENTES_NC',       N'Clientes (nota de crédito)',                        N'2.1.3.1.4', N'HABER'),

        -- 4.2. Pago de factura de negociación de la Bolsa de Valores mediante notas de crédito
        (N'LIQ_PAGO_FACT_NEGOCIACION', N'PROVEEDORES',       N'Proveedores',                                       N'2.1.3.1.1', N'DEBE'),
        (N'LIQ_PAGO_FACT_NEGOCIACION', N'NC_ACTIVO',         N'Activos Financieros - Notas de crédito',            N'1.1.2.2',   N'HABER'),

        -- 4.3. Transferencia del valor de las notas de crédito negociadas por la Bolsa de Valores
        (N'LIQ_TRANSF_BOLSA',          N'GASTO_NEGOCIACION', N'Gasto reembolso negociación nota de crédito',       N'5.2.1.9.2', N'DEBE'),
        (N'LIQ_TRANSF_BOLSA',          N'BANCO_PICHINCHA',   N'Banco Pichincha',                                   N'1.1.1.3.1', N'DEBE'),
        (N'LIQ_TRANSF_BOLSA',          N'NC_ACTIVO',         N'Activos Financieros - Notas de crédito',            N'1.1.2.2',   N'HABER'),

        -- 4.4. Emisión de facturas de ventas de servicios pendientes:
        --      YA EXISTE en dbo.CONTCONFIGASIENTOS como VENTAS_FACTURA:
        --      CLIENTES = 1.1.2.5.1 (DEBE), VENTAS_BASE = 4.1.2.1 (HABER), IVA_VENTAS = 2.1.7.4.1 (HABER).
        --      Se omite aquí para evitar duplicaciones.

        -- 4.5. Emisión de facturas de reembolso de la Bolsa de Valores (IVA 0% según tarifa aplicable)
        (N'LIQ_FACTURA_REEMBOLSO',     N'CLIENTES',          N'Clientes Comerciales',                              N'1.1.2.5.1', N'DEBE'),
        (N'LIQ_FACTURA_REEMBOLSO',     N'INGRESO_REEMBOLSO', N'Ingresos por Reembolso de gastos',                  N'4.1.8',     N'HABER'),
        (N'LIQ_FACTURA_REEMBOLSO',     N'IVA_VENTAS',        N'IVA sobre Ventas',                                  N'2.1.7.4.1', N'HABER'),

        -- 4.6. Pago de factura de ventas / reembolso mediante nota de crédito
        (N'LIQ_PAGO_FACT_NC',          N'CLIENTES_NC',       N'Clientes (nota de crédito)',                        N'2.1.3.1.4', N'DEBE'),
        (N'LIQ_PAGO_FACT_NC',          N'CLIENTES',          N'Clientes Comerciales',                              N'1.1.2.5.1', N'HABER')
    ) AS SOURCE (transaccion, rol, descripcion, codigoCuenta, naturaleza)
    ON (TARGET.transaccion = SOURCE.transaccion AND TARGET.rol = SOURCE.rol)
    WHEN MATCHED AND (
        TARGET.codigoCuenta <> SOURCE.codigoCuenta
        OR TARGET.naturaleza <> SOURCE.naturaleza
        OR TARGET.activo <> 1
    ) THEN
        UPDATE SET
            TARGET.descripcion = SOURCE.descripcion,
            TARGET.codigoCuenta = SOURCE.codigoCuenta,
            TARGET.naturaleza = SOURCE.naturaleza,
            TARGET.activo = 1,
            TARGET.fechaModificacion = GETDATE()
    WHEN NOT MATCHED THEN
        INSERT (transaccion, rol, descripcion, codigoCuenta, naturaleza, activo, fechaModificacion)
        VALUES (SOURCE.transaccion, SOURCE.rol, SOURCE.descripcion, SOURCE.codigoCuenta, SOURCE.naturaleza, 1, GETDATE());

    -- NOTA SOBRE ENTIDADESBANCARIAS (NO MODIFICAR HASTA CONFIRMACIÓN DE CONTABILIDAD):
    -- Actualmente dbo.ENTIDADESBANCARIAS tiene códigos heredados activos en CONTPLANCUENTAS (fuente IS NULL):
    --   codigo = 1    -> INTERNACIONAL CORRIENTE -> 1010103001 (Internacional cte 440616958)
    --   codigo = 1006 -> PICHINCHA AHORROS       -> 1010103002 (Pichincha aho)
    -- Riesgo: Compras/CompraAbonos.aspx.cs consume ENTIDADESBANCARIAS.cuentaContable como cuentaHaber en abonos de compras.
    -- Por tanto NO se debe modificar ENTIDADESBANCARIAS desde este script sin validación cruzada con Compras y Contabilidad.

    -- NOTA SOBRE DEVOLUCION_IVA_PAGO_CLIENTE:
    -- No se inserta una regla genérica DEVOLUCION_IVA_PAGO_CLIENTE porque el Excel oficial
    -- no define un asiento bajo ese nombre y no se deben inventar cuentas ni duplicar reglas.

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
