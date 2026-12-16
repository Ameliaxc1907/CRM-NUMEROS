-- ============================================================================
-- Script idempotente (NO EJECUTADO AUTOMATICAMENTE - ejecutar manualmente)
-- Módulo: Cotizador de Manejo Contable (Comercial -> Cotizaciones -> Manejo Contable)
-- Tablas nuevas:
--   dbo.GTCOTIZACION_MC_PARAMETROS
--   dbo.GTCOTIZACION_MC_OPERACIONES
--   dbo.GTCOTIZACION_MC_SERVICIOS_ADICIONALES
--   dbo.GTCOTIZACION_MANEJO_CONTABLE
--   dbo.GTCOTIZACION_MC_DETALLE_OPERACIONES
--   dbo.GTCOTIZACION_MC_DETALLE_SERVICIOS
--   dbo.GTCOTIZACION_MC_HISTORIAL
-- Registro de menú y permisos:
--   dbo.MENU, dbo.PERFILES, dbo.MENUACCESO
-- Perfiles autorizados para menú: 1 (Admin), 2 (Coord. Comercial), 3 (Asesor Comercial),
--   6 (Contabilidad), 13 (Gerencia General), 16 (Asistente Contable)
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    -- ========================================================================
    -- 1. TABLA DE PARÁMETROS DEL MOTOR DE CÁLCULO
    -- ========================================================================
    IF OBJECT_ID('dbo.GTCOTIZACION_MC_PARAMETROS', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTCOTIZACION_MC_PARAMETROS
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTCOTIZACION_MC_PARAMETROS PRIMARY KEY,
            Codigo VARCHAR(60) NOT NULL,
            Nombre NVARCHAR(150) NOT NULL,
            ValorDecimal DECIMAL(18,6) NOT NULL,
            ValorTexto NVARCHAR(120) NULL,
            Unidad VARCHAR(30) NOT NULL,
            Grupo VARCHAR(40) NOT NULL,
            PendienteValidacion BIT NOT NULL CONSTRAINT DF_GTMC_PAR_Pendiente DEFAULT (0),
            Observacion NVARCHAR(400) NULL,
            Activo BIT NOT NULL CONSTRAINT DF_GTMC_PAR_Activo DEFAULT (1),
            FechaModificacion DATETIME2(0) NOT NULL CONSTRAINT DF_GTMC_PAR_FechaMod DEFAULT (SYSDATETIME()),
            UsuarioModificacion INT NULL,
            CONSTRAINT UQ_GTCOTIZACION_MC_PARAMETROS_Codigo UNIQUE (Codigo)
        );
    END;

    -- Seed idempotente de parámetros validados desde el Excel (COSTO HORA y COTIZADOR MANEJO)
    MERGE dbo.GTCOTIZACION_MC_PARAMETROS AS tgt
    USING (VALUES
        ('SUELDO_BASE_COLABORADOR',      N'Sueldo base colaborador referencia',         600.000000, N'Trabajador $600', 'USD',   'COSTO_LABORAL', 0, N'Columna referencia Trabajador $600 de hoja COSTO HORA'),
        ('APORTE_PATRONAL_PCT',          N'Aporte patronal IESS',                       0.121500,   NULL,               'PCT',   'COSTO_LABORAL', 0, N'12.15% sobre sueldo base'),
        ('DECIMO_TERCERO_MES',           N'Décimo tercero mensual',                     50.000000,  NULL,               'USD',   'COSTO_LABORAL', 0, N'Sueldo / 12'),
        ('DECIMO_CUARTO_MES',            N'Décimo cuarto mensual',                      40.170000,  NULL,               'USD',   'COSTO_LABORAL', 0, N'Valor fijo de hoja COSTO HORA (SBU prorrateado)'),
        ('VACACIONES_MES',               N'Vacaciones mensuales',                       25.000000,  NULL,               'USD',   'COSTO_LABORAL', 0, N'Sueldo / 24'),
        ('FONDOS_RESERVA_PCT',           N'Fondos de reserva',                          0.083300,   NULL,               'PCT',   'COSTO_LABORAL', 0, N'8.33% sobre sueldo base'),
        ('HORAS_MES_BASE',               N'Horas mensuales base divisor',               240.000000, NULL,               'HORAS', 'COSTO_LABORAL', 0, N'Divisor de 240 horas mensuales de hoja COSTO HORA'),
        ('COSTOS_FIJOS_VARIABLES_MES',   N'Costos fijos y variables mensuales',         2500.000000,NULL,               'USD',   'COSTO_FIJO',    0, N'Valor $2,500.00 mensuales de hoja COSTO HORA'),
        ('MARGEN_OBJETIVO_PCT',          N'Margen esperado sobre honorario',            0.300000,   NULL,               'PCT',   'RENTABILIDAD',  0, N'30.0% en hoja COTIZADOR MANEJO'),
        ('RECARGO_BIENES_PCT',           N'Recargo por tipo de empresa Bienes',         0.200000,   NULL,               'PCT',   'RECARGOS',      0, N'20% sobre costo operativo cuando TipoEmpresa = Bienes'),
        ('RECARGO_AGENTE_RETENCION_PCT', N'Recargo por Agente de Retención',            0.100000,   NULL,               'PCT',   'RECARGOS',      0, N'10% sobre costo operativo cuando EsAgenteRetencion = Sí')
    ) AS src (Codigo, Nombre, ValorDecimal, ValorTexto, Unidad, Grupo, PendienteValidacion, Observacion)
    ON tgt.Codigo = src.Codigo
    WHEN NOT MATCHED THEN
        INSERT (Codigo, Nombre, ValorDecimal, ValorTexto, Unidad, Grupo, PendienteValidacion, Observacion)
        VALUES (src.Codigo, src.Nombre, src.ValorDecimal, src.ValorTexto, src.Unidad, src.Grupo, src.PendienteValidacion, src.Observacion);

    -- ========================================================================
    -- 2. CATÁLOGO DE OPERACIONES Y TIEMPOS ESTÁNDAR
    -- ========================================================================
    IF OBJECT_ID('dbo.GTCOTIZACION_MC_OPERACIONES', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTCOTIZACION_MC_OPERACIONES
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTCOTIZACION_MC_OPERACIONES PRIMARY KEY,
            Codigo VARCHAR(60) NOT NULL,
            Modalidad VARCHAR(20) NOT NULL, -- 'INTEGRAL' | 'SUPERVISION'
            Categoria NVARCHAR(60) NOT NULL,
            Nombre NVARCHAR(160) NOT NULL,
            TiempoEstandarMin DECIMAL(10,2) NULL,
            TieneEstandarAprobado BIT NOT NULL CONSTRAINT DF_GTMC_OP_Aprobado DEFAULT (1),
            PendienteAprobacion BIT NOT NULL CONSTRAINT DF_GTMC_OP_Pendiente DEFAULT (0),
            Observacion NVARCHAR(400) NULL,
            Orden INT NOT NULL CONSTRAINT DF_GTMC_OP_Orden DEFAULT (0),
            Activo BIT NOT NULL CONSTRAINT DF_GTMC_OP_Activo DEFAULT (1),
            FechaModificacion DATETIME2(0) NOT NULL CONSTRAINT DF_GTMC_OP_FechaMod DEFAULT (SYSDATETIME()),
            UsuarioModificacion INT NULL,
            CONSTRAINT UQ_GTCOTIZACION_MC_OPERACIONES_Codigo UNIQUE (Codigo),
            CONSTRAINT CK_GTCOTIZACION_MC_OPERACIONES_Modalidad CHECK (Modalidad IN ('INTEGRAL', 'SUPERVISION'))
        );
    END;

    MERGE dbo.GTCOTIZACION_MC_OPERACIONES AS tgt
    USING (VALUES
        -- Modalidad INTEGRAL (16 operaciones solicitadas en 4.3)
        ('INT_VTA_EMISION_FACT',       'INTEGRAL', N'VENTAS',     N'Emisión de facturas de venta',              3.00,  1, 0, N'Estándar Excel: 3.0 min (20 facturas ≈ 1 hora)', 10),
        ('INT_VTA_REGISTRO_COBROS',    'INTEGRAL', N'VENTAS',     N'Registro de cobros de clientes',            2.00,  1, 0, N'Estándar Excel: 2.0 min (30 cobros ≈ 1 hora)', 20),
        ('INT_COM_INGRESO_FACT',       'INTEGRAL', N'COMPRAS',    N'Ingreso de facturas de compra',             3.00,  1, 0, N'Estándar Excel: 3.0 min (20 facturas ≈ 1 hora)', 30),
        ('INT_COM_REGISTRO_PAGOS',     'INTEGRAL', N'COMPRAS',    N'Registro de pagos',                         5.00,  1, 0, N'Estándar Excel: 5.0 min (observación borrador indica 20 pagos ≈ 1h)', 40),
        ('INT_COM_LIQ_EXTERIOR',       'INTEGRAL', N'COMPRAS',    N'Liquidación de compras del exterior',       5.00,  1, 0, N'Estándar Excel: 5.0 min', 50),
        ('INT_RET_INGRESO',            'INTEGRAL', N'RETENCIONES',N'Ingreso de retenciones',                    2.00,  1, 0, N'Estándar Excel: 2.0 min (30 retenciones ≈ 1 hora)', 60),
        ('INT_RET_EMISION',            'INTEGRAL', N'RETENCIONES',N'Emisión de retenciones',                    4.00,  1, 0, N'Estándar Excel: 4.0 min (15 retenciones ≈ 1 hora)', 70),
        ('INT_CTL_CONC_BANCARIA',      'INTEGRAL', N'CONTROL',    N'Conciliación de movimientos bancarios',    60.00,  1, 1, N'Estándar Excel: 60.0 min (valor sugerido, ajustar según experiencia)', 80),
        ('INT_CTL_CONC_TARJETAS',      'INTEGRAL', N'CONTROL',    N'Conciliación de tarjetas',                 60.00,  1, 1, N'Estándar Excel: 60.0 min (valor sugerido, ajustar según experiencia)', 90),
        ('INT_CTL_PROCESO_NOMINA',     'INTEGRAL', N'CONTROL',    N'Proceso de nómina',                        60.00,  1, 1, N'Estándar Excel: 60.0 min/unidad (comentario sugiere tramos por # empleados)', 100),
        ('INT_CTL_ELAB_BALANCES',      'INTEGRAL', N'CONTROL',    N'Elaboración de balances',                  60.00,  1, 1, N'Estándar Excel: 60.0 min (pendiente análisis con Contabilidad)', 110),
        ('INT_CTL_DEPRECIACION_AF',    'INTEGRAL', N'CONTROL',    N'Control de depreciación de activos fijos',  4.00,  1, 0, N'Estándar Excel: 4.0 min (15 activos ≈ 1 hora)', 120),
        ('INT_CTL_CAJA_CHICA',         'INTEGRAL', N'CONTROL',    N'Registro contable de caja chica',          30.00,  1, 0, N'Estándar Excel: 30.0 min', 130),
        ('INT_CTL_ORDENES_PAGO',       'INTEGRAL', N'CONTROL',    N'Ingreso de órdenes de pago',                3.00,  1, 1, N'Estándar Excel: 3.0 min (Cash Management Produbanco)', 140),
        ('INT_TRI_DECLARACIONES',      'INTEGRAL', N'TRIBUTARIO', N'Elaboración de declaraciones tributarias', 60.00,  1, 1, N'Estándar Excel: 60.0 min (pendiente análisis con Contabilidad)', 150),
        ('INT_GES_REUNION_MENSUAL',    'INTEGRAL', N'GESTIÓN',    N'Reunión mensual',                          60.00,  1, 1, N'Estándar Excel: 60.0 min (comentario menciona hasta 3h mensuales)', 160),

        -- Modalidad SUPERVISION (8 operaciones solicitadas en 4.4)
        ('SUP_VTA_REVISION_FACT',      'SUPERVISION', N'VENTAS',     N'Revisión de facturas de venta',          2.00,  1, 0, N'Estándar Excel: 2.0 min (30 facturas ≈ 1 hora)', 10),
        ('SUP_COM_REVISION_FACT',      'SUPERVISION', N'COMPRAS',    N'Revisión de facturas de compra',         2.00,  1, 0, N'Estándar Excel: 2.0 min (30 facturas ≈ 1 hora)', 20),
        ('SUP_RET_REVISION',           'SUPERVISION', N'RETENCIONES',N'Revisión de retenciones',                2.00,  1, 0, N'Estándar Excel: 2.0 min (30 retenciones ≈ 1 hora)', 30),
        ('SUP_CTL_CONC_BANCARIA',      'SUPERVISION', N'CONTROL',    N'Conciliaciones bancarias',              60.00,  1, 1, N'Usa estándar base Excel (60.0 min); pendiente validar tiempo específico de supervisión', 40),
        ('SUP_CTL_CONC_TARJETAS',      'SUPERVISION', N'CONTROL',    N'Conciliaciones de tarjetas',            60.00,  1, 1, N'Usa estándar base Excel (60.0 min); pendiente validar tiempo específico de supervisión', 50),
        ('SUP_CTL_REVISION_NOMINA',    'SUPERVISION', N'CONTROL',    N'Revisión de nómina',                     NULL,  0, 1, N'SIN ESTÁNDAR EN EXCEL: pendiente aprobación del departamento contable', 60),
        ('SUP_TRI_DECLARACIONES',      'SUPERVISION', N'TRIBUTARIO', N'Declaraciones tributarias',             60.00,  1, 1, N'Usa estándar base Excel (60.0 min); pendiente análisis con Contabilidad', 70),
        ('SUP_CTL_ELAB_BALANCES',      'SUPERVISION', N'CONTROL',    N'Elaboración de balances',               60.00,  1, 1, N'Usa estándar base Excel (60.0 min); pendiente análisis con Contabilidad', 80)
    ) AS src (Codigo, Modalidad, Categoria, Nombre, TiempoEstandarMin, TieneEstandarAprobado, PendienteAprobacion, Observacion, Orden)
    ON tgt.Codigo = src.Codigo
    WHEN NOT MATCHED THEN
        INSERT (Codigo, Modalidad, Categoria, Nombre, TiempoEstandarMin, TieneEstandarAprobado, PendienteAprobacion, Observacion, Orden)
        VALUES (src.Codigo, src.Modalidad, src.Categoria, src.Nombre, src.TiempoEstandarMin, src.TieneEstandarAprobado, src.PendienteAprobacion, src.Observacion, src.Orden);

    -- ========================================================================
    -- 3. CATÁLOGO DE SERVICIOS ADICIONALES (OTROS SERVICIOS CONTABLES)
    -- ========================================================================
    IF OBJECT_ID('dbo.GTCOTIZACION_MC_SERVICIOS_ADICIONALES', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTCOTIZACION_MC_SERVICIOS_ADICIONALES
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTCOTIZACION_MC_SERVICIOS_ADICIONALES PRIMARY KEY,
            Codigo VARCHAR(50) NOT NULL,
            Nombre NVARCHAR(180) NOT NULL,
            Periodicidad VARCHAR(20) NOT NULL, -- 'MENSUAL' | 'ANUAL' | 'PUNTUAL'
            TipoCalculo VARCHAR(30) NOT NULL,
            TarifaBase DECIMAL(12,2) NOT NULL CONSTRAINT DF_GTMC_SA_Tarifa DEFAULT (0),
            Observacion NVARCHAR(400) NULL,
            Orden INT NOT NULL CONSTRAINT DF_GTMC_SA_Orden DEFAULT (0),
            Activo BIT NOT NULL CONSTRAINT DF_GTMC_SA_Activo DEFAULT (1),
            CONSTRAINT UQ_GTCOTIZACION_MC_SA_Codigo UNIQUE (Codigo),
            CONSTRAINT CK_GTCOTIZACION_MC_SA_Periodicidad CHECK (Periodicidad IN ('MENSUAL', 'ANUAL', 'PUNTUAL'))
        );
    END;

    MERGE dbo.GTCOTIZACION_MC_SERVICIOS_ADICIONALES AS tgt
    USING (VALUES
        ('SRV_ATS',                N'Anexo Transaccional Simplificado (ATS)',               'MENSUAL', 'FORMULA_ATS',           20.00, N'Fórmula Excel: <=10 mov -> $20; >10 -> ((mov-10)*0.8)+20', 10),
        ('SRV_RET_FUENTE',         N'Declaración de retenciones en la fuente',              'MENSUAL', 'FORMULA_RETENCION',     20.00, N'Fórmula Excel: 0 o <10 -> $20; >=10 -> mov*0.5 (revisar tramo 10-39)', 20),
        ('SRV_REBEFICS',           N'REBEFICS (Beneficiarios Finales y Composición)',       'ANUAL',   'RANGO_SOCIOS_REBEFICS', 30.00, N'1:$30 | 2-5:$40 | 6-10:$80 | 11-15:$160 | 16-20:$320', 30),
        ('SRV_ADI_DIVIDENDOS',     N'Anexo de Dividendos, Utilidades o Beneficios (ADI)',   'ANUAL',   'RANGO_SOCIOS_ADI',      20.00, N'0:$20 | 1-5:$40 | 6-10:$80 | 11-15:$160 | 16-20:$320 (Excel dice Mensual, validar periodicidad)', 40),
        ('SRV_CIERRE_ANIO',        N'Cierre de año contable',                               'PUNTUAL', 'CIERRE_ANIO',          150.00, N'En cero: $150 | Con movimiento: $200 o tarifa mensual si > $200', 50),
        ('SRV_MUNICIPIO_QUITO',    N'Municipio de Quito (Patente y 1.5 x mil activos)',     'ANUAL',   'FIJO',                  50.00, N'$50.00 por cada año', 60)
    ) AS src (Codigo, Nombre, Periodicidad, TipoCalculo, TarifaBase, Observacion, Orden)
    ON tgt.Codigo = src.Codigo
    WHEN NOT MATCHED THEN
        INSERT (Codigo, Nombre, Periodicidad, TipoCalculo, TarifaBase, Observacion, Orden)
        VALUES (src.Codigo, src.Nombre, src.Periodicidad, src.TipoCalculo, src.TarifaBase, src.Observacion, src.Orden);

    -- ========================================================================
    -- 4. CABECERA DE COTIZACIONES DE MANEJO CONTABLE (CON SNAPSHOT COMPLETO)
    -- ========================================================================
    IF OBJECT_ID('dbo.GTCOTIZACION_MANEJO_CONTABLE', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTCOTIZACION_MANEJO_CONTABLE
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTCOTIZACION_MANEJO_CONTABLE PRIMARY KEY,
            NumCotizacion VARCHAR(40) NOT NULL,
            CotizacionServicioSec INT NULL, -- Enlace opcional a dbo.GTCLIENTESSERVICIOS(sec)
            IdCliente INT NULL,             -- Referencia a dbo.CLIENTES(codCliente); NULL si es cliente temporal sin registro
            EsClienteRegistrado BIT NOT NULL CONSTRAINT DF_GTMC_EsClienteReg DEFAULT (0),
            NombreClienteSnapshot NVARCHAR(250) NOT NULL,
            RucSnapshot VARCHAR(30) NULL,
            Modalidad VARCHAR(20) NOT NULL, -- 'INTEGRAL' | 'SUPERVISION'
            TipoEmpresa VARCHAR(20) NOT NULL, -- 'BIENES' | 'SERVICIOS'
            EsAgenteRetencion BIT NOT NULL,
            NumeroEmpleados INT NOT NULL CONSTRAINT DF_GTMC_Empleados DEFAULT (0),
            NumeroCuentasBancarias INT NOT NULL CONSTRAINT DF_GTMC_Cuentas DEFAULT (0),
            NumeroSucursales INT NOT NULL CONSTRAINT DF_GTMC_Sucursales DEFAULT (1),
            PeriodoCotizacion NVARCHAR(60) NULL,

            TotalMinutos DECIMAL(14,2) NOT NULL,
            TotalHoras DECIMAL(14,4) NOT NULL,
            CostoHoraLaboralSnapshot DECIMAL(14,6) NOT NULL,
            CostoHoraFijoVariableSnapshot DECIMAL(14,6) NOT NULL,
            CostoLaboralTotal DECIMAL(14,2) NOT NULL,
            CostoFijoVariableTotal DECIMAL(14,2) NOT NULL,
            CostoOperativo DECIMAL(14,2) NOT NULL,

            PorcentajeRecargoBienesSnapshot DECIMAL(8,4) NOT NULL,
            RecargoBienes DECIMAL(14,2) NOT NULL,
            PorcentajeRecargoRetencionSnapshot DECIMAL(8,4) NOT NULL,
            RecargoRetencion DECIMAL(14,2) NOT NULL,
            MargenObjetivoSnapshot DECIMAL(8,4) NOT NULL,

            HonorarioMensualSugerido DECIMAL(14,2) NOT NULL,
            TotalServiciosAdicionalesMensual DECIMAL(14,2) NOT NULL CONSTRAINT DF_GTMC_ServMen DEFAULT (0),
            TotalServiciosAdicionalesAnual DECIMAL(14,2) NOT NULL CONSTRAINT DF_GTMC_ServAnu DEFAULT (0),
            TotalServiciosAdicionalesPuntual DECIMAL(14,2) NOT NULL CONSTRAINT DF_GTMC_ServPun DEFAULT (0),
            GananciaEstimada DECIMAL(14,2) NOT NULL,
            MargenReal DECIMAL(8,4) NOT NULL,
            TarifaImplicitaHora DECIMAL(14,2) NOT NULL,
            DiagnosticoPrecio NVARCHAR(120) NOT NULL,
            TieneAlertas BIT NOT NULL CONSTRAINT DF_GTMC_TieneAlertas DEFAULT (0),
            AlertasResumen NVARCHAR(1000) NULL,
            Observaciones NVARCHAR(1000) NULL,

            Estado VARCHAR(20) NOT NULL CONSTRAINT DF_GTMC_Estado DEFAULT ('REGISTRADA'),
            IdUsuarioRegistro INT NOT NULL,
            NombreUsuarioRegistro NVARCHAR(150) NOT NULL,
            FechaRegistro DATETIME2(0) NOT NULL CONSTRAINT DF_GTMC_FechaReg DEFAULT (SYSDATETIME()),
            FechaModificacion DATETIME2(0) NULL,

            CONSTRAINT UQ_GTCOTIZACION_MC_Num UNIQUE (NumCotizacion),
            CONSTRAINT CK_GTCOTIZACION_MC_Modalidad CHECK (Modalidad IN ('INTEGRAL', 'SUPERVISION')),
            CONSTRAINT CK_GTCOTIZACION_MC_TipoEmpresa CHECK (TipoEmpresa IN ('BIENES', 'SERVICIOS'))
        );

        CREATE INDEX IX_GTCOTIZACION_MC_Cliente ON dbo.GTCOTIZACION_MANEJO_CONTABLE (IdCliente);
        CREATE INDEX IX_GTCOTIZACION_MC_Fecha ON dbo.GTCOTIZACION_MANEJO_CONTABLE (FechaRegistro DESC);
        CREATE INDEX IX_GTCOTIZACION_MC_ServSec ON dbo.GTCOTIZACION_MANEJO_CONTABLE (CotizacionServicioSec) WHERE CotizacionServicioSec IS NOT NULL;
    END;

    -- ========================================================================
    -- 5. DETALLE DE OPERACIONES POR COTIZACIÓN
    -- ========================================================================
    IF OBJECT_ID('dbo.GTCOTIZACION_MC_DETALLE_OPERACIONES', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTCOTIZACION_MC_DETALLE_OPERACIONES
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTCOTIZACION_MC_DET_OP PRIMARY KEY,
            IdCotizacion INT NOT NULL,
            CodigoOperacion VARCHAR(60) NOT NULL,
            CategoriaSnapshot NVARCHAR(60) NOT NULL,
            NombreOperacionSnapshot NVARCHAR(160) NOT NULL,
            CantidadMensual INT NOT NULL,
            TiempoEstandarMinSnapshot DECIMAL(10,2) NULL,
            TieneEstandarAprobadoSnapshot BIT NOT NULL,
            MinutosTotales DECIMAL(14,2) NOT NULL,
            HorasTotales DECIMAL(14,4) NOT NULL,
            CONSTRAINT FK_GTMC_DET_OP_Cab FOREIGN KEY (IdCotizacion)
                REFERENCES dbo.GTCOTIZACION_MANEJO_CONTABLE(Id) ON DELETE CASCADE
        );
        CREATE INDEX IX_GTMC_DET_OP_Cot ON dbo.GTCOTIZACION_MC_DETALLE_OPERACIONES (IdCotizacion);
    END;

    -- ========================================================================
    -- 6. DETALLE DE SERVICIOS ADICIONALES POR COTIZACIÓN
    -- ========================================================================
    IF OBJECT_ID('dbo.GTCOTIZACION_MC_DETALLE_SERVICIOS', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTCOTIZACION_MC_DETALLE_SERVICIOS
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTCOTIZACION_MC_DET_SRV PRIMARY KEY,
            IdCotizacion INT NOT NULL,
            CodigoServicio VARCHAR(50) NOT NULL,
            NombreServicioSnapshot NVARCHAR(180) NOT NULL,
            PeriodicidadSnapshot VARCHAR(20) NOT NULL,
            ParametroEntrada NVARCHAR(80) NULL,
            Cantidad INT NOT NULL CONSTRAINT DF_GTMC_DET_SRV_Cant DEFAULT (1),
            ValorUnitario DECIMAL(14,2) NOT NULL,
            ValorTotal DECIMAL(14,2) NOT NULL,
            Observacion NVARCHAR(300) NULL,
            CONSTRAINT FK_GTMC_DET_SRV_Cab FOREIGN KEY (IdCotizacion)
                REFERENCES dbo.GTCOTIZACION_MANEJO_CONTABLE(Id) ON DELETE CASCADE
        );
        CREATE INDEX IX_GTMC_DET_SRV_Cot ON dbo.GTCOTIZACION_MC_DETALLE_SERVICIOS (IdCotizacion);
    END;

    -- ========================================================================
    -- 7. HISTORIAL DE MODIFICACIONES (COTIZACIONES, ESTÁNDARES Y PARÁMETROS)
    -- ========================================================================
    IF OBJECT_ID('dbo.GTCOTIZACION_MC_HISTORIAL', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTCOTIZACION_MC_HISTORIAL
        (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTCOTIZACION_MC_HISTORIAL PRIMARY KEY,
            Entidad VARCHAR(40) NOT NULL,
            EntidadId INT NOT NULL,
            Accion VARCHAR(40) NOT NULL,
            DetalleCambio NVARCHAR(1000) NOT NULL,
            UsuarioId INT NOT NULL,
            UsuarioNombre NVARCHAR(150) NOT NULL,
            Fecha DATETIME2(0) NOT NULL CONSTRAINT DF_GTMC_HIST_Fecha DEFAULT (SYSDATETIME())
        );
        CREATE INDEX IX_GTMC_HIST_Entidad ON dbo.GTCOTIZACION_MC_HISTORIAL (Entidad, EntidadId, Fecha DESC);
    END;

    -- ========================================================================
    -- 8. REGISTRO DEL SUBMENÚ EN dbo.MENU, dbo.PERFILES Y dbo.MENUACCESO
    -- ========================================================================
    DECLARE @PadreCotizaciones INT;
    SELECT TOP (1) @PadreCotizaciones = id
    FROM dbo.MENU WITH (UPDLOCK, HOLDLOCK)
    WHERE UPPER(LTRIM(RTRIM(ISNULL(descripcion, '')))) = 'COTIZACIONES'
      AND UPPER(LTRIM(RTRIM(ISNULL(tipo, '')))) = 'COMERCIAL'
    ORDER BY id;

    IF @PadreCotizaciones IS NULL
    BEGIN
        SELECT TOP (1) @PadreCotizaciones = id
        FROM dbo.MENU WITH (UPDLOCK, HOLDLOCK)
        WHERE UPPER(LTRIM(RTRIM(ISNULL(descripcion, '')))) = 'COTIZACIONES'
        ORDER BY id;
    END;

    IF @PadreCotizaciones IS NULL
        RAISERROR('No se encontró el menú padre COTIZACIONES en dbo.MENU. Operación abortada.', 16, 1);

    DECLARE @IdManejoContable INT;
    SELECT TOP (1) @IdManejoContable = id
    FROM dbo.MENU WITH (UPDLOCK, HOLDLOCK)
    WHERE LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url, ''))), '~/', '')) LIKE 'gestiontributaria/cotizadormanejocontable.aspx%'
    ORDER BY id;

    IF @IdManejoContable IS NULL
    BEGIN
        SELECT @IdManejoContable = ISNULL(MAX(id), 0) + 1
        FROM dbo.MENU WITH (TABLOCKX);

        INSERT INTO dbo.MENU (id, padre, descripcion, url, padreArbol, tipo)
        VALUES (
            @IdManejoContable,
            @PadreCotizaciones,
            N'MANEJO CONTABLE',
            '~/GestionTributaria/CotizadorManejoContable.aspx',
            @PadreCotizaciones,
            'COMERCIAL'
        );
    END
    ELSE
    BEGIN
        UPDATE dbo.MENU
        SET padre = @PadreCotizaciones,
            descripcion = N'MANEJO CONTABLE',
            url = '~/GestionTributaria/CotizadorManejoContable.aspx',
            padreArbol = @PadreCotizaciones,
            tipo = 'COMERCIAL'
        WHERE id = @IdManejoContable;
    END;

    -- Permisos por perfil en dbo.PERFILES
    -- 1: Admin, 2: Coord. Comercial, 3: Asesor Comercial, 6: Contabilidad, 13: Gerencia General, 16: Asistente Contable
    INSERT INTO dbo.PERFILES (idMenu, idPerfil)
    SELECT @IdManejoContable, P.idPerfil
    FROM (VALUES (1), (2), (3), (6), (13), (16)) AS P(idPerfil)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.PERFILES EP
        WHERE EP.idMenu = @IdManejoContable AND EP.idPerfil = P.idPerfil
    );

    -- Permisos por usuario en dbo.MENUACCESO (para usuarios activos con permisos individuales ya configurados)
    INSERT INTO dbo.MENUACCESO (mac_idMenu, mac_idUser)
    SELECT DISTINCT @IdManejoContable, U.usu_secuencial
    FROM dbo.Usuario U
    WHERE U.usu_estado = 'A'
      AND U.tipoUsuario IN (1, 2, 3, 6, 13, 16)
      AND EXISTS (SELECT 1 FROM dbo.MENUACCESO M0 WHERE M0.mac_idUser = U.usu_secuencial)
      AND NOT EXISTS (
          SELECT 1 FROM dbo.MENUACCESO A
          WHERE A.mac_idMenu = @IdManejoContable AND A.mac_idUser = U.usu_secuencial
      );

    COMMIT TRANSACTION;

    -- Verificación de lectura post-transacción
    SELECT id, padre, descripcion, url, padreArbol, tipo
    FROM dbo.MENU
    WHERE id IN (@PadreCotizaciones, @IdManejoContable) OR padre = @PadreCotizaciones
    ORDER BY id;

    SELECT idMenu, idPerfil
    FROM dbo.PERFILES
    WHERE idMenu = @IdManejoContable
    ORDER BY idPerfil;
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
