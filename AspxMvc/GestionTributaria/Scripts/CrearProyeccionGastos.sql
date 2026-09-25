-- Proyección de Gastos Personales. Ejecutar manualmente UNA vez en la base del CRM.
-- No migra ventas, no modifica RDEP y no infiere el ejercicio desde FechaVenta.
-- La aplicación deberá validar que GTCLIENTESSERVICIOS.sec corresponde al servicio 97
-- y que su anio coincide con AnioFiscal antes de guardar o calcular.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.GTCLIENTESSERVICIOS', N'U') IS NULL
       OR OBJECT_ID(N'dbo.GTSERVICIOS', N'U') IS NULL
        THROW 51000, N'Faltan tablas existentes del CRM requeridas por Proyección de Gastos.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.GTSERVICIOS WHERE idServicio = 97)
        THROW 51001, N'No existe el servicio 97 (Proyección de Gastos) en esta base.', 1;

    IF OBJECT_ID(N'dbo.GTPROYECCIONGPARAMETRO', N'U') IS NOT NULL
       OR OBJECT_ID(N'dbo.GTPROYECCIONGASTOS', N'U') IS NOT NULL
       OR OBJECT_ID(N'dbo.GTPROYECCIONGASTOSTRABAJADOR', N'U') IS NOT NULL
        THROW 51002, N'Ya existe al menos una tabla de Proyección de Gastos; no se alteró ninguna.', 1;

    CREATE TABLE dbo.GTPROYECCIONGPARAMETRO
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTPROYECCIONGPARAMETRO PRIMARY KEY,
        AnioFiscal INT NOT NULL,
        Version NVARCHAR(40) NOT NULL,
        VigenteDesde DATE NOT NULL,
        VigenteHasta DATE NULL, -- límite exclusivo; vigencia del ejercicio, no publicación de la fuente
        Activo BIT NOT NULL,
        CanastaEnero DECIMAL(19,2) NOT NULL,
        PorcentajeRebaja DECIMAL(9,6) NOT NULL, -- fracción: 0.18 = 18 %
        Factor0Cargas INT NOT NULL,
        Factor1Carga INT NOT NULL,
        Factor2Cargas INT NOT NULL,
        Factor3Cargas INT NOT NULL,
        Factor4Cargas INT NOT NULL,
        Factor5OMas INT NOT NULL,
        FactorCondicionEspecial INT NOT NULL,
        FuenteCanasta NVARCHAR(500) NOT NULL,
        FuenteRegla NVARCHAR(500) NOT NULL,
        RegistradoEn DATETIME2(0) NOT NULL CONSTRAINT DF_GTPROYECCIONGPARAMETRO_RegistradoEn DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_GTPROYECCIONGPARAMETRO_AnioVersion UNIQUE (AnioFiscal, Version),
        CONSTRAINT CK_GTPROYECCIONGPARAMETRO_Anio CHECK (AnioFiscal BETWEEN 2000 AND 2100),
        CONSTRAINT CK_GTPROYECCIONGPARAMETRO_Vigencia CHECK (VigenteHasta IS NULL OR VigenteHasta > VigenteDesde),
        CONSTRAINT CK_GTPROYECCIONGPARAMETRO_Valores CHECK
        (
            CanastaEnero > 0 AND PorcentajeRebaja > 0 AND PorcentajeRebaja <= 1
            AND Factor0Cargas > 0 AND Factor1Carga > 0 AND Factor2Cargas > 0
            AND Factor3Cargas > 0 AND Factor4Cargas > 0 AND Factor5OMas > 0
            AND FactorCondicionEspecial > 0
        )
    );
    CREATE UNIQUE INDEX UX_GTPROYECCIONGPARAMETRO_Activo
        ON dbo.GTPROYECCIONGPARAMETRO(AnioFiscal) WHERE Activo = 1;

    -- Una cabecera por venta/caso. Un cliente puede tener varias ventas del mismo ejercicio.
    CREATE TABLE dbo.GTPROYECCIONGASTOS
    (
        IdClienteServicio INT NOT NULL CONSTRAINT PK_GTPROYECCIONGASTOS PRIMARY KEY,
        AnioFiscal INT NOT NULL,
        RucEmpleador VARCHAR(13) NULL,
        NombreEmpleador NVARCHAR(250) NULL,
        CreadoEn DATETIME2(0) NOT NULL CONSTRAINT DF_GTPROYECCIONGASTOS_CreadoEn DEFAULT (SYSUTCDATETIME()),
        ActualizadoEn DATETIME2(0) NOT NULL CONSTRAINT DF_GTPROYECCIONGASTOS_ActualizadoEn DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_GTPROYECCIONGASTOS_Caso FOREIGN KEY (IdClienteServicio)
            REFERENCES dbo.GTCLIENTESSERVICIOS(sec),
        CONSTRAINT CK_GTPROYECCIONGASTOS_Anio CHECK (AnioFiscal BETWEEN 2000 AND 2100),
        CONSTRAINT CK_GTPROYECCIONGASTOS_Ruc CHECK (RucEmpleador IS NULL OR LEN(RucEmpleador) = 13)
    );
    CREATE INDEX IX_GTPROYECCIONGASTOS_Anio ON dbo.GTPROYECCIONGASTOS(AnioFiscal, IdClienteServicio);

    -- Cada fila representa el formulario de un trabajador en esta venta.
    -- Los importados son copias independientes; no hay FK hacia detalles de RDEP.
    CREATE TABLE dbo.GTPROYECCIONGASTOSTRABAJADOR
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTPROYECCIONGASTOSTRABAJADOR PRIMARY KEY,
        IdClienteServicio INT NOT NULL,
        TipoIdentificacion VARCHAR(20) NOT NULL,
        Identificacion NVARCHAR(30) NOT NULL,
        Nombres NVARCHAR(120) NOT NULL,
        Apellidos NVARCHAR(120) NOT NULL,
        Ciudad NVARCHAR(120) NULL,
        FechaEntrega DATE NULL,
        IngresoEsteEmpleador DECIMAL(19,2) NULL,
        IngresoOtrosEmpleadores DECIMAL(19,2) NULL,
        TotalIngresos DECIMAL(19,2) NULL,
        GastoVivienda DECIMAL(19,2) NULL,
        GastoEducacionArteCultura DECIMAL(19,2) NULL,
        GastoSalud DECIMAL(19,2) NULL,
        GastoVestimenta DECIMAL(19,2) NULL,
        GastoAlimentacion DECIMAL(19,2) NULL,
        GastoTurismo DECIMAL(19,2) NULL,
        TotalGastos DECIMAL(19,2) NULL,
        CondicionEspecial BIT NULL,
        NumeroCargas INT NULL, -- número real; 5, 6, 10... aplican Factor5OMas
        ParametroId INT NULL,
        CanastaAplicada DECIMAL(19,2) NULL,
        PorcentajeAplicado DECIMAL(9,6) NULL,
        CategoriaFactor VARCHAR(20) NULL, -- CARGAS / CONDICION_ESPECIAL
        FactorAplicado INT NULL,
        NumeroCanastas INT NULL,
        LimiteGastos DECIMAL(19,2) NULL,
        BaseRebaja DECIMAL(19,2) NULL,
        RebajaProyectada DECIMAL(19,2) NULL,
        OrigenIdentidad VARCHAR(10) NOT NULL CONSTRAINT DF_GTPROYECCIONGASTOSTRABAJADOR_Origen DEFAULT ('MANUAL'),
        OrigenIdClienteServicio INT NULL, -- procedencia informativa; nunca sincronización ni cascada
        CreadoEn DATETIME2(0) NOT NULL CONSTRAINT DF_GTPROYECCIONGASTOSTRABAJADOR_CreadoEn DEFAULT (SYSUTCDATETIME()),
        ActualizadoEn DATETIME2(0) NOT NULL CONSTRAINT DF_GTPROYECCIONGASTOSTRABAJADOR_ActualizadoEn DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_GTPROYECCIONGASTOSTRABAJADOR_Caso FOREIGN KEY (IdClienteServicio)
            REFERENCES dbo.GTPROYECCIONGASTOS(IdClienteServicio),
        CONSTRAINT FK_GTPROYECCIONGASTOSTRABAJADOR_Parametro FOREIGN KEY (ParametroId)
            REFERENCES dbo.GTPROYECCIONGPARAMETRO(Id),
        CONSTRAINT CK_GTPROYECCIONGASTOSTRABAJADOR_Identidad CHECK
        (
            LEN(LTRIM(RTRIM(TipoIdentificacion))) > 0 AND LEN(LTRIM(RTRIM(Identificacion))) > 0
            AND LEN(LTRIM(RTRIM(Nombres))) > 0 AND LEN(LTRIM(RTRIM(Apellidos))) > 0
        ),
        CONSTRAINT CK_GTPROYECCIONGASTOSTRABAJADOR_Origen CHECK
        (
            (OrigenIdentidad = 'MANUAL' AND OrigenIdClienteServicio IS NULL)
            OR (OrigenIdentidad = 'RDEP' AND OrigenIdClienteServicio IS NOT NULL)
        ),
        CONSTRAINT CK_GTPROYECCIONGASTOSTRABAJADOR_Calculo CHECK
        (
            (NumeroCargas IS NULL OR NumeroCargas >= 0)
            AND (CanastaAplicada IS NULL OR CanastaAplicada > 0)
            AND (PorcentajeAplicado IS NULL OR (PorcentajeAplicado > 0 AND PorcentajeAplicado <= 1))
            AND (CategoriaFactor IS NULL OR CategoriaFactor IN ('CARGAS', 'CONDICION_ESPECIAL'))
            AND (FactorAplicado IS NULL OR FactorAplicado > 0)
            AND (NumeroCanastas IS NULL OR NumeroCanastas > 0)
            AND (FactorAplicado IS NULL OR NumeroCanastas IS NULL OR FactorAplicado = NumeroCanastas)
            AND (LimiteGastos IS NULL OR LimiteGastos >= 0)
            AND (BaseRebaja IS NULL OR BaseRebaja >= 0)
            AND (RebajaProyectada IS NULL OR RebajaProyectada >= 0)
        ),
        CONSTRAINT CK_GTPROYECCIONGASTOSTRABAJADOR_Montos CHECK
        (
            (IngresoEsteEmpleador IS NULL OR IngresoEsteEmpleador >= 0)
            AND (IngresoOtrosEmpleadores IS NULL OR IngresoOtrosEmpleadores >= 0)
            AND (TotalIngresos IS NULL OR TotalIngresos >= 0)
            AND (GastoVivienda IS NULL OR GastoVivienda >= 0)
            AND (GastoEducacionArteCultura IS NULL OR GastoEducacionArteCultura >= 0)
            AND (GastoSalud IS NULL OR GastoSalud >= 0)
            AND (GastoVestimenta IS NULL OR GastoVestimenta >= 0)
            AND (GastoAlimentacion IS NULL OR GastoAlimentacion >= 0)
            AND (GastoTurismo IS NULL OR GastoTurismo >= 0)
            AND (TotalGastos IS NULL OR TotalGastos >= 0)
        )
    );
    CREATE UNIQUE INDEX UX_GTPROYECCIONGASTOSTRABAJADOR_Identidad
        ON dbo.GTPROYECCIONGASTOSTRABAJADOR(IdClienteServicio, TipoIdentificacion, Identificacion);

    INSERT dbo.GTPROYECCIONGPARAMETRO
    (
        AnioFiscal, Version, VigenteDesde, VigenteHasta, Activo, CanastaEnero, PorcentajeRebaja,
        Factor0Cargas, Factor1Carga, Factor2Cargas, Factor3Cargas, Factor4Cargas,
        Factor5OMas, FactorCondicionEspecial, FuenteCanasta, FuenteRegla
    )
    VALUES
    (
        2026, N'2026-01', '20260101', '20270101', 1, 821.80, 0.18,
        7, 9, 11, 14, 17, 20, 100,
        N'INEC, Canasta Familiar Básica enero 2026: https://www.ecuadorencifras.gob.ec/documentos/web-inec/Inflacion/canastas/2026/enero/1.Informe_Ejecutivo_Canastas_Analiticas_ene_2026.pdf',
        N'SRI, Proyección de Gastos Personales 2026, Boletín 006: https://www.sri.gob.ec/o/sri-portlet-biblioteca-alfresco-internet/descargar/ea002a89-17d8-4cdf-be42-affedbe3f8d8/BOLET%C3%8DN%20006%20-%20SRI%20HABILITA%20LA%20PROYECCI%C3%93N%20DE%20GASTOS%20PERSONALES%202026%20PARA%20REDUCIR%20EL%20IMPUESTO%20A%20LA%20RENTA.pdf'
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
