SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.PreanalisisIvaProspecto', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PreanalisisIvaProspecto
    (
        Id int IDENTITY PRIMARY KEY,
        ProspectoId int NOT NULL,
        EsClientePotencial bit NOT NULL,
        VendedorId int NOT NULL,
        TipoProspecto varchar(8) NOT NULL CHECK (TipoProspecto IN ('NATURAL', 'EMPRESA')),
        AccesoSri varbinary(max) NULL,
        Estado varchar(12) NOT NULL CHECK (Estado IN ('PENDIENTE', 'ASIGNADO', 'INCOMPLETO', 'FAVORABLE', 'SIN_CREDITO')),
        CoordinadorId int NULL,
        AnalistaId int NULL,
        Valor decimal(18,2) NULL,
        PeriodoInicial date NULL,
        PeriodoFinal date NULL,
        Observaciones nvarchar(2000) NULL,
        ResultadoPendienteLectura bit NOT NULL DEFAULT 0,
        FechaActualizacion datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionFila rowversion NOT NULL,
        CONSTRAINT UQ_PreanalisisIvaProspecto_ProspectoVendedor UNIQUE (EsClientePotencial, ProspectoId, VendedorId),
        CONSTRAINT CK_PreanalisisIvaProspecto_Resultado CHECK (
            (Estado = 'FAVORABLE' AND Valor IS NOT NULL AND Valor > 0
                AND PeriodoInicial IS NOT NULL AND PeriodoFinal IS NOT NULL AND PeriodoInicial <= PeriodoFinal)
            OR (Estado <> 'FAVORABLE' AND Valor IS NULL AND PeriodoInicial IS NULL AND PeriodoFinal IS NULL)),
        CONSTRAINT CK_PreanalisisIvaProspecto_Asignacion CHECK (Estado <> 'ASIGNADO' OR AnalistaId IS NOT NULL),
        CONSTRAINT CK_PreanalisisIvaProspecto_Observacion CHECK (
            Estado NOT IN ('INCOMPLETO', 'SIN_CREDITO') OR (Observaciones IS NOT NULL AND LEN(Observaciones) > 0))
    );
    CREATE INDEX IX_PreanalisisIvaProspecto_Vendedor ON dbo.PreanalisisIvaProspecto (VendedorId, FechaActualizacion DESC);
    CREATE INDEX IX_PreanalisisIvaProspecto_Analisis ON dbo.PreanalisisIvaProspecto (Estado, AnalistaId, FechaActualizacion DESC);
END;

IF OBJECT_ID(N'dbo.PreanalisisIvaProspectoAdjunto', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PreanalisisIvaProspectoAdjunto
    (
        Id int IDENTITY PRIMARY KEY,
        SolicitudId int NOT NULL REFERENCES dbo.PreanalisisIvaProspecto(Id),
        Declaracion bit NOT NULL,
        Nombre nvarchar(180) NOT NULL,
        Huella binary(32) NOT NULL,
        Contenido varbinary(max) NOT NULL,
        CONSTRAINT UQ_PreanalisisIvaAdjunto_Huella UNIQUE (SolicitudId, Declaracion, Huella)
    );
END;

COMMIT TRANSACTION;
