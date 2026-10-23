-- Fases 5-6. Modelo autorizado por el usuario. SOLO ejecucion manual por el DBA.
-- No rellena instantaneas, documentos ni referencias de registros historicos.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID('dbo.GTLiquidacionDevolucion', 'U') IS NULL
        THROW 51120, 'Falta la estructura de liquidacion 20261021_002.', 1;
    IF COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','resolucionValidada') IS NULL
        THROW 51120, 'Falta la estructura de resolucion definitiva 20261024_001.', 1;

    IF OBJECT_ID('dbo.GTResolucionFinancieraValidada', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTResolucionFinancieraValidada
        (
            Id INT IDENTITY PRIMARY KEY,
            TramiteId INT NOT NULL UNIQUE REFERENCES dbo.GTSEGUIMIENTOTRAMITES(sec),
            OrdenId INT NULL REFERENCES dbo.GTORDENESDEVOLUCIONES(Id),
            VentaId INT NULL REFERENCES dbo.GTCLIENTESSERVICIOS(sec),
            NumeroResolucion NVARCHAR(100) NOT NULL,
            FechaResolucion DATETIME NOT NULL,
            Capital DECIMAL(18,2) NOT NULL,
            TotalConIntereses DECIMAL(18,2) NOT NULL,
            CompensacionSri DECIMAL(18,2) NOT NULL,
            NetoSri DECIMAL(18,2) NOT NULL,
            FormaPago NVARCHAR(50) NOT NULL,
            NumeroNotaCredito NVARCHAR(100) NULL,
            UsuarioValido INT NOT NULL REFERENCES dbo.Usuario(usu_secuencial),
            FechaValidacion DATETIME NOT NULL DEFAULT GETDATE(),
            CONSTRAINT CK_GTResolucionFinanciera_Montos CHECK
                (Capital>=0 AND TotalConIntereses>=Capital AND CompensacionSri>=0
                 AND CompensacionSri<=TotalConIntereses AND NetoSri>=0),
            CONSTRAINT CK_GTResolucionFinanciera_Modalidad CHECK
                (FormaPago IN ('BANCO','NOTA DE CREDITO','NO APLICA')),
            CONSTRAINT CK_GTResolucionFinanciera_Ncd CHECK
                (FormaPago<>'NOTA DE CREDITO' OR (NumeroNotaCredito IS NOT NULL AND LEN(LTRIM(RTRIM(NumeroNotaCredito)))>=3))
        );
    END;

    IF OBJECT_ID('dbo.GTLiquidacionDevolucionDocumento', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTLiquidacionDevolucionDocumento
        (
            Id INT IDENTITY PRIMARY KEY,
            LiquidacionId INT NOT NULL REFERENCES dbo.GTLiquidacionDevolucion(Id),
            TipoDocumento VARCHAR(30) NOT NULL,
            DocumentoHojaId INT NULL,
            NombreArchivo NVARCHAR(255) NOT NULL,
            RutaArchivo NVARCHAR(500) NOT NULL,
            HashSha256 CHAR(64) NOT NULL,
            HuellaFinanciera CHAR(64) NOT NULL,
            UsuarioRegistro INT NOT NULL REFERENCES dbo.Usuario(usu_secuencial),
            FechaRegistro DATETIME NOT NULL DEFAULT GETDATE(),
            UsuarioValida INT NOT NULL REFERENCES dbo.Usuario(usu_secuencial),
            FechaValidacion DATETIME NOT NULL DEFAULT GETDATE(),
            -- Clave compuesta para que las referencias nunca apunten a documentos de otra liquidacion.
            CONSTRAINT UQ_GTLiquidacionDocumento_Propietario UNIQUE (LiquidacionId, Id),
            CONSTRAINT CK_GTLiquidacionDocumento_Tipo CHECK
                (TipoDocumento IN ('HOJA_LIQUIDACION','ACEPTACION_FIRMADA','EVIDENCIA_ENDOSO')),
            CONSTRAINT CK_GTLiquidacionDocumento_Hoja CHECK
                ((TipoDocumento='ACEPTACION_FIRMADA' AND DocumentoHojaId IS NOT NULL)
                 OR (TipoDocumento<>'ACEPTACION_FIRMADA' AND DocumentoHojaId IS NULL)),
            CONSTRAINT FK_GTLiquidacionDocumento_Hoja FOREIGN KEY (LiquidacionId,DocumentoHojaId)
                REFERENCES dbo.GTLiquidacionDevolucionDocumento(LiquidacionId,Id)
        );
    END;

    IF COL_LENGTH('dbo.GTLiquidacionDevolucion','ResolucionValidadaId') IS NULL
        ALTER TABLE dbo.GTLiquidacionDevolucion ADD ResolucionValidadaId INT NULL;
    IF COL_LENGTH('dbo.GTLiquidacionDevolucion','HuellaFinanciera') IS NULL
        ALTER TABLE dbo.GTLiquidacionDevolucion ADD HuellaFinanciera CHAR(64) NULL;
    IF COL_LENGTH('dbo.GTLiquidacionDevolucion','HojaLiquidacionDocumentoId') IS NULL
        ALTER TABLE dbo.GTLiquidacionDevolucion ADD HojaLiquidacionDocumentoId INT NULL;
    IF COL_LENGTH('dbo.GTLiquidacionDevolucion','AceptacionFirmadaDocumentoId') IS NULL
        ALTER TABLE dbo.GTLiquidacionDevolucion ADD AceptacionFirmadaDocumentoId INT NULL;
    IF COL_LENGTH('dbo.GTLiquidacionDevolucion','EvidenciaEndosoDocumentoId') IS NULL
        ALTER TABLE dbo.GTLiquidacionDevolucion ADD EvidenciaEndosoDocumentoId INT NULL;

    -- SQL dinamico local evita compilar referencias a columnas que se agregan en este mismo lote.
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_GTLiquidacion_ResolucionValidada')
        EXEC(N'ALTER TABLE dbo.GTLiquidacionDevolucion WITH CHECK ADD CONSTRAINT FK_GTLiquidacion_ResolucionValidada
            FOREIGN KEY (ResolucionValidadaId) REFERENCES dbo.GTResolucionFinancieraValidada(Id)');
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_GTLiquidacion_Hoja')
        EXEC(N'ALTER TABLE dbo.GTLiquidacionDevolucion WITH CHECK ADD CONSTRAINT FK_GTLiquidacion_Hoja
            FOREIGN KEY (Id,HojaLiquidacionDocumentoId) REFERENCES dbo.GTLiquidacionDevolucionDocumento(LiquidacionId,Id)');
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_GTLiquidacion_AceptacionFirmada')
        EXEC(N'ALTER TABLE dbo.GTLiquidacionDevolucion WITH CHECK ADD CONSTRAINT FK_GTLiquidacion_AceptacionFirmada
            FOREIGN KEY (Id,AceptacionFirmadaDocumentoId) REFERENCES dbo.GTLiquidacionDevolucionDocumento(LiquidacionId,Id)');
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_GTLiquidacion_Endoso')
        EXEC(N'ALTER TABLE dbo.GTLiquidacionDevolucion WITH CHECK ADD CONSTRAINT FK_GTLiquidacion_Endoso
            FOREIGN KEY (Id,EvidenciaEndosoDocumentoId) REFERENCES dbo.GTLiquidacionDevolucionDocumento(LiquidacionId,Id)');
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
