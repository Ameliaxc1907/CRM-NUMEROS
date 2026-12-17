SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTServicioDesgloseCabecera', 'U') IS NULL
    BEGIN
        THROW 51001, 'Debe ejecutarse primero 20261217_001_desglose_servicios_asesoria_legal.sql antes de crear GTServicioDesgloseServicioAsociado.', 1;
    END;

    IF OBJECT_ID('dbo.GTServicioDesgloseServicioAsociado', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTServicioDesgloseServicioAsociado
        (
            IdAsociado INT IDENTITY(1,1) NOT NULL,
            IdCabecera INT NOT NULL,
            Orden INT NOT NULL CONSTRAINT DF_GTServicioDesgloseServicioAsociado_Orden DEFAULT (1),
            IdServicio INT NOT NULL,
            DescripcionServicio NVARCHAR(150) NOT NULL,
            LineaServicio NVARCHAR(50) NOT NULL,
            PrecioAplicado DECIMAL(18, 2) NOT NULL CONSTRAINT DF_GTServicioDesgloseServicioAsociado_Precio DEFAULT (0),
            TieneTarifaSistema BIT NOT NULL CONSTRAINT DF_GTServicioDesgloseServicioAsociado_TieneTarifa DEFAULT (0),
            Activo BIT NOT NULL CONSTRAINT DF_GTServicioDesgloseServicioAsociado_Activo DEFAULT (1),
            FechaRegistro DATETIME NOT NULL CONSTRAINT DF_GTServicioDesgloseServicioAsociado_FechaReg DEFAULT (GETDATE()),

            CONSTRAINT PK_GTServicioDesgloseServicioAsociado PRIMARY KEY (IdAsociado),
            CONSTRAINT FK_GTServicioDesgloseServicioAsociado_Cabecera FOREIGN KEY (IdCabecera)
                REFERENCES dbo.GTServicioDesgloseCabecera (IdCabecera) ON DELETE CASCADE,
            CONSTRAINT FK_GTServicioDesgloseServicioAsociado_Servicio FOREIGN KEY (IdServicio)
                REFERENCES dbo.GTSERVICIOS (idServicio),
            CONSTRAINT CK_GTServicioDesgloseServicioAsociado_Precio CHECK (PrecioAplicado >= 0)
        );

        CREATE INDEX IX_GTServicioDesgloseServicioAsociado_CabeceraOrden
            ON dbo.GTServicioDesgloseServicioAsociado (IdCabecera, Orden, IdAsociado);

        CREATE INDEX IX_GTServicioDesgloseServicioAsociado_Servicio
            ON dbo.GTServicioDesgloseServicioAsociado (IdServicio);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;

-- Consultas de verificación:
SELECT OBJECT_ID('dbo.GTServicioDesgloseServicioAsociado', 'U') AS TablaServiciosAsociadosId;

SELECT s.idServicio, s.descripcion, s.linea
FROM dbo.GTSERVICIOS s
WHERE s.idServicio IN (54, 71, 77, 90)
ORDER BY s.idServicio;
