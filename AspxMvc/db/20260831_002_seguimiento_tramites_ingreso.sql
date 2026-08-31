SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID('dbo.sp_GTSEGUIMIENTOTRAMITES_Crear', 'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_GTSEGUIMIENTOTRAMITES_Crear;
GO

CREATE PROCEDURE dbo.sp_GTSEGUIMIENTOTRAMITES_Crear
    @idCliente INT,
    @idServicio INT = NULL,
    @idOportunidad INT = NULL,
    @nombreRazonSocial NVARCHAR(250) = NULL,
    @tipoTramite NVARCHAR(250),
    @detalle NVARCHAR(MAX) = NULL,
    @valorSolicitado DECIMAL(18,2),
    @tramiteNum NVARCHAR(100),
    @comisionista NVARCHAR(200) = NULL,
    @tasa DECIMAL(18,6) = NULL,
    @tasaExito DECIMAL(18,6) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @tramiteNum = LTRIM(RTRIM(ISNULL(@tramiteNum,'')));
    SET @tipoTramite = LTRIM(RTRIM(ISNULL(@tipoTramite,'')));
    SET @nombreRazonSocial = NULLIF(LTRIM(RTRIM(ISNULL(@nombreRazonSocial,''))), '');

    IF @idCliente <= 0
        THROW 51001, 'El cliente es obligatorio para ingresar el trámite a seguimiento.', 1;

    IF @tramiteNum = ''
        THROW 51002, 'El número de trámite es obligatorio.', 1;

    IF @tipoTramite = ''
        THROW 51003, 'El tipo de trámite es obligatorio.', 1;

    IF @valorSolicitado IS NULL OR @valorSolicitado < 0
        THROW 51004, 'El valor a solicitar es obligatorio y no puede ser negativo.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.CLIENTES WHERE codCliente = @idCliente)
        THROW 51005, 'El cliente indicado no existe en CLIENTES.', 1;

    IF EXISTS (SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITES WHERE tramiteNum = @tramiteNum AND activo = 1)
        THROW 51006, 'El número de trámite ya se encuentra activo en Seguimiento de Trámites.', 1;

    IF @nombreRazonSocial IS NULL
        SELECT @nombreRazonSocial = nombreRazonSocial
        FROM dbo.CLIENTES
        WHERE codCliente = @idCliente;

    DECLARE @fechaIngreso DATETIME = GETDATE();

    INSERT INTO dbo.GTSEGUIMIENTOTRAMITES
    (
        idCliente,idServicio,idOportunidad,nombreRazonSocial,tipoTramite,detalle,
        valorSolicitado,fechaIngreso,tramiteNum,estadoCrm,fechaEstimadaVencimiento,
        comisionista,mesAnioIngreso,tasa,tasaExito
    )
    VALUES
    (
        @idCliente,@idServicio,@idOportunidad,@nombreRazonSocial,@tipoTramite,@detalle,
        @valorSolicitado,@fechaIngreso,@tramiteNum,'EN_SEGUIMIENTO',
        dbo.fn_GT_SumarDiasLaborables(@fechaIngreso,120),
        @comisionista,UPPER(LEFT(DATENAME(MONTH,@fechaIngreso),3)) + ' ' + CONVERT(VARCHAR(4),YEAR(@fechaIngreso)),
        @tasa,@tasaExito
    );

    DECLARE @sec INT = SCOPE_IDENTITY();

    INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
    VALUES(@sec,'INGRESO','Trámite ingresado al módulo de Seguimiento de Trámites.');

    SELECT @sec AS sec,
           'TRM-' + RIGHT('000000' + CONVERT(VARCHAR(12),@sec),6) AS nroProceso;
END;
GO
