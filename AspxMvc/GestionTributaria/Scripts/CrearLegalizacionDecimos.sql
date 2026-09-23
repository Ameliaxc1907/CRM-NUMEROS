-- Ejecutar manualmente una sola vez en la base del CRM. El aplicativo no ejecuta DDL.
-- Exclusivo del servicio LEGALIZACION DECIMOS (GTSERVICIOS.idServicio = 82).
CREATE TABLE dbo.GTDECIMOSBASE (
    Anio int NOT NULL CONSTRAINT PK_GTDECIMOSBASE PRIMARY KEY,
    Valor decimal(19,6) NOT NULL,
    Fuente nvarchar(250) NOT NULL,
    CONSTRAINT CK_GTDECIMOSBASE_Valor CHECK (Valor >= 0)
);
GO
INSERT INTO dbo.GTDECIMOSBASE (Anio, Valor, Fuente)
VALUES (2026, 482.000000, N'Excel REGISTRO DE DECIMOS Y RDEP 2026, hoja DECIMO CUARTO, celda X2; Acuerdo MDT-2025-195');
GO
CREATE TABLE dbo.GTDECIMOSCABECERA (
    IdClienteServicio int NOT NULL CONSTRAINT PK_GTDECIMOSCABECERA PRIMARY KEY,
    Revision int NOT NULL CONSTRAINT DF_GTDECIMOSCABECERA_Revision DEFAULT (1),
    Anio int NULL,
    RegionCuarto varchar(12) NULL,
    PatronoComplemento nvarchar(250) NULL,
    IdentificacionComplemento nvarchar(30) NULL,
    RepresentanteComplemento nvarchar(250) NULL,
    IdentificacionRepComplemento nvarchar(30) NULL,
    ClaveIessComplemento nvarchar(100) NULL,
    ClaveMrlComplemento nvarchar(100) NULL,
    ActualizadoPor int NOT NULL,
    ActualizadoEn datetime2(0) NOT NULL CONSTRAINT DF_GTDECIMOSCABECERA_ActualizadoEn DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_GTDECIMOSCABECERA_Servicio FOREIGN KEY (IdClienteServicio) REFERENCES dbo.GTCLIENTESSERVICIOS(sec),
    CONSTRAINT CK_GTDECIMOSCABECERA_Region CHECK (RegionCuarto IS NULL OR RegionCuarto IN ('COSTA','SIERRA'))
);
GO
CREATE TABLE dbo.GTDECIMOSTRABAJADOR (
    IdTrabajador uniqueidentifier NOT NULL CONSTRAINT PK_GTDECIMOSTRABAJADOR PRIMARY KEY,
    IdClienteServicio int NOT NULL,
    Nombres nvarchar(180) NULL,
    Apellidos nvarchar(180) NULL,
    Identificacion nvarchar(50) NULL,
    CodigoOcupacion nvarchar(50) NULL,
    CONSTRAINT FK_GTDECIMOSTRABAJADOR_Cabecera FOREIGN KEY (IdClienteServicio) REFERENCES dbo.GTDECIMOSCABECERA(IdClienteServicio)
);
GO
CREATE INDEX IX_GTDECIMOSTRABAJADOR_Servicio ON dbo.GTDECIMOSTRABAJADOR(IdClienteServicio);
GO
CREATE TABLE dbo.GTDECIMOSCUARTO (
    IdTrabajador uniqueidentifier NOT NULL CONSTRAINT PK_GTDECIMOSCUARTO PRIMARY KEY,
    Dias decimal(9,4) NULL,
    Horas decimal(9,4) NULL,
    Mensualizado bit NULL,
    ValorPagar decimal(28,12) NULL,
    Discapacidad bit NULL,
    EstadoAnalisis nvarchar(250) NULL,
    FechaEnvio date NULL,
    NumeroFormulario nvarchar(100) NULL,
    FechaCarga date NULL,
    EnvioServicioCliente nvarchar(120) NULL,
    FechaEnvioCliente date NULL,
    FechaSuspensionInicio date NULL,
    FechaSuspensionFin date NULL,
    CONSTRAINT FK_GTDECIMOSCUARTO_Trabajador FOREIGN KEY (IdTrabajador) REFERENCES dbo.GTDECIMOSTRABAJADOR(IdTrabajador),
    CONSTRAINT CK_GTDECIMOSCUARTO_Dias CHECK (Dias IS NULL OR Dias >= 0),
    CONSTRAINT CK_GTDECIMOSCUARTO_Horas CHECK (Horas IS NULL OR Horas >= 0)
);
GO
CREATE TABLE dbo.GTDECIMOSTERCERO (
    IdTrabajador uniqueidentifier NOT NULL CONSTRAINT PK_GTDECIMOSTERCERO PRIMARY KEY,
    GanadoAnio decimal(19,6) NULL,
    Dias decimal(9,4) NULL,
    Horas decimal(9,4) NULL,
    Mensualizado bit NULL,
    ValorPagadoMensualizado decimal(19,6) NULL,
    ValorPagar decimal(28,12) NULL,
    Discapacidad bit NULL,
    EstadoAnalisis nvarchar(250) NULL,
    NumeroFormulario nvarchar(100) NULL,
    CargadoSistema nvarchar(120) NULL,
    EnvioServicioCliente nvarchar(120) NULL,
    FechaEnvioCliente date NULL,
    Observaciones nvarchar(max) NULL,
    CONSTRAINT FK_GTDECIMOSTERCERO_Trabajador FOREIGN KEY (IdTrabajador) REFERENCES dbo.GTDECIMOSTRABAJADOR(IdTrabajador),
    CONSTRAINT CK_GTDECIMOSTERCERO_Ganado CHECK (GanadoAnio IS NULL OR GanadoAnio >= 0),
    CONSTRAINT CK_GTDECIMOSTERCERO_Dias CHECK (Dias IS NULL OR Dias >= 0),
    CONSTRAINT CK_GTDECIMOSTERCERO_Horas CHECK (Horas IS NULL OR Horas >= 0)
);
GO
CREATE TABLE dbo.GTDECIMOSRDEP (
    IdTrabajador uniqueidentifier NOT NULL CONSTRAINT PK_GTDECIMOSRDEP PRIMARY KEY,
    Fecha date NULL,
    Discapacidad bit NULL,
    Sueldos decimal(19,6) NULL,
    Sobresueldos decimal(19,6) NULL,
    Utilidades decimal(19,6) NULL,
    DecimoTercero decimal(19,6) NULL,
    DecimoCuarto decimal(19,6) NULL,
    FondoReserva decimal(19,6) NULL,
    AporteIessPersonal decimal(19,6) NULL,
    GastosPersonales decimal(19,6) NULL,
    EnviadoServicioCliente nvarchar(20) NULL,
    Observacion nvarchar(max) NULL,
    CONSTRAINT FK_GTDECIMOSRDEP_Trabajador FOREIGN KEY (IdTrabajador) REFERENCES dbo.GTDECIMOSTRABAJADOR(IdTrabajador),
    CONSTRAINT CK_GTDECIMOSRDEP_Enviado CHECK (EnviadoServicioCliente IS NULL OR EnviadoServicioCliente IN (N'SI',N'NO',N'PENDIENTE CARGAR'))
);
GO
