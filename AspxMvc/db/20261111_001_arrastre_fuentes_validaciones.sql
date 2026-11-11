-- Persistencia de las fuentes y de la validacion del asesor. No modifica importes ni aprobaciones existentes.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.GTArrastreIvaComprobante', 'U') IS NULL
    THROW 50001, 'Falta la tabla GTArrastreIvaComprobante.', 1;
IF OBJECT_ID('dbo.GTArrastreIvaConciliacion', 'U') IS NULL
    THROW 50002, 'Falta la tabla GTArrastreIvaConciliacion.', 1;

IF COL_LENGTH('dbo.GTArrastreIvaComprobante', 'OrigenDato') IS NULL
    ALTER TABLE dbo.GTArrastreIvaComprobante ADD OrigenDato VARCHAR(30) NULL;
IF COL_LENGTH('dbo.GTArrastreIvaComprobante', 'ExisteEnXml') IS NULL
    ALTER TABLE dbo.GTArrastreIvaComprobante ADD ExisteEnXml BIT NOT NULL CONSTRAINT DF_ArrastreFuenteXml DEFAULT 0;
IF COL_LENGTH('dbo.GTArrastreIvaComprobante', 'ExisteEnLevantamientoSri') IS NULL
    ALTER TABLE dbo.GTArrastreIvaComprobante ADD ExisteEnLevantamientoSri BIT NOT NULL CONSTRAINT DF_ArrastreFuenteSri DEFAULT 0;
IF COL_LENGTH('dbo.GTArrastreIvaComprobante', 'ExisteEnPdf') IS NULL
    ALTER TABLE dbo.GTArrastreIvaComprobante ADD ExisteEnPdf BIT NOT NULL CONSTRAINT DF_ArrastreFuentePdf DEFAULT 0;
IF COL_LENGTH('dbo.GTArrastreIvaComprobante', 'ValorRetenidoXml') IS NULL
    ALTER TABLE dbo.GTArrastreIvaComprobante ADD ValorRetenidoXml DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.GTArrastreIvaComprobante', 'ValorRetenidoSri') IS NULL
    ALTER TABLE dbo.GTArrastreIvaComprobante ADD ValorRetenidoSri DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.GTArrastreIvaComprobante', 'ValorRetenidoPdf') IS NULL
    ALTER TABLE dbo.GTArrastreIvaComprobante ADD ValorRetenidoPdf DECIMAL(18,2) NULL;
IF COL_LENGTH('dbo.GTArrastreIvaComprobante', 'DiferenciaValorSriVsXml') IS NULL
    ALTER TABLE dbo.GTArrastreIvaComprobante ADD DiferenciaValorSriVsXml DECIMAL(18,2) NOT NULL CONSTRAINT DF_ArrastreFuenteDiferencia DEFAULT 0;
IF COL_LENGTH('dbo.GTArrastreIvaComprobante', 'ObservacionesAuditoria') IS NULL
    ALTER TABLE dbo.GTArrastreIvaComprobante ADD ObservacionesAuditoria NVARCHAR(2000) NULL;
IF COL_LENGTH('dbo.GTArrastreIvaConciliacion', 'HashFuentes') IS NULL
    ALTER TABLE dbo.GTArrastreIvaConciliacion ADD HashFuentes VARCHAR(64) NULL;
IF COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'DetalleCasillasJson') IS NULL
    ALTER TABLE dbo.GTArrastreIvaPeriodo ADD DetalleCasillasJson NVARCHAR(MAX) NULL;
IF COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'RucContribuyente') IS NULL
    ALTER TABLE dbo.GTArrastreIvaPeriodo ADD RucContribuyente VARCHAR(13) NULL;
IF COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'RazonSocialContribuyente') IS NULL
    ALTER TABLE dbo.GTArrastreIvaPeriodo ADD RazonSocialContribuyente NVARCHAR(250) NULL;
IF COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'ArchivoOrigen') IS NULL
    ALTER TABLE dbo.GTArrastreIvaPeriodo ADD ArchivoOrigen NVARCHAR(250) NULL;
IF COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'SaldoInicialManual') IS NULL
    ALTER TABLE dbo.GTArrastreIvaPeriodo ADD SaldoInicialManual DECIMAL(18,2) NULL;

COMMIT TRANSACTION;
