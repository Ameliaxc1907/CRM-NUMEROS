SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/*
Cuenta lunes-viernes sin depender de SET DATEFIRST.
Los feriados nacionales pueden incorporarse después mediante una tabla calendario.
*/
IF OBJECT_ID('dbo.fn_GT_SumarDiasLaborables', 'FN') IS NULL
    EXEC('CREATE FUNCTION dbo.fn_GT_SumarDiasLaborables(@fecha DATETIME, @dias INT)
    RETURNS DATETIME
    AS
    BEGIN
        DECLARE @resultado DATETIME = @fecha;
        DECLARE @agregados INT = 0;
        WHILE @agregados < @dias
        BEGIN
            SET @resultado = DATEADD(DAY, 1, @resultado);
            IF ((DATEDIFF(DAY, CONVERT(DATETIME,''19000101'',112), @resultado) % 7) + 7) % 7 NOT IN (5,6)
                SET @agregados = @agregados + 1;
        END;
        RETURN @resultado;
    END');
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITES', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTSEGUIMIENTOTRAMITES
        (
            sec INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTSEGUIMIENTOTRAMITES PRIMARY KEY,
            idCliente INT NOT NULL,
            idServicio INT NULL,
            idOportunidad INT NULL,
            nombreRazonSocial NVARCHAR(250) NOT NULL,
            tipoTramite NVARCHAR(250) NOT NULL,
            detalle NVARCHAR(MAX) NULL,
            valorSolicitado DECIMAL(18,2) NOT NULL,
            fechaIngreso DATETIME NOT NULL CONSTRAINT DF_GTSEGUIMIENTOTRAMITES_fechaIngreso DEFAULT(GETDATE()),
            tramiteNum NVARCHAR(100) NOT NULL,
            estadoSri NVARCHAR(100) NULL,
            estadoCrm NVARCHAR(50) NOT NULL CONSTRAINT DF_GTSEGUIMIENTOTRAMITES_estadoCrm DEFAULT('EN_SEGUIMIENTO'),
            nroProvidencia NVARCHAR(150) NULL,
            pdfProvidencia NVARCHAR(1000) NULL,
            fechaLimite DATETIME NULL,
            fechaIngresoSri DATETIME NULL,
            nroContestacion NVARCHAR(150) NULL,
            pdfContestacion NVARCHAR(1000) NULL,
            fechaContestacion DATETIME NULL,
            valorAprobado DECIMAL(18,2) NULL,
            valorAprobadoIntereses DECIMAL(18,2) NULL,
            idFormaPago INT NULL,
            formaPago NVARCHAR(150) NULL,
            fechaAcreditacionFinal DATETIME NULL,
            fechaEstimadaVencimiento DATETIME NULL,
            mesAprobacion NVARCHAR(30) NULL,
            comisionista NVARCHAR(200) NULL,
            mesAnioIngreso NVARCHAR(50) NULL,
            tasa DECIMAL(18,6) NULL,
            tasaExito DECIMAL(18,6) NULL,
            tasaVenta AS (CASE WHEN tasa IS NULL OR tasaExito IS NULL THEN NULL ELSE tasa * tasaExito END) PERSISTED,
            ventaPronosticada AS (CASE WHEN tasa IS NULL OR tasaExito IS NULL THEN NULL ELSE valorSolicitado * (tasa * tasaExito) END) PERSISTED,
            ventaAproximada AS (CASE WHEN valorAprobado IS NULL OR tasa IS NULL OR tasaExito IS NULL THEN NULL ELSE valorAprobado * (tasa * tasaExito) END) PERSISTED,
            ultimaRevision DATETIME NULL,
            ultimaRevisionExitosa DATETIME NULL,
            ultimoError NVARCHAR(1000) NULL,
            intentosFallidos INT NOT NULL CONSTRAINT DF_GTSEGUIMIENTOTRAMITES_intentos DEFAULT(0),
            activo BIT NOT NULL CONSTRAINT DF_GTSEGUIMIENTOTRAMITES_activo DEFAULT(1),
            fechaCreacion DATETIME NOT NULL CONSTRAINT DF_GTSEGUIMIENTOTRAMITES_fechaCreacion DEFAULT(GETDATE()),
            fechaActualizacion DATETIME NOT NULL CONSTRAINT DF_GTSEGUIMIENTOTRAMITES_fechaActualizacion DEFAULT(GETDATE())
        );

        CREATE UNIQUE INDEX UX_GTSEGUIMIENTOTRAMITES_tramiteNum
            ON dbo.GTSEGUIMIENTOTRAMITES(tramiteNum)
            WHERE activo = 1;

        CREATE INDEX IX_GTSEGUIMIENTOTRAMITES_revision
            ON dbo.GTSEGUIMIENTOTRAMITES(activo, estadoCrm, ultimaRevision);

        CREATE INDEX IX_GTSEGUIMIENTOTRAMITES_cliente
            ON dbo.GTSEGUIMIENTOTRAMITES(idCliente);
    END;

    IF OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITESLOG', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTSEGUIMIENTOTRAMITESLOG
        (
            sec BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GTSEGUIMIENTOTRAMITESLOG PRIMARY KEY,
            idSeguimiento INT NOT NULL,
            fecha DATETIME NOT NULL CONSTRAINT DF_GTSEGUIMIENTOTRAMITESLOG_fecha DEFAULT(GETDATE()),
            tipo NVARCHAR(40) NOT NULL,
            estadoAnterior NVARCHAR(100) NULL,
            estadoNuevo NVARCHAR(100) NULL,
            mensaje NVARCHAR(1500) NULL,
            detalleTecnico NVARCHAR(MAX) NULL,
            CONSTRAINT FK_GTSEGUIMIENTOTRAMITESLOG_seguimiento FOREIGN KEY(idSeguimiento)
                REFERENCES dbo.GTSEGUIMIENTOTRAMITES(sec)
        );

        CREATE INDEX IX_GTSEGUIMIENTOTRAMITESLOG_seguimiento_fecha
            ON dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento, fecha DESC);
    END;

    UPDATE dbo.GTSEGUIMIENTOTRAMITES
    SET fechaEstimadaVencimiento = dbo.fn_GT_SumarDiasLaborables(fechaIngreso, 120)
    WHERE fechaEstimadaVencimiento IS NULL;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
