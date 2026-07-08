IF OBJECT_ID('dbo.Administrativo_FichaPersonal', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'EstadoPersonal') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD EstadoPersonal NVARCHAR(20) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'CedulaIdentidad') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD CedulaIdentidad NVARCHAR(20) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Genero') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Genero NVARCHAR(20) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'CiudadNacimiento') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD CiudadNacimiento NVARCHAR(120) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Pais') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Pais NVARCHAR(120) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Provincia') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Provincia NVARCHAR(120) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'FechaNacimiento') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD FechaNacimiento DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'MesNacimiento') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD MesNacimiento INT NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'EstadoCivil') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD EstadoCivil NVARCHAR(40) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Direccion') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Direccion NVARCHAR(260) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'CorreoPersonal') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD CorreoPersonal NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'TipoSangre') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD TipoSangre NVARCHAR(10) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'LicenciaConducir') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD LicenciaConducir NVARCHAR(80) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'NombreConyuge') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD NombreConyuge NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga1Nombre') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga1Nombre NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga1Genero') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga1Genero NVARCHAR(20) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga1FechaNacimiento') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga1FechaNacimiento DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga2Nombre') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga2Nombre NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga2Genero') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga2Genero NVARCHAR(20) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga2FechaNacimiento') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga2FechaNacimiento DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga3Nombre') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga3Nombre NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga3Genero') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga3Genero NVARCHAR(20) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga3FechaNacimiento') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga3FechaNacimiento DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga4Nombre') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga4Nombre NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga4Genero') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga4Genero NVARCHAR(20) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga4FechaNacimiento') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga4FechaNacimiento DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga5Nombre') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga5Nombre NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga5Genero') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga5Genero NVARCHAR(20) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga5FechaNacimiento') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga5FechaNacimiento DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga6Nombre') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga6Nombre NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga6Genero') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga6Genero NVARCHAR(20) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Carga6FechaNacimiento') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Carga6FechaNacimiento DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'NivelAcademico') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD NivelAcademico NVARCHAR(120) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'InstitucionAcademica') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD InstitucionAcademica NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'CarreraAcademica') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD CarreraAcademica NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'TituloAcademico') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD TituloAcademico NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Curso1') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Curso1 NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Curso1Anio') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Curso1Anio INT NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Curso2') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Curso2 NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Curso2Anio') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Curso2Anio INT NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Curso3') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Curso3 NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Curso3Anio') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Curso3Anio INT NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Curso4') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Curso4 NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Curso4Anio') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Curso4Anio INT NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'FechaSalida') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD FechaSalida DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'FechaRenovacionContrato') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD FechaRenovacionContrato DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'SueldoReferencial') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD SueldoReferencial DECIMAL(18,2) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Discapacidad') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Discapacidad NVARCHAR(20) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'TipoDiscapacidad') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD TipoDiscapacidad NVARCHAR(120) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'PorcentajeDiscapacidad') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD PorcentajeDiscapacidad DECIMAL(5,2) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Enfermedades') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Enfermedades NVARCHAR(400) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Memorandos') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Memorandos NVARCHAR(400) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'ContactoEmergenciaNombre') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD ContactoEmergenciaNombre NVARCHAR(180) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'ContactoEmergenciaTelefono') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD ContactoEmergenciaTelefono NVARCHAR(80) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'Banco') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD Banco NVARCHAR(120) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'NumeroCuenta') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD NumeroCuenta NVARCHAR(80) NULL;
    IF COL_LENGTH('dbo.Administrativo_FichaPersonal', 'TipoCuenta') IS NULL ALTER TABLE dbo.Administrativo_FichaPersonal ADD TipoCuenta NVARCHAR(50) NULL;
END;
GO

IF OBJECT_ID('dbo.Administrativo_Vacaciones', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'FechaInicio') IS NULL ALTER TABLE dbo.Administrativo_Vacaciones ADD FechaInicio DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'FechaRetorno') IS NULL ALTER TABLE dbo.Administrativo_Vacaciones ADD FechaRetorno DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'DiasSolicitados') IS NULL ALTER TABLE dbo.Administrativo_Vacaciones ADD DiasSolicitados DECIMAL(10,2) NULL;
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'HorasSolicitadas') IS NULL ALTER TABLE dbo.Administrativo_Vacaciones ADD HorasSolicitadas DECIMAL(10,2) NULL;
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'EstadoSolicitud') IS NULL ALTER TABLE dbo.Administrativo_Vacaciones ADD EstadoSolicitud NVARCHAR(30) NOT NULL CONSTRAINT DF_Administrativo_Vacaciones_EstadoSolicitud DEFAULT ('APROBADA');
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'EsPorHoras') IS NULL ALTER TABLE dbo.Administrativo_Vacaciones ADD EsPorHoras BIT NOT NULL CONSTRAINT DF_Administrativo_Vacaciones_EsPorHoras DEFAULT (0);
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'AutorizadoSinSaldo') IS NULL ALTER TABLE dbo.Administrativo_Vacaciones ADD AutorizadoSinSaldo BIT NOT NULL CONSTRAINT DF_Administrativo_Vacaciones_AutorizadoSinSaldo DEFAULT (0);
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'PeriodoInicio') IS NULL ALTER TABLE dbo.Administrativo_Vacaciones ADD PeriodoInicio DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'PeriodoFin') IS NULL ALTER TABLE dbo.Administrativo_Vacaciones ADD PeriodoFin DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'DiasDisponiblesPeriodo') IS NULL ALTER TABLE dbo.Administrativo_Vacaciones ADD DiasDisponiblesPeriodo DECIMAL(10,2) NULL;
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'DiasTomadosPeriodo') IS NULL ALTER TABLE dbo.Administrativo_Vacaciones ADD DiasTomadosPeriodo DECIMAL(10,2) NULL;
    IF COL_LENGTH('dbo.Administrativo_Vacaciones', 'SaldoAcumulado') IS NULL ALTER TABLE dbo.Administrativo_Vacaciones ADD SaldoAcumulado DECIMAL(10,2) NULL;
