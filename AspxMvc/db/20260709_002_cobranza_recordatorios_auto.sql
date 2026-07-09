IF COL_LENGTH('dbo.CobranzaRecordatorio', 'EsAutomatico') IS NULL
BEGIN
    ALTER TABLE dbo.CobranzaRecordatorio
    ADD EsAutomatico BIT NOT NULL CONSTRAINT DF_CobranzaRecordatorio_EsAutomatico DEFAULT (0);
END;
GO

IF COL_LENGTH('dbo.CobranzaRecordatorio', 'CodigoRegla') IS NULL
BEGIN
    ALTER TABLE dbo.CobranzaRecordatorio
    ADD CodigoRegla NVARCHAR(50) NULL;
END;
GO

IF COL_LENGTH('dbo.CobranzaRecordatorio', 'Prioridad') IS NULL
BEGIN
    ALTER TABLE dbo.CobranzaRecordatorio
    ADD Prioridad NVARCHAR(20) NULL;
END;
GO

IF COL_LENGTH('dbo.CobranzaRecordatorio', 'EntidadOrigen') IS NULL
BEGIN
    ALTER TABLE dbo.CobranzaRecordatorio
    ADD EntidadOrigen NVARCHAR(40) NULL;
END;
GO

IF COL_LENGTH('dbo.CobranzaRecordatorio', 'IdEntidadOrigen') IS NULL
BEGIN
    ALTER TABLE dbo.CobranzaRecordatorio
    ADD IdEntidadOrigen INT NULL;
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CobranzaRecordatorio_Automatico' AND object_id = OBJECT_ID('dbo.CobranzaRecordatorio'))
BEGIN
    CREATE INDEX IX_CobranzaRecordatorio_Automatico
        ON dbo.CobranzaRecordatorio (EsAutomatico, CodigoRegla, EntidadOrigen, IdEntidadOrigen, Estado, Activo, FechaRecordatorio);
END;
GO

