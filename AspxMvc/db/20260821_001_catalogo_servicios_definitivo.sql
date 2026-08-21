SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Catalogo TABLE
    (
        Nombre VARCHAR(50) NOT NULL PRIMARY KEY,
        Linea VARCHAR(50) NOT NULL
    );

    INSERT INTO @Catalogo (Nombre, Linea)
    VALUES
        ('ANEXO GASTOS PERSONALES', 'TRIBUTARIA'),
        ('ANEXO PATRIMONIAL', 'TRIBUTARIA'),
        ('ANEXO RELACION DEPENDENCIA', 'TRIBUTARIA'),
        ('ASESORIA TRIBUTARIA', 'TRIBUTARIA'),
        ('DIAGNOSTICO TRIBUITARIO INTELIGENTE', 'TRIBUTARIA'),
        ('PLANIFICACION TRIBUTARIA', 'TRIBUTARIA'),
        ('ACTUALIZACION RUC', 'TRIBUTARIA'),
        ('DECLARACION DE HERENCIAS', 'TRIBUTARIA'),
        ('DECLARACION IVA', 'TRIBUTARIA'),
        ('DECLARACION RENTA', 'TRIBUTARIA'),
        ('OTRAS DECLARACIONES', 'TRIBUTARIA'),
        ('DEVOLUCION IVA DISCAPACITADOS', 'TRIBUTARIA'),
        ('DEVOLUCION IVA TERCERA EDAD', 'TRIBUTARIA'),
        ('FACTURACION ELECTRONICA', 'TRIBUTARIA'),
        ('FIRMA ELECTRONICA', 'TRIBUTARIA'),
        ('PROYECCION DE GASTOS', 'TRIBUTARIA'),
        ('RECLAMO DE IVA EMPRESAS', 'TRIBUTARIA'),
        ('RECLAMO DE IVA NATURALES', 'TRIBUTARIA'),
        ('RECLAMO DE RENTA EMPRESAS', 'TRIBUTARIA'),
        ('RECLAMO DE RENTA NATURALES', 'TRIBUTARIA'),
        ('RECURSO DE REVISION', 'TRIBUTARIA'),
        ('IMPUGNACION ACTA DETERMINACION', 'TRIBUTARIA'),
        ('REPORTE INGRESOS Y EGRESOS', 'TRIBUTARIA'),
        ('ASESORIA MUNICIPAL', 'TRIBUTARIA'),
        ('BAJA DE OBLIGACIONES MUNICIPALES', 'TRIBUTARIA'),
        ('GENERACION PATENTE ANUAL', 'TRIBUTARIA'),
        ('LICENCIA LUAE', 'TRIBUTARIA'),
        ('IGUALACION PATENTE DESDE 3 AÑOS', 'TRIBUTARIA'),
        ('SOLICITUD DE PRESCRIPCION', 'TRIBUTARIA'),
        ('OBTENCION CLAVE MUNICIPIO', 'TRIBUTARIA'),
        ('ASESORIA LABORAL', 'LABORAL'),
        ('ELABORACION ACTA FINIQUITO', 'LABORAL'),
        ('ELABORACION DE CONTRATO TRABAJO', 'LABORAL'),
        ('LEGALIZACION ACTA DE FINIQUITO', 'LABORAL'),
        ('LEGALIZACION CONTRATO TRABAJO', 'LABORAL'),
        ('LEGALIZACION DECIMOS', 'LABORAL'),
        ('AVISO DE ENTRADA IESS', 'LABORAL'),
        ('AVISO DE SALIDA IESS', 'LABORAL'),
        ('NOMINA PAQUETE BASICO', 'LABORAL'),
        ('NOMINA PAQUETE IDEAL', 'LABORAL'),
        ('NOMINA PAQUETE PREMIUM', 'LABORAL'),
        ('CONTABILIDAD', 'CONTABLE'),
        ('GESTION CONTABLE ESTRATEGICA', 'CONTABLE'),
        ('ASESORIA CONTABLE', 'CONTABLE'),
        ('COMPLIANCE LEGAL TRIBUTARIO', 'LEGAL'),
        ('SOFT LANDING', 'LEGAL'),
        ('CONSULTORIA SOCIETARIA', 'LEGAL'),
        ('REESTRUCTURACION EMPRESARIAL', 'LEGAL'),
        ('CONTRATOS', 'LEGAL'),
        ('ASESORIA LEGAL EMPRESARIAL', 'LEGAL'),
        ('ASESORIA EXPANSION NEGOCIOS', 'LEGAL'),
        ('OTROS SERVICIOS JURIDICOS', 'LEGAL'),
        ('OTROS SERVICIOS', 'OTROS');

    -- Unifica el código heredado LEGALES con la línea definitiva LEGAL.
    IF EXISTS (SELECT 1 FROM dbo.GTSERVICIOSLINEA WHERE idLinea = 'LEGALES')
       AND NOT EXISTS (SELECT 1 FROM dbo.GTSERVICIOSLINEA WHERE idLinea = 'LEGAL')
    BEGIN
        UPDATE dbo.GTSERVICIOSLINEA
        SET idLinea = 'LEGAL', descripcion = 'LEGAL', estado = 1
        WHERE idLinea = 'LEGALES';
    END;

    DECLARE @Lineas TABLE (IdLinea VARCHAR(50) NOT NULL PRIMARY KEY);
    INSERT INTO @Lineas (IdLinea)
    VALUES ('TRIBUTARIA'), ('LABORAL'), ('CONTABLE'), ('LEGAL'), ('OTROS');

    UPDATE linea
    SET descripcion = objetivo.IdLinea,
        estado = 1
    FROM dbo.GTSERVICIOSLINEA linea
    INNER JOIN @Lineas objetivo ON objetivo.IdLinea = linea.idLinea;

    INSERT INTO dbo.GTSERVICIOSLINEA (idLinea, descripcion, estado)
    SELECT objetivo.IdLinea, objetivo.IdLinea, 1
    FROM @Lineas objetivo
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.GTSERVICIOSLINEA linea
        WHERE linea.idLinea = objetivo.IdLinea
    );

    -- Conserva IDs usados históricamente cuando la equivalencia es directa.
    UPDATE dbo.GTSERVICIOS
    SET descripcion = 'GENERACION PATENTE ANUAL', linea = 'TRIBUTARIA'
    WHERE descripcion COLLATE Latin1_General_CI_AI = 'PATENTE'
      AND NOT EXISTS
      (
          SELECT 1 FROM dbo.GTSERVICIOS
          WHERE descripcion COLLATE Latin1_General_CI_AI = 'GENERACION PATENTE ANUAL'
      );

    UPDATE dbo.GTSERVICIOS
    SET descripcion = 'LEGALIZACION DECIMOS', linea = 'LABORAL'
    WHERE descripcion COLLATE Latin1_General_CI_AI = 'LEGALIZACION DECIMOS - CUARTO SUELDO'
      AND NOT EXISTS
      (
          SELECT 1 FROM dbo.GTSERVICIOS
          WHERE descripcion COLLATE Latin1_General_CI_AI = 'LEGALIZACION DECIMOS'
      );

    UPDATE dbo.GTSERVICIOS
    SET descripcion = 'ASESORIA LEGAL EMPRESARIAL', linea = 'LEGAL'
    WHERE descripcion COLLATE Latin1_General_CI_AI = 'ASESORIA LEGAL'
      AND NOT EXISTS
      (
          SELECT 1 FROM dbo.GTSERVICIOS
          WHERE descripcion COLLATE Latin1_General_CI_AI = 'ASESORIA LEGAL EMPRESARIAL'
      );

    UPDATE dbo.GTSERVICIOS
    SET descripcion = 'OTROS SERVICIOS JURIDICOS', linea = 'LEGAL'
    WHERE descripcion COLLATE Latin1_General_CI_AI = 'CONSULTA LEGAL'
      AND NOT EXISTS
      (
          SELECT 1 FROM dbo.GTSERVICIOS
          WHERE descripcion COLLATE Latin1_General_CI_AI = 'OTROS SERVICIOS JURIDICOS'
      );

    INSERT INTO dbo.GTSERVICIOS
    (
        descripcion, linea, general, periodico, devolucion,
        anioDesde, mesDesde, anioHasta, mesHasta
    )
    SELECT
        catalogo.Nombre, catalogo.Linea, 1, 0, 0, 0, 0, 0, 0
    FROM @Catalogo catalogo
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.GTSERVICIOS servicio
        WHERE LTRIM(RTRIM(servicio.descripcion)) COLLATE Latin1_General_CI_AI =
              catalogo.Nombre COLLATE Latin1_General_CI_AI
    );

    DECLARE @ServiciosConservar TABLE
    (
        Nombre VARCHAR(50) NOT NULL PRIMARY KEY,
        Linea VARCHAR(50) NOT NULL,
        IdServicio INT NOT NULL UNIQUE
    );

    INSERT INTO @ServiciosConservar (Nombre, Linea, IdServicio)
    SELECT catalogo.Nombre, catalogo.Linea, MIN(servicio.idServicio)
    FROM @Catalogo catalogo
    INNER JOIN dbo.GTSERVICIOS servicio
        ON LTRIM(RTRIM(servicio.descripcion)) COLLATE Latin1_General_CI_AI =
           catalogo.Nombre COLLATE Latin1_General_CI_AI
    GROUP BY catalogo.Nombre, catalogo.Linea;

    UPDATE servicio
    SET descripcion = conservar.Nombre,
        linea = conservar.Linea
    FROM dbo.GTSERVICIOS servicio
    INNER JOIN @ServiciosConservar conservar ON conservar.IdServicio = servicio.idServicio;

    DECLARE @IdOtros INT =
    (
        SELECT IdServicio FROM @ServiciosConservar WHERE Nombre = 'OTROS SERVICIOS'
    );

    DECLARE @Mapa TABLE
    (
        IdAnterior INT NOT NULL PRIMARY KEY,
        IdNuevo INT NOT NULL,
        ConservarConfiguracion BIT NOT NULL
    );

    INSERT INTO @Mapa (IdAnterior, IdNuevo, ConservarConfiguracion)
    SELECT
        servicio.idServicio,
        COALESCE(equivalente.IdServicio, @IdOtros),
        CASE WHEN equivalente.IdServicio IS NULL THEN 0 ELSE 1 END
    FROM dbo.GTSERVICIOS servicio
    LEFT JOIN @ServiciosConservar canonico ON canonico.IdServicio = servicio.idServicio
    OUTER APPLY
    (
        SELECT TOP (1) destino.IdServicio
        FROM @ServiciosConservar destino
        WHERE destino.Nombre COLLATE Latin1_General_CI_AI =
            CASE
                WHEN LTRIM(RTRIM(servicio.descripcion)) COLLATE Latin1_General_CI_AI = 'FACTURACION ELECTRONICA - EMISION FACTURA'
                    THEN 'FACTURACION ELECTRONICA'
                WHEN LTRIM(RTRIM(servicio.descripcion)) COLLATE Latin1_General_CI_AI IN ('CONTABILIDAD EXTERNA', 'CONTABILIDAD INTERNA')
                    THEN 'CONTABILIDAD'
                WHEN LTRIM(RTRIM(servicio.descripcion)) COLLATE Latin1_General_CI_AI IN ('LEGALIZACION DECIMOS - CUARTO SUELDO', 'LEGALIZACION DECIMOS - TERCER SUELDO')
                    THEN 'LEGALIZACION DECIMOS'
                WHEN LTRIM(RTRIM(servicio.descripcion)) COLLATE Latin1_General_CI_AI = 'PATENTE'
                    THEN 'GENERACION PATENTE ANUAL'
                WHEN LTRIM(RTRIM(servicio.descripcion)) COLLATE Latin1_General_CI_AI = 'ASESORIA LEGAL'
                    THEN 'ASESORIA LEGAL EMPRESARIAL'
                WHEN LTRIM(RTRIM(servicio.descripcion)) COLLATE Latin1_General_CI_AI IN ('CONSULTA LEGAL', 'DEMANDA', 'TRAMITE LEGAL')
                    THEN 'OTROS SERVICIOS JURIDICOS'
                ELSE LTRIM(RTRIM(servicio.descripcion))
            END COLLATE Latin1_General_CI_AI
    ) equivalente
    WHERE canonico.IdServicio IS NULL;

    -- Reasigna las referencias reales al catálogo antes de borrar IDs obsoletos.
    UPDATE venta
    SET idServicio = mapa.IdNuevo
    FROM dbo.GTCLIENTESSERVICIOS venta
    INNER JOIN @Mapa mapa ON mapa.IdAnterior = venta.idServicio;

    UPDATE periodo
    SET idServicio = mapa.IdNuevo
    FROM dbo.GTCLIENTEPERIODSERV periodo
    INNER JOIN @Mapa mapa ON mapa.IdAnterior = periodo.idServicio;

    UPDATE oportunidad
    SET ServicioPrincipalId = mapa.IdNuevo
    FROM dbo.ComercialOportunidad oportunidad
    INNER JOIN @Mapa mapa ON mapa.IdAnterior = oportunidad.ServicioPrincipalId;

    DELETE area
    FROM dbo.GTSERVICIOSAREAS area
    INNER JOIN @Mapa mapa ON mapa.IdAnterior = area.idServicio
    WHERE mapa.ConservarConfiguracion = 0;

    UPDATE area
    SET idServicio = mapa.IdNuevo
    FROM dbo.GTSERVICIOSAREAS area
    INNER JOIN @Mapa mapa ON mapa.IdAnterior = area.idServicio
    WHERE mapa.ConservarConfiguracion = 1;

    DELETE servicio
    FROM dbo.GTSERVICIOS servicio
    LEFT JOIN @ServiciosConservar conservar ON conservar.IdServicio = servicio.idServicio
    WHERE conservar.IdServicio IS NULL;

    DELETE linea
    FROM dbo.GTSERVICIOSLINEA linea
    LEFT JOIN @Lineas conservar ON conservar.IdLinea = linea.idLinea
    WHERE conservar.IdLinea IS NULL;

    IF (SELECT COUNT(*) FROM dbo.GTSERVICIOS) <> 53
        THROW 51000, 'El catálogo final no contiene exactamente 53 servicios.', 1;

    IF (SELECT COUNT(*) FROM dbo.GTSERVICIOSLINEA) <> 5
        THROW 51001, 'El catálogo final no contiene exactamente 5 líneas.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM @Catalogo catalogo
        LEFT JOIN dbo.GTSERVICIOS servicio
            ON LTRIM(RTRIM(servicio.descripcion)) COLLATE Latin1_General_CI_AI =
               catalogo.Nombre COLLATE Latin1_General_CI_AI
           AND servicio.linea = catalogo.Linea
        WHERE servicio.idServicio IS NULL
    )
        THROW 51002, 'Falta al menos un servicio o tiene una línea incorrecta.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
