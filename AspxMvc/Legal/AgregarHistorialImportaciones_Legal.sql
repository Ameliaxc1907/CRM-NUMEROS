/*
===============================================================================
  Números - Área Legal
  Script incremental e idempotente para Historial y Reversión Segura de Importaciones
  Base de datos esperada: db_aab800_numerosasesores / db_aab800_numerosacesores
  (NO ejecutar en otras bases; revisión previa requerida)
===============================================================================
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() NOT IN (N'db_aab800_numerosasesores', N'db_aab800_numerosacesores')
BEGIN
    DECLARE @dbActual NVARCHAR(128) = DB_NAME();
    RAISERROR(N'Ejecución bloqueada: este script solo puede ejecutarse en db_aab800_numerosasesores (base actual: %s).', 16, 1, @dbActual);
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.LegalImportacionLotes', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LegalImportacionLotes (
            LoteId            INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
            Modulo            NVARCHAR(40)  NOT NULL,
            NombreArchivo     NVARCHAR(260) NOT NULL,
            Usuario           NVARCHAR(120) NOT NULL,
            FechaImportacion  DATETIME      NOT NULL CONSTRAINT DF_LegalImpLotes_Fec DEFAULT (DATEADD(hour, -5, GETUTCDATE())),
            Estado            NVARCHAR(20)  NOT NULL CONSTRAINT DF_LegalImpLotes_Est DEFAULT ('ACTIVO'),
            ResumenTexto      NVARCHAR(500) NULL,
            UsuarioReversion  NVARCHAR(120) NULL,
            FechaReversion    DATETIME      NULL,
            MotivoReversion   NVARCHAR(400) NULL
        );
    END;

    IF OBJECT_ID('dbo.LegalImportacionLoteItems', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LegalImportacionLoteItems (
            ItemId            INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
            LoteId            INT           NOT NULL,
            TablaDestino      NVARCHAR(80)  NOT NULL,
            RegistroId        INT           NOT NULL,
            HashInicial       NVARCHAR(64)  NOT NULL,
            DatosPrevios      NVARCHAR(200) NULL,
            OrdenBorrado      INT           NOT NULL CONSTRAINT DF_LegalImpItems_Ord DEFAULT (10),
            FechaCreacion     DATETIME      NOT NULL CONSTRAINT DF_LegalImpItems_Fec DEFAULT (DATEADD(hour, -5, GETUTCDATE())),
            CONSTRAINT FK_LegalImpItems_Lote FOREIGN KEY (LoteId)
                REFERENCES dbo.LegalImportacionLotes (LoteId)
        );
    END;

    IF COL_LENGTH('dbo.LegalImportacionLoteItems', 'DatosPrevios') IS NULL
        ALTER TABLE dbo.LegalImportacionLoteItems ADD DatosPrevios NVARCHAR(200) NULL;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LegalImpItems_LoteOrden' AND object_id = OBJECT_ID('dbo.LegalImportacionLoteItems'))
        CREATE INDEX IX_LegalImpItems_LoteOrden ON dbo.LegalImportacionLoteItems (LoteId, OrdenBorrado);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LegalImpItems_TablaReg' AND object_id = OBJECT_ID('dbo.LegalImportacionLoteItems'))
        CREATE INDEX IX_LegalImpItems_TablaReg ON dbo.LegalImportacionLoteItems (TablaDestino, RegistroId);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
