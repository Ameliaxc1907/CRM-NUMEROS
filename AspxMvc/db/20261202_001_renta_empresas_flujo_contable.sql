-- Script manual: Levantamiento contable, validacion cruzada y cierre de Flujo para Reclamo de Renta Empresas (Servicio 68)
-- NO ejecutar automaticamente desde la aplicacion; revisar y ejecutar manualmente en SQL Server.

IF OBJECT_ID(N'dbo.GTRentaEmpresaDocContable', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTRentaEmpresaDocContable
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTRentaEmpresaDocContable PRIMARY KEY,
        OrdenId INT NOT NULL,
        VentaId INT NOT NULL,
        AnioFiscal INT NOT NULL,
        Categoria NVARCHAR(30) NOT NULL,
        CodigoTipo NVARCHAR(40) NOT NULL,
        NombreTipo NVARCHAR(140) NOT NULL,
        NombreArchivo NVARCHAR(260) NULL,
        RutaArchivo NVARCHAR(500) NULL,
        HashSha256 CHAR(64) NULL,
        TamanoBytes BIGINT NULL,
        EstadoRevision VARCHAR(20) NOT NULL CONSTRAINT DF_GTRentaEmpDoc_Estado DEFAULT ('PENDIENTE'),
        JustificacionNoAplica NVARCHAR(500) NULL,
        ObservacionesAnalista NVARCHAR(1000) NULL,
        MontoSustentado DECIMAL(18,2) NULL,
        EsActivo BIT NOT NULL CONSTRAINT DF_GTRentaEmpDoc_Activo DEFAULT (1),
        Version INT NOT NULL CONSTRAINT DF_GTRentaEmpDoc_Version DEFAULT (1),
        UsuarioCarga INT NULL,
        UsuarioCargaNombre NVARCHAR(150) NULL,
        FechaCarga DATETIME2(0) NOT NULL CONSTRAINT DF_GTRentaEmpDoc_FechaCarga DEFAULT (SYSUTCDATETIME()),
        UsuarioRevisa INT NULL,
        UsuarioRevisaNombre NVARCHAR(150) NULL,
        FechaRevision DATETIME2(0) NULL,
        CONSTRAINT FK_GTRentaEmpDoc_Orden FOREIGN KEY (OrdenId) REFERENCES dbo.GTORDENESDEVOLUCIONES(Id),
        CONSTRAINT CK_GTRentaEmpDoc_Estado CHECK (EstadoRevision IN ('PENDIENTE','CARGADO','EN_REVISION','VALIDADO','OBSERVADO','NO_APLICA'))
    );

    CREATE UNIQUE INDEX UQ_GTRentaEmpDoc_Activo
        ON dbo.GTRentaEmpresaDocContable (OrdenId, AnioFiscal, CodigoTipo)
        WHERE EsActivo = 1;

    CREATE INDEX IX_GTRentaEmpDoc_Venta
        ON dbo.GTRentaEmpresaDocContable (VentaId, OrdenId, EsActivo);
END
GO

IF OBJECT_ID(N'dbo.GTRentaEmpresaRegistroContable', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTRentaEmpresaRegistroContable
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTRentaEmpresaRegistroContable PRIMARY KEY,
        DocumentoContableId INT NOT NULL,
        OrdenId INT NOT NULL,
        AnioFiscal INT NOT NULL,
        CodigoTipo NVARCHAR(40) NOT NULL,
        CuentaCodigo NVARCHAR(50) NULL,
        CuentaNombre NVARCHAR(200) NULL,
        FechaMovimiento DATE NULL,
        NumeroComprobante NVARCHAR(80) NULL,
        IdentificacionEmisor NVARCHAR(20) NULL,
        Descripcion NVARCHAR(400) NULL,
        Debito DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTRentaEmpReg_Deb DEFAULT (0),
        Credito DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTRentaEmpReg_Cred DEFAULT (0),
        Saldo DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTRentaEmpReg_Saldo DEFAULT (0),
        Validado BIT NOT NULL CONSTRAINT DF_GTRentaEmpReg_Val DEFAULT (0),
        Observacion NVARCHAR(400) NULL,
        CONSTRAINT FK_GTRentaEmpReg_Doc FOREIGN KEY (DocumentoContableId) REFERENCES dbo.GTRentaEmpresaDocContable(Id) ON DELETE CASCADE
    );

    CREATE INDEX IX_GTRentaEmpReg_OrdenAnio
        ON dbo.GTRentaEmpresaRegistroContable (OrdenId, AnioFiscal, CodigoTipo);
END
GO

IF OBJECT_ID(N'dbo.GTRentaEmpresaCierreFlujo', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTRentaEmpresaCierreFlujo
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTRentaEmpresaCierreFlujo PRIMARY KEY,
        OrdenId INT NOT NULL CONSTRAINT UQ_GTRentaEmpCierre_Orden UNIQUE,
        VentaId INT NOT NULL,
        ValorRecuperableSustentado DECIMAL(18,2) NOT NULL CONSTRAINT DF_GTRentaEmpCierre_Val DEFAULT (0),
        DiferenciasPendientes INT NOT NULL CONSTRAINT DF_GTRentaEmpCierre_Dif DEFAULT (0),
        ObservacionCierre NVARCHAR(1000) NULL,
        EsCerrado BIT NOT NULL CONSTRAINT DF_GTRentaEmpCierre_Cerr DEFAULT (0),
        UsuarioCierre INT NULL,
        UsuarioCierreNombre NVARCHAR(150) NULL,
        FechaCierre DATETIME2(0) NULL,
        CONSTRAINT FK_GTRentaEmpCierre_Orden FOREIGN KEY (OrdenId) REFERENCES dbo.GTORDENESDEVOLUCIONES(Id)
    );
END
GO