END;
GO

IF OBJECT_ID('dbo.Administrativo_UniformeCatalogo', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Administrativo_UniformeCatalogo
    (
        IdUniformeCatalogo INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Nombre NVARCHAR(120) NOT NULL,
        DiaUso NVARCHAR(30) NULL,
        Activo BIT NOT NULL CONSTRAINT DF_Administrativo_UniformeCatalogo_Activo DEFAULT (1)
    );
END;
GO

IF OBJECT_ID('dbo.Administrativo_Vestimenta', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'CatalogoId') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD CatalogoId INT NULL;
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'TipoPrenda') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD TipoPrenda NVARCHAR(120) NULL;
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'EstadoPrenda') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD EstadoPrenda NVARCHAR(80) NULL;
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'DiaUso') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD DiaUso NVARCHAR(30) NULL;
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'DurabilidadMeses') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD DurabilidadMeses INT NULL;
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'FechaInicio') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD FechaInicio DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'FechaRenovacion') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD FechaRenovacion DATE NULL;
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'EstadoRenovacion') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD EstadoRenovacion NVARCHAR(80) NULL;
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'PedidoNuevo') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD PedidoNuevo BIT NOT NULL CONSTRAINT DF_Administrativo_Vestimenta_PedidoNuevo DEFAULT (0);
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'Cotizacion') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD Cotizacion NVARCHAR(120) NULL;
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'Cantidad') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD Cantidad INT NULL;
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'ValorUnitario') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD ValorUnitario DECIMAL(18,2) NULL;
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'Anticipo') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD Anticipo DECIMAL(18,2) NULL;
    IF COL_LENGTH('dbo.Administrativo_Vestimenta', 'Talla') IS NULL ALTER TABLE dbo.Administrativo_Vestimenta ADD Talla NVARCHAR(40) NULL;
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Administrativo_UniformeCatalogo WHERE Nombre = 'Blusa blanca')
    INSERT INTO dbo.Administrativo_UniformeCatalogo (Nombre, DiaUso) VALUES ('Blusa blanca', 'Lunes');
IF NOT EXISTS (SELECT 1 FROM dbo.Administrativo_UniformeCatalogo WHERE Nombre = 'Blusa negra')
    INSERT INTO dbo.Administrativo_UniformeCatalogo (Nombre, DiaUso) VALUES ('Blusa negra', 'Martes');
IF NOT EXISTS (SELECT 1 FROM dbo.Administrativo_UniformeCatalogo WHERE Nombre = 'Blusa turquesa')
    INSERT INTO dbo.Administrativo_UniformeCatalogo (Nombre, DiaUso) VALUES ('Blusa turquesa', 'Miercoles');
IF NOT EXISTS (SELECT 1 FROM dbo.Administrativo_UniformeCatalogo WHERE Nombre = 'Blusa celeste/gris')
    INSERT INTO dbo.Administrativo_UniformeCatalogo (Nombre, DiaUso) VALUES ('Blusa celeste/gris', 'Jueves');
IF NOT EXISTS (SELECT 1 FROM dbo.Administrativo_UniformeCatalogo WHERE Nombre = 'Blusa azul')
    INSERT INTO dbo.Administrativo_UniformeCatalogo (Nombre, DiaUso) VALUES ('Blusa azul', 'Viernes');
IF NOT EXISTS (SELECT 1 FROM dbo.Administrativo_UniformeCatalogo WHERE Nombre = 'Pantalon')
    INSERT INTO dbo.Administrativo_UniformeCatalogo (Nombre, DiaUso) VALUES ('Pantalon', NULL);
IF NOT EXISTS (SELECT 1 FROM dbo.Administrativo_UniformeCatalogo WHERE Nombre = 'Faldas')
    INSERT INTO dbo.Administrativo_UniformeCatalogo (Nombre, DiaUso) VALUES ('Faldas', NULL);
IF NOT EXISTS (SELECT 1 FROM dbo.Administrativo_UniformeCatalogo WHERE Nombre = 'Chaqueta')
    INSERT INTO dbo.Administrativo_UniformeCatalogo (Nombre, DiaUso) VALUES ('Chaqueta', NULL);
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_Administrativo_Vacaciones_UsuarioEstadoFecha'
      AND object_id = OBJECT_ID('dbo.Administrativo_Vacaciones')
)
BEGIN
    CREATE INDEX IX_Administrativo_Vacaciones_UsuarioEstadoFecha
        ON dbo.Administrativo_Vacaciones (UsuarioId, EstadoSolicitud, FechaInicio, Fecha);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_Administrativo_Vestimenta_UsuarioFecha'
      AND object_id = OBJECT_ID('dbo.Administrativo_Vestimenta')
)
BEGIN
    CREATE INDEX IX_Administrativo_Vestimenta_UsuarioFecha
        ON dbo.Administrativo_Vestimenta (UsuarioId, FechaRegistro);
END;
GO
