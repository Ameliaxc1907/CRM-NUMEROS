IF OBJECT_ID('dbo.Asistencia_ConfiguracionUsuario', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Asistencia_ConfiguracionUsuario
    (
        IdConfiguracion INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UsuarioId INT NOT NULL,
        Sueldo DECIMAL(18,2) NULL,
        ModificadoPorId INT NULL,
        FechaModificacion DATETIME NOT NULL CONSTRAINT DF_Asistencia_ConfiguracionUsuario_FechaModificacion DEFAULT (GETDATE())
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'UX_Asistencia_ConfiguracionUsuario_UsuarioId'
      AND object_id = OBJECT_ID('dbo.Asistencia_ConfiguracionUsuario')
)
BEGIN
    CREATE UNIQUE INDEX UX_Asistencia_ConfiguracionUsuario_UsuarioId
        ON dbo.Asistencia_ConfiguracionUsuario (UsuarioId);
END;
GO

IF OBJECT_ID('dbo.Asistencia_FechasFinSemanaPermitidas', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Asistencia_FechasFinSemanaPermitidas
    (
        IdFechaFinSemana INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Fecha DATE NOT NULL,
        Observacion VARCHAR(200) NULL,
        RegistradoPorId INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_Asistencia_FechasFinSemanaPermitidas_FechaRegistro DEFAULT (GETDATE())
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'UX_Asistencia_FechasFinSemanaPermitidas_Fecha'
      AND object_id = OBJECT_ID('dbo.Asistencia_FechasFinSemanaPermitidas')
)
BEGIN
    CREATE UNIQUE INDEX UX_Asistencia_FechasFinSemanaPermitidas_Fecha
        ON dbo.Asistencia_FechasFinSemanaPermitidas (Fecha);
END;
GO

IF OBJECT_ID('dbo.Asistencia_FechasEntradaTemprana', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Asistencia_FechasEntradaTemprana
    (
        IdFechaEntradaTemprana INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UsuarioId INT NOT NULL,
        Fecha DATE NOT NULL,
        RegistradoPorId INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_Asistencia_FechasEntradaTemprana_FechaRegistro DEFAULT (GETDATE())
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'UX_Asistencia_FechasEntradaTemprana_UsuarioFecha'
      AND object_id = OBJECT_ID('dbo.Asistencia_FechasEntradaTemprana')
)
BEGIN
    CREATE UNIQUE INDEX UX_Asistencia_FechasEntradaTemprana_UsuarioFecha
        ON dbo.Asistencia_FechasEntradaTemprana (UsuarioId, Fecha);
END;
GO

IF COL_LENGTH('dbo.Asistencia_Marcaciones', 'HoraEntradaReal') IS NULL
BEGIN
    ALTER TABLE dbo.Asistencia_Marcaciones
        ADD HoraEntradaReal DATETIME NULL;
END;
GO

IF OBJECT_ID('dbo.Asistencia_ParametrosGlobales', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Asistencia_ParametrosGlobales
    (
        Clave VARCHAR(50) NOT NULL PRIMARY KEY,
        Valor VARCHAR(200) NOT NULL,
        Descripcion VARCHAR(200) NULL,
        FechaModificacion DATETIME NOT NULL CONSTRAINT DF_Asistencia_ParametrosGlobales_FechaModificacion DEFAULT (GETDATE())
    );
    
    INSERT INTO dbo.Asistencia_ParametrosGlobales (Clave, Valor, Descripcion)
    VALUES ('PorcentajeDescuentoAtraso', '10.00', 'Porcentaje de descuento aplicado por llegar tarde (0 - 100)');
END;
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Asistencia_ConfiguracionUsuario') AND name = 'TipoHorario')
BEGIN
    ALTER TABLE dbo.Asistencia_ConfiguracionUsuario ADD TipoHorario VARCHAR(20) NOT NULL CONSTRAINT DF_Asistencia_ConfiguracionUsuario_TipoHorario DEFAULT 'REGULAR';
END;
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Asistencia_Marcaciones') AND name = 'DecisionDiaDescanso')
BEGIN
    ALTER TABLE dbo.Asistencia_Marcaciones ADD DecisionDiaDescanso VARCHAR(20) NULL;
END;
GO

IF OBJECT_ID('dbo.Asistencia_HorarioEspecialCalendario', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Asistencia_HorarioEspecialCalendario
    (
        IdCalendario INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UsuarioId INT NOT NULL,
        Fecha DATE NOT NULL,
        EsLaborable BIT NOT NULL CONSTRAINT DF_Asistencia_HorarioEspecialCalendario_EsLaborable DEFAULT 1,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_Asistencia_HorarioEspecialCalendario_FechaRegistro DEFAULT GETDATE()
    );

    CREATE UNIQUE INDEX UX_Asistencia_HorarioEspecialCalendario_UsuarioFecha
        ON dbo.Asistencia_HorarioEspecialCalendario (UsuarioId, Fecha);
END;
GO


