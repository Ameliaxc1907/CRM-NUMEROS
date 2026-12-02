-- Script manual: Recepcion, validacion criptografica de firma electronica y trazabilidad de certificado firmado (Servicio 68)
IF OBJECT_ID(N'dbo.GTRentaCertificadoFirmadoValidacion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GTRentaCertificadoFirmadoValidacion
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTRentaCertificadoFirmadoValidacion PRIMARY KEY,
        OrdenId INT NOT NULL,
        VentaId INT NOT NULL,
        DocumentoContableId INT NULL,
        NombreArchivo NVARCHAR(260) NOT NULL,
        RutaArchivo NVARCHAR(500) NOT NULL,
        HashSha256 CHAR(64) NOT NULL,
        TamanoBytes BIGINT NOT NULL,
        EstadoClasificacion VARCHAR(45) NOT NULL,
        TieneFirmaDigital BIT NOT NULL CONSTRAINT DF_GTCertFirm_TieneFirma DEFAULT (0),
        IntegridadValida BIT NOT NULL CONSTRAINT DF_GTCertFirm_Integridad DEFAULT (0),
        CadenaConfianzaValida BIT NOT NULL CONSTRAINT DF_GTCertFirm_Confianza DEFAULT (0),
        VigenciaEnFirmaValida BIT NOT NULL CONSTRAINT DF_GTCertFirm_Vigencia DEFAULT (0),
        EstadoRevocacion VARCHAR(25) NOT NULL CONSTRAINT DF_GTCertFirm_Revocacion DEFAULT ('NO_APLICA'),
        CoincideIdentidadCliente BIT NOT NULL CONSTRAINT DF_GTCertFirm_Identidad DEFAULT (0),
        CantidadFirmas INT NOT NULL CONSTRAINT DF_GTCertFirm_CantFirmas DEFAULT (0),
        FirmanteNombre NVARCHAR(300) NULL,
        FirmanteIdentificacion NVARCHAR(60) NULL,
        EntidadCertificadora NVARCHAR(300) NULL,
        NumeroSerieCertificado NVARCHAR(120) NULL,
        FechaFirma DATETIME2(0) NULL,
        FechaSelloTiempo DATETIME2(0) NULL,
        MotivoInvalidez NVARCHAR(1000) NULL,
        DetalleTecnicoJson NVARCHAR(MAX) NULL,
        UsuarioId INT NOT NULL,
        UsuarioNombre NVARCHAR(150) NULL,
        FechaRecepcion DATETIME2(0) NOT NULL CONSTRAINT DF_GTCertFirm_FechaRec DEFAULT (SYSUTCDATETIME()),
        UsuarioRevisionId INT NULL,
        UsuarioRevisionNombre NVARCHAR(150) NULL,
        FechaRevision DATETIME2(0) NULL,
        ObservacionRevision NVARCHAR(1000) NULL,
        CONSTRAINT FK_GTCertFirm_Orden FOREIGN KEY (OrdenId) REFERENCES dbo.GTORDENESDEVOLUCIONES(Id),
        CONSTRAINT CK_GTCertFirm_Estado CHECK (EstadoClasificacion IN (
            'PENDIENTE_RECEPCION',
            'RECIBIDO_PENDIENTE_VALIDACION',
            'FIRMA_ELECTRONICA_VALIDA',
            'FIRMA_ELECTRONICA_INVALIDA',
            'FIRMA_MANUSCRITA_PENDIENTE_REVISION',
            'OBSERVADO',
            'VALIDADO_MANUALMENTE'
        ))
    );

    CREATE INDEX IX_GTCertFirm_OrdenFecha
        ON dbo.GTRentaCertificadoFirmadoValidacion (OrdenId, FechaRecepcion DESC, Id DESC);
END
GO
