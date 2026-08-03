SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.GTSERVICIOSLINEA
        WHERE UPPER(LTRIM(RTRIM(idLinea))) IN ('LEGAL', 'LEGALES')
    )
    BEGIN
        INSERT INTO dbo.GTSERVICIOSLINEA (idLinea, descripcion, estado)
        VALUES ('LEGAL', 'LEGAL', 1);
    END;

    DECLARE @ServiciosLegales TABLE
    (
        Nombre NVARCHAR(120) NOT NULL
    );

    INSERT INTO @ServiciosLegales (Nombre)
    VALUES
        (N'DEMANDA'),
        (N'ASESORÍA LEGAL'),
        (N'CONSULTA LEGAL'),
        (N'TRÁMITE LEGAL'),
        (N'CONTRATOS');

    INSERT INTO dbo.GTSERVICIOS
    (
        descripcion,
        linea,
        general,
        periodico,
        devolucion,
        anioDesde,
        mesDesde,
        anioHasta,
        mesHasta
    )
    SELECT
        catalogo.Nombre,
        'LEGAL',
        1,
        0,
        0,
        0,
        0,
        0,
        0
    FROM @ServiciosLegales AS catalogo
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.GTSERVICIOS AS servicio
        WHERE LTRIM(RTRIM(servicio.descripcion)) COLLATE Latin1_General_CI_AI =
              catalogo.Nombre COLLATE Latin1_General_CI_AI
          AND UPPER(LTRIM(RTRIM(servicio.linea))) IN ('LEGAL', 'LEGALES')
    );

    -- Conserva un único registro por servicio sin perder referencias históricas.
    -- Las variantes repetidas (por ejemplo ASESORIA/ASESORÍA) se archivan cambiando
    -- únicamente su línea; no se eliminan ni se modifican ventas ya registradas.
    DECLARE @ServiciosLegalesConservar TABLE
    (
        Nombre NVARCHAR(120) NOT NULL,
        IdServicio INT NOT NULL PRIMARY KEY
    );

    INSERT INTO @ServiciosLegalesConservar (Nombre, IdServicio)
    SELECT
        catalogo.Nombre,
        MIN(servicio.idServicio)
    FROM @ServiciosLegales AS catalogo
    INNER JOIN dbo.GTSERVICIOS AS servicio
        ON LTRIM(RTRIM(servicio.descripcion)) COLLATE Latin1_General_CI_AI =
           catalogo.Nombre COLLATE Latin1_General_CI_AI
    WHERE UPPER(LTRIM(RTRIM(servicio.linea))) IN ('LEGAL', 'LEGALES')
    GROUP BY catalogo.Nombre;

    UPDATE servicio
    SET
        servicio.descripcion = conservar.Nombre,
        servicio.linea = 'LEGAL'
    FROM dbo.GTSERVICIOS AS servicio
    INNER JOIN @ServiciosLegalesConservar AS conservar
        ON conservar.IdServicio = servicio.idServicio;

    UPDATE servicio
    SET servicio.linea = 'LEGAL_ARCHIVO'
    FROM dbo.GTSERVICIOS AS servicio
    WHERE UPPER(LTRIM(RTRIM(servicio.linea))) IN ('LEGAL', 'LEGALES')
      AND NOT EXISTS
      (
          SELECT 1
          FROM @ServiciosLegalesConservar AS conservar
          WHERE conservar.IdServicio = servicio.idServicio
      );

    IF OBJECT_ID('dbo.GTCLIENTESSERVICIOSLEGAL', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GTCLIENTESSERVICIOSLEGAL
        (
            IdClienteServicio INT NOT NULL,
            AreaServicio NVARCHAR(80) NOT NULL,
            Prioridad NVARCHAR(20) NOT NULL,
            RecargoPorcentaje DECIMAL(5, 2) NOT NULL,
            ResponsableLegal NVARCHAR(80) NOT NULL,
            OtroAbogado NVARCHAR(160) NULL,
            FechaLegal DATE NOT NULL,
            TipoCosto NVARCHAR(60) NOT NULL,
            FechaRegistro DATETIME NOT NULL CONSTRAINT DF_GTCLIENTESSERVICIOSLEGAL_FechaRegistro DEFAULT (GETDATE()),
            FechaActualizacion DATETIME NOT NULL CONSTRAINT DF_GTCLIENTESSERVICIOSLEGAL_FechaActualizacion DEFAULT (GETDATE()),

            CONSTRAINT PK_GTCLIENTESSERVICIOSLEGAL PRIMARY KEY (IdClienteServicio),
            CONSTRAINT FK_GTCLIENTESSERVICIOSLEGAL_VENTA FOREIGN KEY (IdClienteServicio)
                REFERENCES dbo.GTCLIENTESSERVICIOS (sec),
            CONSTRAINT CK_GTCLIENTESSERVICIOSLEGAL_Area CHECK
                (AreaServicio IN
                (
                    'TRIBUTARIO', 'LABORAL', 'CIVIL', 'SOCIETARIO', 'ADMINISTRATIVO', 'MUNICIPAL',
                    'CONTRATACION_PUBLICA', 'PROPIEDAD_INTELECTUAL', 'CONSTITUCIONAL', 'FAMILIA',
                    'PENAL_TRIBUTARIO', 'OTRO'
                )),
            CONSTRAINT CK_GTCLIENTESSERVICIOSLEGAL_Prioridad CHECK
                (Prioridad IN ('NORMAL', 'ALTA', 'URGENTE')),
            CONSTRAINT CK_GTCLIENTESSERVICIOSLEGAL_Recargo CHECK
                (
                    (Prioridad = 'NORMAL' AND RecargoPorcentaje = 0) OR
                    (Prioridad = 'ALTA' AND RecargoPorcentaje = 25) OR
                    (Prioridad = 'URGENTE' AND RecargoPorcentaje = 50)
                ),
            CONSTRAINT CK_GTCLIENTESSERVICIOSLEGAL_Responsable CHECK
                (ResponsableLegal IN ('JEANNETH_JARA', 'DIANA_TIMBILA', 'OTRO')),
            CONSTRAINT CK_GTCLIENTESSERVICIOSLEGAL_OtroAbogado CHECK
                (
                    (ResponsableLegal <> 'OTRO' AND OtroAbogado IS NULL) OR
                    (ResponsableLegal = 'OTRO' AND LEN(LTRIM(RTRIM(OtroAbogado))) > 0)
                ),
            CONSTRAINT CK_GTCLIENTESSERVICIOSLEGAL_TipoCosto CHECK
                (TipoCosto IN ('HONORARIOS_PROFESIONALES', 'GASTOS_PROCESALES', 'OTROS_GASTOS'))
        );

        CREATE INDEX IX_GTCLIENTESSERVICIOSLEGAL_Prioridad
            ON dbo.GTCLIENTESSERVICIOSLEGAL (Prioridad, FechaLegal);

        CREATE INDEX IX_GTCLIENTESSERVICIOSLEGAL_Responsable
            ON dbo.GTCLIENTESSERVICIOSLEGAL (ResponsableLegal, FechaLegal);
    END;

    -- Compatibilidad con una ejecución preliminar de esta migración:
    -- el área es la clasificación solicitada y no existe un subservicio separado.
    IF COL_LENGTH('dbo.GTCLIENTESSERVICIOSLEGAL', 'Subservicio') IS NOT NULL
        ALTER TABLE dbo.GTCLIENTESSERVICIOSLEGAL DROP COLUMN Subservicio;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
