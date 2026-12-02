-- Script manual: Validacion inteligente de documentos contables y tributarios (Servicio 68)
-- Ejecutar manualmente en SQL Server con autorizacion previa.
IF OBJECT_ID(N'dbo.GTRentaEmpresaDocAnalisis', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTRentaEmpresaDocAnalisis
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTRentaEmpresaDocAnalisis PRIMARY KEY,
        DocumentoContableId INT NOT NULL,
        OrdenId INT NOT NULL,
        VentaId INT NOT NULL,
        AnioFiscal INT NOT NULL,
        CodigoTipoEsperado NVARCHAR(40) NOT NULL,
        TipoDetectado NVARCHAR(60) NULL,
        FormatoReal NVARCHAR(20) NULL,
        EstadoLectura VARCHAR(35) NOT NULL,
        EstadoValidacion VARCHAR(40) NOT NULL,
        ConfianzaLectura DECIMAL(5,2) NOT NULL CONSTRAINT DF_GTRentaDocAna_Conf DEFAULT (100),
        RazonSocialDetectada NVARCHAR(250) NULL,
        RucDetectado NVARCHAR(20) NULL,
        EjercicioDetectado INT NULL,
        CuentaContable NVARCHAR(250) NULL,
        TotalRegistros INT NOT NULL CONSTRAINT DF_GTRentaDocAna_Reg DEFAULT (0),
        MontoPrincipal DECIMAL(18,2) NULL,
        TotalActivos DECIMAL(18,2) NULL,
        TotalPasivos DECIMAL(18,2) NULL,
        TotalPatrimonio DECIMAL(18,2) NULL,
        Ingresos DECIMAL(18,2) NULL,
        Costos DECIMAL(18,2) NULL,
        Gastos DECIMAL(18,2) NULL,
        Utilidad DECIMAL(18,2) NULL,
        ResumenExtraccionJson NVARCHAR(MAX) NULL,
        AlertasJson NVARCHAR(MAX) NULL,
        ErroresLectura NVARCHAR(1000) NULL,
        FechaAnalisis DATETIME2(0) NOT NULL CONSTRAINT DF_GTRentaDocAna_Fecha DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_GTRentaDocAna_Doc FOREIGN KEY (DocumentoContableId) REFERENCES dbo.GTRentaEmpresaDocContable(Id) ON DELETE CASCADE
    );

    CREATE UNIQUE INDEX UQ_GTRentaDocAna_Doc
        ON dbo.GTRentaEmpresaDocAnalisis (DocumentoContableId);

    CREATE INDEX IX_GTRentaDocAna_OrdenAnio
        ON dbo.GTRentaEmpresaDocAnalisis (OrdenId, AnioFiscal, CodigoTipoEsperado);
END
GO
