SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTServicioDesgloseCabecera', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTServicioDesgloseCabecera
        (
            IdCabecera INT IDENTITY(1,1) NOT NULL,
            IdClienteServicio INT NOT NULL,
            CotizacionOrigenCabeceraId INT NULL,
            IdServicio INT NOT NULL,
            PrecioPrincipal DECIMAL(18, 2) NOT NULL CONSTRAINT DF_GTServicioDesgloseCabecera_PrecioPrincipal DEFAULT (0),
            TotalAdicionalesCobrables DECIMAL(18, 2) NOT NULL CONSTRAINT DF_GTServicioDesgloseCabecera_TotalAdicionales DEFAULT (0),
            TotalCostosInternos DECIMAL(18, 2) NOT NULL CONSTRAINT DF_GTServicioDesgloseCabecera_TotalInternos DEFAULT (0),
            TotalServicio DECIMAL(18, 2) NOT NULL CONSTRAINT DF_GTServicioDesgloseCabecera_TotalServicio DEFAULT (0),
            DescripcionComercialServicio NVARCHAR(300) NULL,
            AlcanceServicio NVARCHAR(MAX) NULL,
            ActividadesIncluidas NVARCHAR(MAX) NULL,
            ObservacionesComerciales NVARCHAR(MAX) NULL,
            DocumentoAtencionId INT NULL,
            VersionDocumento INT NOT NULL CONSTRAINT DF_GTServicioDesgloseCabecera_VersionDoc DEFAULT (0),
            UsuarioRegistro INT NULL,
            FechaRegistro DATETIME NOT NULL CONSTRAINT DF_GTServicioDesgloseCabecera_FechaReg DEFAULT (GETDATE()),
            UsuarioActualizacion INT NULL,
            FechaActualizacion DATETIME NOT NULL CONSTRAINT DF_GTServicioDesgloseCabecera_FechaAct DEFAULT (GETDATE()),

            CONSTRAINT PK_GTServicioDesgloseCabecera PRIMARY KEY (IdCabecera),
            CONSTRAINT UQ_GTServicioDesgloseCabecera_ClienteServicio UNIQUE (IdClienteServicio),
            CONSTRAINT FK_GTServicioDesgloseCabecera_ClienteServicio FOREIGN KEY (IdClienteServicio)
                REFERENCES dbo.GTCLIENTESSERVICIOS (sec),
            CONSTRAINT FK_GTServicioDesgloseCabecera_Servicio FOREIGN KEY (IdServicio)
                REFERENCES dbo.GTSERVICIOS (idServicio),
            CONSTRAINT CK_GTServicioDesgloseCabecera_Precios CHECK
                (PrecioPrincipal >= 0 AND TotalAdicionalesCobrables >= 0 AND TotalCostosInternos >= 0 AND TotalServicio >= 0)
        );

        CREATE INDEX IX_GTServicioDesgloseCabecera_Servicio
            ON dbo.GTServicioDesgloseCabecera (IdServicio);

        CREATE INDEX IX_GTServicioDesgloseCabecera_CotOrigen
            ON dbo.GTServicioDesgloseCabecera (CotizacionOrigenCabeceraId)
            WHERE CotizacionOrigenCabeceraId IS NOT NULL;
    END;

    IF OBJECT_ID('dbo.GTServicioDesgloseConcepto', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTServicioDesgloseConcepto
        (
            IdConcepto INT IDENTITY(1,1) NOT NULL,
            IdCabecera INT NOT NULL,
            Orden INT NOT NULL CONSTRAINT DF_GTServicioDesgloseConcepto_Orden DEFAULT (1),
            TipoConcepto NVARCHAR(60) NOT NULL CONSTRAINT DF_GTServicioDesgloseConcepto_Tipo DEFAULT (N'ADICIONAL'),
            DescripcionInterna NVARCHAR(250) NOT NULL,
            DescripcionComercial NVARCHAR(250) NULL,
            Cantidad DECIMAL(18, 2) NOT NULL CONSTRAINT DF_GTServicioDesgloseConcepto_Cantidad DEFAULT (1),
            PrecioUnitario DECIMAL(18, 2) NOT NULL CONSTRAINT DF_GTServicioDesgloseConcepto_PrecioUnitario DEFAULT (0),
            Subtotal DECIMAL(18, 2) NOT NULL CONSTRAINT DF_GTServicioDesgloseConcepto_Subtotal DEFAULT (0),
            Activo BIT NOT NULL CONSTRAINT DF_GTServicioDesgloseConcepto_Activo DEFAULT (1),
            EsCobrable BIT NOT NULL CONSTRAINT DF_GTServicioDesgloseConcepto_EsCobrable DEFAULT (1),
            VisibleCliente BIT NOT NULL CONSTRAINT DF_GTServicioDesgloseConcepto_VisibleCliente DEFAULT (1),
            EsCostoInterno BIT NOT NULL CONSTRAINT DF_GTServicioDesgloseConcepto_EsCostoInterno DEFAULT (0),
            FechaRegistro DATETIME NOT NULL CONSTRAINT DF_GTServicioDesgloseConcepto_FechaReg DEFAULT (GETDATE()),

            CONSTRAINT PK_GTServicioDesgloseConcepto PRIMARY KEY (IdConcepto),
            CONSTRAINT FK_GTServicioDesgloseConcepto_Cabecera FOREIGN KEY (IdCabecera)
                REFERENCES dbo.GTServicioDesgloseCabecera (IdCabecera) ON DELETE CASCADE,
            CONSTRAINT CK_GTServicioDesgloseConcepto_Valores CHECK
                (Cantidad >= 0 AND PrecioUnitario >= 0 AND Subtotal >= 0)
        );

        CREATE INDEX IX_GTServicioDesgloseConcepto_CabeceraOrden
            ON dbo.GTServicioDesgloseConcepto (IdCabecera, Orden, IdConcepto);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;

-- Consultas de verificación:
SELECT OBJECT_ID('dbo.GTServicioDesgloseCabecera', 'U') AS TablaCabeceraId,
       OBJECT_ID('dbo.GTServicioDesgloseConcepto', 'U') AS TablaConceptoId;

SELECT s.idServicio, s.descripcion, s.linea
FROM dbo.GTSERVICIOS s
WHERE s.idServicio IN (54, 71, 77, 90, 119)
ORDER BY s.idServicio;
