/* Detalle comercial persistente por cada etapa de la oportunidad. */
IF OBJECT_ID('dbo.ComercialOportunidadDetalle', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ComercialOportunidadDetalle
    (
        OportunidadId INT NOT NULL CONSTRAINT PK_ComercialOportunidadDetalle PRIMARY KEY,
        CitaFecha DATETIME NULL,
        CitaModalidad NVARCHAR(50) NULL,
        CitaLugar NVARCHAR(300) NULL,
        CitaObjetivo NVARCHAR(1000) NULL,
        ReunionFecha DATETIME NULL,
        ReunionAsistentes NVARCHAR(500) NULL,
        ReunionPresupuesto DECIMAL(18,2) NULL,
        ReunionNecesidades NVARCHAR(1500) NULL,
        ReunionDecision NVARCHAR(1000) NULL,
        ReunionAcuerdos NVARCHAR(1500) NULL,
        PropuestaFecha DATE NULL,
        PropuestaVigencia DATE NULL,
        PropuestaMedio NVARCHAR(50) NULL,
        PropuestaAlcance NVARCHAR(1500) NULL,
        PropuestaCondiciones NVARCHAR(1500) NULL,
        PropuestaObservaciones NVARCHAR(1500) NULL,
        CotizacionEstado NVARCHAR(30) NULL,
        CotizacionSeguimiento DATETIME NULL,
        CotizacionContacto NVARCHAR(300) NULL,
        CotizacionComentarios NVARCHAR(1500) NULL,
        GanadaFecha DATE NULL,
        GanadaFormaPago NVARCHAR(300) NULL,
        GanadaInicio DATE NULL,
        GanadaMotivo NVARCHAR(1000) NULL,
        GanadaObservaciones NVARCHAR(1500) NULL,
        FechaActualizacion DATETIME NOT NULL CONSTRAINT DF_ComercialOportunidadDetalle_FechaActualizacion DEFAULT (GETDATE()),
        CONSTRAINT FK_ComercialOportunidadDetalle_Oportunidad FOREIGN KEY (OportunidadId)
            REFERENCES dbo.ComercialOportunidad(Id) ON DELETE CASCADE
    );
END;
GO
