-- Ejecutar manualmente en la base que contiene la prueba de la captura.
-- Venta 3153, cliente TEST_ARRASTRE_IVA_PN_VALIDA; resuelve su orden asociada.
-- Completa SOLO el honorario faltante usando el total existente de la venta.
-- En la captura ese total es USD 3.600: este script conserva ese precio de prueba.
-- No cambia el recuperable, la etapa, los documentos ni registra pagos.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @VentaId int = 3153;
DECLARE @OrdenId int;
DECLARE @TotalVenta decimal(18,2);
DECLARE @HonorariosActuales decimal(18,2);
DECLARE @UsuarioGestion int;

BEGIN TRY
    BEGIN TRANSACTION;

    SELECT @OrdenId = O.Id,
           @TotalVenta = V.total,
           @HonorariosActuales = O.ValorServicioPropuesto,
           @UsuarioGestion = G.UsuarioActualiza
    FROM dbo.GTORDENESDEVOLUCIONES O WITH (UPDLOCK, HOLDLOCK)
    JOIN dbo.GTCLIENTESSERVICIOS V WITH (UPDLOCK, HOLDLOCK) ON V.sec = O.VentaId
    JOIN dbo.CLIENTES C ON C.codCliente = V.idCliente
    JOIN dbo.GTOrdenDevolucionGestion G WITH (UPDLOCK, HOLDLOCK) ON G.OrdenId = O.Id
    WHERE V.sec = @VentaId
      AND V.idServicio = 67 AND V.EsVentaDevoluciones = 1
      AND C.numeroIdentificacion = '0999999003001'
      AND C.nombreRazonSocial = 'TEST_ARRASTRE_IVA_PN_VALIDA'
      AND O.Estado = 'PROCESAR'
      AND G.Etapa = 'ORDENES_ACEPTADAS' AND G.Departamento = 'ANALISIS'
      AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
      AND ISNULL(V.estado, '') NOT IN ('ELIMINADO', 'COTIZACION')
      AND O.ValorRecuperable > 0;

    IF @@ROWCOUNT <> 1
        THROW 51100, 'No coincide la venta de prueba o no esta en la parte 3 de Ordenes Devoluciones. No se modifico nada.', 1;

    IF ISNULL(@TotalVenta, 0) <= 0 OR ISNULL(@UsuarioGestion, 0) <= 0
        THROW 51100, 'La venta no tiene un total positivo o la orden no tiene usuario de gestion. No se modifico nada.', 1;

    IF ISNULL(@HonorariosActuales, 0) <= 0
    BEGIN
        UPDATE dbo.GTORDENESDEVOLUCIONES
        SET ValorServicioPropuesto = @TotalVenta,
            FechaActualizacion = GETDATE(), ActualizadoPor = @UsuarioGestion
        WHERE Id = @OrdenId AND VentaId = @VentaId;

        INSERT dbo.GTOrdenDevolucionHistorial
            (OrdenId, Etapa, Departamento, Aceptacion, ValorRecuperable,
             ValorServicioPropuesto, Observaciones, UsuarioId)
        SELECT O.Id, G.Etapa, G.Departamento, G.Aceptacion, O.ValorRecuperable,
               O.ValorServicioPropuesto,
               N'Reparacion manual de datos de prueba: honorarios faltantes copiados del total existente de la venta. No registra pago. Se conserva el usuario de gestion previo.',
               @UsuarioGestion
        FROM dbo.GTORDENESDEVOLUCIONES O
        JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId = O.Id
        WHERE O.Id = @OrdenId;

        PRINT 'Honorarios de la orden completados. Puede volver a adjuntar el PDF y enviar a Seguimiento.';
    END
    ELSE
        PRINT 'La orden ya tiene honorarios positivos. No se modifico nada.';

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT DB_NAME() AS BaseDeDatos, V.sec AS VentaId, O.Id AS OrdenId,
       V.total AS TotalVenta, O.ValorServicioPropuesto AS HonorariosOrden,
       O.ValorRecuperable AS Recuperable, G.Etapa, V.EstadoPago
FROM dbo.GTORDENESDEVOLUCIONES O
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = O.VentaId
JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId = O.Id
WHERE O.Id = @OrdenId AND V.sec = @VentaId;
