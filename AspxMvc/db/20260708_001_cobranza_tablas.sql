IF OBJECT_ID('dbo.CobranzaDocumento', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaDocumento
    (
        IdDocumentoCartera INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        IdCliente INT NOT NULL,
        OrigenDocumento NVARCHAR(50) NOT NULL,
        IdOrigen INT NULL,
        NumeroDocumento NVARCHAR(100) NULL,
        FechaEmision DATE NULL,
        FechaVencimiento DATE NULL,
        MontoOriginal DECIMAL(18,2) NOT NULL CONSTRAINT DF_CobranzaDocumento_MontoOriginal DEFAULT (0),
        MontoPagado DECIMAL(18,2) NOT NULL CONSTRAINT DF_CobranzaDocumento_MontoPagado DEFAULT (0),
        SaldoPendiente DECIMAL(18,2) NOT NULL CONSTRAINT DF_CobranzaDocumento_SaldoPendiente DEFAULT (0),
        EstadoCobranza NVARCHAR(30) NOT NULL CONSTRAINT DF_CobranzaDocumento_Estado DEFAULT ('PENDIENTE'),
        ResponsableCobranzaId INT NULL,
        FechaUltimaGestion DATETIME NULL,
        PrioridadManual INT NULL,
        MotivoPrioridadManual NVARCHAR(300) NULL,
        ObservacionGeneral NVARCHAR(500) NULL,
        Activo BIT NOT NULL CONSTRAINT DF_CobranzaDocumento_Activo DEFAULT (1),
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_CobranzaDocumento_FechaRegistro DEFAULT (GETDATE()),
        UsuarioRegistro INT NULL,
        FechaActualizacion DATETIME NULL,
        UsuarioActualizacion INT NULL
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaDocumento_ClienteEstado' AND object_id = OBJECT_ID('dbo.CobranzaDocumento'))
BEGIN
    CREATE INDEX IX_CobranzaDocumento_ClienteEstado
        ON dbo.CobranzaDocumento (IdCliente, EstadoCobranza, Activo);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaDocumento_Responsable' AND object_id = OBJECT_ID('dbo.CobranzaDocumento'))
BEGIN
    CREATE INDEX IX_CobranzaDocumento_Responsable
        ON dbo.CobranzaDocumento (ResponsableCobranzaId, Activo);
END;
GO

IF OBJECT_ID('dbo.CobranzaPromesaPago', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaPromesaPago
    (
        IdPromesa INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        IdDocumentoCartera INT NULL,
        IdCliente INT NOT NULL,
        FechaPromesa DATE NOT NULL,
        MontoPrometido DECIMAL(18,2) NOT NULL,
        Estado NVARCHAR(30) NOT NULL CONSTRAINT DF_CobranzaPromesaPago_Estado DEFAULT ('PENDIENTE'),
        Observacion NVARCHAR(500) NULL,
        FechaCumplimiento DATETIME NULL,
        MotivoIncumplimiento NVARCHAR(300) NULL,
        IdPromesaAnterior INT NULL,
        UsuarioRegistro INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_CobranzaPromesaPago_FechaRegistro DEFAULT (GETDATE()),
        Activo BIT NOT NULL CONSTRAINT DF_CobranzaPromesaPago_Activo DEFAULT (1)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaPromesaPago_DocumentoEstado' AND object_id = OBJECT_ID('dbo.CobranzaPromesaPago'))
BEGIN
    CREATE INDEX IX_CobranzaPromesaPago_DocumentoEstado
        ON dbo.CobranzaPromesaPago (IdDocumentoCartera, Estado, Activo, FechaPromesa);
END;
GO

IF OBJECT_ID('dbo.CobranzaGestion', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaGestion
    (
        IdGestion INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        IdDocumentoCartera INT NULL,
        IdCliente INT NOT NULL,
        TipoGestion NVARCHAR(40) NOT NULL,
        Resultado NVARCHAR(40) NOT NULL,
        Observacion NVARCHAR(MAX) NULL,
        ProximaFechaGestion DATETIME NULL,
        EvidenciaUrl NVARCHAR(300) NULL,
        UsuarioGestion INT NULL,
        FechaGestion DATETIME NOT NULL CONSTRAINT DF_CobranzaGestion_FechaGestion DEFAULT (GETDATE())
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaGestion_DocumentoFecha' AND object_id = OBJECT_ID('dbo.CobranzaGestion'))
BEGIN
    CREATE INDEX IX_CobranzaGestion_DocumentoFecha
        ON dbo.CobranzaGestion (IdDocumentoCartera, FechaGestion DESC);
END;
GO

IF OBJECT_ID('dbo.CobranzaAcuerdoPago', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaAcuerdoPago
    (
        IdAcuerdo INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        IdCliente INT NOT NULL,
        IdDocumentoCartera INT NULL,
        MontoTotal DECIMAL(18,2) NOT NULL,
        MontoInicial DECIMAL(18,2) NOT NULL CONSTRAINT DF_CobranzaAcuerdoPago_MontoInicial DEFAULT (0),
        NumeroCuotas INT NOT NULL,
        FechaInicio DATE NULL,
        Estado NVARCHAR(30) NOT NULL CONSTRAINT DF_CobranzaAcuerdoPago_Estado DEFAULT ('ACTIVO'),
        Observacion NVARCHAR(500) NULL,
        UsuarioRegistro INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_CobranzaAcuerdoPago_FechaRegistro DEFAULT (GETDATE()),
        Activo BIT NOT NULL CONSTRAINT DF_CobranzaAcuerdoPago_Activo DEFAULT (1)
    );
END;
GO

IF OBJECT_ID('dbo.CobranzaAcuerdoPagoCuota', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaAcuerdoPagoCuota
    (
        IdCuota INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        IdAcuerdo INT NOT NULL,
        NumeroCuota INT NOT NULL,
        FechaVencimiento DATE NOT NULL,
        MontoCuota DECIMAL(18,2) NOT NULL,
        PagoRecibido DECIMAL(18,2) NOT NULL CONSTRAINT DF_CobranzaAcuerdoPagoCuota_PagoRecibido DEFAULT (0),
        Estado NVARCHAR(30) NOT NULL CONSTRAINT DF_CobranzaAcuerdoPagoCuota_Estado DEFAULT ('PENDIENTE'),
        FechaPago DATETIME NULL
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaAcuerdoPagoCuota_AcuerdoEstado' AND object_id = OBJECT_ID('dbo.CobranzaAcuerdoPagoCuota'))
BEGIN
    CREATE INDEX IX_CobranzaAcuerdoPagoCuota_AcuerdoEstado
        ON dbo.CobranzaAcuerdoPagoCuota (IdAcuerdo, Estado, FechaVencimiento);
END;
GO

IF OBJECT_ID('dbo.CobranzaRecordatorio', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaRecordatorio
    (
        IdRecordatorio INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        IdCliente INT NOT NULL,
        IdDocumentoCartera INT NULL,
        FechaRecordatorio DATETIME NOT NULL,
        Asunto NVARCHAR(200) NOT NULL,
        Descripcion NVARCHAR(500) NULL,
        Estado NVARCHAR(30) NOT NULL CONSTRAINT DF_CobranzaRecordatorio_Estado DEFAULT ('PENDIENTE'),
        UsuarioAsignado INT NULL,
        UsuarioRegistro INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_CobranzaRecordatorio_FechaRegistro DEFAULT (GETDATE()),
        Activo BIT NOT NULL CONSTRAINT DF_CobranzaRecordatorio_Activo DEFAULT (1)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaRecordatorio_FechaEstado' AND object_id = OBJECT_ID('dbo.CobranzaRecordatorio'))
BEGIN
    CREATE INDEX IX_CobranzaRecordatorio_FechaEstado
        ON dbo.CobranzaRecordatorio (FechaRecordatorio, Estado, UsuarioAsignado, Activo);
END;
GO

IF OBJECT_ID('dbo.CobranzaBitacora', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaBitacora
    (
        IdBitacora INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        EntidadAfectada NVARCHAR(50) NOT NULL,
        IdEntidad INT NULL,
        Accion NVARCHAR(50) NOT NULL,
        ValorAnterior NVARCHAR(MAX) NULL,
        ValorNuevo NVARCHAR(MAX) NULL,
        UsuarioId INT NULL,
        Fecha DATETIME NOT NULL CONSTRAINT DF_CobranzaBitacora_Fecha DEFAULT (GETDATE()),
        Observacion NVARCHAR(500) NULL
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaBitacora_EntidadFecha' AND object_id = OBJECT_ID('dbo.CobranzaBitacora'))
BEGIN
    CREATE INDEX IX_CobranzaBitacora_EntidadFecha
        ON dbo.CobranzaBitacora (EntidadAfectada, IdEntidad, Fecha DESC);
END;
GO

IF OBJECT_ID('dbo.CobranzaPrioridadConfig', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaPrioridadConfig
    (
        IdPrioridadConfig INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        CriterioCodigo NVARCHAR(50) NOT NULL,
        Descripcion NVARCHAR(200) NOT NULL,
        Peso DECIMAL(18,2) NOT NULL,
        Activo BIT NOT NULL CONSTRAINT DF_CobranzaPrioridadConfig_Activo DEFAULT (1),
        OrdenVisual INT NOT NULL CONSTRAINT DF_CobranzaPrioridadConfig_Orden DEFAULT (0)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_CobranzaPrioridadConfig_CriterioCodigo' AND object_id = OBJECT_ID('dbo.CobranzaPrioridadConfig'))
BEGIN
    CREATE UNIQUE INDEX UX_CobranzaPrioridadConfig_CriterioCodigo
        ON dbo.CobranzaPrioridadConfig (CriterioCodigo);
END;
GO

IF OBJECT_ID('dbo.usp_Cobranza_SincronizarDocumentos', 'P') IS NOT NULL
BEGIN
    DROP PROCEDURE dbo.usp_Cobranza_SincronizarDocumentos;
END;
GO

CREATE PROCEDURE dbo.usp_Cobranza_SincronizarDocumentos
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH Fuente AS
    (
        SELECT
            s.sec AS IdOrigen,
            ISNULL(s.idCliente, 0) AS IdCliente,
            'GTCLIENTESSERVICIOS' AS OrigenDocumento,
            COALESCE(NULLIF(LTRIM(RTRIM(s.proceso)), ''), CONCAT('VENTA-', s.sec)) AS NumeroDocumento,
            CAST(ISNULL(s.fechaVenta, s.fechaRegistro) AS DATE) AS FechaEmision,
            CAST(ISNULL(s.fechaEntrega, s.fechaVenta) AS DATE) AS FechaVencimiento,
            ISNULL(s.total, 0) AS MontoOriginal,
            ISNULL((SELECT SUM(ps.pago)
                    FROM dbo.GTPAGOSERVICIOS ps
                    WHERE ps.idServicio = s.sec
                    AND ISNULL(ps.estado, '') <> 'ELIMINADO'), 0) AS MontoPagado,
            CASE
                WHEN ISNULL(s.total, 0) - ISNULL(s.anticipo, 0) - ISNULL((SELECT SUM(ps.pago)
                    FROM dbo.GTPAGOSERVICIOS ps
                    WHERE ps.idServicio = s.sec
                    AND ISNULL(ps.estado, '') <> 'ELIMINADO'), 0) < 0 THEN 0
                ELSE ISNULL(s.total, 0) - ISNULL(s.anticipo, 0) - ISNULL((SELECT SUM(ps.pago)
                    FROM dbo.GTPAGOSERVICIOS ps
                    WHERE ps.idServicio = s.sec
                    AND ISNULL(ps.estado, '') <> 'ELIMINADO'), 0)
            END AS SaldoPendiente,
            ISNULL(s.estadoAprobado, 'PENDIENTE') AS EstadoAprobado,
            s.idVendedor1 AS ResponsableCobranzaId,
            s.observacionCoordinador
        FROM dbo.GTCLIENTESSERVICIOS s
        WHERE ISNULL(s.estado, '') <> 'ELIMINADO'
          AND UPPER(LTRIM(RTRIM(ISNULL(s.estado, '')))) <> 'COTIZACION'
          AND ISNULL(s.estadoProceso, 0) = 1
    )
    MERGE dbo.CobranzaDocumento AS destino
    USING Fuente AS origen
        ON destino.OrigenDocumento = origen.OrigenDocumento
       AND destino.IdOrigen = origen.IdOrigen
    WHEN MATCHED THEN
        UPDATE SET
            destino.IdCliente = origen.IdCliente,
            destino.NumeroDocumento = origen.NumeroDocumento,
            destino.FechaEmision = origen.FechaEmision,
            destino.FechaVencimiento = origen.FechaVencimiento,
            destino.MontoOriginal = origen.MontoOriginal,
            destino.MontoPagado = origen.MontoPagado,
            destino.SaldoPendiente = origen.SaldoPendiente,
            destino.Activo = 1,
            destino.ResponsableCobranzaId = COALESCE(destino.ResponsableCobranzaId, origen.ResponsableCobranzaId),
            destino.EstadoCobranza =
                CASE
                    WHEN origen.SaldoPendiente <= 0 THEN 'COBRADO_TOTAL'
                    WHEN EXISTS (SELECT 1 FROM dbo.CobranzaAcuerdoPago a
                                 WHERE a.IdDocumentoCartera = destino.IdDocumentoCartera
                                   AND a.Activo = 1
                                   AND a.Estado = 'INCUMPLIDO') THEN 'ACUERDO_INCUMPLIDO'
                    WHEN EXISTS (SELECT 1 FROM dbo.CobranzaAcuerdoPago a
                                 WHERE a.IdDocumentoCartera = destino.IdDocumentoCartera
                                   AND a.Activo = 1
                                   AND a.Estado = 'ACTIVO') THEN 'ACUERDO_ACTIVO'
                    WHEN EXISTS (SELECT 1 FROM dbo.CobranzaPromesaPago p
                                 WHERE p.IdDocumentoCartera = destino.IdDocumentoCartera
                                   AND p.Activo = 1
                                   AND p.Estado = 'INCUMPLIDA') THEN 'PROMESA_INCUMPLIDA'
                    WHEN EXISTS (SELECT 1 FROM dbo.CobranzaPromesaPago p
                                 WHERE p.IdDocumentoCartera = destino.IdDocumentoCartera
                                   AND p.Activo = 1
                                   AND p.Estado IN ('PENDIENTE', 'VIGENTE')) THEN 'PROMESA_ACTIVA'
                    WHEN origen.MontoPagado > 0 THEN 'COBRADO_PARCIAL'
                    ELSE 'PENDIENTE'
                END,
            destino.ObservacionGeneral = COALESCE(destino.ObservacionGeneral, origen.observacionCoordinador),
            destino.FechaActualizacion = GETDATE()
    WHEN NOT MATCHED BY TARGET AND origen.IdCliente > 0 THEN
        INSERT
        (
            IdCliente,
            OrigenDocumento,
            IdOrigen,
            NumeroDocumento,
            FechaEmision,
            FechaVencimiento,
            MontoOriginal,
            MontoPagado,
            SaldoPendiente,
            EstadoCobranza,
            ResponsableCobranzaId,
            ObservacionGeneral,
            UsuarioRegistro
        )
        VALUES
        (
            origen.IdCliente,
            origen.OrigenDocumento,
            origen.IdOrigen,
            origen.NumeroDocumento,
            origen.FechaEmision,
            origen.FechaVencimiento,
            origen.MontoOriginal,
            origen.MontoPagado,
            origen.SaldoPendiente,
            CASE
                WHEN origen.SaldoPendiente <= 0 THEN 'COBRADO_TOTAL'
                WHEN origen.MontoPagado > 0 THEN 'COBRADO_PARCIAL'
                ELSE 'PENDIENTE'
            END,
            origen.ResponsableCobranzaId,
            origen.observacionCoordinador,
            origen.ResponsableCobranzaId
        )
    WHEN NOT MATCHED BY SOURCE AND destino.OrigenDocumento = 'GTCLIENTESSERVICIOS' THEN
        UPDATE SET
            destino.Activo = 0,
            destino.FechaActualizacion = GETDATE();
END;
GO
