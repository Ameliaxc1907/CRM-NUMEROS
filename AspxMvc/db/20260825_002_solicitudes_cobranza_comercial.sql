/* Solicitud auditable para transferir una venta de Comercial a Cobranza. */
IF OBJECT_ID('dbo.ComercialSolicitudCobranza', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ComercialSolicitudCobranza
    (
        IdSolicitud INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ComercialSolicitudCobranza PRIMARY KEY,
        VentaId INT NOT NULL,
        Estado NVARCHAR(30) NOT NULL CONSTRAINT DF_ComercialSolicitudCobranza_Estado DEFAULT ('PENDIENTE_COMERCIAL'),
        SaldoAlGenerar DECIMAL(18,2) NOT NULL CONSTRAINT DF_ComercialSolicitudCobranza_Saldo DEFAULT (0),
        GeneradaAutomaticamente BIT NOT NULL CONSTRAINT DF_ComercialSolicitudCobranza_Automatica DEFAULT (1),
        FechaGeneracion DATETIME NOT NULL CONSTRAINT DF_ComercialSolicitudCobranza_Fecha DEFAULT (GETDATE()),
        ComentarioComercial NVARCHAR(1500) NULL,
        UsuarioComercialId INT NULL,
        FechaEnvio DATETIME NULL,
        ComentarioCobranza NVARCHAR(1500) NULL,
        UsuarioCobranzaId INT NULL,
        FechaRespuesta DATETIME NULL,
        FechaActualizacion DATETIME NOT NULL CONSTRAINT DF_ComercialSolicitudCobranza_Actualizacion DEFAULT (GETDATE()),
        CONSTRAINT FK_ComercialSolicitudCobranza_Venta FOREIGN KEY (VentaId) REFERENCES dbo.GTCLIENTESSERVICIOS(sec)
    );

    CREATE INDEX IX_ComercialSolicitudCobranza_Estado
        ON dbo.ComercialSolicitudCobranza (Estado, FechaGeneracion, VentaId);
    CREATE UNIQUE INDEX UX_ComercialSolicitudCobranza_VentaActiva
        ON dbo.ComercialSolicitudCobranza (VentaId)
        WHERE Estado IN ('PENDIENTE_COMERCIAL','ENVIADA_COBRANZA','DEVUELTA_COMERCIAL','ACEPTADA');
END;
GO

IF OBJECT_ID('dbo.ComercialSolicitudCobranzaHistorial', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ComercialSolicitudCobranzaHistorial
    (
        IdHistorial INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ComercialSolicitudCobranzaHistorial PRIMARY KEY,
        SolicitudId INT NOT NULL,
        EstadoOrigen NVARCHAR(30) NULL,
        EstadoDestino NVARCHAR(30) NOT NULL,
        UsuarioId INT NULL,
        Comentario NVARCHAR(1500) NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_ComercialSolicitudCobranzaHistorial_Fecha DEFAULT (GETDATE()),
        CONSTRAINT FK_ComercialSolicitudCobranzaHistorial_Solicitud FOREIGN KEY (SolicitudId)
            REFERENCES dbo.ComercialSolicitudCobranza(IdSolicitud)
    );
    CREATE INDEX IX_ComercialSolicitudCobranzaHistorial_Solicitud
        ON dbo.ComercialSolicitudCobranzaHistorial (SolicitudId, FechaRegistro);
END;
GO
