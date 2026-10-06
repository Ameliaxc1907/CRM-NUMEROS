-- Ejecutar manualmente después de revisar los IDs mostrados al final.
-- No modifica ventas ni cambia el ID del servicio original.
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @IdPaquete INT;
    DECLARE @IdFacturacion INT;

    IF NOT EXISTS (SELECT 1 FROM dbo.GTSERVICIOSLINEA WHERE idLinea = 'TRIBUTARIA')
        THROW 51000, 'No existe la linea TRIBUTARIA.', 1;

    IF (SELECT COUNT(*) FROM dbo.GTSERVICIOS WITH (UPDLOCK, HOLDLOCK)
        WHERE LTRIM(RTRIM(descripcion)) COLLATE Latin1_General_CI_AI = 'PAQUETE DE FACTURACION') > 1
        THROW 51001, 'Hay mas de un PAQUETE DE FACTURACION.', 1;

    IF (SELECT COUNT(*) FROM dbo.GTSERVICIOS WITH (UPDLOCK, HOLDLOCK)
        WHERE LTRIM(RTRIM(descripcion)) COLLATE Latin1_General_CI_AI = 'FACTURACION ELECTRONICA') > 1
        THROW 51002, 'Hay mas de un FACTURACION ELECTRONICA.', 1;

    SELECT @IdPaquete = idServicio
    FROM dbo.GTSERVICIOS
    WHERE LTRIM(RTRIM(descripcion)) COLLATE Latin1_General_CI_AI = 'PAQUETE DE FACTURACION';

    IF @IdPaquete IS NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.GTSERVICIOS
                   WHERE LTRIM(RTRIM(descripcion)) COLLATE Latin1_General_CI_AI = 'PAQUETE DE FACTURACION')
            THROW 51003, 'El paquete no se pudo identificar de forma unica.', 1;

        SELECT @IdPaquete = idServicio
        FROM dbo.GTSERVICIOS
        WHERE LTRIM(RTRIM(descripcion)) COLLATE Latin1_General_CI_AI = 'FACTURACION ELECTRONICA'
          AND linea = 'TRIBUTARIA';

        IF @IdPaquete IS NULL
            THROW 51004, 'No se encontro el servicio original de facturacion en TRIBUTARIA.', 1;

        UPDATE dbo.GTSERVICIOS
        SET descripcion = 'PAQUETE DE FACTURACIÓN'
        WHERE idServicio = @IdPaquete;
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.GTSERVICIOS WHERE idServicio = @IdPaquete AND linea = 'TRIBUTARIA')
        THROW 51005, 'El paquete no pertenece a TRIBUTARIA.', 1;

    SELECT @IdFacturacion = idServicio
    FROM dbo.GTSERVICIOS
    WHERE LTRIM(RTRIM(descripcion)) COLLATE Latin1_General_CI_AI = 'FACTURACION ELECTRONICA';

    IF @IdFacturacion IS NULL
    BEGIN
        INSERT INTO dbo.GTSERVICIOS
        (descripcion, tipoPago, tipoIvaRenta, general, periodico, devolucion,
         anioDesde, mesDesde, anioHasta, mesHasta, ivaPeriodicidadG, periodicidadTipo,
         linea, ivaPeriodicidadP, ivaPeriodicidadD, Tasa, mesEntrega, diasMatriz,
         diasSucursal, diasRenovAnalisis, diasNuevoAnalisis, diasSucursalAnalisis, diasRenovEntrega)
        SELECT 'FACTURACIÓN ELECTRÓNICA', tipoPago, tipoIvaRenta, general, periodico, devolucion,
               anioDesde, mesDesde, anioHasta, mesHasta, ivaPeriodicidadG, periodicidadTipo,
               'TRIBUTARIA', ivaPeriodicidadP, ivaPeriodicidadD, Tasa, mesEntrega, diasMatriz,
               diasSucursal, diasRenovAnalisis, diasNuevoAnalisis, diasSucursalAnalisis, diasRenovEntrega
        FROM dbo.GTSERVICIOS
        WHERE idServicio = @IdPaquete;

        SET @IdFacturacion = CONVERT(INT, SCOPE_IDENTITY());
    END;

    IF @IdFacturacion = @IdPaquete OR NOT EXISTS
       (SELECT 1 FROM dbo.GTSERVICIOS WHERE idServicio = @IdFacturacion AND linea = 'TRIBUTARIA')
        THROW 51006, 'El nuevo servicio no tiene un ID distinto en TRIBUTARIA.', 1;

    INSERT INTO dbo.GTSERVICIOSAREAS (idServicio, area, tipo)
    SELECT @IdFacturacion, origen.area, origen.tipo
    FROM dbo.GTSERVICIOSAREAS origen
    WHERE origen.idServicio = @IdPaquete
      AND NOT EXISTS
      (SELECT 1 FROM dbo.GTSERVICIOSAREAS destino
       WHERE destino.idServicio = @IdFacturacion
         AND ISNULL(destino.area, '') = ISNULL(origen.area, '')
         AND ISNULL(destino.tipo, '') = ISNULL(origen.tipo, ''));

    COMMIT TRANSACTION;

    SELECT @IdPaquete AS IdPaqueteOriginalConservado,
           @IdFacturacion AS IdFacturacionElectronicaNueva;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
