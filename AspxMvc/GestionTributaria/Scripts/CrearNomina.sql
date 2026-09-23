-- Nómina privada (Código del Trabajo). Ejecutar manualmente UNA vez en la base del CRM.
-- Solo crea estructura: no migra ventas, no inserta trabajadores ni parámetros y no ejecuta cálculos.
-- Los períodos se identifican por GTCLIENTESSERVICIOS.sec; cliente/año/mes NO es único,
-- pues dos ventas del mismo mes deben permanecer visibles para revisión, sin elección automática.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.CLIENTES', N'U') IS NULL
       OR OBJECT_ID(N'dbo.GTSERVICIOS', N'U') IS NULL
       OR OBJECT_ID(N'dbo.GTCLIENTESSERVICIOS', N'U') IS NULL
       OR OBJECT_ID(N'dbo.Usuario', N'U') IS NULL
        THROW 51000, N'Faltan tablas existentes del CRM requeridas por Nómina.', 1;

    IF OBJECT_ID(N'dbo.NominaEmpleado', N'U') IS NOT NULL
       OR OBJECT_ID(N'dbo.NominaConfiguracionEmpleado', N'U') IS NOT NULL
       OR OBJECT_ID(N'dbo.NominaPeriodo', N'U') IS NOT NULL
       OR OBJECT_ID(N'dbo.NominaPeriodoEmpleado', N'U') IS NOT NULL
       OR OBJECT_ID(N'dbo.NominaNovedad', N'U') IS NOT NULL
       OR OBJECT_ID(N'dbo.NominaParametroVigente', N'U') IS NOT NULL
       OR OBJECT_ID(N'dbo.NominaResultadoConcepto', N'U') IS NOT NULL
       OR OBJECT_ID(N'dbo.NominaEvento', N'U') IS NOT NULL
        THROW 51001, N'Ya existe al menos una tabla de Nómina; no se modificó la estructura existente.', 1;

    CREATE TABLE dbo.NominaEmpleado
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NominaEmpleado PRIMARY KEY,
        ClienteId INT NOT NULL,
        TipoIdentificacion VARCHAR(20) NOT NULL,
        Identificacion NVARCHAR(30) NULL,
        Nombres NVARCHAR(120) NOT NULL,
        Apellidos NVARCHAR(120) NOT NULL,
        Estado VARCHAR(10) NOT NULL CONSTRAINT DF_NominaEmpleado_Estado DEFAULT ('ACTIVO'),
        CreadoEn DATETIME2(0) NOT NULL CONSTRAINT DF_NominaEmpleado_CreadoEn DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_NominaEmpleado_Cliente FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES(codCliente),
        CONSTRAINT CK_NominaEmpleado_Estado CHECK (Estado IN ('ACTIVO','INACTIVO')),
        CONSTRAINT CK_NominaEmpleado_TipoIdentificacion CHECK (LEN(LTRIM(RTRIM(TipoIdentificacion))) > 0),
        CONSTRAINT CK_NominaEmpleado_Identificacion CHECK (Identificacion IS NULL OR LEN(LTRIM(RTRIM(Identificacion))) > 0),
        CONSTRAINT CK_NominaEmpleado_Nombres CHECK (LEN(LTRIM(RTRIM(Nombres))) > 0 AND LEN(LTRIM(RTRIM(Apellidos))) > 0)
    );
    CREATE INDEX IX_NominaEmpleado_Cliente ON dbo.NominaEmpleado(ClienteId, Estado, Id);
    CREATE UNIQUE INDEX UX_NominaEmpleado_Identificacion
        ON dbo.NominaEmpleado(ClienteId, TipoIdentificacion, Identificacion)
        WHERE Identificacion IS NOT NULL;

    -- Vigencias [Desde, Hasta); el Store deberá rechazar intervalos solapados del mismo trabajador.
    CREATE TABLE dbo.NominaConfiguracionEmpleado
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NominaConfiguracionEmpleado PRIMARY KEY,
        EmpleadoId INT NOT NULL,
        Desde DATE NOT NULL,
        Hasta DATE NULL,
        FechaIngreso DATE NOT NULL,
        FechaSalida DATE NULL,
        Departamento NVARCHAR(120) NULL,
        Cargo NVARCHAR(120) NULL,
        Regimen VARCHAR(20) NOT NULL CONSTRAINT DF_NominaConfiguracionEmpleado_Regimen DEFAULT ('PRIVADO_CT'),
        SueldoReferencialCompleto DECIMAL(19,4) NULL,
        SueldoAplicable DECIMAL(19,4) NOT NULL,
        HorasSemanales DECIMAL(9,4) NOT NULL,
        HorasJornadaDiaria DECIMAL(9,4) NULL,
        AfiliadoIess BIT NOT NULL CONSTRAINT DF_NominaConfiguracionEmpleado_AfiliadoIess DEFAULT (1),
        ModalidadD13 VARCHAR(10) NOT NULL,
        ModalidadD14 VARCHAR(10) NOT NULL,
        ModalidadFondo VARCHAR(10) NOT NULL,
        RegionD14 VARCHAR(20) NOT NULL,
        Observacion NVARCHAR(500) NULL,
        CreadoEn DATETIME2(0) NOT NULL CONSTRAINT DF_NominaConfiguracionEmpleado_CreadoEn DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_NominaConfiguracionEmpleado_Empleado FOREIGN KEY (EmpleadoId) REFERENCES dbo.NominaEmpleado(Id),
        CONSTRAINT CK_NominaConfiguracionEmpleado_Vigencia CHECK (Hasta IS NULL OR Hasta > Desde),
        CONSTRAINT CK_NominaConfiguracionEmpleado_Empleo CHECK (FechaIngreso <= Desde AND (FechaSalida IS NULL OR FechaSalida >= FechaIngreso)),
        CONSTRAINT CK_NominaConfiguracionEmpleado_Regimen CHECK (Regimen = 'PRIVADO_CT'),
        CONSTRAINT CK_NominaConfiguracionEmpleado_Sueldo CHECK (SueldoAplicable > 0 AND (SueldoReferencialCompleto IS NULL OR SueldoReferencialCompleto > 0)),
        CONSTRAINT CK_NominaConfiguracionEmpleado_Horas CHECK (HorasSemanales > 0 AND HorasSemanales <= 40 AND (HorasJornadaDiaria IS NULL OR (HorasJornadaDiaria > 0 AND HorasJornadaDiaria <= 10))),
        CONSTRAINT CK_NominaConfiguracionEmpleado_Decimos CHECK (ModalidadD13 IN ('MENSUAL','ACUMULADO') AND ModalidadD14 IN ('MENSUAL','ACUMULADO')),
        CONSTRAINT CK_NominaConfiguracionEmpleado_Fondo CHECK (ModalidadFondo IN ('ROL','IESS')),
        CONSTRAINT CK_NominaConfiguracionEmpleado_Region CHECK (RegionD14 IN ('COSTA_INSULAR','SIERRA_AMAZONIA'))
    );
    CREATE UNIQUE INDEX UX_NominaConfiguracionEmpleado_EmpleadoDesde
        ON dbo.NominaConfiguracionEmpleado(EmpleadoId, Desde);
    CREATE UNIQUE INDEX UX_NominaConfiguracionEmpleado_Abierta
        ON dbo.NominaConfiguracionEmpleado(EmpleadoId) WHERE Hasta IS NULL;
    CREATE INDEX IX_NominaConfiguracionEmpleado_Vigencia
        ON dbo.NominaConfiguracionEmpleado(EmpleadoId, Desde, Hasta);

    -- Una fila por venta/caso. SIN_VENTA solo existe en la vista anual; no se guarda aquí.
    CREATE TABLE dbo.NominaPeriodo
    (
        IdClienteServicio INT NOT NULL CONSTRAINT PK_NominaPeriodo PRIMARY KEY,
        ClienteId INT NOT NULL,
        ServicioId INT NOT NULL,
        Anio SMALLINT NOT NULL,
        Mes TINYINT NOT NULL,
        Estado VARCHAR(10) NOT NULL CONSTRAINT DF_NominaPeriodo_Estado DEFAULT ('BORRADOR'),
        Revision INT NOT NULL CONSTRAINT DF_NominaPeriodo_Revision DEFAULT (1),
        VersionMotor VARCHAR(30) NULL,
        CreadoEn DATETIME2(0) NOT NULL CONSTRAINT DF_NominaPeriodo_CreadoEn DEFAULT (SYSUTCDATETIME()),
        ActualizadoEn DATETIME2(0) NOT NULL CONSTRAINT DF_NominaPeriodo_ActualizadoEn DEFAULT (SYSUTCDATETIME()),
        CerradoEn DATETIME2(0) NULL,
        CerradoPor INT NULL,
        TokenConcurrencia ROWVERSION NOT NULL,
        CONSTRAINT FK_NominaPeriodo_Venta FOREIGN KEY (IdClienteServicio) REFERENCES dbo.GTCLIENTESSERVICIOS(sec),
        CONSTRAINT FK_NominaPeriodo_Cliente FOREIGN KEY (ClienteId) REFERENCES dbo.CLIENTES(codCliente),
        CONSTRAINT FK_NominaPeriodo_Servicio FOREIGN KEY (ServicioId) REFERENCES dbo.GTSERVICIOS(idServicio),
        CONSTRAINT FK_NominaPeriodo_CerradoPor FOREIGN KEY (CerradoPor) REFERENCES dbo.Usuario(usu_secuencial),
        CONSTRAINT CK_NominaPeriodo_Paquete CHECK (ServicioId IN (85, 86, 87)),
        CONSTRAINT CK_NominaPeriodo_Periodo CHECK (Anio BETWEEN 2000 AND 2200 AND Mes BETWEEN 1 AND 12),
        CONSTRAINT CK_NominaPeriodo_Estado CHECK (Estado IN ('BORRADOR','CALCULADO','CERRADO')),
        CONSTRAINT CK_NominaPeriodo_Revision CHECK (Revision > 0),
        CONSTRAINT CK_NominaPeriodo_Cierre CHECK
            ((Estado = 'CERRADO' AND CerradoEn IS NOT NULL AND CerradoPor IS NOT NULL AND VersionMotor IS NOT NULL)
             OR (Estado <> 'CERRADO' AND CerradoEn IS NULL AND CerradoPor IS NULL))
    );
    CREATE INDEX IX_NominaPeriodo_VistaAnual
        ON dbo.NominaPeriodo(ClienteId, Anio, Mes, IdClienteServicio) INCLUDE (ServicioId, Estado);

    -- El período cerrado conserva columnas consultables y la configuración/parametría exacta
    -- utilizada, incluso si hubo más de un tramo de configuración dentro del mismo mes.
    CREATE TABLE dbo.NominaPeriodoEmpleado
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NominaPeriodoEmpleado PRIMARY KEY,
        IdClienteServicio INT NOT NULL,
        EmpleadoId INT NOT NULL,
        TipoIdentificacion NVARCHAR(20) NULL,
        Identificacion NVARCHAR(30) NULL,
        Nombres NVARCHAR(120) NULL,
        Apellidos NVARCHAR(120) NULL,
        Departamento NVARCHAR(120) NULL,
        Cargo NVARCHAR(120) NULL,
        Regimen VARCHAR(20) NULL,
        FechaIngreso DATE NULL,
        FechaSalida DATE NULL,
        SueldoReferencialCompleto DECIMAL(19,4) NULL,
        SueldoAplicable DECIMAL(19,4) NULL,
        HorasSemanales DECIMAL(9,4) NULL,
        HorasJornadaDiaria DECIMAL(9,4) NULL,
        AfiliadoIess BIT NULL,
        DiasComputables DECIMAL(9,4) NULL,
        DiasRemunerados DECIMAL(9,4) NULL,
        DiasAusencia DECIMAL(9,4) NULL,
        ModalidadD13 VARCHAR(10) NULL,
        ModalidadD14 VARCHAR(10) NULL,
        ModalidadFondo VARCHAR(10) NULL,
        RegionD14 VARCHAR(20) NULL,
        ConfiguracionSnapshotJson NVARCHAR(MAX) NULL,
        ParametrosSnapshotJson NVARCHAR(MAX) NULL,
        VersionMotor VARCHAR(30) NULL,
        CapturadoEn DATETIME2(0) NULL,
        CONSTRAINT FK_NominaPeriodoEmpleado_Periodo FOREIGN KEY (IdClienteServicio) REFERENCES dbo.NominaPeriodo(IdClienteServicio),
        CONSTRAINT FK_NominaPeriodoEmpleado_Empleado FOREIGN KEY (EmpleadoId) REFERENCES dbo.NominaEmpleado(Id),
        CONSTRAINT UQ_NominaPeriodoEmpleado_PeriodoEmpleado UNIQUE (IdClienteServicio, EmpleadoId),
        CONSTRAINT CK_NominaPeriodoEmpleado_Sueldo CHECK
            ((SueldoAplicable IS NULL OR SueldoAplicable > 0)
             AND (SueldoReferencialCompleto IS NULL OR SueldoReferencialCompleto > 0)),
        CONSTRAINT CK_NominaPeriodoEmpleado_Horas CHECK
            ((HorasSemanales IS NULL OR (HorasSemanales > 0 AND HorasSemanales <= 40))
             AND (HorasJornadaDiaria IS NULL OR (HorasJornadaDiaria > 0 AND HorasJornadaDiaria <= 10))),
        CONSTRAINT CK_NominaPeriodoEmpleado_Dias CHECK
            ((DiasComputables IS NULL OR DiasComputables >= 0)
             AND (DiasRemunerados IS NULL OR DiasRemunerados >= 0)
             AND (DiasAusencia IS NULL OR DiasAusencia >= 0)),
        CONSTRAINT CK_NominaPeriodoEmpleado_Decimos CHECK
            ((ModalidadD13 IS NULL OR ModalidadD13 IN ('MENSUAL','ACUMULADO'))
             AND (ModalidadD14 IS NULL OR ModalidadD14 IN ('MENSUAL','ACUMULADO'))),
        CONSTRAINT CK_NominaPeriodoEmpleado_Fondo CHECK (ModalidadFondo IS NULL OR ModalidadFondo IN ('ROL','IESS')),
        CONSTRAINT CK_NominaPeriodoEmpleado_Region CHECK (RegionD14 IS NULL OR RegionD14 IN ('COSTA_INSULAR','SIERRA_AMAZONIA'))
    );
    CREATE INDEX IX_NominaPeriodoEmpleado_Empleado
        ON dbo.NominaPeriodoEmpleado(EmpleadoId, IdClienteServicio);

    CREATE TABLE dbo.NominaNovedad
    (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NominaNovedad PRIMARY KEY,
        PeriodoEmpleadoId INT NOT NULL,
        Concepto VARCHAR(40) NOT NULL,
        Naturaleza VARCHAR(40) NULL,
        Cantidad DECIMAL(19,6) NULL,
        Horas DECIMAL(19,6) NULL,
        Dias DECIMAL(9,4) NULL,
        Importe DECIMAL(19,4) NULL,
        DiasAusencia DECIMAL(9,4) NULL,
        DiasConfirmadosRemunerados DECIMAL(9,4) NULL,
        DiasCubiertosIess DECIMAL(9,4) NULL,
        ValorConfirmado DECIMAL(19,4) NULL,
        Detalle NVARCHAR(1000) NULL,
        Origen VARCHAR(40) NULL,
        Referencia NVARCHAR(250) NULL,
        RegistradoEn DATETIME2(0) NOT NULL CONSTRAINT DF_NominaNovedad_RegistradoEn DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_NominaNovedad_PeriodoEmpleado FOREIGN KEY (PeriodoEmpleadoId) REFERENCES dbo.NominaPeriodoEmpleado(Id),
        CONSTRAINT CK_NominaNovedad_Cantidades CHECK
            ((Cantidad IS NULL OR Cantidad >= 0) AND (Horas IS NULL OR Horas >= 0)
             AND (Dias IS NULL OR Dias >= 0) AND (Importe IS NULL OR Importe >= 0)
             AND (DiasAusencia IS NULL OR DiasAusencia >= 0)
             AND (DiasConfirmadosRemunerados IS NULL OR DiasConfirmadosRemunerados >= 0)
             AND (DiasCubiertosIess IS NULL OR DiasCubiertosIess >= 0)
             AND (ValorConfirmado IS NULL OR ValorConfirmado >= 0)),
        CONSTRAINT CK_NominaNovedad_Hora25 CHECK (Concepto <> 'HORA_25' OR Importe IS NULL OR Importe = 0)
    );
    CREATE INDEX IX_NominaNovedad_TrabajadorConcepto
        ON dbo.NominaNovedad(PeriodoEmpleadoId, Concepto, Id);

    -- Sin tasas precargadas: se incorporarán con fuente oficial y vigencia verificadas
    -- antes de habilitar el motor. Vigencias [Desde, Hasta); el Store rechazará solapamientos
    -- por clave/ámbito/régimen (el índice también impide dos vigencias abiertas simultáneas).
    CREATE TABLE dbo.NominaParametroVigente
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NominaParametroVigente PRIMARY KEY,
        Clave VARCHAR(60) NOT NULL,
        TipoValor VARCHAR(10) NOT NULL,
        ValorDecimal DECIMAL(19,8) NULL,
        ValorTexto NVARCHAR(250) NULL,
        Regimen VARCHAR(20) NOT NULL,
        Ambito VARCHAR(30) NOT NULL CONSTRAINT DF_NominaParametroVigente_Ambito DEFAULT ('GENERAL'),
        Desde DATE NOT NULL,
        Hasta DATE NULL,
        Fuente NVARCHAR(500) NOT NULL,
        Version VARCHAR(30) NOT NULL,
        CONSTRAINT CK_NominaParametroVigente_Vigencia CHECK (Hasta IS NULL OR Hasta > Desde),
        CONSTRAINT CK_NominaParametroVigente_TipoValor CHECK
            ((TipoValor = 'DECIMAL' AND ValorDecimal IS NOT NULL AND ValorTexto IS NULL)
             OR (TipoValor = 'TEXTO' AND ValorTexto IS NOT NULL AND ValorDecimal IS NULL)),
        CONSTRAINT CK_NominaParametroVigente_Regimen CHECK (Regimen = 'PRIVADO_CT'),
        CONSTRAINT CK_NominaParametroVigente_Fuente CHECK (LEN(LTRIM(RTRIM(Fuente))) > 0)
    );
    CREATE UNIQUE INDEX UX_NominaParametroVigente_ClaveDesde
        ON dbo.NominaParametroVigente(Clave, Regimen, Ambito, Desde);
    CREATE UNIQUE INDEX UX_NominaParametroVigente_Abierto
        ON dbo.NominaParametroVigente(Clave, Regimen, Ambito) WHERE Hasta IS NULL;
    CREATE INDEX IX_NominaParametroVigente_Busqueda
        ON dbo.NominaParametroVigente(Clave, Regimen, Ambito, Desde, Hasta);

    -- Fuente única de Rol Individual y Rol General. Los importes son positivos;
    -- TipoResultado determina si suman ingresos, egresos, costo patronal o solo informan.
    CREATE TABLE dbo.NominaResultadoConcepto
    (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NominaResultadoConcepto PRIMARY KEY,
        PeriodoEmpleadoId INT NOT NULL,
        Linea INT NOT NULL,
        Concepto VARCHAR(40) NOT NULL,
        TipoResultado VARCHAR(15) NOT NULL,
        Cantidad DECIMAL(19,6) NULL,
        Base DECIMAL(19,6) NULL,
        TasaFactor DECIMAL(19,8) NULL,
        Importe DECIMAL(19,2) NOT NULL,
        AfectaIess BIT NOT NULL,
        AfectaD13 BIT NOT NULL,
        AfectaD14 BIT NOT NULL,
        AfectaFondo BIT NOT NULL,
        ReglaAplicada VARCHAR(80) NOT NULL,
        VersionRegla VARCHAR(30) NOT NULL,
        ParametroVigenteId INT NULL,
        Detalle NVARCHAR(500) NULL,
        CalculadoEn DATETIME2(0) NOT NULL CONSTRAINT DF_NominaResultadoConcepto_CalculadoEn DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_NominaResultadoConcepto_PeriodoEmpleado FOREIGN KEY (PeriodoEmpleadoId) REFERENCES dbo.NominaPeriodoEmpleado(Id),
        CONSTRAINT FK_NominaResultadoConcepto_Parametro FOREIGN KEY (ParametroVigenteId) REFERENCES dbo.NominaParametroVigente(Id),
        CONSTRAINT UQ_NominaResultadoConcepto_Linea UNIQUE (PeriodoEmpleadoId, Linea),
        CONSTRAINT CK_NominaResultadoConcepto_Tipo CHECK (TipoResultado IN ('INGRESO','EGRESO','INFORMATIVO','COSTO_PATRONAL')),
        CONSTRAINT CK_NominaResultadoConcepto_Importe CHECK (Importe >= 0 AND Linea > 0),
        CONSTRAINT CK_NominaResultadoConcepto_Cantidad CHECK (Cantidad IS NULL OR Cantidad >= 0),
        CONSTRAINT CK_NominaResultadoConcepto_Hora25 CHECK
            (Concepto <> 'HORA_25' OR
             (Importe = 0 AND TipoResultado = 'INFORMATIVO' AND AfectaIess = 0
              AND AfectaD13 = 0 AND AfectaD14 = 0 AND AfectaFondo = 0))
    );
    CREATE INDEX IX_NominaResultadoConcepto_Concepto
        ON dbo.NominaResultadoConcepto(PeriodoEmpleadoId, TipoResultado, Concepto);

    CREATE TABLE dbo.NominaEvento
    (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NominaEvento PRIMARY KEY,
        IdClienteServicio INT NOT NULL,
        PeriodoEmpleadoId INT NULL,
        Accion VARCHAR(15) NOT NULL,
        UsuarioId INT NULL,
        Fecha DATETIME2(0) NOT NULL CONSTRAINT DF_NominaEvento_Fecha DEFAULT (SYSUTCDATETIME()),
        Revision INT NULL,
        Detalle NVARCHAR(1000) NULL,
        CONSTRAINT FK_NominaEvento_Periodo FOREIGN KEY (IdClienteServicio) REFERENCES dbo.NominaPeriodo(IdClienteServicio),
        CONSTRAINT FK_NominaEvento_PeriodoEmpleado FOREIGN KEY (PeriodoEmpleadoId) REFERENCES dbo.NominaPeriodoEmpleado(Id),
        CONSTRAINT FK_NominaEvento_Usuario FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuario(usu_secuencial),
        CONSTRAINT CK_NominaEvento_Accion CHECK (Accion IN ('GUARDADO','RECALCULO','CIERRE','REAPERTURA','CORRECCION')),
        CONSTRAINT CK_NominaEvento_Revision CHECK (Revision IS NULL OR Revision > 0)
    );
    CREATE INDEX IX_NominaEvento_PeriodoFecha
        ON dbo.NominaEvento(IdClienteServicio, Fecha DESC, Id DESC);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
