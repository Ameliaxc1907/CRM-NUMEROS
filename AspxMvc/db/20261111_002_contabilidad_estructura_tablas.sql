-- ====================================================================================================
-- Script: db/20261111_002_contabilidad_estructura_tablas.sql
-- Descripcin: Estructura de tablas, columnas e ndices para el mdulo contable (Asientos, Configuracin y Plan de Cuentas)
-- Mdulo: Gestin Tributaria - Contabilidad
-- Idempotencia: Verificacin previa con OBJECT_ID y COL_LENGTH antes de aplicar cambios
-- ====================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Ampliacin de tabla CONTPLANCUENTAS (columna fuente e ndices)
    IF OBJECT_ID(N'dbo.CONTPLANCUENTAS', N'U') IS NOT NULL
    BEGIN
        IF COL_LENGTH('dbo.CONTPLANCUENTAS', 'fuente') IS NULL
        BEGIN
            ALTER TABLE dbo.CONTPLANCUENTAS ADD fuente NVARCHAR(50) NULL;
        END;

        IF COL_LENGTH('dbo.CONTPLANCUENTAS', 'detalle') IS NULL
        BEGIN
            ALTER TABLE dbo.CONTPLANCUENTAS ADD detalle NVARCHAR(10) NULL;
        END;

        IF COL_LENGTH('dbo.CONTPLANCUENTAS', 'DH') IS NULL
        BEGIN
            ALTER TABLE dbo.CONTPLANCUENTAS ADD DH NVARCHAR(10) NULL;
        END;

        IF COL_LENGTH('dbo.CONTPLANCUENTAS', 'nivel') IS NULL
        BEGIN
            ALTER TABLE dbo.CONTPLANCUENTAS ADD nivel INT NULL;
        END;

        IF COL_LENGTH('dbo.CONTPLANCUENTAS', 'padre') IS NULL
        BEGIN
            ALTER TABLE dbo.CONTPLANCUENTAS ADD padre NVARCHAR(50) NULL;
        END;

        IF COL_LENGTH('dbo.CONTPLANCUENTAS', 'tipo') IS NULL
        BEGIN
            ALTER TABLE dbo.CONTPLANCUENTAS ADD tipo NVARCHAR(50) NULL;
        END;

        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CONTPLANCUENTAS_fuente_estado_codigo' AND object_id = OBJECT_ID('dbo.CONTPLANCUENTAS'))
        BEGIN
            CREATE INDEX IX_CONTPLANCUENTAS_fuente_estado_codigo 
                ON dbo.CONTPLANCUENTAS (fuente, estado, codigo);
        END;
    END;

    -- 2. Tabla de Numeracin de Asientos: CONTNUMASIENTO
    IF OBJECT_ID(N'dbo.CONTNUMASIENTO', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.CONTNUMASIENTO
        (
            numAsiento INT NOT NULL
        );
        INSERT INTO dbo.CONTNUMASIENTO (numAsiento) VALUES (0);
    END;

    -- 3. Tabla de Asientos Contables: CONTASIENTOS
    IF OBJECT_ID(N'dbo.CONTASIENTOS', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.CONTASIENTOS
        (
            sec INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CONTASIENTOS PRIMARY KEY,
            fecha DATETIME NULL,
            cuenta NVARCHAR(50) NULL,
            movimientoTexto NVARCHAR(250) NULL,
            numAsiento NVARCHAR(50) NULL,
            descripcion NVARCHAR(500) NULL,
            debe DECIMAL(18,2) NULL CONSTRAINT DF_CONTASIENTOS_debe DEFAULT(0),
            haber DECIMAL(18,2) NULL CONSTRAINT DF_CONTASIENTOS_haber DEFAULT(0),
            idCLi INT NULL,
            idMovimiento INT NULL,
            estado BIT NULL CONSTRAINT DF_CONTASIENTOS_estado DEFAULT(1),
            observacion NVARCHAR(500) NULL,
            asientoInicial BIT NULL CONSTRAINT DF_CONTASIENTOS_asientoInicial DEFAULT(0),
            tipo NVARCHAR(50) NULL,
            ruc NVARCHAR(20) NULL,
            origen NVARCHAR(50) NULL,
            cerrado BIT NULL CONSTRAINT DF_CONTASIENTOS_cerrado DEFAULT(0),
            base DECIMAL(18,2) NULL CONSTRAINT DF_CONTASIENTOS_base DEFAULT(0),
            idRet INT NULL,
            idEmpresa INT NULL CONSTRAINT DF_CONTASIENTOS_idEmpresa DEFAULT(1),
            idTrs INT NULL CONSTRAINT DF_CONTASIENTOS_idTrs DEFAULT(1),
            idUser INT NULL,
            fechaRegistro DATETIME NULL CONSTRAINT DF_CONTASIENTOS_fechaRegistro DEFAULT(GETDATE()),
            idClasificacion INT NULL,
            formaPago NVARCHAR(50) NULL,
            tipoRelacion INT NULL
        );
    END
    ELSE
    BEGIN
        -- Asegurar columnas mnimas en caso de que la tabla ya exista previamente
        IF COL_LENGTH('dbo.CONTASIENTOS', 'movimientoTexto') IS NULL
            ALTER TABLE dbo.CONTASIENTOS ADD movimientoTexto NVARCHAR(250) NULL;
        IF COL_LENGTH('dbo.CONTASIENTOS', 'asientoInicial') IS NULL
            ALTER TABLE dbo.CONTASIENTOS ADD asientoInicial BIT NULL CONSTRAINT DF_CONTASIENTOS_asientoInicial DEFAULT(0);
        IF COL_LENGTH('dbo.CONTASIENTOS', 'cerrado') IS NULL
            ALTER TABLE dbo.CONTASIENTOS ADD cerrado BIT NULL CONSTRAINT DF_CONTASIENTOS_cerrado DEFAULT(0);
        IF COL_LENGTH('dbo.CONTASIENTOS', 'base') IS NULL
            ALTER TABLE dbo.CONTASIENTOS ADD base DECIMAL(18,2) NULL CONSTRAINT DF_CONTASIENTOS_base DEFAULT(0);
        IF COL_LENGTH('dbo.CONTASIENTOS', 'idTrs') IS NULL
            ALTER TABLE dbo.CONTASIENTOS ADD idTrs INT NULL CONSTRAINT DF_CONTASIENTOS_idTrs DEFAULT(1);
        IF COL_LENGTH('dbo.CONTASIENTOS', 'fechaRegistro') IS NULL
            ALTER TABLE dbo.CONTASIENTOS ADD fechaRegistro DATETIME NULL CONSTRAINT DF_CONTASIENTOS_fechaRegistro DEFAULT(GETDATE());
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CONTASIENTOS_numAsiento' AND object_id = OBJECT_ID('dbo.CONTASIENTOS'))
    BEGIN
        CREATE INDEX IX_CONTASIENTOS_numAsiento ON dbo.CONTASIENTOS (numAsiento, estado);
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CONTASIENTOS_idMov_origen_tipo' AND object_id = OBJECT_ID('dbo.CONTASIENTOS'))
    BEGIN
        CREATE INDEX IX_CONTASIENTOS_idMov_origen_tipo ON dbo.CONTASIENTOS (idMovimiento, origen, tipo);
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CONTASIENTOS_fecha_cuenta' AND object_id = OBJECT_ID('dbo.CONTASIENTOS'))
    BEGIN
        CREATE INDEX IX_CONTASIENTOS_fecha_cuenta ON dbo.CONTASIENTOS (fecha, cuenta);
    END;

    -- 4. Tabla de Mapeo de Cuentas Automticas: CONTCONFIGASIENTOS
    IF OBJECT_ID(N'dbo.CONTCONFIGASIENTOS', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.CONTCONFIGASIENTOS
        (
            id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CONTCONFIGASIENTOS PRIMARY KEY,
            transaccion NVARCHAR(50) NOT NULL,
            rol NVARCHAR(50) NOT NULL,
            descripcion NVARCHAR(200) NOT NULL,
            codigoCuenta NVARCHAR(50) NOT NULL,
            naturaleza NVARCHAR(10) NOT NULL,
            activo BIT NOT NULL CONSTRAINT DF_CONTCONFIGASIENTOS_activo DEFAULT(1),
            fechaCreacion DATETIME NOT NULL CONSTRAINT DF_CONTCONFIGASIENTOS_fechaCreacion DEFAULT(GETDATE()),
            fechaModificacion DATETIME NULL
        );
        CREATE UNIQUE INDEX UX_CONTCONFIGASIENTOS_trans_rol ON dbo.CONTCONFIGASIENTOS (transaccion, rol);
    END;

    -- 5. Semilla de Configuracin Estndar de Asientos Automticos
    MERGE dbo.CONTCONFIGASIENTOS AS TARGET
    USING (VALUES
        ('VENTAS_FACTURA', 'CLIENTES', 'Clientes Comerciales / Cuentas por Cobrar', '1.1.2.5.1', 'DEBE'),
        ('VENTAS_FACTURA', 'VENTAS_BASE', 'Ventas / Servicios Prestados (Base Imponible)', '4.1.2.1', 'HABER'),
        ('VENTAS_FACTURA', 'IVA_VENTAS', 'IVA en Ventas / Dbito Fiscal', '2.1.7.4.1', 'HABER'),

        ('VENTAS_NC', 'DEV_VENTAS', 'Devoluciones y Descuentos en Ventas', '4.1.12', 'DEBE'),
        ('VENTAS_NC', 'IVA_VENTAS', 'IVA en Ventas (Reverso Dbito Fiscal)', '2.1.7.4.1', 'DEBE'),
        ('VENTAS_NC', 'CLIENTES', 'Clientes Comerciales (Disminucin CxC)', '1.1.2.5.1', 'HABER'),

        ('VENTAS_RETENCION', 'RET_RENTA', 'Retencin en la Fuente Impuesto a la Renta', '1.1.5.3', 'DEBE'),
        ('VENTAS_RETENCION', 'RET_IVA', 'Retencin en la Fuente IVA', '1.1.5.2', 'DEBE'),
        ('VENTAS_RETENCION', 'CLIENTES', 'Clientes Comerciales (Disminucin CxC)', '1.1.2.5.1', 'HABER'),

        ('COMPRAS_FACTURA', 'COMPRAS_BASE', 'Compras / Costos y Gastos Operacionales', '5.1', 'DEBE'),
        ('COMPRAS_FACTURA', 'IVA_COMPRAS', 'IVA en Compras / Crdito Tributario', '1.1.5.1.1', 'DEBE'),
        ('COMPRAS_FACTURA', 'PROVEEDORES', 'Proveedores por Pagar (Cuentas por Pagar)', '2.1.3.1.1', 'HABER'),

        ('COMPRAS_NC', 'PROVEEDORES', 'Proveedores (Disminucin CxP)', '2.1.3.1.1', 'DEBE'),
        ('COMPRAS_NC', 'COMPRAS_BASE', 'Compras / Costos y Gastos (Reverso)', '5.1', 'HABER'),
        ('COMPRAS_NC', 'IVA_COMPRAS', 'IVA en Compras (Reverso Crdito Fiscal)', '1.1.5.1.1', 'HABER')
    ) AS SOURCE (transaccion, rol, descripcion, codigoCuenta, naturaleza)
    ON (TARGET.transaccion = SOURCE.transaccion AND TARGET.rol = SOURCE.rol)
    WHEN MATCHED AND TARGET.codigoCuenta <> SOURCE.codigoCuenta THEN
        UPDATE SET TARGET.descripcion = SOURCE.descripcion, TARGET.naturaleza = SOURCE.naturaleza, TARGET.activo = 1
    WHEN NOT MATCHED THEN
        INSERT (transaccion, rol, descripcion, codigoCuenta, naturaleza, activo, fechaCreacion)
        VALUES (SOURCE.transaccion, SOURCE.rol, SOURCE.descripcion, SOURCE.codigoCuenta, SOURCE.naturaleza, 1, GETDATE());

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