IF OBJECT_ID('dbo.CobranzaConfiguracionRecordatorio', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaConfiguracionRecordatorio
    (
        IdConfiguracion INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        CodigoRegla NVARCHAR(50) NOT NULL,
        Descripcion NVARCHAR(200) NOT NULL,
        DiasReferencia INT NOT NULL CONSTRAINT DF_CobranzaConfiguracionRecordatorio_Dias DEFAULT (0),
        HoraRecordatorio TIME NULL,
        Prioridad NVARCHAR(20) NOT NULL CONSTRAINT DF_CobranzaConfiguracionRecordatorio_Prioridad DEFAULT ('MEDIA'),
        Activo BIT NOT NULL CONSTRAINT DF_CobranzaConfiguracionRecordatorio_Activo DEFAULT (1),
        UsuarioConfigura INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_CobranzaConfiguracionRecordatorio_Fecha DEFAULT (GETDATE())
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_CobranzaConfiguracionRecordatorio_CodigoRegla' AND object_id = OBJECT_ID('dbo.CobranzaConfiguracionRecordatorio'))
BEGIN
    CREATE UNIQUE INDEX UX_CobranzaConfiguracionRecordatorio_CodigoRegla
        ON dbo.CobranzaConfiguracionRecordatorio (CodigoRegla);
END;
GO

IF OBJECT_ID('dbo.CobranzaPlantillaCorreo', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CobranzaPlantillaCorreo
    (
        IdPlantilla INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        CodigoPlantilla NVARCHAR(50) NOT NULL,
        TipoPlantilla NVARCHAR(50) NOT NULL,
        Asunto NVARCHAR(200) NOT NULL,
        Cuerpo NVARCHAR(MAX) NOT NULL,
        Activo BIT NOT NULL CONSTRAINT DF_CobranzaPlantillaCorreo_Activo DEFAULT (1),
        FechaCreacion DATETIME NOT NULL CONSTRAINT DF_CobranzaPlantillaCorreo_Fecha DEFAULT (GETDATE())
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_CobranzaPlantillaCorreo_CodigoPlantilla' AND object_id = OBJECT_ID('dbo.CobranzaPlantillaCorreo'))
BEGIN
    CREATE UNIQUE INDEX UX_CobranzaPlantillaCorreo_CodigoPlantilla
        ON dbo.CobranzaPlantillaCorreo (CodigoPlantilla);
END;
GO

MERGE dbo.CobranzaConfiguracionRecordatorio AS destino
USING
(
    SELECT 'PROMESA_HOY' AS CodigoRegla, 'Promesa de pago vence hoy' AS Descripcion, 0 AS DiasReferencia, CAST('08:30:00' AS TIME) AS HoraRecordatorio, 'ALTA' AS Prioridad
    UNION ALL SELECT 'PROMESA_INCUMPLIDA', 'Promesa de pago incumplida', 0, CAST('09:00:00' AS TIME), 'CRITICA'
    UNION ALL SELECT 'FACTURA_PROXIMA', 'Factura proxima a vencer', 1, CAST('08:00:00' AS TIME), 'MEDIA'
    UNION ALL SELECT 'SIN_GESTION', 'Caso sin gestion reciente', 7, CAST('10:00:00' AS TIME), 'ALTA'
    UNION ALL SELECT 'ACUERDO_PROXIMO', 'Cuota de acuerdo proxima a vencer', 2, CAST('08:15:00' AS TIME), 'ALTA'
) AS origen
ON destino.CodigoRegla = origen.CodigoRegla
WHEN MATCHED THEN
    UPDATE SET
        destino.Descripcion = origen.Descripcion,
        destino.DiasReferencia = origen.DiasReferencia,
        destino.HoraRecordatorio = origen.HoraRecordatorio,
        destino.Prioridad = origen.Prioridad,
        destino.Activo = 1
WHEN NOT MATCHED THEN
    INSERT (CodigoRegla, Descripcion, DiasReferencia, HoraRecordatorio, Prioridad, Activo)
    VALUES (origen.CodigoRegla, origen.Descripcion, origen.DiasReferencia, origen.HoraRecordatorio, origen.Prioridad, 1);
GO

MERGE dbo.CobranzaPlantillaCorreo AS destino
USING
(
    SELECT 'PROMESA_HOY' AS CodigoPlantilla, 'COBRANZA' AS TipoPlantilla, 'Promesa de pago para hoy' AS Asunto,
           'El cliente {CLIENTE} tiene una promesa de pago pendiente para hoy en el documento {DOCUMENTO} por {MONTO}.' AS Cuerpo
    UNION ALL SELECT 'PROMESA_INCUMPLIDA', 'COBRANZA', 'Promesa de pago incumplida',
           'La promesa del cliente {CLIENTE} en el documento {DOCUMENTO} se marco como incumplida. Saldo pendiente actual: {SALDO}.'
    UNION ALL SELECT 'FACTURA_PROXIMA', 'COBRANZA', 'Factura proxima a vencer',
           'El documento {DOCUMENTO} del cliente {CLIENTE} vence el {FECHA}. Saldo pendiente: {SALDO}.'
    UNION ALL SELECT 'SIN_GESTION', 'COBRANZA', 'Caso sin gestion reciente',
           'El documento {DOCUMENTO} del cliente {CLIENTE} no registra gestion reciente. Ultima gestion: {FECHA}.'
    UNION ALL SELECT 'ACUERDO_PROXIMO', 'COBRANZA', 'Cuota de acuerdo proxima a vencer',
           'La cuota del acuerdo del cliente {CLIENTE} vence el {FECHA}. Documento asociado: {DOCUMENTO}.'
) AS origen
ON destino.CodigoPlantilla = origen.CodigoPlantilla
WHEN MATCHED THEN
    UPDATE SET
        destino.TipoPlantilla = origen.TipoPlantilla,
        destino.Asunto = origen.Asunto,
        destino.Cuerpo = origen.Cuerpo,
        destino.Activo = 1
WHEN NOT MATCHED THEN
    INSERT (CodigoPlantilla, TipoPlantilla, Asunto, Cuerpo, Activo)
    VALUES (origen.CodigoPlantilla, origen.TipoPlantilla, origen.Asunto, origen.Cuerpo, 1);
GO
